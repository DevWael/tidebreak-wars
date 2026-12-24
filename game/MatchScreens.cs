using Godot;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

/// <summary>A match that stands still: what to do now, and how it stands.</summary>
public sealed partial class PauseScreen(Battle battle) : Control
{
    public event Action? Resume, Options, Keys, Leave;

    public override void _Ready()
    {
        SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        Control root = Menu.Ground("", true, 0.62f);
        AddChild(root);
        var centre = new CenterContainer { MouseFilter = MouseFilterEnum.Ignore };
        centre.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        root.AddChild(centre);
        HBoxContainer both = Menu.Row(centre, 18);

        VBoxContainer left = Menu.Panel(both, 12, sides: 34, above: 28);
        HBoxContainer head = Menu.Row(left, 16);
        head.AddChild(new Emblem { CustomMinimumSize = new Vector2(66, 66) });
        VBoxContainer words = Menu.Column(head, -4);
        words.SizeFlagsVertical = SizeFlags.ShrinkCenter;
        Menu.Heading(words, "Paused", 50);
        Menu.Words(words, "The tide is waiting for you", 19, Menu.Gold);
        left.AddChild(new Control { CustomMinimumSize = new Vector2(0, 4) });
        Entry("Resume", "Esc", () => Resume?.Invoke(), Menu.Kind.Main, "play");
        Entry("Settings", "", () => Options?.Invoke(), Menu.Kind.Plain, "gear");
        Entry("All keys", "", () => Keys?.Invoke(), Menu.Kind.Plain, "book");
        left.AddChild(new Control { CustomMinimumSize = new Vector2(0, 14) });
        Entry("Leave the match", "to the main menu", () => Leave?.Invoke(), Menu.Kind.Danger, "door");

        Snapshot now = battle.Now;
        VBoxContainer right = Menu.Panel(both, 10, 520, sides: 30, above: 24);
        Menu.Tag(right, battle.Base != null ? "Match with bases" : "Match for the vents", Menu.Gold);
        Menu.Heading(right, battle.Match.Setup.Map, 34);
        if (battle.Nation is { } own && battle.EnemyNation is { } enemy)
        {
            HBoxContainer sides = Menu.Row(right, 14);
            Side(sides, own, Look.TeamColour[0]);
            Menu.Heading(sides, "vs", 22, Menu.Quiet);
            Side(sides, enemy, Look.TeamColour[1]);
        }
        Menu.Line(right);
        Fact("clock", "Time", $"{Look.Minutes(now.Tick)}");
        TidePhase phase = Tide.Phase(now.Tick);
        Fact("wave", "Sea", $"{phase}, {(phase switch { TidePhase.Ebb => "it returns", TidePhase.Rising => "Flood", TidePhase.Flood => "it leaves", _ => "Ebb" })} in {Look.Minutes(Tide.TicksToNextPhase(now.Tick) + Tide.TicksPerSecond - 1)}");
        Fact("vent", "Vents", $"you {now.Owner.Count(o => o == Battle.Player)}, enemy {now.Owner.Count(o => o == 1)}, of {now.Owner.Length}");
        if (battle.Base is { } mine) Fact("tank", "Army", $"{mine.Supply} of {mine.SupplyLimit}");
        else Fact("flag", "Points", $"you {now.Score[0]}, enemy {now.Score[1]}, of {battle.Match.PointsToWin:N0}");
        Fact("person", "Enemy", $"the computer, {battle.Level}");
        Menu.Line(right);
        Menu.Tag(right, "Your goal");
        Menu.Words(right, battle.Base != null ? "Destroy every enemy building that makes something." : $"Hold vents. The first side to {battle.Match.PointsToWin:N0} points wins.", 19, wrap: 460);

        void Entry(string name, string about, Action press, Menu.Kind kind, string icon)
        {
            Button key = Menu.Key(left, name, press, 400, 58, kind, 25, icon);
            key.Alignment = HorizontalAlignment.Left;
            if (about == "") return;
            Label label = Menu.Words(key, about, 16, kind == Menu.Kind.Main ? new Color("4a3205") : new Color("e8b5aa"), Look.Strong);
            label.HorizontalAlignment = HorizontalAlignment.Right;
            label.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
            label.OffsetRight = -18;
        }

        void Fact(string icon, string name, string text)
        {
            HBoxContainer line = Menu.Row(right, 12);
            Menu.Sign(line, icon, 22, Menu.Sea);
            Label label = Menu.Tag(line, name);
            label.CustomMinimumSize = new Vector2(84, 0);
            Menu.Words(line, text, 19);
        }
    }

