using Godot;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

/// <summary>A match that stands still: what to do now, and how it stands.</summary>
public sealed partial class PauseScreen(Battle battle) : Control
{
    public event Action? Resume, Restart, Options, Help, Keys, Leave;

    public override void _Ready()
    {
        SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        Control root = Menu.Ground("", true, Menu.OverBattle);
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
        Entry("How to play", "", () => Help?.Invoke(), Menu.Kind.Plain, "book");
        Entry("All keys", "", () => Keys?.Invoke(), Menu.Kind.Plain, "menu");
        left.AddChild(new Control { CustomMinimumSize = new Vector2(0, 6) });
        Menu.Words(left, "These two end the match. Its progress is lost.", 18, new Color("e8b5aa"));
        Entry("Restart match", "same sides, same shore", () => Restart?.Invoke(), Menu.Kind.Danger, "again");
        Entry("Leave the match", "to the main menu", () => Leave?.Invoke(), Menu.Kind.Danger, "door");

        Snapshot now = battle.Now;
        VBoxContainer right = Menu.Panel(both, 12, 540, sides: 30, above: 26);
        Menu.Heading(right, battle.Match.Setup.Map, 38);
        Menu.Words(right, battle.Base != null ? "Match with bases" : "Match for the vents", 19, Menu.Gold);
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
        HBoxContainer vents = Fact("vent", "Vents", $"{now.Owner.Count(o => o == Battle.Player)} yours, {now.Owner.Count(o => o == 1)} the enemy's, {now.Owner.Count(o => o is not (Battle.Player or 1))} free");
        foreach (int owner in now.Owner.OrderBy(o => o == Battle.Player ? 0 : o == 1 ? 2 : 1))
            vents.AddChild(new ColorRect { Color = owner is Battle.Player or 1 ? Look.TeamColour[owner == Battle.Player ? 0 : 1] : new Color(1, 1, 1, 0.25f), CustomMinimumSize = new Vector2(11, 18), SizeFlagsVertical = SizeFlags.ShrinkCenter, MouseFilter = MouseFilterEnum.Ignore });
        if (battle.Base is { } mine) Fact("tank", "Army", $"{mine.Supply} of {mine.SupplyLimit} places taken");
        else Fact("flag", "Points", $"you {now.Score[0]:N0}, the enemy {now.Score[1]:N0}. {battle.Match.PointsToWin:N0} win");
        Fact("person", "Enemy", $"the computer, {battle.Level}");
        Menu.Line(right);
        Menu.Heading(right, "Your goal", 22, Menu.Gold);
        Menu.Words(right, battle.Base != null ? "Destroy every enemy building that makes something." : $"Hold vents. The first side to {battle.Match.PointsToWin:N0} points wins.", 20, wrap: 480);
        Menu.Heading(right, "What the sea says", 22, Menu.Gold);
        Menu.Words(right, phase switch
        {
            TidePhase.Ebb => "The seabed is dry. Now your tanks can cross it.",
            TidePhase.Rising => "The water comes in. Get your tanks off the sand.",
            TidePhase.Flood => "Open sea. Now your ships can reach the shore.",
            _ => "The water goes out. Bring your ships into deep water.",
        }, 20, wrap: 480);

        void Entry(string name, string about, Action press, Menu.Kind kind, string icon)
        {
            Button key = Menu.Key(left, name, press, 420, Menu.Tight ? 50 : 56, kind, 25, icon);
            key.Alignment = HorizontalAlignment.Left;
            if (about == "") return;
            Label label = Menu.Words(key, about, 16, kind == Menu.Kind.Main ? new Color("4a3205") : new Color("e8b5aa"), Look.Strong);
            label.HorizontalAlignment = HorizontalAlignment.Right;
            label.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
            label.OffsetRight = -18;
        }

        HBoxContainer Fact(string icon, string name, string text)
        {
            HBoxContainer line = Menu.Row(right, 12);
            Menu.Sign(line, icon, 22, Menu.Sea);
            Label label = Menu.Tag(line, name);
            label.CustomMinimumSize = new Vector2(84, 0);
            Menu.Words(line, text, 20);
            return line;
        }
    }

    internal static void Side(HBoxContainer into, Nation nation, Color colour)
    {
        Menu.Picture(into, nation.Flag, 60, 40);
        Menu.Heading(into, nation.Name, 24, colour);
    }
}

/// <summary>Who won, both sides next to each other, and one thing to do better.</summary>
public sealed partial class ResultScreen(Battle battle) : Control
{
    public event Action? Again, Home, Change, Notes;

