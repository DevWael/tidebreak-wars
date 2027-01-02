using System.Net;
using System.Security.Cryptography;
using TidebreakWars.Rules;

namespace TidebreakWars.Together;

/// <summary>Friends who were cut off play the same match on, and can be reached again.</summary>
/// <param name="At">Where their host is.</param>
/// <param name="Player">His number in the match.</param>
/// <param name="People">How many persons play there.</param>
public sealed record Reunion(IPEndPoint At, int Player, int People);

// After a long break of the network there are two matches out of one. Whoever leads one of them asks now and then where the lost ones were, and when
// they answer the side with fewer persons is told that it can go back. Nobody is taken away from what he plays: he presses a key, or he does not. docs/breaker.md
public sealed partial class Session
{
    private const int AsksEvery = 1500, ReunionLasts = 5000;
    private readonly Dictionary<int, IPEndPoint> _lastAt = [];      // where each person of the match was heard last
    private readonly HashSet<int> _saidBye = [];                    // who has left has not lost anybody
    private long _askedWhere = -100_000, _reunionAt = -100_000;
    private Reunion? _reunion;

    /// <summary>Friends of this match who play on without me and can be reached again, or null. Only for the smaller side.</summary>
    public Reunion? Reunion => _reunion != null && _clock() - _reunionAt < ReunionLasts && Stage == Stage.Playing && !_over ? _reunion : null;

    /// <summary>For pictures and tests: as if they had just answered.</summary>
    public void PretendReunion(Reunion there) => (_reunion, _reunionAt) = (there, _clock());

    /// <summary>The way to them. He is the same person there, so his army is his again. This match goes on without him, or ends.</summary>
    public Session GoTo(Reunion there, string version = "") => Far is { } far ? Join(far.Again(new UdpCarrier(), there.At), _me, version: version) : Join(new UdpCarrier(), there.At, _me, version: version);

    /// <summary>The same for all who are in a match, and it tells a stranger nothing.</summary>
    private ulong MarkOfMatch => BitConverter.ToUInt64(SHA256.HashData(BitConverter.GetBytes(Setup!.Seed ^ 0x5745414C4C574552UL)));
    private bool LeadsMatch => _referee != null && !Open && Stage == Stage.Playing && !_over && Setup is { War: 0 } && Player >= 0;
    private int PeopleHere => Persons.Count(p => p.Presence is Presence.Here or Presence.Slow);

    private void NoteWhere(int player, IPEndPoint at) { if (player >= 0 && player != Player) _lastAt[player] = at; }

    private void LookForLost(long now)
    {
        if (!LeadsMatch) return;
        foreach ((int player, IPEndPoint at) in _referee!.Places()) NoteWhere(player, at);
        if (now - _askedWhere < AsksEvery) return;
        _askedWhere = now;
        // Each has opened his own save, or the addresses are others now: who leads a match at this table is asked whether it is the same one.
        foreach (IPEndPoint other in Far?.OtherHosts.ToArray() ?? []) _carrier.Send(other, new Parcel().Raw(Link.Mark).Byte((byte)Letter.Where).Long(MarkOfMatch).Written);
        foreach (Person lost in Persons)
            if (lost.Presence == Presence.Led && !_saidBye.Contains(lost.Player) && !_referee.HasLeft(lost.Player) && _lastAt.TryGetValue(lost.Player, out IPEndPoint? at))
                _carrier.Send(at, new Parcel().Raw(Link.Mark).Byte((byte)Letter.Where).Long(MarkOfMatch).Written);
    }

    private void HearWhere(ref Unpacking letter, IPEndPoint from)
    {
        if (!LeadsMatch || letter.Long() != MarkOfMatch) return;
        _carrier.Send(from, new Parcel().Raw(Link.Mark).Byte((byte)Letter.Here).Long(MarkOfMatch).Num(Player).Num(PeopleHere).Written);
    }

    private void HearHere(ref Unpacking letter, IPEndPoint from, long now)
    {
        if (!LeadsMatch || letter.Long() != MarkOfMatch) return;
        (int player, int people) = (letter.Num(0, World.MostPlayers - 1), letter.Num(1, World.MostPlayers));
        // The smaller side goes. When both are the same size the one with the lower number stays, or both would leave and find nobody.
        if (player == Player || people < PeopleHere || people == PeopleHere && player > Player) return;
        (_reunion, _reunionAt) = (new Reunion(from, player, people), now);
    }
}
