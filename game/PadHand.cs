using Godot;

namespace TidebreakWars.Game;

/// <summary>
/// The hand on the controller. It moves a pointer of its own and gives the game the same events as a mouse, at one place
/// (<see cref="Move"/>, <see cref="Push"/>), so every screen and every order works with it. What goes beyond a mouse is here too:
/// the circle, the wheels, the groups, and the cross in menus. It sleeps until somebody touches a controller, and the first move
/// of the mouse or a key sends it to sleep again.
/// </summary>
public sealed partial class PadHand : Node
{
    private static PadHand? _one;
    /// <summary>For the self-test.</summary>
    internal static PadHand Own => _one!;
    /// <summary>The button that shows what the sea floods next is held.</summary>
    public static bool ShowsTide => Pad.InUse && _one is { } hand && (hand._tide || hand._shows);

    private Main? _main;
    private readonly PadView _view;
    private readonly float[] _axis = new float[6];
    private readonly Dictionary<(int Device, int Axis), float> _rests = [], _last = []; // where each stick stood when the mouse took over, and where it is
    private readonly bool[] _down = new bool[Pad.Buttons];
    private readonly Queue<(int Button, bool Down)> _news = [];
    private int _device;
    private const int Mine = 4711; // the number of a device that nobody has: so it knows its own events again
    private bool _pushing, _away, _leaves;
    private double _clock;
    private Vector2 _strayed; // how far the mouse has moved since somebody took the controller
    private ulong _strayedAt;
    private ulong _left;      // when somebody took the mouse
    private ulong _took;      // when somebody took the controller. Hiding the pointer of the computer can look like a move of it
    private readonly Queue<Vector2> _trail = []; // where it sent the pointer of the computer last
    private bool _back;       // the mouse was pushed a little, and the pointer has to go back to its place

    // ---- What the view shows ----

    public Vector2 At { get; private set; }
    public PadWheel? Wheel { get; private set; }
    public Rect2? Ring { get; private set; }
    public (Vector2 Middle, float Radius)? Circle { get; private set; }
    public bool Rests => Lead is { } lead && (lead.Film != null || lead.Photo != null); // nothing of it is in a film or on a photo
    public bool ShowsPointer => InBattle || !_byCross;

    private PadHand() { (Name, ProcessMode, ProcessPriority) = ("Controller", ProcessModeEnum.Always, -100); _view = new PadView(this); } // no text. Before the battle, which reads the pointer

    /// <summary>The first screen of the game calls it, also after it was left and made again.</summary>
    public static void Serve(Main main)
    {
        if (_one == null || !IsInstanceValid(_one))
        {
            _one = new PadHand();
            main.GetTree().Root.CallDeferred(Node.MethodName.AddChild, _one);
        }
        _one._main = main;
    }

    public override void _Ready()
    {
        var layer = new CanvasLayer { Layer = 90 };
        AddChild(layer);
        layer.AddChild(_view);
        Input.JoyConnectionChanged += Connected;
        Sleep();
    }

    public override void _ExitTree() => Input.JoyConnectionChanged -= Connected;

    private Main? Lead => _main != null && IsInstanceValid(_main) && _main.IsInsideTree() ? _main : null;
    private Battle? Battle => Lead?.Hud is { } hud && IsInstanceValid(hud) && !hud.Battle.IsQueuedForDeletion() ? hud.Battle : null;
    private bool InBattle => Battle is { Paused: false } battle && battle.Now.Winner < 0 && !Lead!.HasScreen;

    // ---- Who has the hand ----

    public override void _Input(InputEvent input)
    {
        if (input.Device == Mine) return;
        switch (input)
        {
            case InputEventJoypadButton button:
                GetViewport().SetInputAsHandled(); // Godot would move a focus of its own with it
                if (Lead?.Film is { } film) { if (button.Pressed && !_away) film.Leave(); break; } // as every key does
                if (Battle is { InScene: true, Paused: false } scene && !Lead!.HasScreen) { if (button.Pressed && !_away) scene.HurryScene(); break; }
                if (Pad.Inner(button.ButtonIndex) is >= 0 and var index && !_away) Note(index, button.Pressed, button.Device);
                break;
            case InputEventJoypadMotion motion:
                GetViewport().SetInputAsHandled();
                if (!_away) Note(motion);
                break;
            case InputEventMouseMotion mouse when Pad.InUse:
                // A mouse on a table that shakes is nobody's hand.
                // And the pointer of the computer goes along with ours, which it reports as moves of the mouse.
                if (Time.GetTicksMsec() > _took + 300 && !IsEcho(mouse))
                {
                    if (Time.GetTicksMsec() > _strayedAt + 500) _strayed = Vector2.Zero;
                    _strayedAt = Time.GetTicksMsec();
                    _strayed += mouse.Relative;
                    if (_strayed.Length() > 10) { Leave(); break; }
                    _back = true;
                }
                GetViewport().SetInputAsHandled();
                break;
            case InputEventMouseMotion late when Time.GetTicksMsec() < _left + 500 && IsEcho(late):
                // On a busy computer the last of our own moves is reported when somebody has taken the mouse already. Between his press and
                // his letting go it would lead away from the key, and the key would not work.
                GetViewport().SetInputAsHandled();
                break;
            case InputEventMouseButton or InputEventKey { Pressed: true } or InputEventMagnifyGesture or InputEventPanGesture when Pad.InUse: Leave(); break;
        }
    }

