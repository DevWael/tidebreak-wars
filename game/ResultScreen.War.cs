using Godot;

namespace TidebreakWars.Game;

// The result of a round of the war for the coast with friends: what each of them did. docs/war-together.md
public sealed partial class ResultScreen
{
    private void AddDeeds(VBoxContainer into, bool tight)
    {
        var table = new GridContainer { Columns = 4, Name = "Deeds", SizeFlagsHorizontal = SizeFlags.ShrinkCenter }; // no text
        table.AddThemeConstantOverride("h_separation", tight ? 26 : 40);
        table.AddThemeConstantOverride("v_separation", tight ? 1 : 5);
        into.AddChild(table);
        table.AddChild(new Control());
        table.AddChild(new Control());
        foreach (string head in (ReadOnlySpan<string>)[T("Destroyed", "units"), T("Lost", "units")]) Menu.Tag(table, head, Kit.Quiet).HorizontalAlignment = HorizontalAlignment.Center;
        int[] ours = Sides.PlayersOf(Sides.Own);
        int most = ours.Max(p => battle.Match.World.Beaten[p]);
        foreach (int p in ours)
        {
            if (Sides.NationOf(p) is { } nation) table.AddChild(new PauseScreen.FlagFrame(nation) { CustomMinimumSize = new Vector2(36, 24), SizeFlagsVertical = SizeFlags.ShrinkCenter }); else table.AddChild(new Control());
            Menu.Heading(table, Sides.PlayerName(p), Kit.Text, Sides.Ink(Sides.ColourOf(p))).CustomMinimumSize = new Vector2(150, 0);
            int beaten = battle.Match.World.Beaten[p];
            Menu.Words(table, $"{beaten:N0}", Kit.Text, beaten == most && most > 0 && ours.Length > 1 ? Menu.Gold : Menu.Ink, Look.Strong).HorizontalAlignment = HorizontalAlignment.Center; // no text
            Menu.Words(table, $"{battle.Match.World.Losses[p]:N0}", Kit.Text, Menu.Ink, Look.Strong).HorizontalAlignment = HorizontalAlignment.Center; // no text
        }
    }
}
