using Godot;

namespace TidebreakWars.Game;

/// <summary>What a controller shows over everything else: the pointer, the ring around what is chosen, the circle that grows, and a wheel.</summary>
public sealed partial class PadView(PadHand hand) : Control
{
    private static readonly Dictionary<(Cursors.Shape, bool, int), ImageTexture> _pointers = [];
    private double _clock, _delta;

    public override void _Ready()
    {
        (MouseFilter, TextureFilter) = (MouseFilterEnum.Ignore, TextureFilterEnum.LinearWithMipmaps);
        SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
    }

    public override void _Process(double delta)
    {
        _clock += delta;
        _delta = delta;
        QueueRedraw();
    }

    public override void _Draw()
    {
        if (hand.Rests) return;
        if (hand.Wheel is { } wheel) { wheel.Paint(this, Size, _delta); return; }
        if (hand.Ring is { } ring)
        {
            float beat = 0.5f + 0.5f * Mathf.Sin((float)_clock * 4);
            DrawRect(ring.Grow(5), new Color(0, 0, 0, 0.55f), false, 7);
            DrawRect(ring.Grow(5), Menu.Gold.Lightened(0.35f * beat), false, 3.5f);
        }
        if (hand.Circle is { } circle)
        {
            DrawCircle(circle.Middle, circle.Radius, new Color(Look.Good, 0.10f), true, -1, true);
            DrawArc(circle.Middle, circle.Radius, 0, Mathf.Tau, 96, Look.Good, 3, true);
        }
        if (!hand.ShowsPointer) return;
        // A little larger than the pointer of the mouse: a controller is held further from the screen.
        const float side = 44;
        int points = Math.Clamp((int)(side * GetViewport().GetScreenTransform().Scale.X) / 4 * 4, 24, 128);
        (Cursors.Shape, bool, int) wanted = (Cursors.Now, Cursors.Later, points);
        if (!_pointers.TryGetValue(wanted, out ImageTexture? picture)) picture = _pointers[wanted] = ImageTexture.CreateFromImage(Icons.Drawn(Cursors.Drawing(wanted.Item1, wanted.Item2), points));
        Vector2 at = hand.At - (Cursors.Now == Cursors.Shape.Arrow ? new Vector2(2.5f, 2) * side / 24 : Vector2.One * side / 2);
        DrawTextureRect(picture, new Rect2(at, side, side), false);
    }
}
