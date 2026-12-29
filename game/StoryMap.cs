using Godot;
using TidebreakWars.Film;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

/// <summary>
/// The coast from above, on which a whole match runs by in twenty seconds. The sea and the armies are one shader (story_map.gdshader), what lies
/// on them is drawn: buildings, attacks, losses, big weapons. It only looks at the saga of the match and at one moment. See docs/story.md.
/// </summary>
public sealed partial class StoryMap : Control
{
    private const int Cells = 176;           // of the picture of the armies, along the longer side of the map
    private const float PlanStays = 1.6f;    // seconds of the story that a drawing is seen at least
    private const float Fades = 0.9f;        // seconds of the story in which a spark goes out

    private readonly Saga _saga;
    private readonly Landscape _land;
    private readonly ShaderMaterial _paint = new() { Shader = GD.Load<Shader>("res://story_map.gdshader") };
    private readonly ColorRect _sheet = new() { MouseFilter = MouseFilterEnum.Ignore };
    private readonly Over _over;
    private readonly int _wide, _high;       // of the picture of the armies
    private readonly float[][] _fields;      // for each side
    private readonly byte[] _bytes;
    private readonly ImageTexture?[] _armies = new ImageTexture?[2];
    private readonly SeaClock _sea;
    private double _clock;
    private readonly Vector2 _size;          // of the map in m

    private readonly float _strongest;       // what the strongest attack was worth

    /// <summary>What a match about vents only is about. With bases the extractors on them are seen as buildings.</summary>
    private Vent[] Vents => _saga.Places;

    /// <summary>The second of the story, 0 to 20.</summary>
    public double Seconds { get; set; }
    /// <summary>The tick of the match that is on the map.</summary>
    public double Tick => _saga.Clock.TickAt(Seconds);

    /// <summary>The second at which the match turned, or 0.</summary>
    public double Turned => _saga.Turned is { } point ? _saga.Clock.SecondsAt(point.Tick) : 0;

    public StoryMap(Saga saga, string map)
    {
        (_saga, _land, _sea) = (saga, Landscape.Of(map), saga.Sea);
        _size = new Vector2(_land.MapWide, _land.MapHigh);
        float fine = Cells / Math.Max(_size.X, _size.Y);
        (_wide, _high) = ((int)(_size.X * fine), (int)(_size.Y * fine));
        _fields = [.. Enumerable.Range(0, Math.Max(1, saga.Chart.Sides)).Select(_ => new float[_wide * _high])];
        _bytes = new byte[_wide * _high * 8];
        MiniGround mini = _land.Mini;
        using (Image ground = Image.CreateFromData(mini.Wide, mini.High, false, Image.Format.Rgb8, mini.Ground)) _paint.SetShaderParameter("ground", Handed.Texture(ground));
        _paint.SetShaderParameter("height", Heights(mini));
        _paint.SetShaderParameter("colours", Enumerable.Range(0, 8).Select(n => Hdr.Numbers(Sides.Colour(n))).ToArray());
        _paint.SetShaderParameter("many", _fields.Length > 4);
        _paint.SetShaderParameter("wide", _size.X);
        _over = new Over(this) { MouseFilter = MouseFilterEnum.Ignore };
        _strongest = Math.Max(8000, saga.Pushes.Select(p => p.Worth).DefaultIfEmpty(1).Max());
        ClipContents = true;
    }

    private static ImageTexture Heights(MiniGround mini)
    {
        var bytes = new byte[mini.Wide * mini.High * 2];
        for (int n = 0; n < mini.Height.Length; n++) BitConverter.TryWriteBytes(bytes.AsSpan(mini.Order[n] * 2), (Half)mini.Height[n]);
        using Image image = Image.CreateFromData(mini.Wide, mini.High, false, Image.Format.Rh, bytes);
        return Handed.Texture(image);
    }

    /// <summary>The map in its own proportions, in the middle of the room.</summary>
    public Rect2 Sheet
    {
        get
        {
            Vector2 size = _size * Math.Min(Size.X / _size.X, Size.Y / _size.Y);
            return new Rect2(((Size - size) / 2).Round(), size.Round());
        }
    }

    public override void _Ready()
    {
        _sheet.Material = _paint;
        AddChild(_sheet);
        AddChild(_over);
        _over.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        Paint();
    }

    public override void _Process(double delta)
    {
        _clock += delta;
        Paint();
    }

    internal void Paint()
    {
        Rect2 sheet = Sheet;
        (_sheet.Position, _sheet.Size) = (sheet.Position, sheet.Size);
        double tick = Tick;
        _paint.SetShaderParameter("level", _sea.Level((int)tick) / 1000f);
        _paint.SetShaderParameter("clock", (float)_clock);
        _paint.SetShaderParameter("far_shown", Mathf.SmoothStep(0, 0.7f, (float)Seconds));
        Gather(tick);
        _over.QueueRedraw();
    }

