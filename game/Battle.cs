using Godot;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

/// <summary>Runs one match against the computer, draws it and turns mouse and keys into orders.</summary>
public partial class Battle : Node3D
{
    private const double TickLength = 1.0 / Tide.TicksPerSecond;
    public const int Player = 0;

    public readonly Match Match;
    public readonly BotLevel Level;
    public readonly ulong Seed;
    public readonly HashSet<int> Selected = [];
    public Snapshot Now { get; private set; } = new();
    public Camera3D Camera { get; } = new() { Fov = 40, Far = 1500 };
    public bool Paused { get; set; }
    public Vector3 Focus => _focus;
    public float WantedZoom => _wantedZoom;
    public bool AimingAttack { get; private set; }
    public bool ShowTide { get; private set; }
    public Rect2? DragBox { get; private set; }
    public Vector3? Pointer { get; private set; }
    public int HoverUnit { get; private set; } = -1;
    public Vector3 LastAlert { get; private set; }
    public int OrdersGiven { get; private set; }
    public double LongestWait { get; private set; }
    public event Action? Finished;
    public event Action<string, Color>? Announced;

    private readonly List<Command> _orders = [];
    private readonly MultiMeshInstance3D[] _units = new MultiMeshInstance3D[3];
    private readonly MeshInstance3D[] _ventRings = new MeshInstance3D[3];
    private readonly StandardMaterial3D[] _ventLooks = new StandardMaterial3D[3];
    private readonly List<(Vector3 From, Vector3 To, double Born, Color Colour)> _tracers = [];
    private readonly List<(Vector3 Place, double Born, float Size, float Life, Color Colour)> _flashes = [];
    private MultiMeshInstance3D _tracerDraw = null!, _flashDraw = null!, _ringDraw = null!, _flagDraw = null!;
    private readonly bool _demo;
    private Snapshot _before = new(), _spare = new();
    private Task _step = Task.CompletedTask;
    private double _sinceTick, _clock, _lastOrder, _markTime = -10;
    private Vector3 _mark;
    private Color _markColour;
    private Terrain _terrain = null!;
    private Sounds _sounds = null!;
    private Vector3 _focus;
    private float _zoom = 205, _wantedZoom = 205;
    private Vector2? _pressed;
    private bool _dragging, _panning, _started, _done;
    private TidePhase _phase;
    private bool _warned;
    private double _lastAttackAlert = -100;

    /// <param name="demo">The computer plays both sides. Used for development pictures.</param>
    public Battle(BotLevel level, ulong seed, bool demo = false)
    {
        Level = level;
        Seed = seed;
        _demo = demo;
        Match = new Match(seed);
        Match.World.KeepEvents = true;
        Match.AddBot(1, level);
        if (demo) Match.AddBot(0, BotLevel.Medium);
    }

    public override void _Ready()
    {
        AddChild(_terrain = new Terrain(Match.World.Map));
        AddChild(_sounds = new Sounds());
        AddChild(Camera);
        for (int kind = 0; kind < 3; kind++) AddChild(_units[kind] = Group(UnitShapes.Build((Mover)kind), Snapshot.Capacity));
        var glow = new StandardMaterial3D { ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded, VertexColorUseAsAlbedo = true, Transparency = BaseMaterial3D.TransparencyEnum.Alpha };
        AddChild(_tracerDraw = Group(new BoxMesh { Size = Vector3.One, Material = glow }, 200));
        AddChild(_flashDraw = Group(new SphereMesh { Radius = 1, Height = 2, RadialSegments = 10, Rings = 5, Material = glow }, 200));
        AddChild(_ringDraw = Group(new TorusMesh { InnerRadius = 0.93f, OuterRadius = 1f, Rings = 28, RingSegments = 4, Material = glow }, 80));
        AddChild(_flagDraw = Group(new TorusMesh { InnerRadius = 0.75f, OuterRadius = 1f, Rings = 20, RingSegments = 4, Material = glow }, 80));
        for (int v = 0; v < 3; v++)
        {
            Vector3 place = VentPlace(v);
            _ventLooks[v] = new StandardMaterial3D { ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded, Transparency = BaseMaterial3D.TransparencyEnum.Alpha };
            float radius = Match.VentRadius / 1000f;
            AddChild(_ventRings[v] = new MeshInstance3D { Position = place, Mesh = new TorusMesh { InnerRadius = radius - 0.7f, OuterRadius = radius, Rings = 48, RingSegments = 4, Material = _ventLooks[v] } });
            AddChild(new MeshInstance3D { Position = place, Mesh = new CylinderMesh { TopRadius = 1.6f, BottomRadius = 3.6f, Height = 7f, RadialSegments = 7, Material = new StandardMaterial3D { AlbedoColor = new Color("4b4a46") } } });
            AddChild(new MeshInstance3D { Position = place + Vector3.Up * 13, Mesh = new CylinderMesh { TopRadius = 0.7f, BottomRadius = 1.3f, Height = 19f, RadialSegments = 7, Material = _ventLooks[v] } });
        }
        Now.Read(Match);
        _before.Read(Match);
        _focus = new Vector3(150, 0, 135);
        LastAlert = VentPlace(1);
        _phase = TidePhase.Ebb;
    }

