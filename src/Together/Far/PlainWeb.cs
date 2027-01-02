using System.Globalization;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Text.RegularExpressions;

namespace TidebreakWars.Together;

/// <summary>
/// The two things of the web that a router in the house asks for: a page by plain HTTP, and the words between its signs. The large libraries of .NET for
/// this (HttpClient and XML) are not shipped with the game. Everything from outside is read with limits: four seconds, 256 KB, no other address, no entities of its own.
/// </summary>
internal static partial class PlainWeb
{
    private const int Most = 1 << 18;

    /// <summary>The answer of a page with a number address, or null when it says no, says nonsense or says too much. Without a body it only asks.</summary>
    public static async Task<string?> Ask(Uri page, CancellationToken end, string? body = null, string more = "", int within = 4000)
    {
        if (page.Scheme != "http" || !IPAddress.TryParse(page.Host, out IPAddress? host)) return null;
        using var late = CancellationTokenSource.CreateLinkedTokenSource(end);
        late.CancelAfter(within);
        using var way = new TcpClient(host.AddressFamily);
        await way.ConnectAsync(new IPEndPoint(host, page.Port), late.Token).ConfigureAwait(false);
        byte[] content = Encoding.UTF8.GetBytes(body ?? "");
        string head = $"{(body == null ? "GET" : "POST")} {page.PathAndQuery} HTTP/1.1\r\nHost: {page.Host}:{page.Port}\r\nConnection: close\r\n" + (body == null ? "" : $"Content-Type: text/xml; charset=\"utf-8\"\r\nContent-Length: {content.Length}\r\n{more}") + "\r\n";
        NetworkStream stream = way.GetStream();
        await stream.WriteAsync((byte[])[.. Encoding.ASCII.GetBytes(head), .. content], late.Token).ConfigureAwait(false);

        var all = new byte[Most];
        int had = 0;
        while (true)
        {
            // Some routers keep the line open after the last word, so the answer itself says when it is whole.
            if (Read(all.AsSpan(0, had), false) is { } whole) return whole.Said;
            if (had == Most) return null;
            int came = await stream.ReadAsync(all.AsMemory(had), late.Token).ConfigureAwait(false);
            if (came == 0) return Read(all.AsSpan(0, had), true)?.Said;
            had += came;
        }
    }

    // What stands there so far. Null: more has to come. Said is null when it is no good answer.
    private static (string? Said, bool Whole)? Read(ReadOnlySpan<byte> all, bool ended)
    {
        int gap = all.IndexOf("\r\n\r\n"u8);
        if (gap < 0) return ended ? (null, true) : null;
        string head = Encoding.ASCII.GetString(all[..gap]);
        if (!Good().IsMatch(head)) return Early().IsMatch(head) && !ended ? Read(all[(gap + 4)..], ended) : (null, true);
        ReadOnlySpan<byte> body = all[(gap + 4)..];
        if (InPieces().IsMatch(head)) return Pieces(body) is { } text ? (text, true) : ended ? (null, true) : null;
        if (Length().Match(head) is { Success: true } said)
        {
            if (!int.TryParse(said.Groups[1].Value, NumberStyles.None, CultureInfo.InvariantCulture, out int long_) || long_ > Most) return (null, true);
            return body.Length >= long_ ? (Encoding.UTF8.GetString(body[..long_]), true) : ended ? (null, true) : null;
        }
        return ended ? (Encoding.UTF8.GetString(body), true) : null;
    }

    private static string? Pieces(ReadOnlySpan<byte> body)
    {
        var whole = new List<byte>();
        while (true)
        {
            int line = body.IndexOf("\r\n"u8);
            if (line < 0) return null;
            string size = Encoding.ASCII.GetString(body[..line]).Split(';')[0].Trim();
            if (!int.TryParse(size, NumberStyles.AllowHexSpecifier, CultureInfo.InvariantCulture, out int long_) || long_ is < 0 or > Most) return "";
            if (long_ == 0) return Encoding.UTF8.GetString([.. whole]);
            if (body.Length < line + 2 + long_ + 2) return null;
            whole.AddRange(body.Slice(line + 2, long_));
            body = body[(line + 2 + long_ + 2)..];
        }
    }

    [GeneratedRegex(@"^HTTP/1\.[01] 2\d\d\b")] private static partial Regex Good();
    [GeneratedRegex(@"^HTTP/1\.[01] 1\d\d\b")] private static partial Regex Early();
    [GeneratedRegex(@"^Content-Length:\s*(\d+)\s*$", RegexOptions.IgnoreCase | RegexOptions.Multiline)] private static partial Regex Length();
    [GeneratedRegex(@"^Transfer-Encoding:.*\bchunked\b", RegexOptions.IgnoreCase | RegexOptions.Multiline)] private static partial Regex InPieces();

    /// <summary>What stands inside each sign of this name, whatever stands before the colon. It looks from sign to sign, so a long wrong page takes no longer than a right one.</summary>
    public static IEnumerable<string> Inside(string page, string name)
    {
        for (int at = 0; (at = page.IndexOf('<', at)) >= 0;)
        {
            int close = page.IndexOf('>', at);
            if (close < 0) yield break;
            if (NameOf(page.AsSpan(at + 1, close - at - 1)).SequenceEqual(name) && page[close - 1] != '/')
            {
                int from = close + 1, end = from;
                while ((end = page.IndexOf("</", end, StringComparison.Ordinal)) >= 0)
                {
                    int shut = page.IndexOf('>', end);
                    if (shut < 0) yield break;
                    if (NameOf(page.AsSpan(end + 2, shut - end - 2)).SequenceEqual(name)) { yield return page[from..end]; break; }
                    end = shut;
                }
                if (end < 0) yield break;
                close = end;
            }
            at = close + 1;
        }
    }

    /// <summary>The words in the first sign of this name, or null.</summary>
    public static string? Word(string page, string name) => Inside(page, name).FirstOrDefault() is { } words ? WebUtility.HtmlDecode(words).Trim() : null;

    private static ReadOnlySpan<char> NameOf(ReadOnlySpan<char> sign)
    {
        int end = sign.IndexOfAny(" \t\r\n/");
        if (end >= 0) sign = sign[..end];
        return sign[(sign.IndexOf(':') + 1)..];
    }
}