    public override void _Ready()
    {
        SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        Snapshot now = battle.Now;
        bool won = now.Winner == Battle.Player, tight = Menu.Tight;
        // High water for the winner, a dry shore with wrecks for the loser.
        Control root = Menu.Ground(won ? "flood" : "ebb", false, won ? 0.30f : 0.50f);
        AddChild(root);
        var centre = new CenterContainer { MouseFilter = MouseFilterEnum.Ignore };
        centre.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        root.AddChild(centre);
        VBoxContainer all = Menu.Column(centre, tight ? 8 : 14);
        all.AddChild(new Banner(won, battle.Nation, battle.EnemyNation, Reason(won, now)) { CustomMinimumSize = new Vector2(1100, tight ? 268 : 312) });

        VBoxContainer panel = Menu.Panel(all, tight ? 6 : 9, 1100, sides: 40, above: tight ? 16 : 24);
        HBoxContainer head = Menu.Row(panel, 18);
        if (battle.Nation is { } own && battle.EnemyNation is { } enemy)
        {
            HBoxContainer mine = Menu.Row(head, 14), theirs = Menu.Row(head, 14);
            mine.SizeFlagsHorizontal = theirs.SizeFlagsHorizontal = SizeFlags.ExpandFill;
            PauseScreen.Side(mine, own, Look.TeamColour[0]);
            Label where = Menu.Words(head, $"{battle.Match.Setup.Map}, {Look.Minutes(now.Tick)} minutes, {battle.Level}", 18, new Color("c9dae2"));
            where.HorizontalAlignment = HorizontalAlignment.Center;
            head.MoveChild(where, 1);
            theirs.Alignment = BoxContainer.AlignmentMode.End;
            Menu.Heading(theirs, enemy.Name, 24, Look.TeamColour[1]);
            Menu.Picture(theirs, enemy.Flag, 60, 40);
        }
        Menu.Line(panel);
        if (battle.Base == null) Line("Points", now.Score[0], now.Score[1], true, "one each second for every vent");
        Line("Vents taken", now.VentsTaken[0], now.VentsTaken[1], true);
        if (battle.Base != null) Line("Brine-fire earned", battle.Match.Players[0].Earned, battle.Match.Players[1].Earned, true);
        Line("Lost in battle", now.LostInBattle[0], now.LostInBattle[1], false);
        Line("Lost to the sea", now.LostToWater[0], now.LostToWater[1], false);
        Menu.Line(panel);
        HBoxContainer tip = Menu.Row(panel, 14);
        Menu.Heading(tip, "Next time", 22, Menu.Gold).SizeFlagsVertical = SizeFlags.ShrinkBegin;
        Menu.Words(tip, Tip(won, now), 19, wrap: 880);

        HBoxContainer row = Menu.Row(all, 14);
        row.Alignment = BoxContainer.AlignmentMode.Center;
        Menu.Key(row, "Main menu", () => Home?.Invoke(), 260, 62, size: 25, icon: "back");
        Menu.Key(row, "Play again", () => Again?.Invoke(), 340, 62, Menu.Kind.Main, 30, "again");
        Menu.Key(row, "Change set-up", () => Change?.Invoke(), 260, 62, size: 25, icon: "gear");
        HBoxContainer low = Menu.Row(all);
        low.Alignment = BoxContainer.AlignmentMode.Center;
        Menu.Link(low, "Send feedback", () => Notes?.Invoke());

        // The better side is bright, and its bar is longer.
        void Line(string name, int mine, int theirs, bool more, string about = "")
        {
            HBoxContainer line = Menu.Row(panel, 16);
            bool first = more ? mine > theirs : mine < theirs, second = more ? theirs > mine : theirs < mine;
            Number(line, mine, first, HorizontalAlignment.Left);
            float most = Math.Max(1, Math.Max(mine, theirs));
            line.AddChild(new Share(mine / most, Look.TeamColour[0], true) { CustomMinimumSize = new Vector2(230, 30) });
            HBoxContainer middle = Menu.Row(line, 8);
            (middle.SizeFlagsHorizontal, middle.Alignment) = (SizeFlags.ExpandFill, BoxContainer.AlignmentMode.Center);
            Menu.Tag(middle, name, Menu.Ink, 21);
            if (about != "") Menu.Words(middle, about, 16, new Color("bccfd8"));
            line.AddChild(new Share(theirs / most, Look.TeamColour[1], false) { CustomMinimumSize = new Vector2(230, 30) });
            Number(line, theirs, second, HorizontalAlignment.Right);
        }

        static void Number(HBoxContainer into, int value, bool better, HorizontalAlignment side)
        {
            Label label = Menu.Words(into, $"{value:N0}", 30, better ? Menu.Ink : Menu.Quiet, Look.Title);
            label.HorizontalAlignment = side;
            label.CustomMinimumSize = new Vector2(112, 0);
        }
    }

