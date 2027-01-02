using System.Collections.Concurrent;
using System.Net;
using System.Net.Sockets;

namespace TidebreakWars.Together;

// What a player can send when it does not work: which ways were tried, and no address in full and no code. docs/far-friends.md
public sealed partial class FarCarrier
{
    private readonly List<string> _notes = [];
    private readonly ConcurrentQueue<string> _later = new();        // from beside the game

    /// <summary>What happened on the way, with seconds since the start.</summary>
    public IReadOnlyList<string> Notes => _notes;

    private void Note(string what)
    {
        if (_notes.Count >= 400) _notes.RemoveRange(100, 50);       // the beginning tells the most
        _notes.Add($"{(_began < 0 ? 0 : _clock() - _began) / 1000.0:F1} s: {what}");
    }

    private void NoteLater(string what) => _later.Enqueue(what);

    private static string Short(ulong id) => $"friend {id >> 48:x4}";

    /// <summary>So much of an address that one sees which kind it is, and not whose.</summary>
    internal static string Mask(IPEndPoint at)
    {
        byte[] a = at.Address.GetAddressBytes();
        return a.Length == 4 ? $"{a[0]}.{a[1]}.x.x:{at.Port}" : $"{a[0]:x2}{a[1]:x2}:…:{at.Port}";
    }

    private static string Kind(Way way) => way.At is not { } at ? "goes through another friend" : HouseCall.IsOfHouse(at.Address) ? $"is in the same house ({Mask(at)})" : at.AddressFamily == AddressFamily.InterNetworkV6 ? $"is reached by IPv6 ({Mask(at)})" : $"is reached ({Mask(at)})";

    /// <summary>The state of everything, for the end of the report.</summary>
    public IEnumerable<string> Report()
    {
        yield return $"own addresses: {string.Join(", ", _here.Select(a => Mask(new IPEndPoint(a, Port))))}";
        yield return $"from outside: {string.Join(", ", _seenAs.Keys.Concat(_book.Seen).Distinct().Take(8).Select(Mask))}{(_book.EachAnotherDoor is { } each ? each ? "; the router opens another door for everybody" : "; the router keeps one door" : "")}";
        yield return $"door by the router: {(_door?.Outside is { } door ? Mask(door) : _doorAsked ? "none" : "not asked")}";
        yield return $"phone book: {(_book.Runs ? "open" : "closed")}, {_book.Letters} letters, {(_book.Answers ? "answers" : "no answer")}{(_book.Written ? ", my name stands in it" : "")}";
        foreach (IPEndPoint at in _calls.Keys) yield return $"called without an answer: {Mask(at)}";
        foreach (Friend friend in _friends.Values)
        {
            yield return $"{Short(friend.Id)}{(friend.Leads ? ", the host" : "")}: {(friend.Best == null ? "no way" : Kind(friend.Best))}";
            foreach (Way way in friend.Ways) yield return $"    {(way.At is { } at ? Mask(at) : "through " + Short(way.By))}: {(way.AnsweredAt < 0 ? $"{way.Tries} calls, no answer" : $"works, {way.Trip:F0} ms")}";
        }
    }
}
