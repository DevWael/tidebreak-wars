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
    /// <summary>The order that waits for a click, after A, D or G.</summary>
    public OrderKind? Pending { get; private set; }
    public bool Planning { get; private set; }
    public bool HudHidden { get; private set; }
    public Mover Subgroup { get; private set; }
    public Command? LastOrder { get; private set; }
    public float Yaw => _yaw;
    /// <summary>Where the right button went down, while it scrolls the view.</summary>
    public Vector2? ScrollFrom => _dragging && !_bothDown ? _rightDown : null;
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
    private Vector2? _leftDown, _rightDown;
    private Vector3? _formation, _formationEnd;
    private bool _dragging, _turning, _bothDown, _swallow, _started, _done;
    private float _yaw;
    private Key _lastKey;
    private double _lastKeyTime = -1;
    private readonly HashSet<int>?[] _groups = new HashSet<int>?[10];
    private readonly Vector3?[] _bookmarks = new Vector3?[4];
    private readonly List<Command> _planned = [];
    private TidePhase _phase;
    private bool _warned;
    private double _lastAttackAlert = -100, _lastFarAlert = -100;
    private int NearlyWon => Match.PointsToWin * 85 / 100;
    public float Heat => _sounds.Heat;
    public Sounds Sounds => _sounds;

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
        if (!_started) { _started = true; Announce("Take the vents while the sea is out", new Color("f5b041")); _sounds.Voices.Announce("welcome"); _lastOrder = 0; }
        if (!Paused) AdvanceMatch(delta);
        MoveCamera((float)delta);
        _sounds.Follow(_focus, _yaw, _zoom, Now, Paused || _done, (float)delta);
        ReadPointer();
        ShowTide = Input.IsKeyPressed(Key.V);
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
        FixSubgroup();
        foreach (Event happened in Now.Events) React(happened);
        for (int team = 0; team < 2; team++)
            if (_before.Score[team] < NearlyWon && Now.Score[team] >= NearlyWon) _sounds.Voices.Announce(team == Player ? "winning" : "losing");
        WatchTide();
        if (_orders.Count == 0 && Now.Tick > 100) LongestWait = Math.Max(LongestWait, Now.Tick * TickLength - _lastOrder);
        if (Enumerable.Range(_before.Count, Math.Max(0, Now.Count - _before.Count)).Any(i => Now.Team[i] == Player)) { _sounds.Play("arrive"); _sounds.Voices.Announce("arrived"); }
        if (Now.Winner >= 0) { _done = true; _sounds.Voices.Announce(Now.Winner == Player ? "victory" : "defeat"); Finished?.Invoke(); return; }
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
            _sounds.Play("siren");
            _sounds.Voices.Announce(phase == TidePhase.Ebb ? "flood_soon" : "ebb_soon");
            Announce(phase == TidePhase.Ebb ? "The sea returns in 10 seconds. Get your tanks to high ground" : "The sea leaves in 10 seconds. Get your ships to deep water", new Color("ff9a4d"));
        }
        if (phase == _phase) return;
        _phase = phase;
        _warned = false;
        if (phase == TidePhase.Rising) _sounds.Play("surge");
        if (phase is TidePhase.Flood or TidePhase.Ebb) _sounds.Voices.Announce(phase == TidePhase.Flood ? "flood" : "ebb");
        if (phase == TidePhase.Flood) Announce("Flood. Your ships can reach every vent", new Color("7fc8ff"));
        if (phase == TidePhase.Ebb) Announce("Ebb. The flats are dry, send the tanks", new Color("f0d28a"));
    }

    private void React(Event happened)
    {
        var place = new Vector3(happened.X / 1000f, 0, happened.Y / 1000f);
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
                _sounds.PlayAt(kind switch { Mover.Tank => "lance", Mover.Hover => "bolt", _ => "naval" }, from);
                _sounds.PlayAt(happened.Kind == EventKind.Shot ? "hit" : "splash", to, 70);
                if ((from - _focus).Length() < 170) _sounds.Excite(0.02f);
                if (Now.Team[happened.Other] != Player) break;
                if (_clock - _lastAttackAlert > 12) { _lastAttackAlert = _clock; LastAlert = Now.Place[happened.Other]; }
                // Warn only about fights the player cannot see, whatever happens on the screen meanwhile.
                if (_clock - _lastFarAlert > 20 && !OnScreen(happened.Other))
                {
                    _lastFarAlert = _clock;
                    LastAlert = Now.Place[happened.Other];
                    _sounds.Play("alert");
                    _sounds.Voices.Announce("attacked");
                }
                break;
            case EventKind.GroundShot:
                Vector3 muzzle = Now.Place[happened.Unit] + Vector3.Up * 3, ground = place + Vector3.Up * Math.Max(Tide.Level(Now.Tick) / 1000f, Snapshot.GroundAt(Match.World.Map, happened.X, happened.Y));
                _tracers.Add((muzzle, ground, _clock, new Color("8fd8ff")));
                _flashes.Add((ground, _clock, 3, 0.25f, new Color("ffd08a")));
                _sounds.PlayAt(Now.Kind[happened.Unit] switch { Mover.Tank => "lance", Mover.Hover => "bolt", _ => "naval" }, muzzle);
                _sounds.PlayAt("splash", ground, 70);
                break;
            case EventKind.Destroyed or EventKind.Drowned:
                Vector3 spot = _before.Place[happened.Unit];
                bool water = happened.Kind == EventKind.Drowned;
                _flashes.Add((spot + Vector3.Up * 2, _clock, 8, 0.45f, water ? new Color("cfeeff") : new Color("ff9d45")));
                _flashes.Add((spot + Vector3.Up * 3, _clock, 5, 0.25f, new Color("fff3cf")));
                _sounds.PlayAt(water ? "drown" : Now.Kind[happened.Unit] == Mover.Ship ? "sink" : "explode", spot, 60);
                _sounds.Excite(0.12f);
                if (Now.Team[happened.Unit] == Player) _sounds.Voices.Announce(water ? "tank_drowned" : "unit_lost");
                if (water && Now.Team[happened.Unit] == Player) Announce("The sea took one of your tanks", new Color("ff7a66"));
                break;
            case EventKind.VentTaken:
                bool ours = happened.Other == Player;
                LastAlert = place;
                _sounds.Play(ours ? "taken" : "lost");
                _sounds.Voices.Announce(ours ? "vent_taken" : "vent_lost");
                _sounds.Excite(0.15f);
                Announce(ours ? $"You hold the {Match.VentName[happened.Unit]}" : $"The enemy took the {Match.VentName[happened.Unit]}", ours ? new Color("8ff0a8") : new Color("ff7a66"));
                break;
        }
    }

    // ---- Input ----

    // The keys and clicks of Red Alert 3, from its manual. Extra keys are only added where a Mac has no keypad.
    public override void _UnhandledInput(InputEvent input)
    {
        if (Paused || _done) return;
        switch (input)
        {
            case InputEventMouseButton { ButtonIndex: MouseButton.Left or MouseButton.Right } button: Click(button); break;
            case InputEventMouseButton { ButtonIndex: MouseButton.Middle } button:
                _turning = button.Pressed;
                if (button.Pressed && button.DoubleClick) ResetCamera();
                break;
            case InputEventMouseButton { ButtonIndex: MouseButton.WheelUp, Pressed: true }: Zoom(0.89f); break;
            case InputEventMouseButton { ButtonIndex: MouseButton.WheelDown, Pressed: true }: Zoom(1.12f); break;
            case InputEventMagnifyGesture pinch: Zoom(1 / pinch.Factor); break;
            case InputEventPanGesture swipe: Pan(swipe.Delta * 9); break;
            case InputEventMouseMotion motion: Drag(motion); break;
            case InputEventKey { Pressed: true, Echo: false } key: Press(key); break;
        }
    }

    private void Click(InputEventMouseButton button)
    {
        bool left = button.ButtonIndex == MouseButton.Left;
        if (button.Pressed)
        {
            _dragging = false;
            // Both buttons together: draw a formation line.
            if (left ? _rightDown != null : _leftDown != null)
            {
                _formation = Selected.Count > 0 ? GroundUnder(button.Position) : null;
                _formationEnd = _formation;
                _bothDown = true;
                DragBox = null;
                return;
            }
            // Waiting for a place: A, D, G, Ctrl or Alt and then a click of either button.
            if (left && Selected.Count > 0 && (Pending != null || button.CtrlPressed || button.AltPressed)) { OrderTo(button.Position, button.CtrlPressed, button.AltPressed); _swallow = true; return; }
            if (left) { _leftDown = button.Position; if (button.DoubleClick) { SelectKindAt(button.Position); _swallow = true; } }
            else _rightDown = button.Position;
            return;
        }
        if (_bothDown)
        {
            if (_formation is { } start && _formationEnd is { } end) OrderFormation(start, end);
            _formation = _formationEnd = null;
            _leftDown = _rightDown = null;
            _bothDown = false;
            _swallow = true;
            return;
        }
        if (_swallow) { _swallow = false; _leftDown = _rightDown = null; DragBox = null; return; }
        if (left && _leftDown != null)
        {
            if (_dragging && DragBox is { } box) SelectBox(box, button.ShiftPressed); else SelectAt(button.Position, button.ShiftPressed);
            _leftDown = null;
            DragBox = null;
        }
        else if (!left && _rightDown != null)
        {
            _rightDown = null;
            if (!_dragging) OrderTo(button.Position, button.CtrlPressed, button.AltPressed);
        }
        _dragging = false;
    }

    private void Drag(InputEventMouseMotion motion)
    {
        if (_turning) { _yaw -= motion.Relative.X * 0.006f; return; }
        if (_bothDown) { _formationEnd = GroundUnder(motion.Position) ?? _formationEnd; return; }
        if (_rightDown is { } right)
        {
            // Rapid scroll starts once the mouse has clearly moved; a plain right-click stays an order.
            if ((motion.Position - right).Length() > 10) _dragging = true;
        }
        else if (_leftDown is { } start)
        {
            if ((motion.Position - start).Length() > 8) _dragging = true;
            if (_dragging) DragBox = new Rect2(start, motion.Position - start).Abs();
        }
    }

    private void Press(InputEventKey key)
    {
        bool ctrl = key.CtrlPressed || key.MetaPressed, alt = key.AltPressed;
        Key code = key.PhysicalKeycode;
        bool again = code == _lastKey && _clock - _lastKeyTime < 0.4;
        _lastKey = code;
        _lastKeyTime = _clock;
        if (code is >= Key.Key0 and <= Key.Key9) { Group((int)(code - Key.Key0), ctrl, again); return; }
        int bookmark = Array.IndexOf([Key.J, Key.K, Key.L, Key.Semicolon], code);
        if (bookmark >= 0 && !key.ShiftPressed)
        {
            if (ctrl) { _bookmarks[bookmark] = _focus; Say("Camera place saved"); } else if (_bookmarks[bookmark] is { } saved) _focus = saved;
            return;
        }
        if (alt && Array.IndexOf([Key.S, Key.A, Key.D, Key.F], code) is >= 0 and var stance)
        {
            Give(OrderKind.SetStance, stance, -1);
            if (Selected.Count > 0) Say(StanceText[stance]);
            return;
        }
        switch (code)
        {
            case Key.Q: Choose(i => true); break;
            case Key.W: SelectKinds(everywhere: again); break;
            case Key.Tab: CycleSubgroup(key.ShiftPressed ? -1 : 1); break;
            case Key.A: Await(OrderKind.AttackMove); break;
            case Key.D: Await(OrderKind.Reverse); break;
            case Key.G: Await(OrderKind.Move); break;
            case Key.S when !key.ShiftPressed: Give(OrderKind.None, -1, -1); break;
            case Key.B: Give(OrderKind.Retreat, -1, -1); break; // ours: back to safe ground
            case Key.X: Give(OrderKind.Scatter, -1, -1); break;
            case Key.F when key.ShiftPressed: ToggleAuto(); break; // ours, from the object reference
            case Key.F: UseAbility(); break;
            case Key.Z when ctrl: TogglePlanning(); break;
            case Key.H: LookAt(new Vector2(150, 135)); break;
            case Key.Space: _focus = new Vector3(LastAlert.X, 0, LastAlert.Z); break;
            case Key.Kp4 or Key.Bracketleft: _yaw -= 0.26f; break;
            case Key.Kp6 or Key.Bracketright: _yaw += 0.26f; break;
            case Key.Kp8 or Key.Equal: Zoom(0.8f); break;
            case Key.Kp2 or Key.Minus: Zoom(1.25f); break;
            case Key.Kp5 or Key.Backslash: ResetCamera(); break;
            case Key.End or Key.Backspace: HudHidden = !HudHidden; break;
            case Key.F12: SavePicture(); break;
            case Key.Z or Key.C or Key.E or Key.R or Key.T or Key.Y or Key.U or Key.I or Key.N: Say("That key is for base building, which comes in the next stage"); break;
        }
    }

    private static readonly string[] StanceText =
        ["Guard: fight what comes near, then return", "Aggressive: chase enemies on sight", "Hold Ground: never move, not even for the tide", "Hold Fire: do not shoot"];

    private void Say(string text) => Announce(text, new Color("dce7ec"));

    private void Await(OrderKind kind) => Pending = Selected.Count > 0 ? kind : null;

    private void Group(int number, bool create, bool jump)
    {
        if (create) { if (Selected.Count > 0) { _groups[number] = [.. Selected]; Say($"Group {number}: {Selected.Count} units"); } return; }
        if (_groups[number] is not { } group) return;
        group.RemoveWhere(i => !Now.Alive[i]);
        if (group.Count == 0) return;
        Choose(group.Contains);
        if (jump) _focus = Middle(group);
    }

    public int[]? GroupMembers(int number) => _groups[number]?.Where(i => Now.Alive[i]).ToArray();

    private Vector3 Middle(IEnumerable<int> units)
    {
        Vector3 sum = units.Aggregate(Vector3.Zero, (total, i) => total + Now.Place[i]) / units.Count();
        return new Vector3(sum.X, 0, sum.Z);
    }

    private void CycleSubgroup(int step)
    {
        for (int n = 1; n <= 3; n++)
        {
            int kind = ((int)Subgroup + step * n + 9) % 3;
            if (!Selected.Any(i => (int)Now.Kind[i] == kind)) continue;
            Subgroup = (Mover)kind;
            return;
        }
    }

    private void UseAbility()
    {
        if (Selected.Count == 0) return;
        if (Subgroup == Mover.Ship) { _sounds.Play("deny"); Say("The Lamplighter's Flare blinds base defences, which come in the next stage"); return; }
        int[] units = [.. Selected.Where(i => Now.Kind[i] == Subgroup).Order()];
        if (units.Length > 0) Submit(new Command(Player, OrderKind.Ability, -1, -1, units));
    }

    /// <summary>Lets the selected units of one type use their ability when they see fit, or takes that away again.</summary>
    private void ToggleAuto()
    {
        int[] units = [.. Selected.Where(i => Now.Kind[i] == Subgroup).Order()];
        if (units.Length == 0 || Subgroup == Mover.Ship) return;
        bool on = !Now.Auto[units[0]];
        Submit(new Command(Player, OrderKind.SetAuto, on ? 1 : 0, -1, units));
        Say(on ? "They use their ability when they see fit" : "They use their ability only when you say so");
    }

    /// <summary>In planning mode orders pile up, and all units start together when it ends.</summary>
    private void TogglePlanning()
    {
        Planning = !Planning;
        Say(Planning ? "Planning mode: give orders, then press Ctrl-Z again to start them all" : "Go!");
        if (Planning) return;
        _orders.AddRange(_planned);
        _planned.Clear();
    }

    private void SavePicture()
    {
        string file = $"user://picture-{Time.GetDatetimeStringFromSystem().Replace(':', '-')}.png";
        GetViewport().GetTexture().GetImage().SavePng(file);
        Say("Picture saved to " + ProjectSettings.GlobalizePath(file));
    }

    public void Zoom(float factor) => _wantedZoom = Mathf.Clamp(_wantedZoom * factor, 55, 330);

    private void ResetCamera() { _yaw = 0; _wantedZoom = 205; }

    private void Pan(Vector2 pixels)
    {
        float scale = _zoom / 900f;
        _focus += new Vector3(pixels.X * scale, 0, pixels.Y * scale * 1.3f).Rotated(Vector3.Up, _yaw);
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
            if (way == Vector2.Zero && GetWindow().HasFocus() && _leftDown == null && _rightDown == null && new Rect2(-2, -2, size + new Vector2(4, 4)).HasPoint(mouse))
            {
                if (mouse.X < 6) way.X--;
                if (mouse.X > size.X - 6) way.X++;
                if (mouse.Y < 6) way.Y--;
                if (mouse.Y > size.Y - 6) way.Y++;
            }
        }
        // Rapid scroll: the view keeps moving while the right button is held, faster the further the mouse is pulled.
        if (ScrollFrom is { } anchor && !Paused) Pan((GetViewport().GetMousePosition() - anchor) * 3 * delta);
        _focus += new Vector3(way.X, 0, way.Y).Rotated(Vector3.Up, _yaw) * _zoom * 1.1f * delta;
        _focus = new Vector3(Mathf.Clamp(_focus.X, 10, Map.Width * 2 - 10), 0, Mathf.Clamp(_focus.Z, 10, Map.Height * 2 - 10));
        _zoom = Mathf.Lerp(_zoom, _wantedZoom, 1 - Mathf.Exp(-12 * delta));
        Camera.Position = _focus + new Vector3(0, _zoom, _zoom * 0.72f).Rotated(Vector3.Up, _yaw);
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

    private void Choose(Func<int, bool> wanted, bool add = false)
    {
        if (!add) Selected.Clear();
        for (int i = 0; i < Now.Count; i++) if (Now.Alive[i] && Now.Team[i] == Player && wanted(i)) Selected.Add(i);
        FixSubgroup();
        if (Selected.Count == 0) return;
        _sounds.Play("select");
        _sounds.Voices.Answer(Subgroup, "select");
    }

    private void FixSubgroup()
    {
        if (Selected.Count > 0 && !Selected.Any(i => Now.Kind[i] == Subgroup)) Subgroup = Selected.Select(i => Now.Kind[i]).Min();
    }

    public void Deselect(int unit) { Selected.Remove(unit); FixSubgroup(); }
    public void SelectOnly(int unit) => Choose(i => i == unit);
    public void SelectAll(Mover? kind) => Choose(i => kind == null || Now.Kind[i] == kind);

    private bool OnScreen(int i) => !Camera.IsPositionBehind(PlaceOf(i)) && GetViewport().GetVisibleRect().HasPoint(Camera.UnprojectPosition(PlaceOf(i)));

    private void SelectAt(Vector2 screen, bool add)
    {
        int unit = UnitAt(screen, Player);
        if (unit < 0) { if (!add) Selected.Clear(); return; }
        if (add && Selected.Contains(unit)) Deselect(unit); else Choose(i => i == unit, add);
    }

    private void SelectKindAt(Vector2 screen)
    {
        int unit = UnitAt(screen, Player);
        if (unit >= 0) Choose(i => Now.Kind[i] == Now.Kind[unit] && OnScreen(i));
    }

    private void SelectKinds(bool everywhere)
    {
        var kinds = Selected.Select(i => Now.Kind[i]).ToHashSet();
        if (kinds.Count > 0) Choose(i => kinds.Contains(Now.Kind[i]) && (everywhere || OnScreen(i)));
    }

    private void SelectBox(Rect2 box, bool add) =>
        Choose(i => !Camera.IsPositionBehind(PlaceOf(i)) && box.HasPoint(Camera.UnprojectPosition(PlaceOf(i))), add);

    private void OrderTo(Vector2 screen, bool force, bool waypoint)
    {
        if (Selected.Count == 0) return;
        OrderKind? pending = Pending;
        Pending = null;
        int unit = UnitAt(screen, force ? null : 1 - Player);
        if (unit >= 0 && pending == null) { Give(OrderKind.Attack, -1, unit, waypoint); Mark(Now.Place[unit], new Color("ff6a50")); return; }
        if (GroundUnder(screen) is not { } place) return;
        OrderKind kind = force ? OrderKind.ForceFire : pending ?? OrderKind.Move;
        Give(kind, CellAt(place), -1, waypoint);
        Mark(place, kind switch { OrderKind.AttackMove => new Color("ff9a4d"), OrderKind.ForceFire => new Color("ff6a50"), _ => new Color("8ff0a8") });
    }

    private static int CellAt(Vector3 place) => Map.CellAt((int)(place.X * 1000), (int)(place.Z * 1000));

    /// <summary>An order given on the minimap.</summary>
    public void OrderToPlace(Vector3 place, bool waypoint)
    {
        if (Selected.Count == 0) return;
        Give(Pending ?? OrderKind.Move, CellAt(place), -1, waypoint);
        Pending = null;
    }

    private void OrderFormation(Vector3 start, Vector3 end)
    {
        if ((end - start).Length() < 6) { Give(OrderKind.Move, CellAt(start), -1); return; }
        Submit(new Command(Player, OrderKind.Move, CellAt(start), -1, [.. Selected.Order()], CellEnd: CellAt(end)));
    }

    private void Give(OrderKind kind, int cell, int target, bool queue = false)
    {
        if (Selected.Count > 0) Submit(new Command(Player, kind, cell, target, [.. Selected.Order()], Queue: queue || Planning && kind is not (OrderKind.SetStance or OrderKind.None)));
    }

    private void Submit(Command order)
    {
        if (_demo) return;
        (Planning && order.Kind is not (OrderKind.SetStance or OrderKind.SetAuto or OrderKind.None) ? _planned : _orders).Add(order);
        LastOrder = order;
        _lastOrder = Now.Tick * TickLength;
        OrdersGiven++;
        int[] ready = order.Kind == OrderKind.Ability ? [.. order.Units.Where(i => Now.AbilityReady[i] <= Now.Tick)] : [];
        if (order.Kind == OrderKind.Ability && ready.Length == 0) { if (!Planning) _sounds.Play("deny"); return; }
        _sounds.Play(order.Kind is OrderKind.Attack or OrderKind.AttackMove or OrderKind.ForceFire ? "attack" : "order");
        string? answer = order.Kind switch
        {
            OrderKind.Attack or OrderKind.AttackMove or OrderKind.ForceFire => "attack",
            OrderKind.Move or OrderKind.Scatter => "move",
            OrderKind.Retreat or OrderKind.Reverse => "retreat",
            // Tanks that are locked down drive off again, so they answer as if told to move.
            OrderKind.Ability => Now.Locked[ready[0]] ? "move" : "ability",
            _ => null,
        };
        if (answer != null) _sounds.Voices.Answer(Subgroup, answer);
        if (order.Kind == OrderKind.Ability) _sounds.PlayAt(Subgroup == Mover.Tank ? "lock" : "boost", Now.Place[order.Units[0]]);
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
        if (_formation is { } lineStart && _formationEnd is { } lineEnd)
            for (int n = 0; n < Math.Min(Selected.Count, 40); n++)
                Ring(_flagDraw, flags++, lineStart.Lerp(lineEnd, Selected.Count == 1 ? 0.5f : n / (Selected.Count - 1f)) + Vector3.Up * 0.6f, 3, new Color("8ff0a8"));
        foreach (int cell in Selected.SelectMany(i => Now.Waypoints[i]).Distinct().Take(76 - flags))
            Ring(_flagDraw, flags++, new Vector3(Map.CentreX(cell) / 1000f, Math.Max(level, Match.World.Map.Ground[cell] / 1000f) + 0.6f, Map.CentreY(cell) / 1000f), 1.8f, new Color("ffe08a"));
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