    /// <summary>Whether the computer only reports where we have sent its pointer.</summary>
    private bool IsEcho(InputEventMouseMotion mouse) => _trail.Any(p => p.DistanceTo(mouse.Position) < 2.5f / GetViewport().GetScreenTransform().Scale.X);

    private void Note(int index, bool down, int device)
    {
        if (down) Take(device);
        index = Pad.Meant(index);
        if (!Pad.InUse || _down[index] == down) return;
        _down[index] = down;
        _news.Enqueue((index, down));
    }

    private void Note(InputEventJoypadMotion motion)
    {
        int axis = (int)motion.Axis;
        if (axis is < 0 or > 5) return;
        // A throttle or a worn stick can stand far from its middle all day. Only one that is moved from where it stood takes over.
        float rest = _rests.TryGetValue((motion.Device, axis), out float stood) ? stood : _rests[(motion.Device, axis)] = Math.Abs(motion.AxisValue) > 0.9f ? motion.AxisValue : 0;
        _last[(motion.Device, axis)] = motion.AxisValue;
        if (!Pad.InUse && Math.Abs(motion.AxisValue) > 0.5f && Math.Abs(motion.AxisValue - rest) > 0.4f) Take(motion.Device);
        if (!Pad.InUse || motion.Device != _device) return;
        _axis[axis] = motion.AxisValue;
        if (axis >= 4) Note(Pad.LeftTrigger + axis - 4, motion.AxisValue > (_down[Pad.LeftTrigger + axis - 4] ? 0.25f : 0.5f), motion.Device);
    }

    /// <summary>The player takes the controller. All signs change with it.</summary>
    private void Take(int device)
    {
        if (device != _device || !Pad.InUse)
        {
            _device = device;
            Array.Clear(_axis);
            Godot.Collections.Dictionary about = Input.GetConnectedJoypads().Contains(device) ? Input.GetJoyInfo(device) : [];
            string maker = about.TryGetValue("vendor_id", out Variant id) ? id.AsString() : ""; // no text
            Pad.Kind = Pad.KindOf(Input.GetJoyName(device), int.TryParse(maker, out int number) && number > 0 ? number : Pad.MakerOf(Input.GetJoyGuid(device)));
        }
        if (Pad.InUse) return;
        Pad.InUse = true;
        Pad.Changed();
        At = GetViewport().GetMousePosition().Clamp(Vector2.Zero, Edge);
        (_strayed, _took) = (Vector2.Zero, Time.GetTicksMsec());
        Array.Clear(_down);
        _news.Clear();
        _trail.Clear();
        (_place, _wasIn, _stuck) = (default, false, -1);
        _ways.Clear();
        Input.MouseMode = Input.MouseModeEnum.Hidden;
        _back = true; // the pointer of the computer can be outside of the window, and then no button would light up
        _view.Visible = true;
        SetProcess(true);
        _view.SetProcess(true);
    }

    /// <summary>The player takes the mouse or a key.</summary>
    private void Leave()
    {
        if (_pushing) { _leaves = true; return; } // in the middle of an event of its own: right after it
        Release();
        Input.MouseMode = Input.MouseModeEnum.Visible;
        _left = Time.GetTicksMsec();
        Sleep();
    }

    private void Sleep()
    {
        (Pad.InUse, Pad.Pushes, Pad.View, _view.Visible, Ring, _leaves) = (false, false, Vector2.Zero, false, null, false);
        Pad.Changed();
        Array.Clear(_axis);
        foreach (((int, int) stick, float at) in _last) _rests[stick] = at;
        SetProcess(false);
        _view.SetProcess(false);
    }

    /// <summary>Nothing is held any more: the battle has gone, or a menu came over it.</summary>
    private void Release()
    {
        foreach (MouseButton button in _held.ToArray()) Push(button, false);
        (_choosing, _ordering, _shoulder, _tide, Wheel, Circle, _group, _turned) = (-1, -1, null, false, null, null, -1, false);
        (_pauseAt, _viewAt) = (-1, -1);
        LetGoOfDeeds();
        _painted.Clear();
    }