    // ---- The armies ----

    private void Gather(double tick)
    {
        foreach (float[] field in _fields) Array.Clear(field);
        (Chart.Mark[] before, Chart.Mark[] after, float part) = _saga.Chart.At(tick);
        Pour(before, 1 - part);
        if (part > 0) Pour(after, part);
        for (int page = 0; page * 4 < _fields.Length; page++)
        {
            Array.Clear(_bytes);
            for (int s = 0; s < 4 && page * 4 + s < _fields.Length; s++)
            {
                float[] field = _fields[page * 4 + s];
                for (int n = 0; n < field.Length; n++) if (field[n] > 0) BitConverter.TryWriteBytes(_bytes.AsSpan(n * 8 + s * 2), (Half)field[n]);
            }
            Image image = Image.CreateFromData(_wide, _high, false, Image.Format.Rgbah, _bytes);
            if (_armies[page] is { } old) { old.Update(image); image.Dispose(); }
            else
            {
                _paint.SetShaderParameter(page == 0 ? "armies" : "others", _armies[page] = Handed.Texture(image));
                image.Dispose();
            }
        }
    }

    // Each unit is a soft drop, and drops that touch become one body.
    private void Pour(Chart.Mark[] marks, float share)
    {
        float scale = Chart.Grain / 1000f * _wide / _size.X, larger = Math.Clamp(420 / Math.Max(1, Sheet.Size.X), 1, 1.9f); // on a small sheet they would be dust
        foreach (Chart.Mark mark in marks)
        {
            float[] field = _fields[mark.Side];
            float x = mark.X * scale - 0.5f, y = mark.Y * scale - 0.5f, reach = larger * (2.3f + 0.62f * MathF.Sqrt(mark.Worth)), high = share * (1.40f + 0.06f * mark.Worth);
            for (int row = Math.Max(0, (int)(y - reach) + 1); row <= Math.Min(_high - 1, (int)(y + reach)); row++)
                for (int column = Math.Max(0, (int)(x - reach) + 1); column <= Math.Min(_wide - 1, (int)(x + reach)); column++)
                {
                    float far = ((column - x) * (column - x) + (row - y) * (row - y)) / (reach * reach);
                    if (far < 1) field[row * _wide + column] += high * (1 - far) * (1 - far);
                }
        }
    }

    // ---- What lies on it ----

    private sealed partial class Over(StoryMap map) : Control
    {
        public override void _Draw() => map.PaintOver(this);
    }

