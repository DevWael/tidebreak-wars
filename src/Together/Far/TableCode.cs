using System.Security.Cryptography;
using System.Text;

namespace TidebreakWars.Together;

/// <summary>
/// What a friend types to come to a table: six digits that one can say on the telephone and keep in the ear, like 772 234. Each group of three has a pair, a mirror,
/// three alike or a run. There are 87,616 of them, so a code only finds a table. What protects it is the host, who lets somebody in. docs/far-friends.md
/// </summary>
public sealed class TableCode
{
    public const int Length = 6;
    private const int Turns = 600_000; // about a third of a second

    private readonly string _plain;
    private TableCode(string plain) => _plain = plain;

    /// <summary>As it is shown, said and copied.</summary>
    public string Text => IsCircle ? "" : $"{_plain[..3]} {_plain[3..]}";
    public override string ToString() => "a code"; // it never gets into a report by mistake
    public bool Is(TableCode? other) => other != null && other._plain == _plain && !IsCircle && !other.IsCircle;

    /// <summary>Of several that chance has drawn it is the one that is the easiest to say.</summary>
    public static TableCode Draw() => new(Enumerable.Range(0, 4).Select(_ => Group() + Group()).MinBy(Trouble)!);

    private static string Group()
    {
        string group;
        do group = $"{RandomNumberGenerator.GetInt32(1000):000}"; while (!HasRhythm(group)); // no text
        return group;
    }

    // Few different digits, and two groups of the same kind.
    private static int Trouble(string all) => 2 * all.Distinct().Count() + (Kind(all[..3]) == Kind(all[3..]) ? 0 : 1);
    private static int Kind(string g) => g[0] == g[1] ? g[1] == g[2] ? 1 : 2 : g[1] == g[2] ? 3 : g[0] == g[2] ? 4 : g[1] - g[0] == g[2] - g[1] && Math.Abs(g[1] - g[0]) == 1 ? 5 : 0;

    /// <summary>Whether three digits can be a group of a code. Most typing mistakes are seen by it.</summary>
    public static bool HasRhythm(string group) => group.Length == 3 && Kind(group) != 0;

    /// <summary>The digits in a text, whichever signs its language has for them.</summary>
    public static string Digits(string text) => string.Concat(text.Select(Digit).Where(d => d >= 0));
    private static int Digit(char c) => char.IsDigit(c) ? (int)char.GetNumericValue(c) : -1;

    /// <summary>A text of digits and gaps alone, so somebody means a code with it and not an address.</summary>
    public static bool IsMeant(string text) => text.Any(c => Digit(c) >= 0) && text.All(c => Digit(c) >= 0 || char.IsWhiteSpace(c) || c == '-' || IsHidden(c));

    private static bool IsHidden(char c) => char.GetUnicodeCategory(c) is System.Globalization.UnicodeCategory.Format or System.Globalization.UnicodeCategory.Control && c is not ('\n' or '\r' or '\t');

    /// <summary>What somebody has typed, or a whole message with the code in it. A telephone number or a day in it is none. Null when there is no code.</summary>
    public static TableCode? Read(string? text)
    {
        if (text == null || text.Length > 4000) return null;
        string all = string.Concat(text.Where(c => !IsHidden(c)).Select(c => Digit(c) is >= 0 and var d ? (char)('0' + d) : c));
        if (IsMeant(all) && Right(Digits(all)) is { } whole) return whole;
        // The numbers of the text, and whether only one sign stands between two of them: then they belong together.
        var numbers = new List<(int From, int To, bool Joined)>();
        for (int at = 0; at < all.Length; at++)
        {
            if (!char.IsAsciiDigit(all[at])) continue;
            int from = at;
            while (at < all.Length && char.IsAsciiDigit(all[at])) at++;
            numbers.Add((from, at, numbers.Count > 0 && from - numbers[^1].To == 1 && IsGap(all[from - 1])));
        }
        for (int n = 0; n < numbers.Count; n++)
        {
            (int from, int to, _) = numbers[n];
            int last = to - from == Length ? n : to - from == 3 && n + 1 < numbers.Count && numbers[n + 1] is { Joined: true } next && next.To - next.From == 3 ? n + 1 : -1;
            if (last < 0) continue;
            // A longer number goes on before it or behind it. One digit alone is a word of the sentence: "come at 8 772 234".
            bool goesOn = numbers[n].Joined && !(numbers[n - 1].From > 0 && all[numbers[n - 1].From - 1] == ':') && (numbers[n - 1].To - numbers[n - 1].From > 1 || numbers[n - 1].From > 0 && all[numbers[n - 1].From - 1] == '+')
                || from > 0 && (all[from - 1] is '+' or '.' or ',' or ':' && from > 1 && char.IsAsciiDigit(all[from - 2]) || all[from - 1] == '+' || char.IsAsciiLetter(all[from - 1]))
                || last + 1 < numbers.Count && numbers[last + 1] is { Joined: true } more && more.To - more.From > 1
                || numbers[last].To < all.Length && char.IsAsciiLetter(all[numbers[last].To]);
            if (!goesOn && Right(Digits(all[from..numbers[last].To])) is { } inside) return inside;
        }
        return null;

        static bool IsGap(char c) => c is ' ' or '-' or '\u00a0' or '\u202f' or '\u2009' or '–' or '.' or '/' or '(' or ')';
        static TableCode? Right(string plain) => plain.Length == Length && HasRhythm(plain[..3]) && HasRhythm(plain[3..]) ? new TableCode(plain) : null;
    }

