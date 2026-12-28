using Godot;
using TidebreakWars.Commanders;

namespace TidebreakWars.Game;

/// <summary>The commander of the enemy as large as a poster, with the name at its foot. It stands on the upper corner of the card it belongs to.</summary>
public sealed partial class CommanderPoster(Nation nation, Commander commander, Color colour) : Control
{
    private const float Ratio = 0.8f, Most = 460, Gap = 14, Plate = 74;
    private float _seen;

    /// <summary>The name as it was drawn, for the self-test.</summary>
    public string Shown { get; private set; } = "";

    /// <summary>The words above the name as they were drawn, for the self-test.</summary>
    public string Titled { get; private set; } = "";

    /// <summary>What stands above the name. Many languages have a word of their own for a woman.</summary>
    public static string Title(Commander commander) => commander.Woman ? T("Enemy commander", "woman") : T("Enemy commander");

    public override void _Ready() => (MouseFilter, TextureFilter, TopLevel) = (MouseFilterEnum.Ignore, TextureFilterEnum.LinearWithMipmaps, true);

    public override void _Process(double delta)
    {
        _seen = Math.Min(1, _seen + (float)delta * 3);
        Rect2 card = GetParent<Control>().GetGlobalRect();
        float high = Math.Min(Most, card.Position.Y - Gap - 24), wide = high * Ratio;
        Visible = high > 120;
        Size = new Vector2(wide, high);
        GlobalPosition = new Vector2(Language.Rtl ? card.Position.X : card.End.X - wide, card.Position.Y - Gap - high);
        QueueRedraw();
    }

    public override void _Draw()
    {
        var box = new Rect2(Vector2.Zero, Size);
        DrawRect(box.Grow(5), new Color(0.02f, 0.05f, 0.08f, 0.75f * _seen));
        CommanderFace.Draw(this, nation, box, _seen);
        // The name on a dark foot.
        float top = box.End.Y - Plate * 1.6f;
        Color none = new(0.02f, 0.05f, 0.08f, 0), dark = new(0.02f, 0.05f, 0.08f, 0.92f * _seen);
        DrawPolygon([new(2, top), new(Size.X - 2, top), new(Size.X - 2, top + Plate * 0.7f), new(2, top + Plate * 0.7f)], [none, none, dark, dark]);
        DrawRect(new Rect2(2, top + Plate * 0.7f, Size.X - 4, box.End.Y - 2 - top - Plate * 0.7f), dark);
        DrawRect(new Rect2(2, box.End.Y - 6, Size.X - 4, 4), new Color(colour, _seen));
        string name = T(commander.Name), title = Title(commander).Caps();
        Look.Plain(this, new Vector2(Size.X / 2, box.End.Y - 52), title, Menu.Letters(title, 18, Size.X - 24, Look.Title), new Color(colour, _seen), HorizontalAlignment.Center, Look.Title);
        Look.Plain(this, new Vector2(Size.X / 2, box.End.Y - 19), name.Caps(), Menu.Letters(name.Caps(), 31, Size.X - 24, Look.Title), new Color(Look.Ink, _seen), HorizontalAlignment.Center, Look.Title);
        (Shown, Titled) = (name, title);
    }
}