    // How it was decided, and what the sea had to do with it. Only what the figures say.
    private string Reason(bool won, Snapshot now)
    {
        string how = battle.Base != null
            ? won ? "The enemy has no building left that makes something" : "You have no building left that makes something"
            : won ? $"You were the first to {battle.Match.PointsToWin:N0} points" : $"The enemy was the first to {battle.Match.PointsToWin:N0} points";
        int mine = now.LostToWater[0], theirs = now.LostToWater[1];
        static string Units(int count) => count == 1 ? "one unit" : $"{count} units";
        return how + (won && theirs > mine ? $", and the sea took {Units(theirs)} from them" : !won && mine > theirs ? $", and the sea took {Units(mine)} from you" : "");
    }

    private string Tip(bool won, Snapshot now)
    {
        if (now.LostToWater[0] > 0 && now.LostToWater[0] * 4 >= now.LostInBattle[0]) return $"The sea took {now.LostToWater[0]} of your units. Select everything with {Keys.Name(Act.Army)} when the tide turns, and press {Keys.Name(Act.Retreat)}: each unit goes to safe ground.";
        if (battle.Base != null && battle.Match.Players[0].Earned < battle.Match.Players[1].Earned) return "The enemy earned more brine-fire. Put an extractor on one more vent before you build the second factory.";
        if (now.VentsTaken[0] < now.VentsTaken[1]) return "The enemy took more vents. Send two fast units to the nearest free vents as soon as the match starts.";
        if (now.LostInBattle[0] > now.LostInBattle[1]) return "You lost more units in battle. Wait until a whole group stands together, then send it with attack-move: " + Keys.Name(Act.AttackMove) + " and a click.";
        if (won && battle.Level < BotLevel.Admiral) return $"A clear win. Try {battle.Level + 1}.";
        return won ? "Try another country. Each one likes another part of the tide." : $"Hold {Keys.Name(Act.TidePreview)} to see what floods next, and attack where the enemy cannot help.";
    }

    /// <summary>The flag of the winner over a wave, the word, and how it came to that.</summary>
    private sealed partial class Banner(bool won, Nation? own, Nation? enemy, string reason) : Control
    {
        private double _clock;

        public override void _Ready() => (MouseFilter, TextureFilter) = (MouseFilterEnum.Ignore, TextureFilterEnum.LinearWithMipmaps);
        public override void _Process(double delta) { _clock += delta; QueueRedraw(); }