    private void PaintOver(Control on)
    {
        Rect2 sheet = Sheet;
        float scale = sheet.Size.X / _size.X, line = Math.Clamp(sheet.Size.X / 640, 0.45f, 1.6f); // a small sheet has thin lines
        double tick = Tick, now = Seconds;
        Vector2 At(int x, int y) => sheet.Position + new Vector2(x, y) / 1000 * scale;

        // What fell stays as a shadow, darker where many fell.
        foreach (Chart.Loss loss in _saga.Losses)
        {
            if (loss.Tick > tick) break;
            if (loss.Building) continue;
            float size = line * (1.6f + 0.35f * MathF.Sqrt(loss.Worth / 100f));
            Vector2 at = At(loss.X, loss.Y);
            on.DrawCircle(at, size + line, new Color(0, 0, 0, 0.30f), true, -1, true);
            on.DrawCircle(at, size, new Color(Sides.Colour(loss.Side).Darkened(0.45f), 0.60f), true, -1, true);
        }
        for (int v = 0; v < Vents.Length; v++)
        {
            int side = -1;
            foreach ((int when, int vent, int by) in _saga.Vents) { if (when > tick) break; if (vent == v) side = by; }
            Vector2 at = At(Vents[v].X, Vents[v].Y);
            on.DrawCircle(at, 9 * line, new Color(0.01f, 0.03f, 0.05f, 0.8f), true, -1, true);
            on.DrawArc(at, 7 * line, 0, Mathf.Tau, 28, side < 0 ? Menu.Quiet : Sides.Colour(side).Lightened(0.2f), 3 * line, true);
            if (side >= 0) on.DrawCircle(at, 3.4f * line, Sides.Colour(side).Lightened(0.5f), true, -1, true);
        }
        PaintIsle(on, tick, At, scale, line);
        foreach (Chart.House house in _saga.Houses)
        {
            if (house.From > tick) continue;
            float half = Math.Max(house.Size / 1000f * scale * 0.90f, (house.Core ? 4.2f : 3.0f) * line), age = (float)(now - _saga.Clock.SecondsAt(house.From));
            Vector2 at = At(house.X, house.Y);
            Color colour = Sides.Colour(house.Side);
            if (house.Until <= tick)
            {
                if (!house.Fell) continue;
                on.DrawRect(new Rect2(at - new Vector2(half, half), new Vector2(half, half) * 2), new Color(0.03f, 0.02f, 0.02f, 0.72f));
                on.DrawRect(new Rect2(at - new Vector2(half, half), new Vector2(half, half) * 2), new Color(colour.Darkened(0.35f), 0.75f), false, line);
                continue;
            }
            half *= house.From <= Tide.TicksPerSecond ? 1 : Mathf.Lerp(1.9f, 1, Mathf.SmoothStep(0, 0.35f, age)); // it comes down onto its place
            on.DrawRect(new Rect2(at - new Vector2(half + line, half + line), new Vector2(half + line, half + line) * 2), new Color(0.01f, 0.03f, 0.05f, 0.85f));
            on.DrawRect(new Rect2(at - new Vector2(half, half), new Vector2(half, half) * 2), colour);
            float light = half - Math.Max(1, 1.1f * line); // pale inside, so that a base is seen also under its own army
            on.DrawRect(new Rect2(at - new Vector2(light, light), new Vector2(light, light) * 2), colour.Lightened(house.Core ? 0.78f : 0.55f));
        }
        // The plan of that moment, under what came of it. Each stays for a moment at least, for a minute of the match is short here.
        foreach (Chart.Drawn plan in _saga.Plans)
        {
            double since = now - _saga.Clock.SecondsAt(plan.From), over = now - Math.Max(_saga.Clock.SecondsAt(plan.Until), _saga.Clock.SecondsAt(plan.From) + PlanStays);
            float shown = Mathf.Clamp(1 - (float)over / 0.6f, 0, 1);
            if (since < 0 || shown <= 0) continue;
            Vector2[] drawn = [.. plan.Points.Select(p => new Vector2(p.X, p.Y))];
            if (plan.Kind != PlanKind.Avoid) drawn = ChalkLine.Smooth(drawn, plan.Kind == PlanKind.Hold);
            float fill = tick < plan.Due ? (float)((tick - plan.From) / Math.Max(1, plan.Due - plan.From)) : 1;
            ChalkMap.Paint(on, [.. drawn.Select(p => At((int)p.X, (int)p.Y))], plan.Kind, Battle.ChalkOf(plan.Player).Lerp(Colors.White, 0.35f) with { A = shown }, Mathf.Clamp((float)since / 0.4f, 0, 1), fill, 4.4f * line, 0.95f, 0.42f, 4.4f * line); // paler than the units, with a dark edge: both have the same colour
        }
        foreach (Chart.Push push in _saga.Pushes) Arrow(on, push, tick, At, line);
        foreach (Chart.Loss loss in _saga.Losses)
        {
            if (loss.Tick > tick) break;
            float age = (float)(now - _saga.Clock.SecondsAt(loss.Tick)) / Fades;
            if (age is < 0 or >= 1) continue;
            Vector2 at = At(loss.X, loss.Y);
            float size = line * (loss.Building ? 9 : 4) * (0.7f + 0.22f * MathF.Sqrt(loss.Worth / 100f)), gone = (1 - age) * (1 - age);
            Color hot = loss.Sea ? new Color("bfeaff") : new Color("ffb347");
            Look.Disc(on, at, size * (1.2f + 1.6f * age), new Color(hot, 0.42f * gone));
            on.DrawCircle(at, size * 0.55f * gone, new Color("fff4d8"), true, -1, true);
            if (loss.Building) on.DrawArc(at, size * (0.6f + 2.2f * age), 0, Mathf.Tau, 40, new Color(hot, 0.9f * gone), 1.6f * line, true);
        }
        if (_saga.Turned is { X: >= 0 } turn && tick >= turn.From)
        {
            // Here it turned: a golden ring that closes on the place, and stays thin.
            float since = (float)(now - _saga.Clock.SecondsAt(turn.From)), closes = Mathf.SmoothStep(0, 0.8f, since), size = Mathf.Lerp(150, 34, closes) * line;
            bool lives = tick <= turn.Until;
            if (lives) size += 3 * line * MathF.Sin((float)_clock * 5);
            Vector2 at = At(turn.X, turn.Y);
            on.DrawArc(at, size, 0, Mathf.Tau, 64, new Color(0, 0, 0, (lives ? 0.65f : 0.35f) * closes), (lives ? 7 : 4) * line, true);
            on.DrawArc(at, size, 0, Mathf.Tau, 64, new Color(Menu.Gold, (lives ? 1 : 0.55f) * closes), (lives ? 3.6f : 1.8f) * line, true);
        }
        foreach (Chart.Blow blow in _saga.Blows) Weapon(on, blow, tick, now, At, line);
    }

