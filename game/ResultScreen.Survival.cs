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
        ? wave.Survived > Survival.Goal ? $"You held out against {Survival.Goal} waves, and then against {wave.Survived - Survival.Goal} more" : $"You held out against all {Survival.Goal} waves"
        : $"Wave {wave.Wave} took your last headquarters and factory";

    private string TipOf(WaveView wave, Snapshot now)
    {
        if (wave.Won) return battle.Level < BotLevel.Admiral ? $"The shore is safe. On {battle.Level + 1} the waves are larger and come sooner." : "Nobody holds a shore better than you. How far do you get when you go on?";
        if (wave.Wave <= 5) return "The first waves are small: some turrets at the gate and a barracks hold them. Look at the panel of the waves: it says from which side they come.";
        if (wave.Groups.Any(g => g.Kind == WaveKind.Air) && wave.Wave <= 12) return "Wave after wave brings more aircraft. Build an air defence beside your power plants before the ninth wave.";
        if (now.LostInBattle[Sides.Own] < wave.Wave * 2) return "You had few units to lose. Turrets alone do not hold for long: keep two factories busy, and an army in the middle that goes to the side where they come.";
        return "Use the breaks: repair what is damaged, collect the wrecks of the last wave, and put new turrets on the side from which the next one comes.";
    }
}
