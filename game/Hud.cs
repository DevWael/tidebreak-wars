using Godot;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

/// <summary>Everything drawn on top of the battle. Each part of the screen is a <see cref="HudPart"/> in its own file.</summary>
public sealed partial class Hud : Control
{
    public readonly Battle Battle;
    /// <summary>Seconds since the battle started. It also runs while the match is paused.</summary>
    public double Clock { get; private set; }
    public Rect2 MapBox => _minimap.MapBox;

    private readonly Minimap _minimap;
    private readonly List<HudPart> _parts = [];
    public T Part<T>() where T : HudPart => _parts.OfType<T>().First();

    public Hud(Battle battle)
    {
        Battle = battle;
        MouseFilter = MouseFilterEnum.Ignore;
        // The later ones lie on top.
        var messages = new Messages(this);
        _minimap = new Minimap(this);
        foreach (HudPart part in (HudPart[])[new OrderLines(this), new UnitBars(this), new VentLabels(this), new TideClock(this), new ScorePanel(this), new AlertList(this), _minimap, new MatchControls(this), new SelectionPanel(this), new GroupBar(this), messages, new PointerAdvice(this)])
        {
            _parts.Add(part);
            AddChild(part);
        }
        battle.Announced += messages.Add;
    }

    public override void _Ready() => SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);

    public override void _Process(double delta)
    {
        Clock += delta;
        Vector2 mouse = GetViewport().GetMousePosition();
        Battle.PointerOnScreen = !Battle.HudHidden && _parts.Any(p => p.Covers(mouse));
    }

    // Buttons and panels take a click before the battlefield gets it.
    public override void _Input(InputEvent input)
    {
        if (Battle.Paused || Battle.HudHidden || Battle.Now.Winner >= 0 || input is not InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.Left or MouseButton.Right } press) return;
        for (int n = _parts.Count - 1; n >= 0; n--)
        {
            if (!_parts[n].Covers(press.Position)) continue;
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
    protected double Clock => hud.Clock;

    public override void _Ready()
    {
        MouseFilter = MouseFilterEnum.Ignore;
        SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
    }

    public override void _Process(double delta) => QueueRedraw();

    public override void _Draw()
    {
        _areas.Clear();
        _buttons.Clear();
        if (!Battle.HudHidden) Paint(Battle.Now);
    }

    // The places of panels and buttons are noted while they are drawn, so what is seen is what can be clicked.
    private readonly List<Rect2> _areas = [];
    private readonly List<(Rect2 Box, Action<InputEventMouseButton> Click)> _buttons = [];

    /// <summary>Whether a point lies on a panel of this part, so that the battlefield behind it gets no click.</summary>
    public bool Covers(Vector2 point) => _areas.Any(a => a.HasPoint(point));

    /// <summary>A panel: clicks on it never reach the battlefield.</summary>
    protected void Area(Rect2 box) => _areas.Add(box);

    /// <summary>A part of the screen that can be clicked. The last one drawn is on top.</summary>
    protected void Button(Rect2 box, Action<InputEventMouseButton> click) { _areas.Add(box); _buttons.Add((box, click)); }

    protected bool Hovers(Rect2 box) => !Battle.Paused && box.HasPoint(GetViewport().GetMousePosition());

    public void Press(InputEventMouseButton press)
    {
        for (int n = _buttons.Count - 1; n >= 0; n--)
            if (_buttons[n].Box.HasPoint(press.Position)) { _buttons[n].Click(press); return; }
    }

    protected abstract void Paint(Snapshot now);
}
