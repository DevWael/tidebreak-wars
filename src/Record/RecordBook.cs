using System.Globalization;
using System.Text;
using System.Text.Json;

namespace TidebreakWars.Record;

/// <summary>
/// The file with all finished matches: a first line with the version of the file, then one line of JSON for each match. A
/// match is only added at the end, so nothing that is there can get lost while it is saved. Nothing here throws: a game
/// without its record is still a game. What went wrong is in <see cref="Trouble"/>. The same lines stand once more in a file beside
/// it, and what is damaged in the one comes back from the other.
/// </summary>
public sealed class RecordBook
{
    /// <summary>Goes up only when an old game would misread a new file. A new fact alone does not need it.</summary>
    public const int Version = 1;
    /// <summary>No honest file is larger: it would hold more than 100,000 matches.</summary>
    private const long Largest = 128 << 20;

    private readonly string _path;
    private readonly List<PlayedMatch> _matches = [];
    private readonly HashSet<(DateTime, ulong)> _known = [];
    private readonly HashSet<string> _ids = [];
    private readonly List<string> _waiting = []; // lines that could not be written yet
    private Tally? _tally;
    private MedalState[]? _medals;
    private bool _unread = true; // the file could not be opened yet, so nobody knows what is in it
    private bool _passing; // the trouble is over as soon as something can be saved
    private int _newer; // the version of a file from a later game, until a copy of it is there

