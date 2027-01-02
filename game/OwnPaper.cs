using Godot;
using TidebreakWars.NewCoast;

namespace TidebreakWars.Game;

/// <summary>What the hand holds: a brush, or something to put down.</summary>
internal enum OwnTool { Sea, Flats, Land, Cliff, Wood, Start, Fortress, Fort, Village }

/// <summary>
/// The paper on which the player draws his coast. It keeps every step, so that each can be taken back, shows strokes at once and the real land some seconds later, and marks what is unfair.
/// The page around it is <see cref="OwnScreen"/>.
/// </summary>
internal sealed partial class OwnPaper : Control
{
    /// <summary>Something is new: the drawing, the land, a mark. The page looks at everything again.</summary>
    public event Action? Changed;
    /// <summary>There is no room for one more.</summary>
    public event Action? Full;

    public OwnTool Tool { get; set; } = OwnTool.Land;
    public int BrushSize { get; set; } = 4;
    public Fair Fair { get; set; }
    public Drawing Drawing => _steps[_at].Drawing;
    /// <summary>The newest coast that is ready, of this drawing or of one before it.</summary>
    public OwnMade? Made { get; private set; }
    /// <summary>What is on the screen is the real land of this drawing.</summary>
    public bool IsReal => Made?.Drawing == Drawing && !_painting && !Waits;
    /// <summary>The coast that lies under the drawing is still being made. Until then the paper is empty and nobody draws.</summary>
    public bool Waits { get; private set; }
    public bool Busy => _maker.Busy || _wait > 0 || Waits;
    public bool Repairs { get; private set; }
    /// <summary>What is wrong can be put right: the game has not tried it on this drawing yet.</summary>
    public bool CanRepair => IsReal && Made!.Coast.Marks.Count > 0 && Code.Write(Drawing with { Name = "" }) != _asGoodAsItGets;
    private string _asGoodAsItGets = "";
    /// <summary>The game has tried, and something is still wrong: that is for the player to change.</summary>
    public bool IsStuck => IsReal && Made!.Coast.Marks.Count > 0 && !CanRepair;
    /// <summary>What it asks the player to do, and where on this control it stands: beside each place that calls him.</summary>
    public IReadOnlyList<(string Text, Rect2 Box)> Calls => _calls;
    private readonly List<(string Text, Rect2 Box)> _calls = [];
    /// <summary>For the self-test: these places call as if the game could not put them right.</summary>
    internal Mark[]? Pretended { get; set; }
    /// <summary>Nothing is on the paper.</summary>
    public bool IsEmpty => Drawing is { Strokes.Count: 0, Under: 0, Starts: null, Forts: null, Villages: null };
    /// <summary>The sea on this paper: it is low, or high.</summary>
    public bool Flooded { get; set; }

    private readonly record struct Step(Drawing Drawing, Paper? Paper);
    private readonly List<Step> _steps = [];
    private int _at;
    private readonly OwnMaker _maker = new();
    private double _wait; // so many seconds until the drawing goes to the maker
    private Paper _paper = null!;
    private ColorRect _sheet = null!;
    private Marks _marks = null!;
    private readonly ShaderMaterial _ink = new() { Shader = GD.Load<Shader>("res://own_paper.gdshader") };
    private ImageTexture? _now, _then, _colour, _height;
    private byte[] _kinds = [];
    private bool _dirty;
    private float _level, _fresh = 1;
    private double _clock;
    private const int MostSteps = 300, PapersKept = 24;

    public OwnPaper(Drawing drawing) { _steps.Add(new(new Drawing { Wide = drawing.Wide, High = drawing.High, Climate = drawing.Climate, Places = drawing.Count, Name = drawing.Name }, null)); _begin = drawing; MouseFilter = MouseFilterEnum.Stop; ClipContents = true; FocusMode = FocusModeEnum.None; }

    /// <summary>The open sea around the sheet, as on a chart: so the sheet lies in one large picture, and not between two dark holes.</summary>
    public override void _Draw()
    {
        DrawRect(new Rect2(Vector2.Zero, Size), new Color("082238"));
        float step = _sheet.Size.X / 8;
        if (step < 20) return;
        var line = new Color(Kit.Chosen, 0.08f);
        for (float x = _sheet.Position.X % step; x < Size.X; x += step) DrawLine(new Vector2(x, 0), new Vector2(x, Size.Y), line, 1);
        for (float y = _sheet.Position.Y % step; y < Size.Y; y += step) DrawLine(new Vector2(0, y), new Vector2(Size.X, y), line, 1);
        DrawRect(new Rect2(_sheet.Position, _sheet.Size).Grow(1.5f), new Color(Kit.Chosen, 0.16f), false, 2);
        DrawRect(new Rect2(Vector2.Zero, Size), Kit.Corner, false, 2);
    }