    private void Connected(long device, bool connected)
    {
        if (connected || !Pad.InUse || device != _device) return;
        // Its battery is empty, or somebody pulled the cable. The match waits.
        bool fights = InBattle && Battle is { Replay: null };
        if (fights) Battle!.EndModes(); // or the key would only end what waits for a click
        Leave();
        if (fights) Key(Godot.Key.Escape);
    }

    public override void _Notification(int what)
    {
        if (what is not ((int)NotificationApplicationFocusOut or (int)NotificationApplicationFocusIn)) return;
        _away = what == NotificationApplicationFocusOut;
        if (!_away || !Pad.InUse) return;
        Release();
        Array.Clear(_axis);
        Array.Clear(_down);
        _news.Clear();
    }

    // ---- The one place where it becomes a mouse ----

    private readonly HashSet<MouseButton> _held = [];
    private Vector2 Edge => GetViewport().GetVisibleRect().Size - Vector2.One;

    private Vector2 Seen => GetViewport().GetScreenTransform() * At; // events count in points of the window

    private void Give(InputEvent input)
    {
        (_pushing, input.Device) = (true, Mine);
        try
        {
            Input.FlushBufferedEvents(); // moves that wait are put together, and a move of the mouse must not become one of ours
            Input.ParseInputEvent(input);
            Input.FlushBufferedEvents(); // at once, so that this picture shows it
        }
        finally { _pushing = false; }
    }

    /// <summary>Points at a place of the screen.</summary>
    private void Move(Vector2 to)
    {
        // What a person did a moment ago comes first. A press of the mouse means that the pointer is his now, and ours must not lead it away.
        _pushing = true;
        try { Input.FlushBufferedEvents(); } finally { _pushing = false; }
        if (_leaves) return;
        Vector2 way = to - At;
        At = to;
        // Much of the game asks the computer where the mouse is. So that goes along, hidden, and stands here when somebody takes the mouse.
        if (_trail.Count > 11) _trail.Dequeue();
        _trail.Enqueue(At);
        Input.WarpMouse(Seen);
        Give(new InputEventMouseMotion { Position = Seen, GlobalPosition = Seen, Relative = way, ButtonMask = _held.Contains(MouseButton.Left) ? MouseButtonMask.Left : 0 });
    }

    /// <summary>Presses a button of the mouse, or lets it go.</summary>
    private void Push(MouseButton button, bool down, bool later = false, bool twice = false)
    {
        if (down) _held.Add(button); else _held.Remove(button);
        Give(new InputEventMouseButton { Position = Seen, GlobalPosition = Seen, ButtonIndex = button, Pressed = down, ShiftPressed = later, DoubleClick = twice, ButtonMask = _held.Contains(MouseButton.Left) ? MouseButtonMask.Left : 0 });
    }

    private void Click(MouseButton button, bool later = false, bool twice = false) { Push(button, true, later, twice); Push(button, false, later); }

    private void Key(Key key)
    {
        Give(new InputEventKey { Keycode = key, PhysicalKeycode = key, Pressed = true });
        Give(new InputEventKey { Keycode = key, PhysicalKeycode = key, Pressed = false });
    }

    // ---- Every picture ----

    private const float Rest = 0.2f;
    private Vector2 Stick(bool right) => Bent(right ? new Vector2(_axis[2], _axis[3]) : new Vector2(_axis[0], _axis[1]));
    // Around the middle a stick is never quite still. Beyond that a small push is a small move.
    private static Vector2 Bent(Vector2 stick) => stick.Length() is var far && far < Rest ? Vector2.Zero : stick / far * Mathf.Pow(Math.Min(1, (far - Rest) / (0.95f - Rest)), 1.7f);
    private Vector2 Pointing => Stick(Pad.SwapSticks);
    private Vector2 Viewing => Stick(!Pad.SwapSticks);
    private bool IsDown(PadKey key) => _down[Pad.Get(key)];

    private bool _wasIn;

