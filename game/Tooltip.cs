using Godot;
using static TidebreakWars.Game.Look;

namespace TidebreakWars.Game;

/// <summary>What a button says when the mouse rests on it.</summary>
/// <param name="Act">The key for it is shown at the right.</param>
public sealed record Tip(string Title, string Text, Act? Act = null);

/// <summary>A small panel next to the button under the mouse.</summary>
public sealed partial class Tooltip(Hud hud) : HudPart(hud)
{
    private const float Rest = 0.35f, Most = 380;

    /// <summary>The text shown now, for the self-test.</summary>
    public string Said { get; private set; } = "";

    protected override void Paint(Snapshot now)
    {
        Said = "";
        if (Hud.TipShown is not { } shown || Hud.TipAge < Rest) return;
        (string title, string text, Act? act) = shown.Tip;
        string key = act is { } a ? Keys.Name(a) : "";
        Said = $"{title} {key}";
        Vector2 body = text == "" ? Vector2.Zero : Letters.GetMultilineStringSize(text, HorizontalAlignment.Left, Most - 28, 17);
        float wide = Math.Max(Wide(title, 20, Strong) + (key == "" ? 0 : Wide(key, 16, Strong) + 40), body.X) + 28, high = 40 + (text == "" ? 0 : body.Y + 6);
        // Above the whole panel when it is low on the screen, below the button when it is high, and never over the edge.
        float y = shown.Box.Position.Y > Size.Y / 2 ? shown.Panel.Position.Y - high - 8 : shown.Box.End.Y + 8;
        var box = new Rect2(Mathf.Clamp(shown.Box.GetCenter().X - wide / 2, 8, Size.X - wide - 8), y, wide, high);
        // Beside the build menu, so that the other pictures stay in sight.
        if (shown.Panel.End.X > Size.X - 40 && shown.Panel.Size.Y > 300) box.Position = new Vector2(shown.Panel.Position.X - wide - 8, Mathf.Clamp(shown.Box.Position.Y, 8, Size.Y - high - 8));
        Part(this, box, new Color("081720"), new Color(Line, 0.9f));
        Plain(this, box.Position + new Vector2(14, 27), title, 20, Ink, font: Strong);
        if (key != "")
        {
            float room = Wide(key, 16, Strong) + 14;
            var cap = new Rect2(box.End.X - room - 10, box.Position.Y + 9, room, 23);
            Part(this, cap, new Color(1, 1, 1, 0.10f), new Color(Gold, 0.8f));
            Plain(this, new Vector2(cap.GetCenter().X, cap.Position.Y + 17), key, 16, Gold, HorizontalAlignment.Center, Strong);
        }
        if (text != "") DrawMultilineString(Letters, box.Position + new Vector2(14, 53), text, HorizontalAlignment.Left, Most - 28, 17, -1, new Color("c9dae2"));
    }
}
