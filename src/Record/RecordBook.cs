using System.Globalization;
using System.Text;
using System.Text.Json;

namespace TidebreakWars.Record;

/// <summary>
/// The file with all finished matches: a first line with the version of the file, then one line of JSON for each match. A
/// match is only added at the end, so nothing that is there can get lost while it is saved. Nothing here throws: a game
/// without its record is still a game. What went wrong is in <see cref="Trouble"/>.
/// </summary>
public sealed class RecordBook
{
    /// <summary>Goes up only when an old game would misread a new file. A new fact alone does not need it.</summary>
    public const int Version = 1;
    /// <summary>No honest file is larger: it would hold more than 100,000 matches.</summary>
    private const long Largest = 64 << 20;

    private readonly string _path;
    private readonly List<PlayedMatch> _matches = [];
    private readonly HashSet<(DateTime, ulong)> _known = [];
    private readonly List<string> _waiting = []; // lines that could not be written yet
    private Tally? _tally;
    private bool _unread = true; // the file could not be opened yet, so nobody knows what is in it
    private int _newer; // the version of a file from a later game, until a copy of it is there

    /// <summary>In the order in which they were played.</summary>
    public IReadOnlyList<PlayedMatch> Matches => _matches;
    public Tally Tally => _tally ??= new Tally(_matches);
    /// <summary>A sentence for the player about something that went wrong, or nothing.</summary>
    public string Trouble { get; private set; } = "";

    public RecordBook(string path)
    {
        _path = path;
        Open();
    }

    private void Open()
    {
        PlayedMatch[] since = [.. _matches]; // what was played while the file could not be opened
        _matches.Clear();
        _known.Clear();
        (_tally, Trouble) = (null, "");
        try { Read(); _unread = false; }
        catch (Exception problem) when (Expected(problem)) { Trouble = "The file of your record cannot be opened now. It was left as it is."; }
        foreach (PlayedMatch match in since) if (_known.Add((match.Ended, match.Seed))) _matches.Add(match);
    }

    private static bool Expected(Exception problem) => problem is IOException or UnauthorizedAccessException or NotSupportedException or ArgumentException or System.Security.SecurityException;

    private void Read()
    {
        var file = new FileInfo(_path);
        if (!file.Exists || file.Length == 0) return;
        if (file.Length > Largest)
        {
            string aside = FreeName("damaged");
            File.Move(_path, aside);
            Trouble = $"The file of your record was damaged. It is kept as {Path.GetFileName(aside)}, and a new one begins.";
            return;
        }
        string[] lines;
        bool foreign; // an editor has saved it in another encoding: new lines would not fit in
        using (var reader = new StreamReader(_path, Encoding.UTF8))
        {
            lines = reader.ReadToEnd().Split('\n');
            foreign = reader.CurrentEncoding.CodePage != Encoding.UTF8.CodePage;
        }
        _unread = false;
        var good = new List<string>();
        int broken = 0, version = 0;
        for (int n = 0; n < lines.Length; n++)
        {
            string line = lines[n].Trim();
            if (line == "") continue;
            if (VersionOf(line) is { } found) { version = Math.Max(version, found); continue; }
            // Letters that are no letters mean that the disk has changed them.
            if (line.Contains('\uFFFD') || PlayedMatch.Read(line) is not { } match) { broken++; continue; }
            if (!_known.Add((match.Ended, match.Seed))) continue;
            _matches.Add(match);
            good.Add(line);
        }
        if (version > Version)
        {
            // Lines that this game does not understand are not broken: they stay where they are.
            _newer = version;
            Trouble = "Your record comes from a newer version of the game. Matches that this version cannot read are not shown, but they are kept.";
            return;
        }
        if (broken == 0 && !foreign) return;
        string copy = FreeName("damaged");
        File.Copy(_path, copy);
        Replace(good);
        Trouble = $"{(broken == 0 ? "The file of your record had another encoding." : $"{(broken == 1 ? "One line" : $"{broken:N0} lines")} of your record could not be read.")} The old file is kept as {Path.GetFileName(copy)}.";
    }

