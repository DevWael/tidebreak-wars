using TidebreakWars.Rules;

namespace TidebreakWars.Saves;

/// <summary>A replay in the list.</summary>
/// <param name="File">The name of its file, without the folder.</param>
/// <param name="Head">Null when it cannot be read.</param>
public sealed record ReplayEntry(string File, SaveTrouble Trouble, ReplayHead? Head, bool Locked, DateTime Changed);

/// <summary>
/// The folder with the replays: the last 20 matches, and those that the player has locked. The lock is in the name of the
/// file, so it is set at one blow. Nothing here throws. Several threads may use it at the same time.
/// </summary>
public sealed class ReplayShelf(string folder, string game, string build)
{
    public const string Ending = ".tidereplay", Lock = ".locked";
    /// <summary>How many are kept by themselves. Locked ones come on top.</summary>
    public const int Most = 20;
    /// <summary>A match that was left sooner than this is not kept, or a few false starts would push out real matches.</summary>
    public const int Shortest = Chronicle.Minute;
    private const long Largest = 1 << 28;

    private readonly System.Threading.Lock _door = new();
    private long _number;

    private static bool IsLocked(string name) => name.EndsWith(Lock + Ending, StringComparison.Ordinal);

    /// <summary>Keeps a match that has just ended or was left, and lets the oldest go. It takes a moment, so call it beside the drawing.</summary>
    /// <returns>What went wrong, for builders, or null.</returns>
    public string? Keep(ReplayHead head, Tape tape)
    {
        if (head.Result == ReplayResult.Left && head.Ticks < Shortest) return null;
        lock (_door)
        {
            try
            {
                // A match that was left and goes on later is one replay. When the player went back to an earlier moment, an end that was
                // decided stays beside the new one. One that he only left goes: who loads his quick save ten times has one match, not eleven.
                List<ReplayEntry> part = [], gone = [];
                ReplayEntry[] all = List();
                foreach (ReplayEntry entry in all.Where(e => e.Trouble == SaveTrouble.None && e.Head!.Match == head.Match))
                {
                    if (Open(entry.File).Tape is not { } older) continue;
                    if (tape.GoesOnFrom(older)) part.Add(entry);
                    else if (entry is { Locked: false, Head.Result: ReplayResult.Left } && !older.GoesOnFrom(tape)) gone.Add(entry);
                    else if (older.GoesOnFrom(tape)) return null; // all of it is there already
                }
                _number = Math.Max(_number, all.Max(e => e.Head?.Number) ?? 0) + 1;
                head = head with { Game = game, Build = build, Played = DateTime.UtcNow, Number = _number };
                string ending = part.Any(e => e.Locked) ? Lock + Ending : Ending, start = $"replay-{DateTime.UtcNow:yyyyMMdd-HHmmss}", plain = start;
                for (int n = 2; File.Exists(Path.Combine(folder, plain + Ending)) || File.Exists(Path.Combine(folder, plain + Lock + Ending)); n++) plain = $"{start}-{n}"; // free with and without a lock
                SaveShelf.Put(folder, plain + ending, ReplayFile.Pack(head, tape));
                foreach (ReplayEntry old in part.Concat(gone)) Delete(old.File);
                foreach (ReplayEntry old in List().Where(e => !e.Locked).Skip(Most)) Delete(old.File);
                return null;
            }
            catch (Exception problem) when (SaveShelf.Expected(problem) || problem is ArgumentException) { return $"The replay was not kept: {problem.Message}"; }
        }
    }

    /// <summary>All replays, the newest first. Only the beginning of each file is read.</summary>
    public ReplayEntry[] List()
    {
        lock (_door)
        {
            try
            {
                if (!Directory.Exists(folder)) return [];
                try { foreach (string left in Directory.GetFiles(folder, "*.new")) if (File.GetLastWriteTimeUtc(left) < DateTime.UtcNow.AddHours(-1)) File.Delete(left); } // from a game that was stopped while it wrote
                catch (Exception problem) when (SaveShelf.Expected(problem)) { }
                ReplayEntry[] all = [.. Directory.GetFiles(folder, "*" + Ending).Select(path => Look(Path.GetFileName(path)))];
                return [.. all.OrderByDescending(NumberOf).ThenByDescending(e => e.Head?.Played ?? e.Changed).ThenBy(e => e.File, StringComparer.Ordinal)];

                // One that cannot be read stands where its file belongs by the time.
                long NumberOf(ReplayEntry entry) => entry.Head is { } head ? head.Number : all.Max(e => e.Head is { } other && other.Played <= entry.Changed ? other.Number : 0);
            }
            catch (Exception problem) when (SaveShelf.Expected(problem)) { return []; }
        }
    }

    private ReplayEntry Look(string name)
    {
        string path = Path.Combine(folder, name);
        try
        {
            DateTime changed = File.GetLastWriteTimeUtc(path);
            using var file = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
            (SaveTrouble trouble, ReplayHead? head) = ReplayFile.Front(file);
            if (trouble == SaveTrouble.None && (head!.Build != build || MapFile.IsGone(head.Map))) trouble = SaveTrouble.OtherVersion;
            return new ReplayEntry(name, trouble, head, IsLocked(name), changed);
        }
        catch (Exception problem) when (SaveShelf.Expected(problem)) { return new ReplayEntry(name, SaveTrouble.Unreadable, null, IsLocked(name), default); }
    }

    /// <summary>Opens a replay. It takes a moment, so call it beside the drawing.</summary>
    public (SaveTrouble Trouble, ReplayHead? Head, Tape? Tape) Open(string name)
    {
        lock (_door)
        {
            try
            {
                string path = Path.Combine(folder, Path.GetFileName(name));
                if (!File.Exists(path)) return (SaveTrouble.Gone, null, null);
                if (new FileInfo(path).Length > Largest) return (SaveTrouble.NoSave, null, null);
                return ReplayFile.Open(File.ReadAllBytes(path), build);
            }
            catch (Exception problem) when (SaveShelf.Expected(problem)) { return (SaveTrouble.Unreadable, null, null); }
        }
    }

    /// <summary>Locks a replay, so that it is never pushed out, or lets it go again.</summary>
    /// <returns>The new name of its file, or null when that did not work.</returns>
    public string? SetLock(string name, bool on)
    {
        lock (_door)
        {
            name = Path.GetFileName(name);
            if (IsLocked(name) == on) return name;
            string other = on ? name[..^Ending.Length] + Lock + Ending : name[..^(Lock.Length + Ending.Length)] + Ending;
            try { File.Move(Path.Combine(folder, name), Path.Combine(folder, other)); return other; }
            catch (Exception problem) when (SaveShelf.Expected(problem)) { return null; }
        }
    }

    /// <summary>Deletes a replay.</summary>
    /// <returns>Whether it is gone.</returns>
    public bool Delete(string name)
    {
        lock (_door)
        {
            try { File.Delete(Path.Combine(folder, Path.GetFileName(name))); return true; }
            catch (DirectoryNotFoundException) { return true; }
            catch (Exception problem) when (SaveShelf.Expected(problem)) { return false; }
        }
    }
}
