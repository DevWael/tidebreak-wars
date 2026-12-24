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

    public Hud(Battle battle)
    {
        Battle = battle;
        MouseFilter = MouseFilterEnum.Ignore;
        // The later ones lie on top.
        AddChild(new UnitBars(this));
        AddChild(new VentLabels(this));
        AddChild(new TideClock(this));
        AddChild(new ScorePanel(this));
        AddChild(_minimap = new Minimap(this));
        AddChild(new SelectionPanel(this));
        var messages = new Messages(this);
        AddChild(messages);
        AddChild(new PointerAdvice(this));
        battle.Announced += messages.Add;
    }

    public override void _Ready() => SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);

    public override void _Process(double delta) => Clock += delta;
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

    public override void _Draw() { if (!Battle.HudHidden) Paint(Battle.Now); }

    protected abstract void Paint(Snapshot now);
}