    public override void _Ready()
    {
        AddChild(_sheet = new ColorRect { Material = _ink, MouseFilter = MouseFilterEnum.Ignore });
        AddChild(_marks = new Marks(this) { MouseFilter = MouseFilterEnum.Ignore });
        _ink.SetShaderParameter("cloud_map", GD.Load<Texture2D>("res://assets/terrain/clouds.webp"));
        LayoutDirection = LayoutDirectionEnum.Ltr; // a map is the same in every language
        Resized += Fit;
        MouseExited += () => { _marks.Mouse = null; };
        Open(_begin);
    }
    private readonly Drawing _begin;

    /// <summary>The page closes. Not when the paper only moves to another place in it.</summary>
    public void Close()
    {
        _maker.Close();
        Made = null;
    }

    // ---- The steps ----

    public bool CanUndo => _at > 0 && !_painting && !Repairs && !Waits;
    public bool CanRedo => _at < _steps.Count - 1 && !_painting && !Repairs && !Waits;
    public void Undo() { if (CanUndo) { _at--; Unfold(false); } }
    public void Redo() { if (CanRedo) { _at++; Unfold(false); } }

    /// <summary>One step more. What was taken back before it is gone.</summary>
    /// <returns>Whether there was room for it: what cannot be written cannot be played on or kept.</returns>
    public bool Do(Drawing drawing, Paper? paper = null)
    {
        if (Waits) return false;
        if (!Code.Fits(drawing)) { Unfold(false); Full?.Invoke(); return false; }
        _steps.RemoveRange(_at + 1, _steps.Count - _at - 1);
        _steps.Add(new(drawing, paper));
        if (_steps.Count > MostSteps) _steps.RemoveAt(0);
        _at = _steps.Count - 1;
        if (_at >= PapersKept) _steps[_at - PapersKept] = _steps[_at - PapersKept] with { Paper = null };
        Unfold(false);
        return true;
    }

    /// <summary>The name is no step: nobody wants to take back its letters. The land has nothing to do with it.</summary>
    public void Rename(string name)
    {
        // What looks like one letter can count as two and more.
        while (name.Length > Drawing.MostName) name = name[..^(char.IsLowSurrogate(name[^1]) ? 2 : 1)];
        bool real = IsReal;
        for (int n = 0; n < _steps.Count; n++) _steps[n] = _steps[n] with { Drawing = _steps[n].Drawing with { Name = name } };
        if (real) Made = Made! with { Drawing = Drawing };
    }

    /// <summary>Something else begins: another paper, or a coast of a friend. It has steps of its own, or going back would write one coast over the other.</summary>
    public async void Open(Drawing drawing)
    {
        int turn = ++_opens;
        _asGoodAsItGets = "";
        (_held, _painting, Repairs) = (null, false, false);
        if (!Below.IsReady(drawing.Under))
        {
            // The coast under it takes seconds.
            Waits = true;
            Begin(new Drawing { Wide = drawing.Wide, High = drawing.High, Climate = drawing.Climate, Places = drawing.Count, Name = drawing.Name });
            Task work = Beside.Run(() => { try { Below.Begin(drawing.Under); } catch (Exception problem) { if (!Beside.Ends) GD.PushWarning($"Coast {drawing.Under}: {problem.Message}"); } });
            while (!work.IsCompleted) { await Task.Delay(30); if (!IsInstanceValid(this) || turn != _opens) return; }
            drawing = drawing with { Name = Drawing.Name };
        }
        Waits = false;
        Begin(drawing);
    }
    private int _opens; // goes up with every paper: what an older one waited for does not count any more

    private void Begin(Drawing drawing)
    {
        _steps.Clear();
        _steps.Add(new(drawing, null));
        _at = 0;
        Unfold(true);
        Fit();
    }

    private void Unfold(bool first)
    {
        _few = null;
        Step step = _steps[_at];
        if (step.Paper == null) _steps[_at] = step = step with { Paper = new Paper(step.Drawing) };
        bool other = first || _paper.Wide != step.Paper!.Wide || _paper.High != step.Paper.High || !SameLook(step.Drawing);
        _paper = step.Paper!;
        if (other) { Made = null; (_colour, _height, _then) = (null, null, null); _ink.SetShaderParameter("has", 0f); _ink.SetShaderParameter("had", 0f); Dye(); Fit(); }
        _dirty = true;
        // Of an empty sea nothing is made: he sees only water until he paints.
        if (IsEmpty) { _maker.Rest(); _wait = 0; if (Made != null) { Made = null; _ink.SetShaderParameter("has", 0f); } }
        else Ask(first ? 0.01 : 0.35);
        Changed?.Invoke();
    }

    private Drawing? _look;
    private bool SameLook(Drawing d) => _look is { } l && l.Climate == d.Climate && l.Wide == d.Wide && l.High == d.High;

    private void Dye()
    {
        _look = Drawing;
        (string sand, string grass, string stone, string wood) = OwnInk.Of(Drawing.Climate);
        foreach ((string name, string code) in (ReadOnlySpan<(string, string)>)[("sand", sand), ("grass", grass), ("stone", stone), ("wood", wood)]) _ink.SetShaderParameter(name, Hdr.Numbers(new Color(code))); // no text
        _ink.SetShaderParameter("size", new Vector2(Drawing.WideM, Drawing.HighM));
    }

