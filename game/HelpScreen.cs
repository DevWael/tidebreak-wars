using Godot;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

/// <summary>How to play: the four phases of the sea and the way to the first army, and on a second page all keys.</summary>
/// <param name="sea">The tide of the match behind it. Left out: that of the next match.</param>
public sealed partial class HelpScreen(bool keys, bool overBattle, SeaClock? sea = null) : Control
{
    public event Action? Closed;
    private VBoxContainer _page = null!;

    public override void _Ready()
    {
        SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        MatchChoice.Load();
        (Control root, VBoxContainer body) = Menu.Screen("ebb", T("How to play"), overBattle, overBattle ? Menu.OverBattle : 0.55f);
        AddChild(root);
        Menu.Tabs(body, [T("The war"), T("Controller"), T("All keys")], !keys ? 0 : Pad.InUse ? 1 : 2, Show, 208);
        _page = Menu.Panel(body, Menu.Tight ? 8 : 12, sides: 26, above: Menu.Tight ? 14 : 20);
        _page.GetParent<Control>().SizeFlagsVertical = SizeFlags.ExpandFill;
        SlabFoot.Under(body, () => Closed?.Invoke());
        Show(!keys ? 0 : Pad.InUse ? 1 : 2);
    }

    private int _shown;

    private void Show(int page)
    {
        _shown = page;
        foreach (Node old in _page.GetChildren()) { _page.RemoveChild(old); old.QueueFree(); }
        _page.GetParent<Control>().SizeFlagsVertical = page == 2 ? SizeFlags.ShrinkBegin : SizeFlags.ExpandFill; // a group of keys ends where its last line ends
        Pad.KeepMouse = page == 2; // it is about the mouse and the keyboard
        try { if (page == 2) AddKeys(); else if (page == 1) AddPad(); else AddWar(); }
        finally { Pad.KeepMouse = false; }
    }

    // ---- The war ----

    // Level: how high the sea stands in the picture, in m. Way: 1 when it comes in, -1 when it goes out.
    private static (TidePhase Phase, float Level, int Way, string Icon, string Text)[] Phases(SeaClock sea) => sea.Speed switch
    {
        SeaSpeed.LowWater => [(TidePhase.Ebb, 0, 0, "tank", T("No tide. Tanks go everywhere. Ships only in deep water."))],
        SeaSpeed.HighWater => [(TidePhase.Flood, 3, 0, "ship", T("No tide. Ships go everywhere. Tanks only on high ground."))],
        _ =>
        [
            (TidePhase.Ebb, 0, 0, "tank", T($"{Lasts(sea, 0, Tide.RisingAt)}. The low ground is dry. Tanks can cross.")),
            (TidePhase.Rising, 1.4f, 1, "rise", T($"In {Lasts(sea, Tide.RisingAt, Tide.FloodAt)} the sea is back. Move your tanks away, or they drown.")),
            (TidePhase.Flood, 3, 0, "ship", T($"{Lasts(sea, Tide.FloodAt, Tide.FallingAt)}. Ships can go where the tanks were.")),
            (TidePhase.Falling, 1.4f, -1, "fall", T($"In {Lasts(sea, Tide.FallingAt, Tide.Cycle)} the sea is gone. Move your ships to deep water.")),
        ],
    };

    private static string Lasts(SeaClock sea, int from, int to) => (to - from) / Tide.TicksPerSecond * sea.Slower is var seconds && seconds < 180 ? P(seconds, $"{seconds} seconds", $"{seconds} seconds") : P(seconds / 60, $"{seconds / 60} minutes", $"{seconds / 60} minutes");

