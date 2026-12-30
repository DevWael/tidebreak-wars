using Godot;
using TidebreakWars.Conquest;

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
            Menu.Words(table, $"{beaten:N0}", Kit.Text, beaten == most && most > 0 && ours.Length > 1 ? Kit.Rest : Kit.Quiet, Look.Strong).HorizontalAlignment = HorizontalAlignment.Center; // no text
            Menu.Words(table, $"{battle.Match.World.Losses[p]:N0}", Kit.Text, Menu.Ink, Look.Strong).HorizontalAlignment = HorizontalAlignment.Center; // no text
        }
    }

    /// <summary>He remembers the war: the first region that he lost, the second one, that he is winning, and the end. After that he says what he always says.</summary>
    private string WarWord(Battle.Speech speech)
    {
        if (Conquests.Current is not { Fight: null } war || battle.Together != null || battle.Replay != null || !war.HasMark(battle.Match.Setup.War)) return "";
        int power = Array.FindIndex(war.Powers, 1, p => p.Country == speech.Commander.Country);
        if (power < 0) return "";
        Memory on = war.MemoryOf(power);
        bool tells = battle.Won ? on == Memory.Fallen || on == Memory.Lost && war.Powers[power].Lost == 1 || on == Memory.LostTwice && war.Powers[power].Lost == 2 : on == Memory.Winning;
        return tells ? T(Words.Of(speech.Commander.Country, on)) : "";
    }

    /// <summary>What a battle of the war has changed on the coast, in the names of its regions: what is his now, and what he has lost, also where he was not.</summary>
    private void AddGround(VBoxContainer into)
    {
        if (Conquests.Current is not { Fight: null } war || battle.Together != null || battle.Replay != null || !war.HasMark(battle.Match.Setup.War)) return;
        int[] won = Taken(m => m.Power == War.Player), lost = Taken(m => m.Other == War.Player);
        VBoxContainer rows = Menu.Column(into, 2);
        rows.Name = "Ground"; // no text
        HBoxContainer row = Line();
        Named(won, "flag", T("Won", "region"), Menu.Gold); // no text
        if (won.Length > 0 && won.Length + lost.Length > 3) row = Line(); // many names in one line would push the page off the screen
        Named(lost, "lost", T("Lost", "region"), Look.Bad); // no text
        Menu.Words(row, T($"{war.Holds(War.Player)} of {Coast.Regions.Length} regions"), Kit.Text, Kit.Quiet);

        HBoxContainer Line()
        {
            HBoxContainer line = Menu.Row(rows, 34);
            line.Alignment = BoxContainer.AlignmentMode.Center;
            return line;
        }

        int[] Taken(Func<Move, bool> which) => [.. war.News.Where(m => m.Kind is MoveKind.Took or MoveKind.Follows && which(m)).Select(m => m.Region).Distinct()];

        void Named(int[] regions, string sign, string word, Color ink)
        {
            if (regions.Length == 0) return;
            HBoxContainer half = Menu.Row(row, 10);
            Menu.Sign(half, sign, 30, ink);
            Menu.Words(half, word, Kit.Title, ink, Look.Strong);
            Menu.Words(half, string.Join(T(", ", "list"), regions.Select(r => T(Coast.Regions[r].Name))), Kit.Title, font: Look.Strong);
        }
    }
}