    public override void _Process(double delta)
    {
        _clock += delta;
        if (_leaves) { Leave(); return; }
        if (_away) { _back = true; return; } // the pointer of the computer belongs to another program now
        At = At.Clamp(Vector2.Zero, Edge);
        if (_back) { _back = false; Move(At); }
        if (Lead?.Photo is { } photo) { Photograph(photo); return; }
        bool fights = InBattle;
        if (fights != _wasIn) { Release(); _wasIn = fights; _place = default; _ways.Clear(); Pad.View = Vector2.Zero; Pad.Pushes = false; }
        if (Answers()) return;
        while (_news.TryDequeue(out var news))
        {
            // One button can close a menu or open one, and then the rest is meant for what comes.
            if (InBattle != fights) { if (news.Down) continue; fights = InBattle; }
            if (fights) Fight(news.Button, news.Down); else if (!Stroll(news.Button, news.Down)) Browse(news.Button, news.Down);
        }
        if (InBattle != _wasIn) return;
        if (fights) Fight((float)delta); else { Stroll((float)delta); Browse((float)delta); }
        Tremble();
        if (_leaves) Leave();
    }

    private float _speed;

    /// <summary>The pointer: quick over empty ground, slow near what can be chosen or attacked.</summary>
    private void Steer(Vector2 stick, float delta, float slow)
    {
        Pad.Pushes = stick != Vector2.Zero;
        if (stick == Vector2.Zero) { _speed = 0; return; }
        // It gathers speed, so that a short push is a small step.
        _speed = Mathf.MoveToward(_speed, 1, delta * 3.2f);
        Vector2 to = At + stick * (700 + 1100 * _speed) * slow * Pad.Pace(0) * delta;
        Move(to.Clamp(Vector2.Zero, Edge));
    }

    // ---- Asking for a button, for the settings ----

    private static Action<int>? _asked;
    private static Func<int, bool, bool>? _asks;
    private int _asksFor = -1;   // the button that is pressed since then
    private double _askedAt;
    /// <summary>The next button that is pressed goes here and nowhere else.</summary>
    public static void Ask(Action<int>? answer) => (_asked, _asks) = (answer, null);
    /// <summary>All buttons go here until the answer is yes, and with each whether it was held. The sticks are for whoever asks: see <see cref="Pointed"/>.</summary>
    public static void AskSpot(Func<int, bool, bool>? answer) => (_asked, _asks) = (null, answer);
    public static bool Asks => _asked != null || _asks != null;
    /// <summary>Where one of the sticks points, for whoever asks for a place.</summary>
    public static Vector2 Pointed => _one is { } hand && IsInstanceValid(hand) && Pad.InUse ? new Vector2(hand._axis[0], hand._axis[1]) is var left && new Vector2(hand._axis[2], hand._axis[3]) is var right && left.Length() > right.Length() ? left : new Vector2(hand._axis[2], hand._axis[3]) : Vector2.Zero;

    /// <summary>Tells whether somebody asks, and then the buttons do nothing else.</summary>
    private bool Answers()
    {
        if (!Asks) { _asksFor = -1; return false; }
        while (Asks && _news.TryDequeue(out var press))
        {
            if (_asked is { } answer) { if (press.Down) { _asked = null; answer(press.Button); } continue; }
            if (press.Down) (_asksFor, _askedAt) = (press.Button, _clock);
            else if (press.Button == _asksFor) { _asksFor = -1; Tell(press.Button, false); }
        }
        if (_asksFor >= 0 && _clock - _askedAt > ForDeed) { int held = _asksFor; _asksFor = -1; Tell(held, true); }
        return true;

        static void Tell(int button, bool held) { if (_asks is { } ask && ask(button, held)) _asks = null; }
    }

    // ---- In the hands ----

    private double _shaken = -10;
    private Alert? _lastAlert;

    private void Shake(float weak, float strong, float seconds)
    {
        if (Pad.Shaking == Shaking.Off) return;
        float share = Pad.Shaking == Shaking.Light ? 0.45f : 1;
        Input.StartJoyVibration(_device, weak * share, strong * share, seconds);
        Shaken++;
    }

    /// <summary>One push, so that the player feels what he has chosen.</summary>
    public static void Feel() { if (Pad.InUse) _one?.Shake(0.5f, 0.7f, 0.25f); }

    /// <summary>How often it shook, for the self-test.</summary>
    public int Shaken { get; private set; }

    /// <summary>A big strike shakes as long as the picture does, a loss gives one push.</summary>
    private void Tremble()
    {
        if (!InBattle || Battle is not { Frozen: false } battle) return;
        if (battle.Strikes.Shake > 0.05f && _clock - _shaken > 0.15) { _shaken = _clock; Shake(0.4f, Math.Min(1, battle.Strikes.Shake), 0.22f); }
        Alert? news = battle.Alerts.Newest.FirstOrDefault(a => a.Kind is AlertKind.BaseAttacked or AlertKind.BuildingLost or AlertKind.Strike);
        if (news != null && news != _lastAlert && _lastAlert != null) Shake(0.5f, 0.7f, 0.25f);
        _lastAlert = news ?? _lastAlert ?? new Alert(default, default, 0);
    }
}
