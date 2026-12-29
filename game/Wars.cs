using Godot;
using TidebreakWars.Conquest;
using TidebreakWars.Rules;
using TidebreakWars.Saves;

namespace TidebreakWars.Game;

/// <summary>The wars for the coast with friends that this computer was in: a file for each in the folder wars of the user data. Every computer of a war writes it down after each round, so whoever is there next evening can go on with it. docs/war-together.md</summary>
internal static class Wars
{
    private const string Own = "user://wars", Test = "user://wars-test"; // no text
    private const int Most = 12;
    // Tests and development pictures never touch the wars of the player.
    private static string Folder => ProjectSettings.GlobalizePath(Saves.IsOwn ? Own : Test);
    private static string FileOf(ulong war) => System.IO.Path.Combine(Folder, $"{war:x16}.json"); // no text

    /// <summary>All that can be read, the one that was played last first.</summary>
    public static IReadOnlyList<Alliance> All
    {
        get
        {
            var all = new List<Alliance>();
            try
            {
                if (!Directory.Exists(Folder)) return all;
                foreach (string file in Directory.GetFiles(Folder, "*.json").OrderByDescending(File.GetLastWriteTimeUtc))
                    if (Read(file) is { } war) all.Add(war);
            }
            catch (Exception problem) when (problem is IOException or UnauthorizedAccessException) { GD.PushWarning($"The wars together could not be read: {problem.Message}"); }
            return all;
        }
    }

    /// <summary>The one that goes on, or null.</summary>
    public static Alliance? Newest => All.FirstOrDefault(w => !w.War.Over);

    public static Alliance? Of(ulong war) => Read(FileOf(war));

    private static Alliance? Read(string file)
    {
        try
        {
            if (!File.Exists(file)) return null;
            if (Alliance.Read(File.ReadAllText(file)) is { } war) { war.CallOff(); return war; } // a round that broke off is played again
            // It stays there: nobody shall lose a war to a fault without a trace.
            GD.PushWarning($"A war together could not be read. It is kept as {System.IO.Path.GetFileName(file)}.old");
            File.Move(file, file + ".old", true); // no text
        }
        catch (Exception problem) when (problem is IOException or UnauthorizedAccessException) { GD.PushWarning($"A war together could not be read: {problem.Message}"); }
        return null;
    }

    /// <summary>Writes it down, but never over a copy in which more was fought.</summary>
    public static void Keep(Alliance war)
    {
        if (war.Rounds.Count == 0) return; // it has not begun
        try
        {
            string file = FileOf(war.Id);
            if (Read(file) is { } kept)
            {
                if (!war.IsFurther(kept)) return;
                _seen = (war.Id, war.Shared(kept));
            }
            Alliance written = Alliance.Read(war.Write())!;
            written.CallOff();
            Directory.CreateDirectory(Folder);
            File.WriteAllText(file + ".new", written.Write()); // no text
            File.Move(file + ".new", file, true); // no text
            foreach (string old in Directory.GetFiles(Folder, "*.json").OrderByDescending(File.GetLastWriteTimeUtc).Skip(Most)) File.Delete(old);
        }
        catch (Exception problem) when (problem is IOException or UnauthorizedAccessException) { GD.PushWarning($"The war together could not be written: {problem.Message}"); }
    }

    /// <summary>Another war has taken its place.</summary>
    public static void Drop(ulong war)
    {
        try { File.Delete(FileOf(war)); }
        catch (Exception problem) when (problem is IOException or UnauthorizedAccessException) { GD.PushWarning($"The war together could not be deleted: {problem.Message}"); }
    }

    /// <summary>Where everybody starts in the match of a round.</summary>
    public static MatchSetup Seats(MatchSetup match) => Alliance.Seats(MatchChoice.Near(match));

    /// <summary>For the self-test and for pictures.</summary>
    internal static void Clear() { if (!Saves.IsOwn && Directory.Exists(Folder)) Directory.Delete(Folder, true); }

    // ---- What was told already ----

    private static (ulong War, int Round) _told;
    private static (ulong War, int Changes) _seen;
    /// <summary>So many changes of the map does the player of this computer know: all before the last round, or fewer when friends have played on without him.</summary>
    public static int Seen(Alliance war) => _seen.War == war.Id ? Math.Min(_seen.Changes, war.War.Told) : war.War.Told;
    /// <summary>The news of a round are played once, also when the map is built anew.</summary>
    public static bool IsTold(Alliance war) => _told == (war.Id, war.War.Round);
    public static void Tell(Alliance war) => _told = (war.Id, war.War.Round);
}
