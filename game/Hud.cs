using Godot;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

/// <summary>Everything drawn on top of the battle. Each part of the screen is a <see cref="HudPart"/> in its own file.</summary>
public sealed partial class Hud : Control
{
    public readonly Battle Battle;
    /// <summary>Seconds since the battle started. It also runs while the match is paused.</summary>
    public double Clock { get; private set; }
    /// <summary>Where the mouse is in this frame.</summary>
    public Vector2 Mouse { get; private set; }
    public Rect2 MapBox => _minimap.MapBox;
    public Rect2 MapRoom => _minimap.Room;
    public Rect2 MapFrame => _minimap.Frame;
    /// <summary>Where the panels at the upper left end.</summary>
    public float LeftBottom => Math.Max(Part<Guide>().Bottom, Math.Max(Part<ScorePanel>().Bottom, Math.Max(Math.Max(Part<WavePanel>().Bottom, Part<IslePanel>().Bottom), Part<GoalPanel>().Bottom)));

    /// <summary>What the mouse rests on, and for how long.</summary>
    public (Rect2 Panel, Rect2 Box, Tip Tip)? TipShown { get; private set; }
    public double TipAge => Clock - _tipSince;
    private double _tipSince;

    /// <summary>What calls the player, and which of it has colour.</summary>
    public Alarms Alarms { get; }
    private readonly Minimap _minimap;
    private readonly List<HudPart> _parts = [];
    /// <summary>Whether a point lies on a panel. A press asks this: <see cref="Battle.PointerOnScreen"/> is where the mouse was in the last picture, and a slow picture can be long ago.</summary>
    public bool Covers(Vector2 point) { foreach (HudPart part in _parts) if (part.Covers(point)) return true; return false; }
    /// <summary>Whether a panel of the last frame lies there, so that labels of the battlefield can keep out of its way.</summary>
    public bool IsUnderPanel(Rect2 box)
    {
        // Asked for each bar in each picture: with Any and a small function for each part this was a third of all that a battle left for the collector.
        foreach (HudPart part in _parts) if (part.Touches(box)) return true;
        return false;
    }

    /// <summary>For a place beyond the picture: where at its edge an arrow has to stand, free of the panels, and which way it points.</summary>
    /// <param name="room">Half of the room that it needs there.</param>
    public (Vector2 At, Vector2 Way)? EdgeTo(Vector3 place, float room = 20)
    {
        Rect2 seen = new Rect2(Vector2.Zero, Size).Grow(-60);
        Vector3 to = Battle.Camera.GlobalBasis.Inverse() * (place - Battle.Camera.GlobalPosition);
        var side = new Vector2(to.X, to.Z < 0 ? -to.Y : Math.Abs(to.Z));
        if (side.LengthSquared() < 0.01f) return null;
        side = side.Normalized();
        Vector2 half = seen.Size / 2, edge = seen.GetCenter() + side * Math.Min(half.X / Math.Max(0.001f, Math.Abs(side.X)), half.Y / Math.Max(0.001f, Math.Abs(side.Y)));
        // What lies straight behind the clock of the sea must not be without an arrow: it comes in as far as it has to.
        for (int step = 0; step < 16; step++, edge -= side * 24)
            if (!IsUnderPanel(new Rect2(edge - Vector2.One * room, Vector2.One * room * 2))) return (edge, side);
        return null;
    }

    /// <summary>How much of the screen all panels cover.</summary>
    public float Covered => HudPart.Covered(_parts, Size);

    public T Part<T>() where T : HudPart
    {
        // Asked for each unit in each picture: who was found once is not looked for again.
        if (_found.TryGetValue(typeof(T), out HudPart? part)) return (T)part;
        T found = _parts.OfType<T>().First();
        _found[typeof(T)] = found;
        return found;
    }
    private readonly Dictionary<Type, HudPart> _found = [];

