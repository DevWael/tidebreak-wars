using Godot;
using TidebreakWars.NewCoast;

namespace TidebreakWars.Game;

/// <summary>
/// "Your own coast": a drawing table for maps. At the left what the hand can hold, in the middle the paper (<see cref="OwnPaper"/>), at the right the land, the sea, what is wrong, and the code
/// to give away. Everything is kept by itself, and PLAY HERE goes back to the set-up with this coast chosen. docs/own-coast.md.
/// </summary>
internal sealed partial class OwnScreen : Control
{
    /// <summary>He is done: the title of his coast, or nothing when he goes without it.</summary>
    public event Action<string?>? Done;

    private string _id;
    private Drawing _begin;
    private OwnPaper _paper = null!;
    private bool _tight;
    private LineEdit _name = null!;
    private readonly List<OwnTile> _tools = [], _sizes = [], _fair = [], _climates = [], _places = [];
    private OwnTile _sea = null!;
    private Button _undo = null!, _redo = null!, _repair = null!, _copy = null!, _play = null!;
    private Label _stuck = null!;
    private Control? _window;
    private double _copied, _save;
    private string _kept = ""; // the code that is on the disk

    /// <param name="entry">A coast from the shelf, or nothing for a new one.</param>
    public OwnScreen(OwnShelf.Entry? entry)
    {
        (_id, _begin) = entry != null ? (entry.Id, entry.Drawing) : (OwnShelf.NewId(), new Drawing());
        if (entry != null) _kept = entry.Code;
        _first = _id;
    }

    public override void _Ready()
    {
        SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        _paper = new OwnPaper(_begin) { Name = "Paper", SizeFlagsHorizontal = SizeFlags.ExpandFill, SizeFlagsVertical = SizeFlags.ExpandFill }; // no text
        _paper.Changed += Refresh;
        _paper.Full += () => Say(T("The paper is full"));
        Build();
        Resized += () => { if (_tight != Menu.Tight) Callable.From(Build).CallDeferred(); };
    }

    public OwnPaper Paper => _paper;

    public override void _ExitTree() => _paper.Close();

    /// <summary>The title of the coast with which the page was opened, as it is now.</summary>
    public string? First => OwnShelf.All.FirstOrDefault(e => e.Id == _first)?.Title;
    private readonly string _first;

    private void Build()
    {
        _paper.GetParent()?.RemoveChild(_paper);
        foreach (Node old in GetChildren()) { RemoveChild(old); old.QueueFree(); }
        foreach (List<OwnTile> list in (List<OwnTile>[])[_tools, _sizes, _fair, _climates, _places]) list.Clear();
        _window = null;
        _tight = Menu.Tight;
        (Control root, VBoxContainer body) = Menu.Screen("ebb", T("Your own coast"), dark: 0.62f);
        AddChild(root);
        HBoxContainer head = Menu.Head(body);
        _name = new LineEdit { Name = "CoastName", MaxLength = Drawing.MostName, Text = _paper.Drawing.Name, PlaceholderText = T("Name"), CustomMinimumSize = new Vector2(_tight ? 330 : 400, 50), CaretBlink = true, ContextMenuEnabled = false }; // no text
        SavesScreen.Dress(_name, 23);
        _name.TextChanged += text => { _paper.Rename(text.Trim()); _save = 0.8; };
        _name.TextSubmitted += _ => _name.ReleaseFocus();
        head.AddChild(_name);

        HBoxContainer three = Menu.Row(body, _tight ? 12 : 16);
        three.SizeFlagsVertical = SizeFlags.ExpandFill;
        AddTools(three);
        three.AddChild(_paper);
        AddLand(three);

        HBoxContainer foot = Menu.Row(body, 14);
        Menu.Key(foot, T("Back"), Leave, 170, 56, size: 22, icon: "back").SizeFlagsVertical = SizeFlags.ShrinkCenter;
        (_undo = Menu.Key(foot, T("Undo"), _paper.Undo, 0, 56, size: 22, icon: "reverse")).Name = "Undo"; // no text
        (_redo = Menu.Key(foot, T("Redo"), _paper.Redo, 0, 56, size: 22, icon: "again")).Name = "Redo"; // no text
        Button new_ = Menu.Key(foot, T("New", "coast"), OpenNew, 0, 56, size: 22, icon: "plus");
        new_.Name = "NewPaper"; // no text
        foreach (Button key in (Button[])[_undo, _redo, new_]) key.SizeFlagsVertical = SizeFlags.ShrinkCenter;
        Menu.Gap(foot);
        _play = Menu.Key(foot, T("PLAY HERE"), Play, 330, 64, Menu.Kind.Main, 34);
        _play.Name = "PlayHere"; // no text
        Refresh();
    }

