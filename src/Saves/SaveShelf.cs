using System.Security.Cryptography;
using TidebreakWars.Rules;

namespace TidebreakWars.Saves;

/// <summary>A save in the list: what it says about itself, or what is wrong with it.</summary>
/// <param name="File">The name of its file, without the folder.</param>
/// <param name="Head">Null when it cannot be read.</param>
/// <param name="Ended">Its match was played to its end already, so it does not count again.</param>
public sealed record SaveEntry(string File, SaveTrouble Trouble, SaveHead? Head, byte[] Picture, DateTime Changed, bool Ended = false);

/// <summary>
/// The folder with all saved matches. A save is written beside the old one and takes its place only when it is whole, so
/// whatever happens there is always a whole one. Nothing here throws; what went wrong is said in a sentence. Several
/// threads may use it at the same time.
/// </summary>
public sealed class SaveShelf(string folder, string game, string build)
{
    public const string Ending = ".tidesave";
    /// <summary>How many saves by itself there are. The oldest makes room for the next.</summary>
    public const int Autos = 5;
    private const int MostEnded = 500;
    private const long Largest = 1 << 29;
    private const string Quick = "quick" + Ending, KeyFile = "key", EndedFile = "ended.txt", ReachedFile = "reached.txt";

    private readonly Lock _lock = new();
    private byte[]? _key;
    private long _number; // of the newest save that this game has made

    internal static bool Expected(Exception problem) => problem is IOException or UnauthorizedAccessException or NotSupportedException or ArgumentException or System.Security.SecurityException;

    /// <summary>The sentence for the player about a save that cannot be loaded.</summary>
    /// <param name="head">What is known of it.</param>
    public string Say(SaveTrouble trouble, SaveHead? head = null) => trouble switch
    {
        SaveTrouble.None => "",
        SaveTrouble.Gone => "This save is not there any more.",
        SaveTrouble.NoSave => "This file is not a saved match.",
        SaveTrouble.Damaged => "This save is damaged and cannot be loaded.",
        SaveTrouble.OtherVersion when head is { Game: var old } && old != "" && old != game => $"This save is from version {old}. It does not work in version {game}.",
        SaveTrouble.OtherVersion => "This save is from another version of the game. A match can only go on in the version it was saved in.",
        SaveTrouble.Foreign => "This save is from another computer.",
        _ => "This save cannot be opened now. Close other programs that use its file, and try again.",
    };

    /// <summary>A number for a match that begins now.</summary>
    public static string NewMatch() => Convert.ToHexString(RandomNumberGenerator.GetBytes(12));

    // The seal of this installation: drawn by chance, so it says nothing about anybody. Whoever moves the whole folder to a new computer takes it along.
    private byte[] Key()
    {
        if (_key != null) return _key;
        string path = Path.Combine(folder, KeyFile);
        for (int tries = 0; ; tries++)
        {
            bool there = File.Exists(path);
            if (there && Read() is { Length: 32 } found) return _key = found;
            // A second game that starts at the same moment may be just writing it.
            if (there && tries < 5) { Thread.Sleep(20); continue; }
            Directory.CreateDirectory(folder);
            byte[] fresh = RandomNumberGenerator.GetBytes(32);
            if (there) { Put(KeyFile, fresh); continue; } // broken: it is no use to anybody
            // Only one of two games can create a file. Moving one there without replacing looks first and moves then, so both could do it.
            try { using var stream = new FileStream(path, FileMode.CreateNew, FileAccess.Write, FileShare.Read); stream.Write(fresh); stream.Flush(true); }
            catch (IOException) when (File.Exists(path)) { }
        }

        byte[]? Read()
        {
            try { return File.ReadAllBytes(path); }
            catch (IOException) when (File.Exists(path)) { return null; } // Windows, while the other game writes
        }
    }

    /// <summary>Puts a file in its place at one blow.</summary>
    private void Put(string name, byte[] bytes) => Put(folder, name, bytes);

