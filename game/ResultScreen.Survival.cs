using Godot;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

// What the result of a match of survival says: how many waves, and what to do better against the next ones.
public sealed partial class ResultScreen
{
    private void AddWaves(VBoxContainer into, WaveView wave)
    {
        HBoxContainer row = Menu.Row(into, 14);
        row.Name = "Waves";
        row.Alignment = BoxContainer.AlignmentMode.Center;
        Menu.Heading(row, $"{wave.Survived}", 58, Menu.Gold);
        VBoxContainer words = Menu.Column(row, 0);
        words.SizeFlagsVertical = SizeFlags.ShrinkCenter;
        Menu.Heading(words, wave.Survived == 1 ? "wave survived" : "waves survived", 26);
        int best = Record.Best.WavesOf(Records.Book.Matches, battle.Match.Setup.Map, $"{battle.Level}", battle.Match.Players.Length > 2, battle.Match.UnlimitedMoney);
        string about = Settings.Recording == Recording.Off ? $"A victory needs {Survival.Goal}" : battle.WentBack > 0 ? $"You loaded an earlier moment, so {(best == 0 ? "it does not count as your best" : $"your best stays {best}")}" : $"Your best on {battle.Level} here is {best}. A victory needs {Survival.Goal}";
        Menu.Words(words, about, 19, new Color("d3e2ea"));
    }

    private static string ReasonOf(WaveView wave) => wave.Won
        ? wave.Survived > Survival.Goal ? $"You survived {wave.Survived} waves" : $"You held out against all {Survival.Goal} waves"
        : $"Wave {wave.Wave} destroyed your base";

    private string TipOf(WaveView wave, Snapshot now)
    {
        if (wave.Won) return battle.Level < BotLevel.Admiral ? $"Well done. Try {battle.Level + 1}." : "Perfect. How far can you go?";
        if (wave.Wave <= 5) return "Build turrets where the first waves come from.";
        if (wave.Groups.Any(g => g.Kind == WaveKind.Air) && wave.Wave <= 12) return "Build anti-air before wave 9.";
        if (now.LostInBattle[Sides.Own] < wave.Wave * 2) return "Turrets are not enough. Build more units.";
        return "Use the breaks: repair, and build turrets.";
    }
}