    public override void _ExitTree() => _step.Wait();

    public Vector3 VentPlace(int vent)
    {
        int cell = Match.VentCell[vent];
        return new Vector3(Map.CentreX(cell) / 1000f, Match.World.Map.Ground[cell] / 1000f, Map.CentreY(cell) / 1000f);
    }

    public Vector3 PlaceOf(int i)
    {
        float blend = (float)Math.Clamp(_sinceTick / TickLength, 0, 1);
        return i < _before.Count && _before.Alive[i] ? _before.Place[i].Lerp(Now.Place[i], blend) : Now.Place[i];
    }

    public override void _Process(double delta)
    {
        _clock += delta;
        if (!_started) { _started = true; Announce("Take the vents while the sea is out", new Color("f5b041")); _lastOrder = 0; }
        if (!Paused) AdvanceMatch(delta);
        MoveCamera((float)delta);
        ReadPointer();
        ShowTide = Input.IsKeyPressed(Key.Alt);
        Draw();
    }

    /// <summary>Development only: plays ahead without drawing.</summary>
    public void SkipTo(int tick)
    {
        _step.Wait();
        while (Match.World.Tick < tick && Match.Winner < 0) { Match.World.Events.Clear(); Match.Step(); }
    }

    // The rules run beside the drawing, so a slow tick never holds up a frame.
    private void AdvanceMatch(double delta)
    {
        _sinceTick += delta;
        if (_sinceTick < TickLength || !_step.IsCompleted || _done) return;
        if (_step.IsFaulted) throw _step.Exception!;
        (_before, Now, _spare) = (Now, _spare, _before);
        Now.Events.Clear();
        Now.Read(Match);
        _sinceTick = Math.Min(_sinceTick - TickLength, TickLength);
        Selected.RemoveWhere(i => !Now.Alive[i]);
        foreach (Event happened in Now.Events) React(happened);
        WatchTide();
        if (_orders.Count == 0 && Now.Tick > 100) LongestWait = Math.Max(LongestWait, Now.Tick * TickLength - _lastOrder);
        if (Now.Winner >= 0) { _done = true; Finished?.Invoke(); return; }
        foreach (Command order in _orders) Match.Give(order);
        _orders.Clear();
        _step = Task.Run(Match.Step);
    }

    private void Announce(string text, Color colour) => Announced?.Invoke(text, colour);

    private void WatchTide()
    {
        TidePhase phase = Tide.Phase(Now.Tick);
        int left = Tide.TicksToNextPhase(Now.Tick);
        if (!_warned && left <= 10 * Tide.TicksPerSecond && (phase is TidePhase.Ebb or TidePhase.Flood))
        {
            _warned = true;
            _sounds.Play("siren", -4);
            Announce(phase == TidePhase.Ebb ? "The sea returns in 10 seconds. Get your tanks to high ground" : "The sea leaves in 10 seconds. Get your ships to deep water", new Color("ff9a4d"));
        }
        if (phase == _phase) return;
        _phase = phase;
        _warned = false;
        if (phase == TidePhase.Flood) Announce("Flood. Your ships can reach every vent", new Color("7fc8ff"));
        if (phase == TidePhase.Ebb) Announce("Ebb. The flats are dry, send the tanks", new Color("f0d28a"));
    }