    public Hud(Battle battle)
    {
        Battle = battle;
        Alarms = new Alarms(this);
        MouseFilter = MouseFilterEnum.Ignore;
        // The later ones lie on top.
        var messages = new Messages(this);
        _minimap = new Minimap(this);
        foreach (HudPart part in (HudPart[])[new PlacementView(this), new AllyMarks(this), new SignMarks(this), new SideMarks(this), new GunEdges(this), new OrderLines(this), new UnitBars(this), new GoalMarks(this), new VentLabels(this), new PlaceLabels(this), new HouseLabels(this), new GiftSigns(this), new TransportLabels(this), new PlacementWords(this), new GoalPanel(this), new SteelConsole(this), new TideClock(this), new WeatherSign(this), new DaySign(this), new WildSign(this), new HarbourPanel(this), new PowerPanel(this), new ScorePanel(this), new WavePanel(this), new WaveMoment(this), new DownfallMoment(this), new IslePanel(this), new ResourcePanel(this), _minimap, new ViewFrame(this, _minimap), new AllyPanel(this), new MatchControls(this), new NationPanel(this), new BuildMenu(this), new PowerBar(this), new BoonBar(this), new Guide(this), new SelectionPanel(this), new GroupBar(this), new VoiceLine(this), new CommanderCard(this), new FriendsPanel(this), new WatchPanel(this), new RacePanel(this), messages, new SignWheel(this), new PlanPen(this), new PointerAdvice(this), .. ReplayBar.For(this), new Tooltip(this)])
        {
            _parts.Add(part);
            AddChild(part);
            if (battle.Replay != null && !ReplayBar.Stays(part)) (part.Visible, part.ProcessMode) = (false, ProcessModeEnum.Disabled);
        }
        battle.Announced += (text, colour) => messages.Add(text, colour);
        battle.Defeated += messages.Add;
        battle.Received += Part<FriendsPanel>().Receive;
    }

    public override void _Ready() => SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);

    public override void _Process(double delta)
    {
        using Spent.Block _ = Spent.Of(Spent.Part.Panels);
        using Spent.Panel longest = Spent.OfPanel(this);
        Clock += delta;
        Vector2 mouse = GetViewport().GetMousePosition();
        if (Battle.HudHidden != _wasHidden) (_wasHidden, _stirred) = (Battle.HudHidden, 3);
        else if (_stirred > 0) _stirred--;
        (MouseMoves, Mouse) = (mouse != Mouse, mouse);
        if (MouseMoves || Stirs || Battle.Focus != _view) (_view, _pointedAt) = (Battle.Focus, Clock); // a controller moves the view instead. But not a unit that walks under a mouse at rest
        // It still lies where START was, and there the build menu is now: no card before it is moved.
        _rested ??= mouse;
        if (mouse != _rested) _touched = true;
        (Rect2 Panel, Rect2 Box, Tip Tip)? tip = Battle.Paused || Battle.HudHidden || !_touched ? null : _parts.AsEnumerable().Reverse().Where(p => p.Covers(mouse)).Select(p => p.TipAt(mouse)).FirstOrDefault();
        if (tip?.Box != _clicked) _clicked = null; else if (_clicked != null) tip = null;
        // A key has changed the page below a mouse that lies still: the new picture there has not asked for its card.
        if (tip is { } other && TipShown is { } last && other.Box == last.Box && other.Tip.Title != last.Tip.Title && !MouseMoves) (_clicked, tip) = (other.Box, null);
        if (tip?.Box != TipShown?.Box) _tipSince = Clock;
        TipShown = tip;
        Alarms.Refresh(Battle.Now);
        Battle.PointerOnScreen = !Battle.HudHidden && _parts.Any(p => p.Covers(mouse));
    }

    /// <summary>Where places of the world are on the screen in this picture.</summary>
    public Sight Sight { get; } = new();

    /// <summary>The player has just pressed something, or the panels appear: all of them are painted again.</summary>
    public bool Stirs => _stirred > 0;
    /// <summary>The mouse was somewhere else in the last picture.</summary>
    public bool MouseMoves { get; private set; }
    /// <summary>The player points at something. Once the mouse has lain still for some seconds the names at it go too: a field at rest has no words.</summary>
    public bool Points => Clock - _pointedAt < 4;
    /// <summary>For the pictures: the mouse has lain still for long.</summary>
    public void LieStill() => _pointedAt = Clock - 60;
    private double _pointedAt;
    private Vector3 _view;
    private Vector2? _rested;
    private bool _touched;
    private Rect2? _clicked; // who has pressed a picture has done what its card is about, and looks at the battle behind it: it goes until the mouse has been elsewhere
    private int _stirred = 3;
    private bool _wasHidden;

    // Buttons and panels take a click before the battlefield gets it.
    public override void _Input(InputEvent input)
    {
        if (input is InputEventKey { Echo: false } or InputEventMouseButton or InputEventJoypadButton) _stirred = 3; // now, and when the match has taken it over
        if (!IsVisibleInTree() || Battle.Paused || Battle.HudHidden || Battle.Now.Winner >= 0 || input is not InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.Left or MouseButton.Right or MouseButton.WheelUp or MouseButton.WheelDown } press) return;
        for (int n = _parts.Count - 1; n >= 0; n--)
        {
            if (!_parts[n].Covers(press.Position)) continue;
            if (press.ButtonIndex is MouseButton.WheelUp or MouseButton.WheelDown)
            {
                if (_parts[n].Wheel(press.ButtonIndex == MouseButton.WheelDown ? 1 : -1)) GetViewport().SetInputAsHandled();
                return;
            }
            if (_parts[n] is BuildMenu || Newcomer.IsEased(Battle.Match.Setup)) _clicked = _parts[n].TipAt(press.Position)?.Box ?? _clicked;
            _parts[n].Press(press);
            GetViewport().SetInputAsHandled();
            return;
        }
    }
}