    private void Ask(double wait) { _maker.Rest(); _wait = wait; }

    /// <summary>The game puts right what is wrong. It is one step, so it can be taken back.</summary>
    public void Repair()
    {
        if (Repairs || Waits || Made is not { Coast.Marks.Count: > 0 }) return;
        (Repairs, _wait) = (true, 0);
        _maker.Want(Drawing, repair: true);
        Changed?.Invoke();
    }

    // ---- Every picture ----

    public override void _Process(double delta)
    {
        _clock += delta;
        _level = Mathf.MoveToward(_level, Flooded ? 3 : 0, (float)delta * 1.5f);
        _ink.SetShaderParameter("level", _level);
        if (_fresh < 1) _ink.SetShaderParameter("fresh", _fresh = Math.Min(1, _fresh + (float)delta * 1.6f));
        if (_wait > 0 && !_painting && _held == null && (_wait -= delta) <= 0) { _wait = 0; _maker.Want(Drawing); }
        if (_maker.TakeRepaired() is { } better)
        {
            Repairs = false;
            better = better with { Name = Drawing.Name }; // he may have written it meanwhile
            _asGoodAsItGets = Code.Write(better with { Name = "" });
            // It is a step of its own only when something could be done.
            if (Code.Write(better) != Code.Write(Drawing)) Do(better); else { Ask(0.01); Changed?.Invoke(); }
        }
        else if (Repairs && !_maker.Busy) { Repairs = false; Changed?.Invoke(); }
        if (_held == null && _maker.Take() is { } made && made.Drawing with { Name = "" } == Drawing with { Name = "" } && !_painting) Show(made);
        if (_dirty) Ink();
        _marks.QueueRedraw();
    }

    private void Show(OwnMade made)
    {
        // The renderer gets both pictures at once; they are ready to be copied.
        ImageTexture colour = Handed.Texture(made.Colour!), height = Handed.Texture(made.Height!);
        bool had = _colour != null;
        if (had) { _ink.SetShaderParameter("old_colour", _colour!); _ink.SetShaderParameter("old_height", _height!); }
        _ink.SetShaderParameter("colour_map", colour);
        _ink.SetShaderParameter("height_map", height);
        _ink.SetShaderParameter("had", had ? 1f : 0f);
        _ink.SetShaderParameter("has", 1f);
        _ink.SetShaderParameter("fresh", _fresh = 0);
        (_colour, _height) = (colour, height);
        // What was painted since is still a stroke: nothing now.
        _then = Handed.Texture(Kinds());
        _ink.SetShaderParameter("made_kind", _then);
        Made = made with { Drawing = Drawing, Colour = null, Height = null };
        Changed?.Invoke();
    }

    private static readonly uint[] _channels = [0, 0x0000FF00, 0x0000FFFF, 0x00FFFFFF, 0xFF00FFFF, 0x00006000];

    private Image Kinds()
    {
        byte[] kind = _paper.Kind;
        if (_kinds.Length != kind.Length * 4) _kinds = new byte[kind.Length * 4];
        Span<uint> to = System.Runtime.InteropServices.MemoryMarshal.Cast<byte, uint>(_kinds.AsSpan());
        for (int n = 0; n < kind.Length; n++) to[n] = _channels[kind[n]];
        return Image.CreateFromData(_paper.Wide, _paper.High, false, Image.Format.Rgba8, _kinds);
    }

    private void Ink()
    {
        _dirty = false;
        Image kinds = Kinds();
        if (_now != null && _now.GetSize() == new Vector2(_paper.Wide, _paper.High)) { _now.Update(kinds); kinds.Dispose(); }
        else _ink.SetShaderParameter("now_kind", _now = Handed.Texture(kinds));
    }

    /// <summary>The paper as large as fits, in the middle.</summary>
    private void Fit()
    {
        if (_sheet == null || Size.X < 8) return;
        float scale = Math.Min(Size.X / Drawing.WideM, Size.Y / Drawing.HighM);
        Vector2 size = new Vector2(Drawing.WideM, Drawing.HighM) * scale;
        (_sheet.Position, _sheet.Size) = ((Size - size) / 2, size);
        QueueRedraw();
        _marks.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
    }

    /// <summary>The small picture for the set-up.</summary>
    public Image? Photo => Made?.Photo;

    // ---- Places ----

    private Vector2 OnScreen(float x, float z) => _sheet.Position + new Vector2(x / Drawing.WideM, z / Drawing.HighM) * _sheet.Size;
    private Vector2 OnScreen(Peg s) => OnScreen(s.X * Peg.Step, s.Y * Peg.Step);
    /// <summary>In m.</summary>
    private Vector2 OnPaper(Vector2 mouse) => (mouse - _sheet.Position) / _sheet.Size * new Vector2(Drawing.WideM, Drawing.HighM);
    /// <summary>For the self-test: where a place of the paper, in m, is on the screen.</summary>
    public Vector2 Where(float x, float z) => GlobalPosition + OnScreen(x, z);
    private float Pixels(float metres) => metres / Drawing.WideM * _sheet.Size.X;