    private void React(Event happened)
    {
        var place = new Vector3(happened.X / 1000f, 0, happened.Y / 1000f);
        float far = -Mathf.Clamp((place - new Vector3(_focus.X, 0, _focus.Z)).Length() / 14f, 0, 26);
        switch (happened.Kind)
        {
            case EventKind.Shot or EventKind.Miss:
                Mover kind = Now.Kind[happened.Unit];
                Vector3 from = Now.Place[happened.Unit] + Vector3.Up * (kind == Mover.Ship ? 4.2f : 2.4f), to = Now.Place[happened.Other] + Vector3.Up * 1.8f;
                from += (to - from).Normalized() * (kind == Mover.Ship ? 8 : 4);
                if (happened.Kind == EventKind.Miss) to += new Vector3((happened.Unit * 7 + Now.Tick) % 7 - 3, -1.5f, (happened.Other * 5 + Now.Tick) % 7 - 3);
                Color colour = Now.Team[happened.Unit] == 0 ? new Color("8fd8ff") : new Color("ffb27a");
                _tracers.Add((from, to, _clock, colour));
                _flashes.Add((from, _clock, 1.1f, 0.09f, colour));
                _flashes.Add((to, _clock, happened.Kind == EventKind.Shot ? 1.7f : 0.9f, 0.16f, new Color("ffe2a8")));
                _sounds.Play(kind == Mover.Hover ? "shot" : "cannon", far - 7, 0.92f + happened.Unit % 5 * 0.04f, 45);
                if (Now.Team[happened.Other] == Player && _clock - _lastAttackAlert > 12) { _lastAttackAlert = _clock; LastAlert = Now.Place[happened.Other]; }
                break;
            case EventKind.Destroyed or EventKind.Drowned:
                Vector3 spot = _before.Place[happened.Unit];
                bool water = happened.Kind == EventKind.Drowned;
                _flashes.Add((spot + Vector3.Up * 2, _clock, 8, 0.45f, water ? new Color("cfeeff") : new Color("ff9d45")));
                _flashes.Add((spot + Vector3.Up * 3, _clock, 5, 0.25f, new Color("fff3cf")));
                _sounds.Play("boom", far - 2, water ? 0.7f : 1, 60);
                if (water && Now.Team[happened.Unit] == Player) Announce("The sea took one of your tanks", new Color("ff7a66"));
                break;
            case EventKind.VentTaken:
                bool ours = happened.Other == Player;
                LastAlert = place;
                _sounds.Play(ours ? "vent" : "bad", -5);
                Announce(ours ? $"You hold the {Match.VentName[happened.Unit]}" : $"The enemy took the {Match.VentName[happened.Unit]}", ours ? new Color("8ff0a8") : new Color("ff7a66"));
                break;
        }
    }

    // ---- Input ----

    public override void _UnhandledInput(InputEvent input)
    {
        if (Paused || _done) return;
        switch (input)
        {
            case InputEventMouseButton { ButtonIndex: MouseButton.Left } button:
                if (button.Pressed && AimingAttack) { AimingAttack = false; OrderTo(button.Position, true); }
                else if (button.Pressed) { _pressed = button.Position; _dragging = false; if (button.DoubleClick) SelectSameKind(button.Position); }
                else if (_pressed != null)
                {
                    if (_dragging) SelectBox(DragBox!.Value, button.ShiftPressed);
                    else if (!button.DoubleClick && HoverTicks(button)) SelectAt(button.Position, button.ShiftPressed);
                    _pressed = null;
                    DragBox = null;
                }
                break;
            case InputEventMouseButton { ButtonIndex: MouseButton.Right, Pressed: true } button:
                if (AimingAttack) AimingAttack = false; else OrderTo(button.Position, false);
                break;
            case InputEventMouseButton { ButtonIndex: MouseButton.Middle } button: _panning = button.Pressed; break;
            case InputEventMouseButton { ButtonIndex: MouseButton.WheelUp, Pressed: true }: Zoom(0.89f); break;
            case InputEventMouseButton { ButtonIndex: MouseButton.WheelDown, Pressed: true }: Zoom(1.12f); break;
            case InputEventMagnifyGesture pinch: Zoom(1 / pinch.Factor); break;
            case InputEventPanGesture swipe: Pan(swipe.Delta * 9); break;
            case InputEventMouseMotion motion:
                if (_panning) Pan(-motion.Relative);
                if (_pressed is { } start && (motion.Position - start).Length() > 8) _dragging = true;
                if (_dragging && _pressed is { } corner) DragBox = new Rect2(corner, motion.Position - corner).Abs();
                break;
            case InputEventKey { Pressed: true, Echo: false } key: Press(key); break;
        }
    }