    internal static void Put(string folder, string name, byte[] bytes)
    {
        Directory.CreateDirectory(folder);
        string path = Path.Combine(folder, name), fresh = $"{path}.{Convert.ToHexString(RandomNumberGenerator.GetBytes(4))}.new";
        try
        {
            using (var stream = new FileStream(fresh, FileMode.CreateNew, FileAccess.Write, FileShare.None))
            {
                stream.Write(bytes);
                stream.Flush(true);
            }
            File.Move(fresh, path, true);
        }
        finally { try { File.Delete(fresh); } catch (Exception problem) when (Expected(problem)) { } }
    }

    /// <summary>Saves a match. It takes a moment, so call it beside the drawing.</summary>
    /// <param name="head">The version, the build and the time are filled in here.</param>
    /// <param name="spare">A file that stays as it is: the save that is being loaded just now.</param>
    /// <returns>A sentence about what went wrong, or null.</returns>
    public string? Save(SaveHead head, ReadOnlySpan<byte> picture, byte[] match, byte[] screen, string? spare = null) => Save(head, picture, Packed.Of(match), screen, spare);

    /// <summary>The same for a match that is packed already.</summary>
    public string? Save(SaveHead head, ReadOnlySpan<byte> picture, Packed match, byte[] screen, string? spare = null)
    {
        try
        {
            head = head with { Game = game, Build = build, Saved = DateTime.UtcNow, Name = Clean(head.Name) };
            byte[] key;
            lock (_lock)
            {
                key = Key();
                _number = Math.Min(SaveHead.MostNumber - 1, List().Max(e => e.Head?.Number) is { } last ? Math.Max(last, _number) : _number) + 1;
                head = head with { Number = _number };
            }
            // Packing takes the longest. Meanwhile others can use the shelf: the list of saves is read by the menu.
            byte[] file = SaveFile.Pack(head, picture, match, screen, key);
            lock (_lock)
            {
                Put(head.Kind switch { SaveKind.Quick => Quick, SaveKind.Auto => NextAuto(head.Match, spare), _ => FileOf(head.Name) }, file);
                Reach(head.Match, head.Tick, head.WentBack);
            }
            return null;
        }
        catch (Exception problem) when (Expected(problem))
        {
            bool full = (problem.HResult & 0xFFFF) is 28 or 112 or 39; // on Linux and Mac, and on Windows
            return full ? "Not saved: the disk is full." : "The match could not be saved: its folder cannot be written to. Your older saves are whole.";
        }
    }

    /// <summary>A name as it is kept: one line, not too long.</summary>
    public static string Clean(string name)
    {
        name = string.Concat(name.Where(c => !char.IsControl(c) && !char.IsSurrogate(c))).Trim();
        return name.Length <= 40 ? name : name[..40].TrimEnd();
    }

    /// <summary>The save with a name, which a new one with the same name replaces, or null.</summary>
    public SaveEntry? Named(string name) => List().FirstOrDefault(e => e.Head is { Kind: SaveKind.Named } head && string.Equals(head.Name, Clean(name), StringComparison.CurrentCultureIgnoreCase));

    // The name of the player is in the file and not in its name: not every name can be one.
    private string FileOf(string name)
    {
        if (Named(name) is { } old) return old.File;
        string plain = $"match-{DateTime.UtcNow:yyyyMMdd-HHmmss}", free = plain + Ending;
        for (int n = 2; File.Exists(Path.Combine(folder, free)); n++) free = $"{plain}-{n}{Ending}";
        return free;
    }

    // First a file that is free or broken. Then the oldest of those that nobody misses: another save by itself of the same match
    // is newer, or the match is over. So a match that was left a while ago is not pushed out by one that goes on for long.
    private string NextAuto(string match, string? spare)
    {
        string[] ended;
        try { ended = EndedMatches(); } catch (Exception problem) when (Expected(problem)) { ended = []; }
        SaveEntry[] all = [.. Enumerable.Range(1, Autos).Select(n => Look($"auto-{n}{Ending}"))];
        SaveEntry[] whole = [.. all.Where(e => e is { Trouble: SaveTrouble.None, Head: not null })];
        return all.Where(e => e.File != spare).MinBy(e => e switch
        {
            { Trouble: SaveTrouble.Unreadable } => (4, 0L),
            { Trouble: not SaveTrouble.None } => (0, 0L),
            _ when ended.Contains(e.Head!.Match) || whole.Any(o => o.Head!.Match == e.Head.Match && o.Head.Number > e.Head.Number) => (1, e.Head.Number),
            _ when e.Head.Match == match => (2, e.Head.Number),
            _ => (3, e.Head.Number),
        })!.File;
    }

