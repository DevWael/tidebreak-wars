using Godot;
using static TidebreakWars.Game.Look;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

/// <summary>News in the middle of the screen.</summary>
public sealed partial class Messages(Hud hud) : HudPart(hud)
{
    private readonly List<(string Text, Color Colour, double Until)> _messages = [];

    public void Add(string text, Color colour)
    {
        _messages.Add((text, colour, Clock + 5));
        if (_messages.Count > 3) _messages.RemoveAt(0);
    }

    public override void _Process(double delta)
    {
        _messages.RemoveAll(m => m.Until < Clock);
        base._Process(delta);
    }

    protected override void Paint(Snapshot now)
    {
        for (int m = 0; m < _messages.Count; m++)
        {
            float fade = (float)Math.Clamp((_messages[m].Until - Clock) / 0.8, 0, 1);
            Text(this, new Vector2(Size.X / 2, 146 + m * 34), _messages[m].Text, 26, new Color(_messages[m].Colour, fade), HorizontalAlignment.Center);
        }
        if (Battle.Planning) Text(this, new Vector2(Size.X / 2, 292), $"PLANNING MODE   {Keys.Name(Act.Planning)}: start all orders", 22, Gold, HorizontalAlignment.Center);
        if (Battle.ShowTide) Text(this, new Vector2(Size.X / 2, 260), "Blue stripes: dry now, under water at Flood.   Sand stripes: water now, dry at Ebb.", 20, Ink, HorizontalAlignment.Center);
    }
}