    private bool _skipClick;
    private bool HoverTicks(InputEventMouseButton _)
    {
        // The release after a double click must not undo the selection it made.
        bool take = !_skipClick;
        _skipClick = false;
        return take;
    }

    private void Press(InputEventKey key)
    {
        switch (key.PhysicalKeycode)
        {
            case Key.Key1: SelectAll(Mover.Tank); break;
            case Key.Key2: SelectAll(Mover.Hover); break;
            case Key.Key3: SelectAll(Mover.Ship); break;
            case Key.Key4: SelectAll(null); break;
            case Key.A: AimingAttack = Selected.Count > 0; break;
            case Key.S: Give(OrderKind.None, -1, -1); break;
            case Key.H: Give(OrderKind.Retreat, -1, -1); break;
            case Key.Space: _focus = new Vector3(LastAlert.X, 0, LastAlert.Z); break;
        }
    }

    public void Zoom(float factor) => _wantedZoom = Mathf.Clamp(_wantedZoom * factor, 55, 330);

    private void Pan(Vector2 pixels)
    {
        float scale = _zoom / 900f;
        _focus += new Vector3(pixels.X * scale, 0, pixels.Y * scale * 1.3f);
    }

    public void LookAt(Vector2 place) => _focus = new Vector3(place.X, 0, place.Y);

    private void MoveCamera(float delta)
    {
        Vector2 way = Vector2.Zero;
        if (!Paused)
        {
            if (Input.IsKeyPressed(Key.Left)) way.X--;
            if (Input.IsKeyPressed(Key.Right)) way.X++;
            if (Input.IsKeyPressed(Key.Up)) way.Y--;
            if (Input.IsKeyPressed(Key.Down)) way.Y++;
            Vector2 mouse = GetViewport().GetMousePosition(), size = GetViewport().GetVisibleRect().Size;
            if (way == Vector2.Zero && GetWindow().HasFocus() && _pressed == null && new Rect2(-2, -2, size + new Vector2(4, 4)).HasPoint(mouse))
            {
                if (mouse.X < 6) way.X--;
                if (mouse.X > size.X - 6) way.X++;
                if (mouse.Y < 6) way.Y--;
                if (mouse.Y > size.Y - 6) way.Y++;
            }
        }
        _focus += new Vector3(way.X, 0, way.Y) * _zoom * 1.1f * delta;
        _focus = new Vector3(Mathf.Clamp(_focus.X, 10, Map.Width * 2 - 10), 0, Mathf.Clamp(_focus.Z, 10, Map.Height * 2 - 10));
        _zoom = Mathf.Lerp(_zoom, _wantedZoom, 1 - Mathf.Exp(-12 * delta));
        Camera.Position = _focus + new Vector3(0, _zoom, _zoom * 0.72f);
        Camera.LookAt(_focus);
    }

    private void ReadPointer()
    {
        Vector2 mouse = GetViewport().GetMousePosition();
        Pointer = GroundUnder(mouse);
        HoverUnit = UnitAt(mouse, null);
    }

    /// <summary>The spot on the ground, or on the water above it, under a point of the screen.</summary>
    private Vector3? GroundUnder(Vector2 screen)
    {
        Vector3 from = Camera.ProjectRayOrigin(screen), way = Camera.ProjectRayNormal(screen);
        if (way.Y >= -0.01f) return null;
        float water = Tide.Level(Now.Tick) / 1000f;
        for (float t = (from.Y - 9) / -way.Y; t < 1200; t += 0.8f)
        {
            Vector3 point = from + way * t;
            if (point.X < 0 || point.Z < 0 || point.X >= Map.Width * 2 || point.Z >= Map.Height * 2) { if (point.Y < 0) return null; continue; }
            if (point.Y <= Math.Max(water, Snapshot.GroundAt(Match.World.Map, (int)(point.X * 1000), (int)(point.Z * 1000)))) return point;
        }
        return null;
    }

    private int UnitAt(Vector2 screen, int? team)
    {
        int best = -1;
        float nearest = float.MaxValue;
        for (int i = 0; i < Now.Count; i++)
        {
            if (!Now.Alive[i] || team != null && Now.Team[i] != team) continue;
            Vector3 place = PlaceOf(i) + Vector3.Up * 1.5f;
            if (Camera.IsPositionBehind(place)) continue;
            float distance = (Camera.UnprojectPosition(place) - screen).Length(), reach = 1500f / _zoom * (Now.Kind[i] == Mover.Ship ? 4.6f : 2.8f);
            if (distance > Math.Max(16, reach) || distance >= nearest) continue;
            nearest = distance;
            best = i;
        }
        return best;
    }

