using Godot;
using TidebreakWars.Film;
using TidebreakWars.Together;
using Turn = TidebreakWars.Film.Turn;

namespace TidebreakWars.Game;

/// <summary>The evenings with friends that this computer was in: a file for each in the folder evenings of the user data. So the next evening knows who won the last one. docs/evening.md</summary>
internal static class Evenings
{
    private const string Own = "user://evenings", Test = "user://evenings-test"; // no text
    private const int Most = 60;
    private static string Folder => ProjectSettings.GlobalizePath(Saves.IsOwn ? Own : Test); // tests and pictures never touch those of the player
    private static string FileOf(ulong id) => System.IO.Path.Combine(Folder, $"{id:x16}.json"); // no text
    public static long Now => (long)Time.GetUnixTimeFromSystem();

    private static List<Evening>? _all;

    /// <summary>All that can be read, the last one first.</summary>
    public static IReadOnlyList<Evening> All
    {
        get
        {
            if (_all != null) return _all;
            _all = [];
            try { if (Directory.Exists(Folder)) foreach (string file in Directory.GetFiles(Folder, "*.json")) if (Evening.Read(File.ReadAllText(file)) is { } one) _all.Add(one); }
            catch (Exception problem) when (problem is IOException or UnauthorizedAccessException) { GD.PushWarning($"The evenings could not be read: {problem.Message}"); }
            _all.Sort((a, b) => b.Last.CompareTo(a.Last));
            return _all;
        }
    }

    public static void Keep(Evening evening)
    {
        if (evening.IsEmpty) return;
        IReadOnlyList<Evening> all = All;
        if (all.Any(e => ReferenceEquals(e, evening))) return;
        _all = [evening, .. all.Where(e => e.Id != evening.Id)];
        try
        {
            Directory.CreateDirectory(Folder);
            string file = FileOf(evening.Id);
            File.WriteAllText(file + ".new", evening.Write()); // no text
            File.Move(file + ".new", file, true); // no text
            foreach (Evening old in _all.Skip(Most)) File.Delete(FileOf(old.Id));
        }
        catch (Exception problem) when (problem is IOException or UnauthorizedAccessException) { GD.PushWarning($"The evening could not be written: {problem.Message}"); }
    }

    /// <summary>Who won the last evening on which at least two of these friends played, before the one of tonight.</summary>
    public static ulong[] LastWinners(IReadOnlyCollection<ulong> here, Evening? tonight) => All.FirstOrDefault(e => e.Id != tonight?.Id && e.Friends.Count(f => here.Contains(f.Key)) > 1)?.Winners ?? [];

    /// <summary>The greatest moment of a match for its evening: the one that is worth the most. The last blow is none, for every match has one.</summary>
    public static Peak? PeakOf(Story story, Func<int, ulong> winnerOf)
    {
        Turn[] all = [.. story.Turns().Where(t => t.Kind != TurnKind.End && t.Kind != TurnKind.FirstFight)];
        return all.Length == 0 ? null : all.MaxBy(t => t.Worth) is var best ? new Peak(best.Tick, (int)best.Kind, best.X, best.Y, best.Worth, best.Side < 0 ? 0 : winnerOf(best.Side)) : null;
    }

    /// <summary>For the self-test and for pictures.</summary>
    internal static void Clear() { _all = null; if (!Saves.IsOwn && Directory.Exists(Folder)) Directory.Delete(Folder, true); }
}
