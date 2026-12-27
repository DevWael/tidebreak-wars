using Godot;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

/// <summary>How to play: the four phases of the sea and the way to the first army, and on a second page all keys.</summary>
/// <param name="sea">The tide of the match behind it. Left out: that of the next match.</param>
public sealed partial class HelpScreen(bool keys, bool overBattle, SeaClock? sea = null) : Control
{
    public event Action? Closed;
    private VBoxContainer _page = null!;
    private Button[] _tabs = [];

    public override void _Ready()
    {
        SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        MatchChoice.Load();
        (Control root, VBoxContainer body) = Menu.Screen("ebb", "How to play", MatchChoice.Bases ? "Build a base, use the tide, destroy the enemy" : "Hold the vents, use the tide, get 1,000 points", overBattle, overBattle ? Menu.OverBattle : 0.55f);
        AddChild(root);
        HBoxContainer tabs = Menu.Row(body);
        _tabs = Menu.Choice(tabs, ["The war", "All keys"], keys ? 1 : 0, n => Show(n == 1), 190, 42, 20);
        _page = Menu.Panel(body, Menu.Tight ? 8 : 12, sides: 26, above: Menu.Tight ? 14 : 20);
        _page.GetParent<Control>().SizeFlagsVertical = SizeFlags.ExpandFill;
        HBoxContainer foot = Menu.Row(body);
        Menu.Key(foot, "Back", () => Closed?.Invoke(), 170, 56, size: 22, icon: "back");
        Show(keys);
    }

    private void Show(bool all)
    {
        foreach (Node old in _page.GetChildren()) { _page.RemoveChild(old); old.QueueFree(); }
        if (all) AddKeys(); else AddWar();
    }

    // ---- The war ----

    // Level: how high the sea stands in the picture, in m. Way: 1 when it comes in, -1 when it goes out.
    private static (TidePhase Phase, float Level, int Way, string Icon, string Text)[] Phases(SeaClock sea) => sea.Speed switch
    {
        SeaSpeed.LowWater => [(TidePhase.Ebb, 0, 0, "tank", "The seabed is dry for the whole match: tanks drive everywhere, and ships sail only in the deep channels. No tank has to flee from the sea.")],
        SeaSpeed.HighWater => [(TidePhase.Flood, 3, 0, "ship", "High water for the whole match: ships and hovercraft go everywhere, and tanks stay on high ground. Buildings on the flats need sea legs.")],
        _ =>
        [
            (TidePhase.Ebb, 0, 0, "tank", $"{Lasts(sea, 0, Tide.RisingAt)} of low water. The seabed is dry: send your tanks across and take the vents."),
            (TidePhase.Rising, 1.4f, 1, "rise", $"In {Lasts(sea, Tide.RisingAt, Tide.FloodAt)} the sea is back. Get your tanks off the sand. Those that stay will drown."),
            (TidePhase.Flood, 3, 0, "ship", $"{Lasts(sea, Tide.FloodAt, Tide.FallingAt)} of high water. Ships sail where the tanks drove, and look over the cliffs."),
            (TidePhase.Falling, 1.4f, -1, "fall", $"In {Lasts(sea, Tide.FallingAt, Tide.Cycle)} the sea is gone. Bring your ships into deep water, or they run aground."),
        ],
    };

    private static string Lasts(SeaClock sea, int from, int to) => (to - from) / Tide.TicksPerSecond * sea.Slower is var seconds && seconds < 180 ? $"{seconds} seconds" : $"{seconds / 60} minutes";

