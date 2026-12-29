using Godot;
using TidebreakWars.Conquest;
using TidebreakWars.Saves;

namespace TidebreakWars.Game;

/// <summary>The war for the coast of the player: one at a time, in war.json in the game's user data folder. It is written after every step, so it can be left at any moment.</summary>
public static class Conquests
{
    private const string Own = "user://war.json", Test = "user://war-test.json";
    // Tests and development pictures never touch the war of the player.
    private static string Path => Saves.IsOwn ? Own : Test;
    private static War? _war;
    private static string? _read;

    /// <summary>The war that is going on or that has just been won, or null.</summary>
    public static War? Current
    {
        get
        {
            if (_read == Path) return _war;
            _read = Path;
            _war = Godot.FileAccess.FileExists(Path) ? War.Read(Godot.FileAccess.GetFileAsString(Path)) : null;
            if (_war == null && Godot.FileAccess.FileExists(Path))
            {
                // It stays beside the new one: nobody shall lose a war to a fault without a trace.
                GD.PushWarning("The war for the coast could not be read. It is kept as war.json.old");
                DirAccess.RenameAbsolute(ProjectSettings.GlobalizePath(Path), ProjectSettings.GlobalizePath(Path) + ".old");
            }
            return _war;
        }
    }

    public static void Set(War? war)
    {
        if (Current is { Fight: not null } old && old != war) Drop(old.Mark);
        (_war, _read) = (war, Path);
        Keep();
    }

    /// <summary>Writes it down. The new file takes the place of the old one at one blow.</summary>
    public static void Keep()
    {
        string path = ProjectSettings.GlobalizePath(Path);
        try
        {
            if (_war == null) { File.Delete(path); return; }
            File.WriteAllText(path + ".new", _war.Write());
            File.Move(path + ".new", path, true);
        }
        catch (Exception problem) when (problem is IOException or UnauthorizedAccessException) { GD.PushWarning($"The war for the coast could not be written: {problem.Message}"); }
    }

    /// <summary>For the self-test: as when the game starts anew.</summary>
    internal static void Forget() => _read = null;

    /// <summary>A match is over. If it was the fight of this round, the map changes. A match that was played once more from an old save changes nothing.</summary>
    public static bool Finish(Battle battle)
    {
        if (Current is not { Fight: not null } war || battle.Replay != null || battle.WhatIf || battle.Together != null || battle.Match.Setup.War != war.Mark || battle.Now.Winner < 0) return false;
        End(war, battle.Now.Winner == battle.Side);
        return true;
    }

    /// <summary>The fight of this round is decided, in a match or because the player gives it up.</summary>
    public static void End(War war, bool won)
    {
        int mark = war.Mark;
        war.Finish(won);
        Keep();
        Drop(mark);
    }

    // The first screen would offer to go on with a match that changes nothing any more.
    private static void Drop(int mark) { foreach (string match in Saves.Shelf.List().Where(s => s is { Trouble: SaveTrouble.None, Ended: false } && s.Head!.War == mark).Select(s => s.Head!.Match).Distinct()) Saves.End(match); }

    /// <summary>The newest save of the fight that is going on, or null: then it begins from the start.</summary>
    public static string? SaveOf(War war) => war.Fight == null ? null : Saves.Shelf.List().FirstOrDefault(s => s is { Trouble: SaveTrouble.None, Ended: false } && s.Head!.War == war.Mark)?.File;
}