    internal static void Side(HBoxContainer into, Nation nation, Color colour)
    {
        Menu.Picture(into, nation.Flag, 60, 40);
        Menu.Heading(into, nation.Name, 24, colour);
    }
}

/// <summary>Who won, and both sides next to each other.</summary>
public sealed partial class ResultScreen(Battle battle, string enemyMood) : Control
{
    public event Action? Again, Home, Notes;

    public override void _Ready()
    {
        SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        Snapshot now = battle.Now;
        bool won = now.Winner == Battle.Player;
        Color light = won ? Menu.Gold : new Color("ff8a75");
        Control root = Menu.Ground("", true, 0.50f);
        AddChild(root);
        var centre = new CenterContainer { MouseFilter = MouseFilterEnum.Ignore };
        centre.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        root.AddChild(centre);
        VBoxContainer all = Menu.Column(centre, 10);

        Label title = Menu.Heading(all, won ? "Victory" : "Defeat", 132, light);
        title.HorizontalAlignment = HorizontalAlignment.Center;
        title.AddThemeColorOverride("font_outline_color", new Color(Menu.Dark, 0.9f));
        title.AddThemeConstantOverride("outline_size", 20);
        title.AddThemeConstantOverride("line_spacing", 0);
        Label line = Menu.Words(all, won ? "You used the sea better" : "The sea was on their side", 25, Menu.Ink, Look.Strong);
        line.HorizontalAlignment = HorizontalAlignment.Center;
        line.AddThemeColorOverride("font_outline_color", new Color(Menu.Dark, 0.9f));
        line.AddThemeConstantOverride("outline_size", 10);

        VBoxContainer panel = Menu.Panel(all, 10, 980, sides: 40, above: 26);
        HBoxContainer head = Menu.Row(panel, 18);
        if (battle.Nation is { } own && battle.EnemyNation is { } enemy)
        {
            HBoxContainer mine = Menu.Row(head, 14), theirs = Menu.Row(head, 14);
            mine.SizeFlagsHorizontal = theirs.SizeFlagsHorizontal = SizeFlags.ExpandFill;
            PauseScreen.Side(mine, own, Look.TeamColour[0]);
            theirs.Alignment = BoxContainer.AlignmentMode.End;
            Menu.Heading(theirs, enemy.Name, 24, Look.TeamColour[1]);
            Menu.Picture(theirs, enemy.Flag, 60, 40);
        }
        Menu.Line(panel);
        if (battle.Base == null) Line("Points", now.Score[0], now.Score[1], true);
        Line("Vents taken", now.VentsTaken[0], now.VentsTaken[1], true);
        if (battle.Base != null) Line("Brine-fire earned", battle.Match.Players[0].Earned, battle.Match.Players[1].Earned, true);
        Line("Lost in battle", now.LostInBattle[0], now.LostInBattle[1], false);
        Line("Lost to the sea", now.LostToWater[0], now.LostToWater[1], false);
        Menu.Line(panel);
        Label about = Menu.Words(panel, $"{battle.Match.Setup.Map}, {Look.Minutes(now.Tick)} minutes, against {battle.Level}. {enemyMood}", 17, Menu.Quiet, wrap: 900);
        about.HorizontalAlignment = HorizontalAlignment.Center;

        all.AddChild(new Control { CustomMinimumSize = new Vector2(0, 4) });
        HBoxContainer row = Menu.Row(all, 14);
        row.Alignment = BoxContainer.AlignmentMode.Center;
        Menu.Key(row, "Main menu", () => Home?.Invoke(), 230, 62, size: 25);
        Menu.Key(row, "Play again", () => Again?.Invoke(), 320, 62, Menu.Kind.Main, 28, "again");
        Menu.Key(row, "Playtest notes", () => Notes?.Invoke(), 230, 62, size: 25);

        // The better side is bright, and its bar is longer.
        void Line(string name, int mine, int theirs, bool more)
        {
            HBoxContainer line = Menu.Row(panel, 16);
            bool first = more ? mine > theirs : mine < theirs, second = more ? theirs > mine : theirs < mine;
            Number(line, mine, first, HorizontalAlignment.Left);
            float most = Math.Max(1, Math.Max(mine, theirs));
            line.AddChild(new Share(mine / most, Look.TeamColour[0], true) { CustomMinimumSize = new Vector2(200, 30) });
            Label label = Menu.Tag(line, name, Menu.Ink);
            label.AddThemeFontSizeOverride("font_size", 20);
            label.HorizontalAlignment = HorizontalAlignment.Center;
            label.SizeFlagsHorizontal = SizeFlags.ExpandFill;
            line.AddChild(new Share(theirs / most, Look.TeamColour[1], false) { CustomMinimumSize = new Vector2(200, 30) });
            Number(line, theirs, second, HorizontalAlignment.Right);
        }

        static void Number(HBoxContainer into, int value, bool better, HorizontalAlignment side)
        {
            Label label = Menu.Words(into, $"{value:N0}", 30, better ? Menu.Ink : Menu.Quiet, Look.Title);
            label.HorizontalAlignment = side;
            label.CustomMinimumSize = new Vector2(112, 0);
        }
    }