    /// <summary>In the order in which they were played.</summary>
    public IReadOnlyList<PlayedMatch> Matches => _matches;
    public Tally Tally => _tally ??= new Tally(_matches);
    /// <summary>How far every medal is, counted from the matches.</summary>
    public IReadOnlyList<MedalState> Medals => _medals ??= Medal.Count(_matches);
    /// <summary>The file could not be opened, so what is here may not be all.</summary>
    public bool Unread => _unread;
    /// <summary>Matches that are not in the file yet.</summary>
    public bool Unsaved => _waiting.Count > 0;
    /// <summary>A sentence for the player about something that went wrong, or nothing.</summary>
    public string Trouble => string.Join(" ", Troubles.Select(t => t.ToString()));
    /// <summary>The same as sentences with places for numbers and names, for another language.</summary>
    public IReadOnlyList<FormattableString> Troubles { get; private set; } = [];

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
        _ids.Clear();
        (_tally, _medals, Troubles, _passing) = (null, null, [], false);
        try { Read(); _unread = false; }
        catch (Exception problem) when (Expected(problem)) { Troubles = [$"The file of your record cannot be opened now. It was left as it is."]; }
        foreach (PlayedMatch match in since) if (Take(match) is { } kept) _matches.Add(kept);
    }

    // A match that was loaded and played to its end again has another time, but the same number. The first end is the one that counts.
    private PlayedMatch? Take(PlayedMatch match)
    {
        PlayedMatch kept = match;
        // Only survival has two ends: the victory after the last wave that counts, and the real one of who went on.
        if (match.Id != null && !_known.Contains((match.Ended, match.Seed)) && _matches.FindIndex(m => m.GoesOn && m.Id == match.Id) is >= 0 and var at && match.Waves >= _matches[at].Waves)
        {
            // The victory stays as it was, with its medals. Only the waves grow, and not when he went back to a save meanwhile.
            PlayedMatch before = _matches[at];
            kept = before with { Ended = match.Ended, GoesOn = match.GoesOn, Waves = match.WentBack > before.WentBack && before.WentBack == 0 ? before.Waves : match.Waves };
            _matches.RemoveAt(at);
            _ids.Remove(match.Id);
        }
        if (match.Id != null && _ids.Contains(match.Id) || !_known.Add((match.Ended, match.Seed))) return null;
        if (match.Id != null) _ids.Add(match.Id);
        return kept;
    }

    private static bool Expected(Exception problem) => problem is IOException or UnauthorizedAccessException or NotSupportedException or ArgumentException or System.Security.SecurityException;

    private void Read()
    {
        var file = new FileInfo(_path);
        if (!file.Exists) return;
        bool huge = file.Length > Largest;
        (List<(PlayedMatch Match, string Line)> found, int broken, int version, bool foreign) = file.Length == 0 || huge ? ([], 0, 0, false) : Lines(_path);
        _unread = false;
        bool helped = false;
        if ((broken > 0 || found.Count == 0) && File.Exists(Copy) && new FileInfo(Copy).Length <= Largest)
            try
            {
                (List<(PlayedMatch Match, string Line)> other, int wrong, _, _) = Lines(Copy);
                HashSet<string> own = [.. found.Select(f => f.Line)];
                helped = wrong == 0 && other.Count > 0 && own.IsSubsetOf(other.Select(o => o.Line)); // it knows all that is here and more: nothing is lost
                int count = found.Count;
                found.AddRange(other.Where(o => own.Add(o.Line)));
                if (found.Count > count) found = [.. found.OrderBy(f => f.Match.Ended)];
            }
            catch (Exception problem) when (Expected(problem)) { }
        var good = new List<string>();
        foreach ((PlayedMatch match, string line) in found)
        {
            if (Take(match) is not { } kept) continue;
            _matches.Add(kept);
            good.Add(line);
        }
        if (huge)
        {
            string aside = FreeName("damaged");
            File.Move(_path, aside);
            if (helped) Replace(good); else Troubles = [$"The file of your record was damaged. It is kept as {Path.GetFileName(aside)}, and a new one begins."];
            return;
        }
        if (version > Version)
        {
            // Lines that this game does not understand are not broken: they stay where they are.
            _newer = version;
            Troubles = [$"Your record comes from a newer version of the game. Matches that this version cannot read are not shown, but they are kept."];
            return;
        }
        if (broken == 0 && !foreign && !helped) return;
        string copy = FreeName("damaged");
        FormattableString what = $"{broken:N0} lines of your record could not be read.";
        if (broken == 0) what = $"The file of your record had another encoding.";
        if (broken == 1) what = $"One line of your record could not be read.";
        File.Copy(_path, copy);
        try { Replace(good); }
        catch (Exception problem) when (Expected(problem) && !foreign)
        {
            // The old file is still whole, so it needs no copy at every start.
            File.Delete(copy);
            Troubles = helped ? [] : [what, $"The file was left as it is."];
            return;
        }
        Troubles = helped ? [] : [what, $"The old file is kept as {Path.GetFileName(copy)}."]; // when nothing is lost there is nothing to tell
    }

    // What can be read in a file, and how many lines cannot.
    private static (List<(PlayedMatch Match, string Line)> Found, int Broken, int Version, bool Foreign) Lines(string path)
    {
        string[] lines;
        bool foreign; // an editor has saved it in another encoding: new lines would not fit in
        using (var reader = new StreamReader(path, Encoding.UTF8))
        {
            lines = reader.ReadToEnd().Split('\n');
            foreign = reader.CurrentEncoding.CodePage != Encoding.UTF8.CodePage;
        }
        var found = new List<(PlayedMatch, string)>();
        int broken = 0, version = 0;
        foreach (string whole in lines)
        {
            string line = whole.Trim();
            if (line == "") continue;
            if (VersionOf(line) is { } said) { version = Math.Max(version, said); continue; }
            // Letters that are no letters mean that the disk has changed them.
            if (line.Contains('\uFFFD') || PlayedMatch.Read(line) is not { } match) { broken++; continue; }
            found.Add((match, line));
        }
        return (found, broken, version, foreign);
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
        CopyWhole();
    }

    private string Copy => NameOf("copy");

    // Never in place of a longer one: then it is the file itself that has lost something.
    private void CopyWhole()
    {
        try
        {
            if (File.Exists(Copy) && new FileInfo(Copy).Length > new FileInfo(_path).Length) return;
            string fresh = $"{Copy}.{Guid.NewGuid():N}.new";
            File.Copy(_path, fresh);
            File.Move(fresh, Copy, true);
        }
        catch (Exception problem) when (Expected(problem)) { } // the file itself is there
    }

    /// <summary>Adds a finished match and saves it. It says what is new about it, if the matches before it are known.</summary>
    public Best[] Add(PlayedMatch match)
    {
        if (!match.MakesSense) { Troubles = [$"Your last match was not saved: its facts make no sense."]; return []; }
        if (_unread) Open();
        PlayedMatch? first = match.Id == null ? null : _matches.Find(m => m.GoesOn && m.Id == match.Id); // told already, up to there
        _told = first == null ? [] : [.. WonBy(first)];
        if (Take(match) is not { } kept) return [];
        Best[] news = _unread ? [] : Best.Of(_matches, match);
        if (first != null) news = first.Waves == match.Waves ? [] : [.. news.Where(n => n.Kind == BestKind.Waves)];
        _matches.Add(kept);
        (_tally, _medals) = (null, null);
        _waiting.Add(match.Line());
        Save();
        return news;
    }

    /// <summary>The medals that this match has brought. None while the matches before it are not known.</summary>
    public Medal[] WonBy(PlayedMatch match) => _unread ? [] : [.. Medals.Where(m => ReferenceEquals(m.Won, match)).Select(m => m.Medal).Except(_told)];
    private Medal[] _told = [];

    /// <summary>Tries again what did not work before: to open the file, and to save what is not in it yet.</summary>
    public void Retry()
    {
        if (_unread) Open();
        if (Unsaved) Save();
        else if (_passing) (Troubles, _passing) = ([], false);
    }

    private void Save()
    {
        try
        {
            if (_unread) throw new IOException("Nothing is added to a file that cannot be read.");
            KeepNewer();
            _newer = 0;
            Append();
            if (_passing) (Troubles, _passing) = ([], false);
        }
        catch (Exception problem) when (Expected(problem)) { (Troubles, _passing) = ([$"Your last match could not be saved yet. The game tries again on the first screen and after the next match."], true); }
    }

    // A file from a later game is copied before it changes.
    private void KeepNewer()
    {
        if (_newer > 0 && File.Exists(_path) && NameOf($"version-{_newer}") is var copy && !File.Exists(copy)) File.Copy(_path, copy);
    }

    private void Append()
    {
        if (Path.GetDirectoryName(_path) is { Length: > 0 } folder) Directory.CreateDirectory(folder);
        Append(_path, _waiting);
        if (File.Exists(Copy)) try { Append(Copy, _waiting); } catch (Exception problem) when (Expected(problem)) { }
        _waiting.Clear();
        if (!File.Exists(Copy) || new FileInfo(Copy).Length < new FileInfo(_path).Length) CopyWhole();
    }

    private static void Append(string path, List<string> lines)
    {
        using var stream = new FileStream(path, FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.Read);
        string start = "";
        if (stream.Length == 0) start = Head + "\n";
        else
        {
            // A line that was cut off when the computer stopped must not swallow the next one.
            stream.Seek(-1, SeekOrigin.End);
            if (stream.ReadByte() != '\n') start = "\n";
        }
        stream.Seek(0, SeekOrigin.End);
        stream.Write(Encoding.UTF8.GetBytes(start + string.Concat(lines.Select(line => line + "\n"))));
        stream.Flush(true);
    }

    /// <summary>Deletes all matches, because the player wants it. Copies of damaged files stay, and one of a file from a later game is made.</summary>
    /// <returns>Whether the file is gone.</returns>
    public bool Delete()
    {
        if (_unread)
        {
            // Nobody has seen these matches, so nobody can want to delete them.
            Open();
            if (!_unread && Trouble == "") Troubles = [$"Your record could only be opened now. Nothing was deleted: look at it first."];
            return false;
        }
        try { KeepNewer(); File.Delete(_path); File.Delete(Copy); }
        catch (DirectoryNotFoundException) { }
        catch (Exception problem) when (Expected(problem)) { (Troubles, _passing) = ([$"The record could not be deleted, and nothing was changed. Close other programs that use its file, and try again."], true); return false; }
        _matches.Clear();
        _known.Clear();
        _ids.Clear();
        _waiting.Clear();
        (_tally, _medals, _newer, _unread, Troubles) = (null, null, 0, false, []);
        _passing = false;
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