    // ---- At the left: what the hand holds ----

    private void AddTools(HBoxContainer into)
    {
        VBoxContainer panel = Menu.Panel(into, _tight ? 6 : 9, _tight ? 226 : 250, sides: 14, above: 14);
        foreach ((OwnTool tool, string name) in (ReadOnlySpan<(OwnTool, string)>)[(OwnTool.Sea, T("Deep sea")), (OwnTool.Flats, T("Low ground")), (OwnTool.Land, T("High ground")), (OwnTool.Cliff, T("Cliff")), (OwnTool.Wood, T("Wood", "trees"))])
            Tool(panel, tool, name, _tight ? 55 : 60);
        HBoxContainer sizes = Menu.Row(panel, 4);
        for (int n = 0; n < Drawing.Sizes.Length; n++)
        {
            int size = n;
            OwnTile key = Tile(sizes, $"Size{n}", 44, (on, box, lit) => on.DrawCircle(box.GetCenter(), 3 + 2.6f * size, lit ? Colors.White : new Color("c3d5de"), true, -1, true), () => { _paper.BrushSize = size; if (_paper.Tool > OwnTool.Wood) _paper.Tool = OwnTool.Land; Refresh(); }); // no text
            _sizes.Add(key);
        }
        Menu.Line(panel);
        foreach ((OwnTool tool, string name) in (ReadOnlySpan<(OwnTool, string)>)[(OwnTool.Start, T("Start place")), (OwnTool.Fortress, T("Fortress")), (OwnTool.Fort, T("Small fort")), (OwnTool.Village, T("Village"))])
            Tool(panel, tool, name, _tight ? 48 : 54);
        Menu.Line(panel);
        HBoxContainer fair = Menu.Row(panel, 4);
        foreach (Fair way in Enum.GetValues<Fair>())
        {
            OwnTile key = Tile(fair, $"Fair{way}", 48, (on, box, lit) => PaintFair(on, box.GetCenter(), way, lit ? Colors.White : new Color("c3d5de")), () => { _paper.Fair = way; Refresh(); }); // no text
            _fair.Add(key);
        }
    }

    private void Tool(VBoxContainer into, OwnTool tool, string name, float high) =>
        _tools.Add(Tile(into, $"{tool}", high, (on, box, lit) => // no text
        {
            PaintTool(on, new Rect2(box.Position.X + 6, box.Position.Y + 5, high * 1.25f, box.Size.Y - 10), tool, _paper.Drawing.Climate);
            float left = 16 + high * 1.25f;
            Look.Plain(on, new Vector2(left, box.GetCenter().Y + 7), name, Menu.Letters(name, 20, box.Size.X - left - 8, Look.Strong), lit ? Colors.White : new Color("e2edf3"), font: Look.Strong);
        }, () => { _paper.Tool = tool; Refresh(); }));

    private OwnTile Tile(Container into, string id, float high, Action<CanvasItem, Rect2, bool> paint, Action press)
    {
        var key = new OwnTile(paint) { Name = id, CustomMinimumSize = new Vector2(0, high), SizeFlagsHorizontal = SizeFlags.ExpandFill };
        key.Pressed += () => { Main.Click(); press(); };
        into.AddChild(key);
        return key;
    }