    private void AddWar()
    {
        SeaClock tide = sea ?? new SeaClock(MatchChoice.Sea);
        if (tide.Still) Head($"The sea stands still at {(tide.Speed == SeaSpeed.LowWater ? "low" : "high")} water", $"{(sea == null ? "In your next match" : "In this match")}. You choose the speed of the sea in the rules of the match, or in Settings.");
        else Head($"Every {tide.Cycle / Tide.TicksPerSecond / 60} minutes the sea comes and goes", "One place, four times. The clock at the top of the battle shows what comes next.");
        HBoxContainer tides = Menu.Row(_page, 16);
        tides.SizeFlagsVertical = SizeFlags.ExpandFill;
        foreach ((TidePhase phase, float level, int way, string icon, string text) in Phases(tide))
        {
            VBoxContainer card = Card(tides);
            card.AddChild(new TidePicture(phase, level, way) { CustomMinimumSize = new Vector2(0, 110), SizeFlagsVertical = SizeFlags.ExpandFill });
            Title(card, icon, !tide.Still ? phase.ToString() : phase == TidePhase.Ebb ? "Low water" : "High water");
            Text(card, text);
        }
        if (MatchChoice.Bases) Head("From the first building to the first tank", MatchChoice.HasGold ? "Vents, gold and oil pay for it, and any one of them is enough to go on. A vehicle from the factory can become a second base." : MatchChoice.Places ? "Vents pay for it with brine-fire. On the large maps soldiers also take forts, oil rigs and other places: rest the mouse on one." : "Vents pay for it with brine-fire. In a match for the vents nobody builds: the first side to 1,000 points wins.");
        else Head("How a match for the vents goes", "Vents are hot springs with brine-fire, a salt full of energy. Both unions want them.");
        HBoxContainer steps = Menu.Row(_page, 16);
        steps.SizeFlagsVertical = SizeFlags.ExpandFill;
        Catalogue types = Catalogue.Standard;
        string army = Nation.Find(MatchChoice.Country)!.Union == Union.Nato ? "nato" : "soviet";
        UnitType Of(Role role) => types[types.Find(army, role)];
        if (MatchChoice.Bases)
        {
            Step(1, Of(Role.Power), $"{Of(Role.Power).Name}", "Power first. Without it everything is built at half speed.");
            if (MatchChoice.HasGold) Step(2, Of(Role.GoldRefinery), $"{Of(Role.GoldRefinery).Name}", "Build it beside the gold near your base. Its truck fetches gold by itself. Vents and oil bring more.");
            else Step(2, Of(Role.Extractor), $"{Of(Role.Extractor).Name}", "Take a vent: stand on it for 6 seconds. Then build this on it. It digs up brine-fire.");
            Step(3, Of(Role.Factory), $"{Of(Role.Factory).Name}", "Makes your tanks. A yard in deep water makes your ships.");
            Step(4, Of(tide.Speed == SeaSpeed.HighWater ? Role.Warship : Role.Tank), "Attack", "Destroy the headquarters and every factory of the enemy, and you win.");
        }
        else
        {
            Step(1, Of(Role.Raider), "Look", "Clouds lie over the land. Send fast units out to find the vents.");
            Step(2, Of(Role.Tank), "Hold", "Stand on a vent for 6 seconds. It earns a point a second for you.");
            Step(3, tide.Speed == SeaSpeed.LowWater ? Of(Role.Tank) : Of(Role.Warship), "Change", (tide.Speed switch { SeaSpeed.LowWater => "Without a Flood tanks come instead of ships.", SeaSpeed.HighWater => "Without an Ebb ships come instead of tanks.", _ => "At Flood ships take over from the tanks." }) + " New units come every 30 seconds.");
            Step(4, Of(Role.Extractor), "Win", "The first side to 1,000 points wins, after 6 to 8 minutes.");
        }

        void Step(int number, UnitType type, string name, string text)
        {
            VBoxContainer card = Card(steps);
            TextureRect picture = Menu.Unit(card, Look.Portrait(type, wide: true), 0, 110);
            picture.SizeFlagsHorizontal = picture.SizeFlagsVertical = SizeFlags.ExpandFill;
            Title(card, "", $"{number}. {name}");
            Text(card, text);
        }
    }