        public override void _Draw()
        {
            float middle = Size.X / 2, top = Size.Y - 268;
            Color light = won ? Menu.Gold : new Color("ff8a75"), dark = new(0.010f, 0.030f, 0.048f, 0.84f), clear = new(dark, 0);
            // A dark band over the whole width, which fades out at both sides.
            float left = -GlobalPosition.X, right = left + GetViewportRect().Size.X;
            DrawPolygon([new(left, top + 62), new(middle, top + 62), new(middle, Size.Y), new(left, Size.Y)], [clear, dark, dark, clear]);
            DrawPolygon([new(middle, top + 62), new(right, top + 62), new(right, Size.Y), new(middle, Size.Y)], [dark, clear, clear, dark]);
            foreach (float y in (ReadOnlySpan<float>)[top + 62, Size.Y - 1])
            {
                DrawPolygon([new(middle - 700, y), new(middle, y), new(middle, y + 2), new(middle - 700, y + 2)], [new Color(light, 0), light, light, new Color(light, 0)]);
                DrawPolygon([new(middle, y), new(middle + 700, y), new(middle + 700, y + 2), new(middle, y + 2)], [light, new Color(light, 0), new Color(light, 0), light]);
            }
            Wave(top + 74, 15, 2.2f, 0.55f);
            Wave(top + 88, 9, 1.6f, 0.30f);
            if ((won ? own : enemy) is { } winner)
            {
                var room = new Rect2(middle - 98, top - 8, 196, 118);
                Vector2 size = winner.Flag.GetSize();
                size *= Math.Min(room.Size.X / size.X, room.Size.Y / size.Y);
                var flag = new Rect2(room.GetCenter() - size / 2, size);
                DrawRect(flag.Grow(9), new Color(0, 0, 0, 0.45f));
                DrawRect(flag.Grow(6), Menu.Dark);
                DrawTextureRect(winner.Flag, flag, false);
                DrawRect(flag.Grow(5), light, false, 3);
            }
            string word = won ? "VICTORY" : "DEFEAT";
            Look.Plain(this, new Vector2(middle, top + 219), word, 118, new Color(0, 0, 0, 0.8f), HorizontalAlignment.Center, Look.Title);
            Look.Plain(this, new Vector2(middle, top + 215), word, 118, light, HorizontalAlignment.Center, Look.Title);
            Look.Plain(this, new Vector2(middle, top + 252), reason, 24, Menu.Ink, HorizontalAlignment.Center, Look.Strong);

            // The tide runs in from both sides towards the flag.
            void Wave(float y, float high, float wide, float strength)
            {
                foreach (int side in (ReadOnlySpan<int>)[-1, 1])
                {
                    var line = new Vector2[61];
                    var colours = new Color[61];
                    for (int n = 0; n <= 60; n++)
                    {
                        float away = n / 60f;
                        line[n] = new Vector2(middle + side * (120 + away * 430), y + high * 0.5f * Mathf.Sin(away * 26 + (float)_clock * 2.4f) * (1 - away * 0.6f));
                        colours[n] = new Color(Menu.Sea, strength * (1 - away));
                    }
                    DrawPolylineColors(line, colours, wide * 1.6f, true);
                }
            }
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
        (Control root, VBoxContainer body) = Menu.Screen("", "Send feedback", "Three questions. Copy the text and send it to us", true, 0.86f);
        AddChild(root);
        VBoxContainer panel = Menu.Panel(body, 16);
        panel.GetParent<Control>().SizeFlagsHorizontal = SizeFlags.ShrinkBegin;
        Menu.Words(panel, facts, 19, new Color("d3e2ea"));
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
            copy.Text = "COPIED";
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

/// <summary>The game, and the people behind its music, sounds, voices and letters.</summary>
public sealed partial class CreditsScreen : Control
{
    public event Action? Closed;

    public override void _Ready()
    {
        SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        (Control root, VBoxContainer body) = Menu.Screen("flood", "Credits", "What the game is made of, and whose work it is", dark: 0.42f);
        AddChild(root);
        // The words of the file stay as they are: the licences ask for them. Only the list of tracks is taken apart.
        string[] texts = Godot.FileAccess.GetFileAsString("res://sounds/credits.txt").Trim().Split("\n\n");
        HBoxContainer both = Menu.Row(body, 18);

        VBoxContainer left = Menu.Panel(both, Menu.Tight ? 14 : 20, 0, true, 34, 28);
        Head(left, "note", "Music");
        foreach (string line in texts[0].Trim().Split('\n'))
        {
            if (!line.StartsWith('"')) { Text(left, line); continue; }
            var tracks = new GridContainer { Columns = 2, MouseFilter = MouseFilterEnum.Ignore };
            tracks.AddThemeConstantOverride("h_separation", 10);
            tracks.AddThemeConstantOverride("v_separation", 10);
            left.AddChild(tracks);
            foreach (string track in line.Split("\", \"").Select(t => t.Trim('"')))
            {
                PanelContainer field = Menu.Field(tracks, 14, 7);
                field.SizeFlagsHorizontal = SizeFlags.ExpandFill;
                HBoxContainer row = Menu.Row(field, 12);
                Menu.Sign(row, "note", 20, Menu.Gold);
                Menu.Words(row, track, 20, Menu.Ink, Look.Strong);
            }
        }

        VBoxContainer right = Menu.Panel(both, Menu.Tight ? 13 : 19, 0, true, 34, 28);
        HBoxContainer game = Menu.Row(right, 18);
        game.AddChild(new Emblem { CustomMinimumSize = new Vector2(72, 72) });
        VBoxContainer name = Menu.Column(game, 0);
        Menu.Heading(name, "Tidebreak Wars", 34);
        Menu.Words(name, $"Version {Main.Version}, github.com/DevWael/tidebreak-wars", 18, Menu.Gold);
        (string Icon, string Name)[] parts = [("attack", "Sound effects"), ("person", "Voices")];
        for (int n = 1; n < texts.Length; n++)
        {
            Menu.Line(right);
            Head(right, n <= parts.Length ? parts[n - 1].Icon : "flag", n <= parts.Length ? parts[n - 1].Name : "Also");
            Text(right, texts[n].Trim());
        }
        Menu.Line(right);
        Head(right, "book", "Engine, letters and flags");
        Text(right, "Made with Godot Engine (godotengine.org).\nLetters: Barlow, by The Barlow Project Authors (SIL Open Font License 1.1).\nFlags: drawings in the public domain, from Wikimedia Commons.");
        Menu.Gap(body);
        HBoxContainer foot = Menu.Row(body);
        Menu.Key(foot, "Back", () => Closed?.Invoke(), 170, 56, size: 22, icon: "back");

        static void Head(VBoxContainer into, string icon, string name)
        {
            HBoxContainer row = Menu.Row(into, 14);
            Menu.Sign(row, icon, 32, Menu.Sea);
            Menu.Heading(row, name, 30);
        }

        static void Text(VBoxContainer into, string text) => Menu.Words(into, text, 18, new Color("d3e2ea"), wrap: 500).AddThemeConstantOverride("line_spacing", 6);
    }
}
