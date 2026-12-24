using Godot;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

/// <summary>How to play: the four phases of the sea and the way to the first army, and on a second page all keys.</summary>
public sealed partial class HelpScreen(bool keys, bool overBattle) : Control
{
    public event Action? Closed;
    private VBoxContainer _page = null!;
    private HBoxContainer _foot = null!;
    private Button[] _tabs = [];
    private readonly List<(ImageTexture Picture, int Tick)> _maps = [];

    public override void _Ready()
    {
        SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        MatchChoice.Load();
        (Control root, VBoxContainer body) = Menu.Screen("ebb", "How to play", MatchChoice.Bases ? "Build a base, use the tide, destroy the enemy" : "Hold the vents, use the tide, get 1,000 points", overBattle, overBattle ? 0.86f : 0.55f);
        AddChild(root);
        HBoxContainer tabs = Menu.Row(body);
        _tabs = Menu.Choice(tabs, ["The war", "All keys"], keys ? 1 : 0, n => Show(n == 1), 190, 42, 20);
        _page = Menu.Panel(body, 14, sides: 28, above: 20);
        HBoxContainer foot = _foot = Menu.Row(body);
        Menu.Key(foot, "Back", () => Closed?.Invoke(), 170, 56, size: 22, icon: "back");
        Show(keys);
    }

    private void Show(bool all)
    {
        foreach (Node old in _page.GetChildren()) { _page.RemoveChild(old); old.QueueFree(); }
        _page.GetParent<Control>().SizeFlagsVertical = all ? SizeFlags.ShrinkBegin : SizeFlags.ExpandFill;
        _foot.SizeFlagsVertical = all ? SizeFlags.ShrinkEnd | SizeFlags.Expand : SizeFlags.ShrinkEnd; // it stays at the bottom
        if (all) AddKeys(); else AddWar();
    }

    // ---- The war ----

    private static readonly (TidePhase Phase, int Tick, string Icon, string Text)[] Phases =
    [
        (TidePhase.Ebb, 0, "tank", "90 seconds. The seabed is dry. Send your tanks across and take the vents."),
        (TidePhase.Rising, (Tide.RisingAt + Tide.FloodAt) / 2, "home", "60 seconds. The water comes back. Tanks that stay on the sand will drown."),
        (TidePhase.Flood, Tide.FloodAt, "ship", "90 seconds. Open sea. Ships sail where the tanks drove, and look over the cliffs."),
        (TidePhase.Falling, (Tide.FallingAt + Tide.Cycle) / 2, "anchor", "60 seconds. The water leaves. Ships that stay in the shallows run aground."),
    ];

