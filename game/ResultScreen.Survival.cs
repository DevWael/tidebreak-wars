using Godot;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

// What the result of a match of survival says: how many waves, and the best so far.
public sealed partial class ResultScreen
{
    private void AddWaves(BoxContainer into, WaveView wave)
    {
        HBoxContainer row = Menu.Row(into, 14);
        row.Name = "Waves";
        row.Alignment = BoxContainer.AlignmentMode.Center;
        Menu.Heading(row, $"{wave.Survived}", Kit.Great);
        VBoxContainer words = Menu.Column(row, 0);
        words.SizeFlagsVertical = SizeFlags.ShrinkCenter;
        Menu.Heading(words, P(wave.Survived, $"wave survived", $"waves survived"), Kit.Title);
        if (battle.Match.IsShared)
        {
            int most = Math.Max(SharedBest.Of(battle.Match), battle.Together != null ? wave.Survived : 0);
            Menu.Words(words, most > 0 ? T($"Best together: {most}") : wave.Won ? "" : T($"A victory needs {Survival.Goal}"), Kit.Small, Kit.Quiet);
            return;
        }
        int best = Record.Best.WavesOf(Records.Book.Matches, battle.Match.Setup.Map, $"{battle.Level}", battle.Match.Players.Length > 2, battle.Match.UnlimitedMoney);
        string about = Settings.Recording == Recording.Off ? wave.Won ? "" : T($"A victory needs {Survival.Goal}") : battle.WentBack > 0 ? best == 0 ? T("You loaded an earlier moment, so it does not count as your best") : T($"You loaded an earlier moment, so your best stays {best}") : wave.Won ? T($"Your best on {MatchChoice.NameOf(battle.Level)} here is {best}") : T($"Your best on {MatchChoice.NameOf(battle.Level)} here is {best}. A victory needs {Survival.Goal}");
        if (about != "") Menu.Words(words, about, Kit.Small, Kit.Quiet);
    }

    /// <summary>What each of several persons did: units beaten and lost, sides that were his in beaten waves, and what he gave to friends.</summary>
    private void AddShares(VBoxContainer into, SharedView shared, bool tight)
    {
        World world = battle.Match.World;
        var table = new GridContainer { Columns = 6, Name = "Shares", SizeFlagsHorizontal = SizeFlags.ShrinkCenter }; // no text
        table.AddThemeConstantOverride("h_separation", tight ? 22 : 34);
        table.AddThemeConstantOverride("v_separation", tight ? 2 : 6);
        into.AddChild(table);
        table.AddChild(new Control());
        table.AddChild(new Control());
        foreach (string head in (ReadOnlySpan<string>)[T("Destroyed", "units"), T("Lost", "units"), T("Sides held"), T("Given")]) Cell(Menu.Tag(table, head, Kit.Quiet));
        for (int p = 0; p < battle.Match.Players.Length - 1; p++)
        {
            if (Sides.NationOf(p) is { } nation) table.AddChild(new PauseScreen.FlagFrame(nation) { CustomMinimumSize = new Vector2(36, 24), SizeFlagsVertical = SizeFlags.ShrinkCenter }); else table.AddChild(new Control());
            Label name = Menu.Heading(table, Sides.PlayerName(p), Kit.Text, Sides.Ink(Sides.ColourOf(p)));
            name.HorizontalAlignment = HorizontalAlignment.Left;
            foreach (int number in (ReadOnlySpan<int>)[world.Beaten[p], world.Losses[p], shared.Held[p], shared.Gave[p]]) Cell(Menu.Words(table, $"{number:N0}", Kit.Text, Menu.Ink, Look.Strong));
        }

        static void Cell(Label label) => (label.HorizontalAlignment, label.SizeFlagsHorizontal) = (HorizontalAlignment.Center, SizeFlags.ExpandFill);
    }

    private static string ReasonOf(WaveView wave, bool sold) => !wave.Won && (sold || !wave.Fights) ? LostBase // no wave was there: he sold it, or somebody who was left over took it
        : wave.Won
        ? wave.Survived > Survival.Goal ? P(wave.Survived, $"You survived {wave.Survived} waves", $"You survived {wave.Survived} waves") : P(Survival.Goal, $"You held out against all {Survival.Goal} waves", $"You held out against all {Survival.Goal} waves")
        : wave.Shared != null ? T($"Wave {wave.Wave} destroyed your last base") : T($"Wave {wave.Wave} destroyed your base");
}