    /// <summary>An attack: it grows from where they came from to where they fight, as wide as they are strong, and fades when the fight is over.</summary>
    private void Arrow(Control on, Chart.Push push, double tick, Func<int, int, Vector2> at, float line)
    {
        if (tick < push.From) return;
        double since = _saga.Clock.SecondsAt(tick) - _saga.Clock.SecondsAt(push.From), over = _saga.Clock.SecondsAt(tick) - _saga.Clock.SecondsAt(push.Until);
        float grown = Mathf.SmoothStep(0, 0.55f, (float)since), shown = 1 - Mathf.SmoothStep(0.15f, 0.9f, (float)over);
        if (shown <= 0) return;
        Vector2 from = at(push.FromX, push.FromY), to = at(push.X, push.Y), way = to - from;
        float whole = way.Length();
        if (whole < 14 * line) return;
        // A little bent, always to the same hand, so two that come at each other do not lie on one line.
        Vector2 bend = from + way / 2 + new Vector2(-way.Y, way.X) * 0.16f;
        float wide = line * (2.5f + 19 * MathF.Pow(push.Worth / _strongest, 0.8f)), head = Math.Min(wide * 2.6f, whole * 0.45f);
        const int steps = 18;
        var left = new List<Vector2>();
        var right = new List<Vector2>();
        float neck = Math.Max(0.05f, grown - head / whole);
        for (int n = 0; n <= steps; n++)
        {
            float t = neck * n / steps;
            Vector2 side = Slope(t).Orthogonal().Normalized() * wide * (0.18f + 0.62f * n / steps) * 0.5f;
            left.Add(Point(t) + side);
            right.Add(Point(t) - side);
        }
        Vector2 tip = Point(grown), beside = Slope(neck).Orthogonal().Normalized() * wide;
        Vector2[] shape = [.. left, Point(neck) + beside, tip, Point(neck) - beside, .. Enumerable.Reverse(right)];
        if (Geometry2D.TriangulatePolygon(shape).Length == 0) return;
        Color colour = Sides.Colour(push.Side);
        on.DrawPolyline([.. shape, shape[0]], new Color(0.01f, 0.03f, 0.05f, 0.75f * shown), 3.2f * line, true);
        on.DrawColoredPolygon(shape, new Color(colour.Lightened(0.30f), 0.80f * shown));
        on.DrawPolyline([.. shape, shape[0]], new Color(1, 1, 1, 0.65f * shown), 1.1f * line, true);

        Vector2 Point(float t) => from * (1 - t) * (1 - t) + bend * 2 * t * (1 - t) + to * t * t;
        Vector2 Slope(float t) => (bend - from) * 2 * (1 - t) + (to - bend) * 2 * t;
    }

    private void Weapon(Control on, Chart.Blow blow, double tick, double now, Func<int, int, Vector2> at, float line)
    {
        if (tick < blow.Start) return;
        Vector2 from = at(blow.FromX, blow.FromY), to = at(blow.X, blow.Y);
        Color colour = Sides.Colour(blow.Side);
        float after = (float)(now - _saga.Clock.SecondsAt(blow.Hits));
        if (after < 0)
        {
            // Its way through the air, high in the middle.
            float part = (float)((tick - blow.Start) / Math.Max(1, blow.Hits - blow.Start));
            Vector2 high = (from + to) / 2 - new Vector2(0, from.DistanceTo(to) * 0.35f);
            Vector2[] way = [.. Enumerable.Range(0, 25).Select(n => part * n / 24).Select(t => from * (1 - t) * (1 - t) + high * 2 * t * (1 - t) + to * t * t)];
            if (way[0].DistanceTo(way[^1]) > 1) { on.DrawPolyline(way, new Color(0, 0, 0, 0.6f), 4.5f * line, true); on.DrawPolyline(way, colour.Lightened(0.5f), 2.2f * line, true); }
            on.DrawCircle(way[^1], 4 * line, Colors.White, true, -1, true);
            on.DrawArc(to, 16 * line, 0, Mathf.Tau, 40, new Color(colour.Lightened(0.4f), 0.9f), 1.6f * line, true);
        }
        else if (after < 1.8f)
        {
            float gone = 1 - after / 1.8f;
            Look.Disc(on, to, line * (30 + 90 * after), new Color(1, 0.82f, 0.50f, 0.75f * gone * gone));
            on.DrawArc(to, line * (14 + 85 * after), 0, Mathf.Tau, 60, new Color(1, 0.96f, 0.86f, gone), 3.5f * line * gone, true);
        }
    }
}