    /// <summary>What stands on the paper: what the player has put there, else what the game has laid.</summary>
    public IReadOnlyList<Peg> Starts => Drawing.Starts ?? Laid?.Coast.LaidStarts ?? [];
    public IReadOnlyList<Keep> Forts => Drawing.Forts ?? Laid?.Coast.LaidForts ?? [];
    public IReadOnlyList<Peg> Villages => Drawing.Villages ?? Laid?.Coast.LaidVillages ?? [];
    public IReadOnlyList<Veins> Vents => Drawing.Vents ?? Laid?.Coast.LaidVents ?? [];
    private OwnMade? Laid => Made?.Coast.Places == Drawing.Count ? Made : null; // of a drawing for other players nothing can be taken over

    // ---- The hand ----

    private bool _painting;
    private readonly List<(float X, float Z)> _hand = [];
    private Brush _brush;

    private enum What { Start, Fort, Village, Vent }
    private sealed record Held(What What, int Number, int Part);
    private Held? _held;
    private Vector2 _heldAt;
    private bool _heldMoved;

    private static Brush BrushOf(OwnTool tool) => (Brush)tool;
    private bool Paints => Tool <= OwnTool.Wood;

    public override void _GuiInput(InputEvent input)
    {
        if (Repairs || Waits) return;
        switch (input)
        {
            case InputEventMouseButton { ButtonIndex: MouseButton.WheelUp or MouseButton.WheelDown, Pressed: true } wheel:
                BrushSize = Math.Clamp(BrushSize + (wheel.ButtonIndex == MouseButton.WheelUp ? 1 : -1), 0, Drawing.Sizes.Length - 1);
                Changed?.Invoke();
                AcceptEvent();
                break;
            case InputEventMouseButton { ButtonIndex: MouseButton.Left or MouseButton.Right } button:
                _marks.Mouse = button.Position;
                if (button.Pressed) Press(button.Position, button.ButtonIndex == MouseButton.Right); else Release();
                AcceptEvent();
                break;
            case InputEventMouseMotion motion:
                _marks.Mouse = motion.Position;
                Move(motion.Position);
                break;
        }
    }

    private void Press(Vector2 mouse, bool right)
    {
        if (_painting || _held != null) { Release(); return; }
        Vector2 at = OnPaper(mouse);
        // Beside the paper a stroke may begin, but nothing stands there.
        bool beside = !new Rect2(_sheet.Position, _sheet.Size).HasPoint(mouse);
        at = new(Math.Clamp(at.X, -200, Drawing.WideM + 200), Math.Clamp(at.Y, -200, Drawing.HighM + 200));
        if (Under(mouse) is { } thing)
        {
            if (right) { Remove(thing); return; }
            (_held, _heldAt, _heldMoved) = (thing, at, false);
            return;
        }
        if (!right && !Paints) { if (!beside) Put(at); return; }
        // The right button is always the sea: it takes away what was painted.
        (_painting, _brush) = (true, right ? Brush.Sea : BrushOf(Tool));
        _maker.Rest();
        _hand.Clear();
        _hand.Add((at.X, at.Y));
        _paper = _paper.Copy();
        _paper.Dab(_brush, BrushSize, Fair, at.X, at.Y, at.X, at.Y);
        _dirty = true;
    }

    private void Move(Vector2 mouse)
    {
        Vector2 at = OnPaper(mouse);
        if (_held != null) { _heldMoved |= at.DistanceTo(_heldAt) > 12; if (_heldMoved) _heldAt = new(Math.Clamp(at.X, 0, Drawing.WideM), Math.Clamp(at.Y, 0, Drawing.HighM)); return; }
        if (!_painting) return;
        (float x, float z) = _hand[^1];
        at = new(Math.Clamp(at.X, -200, Drawing.WideM + 200), Math.Clamp(at.Y, -200, Drawing.HighM + 200));
        if (at.DistanceTo(new(x, z)) < 3) return;
        _hand.Add((at.X, at.Y));
        _paper.Dab(_brush, BrushSize, Fair, x, z, at.X, at.Y);
        _dirty = true;
    }

    private void Release()
    {
        if (_held is { } held)
        {
            _held = null;
            if (_heldMoved) Place(held, Peg.At(_heldAt.X, _heldAt.Y));
            return;
        }
        if (!_painting) return;
        _painting = false;
        int size = Drawing.Sizes[BrushSize];
        var stroke = new Stroke(_brush, BrushSize, Fair, Drawing.Thin(_hand, Math.Max(6, size / 7f)));
        Drawing next = Drawing.With(stroke);
        // Full: what is covered goes first.
        if (!Code.Fits(next)) next = next.Tidy();
        Paper paper = _steps[_at].Paper!.Copy();
        paper.Lay(stroke);
        Main.Click();
        Do(next, paper);
    }

