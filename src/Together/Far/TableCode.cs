using System.Security.Cryptography;
using System.Text;

namespace TidebreakWars.Together;

/// <summary>
/// What a friend types to come to a table: twelve letters like KXQ7-M4TR-9WBA, drawn by chance for each table. Eleven of them are chance (55 bits), the
/// last one tells at once whether one was typed wrong. docs/far-friends.md
/// </summary>
public sealed class TableCode
{
    /// <summary>No 0 and O, no 1 and I.</summary>
    public const string Letters = "ABCDEFGHJKLMNPQRSTUVWXYZ23456789";
    public const int Length = 12;
    private const int Turns = 600_000; // about a third of a second, once for each table. Whoever wants to try codes pays it for every one

    private readonly string _plain;
    private TableCode(string plain) => _plain = plain;

    /// <summary>As it is shown and copied.</summary>
    public string Text => $"{_plain[..4]}-{_plain[4..8]}-{_plain[8..]}";
    public override string ToString() => "a code"; // it never gets into a report by mistake
    public bool Is(TableCode? other) => other?._plain == _plain;

    public static TableCode Draw()
    {
        var all = new char[Length];
        for (int n = 0; n < Length - 1; n++) all[n] = Letters[RandomNumberGenerator.GetInt32(Letters.Length)];
        all[^1] = Check(all);
        return new TableCode(new string(all));
    }

    // Odd weights: one wrong letter always gives another sum.
    private static char Check(ReadOnlySpan<char> all)
    {
        int sum = 7;
        for (int n = 0; n < Length - 1; n++) sum += (2 * n + 1) * Letters.IndexOf(all[n]);
        return Letters[sum % Letters.Length];
    }

    /// <summary>What somebody typed or pasted: small letters, missing lines and a whole message around it are fine. Null when no right code is in it.</summary>
    public static TableCode? Read(string? text)
    {
        if (text == null || text.Length > 2000) return null;
        string all = text.ToUpperInvariant();
        if (Right(Only(all)) is { } whole) return whole;
        for (int from = 0; from < all.Length; from++)
        {
            if (!char.IsAsciiLetterOrDigit(all[from]) || from > 0 && char.IsAsciiLetterOrDigit(all[from - 1])) continue;
            // From here on letters in groups of four, with at most one sign between two groups.
            var found = new StringBuilder();
            int at = from;
            for (; at < all.Length && found.Length < Length; at++)
                if (char.IsAsciiLetterOrDigit(all[at])) found.Append(all[at]);
                else if (found.Length % 4 != 0 || at > from && !char.IsAsciiLetterOrDigit(all[at - 1])) break;
            if (found.Length == Length && (at == all.Length || !char.IsAsciiLetterOrDigit(all[at])) && Right(found.ToString()) is { } inside) return inside;
        }
        return null;

        static string Only(string all) => string.Concat(all.Where(c => !char.IsWhiteSpace(c) && c is not ('-' or '–' or '—' or '_' or '\u200e' or '\u200f')));
        static TableCode? Right(string plain) => plain.Length == Length && plain.All(c => Letters.Contains(c)) && Check(plain) == plain[^1] ? new TableCode(plain) : null;
    }

    /// <summary>It is as long as a code and has no dots: so it is meant as one, also when a letter is wrong.</summary>
    public static bool LooksLikeOne(string text) => text.Count(char.IsAsciiLetterOrDigit) is >= Length - 2 and <= Length + 2 && !text.Contains('.') && !text.Contains(':') && text.Any(c => char.IsAsciiLetter(c));

    private Task<FarKeys>? _keys;
    /// <summary>Everything that follows from the code. It is made once, beside the game.</summary>
    internal Task<FarKeys> Keys => _keys ??= Task.Run(() => new FarKeys(Rfc2898DeriveBytes.Pbkdf2(Encoding.ASCII.GetBytes(_plain), "Tidebreak Wars, a table of friends, 1"u8, Turns, HashAlgorithmName.SHA512, 64)));
}

/// <summary>What follows from a code. None of it leads back to the code, and none of it to another one of these.</summary>
internal sealed class FarKeys(byte[] root)
{
    /// <summary>Under these names host and guests stand in the phone book.</summary>
    public readonly byte[] HostName = From(root, "book host", 20), GuestName = From(root, "book guest", 20);
    /// <summary>Locks the first letter, before two know each other.</summary>
    public readonly byte[] Knock = From(root, "knock", 32);
    /// <summary>Goes into the key of every two.</summary>
    public readonly byte[] Pair = From(root, "pair", 32);
    /// <summary>Shows in the house that somebody has the code.</summary>
    public readonly byte[] House = From(root, "house", 32);

    private static byte[] From(byte[] root, string what, int length) => HKDF.Expand(HashAlgorithmName.SHA256, root, length, Encoding.ASCII.GetBytes(what));
}