    private Task<FarKeys>? _keys;
    private int _keysOf;
    /// <summary>Everything that follows from the code on a day. It is made once, beside the game.</summary>
    internal Task<FarKeys> Keys(int day)
    {
        if (_keys != null && _keysOf == day) return _keys;
        _keysOf = day;
        return _keys = _secret != null ? Task.FromResult(FarKeys.OfCircle(_secret, day)) : Make();

        async Task<FarKeys> Make()
        {
            byte[][] roots = await Task.WhenAll(new[] { "every day", $"{day}" }.Select(when => Task.Run(() => Slowly(when)))).ConfigureAwait(false); // no text
            return new FarKeys(roots[0], new FarNames(roots[1]));
        }
    }

    /// <summary>The names of yesterday and tomorrow: not every clock is right, and evenings go on after midnight. They are made only when nobody was found under those of today.</summary>
    internal async Task<FarNames[]> Others(int day)
    {
        if (_secret != null) return FarKeys.OthersOfCircle(_secret, day);
        return [.. (await Task.WhenAll(new[] { day - 1, day + 1 }.Select(when => Task.Run(() => Slowly($"{when}")))).ConfigureAwait(false)).Select(r => new FarNames(r))]; // no text
    }

    /// <summary>Friends who know each other need no digits: the host has a secret that he has given to those whom he has let in. It is long and nobody can guess it.</summary>
    internal static TableCode OfCircle(byte[] secret, string host) => new("") { _secret = secret, HostPrint = host };
    /// <summary>Only this one is the host there. All whom he has let in know the same secret, and none of them can stand in for him.</summary>
    internal string HostPrint { get; private init; } = "";
    /// <summary>An open match: everybody has the key who has asked its host for the card.</summary>
    internal static TableCode OfOpen(byte[] secret) => new("") { _secret = secret, IsOpen = true };
    public bool IsOpen { get; private init; }
    private byte[]? _secret;
    /// <summary>The digits are not known yet: the host tells them when one has come in.</summary>
    public bool IsCircle => _secret != null;

    private byte[] Slowly(string when) => Rfc2898DeriveBytes.Pbkdf2(Encoding.ASCII.GetBytes(_plain), Encoding.ASCII.GetBytes($"Tidebreak Wars, a table of friends, 2, {when}"), Turns, HashAlgorithmName.SHA512, 64); // no text

    /// <summary>Waits for the keys of today: for tests, which have a clock of their own.</summary>
    internal void Make() => Keys(Today).Wait();

    /// <summary>The day of a clock, the same all over the world.</summary>
    internal static int Today => (int)(DateTime.UtcNow - DateTime.UnixEpoch).TotalDays;
}

/// <summary>Under these names host and guests stand in the phone book. Each day has others, so nobody can keep a list of all codes for ever.</summary>
internal sealed class FarNames(byte[] root)
{
    public readonly byte[] Host = FarKeys.From(root, "book host", 20), Guest = FarKeys.From(root, "book guest", 20);
}

/// <summary>What follows from a code. None of it leads to another one of these.</summary>
internal sealed class FarKeys(byte[] root, FarNames names)
{
    /// <summary>Those of today.</summary>
    public readonly FarNames Names = names;
    /// <summary>Locks the first letter, before two know each other.</summary>
    public readonly byte[] Knock = From(root, "knock", 32);
    /// <summary>Shows in the house that somebody has the code.</summary>
    public readonly byte[] House = From(root, "house", 32);

    public static FarKeys OfCircle(byte[] secret, int day) => new(secret, NamesOfCircle(secret, day));
    public static FarNames[] OthersOfCircle(byte[] secret, int day) => [NamesOfCircle(secret, day - 1), NamesOfCircle(secret, day + 1)];
    private static FarNames NamesOfCircle(byte[] secret, int day) => new(From(secret, $"day {day}", 32)); // no text

    internal static byte[] From(byte[] root, string what, int length) => HKDF.Expand(HashAlgorithmName.SHA256, root, length, Encoding.ASCII.GetBytes(what));
}