    /// <summary>The hand lets go without having done anything.</summary>
    public bool Drop()
    {
        if (!_painting && _held == null) return false;
        (_painting, _held) = (false, null);
        Unfold(false);
        return true;
    }

    // ---- Things ----

    private Held? Under(Vector2 mouse)
    {
        Held? best = null;
        float least = 1;
        void Look(What what, int number, int part, Peg at, float reach) { float far = mouse.DistanceTo(OnScreen(at)) / reach; if (far < least) (least, best) = (far, new(what, number, part)); }
        for (int n = 0; n < Starts.Count; n++) Look(What.Start, n, 0, Starts[n], 19);
        for (int n = 0; n < Forts.Count; n++) Look(What.Fort, n, 0, Forts[n].At, 17);
        for (int n = 0; n < Villages.Count; n++) Look(What.Village, n, 0, Villages[n], 14);
        for (int n = 0; n < Vents.Count; n++) for (int k = 0; k < Vents[n].At.Length; k++) Look(What.Vent, n, k, Vents[n].At[k], 9);
        return best;
    }

    // On paper that is no square a quarter can turn a place out of it: such a copy is left out, or stays at the edge when it is moved.
    private static IEnumerable<Peg> Copies(Peg at, Fair fair, Drawing d, bool all = false) => Drawing.Copies(at, fair, d.Wide, d.High).Where(p => all || p.X >= 0 && p.Y >= 0 && p.X <= d.Wide && p.Y <= d.High).Select(p => new Peg(Math.Clamp(p.X, 0, d.Wide), Math.Clamp(p.Y, 0, d.High)));

    /// <summary>Puts down what the hand holds, and its copies when everybody gets the same.</summary>
    private void Put(Vector2 at)
    {
        Peg[] places = [.. Copies(Peg.At(at.X, at.Y), Fair, Drawing).Distinct()];
        switch (Tool)
        {
            case OwnTool.Start:
            {
                // The first one that is put down begins anew: the places of the game go.
                var starts = Drawing.Starts?.ToList() ?? (_few is { } lone ? [lone] : []);
                foreach (Peg p in places) { if (starts.Any(s => Far(s, p) < 34)) continue; if (starts.Count == 8) starts.RemoveAt(0); starts.Add(p); }
                _few = starts.Count < 2 ? starts[0] : null;
                if (_few != null) { Main.Click(); Changed?.Invoke(); return; } // one alone is no match yet
                Give((Drawing with { Starts = starts, Places = starts.Count, Vents = null }).Round());
                break;
            }
            case OwnTool.Fortress or OwnTool.Fort:
            {
                List<Keep> forts = [.. Forts];
                foreach (Peg p in places) { forts.RemoveAll(f => Far(f.At, p) < 22); forts.Add(new(p, Tool == OwnTool.Fortress)); }
                while (forts.Count > Drawing.MostKeeps) forts.RemoveAt(0);
                Give(Drawing with { Forts = forts, Vents = null });
                break;
            }
            case OwnTool.Village:
            {
                List<Peg> villages = [.. Villages];
                villages.AddRange(places);
                while (villages.Count > Drawing.MostVillages) villages.RemoveAt(0);
                Give(Drawing with { Villages = villages });
                break;
            }
        }
        static float Far(Peg a, Peg b) => new Vector2(a.X - b.X, a.Y - b.Y).Length();
    }
    private Peg? _few; // the first start place, while it is alone

    private void Give(Drawing drawing) { _few = null; Main.Click(); Do(drawing, _steps[_at].Paper); }

    private void Place(Held held, Peg to)
    {
        Main.Click();
        // Where everybody gets the same, what stands at the place of its copies goes along.
        Peg from = held.What switch { What.Start => Starts[held.Number], What.Fort => Forts[held.Number].At, What.Village => Villages[held.Number], _ => Vents[held.Number].At[held.Part] };
        (Peg From, Peg To)[] moves = [.. Copies(from, Fair, Drawing, all: true).Zip(Copies(to, Fair, Drawing, all: true))];
        Peg Moved(Peg at, bool own) => own ? to : moves.Skip(1).Where(m => Math.Abs(m.From.X - at.X) + Math.Abs(m.From.Y - at.Y) < 10).Select(m => (Peg?)m.To).FirstOrDefault() ?? at;
        Give((held.What switch
        {
            What.Start => Drawing with { Starts = [.. Starts.Select((s, n) => Moved(s, n == held.Number))], Places = Starts.Count },
            What.Fort => Drawing with { Forts = [.. Forts.Select((f, n) => f with { At = Moved(f.At, n == held.Number) })] },
            What.Village => Drawing with { Villages = [.. Villages.Select((v, n) => Moved(v, n == held.Number))] },
            _ => Drawing with { Vents = [.. Vents.Select((v, n) => new Veins(v.Kind, [.. v.At.Select((p, k) => Moved(p, n == held.Number && k == held.Part))]))] },
        }).Round());
    }