    /// <summary>A small picture of what a tool lays down.</summary>
    private static void PaintTool(CanvasItem on, Rect2 box, OwnTool tool, int climate)
    {
        (string sand, string grass, string stone, string wood) = OwnInk.Of(climate);
        Color ground = new(tool switch { OwnTool.Sea => "0f3a55", OwnTool.Flats => sand, OwnTool.Land or OwnTool.Village => grass, OwnTool.Cliff => stone, OwnTool.Wood => wood, _ => "16303f" });
        on.DrawRect(box, ground);
        Vector2 m = box.GetCenter();
        float w = box.Size.X, h = box.Size.Y;
        switch (tool)
        {
            case OwnTool.Sea: for (int n = 0; n < 3; n++) Wave(m.Y + (n - 1) * h * 0.27f, new Color(0.56f, 0.86f, 0.96f, 0.75f)); break;
            case OwnTool.Flats: for (int n = 0; n < 2; n++) Wave(m.Y + (n * 2 - 1) * h * 0.2f, new Color(ground.Darkened(0.35f), 0.8f)); break;
            case OwnTool.Land: on.DrawColoredPolygon([new(box.Position.X, box.End.Y), new(box.Position.X, m.Y + h * 0.12f), new(m.X - w * 0.1f, m.Y - h * 0.16f), new(box.End.X, m.Y + h * 0.14f), box.End], ground.Lightened(0.2f)); break;
            case OwnTool.Cliff: on.DrawColoredPolygon([new(box.Position.X + w * 0.08f, box.End.Y), new(m.X - w * 0.12f, box.Position.Y + h * 0.14f), new(m.X + w * 0.1f, m.Y), new(m.X + w * 0.22f, m.Y - h * 0.2f), new(box.End.X - w * 0.06f, box.End.Y)], ground.Lightened(0.3f)); on.DrawColoredPolygon([new(m.X - w * 0.12f, box.Position.Y + h * 0.14f), new(m.X + w * 0.1f, m.Y), new(m.X + w * 0.02f, box.End.Y), new(m.X - w * 0.1f, box.End.Y)], ground.Darkened(0.35f)); break;
            case OwnTool.Wood: for (int n = 0; n < 9; n++) { Vector2 at = new(box.Position.X + w * (0.12f + 0.19f * (n % 5)), box.Position.Y + h * (0.3f + 0.36f * (n / 5)) + n % 2 * 3); on.DrawCircle(at, h * 0.17f, ground.Lightened(0.10f + 0.05f * (n % 3)), true, -1, true); } break;
            case OwnTool.Start: on.DrawCircle(m, h * 0.36f, new Color("eaf4f8"), true, -1, true); Look.Plain(on, m + new Vector2(0, h * 0.18f), "1", (int)(h * 0.52f), new Color("050d14"), HorizontalAlignment.Center, Look.Strong); break; // no text
            case OwnTool.Fortress or OwnTool.Fort: Look.Icon(on, "fortress", m, h * (tool == OwnTool.Fortress ? 0.86f : 0.56f), new Color("d7a8ff")); break;
            case OwnTool.Village: Look.Icon(on, "home", m, h * 0.7f, new Color("f0e2bd")); break;
        }
        on.DrawRect(box, new Color(0, 0, 0, 0.5f), false, 1);

        void Wave(float y, Color ink)
        {
            var line = new Vector2[13];
            for (int n = 0; n < line.Length; n++) line[n] = new(box.Position.X + w * (0.12f + 0.76f * n / 12), y + 2.2f * Mathf.Sin(n * 1.05f));
            on.DrawPolyline(line, ink, 2, true);
        }
    }

    /// <summary>How everybody gets the same: two halves, two turned halves, four turned quarters.</summary>
    private static void PaintFair(CanvasItem on, Vector2 m, Fair fair, Color ink)
    {
        var frame = new Rect2(m - new Vector2(13, 13), new Vector2(26, 26));
        on.DrawRect(frame, new Color(ink, 0.7f), false, 1.4f);
        // A stroke and its copies.
        const int fine = 26;
        foreach ((int x, int y, int xx, int yy) in (ReadOnlySpan<(int, int, int, int)>)[(4, 9, 10, 5)])
        {
            using var a = Drawing.Copies(new(x, y), fair, fine, fine).GetEnumerator();
            using var b = Drawing.Copies(new(xx, yy), fair, fine, fine).GetEnumerator();
            while (a.MoveNext() && b.MoveNext()) on.DrawLine(frame.Position + new Vector2(a.Current.X, a.Current.Y), frame.Position + new Vector2(b.Current.X, b.Current.Y), ink, 3.6f, true);
        }
        if (fair is Fair.Sides or Fair.Quarters) on.DrawLine(new(m.X, frame.Position.Y), new(m.X, frame.End.Y), new Color(ink, 0.55f), 1.2f);
        if (fair is Fair.Ends or Fair.Quarters) on.DrawLine(new(frame.Position.X, m.Y), new(frame.End.X, m.Y), new Color(ink, 0.55f), 1.2f);
        if (fair == Fair.Half) on.DrawCircle(m, 2.4f, ink, true, -1, true);
    }

