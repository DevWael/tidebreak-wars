using Godot;
using TidebreakWars.Film;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

/// <summary>
/// The line below the living map: how strong each side was over the whole match. Between the own line and that of the strongest enemy lies the
/// colour of whoever had more. It is a slider, so mouse, keys and controller can all hold a moment and pull it. See docs/story.md.
/// </summary>
public sealed partial class StoryStrip : HSlider
{
    private const float Foot = 26, Sign = 18;
    private readonly Saga _saga;
    private readonly int _own;
    private readonly float[][] _lines;       // of each side, from 0 to 1, for each second
    private bool _pulls;
    private readonly List<(Vector2 Place, Turn Turn)> _signs = [];

    /// <summary>The player holds a moment: a tick.</summary>
    public event Action<double>? Held;
    /// <summary>A part of the match that is shown brighter, in ticks, while a lesson is under the mouse.</summary>
    public (int From, int Until)? Lit { get; set; }
    /// <summary>For the self-test: where the signs are, on the screen.</summary>
    public IReadOnlyList<(Vector2 Place, Turn Turn)> Signs => [.. _signs.Select(s => (GlobalPosition + s.Place, s.Turn))];

    public StoryStrip(Saga saga, int own)
    {
        (_saga, _own) = (saga, own);
        (MinValue, MaxValue, Step, FocusMode, Scrollable) = (0, Math.Max(1, saga.Ticks), 1, FocusModeEnum.None, false);
        foreach (string box in (ReadOnlySpan<string>)["slider", "grabber_area", "grabber_area_highlight"]) AddThemeStyleboxOverride(box, new StyleBoxEmpty()); // no text
        using Image nothing = Image.CreateEmpty(1, 1, false, Image.Format.Rgba8);
        ImageTexture none = Handed.Texture(nothing);
        foreach (string icon in (ReadOnlySpan<string>)["grabber", "grabber_highlight", "grabber_disabled"]) AddThemeIconOverride(icon, none); // no text
        // A moving mean, so that it is one calm line and not a comb.
        int sides = saga.Strength.Length == 0 ? 0 : saga.Strength[0].Length, count = saga.Strength.Length, near = Math.Max(2, count / 160);
        var lines = new float[sides][];
        for (int s = 0; s < sides; s++)
        {
            lines[s] = new float[count];
            for (int n = 0; n < count; n++)
            {
                double sum = 0;
                int of = 0;
                for (int m = Math.Max(0, n - near); m <= Math.Min(count - 1, n + near); m++, of++) sum += saga.Strength[m][s];
                lines[s][n] = (float)(sum / of);
            }
        }
        float most = Math.Max(1, lines.Length == 0 ? 1 : lines.Max(l => l.Length == 0 ? 0 : l.Max()));
        foreach (float[] line in lines) for (int n = 0; n < line.Length; n++) line[n] /= most;
        _lines = lines;
        ValueChanged += tick => Held?.Invoke(tick); // keys and the controller
    }

    /// <summary>The story goes on by itself.</summary>
    public void Follow(double tick) => SetValueNoSignal(tick);

    private float PartAt(float x) { float part = Math.Clamp((x - Edge) / Math.Max(1, Size.X - 2 * Edge), 0, 1); return Language.Rtl ? 1 - part : part; }
    private const float Edge = 4;

    public override void _GuiInput(InputEvent input)
    {
        switch (input)
        {
            case InputEventMouseButton { ButtonIndex: MouseButton.Left } when Pad.InUse: break; // the cross stands in the middle of it, and the moment that is held should not jump there
            case InputEventMouseButton { ButtonIndex: MouseButton.Left, Pressed: true } press:
                _pulls = true;
                Hold(_signs.Where(s => s.Place.DistanceTo(press.Position) < Sign + 6).Select(s => (double?)s.Turn.Tick).FirstOrDefault() ?? PartAt(press.Position.X) * MaxValue);
                break;
            case InputEventMouseButton { ButtonIndex: MouseButton.Left, Pressed: false }: _pulls = false; break;
            case InputEventMouseMotion motion when _pulls: Hold(PartAt(motion.Position.X) * MaxValue); break;
            default: return;
        }
        AcceptEvent();

        void Hold(double tick) { SetValueNoSignal(tick); Held?.Invoke(tick); }
    }

    public override void _Process(double delta) => QueueRedraw();