    private void AddWar()
    {
        Menu.Heading(_page, "Every five minutes the sea comes and goes", 26, Menu.Gold);
        HBoxContainer tides = Menu.Row(_page, 16);
        tides.SizeFlagsVertical = SizeFlags.ExpandFill;
        string map = MatchChoice.Maps.First(m => m.Title == Map.WaddenSea).Id;
        foreach ((TidePhase phase, int tick, string icon, string text) in Phases)
        {
            VBoxContainer card = Card(tides);
            Image shore = MapCard.Paint(map, Tide.Level(tick) / 1000f);
            int high = shore.GetWidth() * 9 / 20;
            TextureRect picture = Menu.Picture(card, ImageTexture.CreateFromImage(shore.GetRegion(new Rect2I(0, (shore.GetHeight() - high) / 2, shore.GetWidth(), high))), 0, 120, true);
            picture.SizeFlagsHorizontal = picture.SizeFlagsVertical = SizeFlags.ExpandFill;
            Title(card, icon, phase.ToString());
            Text(card, text);
        }
        Menu.Heading(_page, MatchChoice.Bases ? "From the first building to the first tank" : "How a match for the vents goes", 26, Menu.Gold);
        HBoxContainer steps = Menu.Row(_page, 16);
        steps.SizeFlagsVertical = SizeFlags.ExpandFill;
        Catalogue types = Catalogue.Standard;
        string army = Nation.Find(MatchChoice.Country)!.Union == Union.Nato ? "nato" : "soviet";
        UnitType Of(Role role) => types[types.Find(army, role)];
        if (MatchChoice.Bases)
        {
            Step(1, Of(Role.Power), $"{Of(Role.Power).Name}", "Power first. Without it everything is built at half speed.");
            Step(2, Of(Role.Extractor), $"{Of(Role.Extractor).Name}", "Stand on a vent for 6 seconds to take it, then build this on it. It pays for everything.");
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
            TextureRect picture = Menu.Picture(card, Look.Portrait(type), 0, 120, true);
            picture.SizeFlagsHorizontal = picture.SizeFlagsVertical = SizeFlags.ExpandFill;
            Title(card, "", $"{number}. {name}");
            Text(card, text);
        }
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

    private static void Text(VBoxContainer into, string text) => Menu.Words(Inset(into, 10), text, 17, new Color("c9dae2"), wrap: 200).CustomMinimumSize = new Vector2(200, 62);

    private static MarginContainer Inset(Container into, int below)
    {
        var edges = new MarginContainer { MouseFilter = MouseFilterEnum.Ignore };
        foreach ((string side, int wide) in (ReadOnlySpan<(string, int)>)[("left", 14), ("right", 14), ("bottom", below)]) edges.AddThemeConstantOverride("margin_" + side, wide);
        into.AddChild(edges);
        return edges;
    }

    // ---- All keys ----

    private static readonly (string Keys, string Text)[] MouseKeys =
        [("Click, drag", "Select units"), ("Shift + click", "Add a unit, or drop it"), ("Right-click", "Move or attack"), ("Ctrl + click", "Fire at that place"), ("Shift + order", "Do it after the other orders"), ("Both buttons", "Pull a line: formation"), ("Wheel", "Zoom. Hold it to turn"), ("Ctrl + 1 to 0", "Make a group"), ("1 to 0", "Select it, twice goes there")];

    /// <summary>What has several keys for one thing takes one line.</summary>
    private static readonly (string Name, Act[] Acts)[] Together =
        [("Scroll", [Act.ScrollLeft, Act.ScrollRight, Act.ScrollUp, Act.ScrollDown]), ("Turn the view", [Act.TurnLeft, Act.TurnRight]), ("Zoom", [Act.ZoomIn, Act.ZoomOut]), ("Saved views, with Ctrl to save", [Act.View1, Act.View2, Act.View3, Act.View4]), ("Slower, faster", [Act.Slower, Act.Faster])];

    private void AddKeys()
    {
        HBoxContainer head = Menu.Row(_page);
        Menu.Words(head, Keys.AllStandard ? "Classic strategy keys. Every one can be changed in Settings, Controls." : "Your own keys. Change them in Settings, Controls.", 18, Menu.Quiet);
        HBoxContainer columns = Menu.Row(_page, 34);
        VBoxContainer[] column = [.. Enumerable.Range(0, 4).Select(_ => Menu.Column(columns, 9, true))];
        Menu.Heading(column[0], "Mouse and groups", 21, Menu.Gold);
        foreach ((string keys, string text) in MouseKeys) AddLine(column[0], [keys], text);
        int[] place = [0, 1, 1, 3, 3, 2];
        for (int part = 0; part < Keys.Parts.Length; part++)
        {
            (string name, Act first) = Keys.Parts[part];
            int end = part + 1 < Keys.Parts.Length ? (int)Keys.Parts[part + 1].First : Enum.GetValues<Act>().Length;
            VBoxContainer into = column[place[part]];
            Menu.Heading(into, name, 21, Menu.Gold);
            for (int act = (int)first; act < end; act++)
            {
                (string Name, Act[] Acts) many = Together.FirstOrDefault(t => t.Acts.Contains((Act)act));
                if (many.Acts != null && many.Acts[0] != (Act)act) continue;
                AddLine(into, [.. (many.Acts ?? [(Act)act]).Select(Keys.Name)], many.Name ?? Keys.Of((Act)act).Name).Name = $"KeyOf{(Act)act}";
            }
        }
    }

    private static HBoxContainer AddLine(VBoxContainer into, string[] keys, string text)
    {
        HBoxContainer line = Menu.Row(into, 10);
        HBoxContainer caps = Menu.Row(line, 4);
        caps.CustomMinimumSize = new Vector2(118, 0);
        foreach (string key in keys) Menu.Cap(caps, key.Replace("Keypad ", "Pad "), 14);
        Menu.Words(line, text, 16);
        return line;
    }
}