    private void SelectAt(Vector2 screen, bool add)
    {
        int unit = UnitAt(screen, Player);
        if (!add) Selected.Clear();
        if (unit < 0) return;
        if (!Selected.Add(unit) && add) Selected.Remove(unit);
        _sounds.Play("click", -8);
    }

    private void SelectSameKind(Vector2 screen)
    {
        int unit = UnitAt(screen, Player);
        if (unit < 0) return;
        Selected.Clear();
        Rect2 view = GetViewport().GetVisibleRect();
        for (int i = 0; i < Now.Count; i++)
            if (Now.Alive[i] && Now.Team[i] == Player && Now.Kind[i] == Now.Kind[unit] && view.HasPoint(Camera.UnprojectPosition(Now.Place[i]))) Selected.Add(i);
        _skipClick = true;
    }

    private void SelectBox(Rect2 box, bool add)
    {
        if (!add) Selected.Clear();
        for (int i = 0; i < Now.Count; i++)
            if (Now.Alive[i] && Now.Team[i] == Player && !Camera.IsPositionBehind(PlaceOf(i)) && box.HasPoint(Camera.UnprojectPosition(PlaceOf(i)))) Selected.Add(i);
        if (Selected.Count > 0) _sounds.Play("click", -8);
    }

    public void SelectAll(Mover? kind)
    {
        Selected.Clear();
        for (int i = 0; i < Now.Count; i++)
            if (Now.Alive[i] && Now.Team[i] == Player && (kind == null || Now.Kind[i] == kind)) Selected.Add(i);
        if (Selected.Count > 0) _sounds.Play("click", -8);
    }

    private void OrderTo(Vector2 screen, bool fight)
    {
        if (Selected.Count == 0) return;
        int enemy = UnitAt(screen, 1 - Player);
        if (enemy >= 0) { Give(OrderKind.Attack, -1, enemy); Mark(Now.Place[enemy], new Color("ff6a50")); return; }
        if (GroundUnder(screen) is { } place) OrderToPlace(place, fight);
    }

    /// <summary>Sends the selection somewhere. A vent is always taken fighting.</summary>
    public void OrderToPlace(Vector3 place, bool fight)
    {
        if (Selected.Count == 0) return;
        int cell = Map.CellAt((int)(place.X * 1000), (int)(place.Z * 1000));
        for (int v = 0; v < 3; v++)
        {
            Vector3 vent = VentPlace(v);
            if (new Vector2(vent.X - place.X, vent.Z - place.Z).Length() > Match.VentRadius / 1000f) continue;
            fight = true;
            cell = Match.VentCell[v];
        }
        Give(fight ? OrderKind.AttackMove : OrderKind.Move, cell, -1);
        Mark(place, fight ? new Color("ff9a4d") : new Color("8ff0a8"));
    }

    private void Give(OrderKind kind, int cell, int target)
    {
        if (Selected.Count == 0 || _demo) return;
        _orders.Add(new Command(Player, kind, cell, target, [.. Selected.Order()]));
        _lastOrder = Now.Tick * TickLength;
        OrdersGiven++;
        _sounds.Play("click", -5, 1.3f);
    }

    private void Mark(Vector3 place, Color colour) { _mark = place; _markColour = colour; _markTime = _clock; }

    // ---- Drawing ----

    private static MultiMeshInstance3D Group(Mesh mesh, int capacity) => new()
    {
        Multimesh = new MultiMesh { TransformFormat = MultiMesh.TransformFormatEnum.Transform3D, UseColors = true, Mesh = mesh, InstanceCount = capacity, VisibleInstanceCount = 0 },
        CustomAabb = new Aabb(new Vector3(-50, -20, -50), new Vector3(600, 120, 600)),
    };