    // A heading, and beside it a sentence that explains the words below.
    private void Head(string name, string about)
    {
        HBoxContainer row = Menu.Row(_page, 18);
        Menu.Heading(row, name, 26, Menu.Gold);
        Label words = Menu.Words(row, about, 18, new Color("d3e2ea"));
        (words.SizeFlagsHorizontal, words.ClipText) = (SizeFlags.ExpandFill, true);
    }

    private static VBoxContainer Card(HBoxContainer into)
    {
        PanelContainer field = Menu.Field(into, 0, 0);
        field.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        return Menu.Column(field, 6);
    }

    private static void Title(VBoxContainer into, string icon, string name)
    {
        HBoxContainer row = Menu.Row(Inset(into, 0), 8);
        if (icon != "") Menu.Sign(row, icon, 24, Menu.Sea);
        Menu.Heading(row, name, 23);
    }

    private static void Text(VBoxContainer into, string text) => Menu.Words(Inset(into, 10), text, 18, new Color("d3e2ea"), wrap: 200).CustomMinimumSize = new Vector2(200, Menu.Tight ? 66 : 70);

    private static MarginContainer Inset(Container into, int below)
    {
        var edges = new MarginContainer { MouseFilter = MouseFilterEnum.Ignore };
        foreach ((string side, int wide) in (ReadOnlySpan<(string, int)>)[("left", 14), ("right", 14), ("bottom", below)]) edges.AddThemeConstantOverride("margin_" + side, wide);
        into.AddChild(edges);
        return edges;
    }

    /// <summary>The same place in the game in each of the four phases, and a gauge beside it: how high the sea stands and which way it goes.</summary>
    private sealed partial class TidePicture(TidePhase phase, float level, int way) : Control
    {
        private double _clock;

        public override void _Ready()
        {
            (MouseFilter, ClipContents, TextureFilter) = (MouseFilterEnum.Ignore, true, TextureFilterEnum.LinearWithMipmaps);
            TextureRect picture = Menu.Unit(this, GD.Load<Texture2D>($"res://assets/menu/tide-{phase.ToString().ToLower()}.webp"));
            picture.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
            picture.ShowBehindParent = true;
        }

        public override void _Process(double delta)
        {
            if (way == 0) return;
            _clock += delta;
            QueueRedraw();
        }

        public override void _Draw()
        {
            var gauge = new Rect2(Size.X - 32, 12, 18, Size.Y - 24);
            DrawRect(gauge.Grow(3), new Color(Menu.Dark, 0.88f));
            float full = gauge.Size.Y * (0.06f + 0.90f * level / 3);
            DrawRect(new Rect2(gauge.Position.X, gauge.End.Y - full, gauge.Size.X, full), new Color("2f9fe0"));
            DrawRect(new Rect2(gauge.Position.X, gauge.End.Y - full, gauge.Size.X, 3), Menu.Sea);
            if (way == 0) return;
            float up = -way, step = (float)(_clock * 1.4 % 1);
            Color colour = way > 0 ? Menu.Sea : Menu.Gold;
            for (int n = 0; n < 3; n++)
            {
                var tip = new Vector2(Size.X - 64, Size.Y / 2 + up * (20 * (n - 1 + step) + 4));
                float light = 1 - Math.Abs(n - 1 + step - 0.5f) / 1.6f;
                DrawPolyline([tip + new Vector2(-17, -12.500f * up), tip, tip + new Vector2(17, -12.500f * up)], new Color(Menu.Dark, light), 11, true);
                DrawPolyline([tip + new Vector2(-15, -11 * up), tip, tip + new Vector2(15, -11 * up)], new Color(colour, light), 6, true);
            }
        }
    }

    // ---- All keys ----

