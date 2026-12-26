using Godot;
using static TidebreakWars.Game.Look;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

/// <summary>News in the middle of the screen.</summary>
public sealed partial class Messages(Hud hud) : HudPart(hud)
{
    private readonly List<(string Text, Color Colour, double Until, int Side)> _messages = [];

    /// <param name="side">The team whose sign stands in front, or -1.</param>
    public void Add(string text, Color colour, int side = -1)
    {
        _messages.Add((text, colour, Clock + 5, side));
        if (_messages.Count > 3) _messages.RemoveAt(0);
    }

    public override void _Process(double delta)
    {
        _messages.RemoveAll(m => m.Until < Clock);
        base._Process(delta);
    }

    /// <summary>Where the first message begins on the screen, or nothing when there is none. For the self-test.</summary>
    public float? Top { get; private set; }

    protected override void Paint(Snapshot now)
    {
        // Below the tide clock and all countdowns, never over them.
        float y = Hud.Part<PowerPanel>().Bottom + 34;
        Top = null;
        foreach ((string text, Color colour, double until, int side) in _messages) Say(text, 21, colour, (float)Math.Clamp((until - Clock) / 0.8, 0, 1), side);
        if (Battle.Watching) Say("You are watching. Esc: menu", 19, Quiet, 1);
        if (Battle.Planning) Say($"PLANNING   {Keys.Name(Act.Planning)}: start all orders", 21, Gold, 1);
        if (Battle.Frozen) Say($"THE MATCH STANDS STILL   {Keys.Name(Act.Freeze)}: go on", 21, Gold, 1);
        if (Battle.ShowTide && Battle.Tides.Still) Say("The sea stands still in this match: nothing floods and nothing dries", 19, Ink, 1);
        else if (Battle.ShowTide) Say("Blue stripes: dry now, under water at Flood.   Sand stripes: water now, dry at Ebb", 19, Ink, 1);

        void Say(string text, int size, Color colour, float strength, int side = -1)
        {
            float wide = Wide(text, size, Strong) + 36 + (side >= 0 ? 30 : 0);
            var box = new Rect2(Size.X / 2 - wide / 2, y - size - 3, wide, size + 14);
            Top ??= box.Position.Y;
            Part(this, box, new Color(Dark, 0.84f * strength));
            DrawRect(new Rect2(box.Position.X, box.Position.Y, 3, box.Size.Y), new Color(colour, strength));
            if (side >= 0) Sides.Draw(this, new Vector2(box.Position.X + 24, box.GetCenter().Y), 9, side, strength);
            Plain(this, new Vector2(Size.X / 2 + (side >= 0 ? 12 : 0), y), text, size, new Color(colour, strength), HorizontalAlignment.Center, Strong);
            y += size + 19;
        }
    }
}