    // ---- At the right: the land and what one does with it ----

    private void AddLand(HBoxContainer into)
    {
        VBoxContainer panel = Menu.Panel(into, _tight ? 8 : 12, _tight ? 250 : 280, sides: 16, above: 16);
        Menu.Tag(panel, T("Land"));
        var climates = new GridContainer { Columns = 4 };
        foreach (string gap in (ReadOnlySpan<string>)["h_separation", "v_separation"]) climates.AddThemeConstantOverride(gap, 5);
        panel.AddChild(climates);
        for (int n = 0; n < Drawing.Climates.Length; n++)
        {
            int climate = n;
            _climates.Add(Tile(climates, $"Climate{n}", _tight ? 46 : 52, (on, box, _) => PaintClimate(on, box.Grow(-5), climate), () => { if (_paper.Drawing.Climate != climate) _paper.Do(_paper.Drawing with { Climate = climate }); })); // no text
        }
        // The last field: the same drawing with other bays, rocks and trees.
        Tile(climates, "Chance", _tight ? 46 : 52, (on, box, _) => Look.Icon(on, "chance", box.GetCenter(), 28, new Color("dfe9ef")), () => _paper.Do(_paper.Drawing with { Luck = (_paper.Drawing.Luck + 1) % 10_000 })); // no text
        Menu.Tag(panel, T("Players"));
        HBoxContainer places = Menu.Row(panel, 4);
        for (int n = 2; n <= 8; n++)
        {
            int count = n;
            _places.Add(Tile(places, $"Places{n}", 42, (on, box, lit) => Look.Plain(on, box.GetCenter() + new Vector2(0, 7), $"{count}", 20, lit ? Colors.White : Menu.Ink, HorizontalAlignment.Center, Look.Strong), () => _paper.Do(_paper.Drawing with { Places = count, Starts = null, Vents = null }))); // no text
        }
        Menu.Line(panel);
        _sea = Tile(panel, "Tide", _tight ? 54 : 62, (on, box, _) => // no text
        {
            string name = _paper.Flooded ? T("High water") : T("Low water");
            Look.Icon(on, _paper.Flooded ? "rise" : "fall", new Vector2(34, box.GetCenter().Y), 32, Menu.Sea);
            Look.Plain(on, new Vector2(62, box.GetCenter().Y + 8), name, Menu.Letters(name, 22, box.Size.X - 72, Look.Strong), Menu.Ink, font: Look.Strong);
        }, () => { _paper.Flooded = !_paper.Flooded; Refresh(); });
        _repair = Menu.Key(panel, T("Repair"), _paper.Repair, 0, _tight ? 54 : 60, Menu.Kind.Plain, 24, "repair");
        _repair.Name = "RepairCoast"; // no text
        foreach (string state in (ReadOnlySpan<string>)["icon_normal_color", "font_color"]) _repair.AddThemeColorOverride(state, new Color("ffb3a3"));
        _stuck = Menu.Words(panel, "", _tight ? 18 : 21, new Color("ffb3a3"), wrap: 100); // no text
        (_stuck.Name, _stuck.Visible) = ("Stuck", false); // no text
        Menu.Gap(panel);
        Menu.Tag(panel, T("Share"));
        _copy = Menu.Key(panel, T("Copy code"), Copy, 0, 48, size: 20, icon: "link");
        _copy.Name = "CopyCode"; // no text
        Menu.Key(panel, T("Paste code"), Paste, 0, 48, size: 20, icon: "folder").Name = "PasteCode"; // no text
    }