    /// <summary>What is enough for the first match, in plain words.</summary>
    private static readonly (string Keys, Act? Act, string Text)[] First =
    [
        ("Click, drag", null, "Select units"), ("", Act.Army, "Select the whole army"), ("", Act.AttackMove, "Attack-move: go there and fight"),
        ("Right-click", null, "Move or attack"), ("", Act.Retreat, "Back to safe ground"), ("", Act.TidePreview, "Hold: see what floods next"),
        ("Wheel", null, "Zoom. Hold it to turn"), ("", Act.Base, "Go to your base"), ("", Act.LastEvent, "Go to the last event"),
        ("", Act.ScrollLeft, "Move the view"), ("", Act.Structures, "Build structures"), ("", Act.Vehicles, "Build vehicles"),
    ];

    private static readonly (string Keys, string Text)[] MouseKeys = [("Shift + click", "Add a unit, or drop it"), ("Shift + order", "Queue the order"), ("Ctrl + click", "Fire at that place"), ("Right-click", "On a friend: escort him"), ("Both buttons", "Drag a line: formation")];
    private static readonly (string Keys, string Text)[] GroupKeys = [("Ctrl + 1 to 0", "Make a group"), ("1 to 0", "Select it. Twice: go there")];

    /// <summary>What has several keys for one thing takes one line.</summary>
    private static readonly (string Name, Act[] Acts)[] Together =
        [("Move the view", [Act.ScrollLeft, Act.ScrollRight, Act.ScrollUp, Act.ScrollDown]), ("Turn the view", [Act.TurnLeft, Act.TurnRight]), ("Zoom", [Act.ZoomIn, Act.ZoomOut]), ("Saved views (Ctrl: save)", [Act.View1, Act.View2, Act.View3, Act.View4]), ("Slower, faster", [Act.Slower, Act.Faster]), ("Quick save, quick load", [Act.QuickSave, Act.QuickLoad])];

    /// <summary>Shorter names, so that every one takes one line.</summary>
    private static readonly Dictionary<Act, string> Short = new()
    {
        [Act.SameType] = "Same type. Twice: all", [Act.OwnAbility] = "Auto-use abilities", [Act.Ability] = "Ability. Unfold a base", [Act.Planning] = "Plan orders, start together",
        [Act.Power] = "Weapon of mass destruction", [Act.HealthBars] = "All health bars",
    };