    private sealed partial class Share(float share, Color colour, bool fromRight) : Control
    {
        public override void _Draw()
        {
            var box = new Rect2(0, Size.Y / 2 - 5, Size.X, 10);
            DrawRect(box, new Color(1, 1, 1, 0.08f));
            float wide = box.Size.X * share;
            DrawRect(new Rect2(fromRight ? box.End.X - wide : box.Position.X, box.Position.Y, wide, box.Size.Y), colour);
        }
    }
}

/// <summary>For the people who test the game: three questions, and everything about the match as a text to send.</summary>
public sealed partial class NotesScreen(string facts, int number) : Control
{
    public event Action? Closed;
    private readonly Dictionary<string, string> _chosen = [];

    public override void _Ready()
    {
        SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        (Control root, VBoxContainer body) = Menu.Screen("", "Playtest notes", "Three questions, then copy it all and send it to us", true, 0.86f);
        AddChild(root);
        VBoxContainer panel = Menu.Panel(body, 16);
        panel.GetParent<Control>().SizeFlagsHorizontal = SizeFlags.ShrinkBegin;
        Menu.Words(panel, facts, 18, new Color("c9dae2"));
        Menu.Line(panel);
        Ask("Was the moving sea fun?", ["1 annoying", "2", "3", "4", "5 great"]);
        Ask("Were you ever just waiting?", ["Often", "Sometimes", "Rarely", "Never"]);
        Ask("Do you want to play again now?", ["Yes", "Maybe later", "No"]);
        HBoxContainer row = Menu.Row(body);
        Menu.Key(row, "Back", () => Closed?.Invoke(), 170, 56, size: 22, icon: "back");
        Button copy = null!;
        copy = Menu.Key(row, "Copy", () =>
        {
            DisplayServer.ClipboardSet($"Tidebreak Wars tide test, match {number}\n{facts}\n{string.Join("\n", _chosen.Select(a => $"{a.Key} {a.Value}"))}");
            copy.Text = "Copied";
        }, 220, 56, Menu.Kind.Main, 24);

        void Ask(string question, string[] answers)
        {
            _chosen[question] = "(no answer)";
            HBoxContainer line = Menu.Row(panel, 16);
            Menu.Words(line, question, 19).CustomMinimumSize = new Vector2(330, 0);
            Menu.Choice(line, answers, -1, n => _chosen[question] = answers[n], 124);
        }
    }
}

/// <summary>The people behind the music, the sounds and the voices.</summary>
public sealed partial class CreditsScreen : Control
{
    public event Action? Closed;

    public override void _Ready()
    {
        SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        (Control root, VBoxContainer body) = Menu.Screen("flood", "Credits", "The people behind the sounds", dark: 0.42f);
        AddChild(root);
        // One card for each part of the file, in its order. The words of the file stay as they are: the licence asks for them.
        (string Icon, string Name)[] parts = [("play", "Music"), ("attack", "Effects"), ("person", "Voices")];
        string[] texts = Godot.FileAccess.GetFileAsString("res://sounds/credits.txt").Trim().Split("\n\n");
        VBoxContainer panel = Menu.Panel(body, 20, sides: 40, above: 32);
        panel.GetParent<Control>().SizeFlagsHorizontal = SizeFlags.ShrinkBegin;
        for (int n = 0; n < texts.Length; n++)
        {
            if (n > 0) Menu.Line(panel);
            HBoxContainer row = Menu.Row(panel, 22);
            TextureRect sign = Menu.Sign(row, n < parts.Length ? parts[n].Icon : "flag", 40, Menu.Sea);
            sign.SizeFlagsVertical = SizeFlags.ShrinkBegin;
            VBoxContainer words = Menu.Column(row, 6);
            Menu.Heading(words, n < parts.Length ? parts[n].Name : "Also", 28);
            Menu.Words(words, texts[n].Trim(), 18, new Color("c9dae2"), wrap: 860).AddThemeConstantOverride("line_spacing", 7);
        }
        Menu.Gap(body);
        HBoxContainer foot = Menu.Row(body);
        Menu.Key(foot, "Back", () => Closed?.Invoke(), 170, 56, size: 22, icon: "back");
    }
}