    private SaveEntry Look(string name)
    {
        string path = Path.Combine(folder, name);
        try
        {
            if (!File.Exists(path)) return new SaveEntry(name, SaveTrouble.Gone, null, [], default);
            DateTime changed = File.GetLastWriteTimeUtc(path);
            using var file = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
            (SaveTrouble trouble, SaveHead? head, byte[] picture) = SaveFile.Front(file);
            if (trouble == SaveTrouble.None && (head!.Build != build || MapFile.IsGone(head.Map))) trouble = SaveTrouble.OtherVersion;
            return new SaveEntry(name, trouble, head, picture, changed);
        }
        catch (Exception problem) when (Expected(problem)) { return new SaveEntry(name, SaveTrouble.Unreadable, null, [], default); }
    }

    /// <summary>All saves, the newest first. Only the beginning of each file is read, so damage further on shows when it is loaded.</summary>
    public SaveEntry[] List()
    {
        lock (_lock)
        {
            try
            {
                if (!Directory.Exists(folder)) return [];
                HashSet<string> ended = [];
                // Neither of the two may keep the saves from the player: the folder can be one that nobody may write to.
                try { ended.UnionWith(EndedMatches()); } catch (Exception problem) when (Expected(problem)) { }
                try { foreach (string left in Directory.GetFiles(folder, "*.new")) if (File.GetLastWriteTimeUtc(left) < DateTime.UtcNow.AddHours(-1)) File.Delete(left); } // from a game that was stopped while it wrote
                catch (Exception problem) when (Expected(problem)) { }
                SaveEntry[] all = [.. Directory.GetFiles(folder, "*" + Ending).Select(path => Look(Path.GetFileName(path))).Where(e => e.Trouble != SaveTrouble.Gone)
                    .Select(e => e with { Ended = e.Head is { } head && ended.Contains(head.Match) })];
                return [.. all.OrderByDescending(NumberOf).ThenByDescending(e => e.Head?.Saved ?? e.Changed).ThenBy(e => e.File, StringComparer.Ordinal)];

                // One that cannot be read stands where its file belongs by the time.
                long NumberOf(SaveEntry entry) => entry.Head is { } head ? head.Number : all.Max(e => e.Head is { } other && other.Saved <= entry.Changed ? other.Number : 0);
            }
            catch (Exception problem) when (Expected(problem)) { return []; }
        }
    }

    /// <summary>The save to go on with: the newest one that can be loaded and whose match has no winner yet.</summary>
    public SaveEntry? Newest() => List().FirstOrDefault(e => e.Trouble == SaveTrouble.None && !e.Ended);

    public SaveEntry? QuickSave() => List().FirstOrDefault(e => e.File == Quick);

    /// <summary>Opens a save. It takes a moment, so call it beside the drawing.</summary>
    /// <returns>What is wrong with it and its head as far as that is known, or its parts. The head counts how often the player went back.</returns>
    /// <param name="reached">The tick that the player has reached in the match that runs now, if it is the same one.</param>
    public (string? Wrong, SaveHead Head, byte[] Match, byte[] Screen) Open(string name, string? running = null, int reached = 0)
    {
        lock (_lock)
        {
            try
            {
                string path = Path.Combine(folder, Path.GetFileName(name));
                if (!File.Exists(path)) return Not(SaveTrouble.Gone);
                if (new FileInfo(path).Length > Largest) return Not(SaveTrouble.NoSave);
                (SaveTrouble trouble, SaveHead? head, byte[] match, byte[] screen) = SaveFile.Open(File.ReadAllBytes(path), Key(), build);
                if (trouble != SaveTrouble.None) return Not(trouble, Look(name).Head);
                // Whoever has been further in this match goes back now.
                (int furthest, int times) = Reached(head!.Match);
                furthest = List().Where(e => e.Head?.Match == head.Match).Select(e => e.Head!.Tick).Append(furthest).Max();
                if (running == head.Match) furthest = Math.Max(furthest, reached);
                times = Math.Max(times, head.WentBack) + (furthest > head.Tick ? 1 : 0);
                Reach(head.Match, furthest, times);
                return (null, head with { WentBack = times }, match, screen);
            }
            catch (Exception problem) when (Expected(problem)) { return Not(SaveTrouble.Unreadable); }
        }

        (string?, SaveHead, byte[], byte[]) Not(SaveTrouble trouble, SaveHead? head = null) => (Say(trouble, head), head ?? new SaveHead(), [], []);
    }