    private void AddKeys()
    {
        // What a beginner needs stands first and alone, in gold.
        PanelContainer field = Menu.Field(_page, 18, Menu.Tight ? 8 : 14, new Color(Menu.Gold, 0.55f));
        VBoxContainer first = Menu.Column(field, Menu.Tight ? 4 : 8);
        HBoxContainer head = Menu.Row(first, 14);
        Menu.Heading(head, "Enough for your first match", 24, Menu.Gold).SizeFlagsHorizontal = SizeFlags.ExpandFill;
        Menu.Words(head, Keys.AllStandard ? "The mouse and the numbers are fixed. You can change all other keys in Settings, Controls." : "Your own keys. Change them in Settings, Controls. The mouse and the numbers are fixed.", 18, new Color("d3e2ea"));
        HBoxContainer basics = Menu.Row(first, 24);
        VBoxContainer[] part = [.. Enumerable.Range(0, 3).Select(_ => Menu.Column(basics, Menu.Tight ? 2 : 6, true))];
        for (int n = 0; n < First.Length; n++)
        {
            (string keys, Act? act, string text) = First[n];
            HBoxContainer line = AddLine(part[n % 3], act is not { } one ? [(keys, keys)] : one != Act.ScrollLeft ? [Both(one)] : Keys.Name(one) == "Left" ? [("Arrow keys", "Arrows")] : [Both(one), ("...", "...")], text, true);
            if (act != null) line.Name = $"KeyOf{act}";
        }

        HBoxContainer columns = Menu.Row(_page, Menu.Tight ? 16 : 26);
        columns.SizeFlagsVertical = SizeFlags.ExpandFill;
        VBoxContainer[] column = [.. Enumerable.Range(0, 4).Select(_ => Menu.Column(columns, Menu.Tight ? 0 : 2, true))];
        foreach (VBoxContainer one in column) one.CustomMinimumSize = new Vector2(330, 0);
        Heading(column[0], "Mouse");
        foreach ((string keys, string text) in MouseKeys) AddLine(column[0], [(keys, keys)], text, false);
        Heading(column[0], "Groups");
        foreach ((string keys, string text) in GroupKeys) AddLine(column[0], [(keys, keys)], text, false);
        Act[] known = [.. First.Where(f => f.Act != null).Select(f => f.Act!.Value)];
        int[] place = [3, 1, 0, 2, 2, 3];
        for (int part2 = 0; part2 < Keys.Parts.Length; part2++)
        {
            (string name, Act from) = Keys.Parts[part2];
            int end = part2 + 1 < Keys.Parts.Length ? (int)Keys.Parts[part2 + 1].First : Enum.GetValues<Act>().Length;
            VBoxContainer into = column[place[part2]];
            Heading(into, name);
            for (int act = (int)from; act < end; act++)
            {
                (string Name, Act[] Acts) many = Together.FirstOrDefault(t => t.Acts.Contains((Act)act));
                if (many.Acts != null && many.Acts[0] != (Act)act || known.Contains((Act)act)) continue;
                AddLine(into, [.. (many.Acts ?? [(Act)act]).Select(Both)], many.Name ?? Short.GetValueOrDefault((Act)act, Keys.Of((Act)act).Name), false).Name = $"KeyOf{(Act)act}";
            }
        }

        static (string, string) Both(Act act) => (Keys.Name(act), Keys.Short(act));

        static void Heading(VBoxContainer into, string name)
        {
            Label label = Menu.Heading(into, name, 22, Menu.Sea);
            (label.CustomMinimumSize, label.VerticalAlignment) = (new Vector2(0, Menu.Tight ? 32 : 44), VerticalAlignment.Bottom);
        }
    }

    private const float CapsWide = 190; // more than this would leave no room for the words

    // The caps stand at the right of their room, close to the words that belong to them.
    private static HBoxContainer AddLine(VBoxContainer into, (string Long, string Short)[] keys, string text, bool first)
    {
        HBoxContainer line = Menu.Row(into, 12);
        line.CustomMinimumSize = new Vector2(0, Menu.Tight ? 30 : 35);
        HBoxContainer caps = Menu.Row(line, 4);
        (caps.CustomMinimumSize, caps.Alignment) = (new Vector2(first ? 116 : 134, 0), BoxContainer.AlignmentMode.End);
        // In full when all of them fit, otherwise the short names, and those as small as they must be.
        int size = Menu.Tight ? 16 : 18;
        string[] says = [.. keys.Select(k => k.Long.Replace("Keypad ", "Pad ") switch { "," => "Comma", "." => "Full stop", string other => other })];
        if (says.Sum(s => Look.Wide(s, size, Look.Strong) + 22) > CapsWide) says = [.. keys.Select(k => k.Short)];
        bool fits = says.Sum(s => Look.Wide(s, size, Look.Strong) + 22) <= CapsWide;
        if (!fits && says.Length > 2) says = [says[0], "..."]; // Settings has all of them
        float most = CapsWide / says.Length - 22; // the edges of a cap and the gap to the next
        foreach (string say in says)
        {
            (string text2, int letters) = fits ? (say, size) : Look.Fit(most, size, say);
            Menu.Cap(caps, text2, letters, first);
        }
        Label words = Menu.Words(line, text, first ? 20 : 18, first ? Menu.Ink : new Color("e2edf3"), first ? Look.Strong : null);
        (words.SizeFlagsHorizontal, words.ClipText, words.TextOverrunBehavior) = (SizeFlags.ExpandFill, true, TextServer.OverrunBehavior.TrimEllipsis);
        return line;
    }
}
