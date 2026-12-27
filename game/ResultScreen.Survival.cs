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
        Menu.Heading(words, P(wave.Survived, $"wave survived", $"waves survived"), 26);
        int best = Record.Best.WavesOf(Records.Book.Matches, battle.Match.Setup.Map, $"{battle.Level}", battle.Match.Players.Length > 2, battle.Match.UnlimitedMoney);
        string about = Settings.Recording == Recording.Off ? T($"A victory needs {Survival.Goal}") : battle.WentBack > 0 ? best == 0 ? T("You loaded an earlier moment, so it does not count as your best") : T($"You loaded an earlier moment, so your best stays {best}") : T($"Your best on {MatchChoice.NameOf(battle.Level)} here is {best}. A victory needs {Survival.Goal}");
        Menu.Words(words, about, 19, new Color("d3e2ea"));
    }

    private static string ReasonOf(WaveView wave) => wave.Won
        ? wave.Survived > Survival.Goal ? P(wave.Survived, $"You survived {wave.Survived} waves", $"You survived {wave.Survived} waves") : P(Survival.Goal, $"You held out against all {Survival.Goal} waves", $"You held out against all {Survival.Goal} waves")
        : T($"Wave {wave.Wave} destroyed your base");

    private string TipOf(WaveView wave, Snapshot now)
    {
        if (wave.Won) return battle.Level < BotLevel.Admiral ? T($"Well done. Try {MatchChoice.NameOf(battle.Level + 1)}.") : T("Perfect. How far can you go?");
        if (wave.Wave <= 5) return T("Build turrets where the first waves come from.");
        if (wave.Groups.Any(g => g.Kind == WaveKind.Air) && wave.Wave <= 12) return T("Build anti-air before wave 9.");
        if (now.LostInBattle[Sides.Own] < wave.Wave * 2) return T("Turrets are not enough. Build more units.");
        return T("Use the breaks: repair, and build turrets.");
    }
}