    private void Remove(Held held)
    {
        switch (held.What)
        {
            case What.Start when Starts.Count > 2: Give(Drawing with { Starts = [.. Starts.Where((_, n) => n != held.Number)], Places = Starts.Count - 1, Vents = null }); break;
            case What.Fort: Give(Drawing with { Forts = [.. Forts.Where((_, n) => n != held.Number)], Vents = null }); break;
            case What.Village: Give(Drawing with { Villages = [.. Villages.Where((_, n) => n != held.Number)] }); break;
        }
    }

    // ---- What is drawn over it ----

    private sealed partial class Marks(OwnPaper paper) : Control
    {
        public Vector2? Mouse;
        private static readonly Color Edge = new("050d14");

        public override void _Draw()
        {
            OwnPaper p = paper;
            var sheet = new Rect2(p._sheet.Position, p._sheet.Size);
            Faults(p);
            if (p.IsEmpty && !p._painting && Mouse == null) Hand(p);
            foreach (Veins group in p.Vents)
                foreach (Peg at in group.At) if (group.Kind == VeinSalvage) { DrawCircle(p.OnScreen(at), 3.6f, Edge, true, -1, true); DrawCircle(p.OnScreen(at), 2.4f, new Color("d6dde0"), true, -1, true); }
                    else { DrawCircle(p.OnScreen(at), 6, Edge, true, -1, true); DrawCircle(p.OnScreen(at), 4.4f, Menu.Gold, true, -1, true); }
            for (int n = 0; n < p.Villages.Count; n++) Disc(p.At(What.Village, n, p.Villages[n]), "home", new Color("e2d3ae"), 11);
            for (int n = 0; n < p.Forts.Count; n++) Disc(p.At(What.Fort, n, p.Forts[n].At), "fortress", new Color("d7a8ff"), p.Forts[n].Great ? 17 : 13);
            HashSet<int> bad = p.IsReal ? [.. p.Made!.Coast.Marks.Where(m => m.Fault != Fault.NoWay).Select(m => m.Start)] : [];
            for (int n = 0; n < p.Starts.Count; n++) Start(p.At(What.Start, n, p.Starts[n]), $"{n + 1}", bad.Contains(n)); // no text
            if (p._few is { } few) Start(p.OnScreen(few), "1", false); // no text
            if (p._held is { What: What.Vent } vent) { Vector2 at = p.OnScreen(p._heldAt.X, p._heldAt.Y); DrawCircle(at, 9, Edge, true, -1, true); DrawCircle(at, 7, p.Vents[vent.Number].Kind == VeinSalvage ? new Color("d6dde0") : Menu.Gold, true, -1, true); }
            Axes(p, sheet);
            Call(p, sheet);
            Pointer(p, sheet);
            if (p.Busy) Working(new Vector2(sheet.End.X - 30, sheet.Position.Y + 30));
        }

        private const int VeinSalvage = 15;

        private void Disc(Vector2 at, string icon, Color colour, float reach)
        {
            DrawCircle(at, reach + 2.5f, Edge, true, -1, true);
            DrawCircle(at, reach, colour, true, -1, true);
            Look.Icon(this, icon, at, reach * 1.35f, Edge);
        }

        private void Start(Vector2 at, string number, bool bad)
        {
            Color colour = bad ? Look.Danger : new Color("eaf4f8");
            DrawCircle(at, 18, Edge, true, -1, true);
            DrawCircle(at, 15.5f, colour, true, -1, true);
            Look.Plain(this, at + new Vector2(0, 8), number, 23, bad ? Colors.White : Edge, HorizontalAlignment.Center, Look.Strong);
        }

        /// <summary>A way that is missing is a red line from one side of the gap to the other; what is wrong with a start is at its place.</summary>
        private void Faults(OwnPaper p)
        {
            if (!p.IsReal) return;
            float beat = 0.5f + 0.5f * Mathf.Sin((float)p._clock * 4);
            // What the game cannot put right calls the player: rings that nobody overlooks.
            if (p.IsStuck)
                foreach (Mark m in p.Made!.Coast.Marks)
                    for (int ring = 0; ring < 2; ring++)
                    {
                        float age = (float)((p._clock / 1.4 + ring * 0.5) % 1);
                        DrawArc((p.OnScreen(m.X, m.Z) + p.OnScreen(m.ToX, m.ToZ)) / 2, 20 + 70 * age, 0, Mathf.Tau, 64, new Color(Look.Danger, 1 - age), 7 * (1 - age) + 1, true);
                    }
            foreach (Mark m in p.Made!.Coast.Marks)
            {
                Vector2 from = p.OnScreen(m.X, m.Z), to = p.OnScreen(m.ToX, m.ToZ);
                switch (m.Fault)
                {
                    case Fault.NoWay:
                        DrawLine(from, to, new Color(Edge, 0.8f), 9, true);
                        DrawDashedLine(from, to, Look.Danger, 5, 13, true, true);
                        Sign((from + to) / 2, "tank", beat);
                        break;
                    case Fault.NoSea: Sign(from, "ship", beat); break;
                    case Fault.Close: DrawArc(from, 26 + 5 * beat, 0, Mathf.Tau, 48, Look.Danger, 4, true); Sign(from + new Vector2(30, -26), "fight", beat); break;
                    default: DrawArc(from, 26 + 5 * beat, 0, Mathf.Tau, 48, Look.Danger, 4, true); Sign(from + new Vector2(30, -26), "warning", beat); break;
                }
            }
        }