    private void AddWar()
    {
        SeaClock tide = sea ?? new SeaClock(MatchChoice.Sea);
        int minutes = tide.Cycle / Tide.TicksPerSecond / 60;
        if (tide.Still) Head(tide.Speed == SeaSpeed.LowWater ? T("The sea stands still at low water") : T("The sea stands still at high water"));
        else Head(P(minutes, $"Every {minutes} minutes the sea comes and goes", $"Every {minutes} minutes the sea comes and goes"));
        HBoxContainer tides = Menu.Row(_page, 16);
        tides.SizeFlagsVertical = SizeFlags.ExpandFill;
        foreach ((TidePhase phase, float level, int way, string icon, string text) in Phases(tide))
        {
            VBoxContainer card = Card(tides);
            card.AddChild(new TidePicture(phase, level, way) { CustomMinimumSize = new Vector2(0, 110), SizeFlagsVertical = SizeFlags.ExpandFill });
            Title(card, icon, TideClock.NameOf(phase));
            Text(card, text);
        }
        if (MatchChoice.Bases) Head(T("From the first building to the first tank"));
        else Head(T("How a match for the vents goes"));
        HBoxContainer steps = Menu.Row(_page, 16);
        steps.SizeFlagsVertical = SizeFlags.ExpandFill;
        Catalogue types = Catalogue.Standard;
        string army = Nation.Find(MatchChoice.Country)!.Union == Union.Nato ? "nato" : "soviet";
        UnitType Of(Role role) => types[types.Find(army, role)];
        if (MatchChoice.Bases)
        {
            Step(1, Of(Role.Power), $"{Of(Role.Power).Name}", T("Power first. Without it everything is slow."));
            if (MatchChoice.HasGold) Step(2, Of(Role.GoldRefinery), $"{Of(Role.GoldRefinery).Name}", T("Build it close to the gold. Its truck brings gold by itself."));
            else Step(2, Of(Role.Extractor), $"{Of(Role.Extractor).Name}", T("Stand on a vent for 6 seconds. Then build this on it for money."));
            Step(3, Of(Role.Factory), $"{Of(Role.Factory).Name}", T("Makes tanks."));
            Step(4, Of(tide.Speed == SeaSpeed.HighWater ? Role.Warship : Role.Tank), T("Attack"), T("Destroy the main building and all factories of the enemy."));
        }
        else
        {
            Step(1, Of(Role.Raider), T("Look"), T("Send fast units to find the vents."));
            Step(2, Of(Role.Tank), T("Hold", "vent"), T("Stand on a vent for 6 seconds. It gives points."));
            Step(3, tide.Speed == SeaSpeed.LowWater ? Of(Role.Tank) : Of(Role.Warship), T("Change"), (tide.Speed switch { SeaSpeed.LowWater => T("Tanks instead of ships."), SeaSpeed.HighWater => T("Ships instead of tanks."), _ => T("In high water use ships.") }) + " " + T("New units come every 30 seconds."));
            Step(4, Of(Role.Extractor), T("Win"), T("The first side with 1,000 points wins."));
        }

        void Step(int number, UnitType type, string name, string text)
        {
            VBoxContainer card = Card(steps);
            TextureRect picture = Menu.Unit(card, Look.Portrait(type), 0, 110);
            picture.SizeFlagsHorizontal = picture.SizeFlagsVertical = SizeFlags.ExpandFill;
            Title(card, "", $"{number}. {Shown(name)}");
            Text(card, text);
        }
    }

    /// <summary>What the first page shows, for the menu that asks for its pictures ahead.</summary>
    internal static IEnumerable<UnitType> Shows => ((Role[])[Role.Power, MatchChoice.HasGold ? Role.GoldRefinery : Role.Extractor, Role.Factory, Role.Tank]).Select(r => Catalogue.Standard[Catalogue.Standard.Find(Nation.Find(MatchChoice.Country)!.Union == Union.Nato ? "nato" : "soviet", r)]); // no text

    private void Head(string name) => Menu.Heading(_page, name, Kit.Title);

    private static VBoxContainer Card(HBoxContainer into)
    {
        PanelContainer field = Menu.Field(into, 0, 0);
        field.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        return Menu.Column(field, 6);
    }

    private static void Title(VBoxContainer into, string icon, string name)
    {
        HBoxContainer row = Menu.Row(Inset(into, 0), 8);
        if (icon != "") Menu.Sign(row, icon, 24, Kit.Quiet);
        Menu.Heading(row, name, Kit.Text);
    }

