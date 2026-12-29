using Godot;
using TidebreakWars.Record;

namespace TidebreakWars.Game;

/// <summary>The score between the player and a rival, as a corner of his picture.</summary>
public static class RivalScore
{
    public const float Wide = 112, High = 104;
    public static readonly Color Yours = new("7cc9ff"), Theirs = new("ff6a50");

    /// <summary>As it is drawn, for the self-test.</summary>
    public static string Of(Rivalry rivalry) => rivalry.Standing == Standing.Unmet ? "" : $"{rivalry.Won} : {rivalry.Lost}"; // no text

    /// <param name="corner">The upper right corner of the picture.</param>
    /// <param name="part">How large: 1 for a picture of 414 units.</param>
    /// <param name="near">From 0 to 1: under the mouse come the highest level that was beaten, and the day.</param>
    public static void Draw(CanvasItem on, Vector2 corner, float part, Rivalry rivalry, float near = 0)
    {
        if (rivalry.Standing == Standing.Unmet) return;
        int Big(float size) => Math.Max(1, (int)MathF.Round(size * part));
        float right = corner.X, top = corner.Y, plate = Wide * part, tall = Mathf.Lerp(66, High, near) * part;
        bool ahead = rivalry.Standing == Standing.Ahead, behind = rivalry.Standing == Standing.Behind;
        Color low = new(0.008f, 0.028f, 0.045f, 0.90f), back = ahead ? new(0.03f, 0.19f, 0.34f, 0.94f) : behind ? new(0.36f, 0.06f, 0.05f, 0.94f) : low;
        on.DrawPolygon([new(right - plate, top), new(right, top), new(right, top + tall), new(right - plate + 18 * part, top + tall)], [back, back, low, low]);
        // Dark bars as on everything of an enemy: so red and blue are not the only sign.
        for (int n = 0; behind && n < 5; n++)
        {
            float x = right - plate + (n * 23 + 5) * part, foot = top + 56 * part;
            on.DrawColoredPolygon([new(Math.Min(right, x + 9 * part), top), new(Math.Min(right, x + 18 * part), top), new(Math.Min(right, x + 19 * part), foot), new(Math.Min(right, x + 10 * part), foot)], new Color(0, 0, 0, 0.30f));
        }
        // Yours stands first. Who leads has the large number.
        float middle = right - 48 * part, line = top + 50 * part;
        Look.Plain(on, new Vector2(middle, line - 4 * part), ":", Big(38), Menu.Quiet, HorizontalAlignment.Center, Look.Title); // no text
        Number(rivalry.Won, middle - 9 * part, HorizontalAlignment.Right, Yours, ahead, behind);
        Number(rivalry.Lost, middle + 9 * part, HorizontalAlignment.Left, Theirs, behind, ahead);
        void Number(int count, float x, HorizontalAlignment side, Color colour, bool leads, bool follows) =>
            Look.Plain(on, new Vector2(x, line), $"{count}", Big(count > 9 ? 36 : leads ? 56 : follows ? 38 : 42), follows ? new Color(colour, 0.85f) : colour, side, Look.Title);
        if (near < 0.9f) return;
        // The highest level at which the player has won.
        int best = rivalry.Best is { } level ? (int)level + 1 : 0;
        for (int n = 0; n < 4; n++) Look.Icon(on, "best", new Vector2(right - (80 - n * 21) * part, top + 68 * part), 19 * part, n < best ? Menu.Gold : new Color(1, 1, 1, 0.20f)); // no text
        Look.Plain(on, new Vector2(right - 49 * part, top + 94 * part), Records.ShortestDay(rivalry.Last!.Match.Ended), Big(16), Menu.Quiet, HorizontalAlignment.Center, Look.Strong);
    }
}

/// <summary>The one word that has to be seen first.</summary>
public sealed partial class RevengeStamp : Control
{
    private readonly string _text = T("Revenge!").Caps();
    private const int Letters = 33;
    public override void _Ready()
    {
        MouseFilter = MouseFilterEnum.Ignore;
        Size = new Vector2(Look.Wide(_text, Letters, Look.Title) + 34, 46);
        PivotOffset = Size / 2;
    }
    public void Place(Vector2 card, float part)
    {
        Scale = Vector2.One * part * (1 + 0.03f * Mathf.Sin(Time.GetTicksMsec() / 250f));
        float middle = -10 * part + Size.X * part / 2;
        Position = new Vector2(Language.Rtl ? card.X - middle : middle, 22 * part) - PivotOffset;
        RotationDegrees = Language.Rtl ? 5 : -5;
    }
    public override void _Draw()
    {
        float w = Size.X, h = Size.Y;
        DrawColoredPolygon([new(4, 6), new(w + 6, 6), new(w - 5, h + 6), new(-7, h + 6)], new Color(0, 0, 0, 0.45f));
        Color top = new("ff9d2e"), low = new("d8290f");
        DrawPolygon([new(9, 0), new(w + 2, 0), new(w - 9, h), new(-2, h)], [top, top, low, low]);
        DrawPolyline([new(9, 0), new(w + 2, 0), new(w - 9, h), new(-2, h), new(9, 0)], new Color("ffe6b0"), 2, true);
        Look.Plain(this, new Vector2(w / 2 + 2, h - 10), _text, Letters, new Color("3a0a02", 0.75f), HorizontalAlignment.Center, Look.Title);
        Look.Plain(this, new Vector2(w / 2, h - 12), _text, Letters, Colors.White, HorizontalAlignment.Center, Look.Title);
    }
}