        /// <summary>A small sign beside every place that the player has to change himself. It never leaves the paper, and it covers no start and no other sign.</summary>
        private void Call(OwnPaper p, Rect2 sheet)
        {
            p._calls.Clear();
            if (p.Pretended == null && !p.IsStuck) return;
            IReadOnlyList<Mark> marks = p.Pretended ?? p.Made!.Coast.Marks;
            Rect2 within = sheet.Grow(-6);
            const float near = 50; // from the place to the middle of the sign, up or down: the ring and its icon stay free
            Rect2[] starts = [.. Enumerable.Range(0, p.Starts.Count).Select(n => new Rect2(p.At(What.Start, n, p.Starts[n]) - new Vector2(19, 19), new Vector2(38, 38)))];
            foreach (Mark m in marks)
            {
                string text = m.Fault is Fault.Close or Fault.Poor ? T("Move this start") : T("Draw this another way");
                int letters = Menu.Letters(text, 20, within.Size.X - 24, Look.Strong, always: true);
                var size = new Vector2(Look.Wide(text, letters, Look.Strong) + 24, letters + 14);
                Vector2 at = (p.OnScreen(m.X, m.Z) + p.OnScreen(m.ToX, m.ToZ)) / 2;
                Rect2 Put(Vector2 middle) => new((middle - size / 2).Clamp(within.Position, within.End - size), size);
                Rect2[] places = [Put(at + new Vector2(0, -near - size.Y / 2)), Put(at + new Vector2(0, near)), Put(at + new Vector2(near + size.X / 2, 0)), Put(at - new Vector2(near + size.X / 2, 0)), Put(at + new Vector2(0, near + size.Y + 6)), Put(at - new Vector2(0, near + 1.5f * size.Y + 6))];
                var mark = new Rect2(at - new Vector2(30, 45), new Vector2(79, 75)); // the place with its icon
                Rect2 box = places.FirstOrDefault(b => !b.Intersects(mark) && !p._calls.Any(c => c.Box.Grow(3).Intersects(b)) && !starts.Any(s => s.Intersects(b)), places[0]);
                DrawRect(box.Grow(2), Look.Danger);
                DrawRect(box, Edge);
                Look.Plain(this, new Vector2(box.GetCenter().X, box.GetCenter().Y + letters * 0.36f), text, letters, Colors.White, HorizontalAlignment.Center, Look.Strong);
                p._calls.Add((text, box));
            }
        }

        private void Sign(Vector2 at, string icon, float beat)
        {
            DrawCircle(at, 17, Edge, true, -1, true);
            DrawCircle(at, 14.5f, Look.Danger.Lightened(0.15f * beat), true, -1, true);
            Look.Icon(this, icon, at, 20, Colors.White);
        }

        private void Axes(OwnPaper p, Rect2 sheet)
        {
            var line = new Color(1, 1, 1, 0.34f);
            Vector2 middle = sheet.GetCenter();
            if (p.Fair is Fair.Sides or Fair.Quarters) DrawDashedLine(new(middle.X, sheet.Position.Y), new(middle.X, sheet.End.Y), line, 1.5f, 9, true, true);
            if (p.Fair is Fair.Ends or Fair.Quarters) DrawDashedLine(new(sheet.Position.X, middle.Y), new(sheet.End.X, middle.Y), line, 1.5f, 9, true, true);
            if (p.Fair is Fair.Half or Fair.Quarters) DrawArc(middle, 12, 0, Mathf.Tau, 32, line, 2, true);
        }