    public override void _Draw()
    {
        _signs.Clear();
        Look.Turn(this); // from right to left the match begins at the right, as in a replay
        var box = new Rect2(Edge, 4, Size.X - 2 * Edge, Size.Y - Foot - 4);
        DrawRect(box, new Color(0.02f, 0.05f, 0.075f, 0.86f));
        float now = (float)(Value / MaxValue);
        int count = _lines.Length == 0 ? 0 : _lines[0].Length, points = Math.Clamp((int)(box.Size.X / 4), 2, 500);
        if (count > 1)
        {
            float X(int p) => box.Position.X + box.Size.X * p / points;
            float Y(int side, int p) => box.End.Y - (box.Size.Y - 12) * At(_lines[side], p / (float)points);
            int ends = _saga.Signs.Where(t => t.Kind == TurnKind.Out && t.Side == _own).Select(t => t.Tick).FirstOrDefault(int.MaxValue); // after that there is nothing to compare
            // Whoever has more than the others is the colour between them.
            for (int p = 0; p < points; p++)
            {
                int foe = Foe(p);
                if (foe < 0 || p * (float)_saga.Ticks / points >= ends) continue;
                Color colour = Sides.Colour(At(_lines[_own], (p + 0.5f) / points) >= At(_lines[foe], (p + 0.5f) / points) ? _own : foe);
                float seen = p / (float)points <= now ? 0.62f : 0.22f;
                Quad(X(p), Y(_own, p), Y(foe, p), X(p + 1), Y(_own, p + 1), Y(foe, p + 1), new Color(colour, seen));
                Quad(X(p), box.End.Y, Math.Max(Y(_own, p), Y(foe, p)), X(p + 1), box.End.Y, Math.Max(Y(_own, p + 1), Y(foe, p + 1)), new Color(0.55f, 0.72f, 0.82f, 0.45f * seen * 0.35f));
            }
            for (int side = 0; side < _lines.Length; side++)
            {
                var line = new Vector2[points + 1];
                for (int p = 0; p <= points; p++) line[p] = new Vector2(X(p), Y(side, p));
                DrawPolyline(line, new Color(Menu.Dark, 0.8f), 6, true);
                DrawPolyline(line, Sides.Colour(side).Lightened(0.25f), side == _own ? 3.4f : 2.4f, true);
            }
        }
        foreach (Lesson idle in _saga.Lessons.Where(l => l.Kind == LessonKind.Money))
        {
            // Money that lay there: gold on the ground.
            float from = box.Position.X + box.Size.X * idle.From / _saga.Ticks, until = box.Position.X + box.Size.X * Math.Min(1, idle.Until / (float)_saga.Ticks);
            DrawRect(new Rect2(from, box.End.Y - 7, until - from, 7), new Color(Menu.Gold, 0.95f));
        }
        if (Lit is { } lit)
        {
            float from = box.Position.X + box.Size.X * lit.From / _saga.Ticks, until = box.Position.X + box.Size.X * Math.Min(1, lit.Until / (float)_saga.Ticks);
            DrawRect(new Rect2(from, box.Position.Y, until - from, box.Size.Y), new Color(1, 1, 1, 0.13f));
        }
        DrawRect(box, new Color(0.55f, 0.75f, 0.84f, 0.35f), false, 1);
        float at = box.Position.X + box.Size.X * now;
        DrawRect(new Rect2(at - 3, box.Position.Y - 4, 6, box.Size.Y + 8), new Color(0, 0, 0, 0.6f));
        DrawRect(new Rect2(at - 1.5f, box.Position.Y - 4, 3, box.Size.Y + 8), Colors.White);
        Vector2 mouse = GetLocalMousePosition();
        foreach (Turn turn in _saga.Signs)
        {
            bool turned = _saga.Turned is { } point && point.Tick == turn.Tick;
            float x = Math.Clamp(box.Position.X + box.Size.X * turn.Tick / _saga.Ticks, Sign + 4, Size.X - Sign - 4), size = turned ? Sign + 3 : Sign - 3;
            var place = new Vector2(x, box.Position.Y + Sign + 8);
            Vector2 real = Language.Rtl ? new Vector2(Size.X - x, place.Y) : place;
            _signs.Add((real, turn));
            bool hot = real.DistanceTo(mouse) < size + 6;
            Color colour = turned || turn.Kind == TurnKind.End ? Menu.Gold : turn.Side >= 0 ? Sides.Colour(turn.Side) : Menu.Ink;
            if (turned) DrawRect(new Rect2(x - 1, place.Y, 2, box.End.Y - place.Y), new Color(Menu.Gold, 0.8f));
            DrawCircle(place, size + 3, new Color(0, 0, 0, 0.6f), true, -1, true);
            DrawCircle(place, size, turned ? Menu.Gold : hot ? Menu.Dark.Lerp(Menu.Ink, 0.25f) : Menu.Dark, true, -1, true);
            DrawArc(place, size, 0, Mathf.Tau, 40, turned ? Colors.White : colour, 2.4f, true);
            Look.Icon(this, StoryLine.SignOf(turn.Kind), place, size * 1.25f, turned ? Menu.Dark : Menu.Ink);
            Look.Plain(this, new Vector2(Math.Clamp(x, 26, Size.X - 26), Size.Y - 5), Look.Minutes(turn.Tick), 18, turned ? Menu.Gold : new Color("d3e2ea"), HorizontalAlignment.Center, Look.Strong);
        }

        int Foe(int p) { int best = -1; for (int s = 0; s < _lines.Length; s++) if (s != _own && (best < 0 || At(_lines[s], p / (float)points) > At(_lines[best], p / (float)points))) best = s; return best; }
        void Quad(float x, float a, float b, float x2, float a2, float b2, Color colour) => DrawPrimitive([new(x, a), new(x, b), new(x2, b2), new(x2, a2)], [colour, colour, colour, colour], []);
    }

    private static float At(float[] line, float part)
    {
        float at = Math.Clamp(part, 0, 1) * (line.Length - 1);
        int n = Math.Min(line.Length - 2, (int)at);
        return Mathf.Lerp(line[n], line[n + 1], at - n);
    }
}