    /// <summary>
    /// The state of a match in its newest save that is not later than a tick, or null. Only to look at: nobody goes back to it, so it counts for nothing.
    /// It takes a moment, so call it beside the drawing.
    /// </summary>
    /// <param name="fits">Whoever went back to an older save has others that belong to the way he left: they are passed over.</param>
    public byte[]? Before(string match, int tick, Func<byte[], bool>? fits = null)
    {
        lock (_lock)
        {
            try
            {
                foreach (SaveEntry entry in List().Where(e => e.Trouble == SaveTrouble.None && e.Head!.Match == match && e.Head.Tick <= tick).OrderByDescending(e => e.Head!.Tick))
                {
                    (SaveTrouble trouble, _, byte[] state, _) = SaveFile.Open(File.ReadAllBytes(Path.Combine(folder, entry.File)), Key(), build);
                    if (trouble == SaveTrouble.None && fits?.Invoke(state) != false) return state;
                }
                return null;
            }
            catch (Exception problem) when (Expected(problem)) { return null; }
        }
    }

    /// <summary>Deletes a save, because the player wants it.</summary>
    /// <returns>Whether it is gone.</returns>
    public bool Delete(string name)
    {
        lock (_lock)
        {
            try { File.Delete(Path.Combine(folder, Path.GetFileName(name))); return true; }
            catch (DirectoryNotFoundException) { return true; }
            catch (Exception problem) when (Expected(problem)) { return false; }
        }
    }

    /// <summary>A match is over. Its saves by itself are deleted, and those that the player made stay, but nobody is asked to go on with them.</summary>
    public void End(string match)
    {
        lock (_lock)
        {
            try { Put(EndedFile, System.Text.Encoding.ASCII.GetBytes(string.Join("\n", EndedMatches().Where(m => m != match).TakeLast(MostEnded - 1).Append(match)))); }
            catch (Exception problem) when (Expected(problem)) { }
            foreach (SaveEntry entry in List()) if (entry.Head is { Kind: SaveKind.Auto } head && head.Match == match) Delete(entry.File);
        }
    }

    // How far each match has come and how often somebody went back in it. The saves alone do not know: the player may delete them.
    private Dictionary<string, (int Tick, int Times)> AllReached()
    {
        var all = new Dictionary<string, (int, int)>();
        string path = Path.Combine(folder, ReachedFile);
        if (File.Exists(path) && new FileInfo(path).Length < 1 << 20)
            foreach (string line in File.ReadAllLines(path))
                if (line.Split(' ') is [var match, var tick, var times] && int.TryParse(tick, out int t) && int.TryParse(times, out int n) && t >= 0 && n >= 0) all[match] = (t, n);
        return all;
    }

    private (int Tick, int Times) Reached(string match)
    {
        try { return AllReached().GetValueOrDefault(match); }
        catch (Exception problem) when (Expected(problem)) { return default; }
    }

    private void Reach(string match, int tick, int times)
    {
        try
        {
            Dictionary<string, (int Tick, int Times)> all = AllReached();
            (int Tick, int Times) old = all.GetValueOrDefault(match), now = (Math.Max(old.Tick, tick), Math.Max(old.Times, times));
            if (now == old) return;
            all.Remove(match);
            Put(ReachedFile, System.Text.Encoding.ASCII.GetBytes(string.Join("\n", all.Select(a => (a.Key, a.Value)).TakeLast(MostEnded - 1).Append((match, now)).Select(a => $"{a.Item1} {a.Item2.Tick} {a.Item2.Times}"))));
        }
        catch (Exception problem) when (Expected(problem)) { } // the save itself is there, and that is what counts
    }

    private string[] EndedMatches()
    {
        string path = Path.Combine(folder, EndedFile);
        return File.Exists(path) && new FileInfo(path).Length < 1 << 20 ? File.ReadAllText(path).Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries) : [];
    }
}