/// <summary>One part of the battle screen. It covers the whole screen, so all parts share the same coordinates, and it lets the mouse through.</summary>
public abstract partial class HudPart(Hud hud) : Control
{
    protected Hud Hud => hud;
    protected Battle Battle => hud.Battle;
    protected Map Map => hud.Battle.Map;
    protected double Clock => hud.Clock;

    public override void _Ready()
    {
        MouseFilter = MouseFilterEnum.Ignore;
        TextureFilter = TextureFilterEnum.LinearWithMipmaps;
        SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
    }

    /// <summary>
    /// For how many seconds its picture may stay as it is. What lies over units has to move with them and is painted for every picture of the screen.
    /// A panel only shows what a tick of the match brings, so it need not be painted more often; it answers the mouse and the keys at once all the same.
    /// </summary>
    protected virtual double Rests => 0;
    private double _next = -1;
    private bool _pointed;

    public override void _Process(double delta)
    {
        using Spent.Block _ = Spent.Of(Spent.Part.Panels);
        using Spent.Panel longest = Spent.OfPanel(this);
        bool points = Covers(hud.Mouse), moves = (points || _pointed) && (hud.MouseMoves || points != _pointed);
        if (Rests > 0 && Clock < _next && !hud.Stirs && !moves && !Language.Watches) return; // the test of the languages reads what is painted
        _pointed = points;
        // After a key all panels are painted together. The next time they take turns again, so that no picture has to paint all of them.
        _next = Clock + Rests * (hud.Stirs ? 0.4 + 0.6 * (GetIndex() * 0.618 % 1) : 1);
        QueueRedraw();
    }

    /// <summary>The letters of the shortcuts: none at rest, all of a panel while the mouse is on it, and all there are while Alt is held. With a controller in the hand there are none.</summary>
    protected bool ShowsKeys => Look.AllKeys || !Pad.InUse && (_pointed || Input.IsKeyPressed(Key.Alt));
    /// <summary>How bright the letter of a key is: the one under the mouse most of all.</summary>
    protected float KeyLight(Rect2 key) => Look.AllKeys || Input.IsKeyPressed(Key.Alt) || Hovers(key) ? 1 : 0.8f;
    protected Color KeyInk(Rect2 key) => KeyLight(key) == 1 ? Look.Ink : new Color(Look.Quiet, KeyLight(key));