    private static void Text(VBoxContainer into, string text) => Menu.Words(Inset(into, 10), text, Kit.Small, Kit.Quiet, wrap: 200).CustomMinimumSize = new Vector2(200, Menu.Tight ? 66 : 70);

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
            TextureRect picture = Menu.Unit(this, Handed.Picture($"tide-{phase.ToString().ToLower()}"));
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
            DrawRect(gauge.Grow(3), new Color(Kit.Ground, 0.88f));
            float full = gauge.Size.Y * (0.06f + 0.90f * level / 3);
            DrawRect(new Rect2(gauge.Position.X, gauge.End.Y - full, gauge.Size.X, full), new Color(Kit.Chosen, 0.6f));
            DrawRect(new Rect2(gauge.Position.X, gauge.End.Y - full, gauge.Size.X, 3), Kit.Rest);
            if (way == 0) return;
            float up = -way, step = (float)(_clock * 1.4 % 1);
            Color colour = way > 0 ? Kit.Chosen : Kit.Rest;
            for (int n = 0; n < 3; n++)
            {
                var tip = new Vector2(Size.X - 64, Size.Y / 2 + up * (20 * (n - 1 + step) + 4));
                float light = 1 - Math.Abs(n - 1 + step - 0.5f) / 1.6f;
                DrawPolyline([tip + new Vector2(-17, -12.500f * up), tip, tip + new Vector2(17, -12.500f * up)], new Color(Kit.Ground, light), 11, true);
                DrawPolyline([tip + new Vector2(-15, -11 * up), tip, tip + new Vector2(15, -11 * up)], new Color(colour, light), 6, true);
            }
        }
    }

    // ---- All keys ----

    /// <summary>What is enough for the first match, in plain words.</summary>
    private static readonly (string Keys, Act? Act, string Text)[] First =
    [
        (N("Click, drag"), null, N("Select units")), ("", Act.Army, N("Select the whole army")), ("", Act.AttackMove, N("Attack-move: go there and fight")),
        (N("Right-click"), null, N("Move or attack")), ("", Act.Retreat, N("Back to safe ground")), ("", Act.TidePreview, N("Hold: see what floods next")),
        (N("Wheel"), null, N("Zoom. Hold it to turn")), ("", Act.Base, N("Go to your base")), ("", Act.LastEvent, N("Go to the last event")),
        ("", Act.ScrollLeft, N("Move the view")), ("", Act.Structures, N("Build buildings")), ("", Act.Vehicles, N("Build vehicles")),
    ];

    private static readonly (string Keys, string Text)[] MouseKeys = [(N("Shift + click"), N("Add a unit, or drop it")), (N("Shift + order"), N("Queue the order")), (N("Ctrl + click"), N("Fire at that place")), (N("Right-click"), N("On a friendly unit: protect it")), (N("Both buttons"), N("Drag a line: formation"))];
    private static readonly (string Keys, string Text)[] GroupKeys = [(N("Ctrl + 1 to 0"), N("Make a group")), (N("1 to 0"), N("Select it. Twice: go there"))];

    /// <summary>What has several keys for one thing takes one line.</summary>
    private static readonly (string Name, Act[] Acts)[] Together =
        [(N("Next unit type"), [Act.NextType, Act.PreviousType]), (N("Abilities, repairs: by itself"), [Act.OwnAbility, Act.GoHome]), (N("Move the view"), [Act.ScrollLeft, Act.ScrollRight, Act.ScrollUp, Act.ScrollDown]), (N("Turn the view"), [Act.TurnLeft, Act.TurnRight]), (N("Zoom"), [Act.ZoomIn, Act.ZoomOut]), (N("Saved views (Ctrl: save)"), [Act.View1, Act.View2, Act.View3, Act.View4]), (N("Slower, faster"), [Act.Slower, Act.Faster]), (N("Quick save, quick load"), [Act.QuickSave, Act.QuickLoad])];

    /// <summary>Shorter names, so that every one takes one line.</summary>
    private static readonly Dictionary<Act, string> Short = new()
    {
        [Act.SameType] = N("Same type. Twice: all"), [Act.Ability] = N("Ability. Unfold a base"), [Act.Planning] = N("Plan orders, start together"),
        [Act.Power] = N("Big weapon"), [Act.HealthBars] = N("All health bars"),
    };

    private void AddKeys()
    {
        // What a beginner needs stands first and alone.
        PanelContainer field = Menu.Field(_page, 18, Menu.Tight ? 8 : 14);
        VBoxContainer first = Menu.Column(field, Menu.Tight ? 4 : 4);
        HBoxContainer head = Menu.Row(first, 14);
        Menu.Heading(head, T("Enough for your first match"), Kit.Title).SizeFlagsHorizontal = SizeFlags.ExpandFill;
        HBoxContainer basics = Menu.Row(first, 24);
        VBoxContainer[] part = [.. Enumerable.Range(0, 3).Select(_ => Menu.Column(basics, Menu.Tight ? 2 : 4, true))];
        for (int n = 0; n < First.Length; n++)
        {
            (string keys, Act? act, string text) = First[n];
            if (keys == "Right-click") keys = MouseWays.Order; // no text
            if (keys == "Wheel" && MouseWays.Wheel != WheelUse.Turn) text = N("Zoom"); // no text
            HBoxContainer line = AddLine(part[n % 3], act is not { } one ? [(keys, keys)] : one != Act.ScrollLeft ? [Both(one)] : Keys.IsArrow(one) ? [(T("Arrow keys"), T("Arrows"))] : [Both(one), ("...", "...")], text, true); // no text
            if (act != null) line.Name = $"KeyOf{act}";
        }

        // Below it one group at a time, in letters as large as those above. A press on its name brings another one.
        Menu.Choice(Menu.Row(_page, 8), [T("Mouse"), .. Keys.Parts.Select(p => p.Name)], _group, group => { _group = group; Callable.From(() => Show(2)).CallDeferred(); }, 0, Kit.Low, Kit.Text);
        HBoxContainer columns = Menu.Row(_page, 24);
        columns.SizeFlagsVertical = SizeFlags.ExpandFill;
        VBoxContainer[] column = [.. Enumerable.Range(0, 3).Select(_ => Menu.Column(columns, Menu.Tight ? 2 : 6, true))];
        List<Action<VBoxContainer>> lines = [];
        if (_group == 0)
        {
            foreach ((string keys, string text) in MouseKeys) if (!MouseWays.LeftGives || keys != "Right-click") lines.Add(into => AddLine(into, [(keys, keys)], text, true));
            foreach ((string keys, string text) in GroupKeys) lines.Add(into => AddLine(into, [(keys, keys)], text, true));
        }
        else
        {
            Act[] known = [.. First.Where(f => f.Act != null).Select(f => f.Act!.Value)];
            int end = _group < Keys.Parts.Length ? (int)Keys.Parts[_group].First : Enum.GetValues<Act>().Length;
            for (int n = (int)Keys.Parts[_group - 1].First; n < end; n++)
            {
                var act = (Act)n;
                (string Name, Act[] Acts) many = Together.FirstOrDefault(t => t.Acts.Contains(act));
                if (many.Acts != null && many.Acts[0] != act || known.Contains(act)) continue;
                if (many.Acts == null && Keys.Usual(act, 0) == default && Keys.Get(act, 0) == default && Keys.Get(act, 1) == default) continue; // it has a key only when the player gives it one
                lines.Add(into => AddLine(into, [.. (many.Acts ?? [act]).Select(Both)], many.Name ?? Short.GetValueOrDefault(act, Keys.Of(act).Name), true).Name = $"KeyOf{act}");
            }
        }
        // One column is read to its end before the next one.
        int each = (lines.Count + 2) / 3;
        for (int n = 0; n < lines.Count; n++) lines[n](column[n / each]);

        static (string, string) Both(Act act) => (Keys.Typed(act), Keys.TypedShort(act));
    }

    /// <summary>The group of keys that is open: the mouse, then those of the settings. The orders at first.</summary>
    private static int _group = 2;
    internal static int Groups => Keys.Parts.Length + 1;
    internal void ShowGroup(int group) { _group = group; Show(2); }

    private const float CapsWide = 190; // more than this would leave no room for the words

    // The caps stand at the right of their room, close to the words that belong to them.
    private static HBoxContainer AddLine(VBoxContainer into, (string Long, string Short)[] keys, string text, bool first)
    {
        HBoxContainer line = Menu.Row(into, 12);
        line.CustomMinimumSize = new Vector2(0, Menu.Tight ? 30 : Language.IsEnglish ? 35 : 33);
        HBoxContainer caps = Menu.Row(line, 4);
        (caps.CustomMinimumSize, caps.Alignment) = (new Vector2(first ? 116 : 134, 0), BoxContainer.AlignmentMode.End);
        // In full when all of them fit, otherwise the short names, and those as small as they must be.
        int size = Menu.Tight ? 16 : 18;
        string[] says = [.. keys.Select(k => k.Long.Replace("Keypad ", "Num ").TrimStart(Texts.LeftMark) switch { "," => T("Comma"), "." => T("Full stop"), _ => k.Long.Replace("Keypad ", "Num ") })];
        if (says.Sum(s => Look.Wide(s, size, Look.Strong) + 22) > CapsWide) says = [.. keys.Select(k => k.Short)];
        bool fits = says.Sum(s => Look.Wide(s, size, Look.Strong) + 22) <= CapsWide;
        if (!fits && says.Length > 2) says = [says[0], "..."]; // Settings has all of them
        float most = CapsWide / says.Length - 22; // the edges of a cap and the gap to the next
        foreach (string say in says)
        {
            (string text2, int letters) = fits ? (say, size) : Look.Fit(most, size, say);
            Menu.Cap(caps, text2, letters);
        }
        Label words = Menu.Words(line, text, first ? Kit.Text : Kit.Small, Kit.Rest, first ? Look.Strong : null);
        Menu.Fitted(words, first ? Kit.Text : Kit.Small, first ? Look.Strong : null);
        return line;
    }
}