/// <summary>What somebody says, written while he speaks, with the tail at his mouth.</summary>
public sealed partial class SpeechBubble : Control
{
    private readonly Label _words = new() { AutowrapMode = TextServer.AutowrapMode.WordSmart, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center, MouseFilter = MouseFilterEnum.Ignore, Name = "Says" }; // no text
    private float _seen, _written, _part = 1;
    private Vector2 _tail;
    private bool _beside;

    public string Text => _words.Text;

    public override void _Ready()
    {
        MouseFilter = MouseFilterEnum.Ignore;
        Visible = false;
        _words.AddThemeColorOverride("font_color", new Color("0b1e2a")); // no text
        _words.AddThemeFontOverride("font", Look.Strong); // no text
        _words.AddThemeConstantOverride("line_spacing", 0); // no text
        AddChild(_words);
    }

    public void Say(string text) => (_words.Text, _written, _seen) = (text, 0, 0);

    /// <summary>On the chest of a picture.</summary>
    /// <param name="foot">How much of the picture below stays free.</param>
    public void Below(Nation nation, Vector2 picture, float part, float foot, bool on)
    {
        if (!Follow(on, part, 26, picture.X - 18 * part, picture.X * 0.72f)) return;
        Position = new Vector2((picture.X - Size.X) / 2, picture.Y - foot - Size.Y);
        (_beside, _tail) = (false, new Vector2((FaceMap.Of(nation.Id)?.Eyes.X ?? 0.5f) * picture.X - Position.X, -20 * part));
        PivotOffset = new Vector2(_tail.X, 0);
    }

    /// <summary>Beside a picture, on the side where the page is free.</summary>
    /// <param name="mouth">Where the tail points to.</param>
    public void Beside(Vector2 mouth, float edge, float room, bool on)
    {
        if (!Follow(on, 1, 34, room - 60, 160)) return;
        bool left = mouth.X > edge; // the bubble is left of the picture
        Position = new Vector2(left ? edge - 26 - Size.X : edge + 26, mouth.Y - Size.Y * 0.62f);
        (_beside, _tail) = (true, new Vector2(left ? Size.X + 40 : -40, Size.Y * 0.62f + 6));
        PivotOffset = new Vector2(left ? Size.X : 0, _tail.Y);
    }

    private bool Follow(bool on, float part, float letters, float room, float least)
    {
        float delta = (float)GetProcessDeltaTime();
        _seen = Mathf.MoveToward(_seen, on ? 1 : 0, delta * 7);
        _written = Math.Min(1, _written + delta * 2.6f);
        Visible = _seen > 0 && _words.Text != "";
        if (!Visible) return false;
        _part = part;
        int size = (int)MathF.Round(letters * part);
        // As narrow as it can be without one more line: so no word stands alone in the last one.
        float Tall(float wide) => Look.Strong.GetMultilineStringSize(_words.Text, HorizontalAlignment.Center, wide, size).Y;
        float text = Tall(room), inside = room;
        while (inside > 90 * part && Tall(inside - 6 * part) <= text) inside -= 6 * part;
        inside += 4 * part;
        float wide = Math.Max(inside + 34 * part, least), high = text + 22 * part;
        _words.AddThemeFontSizeOverride("font_size", size); // no text
        _words.VisibleRatio = _written;
        Size = new Vector2(wide, high);
        (_words.Position, _words.Size) = (new Vector2((wide - inside) / 2, 9 * part), new Vector2(inside, text + 2));
        Scale = Vector2.One * (0.7f + 0.3f * Mathf.Sin(_seen * Mathf.Pi / 2));
        Modulate = new Color(1, 1, 1, _seen);
        QueueRedraw();
        return true;
    }

    public override void _Draw()
    {
        float p = _part, w = Size.X, h = Size.Y, c = 11 * p, y = Math.Clamp(_tail.Y - 10, c + 12, h - c - 12);
        Vector2[] shape = !_beside ? [new(c, 0), new(_tail.X - 13 * p, 0), new(_tail.X + 2 * p, _tail.Y), new(_tail.X + 13 * p, 0), new(w - c, 0), new(w, c), new(w, h - c), new(w - c, h), new(c, h), new(0, h - c), new(0, c)]
            : _tail.X > 0 ? [new(c, 0), new(w - c, 0), new(w, c), new(w, y - 13), _tail, new(w, y + 13), new(w, h - c), new(w - c, h), new(c, h), new(0, h - c), new(0, c)]
            : [new(c, 0), new(w - c, 0), new(w, c), new(w, h - c), new(w - c, h), new(c, h), new(0, h - c), new(0, y + 13), _tail, new(0, y - 13), new(0, c)];
        DrawColoredPolygon([.. shape.Select(s => s + new Vector2(3, 5) * p)], new Color(0, 0, 0, 0.40f));
        DrawColoredPolygon(shape, new Color("eef6fa"));
        DrawPolyline([.. shape, shape[0]], new Color("16394b"), 2.5f * p, true);
    }
}