    private static void PaintClimate(CanvasItem on, Rect2 box, int climate)
    {
        (string sand, string grass, string stone, string wood) = OwnInk.Of(climate);
        on.DrawRect(box, new Color("134a63"));
        Vector2 m = box.GetCenter();
        float w = box.Size.X, h = box.Size.Y;
        on.DrawColoredPolygon([box.Position + new Vector2(w * 0.05f, h), box.Position + new Vector2(w * 0.12f, h * 0.45f), box.Position + new Vector2(w * 0.5f, h * 0.2f), box.Position + new Vector2(w, h * 0.3f), box.End], new Color(sand));
        on.DrawColoredPolygon([box.Position + new Vector2(w * 0.22f, h), box.Position + new Vector2(w * 0.28f, h * 0.55f), box.Position + new Vector2(w * 0.58f, h * 0.34f), box.Position + new Vector2(w, h * 0.42f), box.End], new Color(grass));
        on.DrawColoredPolygon([m + new Vector2(w * 0.04f, h * 0.3f), m + new Vector2(w * 0.16f, -h * 0.02f), m + new Vector2(w * 0.36f, h * 0.3f)], new Color(stone));
        on.DrawCircle(m + new Vector2(-w * 0.08f, h * 0.3f), h * 0.12f, new Color(wood), true, -1, true);
    }

    // ---- What changes ----

    private void Refresh()
    {
        if (_play == null) return;
        Drawing d = _paper.Drawing;
        if (!_name.HasFocus() && _name.Text != d.Name) _name.Text = d.Name;
        for (int n = 0; n < _tools.Count; n++) _tools[n].Mark(n == (int)_paper.Tool);
        for (int n = 0; n < _sizes.Count; n++) _sizes[n].Mark(n == _paper.BrushSize && _paper.Tool <= OwnTool.Wood);
        for (int n = 0; n < _fair.Count; n++) _fair[n].Mark(n == (int)_paper.Fair);
        for (int n = 0; n < _climates.Count; n++) _climates[n].Mark(n == d.Climate);
        for (int n = 0; n < _places.Count; n++) _places[n].Mark(n + 2 == d.Count);
        _sea.Mark(false);
        (_undo.Disabled, _redo.Disabled) = (!_paper.CanUndo, !_paper.CanRedo);
        _repair.Visible = _paper.Repairs || _paper.CanRepair;
        _repair.Disabled = _paper.Repairs;
        SayStuck();
        (_play.Disabled, _copy.Disabled) = (_paper.IsEmpty || _paper.Waits, _paper.IsEmpty || _paper.Waits);
        _save = 0.5;
    }

    public override void _Process(double delta)
    {
        if (_copied > 0 && (_copied -= delta) <= 0) _copy.Text = T("Copy code").Caps();
        if (_save > 0 && _paper.IsReal && (_save -= delta) <= 0) Keep();
    }

    /// <summary>Everything is kept by itself, as soon as there is a picture of it. An empty paper is nothing to keep.</summary>
    private void Keep()
    {
        _save = 0;
        Drawing d = _paper.Drawing;
        if (_paper.IsEmpty) return;
        string code = Code.Write(d);
        // The picture belongs to this drawing or is not there. It comes when the land is ready, also when the page is opened again.
        Image? photo = _paper.IsReal ? _paper.Photo : null;
        if (code == _kept && (photo == null || OwnShelf.Picture(_id) != null)) return;
        if (OwnShelf.Save(_id, d, photo)) _kept = code;
    }

    private void Copy()
    {
        string code = Code.Write(_paper.Drawing.Short());
        DisplayServer.ClipboardSet(code);
        // How long it is, because some messages take no more than 2000 letters.
        _copy.Text = T($"Copied: {code.Length:N0} letters").Caps();
        _copy.AddThemeColorOverride("font_color", code.Length > 2000 ? Menu.Gold : Look.Good);
        _copied = 4;
    }

    private void Paste()
    {
        if (OwnCoast.Find(DisplayServer.ClipboardGet()) is { } drawing) { Begin(drawing); return; }
        Say(T("No code of a coast"));
    }