        private void Pointer(OwnPaper p, Rect2 sheet)
        {
            if (Mouse is not { } mouse || p.Repairs) return;
            if (p._held != null) return;
            if (!p._painting && p.Under(mouse) is { } under)
            {
                p.MouseDefaultCursorShape = CursorShape.PointingHand;
                Peg at = under.What switch { What.Start => p.Starts[under.Number], What.Fort => p.Forts[under.Number].At, What.Village => p.Villages[under.Number], _ => p.Vents[under.Number].At[under.Part] };
                DrawArc(p.OnScreen(at), under.What == What.Vent ? 11 : 22, 0, Mathf.Tau, 40, Menu.Gold, 3, true);
                return;
            }
            p.MouseDefaultCursorShape = CursorShape.Cross;
            Vector2 on = p.OnPaper(mouse);
            // The brush with its copies, as wide as it paints.
            const int fine = 8;
            float reach = p.Paints || p._painting ? p.Pixels(Drawing.Sizes[p.BrushSize]) : 17;
            bool first = true;
            foreach (Peg s in Drawing.Copies(new((int)(on.X * fine), (int)(on.Y * fine)), p.Fair, p.Drawing.WideM * fine, p.Drawing.HighM * fine))
            {
                Vector2 at = p.OnScreen((float)s.X / fine, (float)s.Y / fine);
                DrawArc(at, reach, 0, Mathf.Tau, 64, new Color(Edge, 0.7f), 4, true);
                DrawArc(at, reach, 0, Mathf.Tau, 64, first ? Colors.White : new Color(1, 1, 1, 0.55f), 2, true);
                first = false;
            }
        }

        // On an empty paper a brush shows what one does here, until the mouse comes: an island, and a bay cut into it.
        private static readonly (Brush Brush, Vector2[] Line)[] _show =
        [
            (Brush.Flats, [new(0.26f, 0.44f), new(0.36f, 0.28f), new(0.55f, 0.24f), new(0.72f, 0.36f), new(0.74f, 0.58f), new(0.58f, 0.72f), new(0.38f, 0.70f)]),
            (Brush.Land, [new(0.30f, 0.45f), new(0.40f, 0.32f), new(0.56f, 0.30f), new(0.68f, 0.40f), new(0.68f, 0.56f), new(0.56f, 0.66f)]),
        ];

        private void Hand(OwnPaper p)
        {
            const float each = 2.6f, rest = 2.4f;
            float now = (float)(p._clock % (each * _show.Length + rest)), fade = Math.Min(1, (each * _show.Length + rest - now) / 0.9f);
            var (sand, grass, _, _) = OwnInk.Of(p.Drawing.Climate);
            for (int n = 0; n < _show.Length; n++)
            {
                float done = Math.Clamp((now - n * each) / (each - 0.5f), 0, 1);
                if (done <= 0) break;
                done = done * done * (3 - 2 * done);
                var curve = new List<Vector2>();
                Vector2[] line = _show[n].Line;
                float wide = p.Pixels(n == 0 ? 116 : 74), all = line.Length - 1;
                for (float t = 0; t <= all * done; t += 0.06f)
                {
                    int k = Math.Min((int)t, line.Length - 2);
                    Vector2 at = line[k].CubicInterpolate(line[k + 1], line[Math.Max(k - 1, 0)], line[Math.Min(k + 2, line.Length - 1)], t - k);
                    curve.Add(p._sheet.Position + at * p._sheet.Size);
                }
                var ink = new Color(n == 0 ? sand : grass) { A = 0.55f * fade };
                // One shape, so that it does not lie on itself.
                foreach (Vector2[] shape in Geometry2D.OffsetPolyline([.. curve.Count > 1 ? curve : [curve[0], curve[0] + Vector2.Right]], wide, Geometry2D.PolyJoinType.Round, Geometry2D.PolyEndType.Round)) if (!Geometry2D.IsPolygonClockwise(shape)) DrawColoredPolygon(shape, ink);
                if (done < 1) DrawArc(curve[^1], wide, 0, Mathf.Tau, 64, new Color(1, 1, 1, 0.8f * fade), 2, true);
            }
        }

        private void Working(Vector2 at)
        {
            DrawCircle(at, 17, new Color(Edge, 0.7f), true, -1, true);
            float turn = (float)paper._clock * 4;
            DrawArc(at, 11, turn, turn + 4.2f, 32, Menu.Sea, 3.5f, true);
        }
    }

    // Where a thing is drawn: at its place, or at the mouse while it is held.
    private Vector2 At(What what, int number, Peg at) => _held is { } h && h.What == what && h.Number == number && _heldMoved ? OnScreen(_heldAt.X, _heldAt.Y) : OnScreen(at);
}

/// <summary>The colours of a climate for strokes that are not land yet: low ground, high ground, stone, wood. They are those of src/NewCoast/Climate.cs, mixed.</summary>
internal static class OwnInk
{
    public static (string Sand, string Grass, string Stone, string Wood) Of(int climate) => Drawing.Climates[climate] switch
    {
        "storm" => ("a29274", "6a7639", "605c54", "39431f"), "delta" => ("85745a", "5d7a31", "6f6a5e", "2f4622"), "desert" => ("cbb28a", "d6b285", "a5603c", "7f7544"), "north" => ("6e6a62", "7a7462", "aab2b8", "3a4131"),
        "autumn" => ("868480", "8d7a40", "8a867e", "8a6020"), "ash" => ("56534f", "68713a", "474244", "4a4f2a"), _ => ("d2c49e", "68892f", "6b7050", "35551f"), // no text
    };
}
