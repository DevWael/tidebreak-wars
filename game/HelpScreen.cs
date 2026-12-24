using Godot;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

/// <summary>How to play: the four phases of the sea and the way to the first army, and on a second page all keys.</summary>
public sealed partial class HelpScreen(bool keys, bool overBattle) : Control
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

    // From and To: how the sea moves in the picture, in m.
    private static readonly (TidePhase Phase, float From, float To, string Icon, string Sign, string Text)[] Phases =
    [
        (TidePhase.Ebb, 0, 0, "tank", "Low water", "90 seconds. The seabed is dry. Send your tanks across and take the vents."),
        (TidePhase.Rising, 0.3f, 2.7f, "rise", "The water comes in", "60 seconds. Get your tanks off the sand. Those that stay will drown."),
        (TidePhase.Flood, 3, 3, "ship", "High water", "90 seconds. Open sea. Ships sail where the tanks drove, and look over the cliffs."),
        (TidePhase.Falling, 2.4f, 0.1f, "fall", "The water goes out", "60 seconds. Bring your ships into deep water. Those that stay run aground."),
    ];

    private void AddWar()
    {
        Head("Every five minutes the sea comes and goes", "Low water is Ebb, high water is Flood. The clock at the top of the battle shows what comes next.");
        HBoxContainer tides = Menu.Row(_page, 16);
        tides.SizeFlagsVertical = SizeFlags.ExpandFill;
        string map = MatchChoice.Maps.First(m => m.Title == Map.WaddenSea).Id;
        foreach ((TidePhase phase, float from, float to, string icon, string sign, string text) in Phases)
        {
            VBoxContainer card = Card(tides);
            card.AddChild(new TidePicture(map, from, to, sign) { CustomMinimumSize = new Vector2(0, 110), SizeFlagsVertical = SizeFlags.ExpandFill });
            Title(card, icon, phase.ToString());
            Text(card, text);
        }
        if (MatchChoice.Bases) Head("From the first building to the first tank", "Vents are hot springs. Brine-fire, a salt full of energy, grows around them. It is your money.");
        else Head("How a match for the vents goes", "Vents are hot springs with brine-fire, a salt full of energy. Both unions want them.");
        HBoxContainer steps = Menu.Row(_page, 16);
        steps.SizeFlagsVertical = SizeFlags.ExpandFill;
        Catalogue types = Catalogue.Standard;
        string army = Nation.Find(MatchChoice.Country)!.Union == Union.Nato ? "nato" : "soviet";
        UnitType Of(Role role) => types[types.Find(army, role)];
        if (MatchChoice.Bases)
        {
            Step(1, Of(Role.Power), $"{Of(Role.Power).Name}", "Power first. Without it everything is built at half speed.");
            Step(2, Of(Role.Extractor), $"{Of(Role.Extractor).Name}", "Take a vent: stand on it for 6 seconds. Then build this on it. It digs up brine-fire.");
            Step(3, Of(Role.Factory), $"{Of(Role.Factory).Name}", "Makes your tanks. A yard in deep water makes your ships.");
            Step(4, Of(Role.Tank), "Attack", "Destroy every enemy building that makes something, and you win.");
        }
        else
        {
            Step(1, Of(Role.Raider), "Look", "Clouds lie over the land. Send fast units out to find the vents.");
            Step(2, Of(Role.Tank), "Hold", "Stand on a vent for 6 seconds. It earns a point a second for you.");
            Step(3, Of(Role.Warship), "Change", "At Flood ships take over from the tanks. New units come every 30 seconds.");
            Step(4, Of(Role.Extractor), "Win", "The first side to 1,000 points wins, after 8 to 10 minutes.");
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

    /// <summary>A piece of shore on which the sea stands, comes in or goes out.</summary>
    private sealed partial class TidePicture(string map, float from, float to, string sign) : Control
    {
        private readonly ImageTexture _picture = new();
        private double _clock;
        private float _level = -1;

        public override void _Ready() { (MouseFilter, ClipContents, TextureFilter) = (MouseFilterEnum.Ignore, true, TextureFilterEnum.Linear); Paint(from); }

        public override void _Process(double delta)
        {
            if (from == to) return;
            _clock += delta;
            float way = Mathf.Clamp((float)(_clock % 6) / 5, 0, 1);
            Paint(Mathf.Snapped(Mathf.Lerp(from, to, way), 0.1f));
            QueueRedraw();
        }

        private void Paint(float level)
        {
            if (level == _level) return;
            _level = level;
            _picture.SetImage(MapCard.Paint(map, level));
        }

        public override void _Draw()
        {
            // The two creeks in the middle of the map, where the tide changes most.
            Vector2 size = _picture.GetSize();
            float wide = size.X * 0.62f, high = wide * Size.Y / Size.X;
            DrawTextureRectRegion(_picture, new Rect2(Vector2.Zero, Size), new Rect2((size.X - wide) / 2, (size.Y - high) * 0.52f, wide, high));
            float words = Look.Wide(sign.ToUpper(), 18, Look.Title) + 22;
            DrawRect(new Rect2(0, 0, words, 28), new Color(Menu.Dark, 0.82f));
            Look.Plain(this, new Vector2(11, 21), sign.ToUpper(), 18, from < to ? Menu.Sea : from > to ? Menu.Gold : Menu.Ink, font: Look.Title);
            // A gauge: how high the sea stands, and which way it goes.
            var gauge = new Rect2(Size.X - 34, 12, 20, Size.Y - 24);
            DrawRect(gauge.Grow(3), new Color(Menu.Dark, 0.85f));
            float full = gauge.Size.Y * (0.08f + 0.88f * _level / 3);
            DrawRect(new Rect2(gauge.Position.X, gauge.End.Y - full, gauge.Size.X, full), new Color("2f9fe0"));
            DrawRect(new Rect2(gauge.Position.X, gauge.End.Y - full, gauge.Size.X, 3), Menu.Sea);
            if (from == to) return;
            float up = from < to ? -1 : 1, step = (float)(_clock * 1.4 % 1);
            Color colour = from < to ? Menu.Sea : Menu.Gold;
            for (int n = 0; n < 3; n++)
            {
                var tip = new Vector2(Size.X - 72, Size.Y / 2 + up * (26 * (n - 1 + step) + 6));
                float light = 1 - Math.Abs(n - 1 + step - 0.5f) / 1.6f;
                DrawPolyline([tip + new Vector2(-22, -16 * up), tip, tip + new Vector2(22, -16 * up)], new Color(Menu.Dark, light), 12, true);
                DrawPolyline([tip + new Vector2(-20, -14.500f * up), tip, tip + new Vector2(20, -14.500f * up)], new Color(colour, light), 7, true);
            }
        }
    }

    // ---- All keys ----

    private static readonly (string Keys, string Text, bool First)[] MouseKeys =
        [("Click, drag", "Select units", true), ("Right-click", "Move or attack", true), ("Wheel", "Zoom. Hold it to turn", true), ("Shift + click", "Add a unit, or drop it", false), ("Shift + order", "Do it after the others", false), ("Ctrl + click", "Fire at that place", false), ("Both buttons", "Pull a line: formation", false)];
    private static readonly (string Keys, string Text, bool First)[] GroupKeys = [("Ctrl + 1 to 0", "Make a group", false), ("1 to 0", "Select it. Twice: go there", false)];

    /// <summary>What has several keys for one thing takes one line.</summary>
    private static readonly (string Name, Act[] Acts)[] Together =
        [("Scroll", [Act.ScrollLeft, Act.ScrollRight, Act.ScrollUp, Act.ScrollDown]), ("Turn the view", [Act.TurnLeft, Act.TurnRight]), ("Zoom", [Act.ZoomIn, Act.ZoomOut]), ("Saved views (Ctrl: save)", [Act.View1, Act.View2, Act.View3, Act.View4]), ("Slower, faster", [Act.Slower, Act.Faster])];

    /// <summary>Shorter names, so that every one takes one line.</summary>
    private static readonly Dictionary<Act, string> Short = new()
    {
        [Act.SameType] = "Same type. Twice: all", [Act.OwnAbility] = "Abilities by themselves", [Act.Planning] = "Plan, then start together", [Act.Freeze] = "Stand still, give orders",
        [Act.TidePreview] = "Hold: what floods next", [Act.LastEvent] = "Jump to the last event", [Act.Power] = "Mass destruction", [Act.HealthBars] = "All health bars",
    };

    /// <summary>What is enough for the first match.</summary>
    private static readonly Act[] First = [Act.Army, Act.AttackMove, Act.Retreat, Act.TidePreview, Act.Base, Act.LastEvent, Act.Structures, Act.Vehicles, Act.ScrollLeft];

    private void AddKeys()
    {
        HBoxContainer head = Menu.Row(_page, 10);
        Menu.Cap(head, "Gold", 17);
        Menu.Words(head, "is enough for your first match.", 18, Menu.Ink, Look.Strong);
        Menu.Gap(head);
        Menu.Words(head, Keys.AllStandard ? "Classic strategy keys. Every one can be changed in Settings, Controls." : "Your own keys. Change them in Settings, Controls.", 18, new Color("c9dae2"));
        HBoxContainer columns = Menu.Row(_page, Menu.Tight ? 16 : 26);
        columns.SizeFlagsVertical = SizeFlags.ExpandFill;
        VBoxContainer[] column = [.. Enumerable.Range(0, 4).Select(_ => Menu.Column(columns, Menu.Tight ? 1 : 3, true))];
        foreach (VBoxContainer one in column) one.CustomMinimumSize = new Vector2(330, 0);
        Heading(column[0], "Mouse");
        foreach ((string keys, string text, bool first) in MouseKeys) AddLine(column[0], [keys], text, first);
        int[] place = [1, 1, 0, 2, 2, 3];
        for (int part = 0; part < Keys.Parts.Length; part++)
        {
            (string name, Act from) = Keys.Parts[part];
            int end = part + 1 < Keys.Parts.Length ? (int)Keys.Parts[part + 1].First : Enum.GetValues<Act>().Length;
            VBoxContainer into = column[place[part]];
            Heading(into, name);
            for (int act = (int)from; act < end; act++)
            {
                (string Name, Act[] Acts) many = Together.FirstOrDefault(t => t.Acts.Contains((Act)act));
                if (many.Acts != null && many.Acts[0] != (Act)act) continue;
                string[] caps = [.. (many.Acts ?? [(Act)act]).Select(Keys.Name)];
                if (caps is ["Left", "Right", "Up", "Down"]) caps = ["Arrow keys"];
                AddLine(into, caps, many.Name ?? Short.GetValueOrDefault((Act)act, Keys.Of((Act)act).Name), First.Contains((Act)act)).Name = $"KeyOf{(Act)act}";
            }
        }
        Heading(column[3], "Groups");
        foreach ((string keys, string text, bool first) in GroupKeys) AddLine(column[3], [keys], text, first);

        static void Heading(VBoxContainer into, string name)
        {
            Label label = Menu.Heading(into, name, 22, Menu.Gold);
            (label.CustomMinimumSize, label.VerticalAlignment) = (new Vector2(0, Menu.Tight ? 28 : 40), VerticalAlignment.Bottom);
        }
    }

    private static HBoxContainer AddLine(VBoxContainer into, string[] keys, string text, bool first)
    {
        PanelContainer back = Menu.Field(into, 6, 0, first ? new Color(Menu.Gold, 0.5f) : null);
        back.SizeFlagsVertical = SizeFlags.ExpandFill;
        HBoxContainer line = Menu.Row(back, 10);
        line.CustomMinimumSize = new Vector2(0, Menu.Tight ? 29 : 34);
        HBoxContainer caps = Menu.Row(line, 4);
        caps.CustomMinimumSize = new Vector2(148, 0);
        foreach (string key in keys) Menu.Cap(caps, key.Replace("Keypad ", "Pad ") switch { "," => "Comma", "." => "Full stop", string other => other }, Menu.Tight ? 16 : 18, first);
        Label words = Menu.Words(line, text, 18, first ? Menu.Ink : new Color("d3e2ea"), first ? Look.Strong : null);
        (words.SizeFlagsHorizontal, words.ClipText) = (SizeFlags.ExpandFill, true);
        return line;
    }
}