    /// <summary>Another drawing on this table. The one before keeps its own file.</summary>
    private void Begin(Drawing drawing)
    {
        Keep();
        (_id, _kept) = (OwnShelf.NewId(), "");
        _paper.Open(drawing);
        _name.Text = drawing.Name;
    }

    // It stays where the button was until he has changed something.
    private void SayStuck()
    {
        _stuck.Visible = _paper.IsStuck;
        if (!_paper.IsStuck) return;
        bool moves = _paper.Made!.Coast.Marks.All(m => m.Fault is Fault.Close or Fault.Poor);
        _stuck.Text = moves ? T("Repair can do no more. Move the start that blinks, or draw more land there.") : T("Repair can do no more. Draw it another way where it blinks.");
    }

    private Label? _said;
    private void Say(string words)
    {
        _said?.QueueFree();
        _said = Menu.Words(_paper, words, 24, new Color("ffb3a3"), Look.Strong);
        _said.HorizontalAlignment = HorizontalAlignment.Center;
        _said.SetAnchorsAndOffsetsPreset(LayoutPreset.TopWide);
        _said.Position += new Vector2(0, 24);
        Label said = _said;
        GetTree().CreateTimer(3).Timeout += () => { if (IsInstanceValid(said)) said.QueueFree(); };
    }

    private void Play()
    {
        Keep();
        Drawing d = _paper.Drawing;
        string title = OwnCoast.TitleOf(d);
        // The land that is ready goes along, so nobody draws it again.
        if (_paper.IsReal && _paper.Made is { } made) Coast.Keep(title, made.Coast);
        Done?.Invoke(title);
    }

    /// <summary>Back, and what Esc does: first the window, then what the hand is at.</summary>
    public void Leave()
    {
        if (_window != null) { Close(); return; }
        if (_name.HasFocus()) { _name.ReleaseFocus(); return; }
        if (_paper.Drop()) return;
        Keep();
        Done?.Invoke(null);
    }

    // By the letter on the key, because Z and Y change places on a German keyboard. In a language without them by the place.
    private static Key Letter(InputEventKey key) => key.Keycode is >= Godot.Key.A and <= Godot.Key.Z ? key.Keycode : key.PhysicalKeycode;

    public override void _UnhandledKeyInput(InputEvent input)
    {
        if (input is not InputEventKey { Pressed: true } key || _window != null || _name.HasFocus()) return;
        if (key.IsCommandOrControlPressed() && Letter(key) is Godot.Key.Z or Godot.Key.Y)
        {
            if (Letter(key) == Godot.Key.Y || key.ShiftPressed) _paper.Redo(); else _paper.Undo();
            GetViewport().SetInputAsHandled();
        }
        else if (!key.Echo && key.PhysicalKeycode == Godot.Key.Space) { _paper.Flooded = !_paper.Flooded; Refresh(); GetViewport().SetInputAsHandled(); }
        else if (!key.Echo && key.PhysicalKeycode is >= Godot.Key.Key1 and <= Godot.Key.Key9) { _paper.Tool = (OwnTool)(key.PhysicalKeycode - Godot.Key.Key1); Refresh(); GetViewport().SetInputAsHandled(); }
    }
}

/// <summary>A key with a picture on it, of which one of its row is chosen.</summary>
internal sealed partial class OwnTile(Action<CanvasItem, Rect2, bool> paint) : SetupScreen.Tile
{
    public void Mark(bool chosen) { Chosen = chosen; QueueRedraw(); }
    public bool IsChosen => Chosen;

    public override void _Draw()
    {
        Look.Turn(this);
        bool hot = IsHovered();
        var box = new Rect2(Vector2.Zero, Size);
        // As the other tiles, but without the tick: it would lie on the small pictures.
        Look.Part(this, box, Chosen ? new Color("1f5f86") : new Color(0.55f, 0.78f, 0.90f, hot ? 0.20f : 0.08f), Chosen ? Menu.Sea : new Color(0.55f, 0.75f, 0.84f, hot ? 0.8f : 0.24f), Chosen ? 3 : 1);
        paint(this, box, Chosen);
    }

    protected override void Paint() { }
}