    private static int? VersionOf(string line)
    {
        if (!line.StartsWith("{\"tidebreak_record\"", StringComparison.Ordinal)) return null;
        try
        {
            using JsonDocument head = JsonDocument.Parse(line);
            return head.RootElement.GetProperty("tidebreak_record").TryGetInt32(out int version) ? version : null;
        }
        catch (Exception problem) when (problem is JsonException or InvalidOperationException) { return null; }
    }

    private static string Head => $"{{\"tidebreak_record\":{Version}}}";

    /// <summary>Writes the whole file beside the old one and then puts it in its place, so that there is always a whole file.</summary>
    private void Replace(List<string> lines)
    {
        string fresh = _path + ".new";
        using (var stream = new FileStream(fresh, FileMode.Create, FileAccess.Write))
        {
            stream.Write(Encoding.UTF8.GetBytes(string.Concat(lines.Prepend(Head).Select(line => line + "\n"))));
            stream.Flush(true);
        }
        File.Move(fresh, _path, true);
    }

    /// <summary>Adds a finished match and saves it. It says what is new about it, if the matches before it are known.</summary>
    public Best[] Add(PlayedMatch match)
    {
        if (!match.MakesSense) return [];
        if (_unread) Open();
        if (!_known.Add((match.Ended, match.Seed))) return [];
        Best[] news = _unread ? [] : Best.Of(_matches, match);
        _matches.Add(match);
        _tally = null;
        _waiting.Add(match.Line());
        try
        {
            if (_unread) throw new IOException("Nothing is added to a file that cannot be read.");
            if (_newer > 0)
            {
                string copy = NameOf($"version-{_newer}");
                if (File.Exists(_path) && !File.Exists(copy)) File.Copy(_path, copy);
                _newer = 0;
            }
            Append();
        }
        catch (Exception problem) when (Expected(problem)) { Trouble = "Your last match could not be saved. The game tries again after the next one."; }
        return news;
    }

    private void Append()
    {
        if (Path.GetDirectoryName(_path) is { Length: > 0 } folder) Directory.CreateDirectory(folder);
        using var stream = new FileStream(_path, FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.Read);
        string start = "";
        if (stream.Length == 0) start = Head + "\n";
        else
        {
            // A line that was cut off when the computer stopped must not swallow the next one.
            stream.Seek(-1, SeekOrigin.End);
            if (stream.ReadByte() != '\n') start = "\n";
        }
        stream.Seek(0, SeekOrigin.End);
        stream.Write(Encoding.UTF8.GetBytes(start + string.Concat(_waiting.Select(line => line + "\n"))));
        stream.Flush(true);
        if (Trouble.StartsWith("Your last match", StringComparison.Ordinal)) Trouble = "";
        _waiting.Clear();
    }

    /// <summary>Deletes all matches, because the player wants it. Copies of damaged files stay.</summary>
    /// <returns>Whether the file is gone.</returns>
    public bool Delete()
    {
        try { File.Delete(_path); }
        catch (DirectoryNotFoundException) { }
        catch (Exception problem) when (Expected(problem)) { Trouble = "The record could not be deleted, and nothing was changed. Close other programs that use its file, and try again."; return false; }
        _matches.Clear();
        _known.Clear();
        _waiting.Clear();
        (_tally, _newer, _unread, Trouble) = (null, 0, false, "");
        return true;
    }

    private string NameOf(string what) => Path.Combine(Path.GetDirectoryName(_path) ?? "", $"{Path.GetFileNameWithoutExtension(_path)}-{what}{Path.GetExtension(_path)}");

    private string FreeName(string what)
    {
        string name = $"{what}-{DateTime.Now.ToString("yyyy-MM-dd-HHmmss", CultureInfo.InvariantCulture)}", free = NameOf(name);
        for (int n = 2; File.Exists(free); n++) free = NameOf($"{name}-{n}");
        return free;
    }
}