    public override void _Draw()
    {
        using Spent.Block _ = Spent.Of(Spent.Part.Panels);
        using Spent.Panel longest = Spent.OfPanel(this);
        if (Battle.IsQueuedForDeletion()) return; // the next match may have other teams already
        Look.Fresh(); // a tile of a page in Arabic may have been the last
        _areas.Clear();
        _buttons.Clear();
        hud.Sight.Refresh(Battle.Camera);
        if (!Battle.HudHidden && !(Battle.OnlyWatches && this is BuildMenu or ResourcePanel or PowerBar or BoonBar)) Paint(Battle.Now);
        Look.Straight(this);
    }

    // The places of panels and buttons are noted while they are drawn, so what is seen is what can be clicked.
    private readonly List<Rect2> _areas = [];
    private readonly List<(Rect2 Box, Action<InputEventMouseButton> Click, Tip? Tip)> _buttons = [];

    /// <summary>Whether a point lies on a panel of this part, so that the battlefield behind it gets no click.</summary>
    public bool Covers(Vector2 point) { foreach (Rect2 area in _areas) if (area.HasPoint(point)) return true; return false; }

    /// <summary>The smallest panel or button around a place, for the self-test.</summary>
    public Rect2? AreaAt(Vector2 point) => _areas.Where(a => a.HasPoint(point)).OrderBy(a => a.Area).Select(a => (Rect2?)a).FirstOrDefault();

    public bool Touches(Rect2 box) { foreach (Rect2 area in _areas) if (area.Intersects(box)) return true; return false; }

    /// <summary>A panel: clicks on it never reach the battlefield.</summary>
    protected void Area(Rect2 box) => _areas.Add(Look.Seen(box));

    /// <summary>A part of the screen that can be clicked. The last one drawn is on top.</summary>
    protected void Button(Rect2 box, Action<InputEventMouseButton> click, Tip? tip = null) { box = Look.Seen(box); _areas.Add(box); _buttons.Add((box, click, tip)); }

    /// <summary>The button under a point and what it has to say.</summary>
    public (Rect2 Panel, Rect2 Box, Tip Tip)? TipAt(Vector2 point)
    {
        for (int n = _buttons.Count - 1; n >= 0; n--)
            if (_buttons[n].Box.HasPoint(point)) return _buttons[n].Tip is { } tip ? (_areas.First(a => a.HasPoint(point)), _buttons[n].Box, tip) : null;
        return null;
    }

    protected bool Hovers(Rect2 box) => !Battle.Paused && Look.Seen(box).HasPoint(hud.Mouse);

    public void Press(InputEventMouseButton press)
    {
        for (int n = _buttons.Count - 1; n >= 0; n--)
            if (_buttons[n].Box.HasPoint(press.Position)) { _buttons[n].Click(press); return; }
    }

    /// <summary>The size at which a text fits into a place that was measured for the English one. English stays as it is.</summary>
    protected static int Shrunk(string text, int size, float room, Font? font = null)
    {
        const int least = 10;
        if (!Language.IsEnglish) while (size > least && Look.Wide(text, size, font) > room) size--;
        return size;
    }

    /// <summary>The wheel over it. Whether it did something, or the view may come closer.</summary>
    public virtual bool Wheel(int way) => false;

    /// <summary>Steel that hangs from the upper edge, for the clock and the signs beside it.</summary>
    protected void Hang(Rect2 box, float cut = 14) => Slab.Paint(this, [new(box.Position.X, -8), new(box.End.X, -8), new(box.End.X, box.End.Y - cut), new(box.End.X - cut, box.End.Y), new(box.Position.X + cut, box.End.Y), new(box.Position.X, box.End.Y - cut)]);

    /// <summary>How much of the screen the panels cover, from 0 to 1, for the self-test.</summary>
    public static float Covered(IEnumerable<HudPart> parts, Vector2 screen)
    {
        const int step = 4;
        int wide = (int)screen.X / step, high = (int)screen.Y / step, count = 0;
        Rect2[] all = [.. parts.Where(p => p.IsVisibleInTree()).SelectMany(p => p._areas)];
        for (int y = 0; y < high; y++) for (int x = 0; x < wide; x++) if (all.Any(a => a.HasPoint(new Vector2(x + 0.5f, y + 0.5f) * step))) count++;
        return count / (float)(wide * high);
    }

    protected abstract void Paint(Snapshot now);
}