    private void Draw()
    {
        float blend = (float)Math.Clamp(_sinceTick / TickLength, 0, 1), tick = Now.Tick - 1 + blend;
        float level = Mathf.Lerp(Tide.Level(Math.Max(0, Now.Tick - 1)), Tide.Level(Now.Tick), blend) / 1000f;
        float left = Tide.TicksToNextPhase(Now.Tick) / (float)Tide.TicksPerSecond;
        float warning = Tide.Phase(Now.Tick) == TidePhase.Ebb && left < 25 ? 0.55f + 0.45f * Mathf.Sin((float)_clock * 5) : 0;
        _terrain.Show(level, ShowTide ? 1 : 0, warning);

        Span<int> next = stackalloc int[3];
        int rings = 0;
        for (int i = 0; i < Now.Count; i++)
        {
            if (!Now.Alive[i]) continue;
            Vector3 place = PlaceOf(i);
            float heading = i < _before.Count ? Mathf.LerpAngle(_before.Heading[i], Now.Heading[i], blend) : Now.Heading[i];
            if (Now.Kind[i] != Mover.Tank && place.Y >= level - 1.5f) place.Y += 0.18f * Mathf.Sin((float)_clock * 1.6f + i);
            int kind = (int)Now.Kind[i];
            MultiMesh group = _units[kind].Multimesh;
            group.SetInstanceTransform(next[kind], new Transform3D(new Basis(Vector3.Up, heading), place));
            group.SetInstanceColor(next[kind]++, UnitShapes.TeamColour[Now.Team[i]]);
            if (Selected.Contains(i) && rings < 70)
                Ring(_ringDraw, rings++, new Vector3(place.X, Math.Max(place.Y, level) + 0.4f, place.Z), kind == 2 ? 13f : kind == 0 ? 6f : 4.6f, new Color(0.55f, 1f, 0.65f, 0.95f));
        }
        for (int kind = 0; kind < 3; kind++) _units[kind].Multimesh.VisibleInstanceCount = next[kind];
        _ringDraw.Multimesh.VisibleInstanceCount = rings;

        int flags = 0;
        double age = _clock - _markTime;
        if (age < 0.7) Ring(_flagDraw, flags++, _mark + Vector3.Up * 0.6f, (float)(6 - age * 7), new Color(_markColour, (float)(1 - age / 0.7)));
        _flagDraw.Multimesh.VisibleInstanceCount = flags;

        for (int v = 0; v < 3; v++)
        {
            Color colour = Now.Owner[v] < 0 ? new Color("e9e2cf") : UnitShapes.TeamColour[Now.Owner[v]].Lightened(0.25f);
            if (Now.Contested[v] && _clock % 0.5 < 0.25) colour = new Color("ffd24d");
            _ventLooks[v].AlbedoColor = new Color(colour, 0.9f);
            Vector3 place = VentPlace(v);
            _ventRings[v].Position = new Vector3(place.X, Math.Max(place.Y, level) + 0.35f, place.Z);
        }

        _tracers.RemoveAll(t => _clock - t.Born > 0.13);
        int shown = 0;
        foreach (var tracer in _tracers)
        {
            if (shown == 200) break;
            Vector3 way = tracer.To - tracer.From;
            float gone = (float)((_clock - tracer.Born) / 0.13), length = Math.Min(way.Length(), 11);
            Vector3 middle = tracer.From + way * Mathf.Clamp(gone, 0.05f, 0.95f);
            if (length < 0.1f) continue;
            Basis basis = Basis.LookingAt(way.Normalized(), Vector3.Up).Scaled(Vector3.One);
            _tracerDraw.Multimesh.SetInstanceTransform(shown, new Transform3D(basis * Basis.FromScale(new Vector3(0.42f, 0.42f, length)), middle));
            _tracerDraw.Multimesh.SetInstanceColor(shown++, tracer.Colour);
        }
        _tracerDraw.Multimesh.VisibleInstanceCount = shown;

        _flashes.RemoveAll(f => _clock - f.Born > f.Life);
        shown = 0;
        foreach (var flash in _flashes)
        {
            if (shown == 200) break;
            float gone = (float)((_clock - flash.Born) / flash.Life);
            _flashDraw.Multimesh.SetInstanceTransform(shown, new Transform3D(Basis.FromScale(Vector3.One * flash.Size * (0.4f + 0.6f * gone)), flash.Place));
            _flashDraw.Multimesh.SetInstanceColor(shown++, new Color(flash.Colour, 0.9f * (1 - gone)));
        }
        _flashDraw.Multimesh.VisibleInstanceCount = shown;
    }

    private static void Ring(MultiMeshInstance3D group, int index, Vector3 place, float radius, Color colour)
    {
        group.Multimesh.SetInstanceTransform(index, new Transform3D(Basis.FromScale(new Vector3(radius, 1, radius)), place));
        group.Multimesh.SetInstanceColor(index, colour);
    }
}
