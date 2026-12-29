using Godot;
using static TidebreakWars.Game.Look;
using TidebreakWars.Rules;
using TidebreakWars.Together;

namespace TidebreakWars.Game;

/// <summary>
/// The signs of friends: a pin with a picture in the colour of who made it, and a ring on the ground below it. The small map
/// shows the same. How they travel: Battle.Signs.cs.
/// </summary>
public sealed partial class SignMarks(Hud hud) : HudPart(hud)
{
    /// <summary>The four, clockwise from the top.</summary>
    internal static readonly (SignKind Kind, string Name, string Icon)[] All =
        [(SignKind.Look, N("Look here"), "eye"), (SignKind.Attack, N("Attack here"), "o-attack"), (SignKind.Thanks, N("Thanks"), "heart"), (SignKind.Help, N("Help"), "call")];

    private const float Radius = 11, LeastPoints = 24;

    /// <summary>The signs drawn on the ground in this picture, for the self-test.</summary>
    public int Shown { get; private set; }
    protected override void Paint(Snapshot now)
    {
        Shown = 0;
        if (Battle.Together == null) return;
        foreach (Battle.ShownSign sign in Battle.FriendSigns) if (sign.Sign.X >= 0) PaintSign(sign);
    }

    private void PaintSign(Battle.ShownSign sign)
    {
        if (Battle.SignAt(sign.Place) is not { } foot || !new Rect2(Vector2.Zero, Size).Grow(120).HasPoint(foot) || Battle.SignAt(sign.Place + Battle.Camera.GlobalBasis.X * Radius) is not { } side) return;
        Shown++;
        float strength = Battle.StrengthOf(sign), radius = Radius * Math.Max(1, LeastPoints / Math.Max(1, side.DistanceTo(foot)));
        double age = Battle.AgeOf(sign);
        Color colour = AllyMarks.ColourOf(sign.Sign.Player) with { A = strength };
        switch (sign.Sign.Kind)
        {
            case SignKind.Help:
                for (int wave = 0; wave < 2; wave++) { float part = (float)((age * 0.6 + wave / 2.0) % 1); Ring(sign.Place, radius * (0.3f + 1.7f * part), new Color(colour, Mathf.Sqrt(1 - part) * strength)); }
                break;
            case SignKind.Attack:
                Ring(sign.Place, radius, colour);
                for (int n = 0; n < 4; n++) Arrow(sign.Place, n * Mathf.Pi / 2 + Mathf.Pi / 4, radius * (1.12f + 0.1f * Mathf.Sin((float)age * 5)), radius * 0.2f, colour);
                break;
            case SignKind.Look:
                Ring(sign.Place, radius, colour);
                Ring(sign.Place, radius * Mathf.Lerp(2.6f, 1, (float)Math.Min(1, age % 2 / 0.7)), new Color(colour, strength * (float)Math.Max(0, 1 - age % 2 / 0.8)));
                break;
        }
        // The pin falls in, and then it stands.
        float drop = Mathf.Clamp((float)age / 0.18f, 0, 1), high = 58 + 50 * (1 - drop) * (1 - drop);
        if (sign.Sign.Kind == SignKind.Thanks) { Pin(this, foot + new Vector2(32, -36 - high), 0, 18, sign.Sign.Kind, colour); return; } // at the shoulder of the pin that it answers
        Pin(this, foot, high, 23, sign.Sign.Kind, colour);
    }

    /// <summary>A disc with a picture on a point.</summary>
    internal static void Pin(CanvasItem on, Vector2 foot, float high, float radius, SignKind kind, Color colour)
    {
        var dark = new Color(Dark, colour.A);
        Vector2 middle = foot + Vector2.Up * high;
        if (high > radius)
        {
            float wide = radius * 0.62f, low = radius * 0.72f;
            on.DrawColoredPolygon([foot + Vector2.Down * 5, middle + new Vector2(-wide - 3, low), middle + new Vector2(wide + 3, low)], dark);
            on.DrawColoredPolygon([foot, middle + new Vector2(-wide, low), middle + new Vector2(wide, low)], colour);
        }
        on.DrawCircle(middle, radius + 2.6f, dark, true, -1, true);
        on.DrawCircle(middle, radius, colour, true, -1, true);
        on.DrawCircle(middle, radius * 0.8f, dark, true, -1, true);
        Icon(on, IconOf(kind), middle, radius * 1.16f, new Color(Colors.White, colour.A));
    }

    internal static string IconOf(SignKind kind) => Array.Find(All, a => a.Kind == kind).Icon;

    private void Ring(Vector3 place, float radius, Color colour)
    {
        var points = new Vector2[41];
        for (int n = 0; n < points.Length; n++)
        {
            Vector2 way = Vector2.FromAngle(Mathf.Tau * n / 40) * radius;
            if (Battle.SignAt(Battle.OnLand(place.X + way.X, place.Z + way.Y)) is not { } at) return;
            points[n] = at;
        }
        Stroke(points, colour);
    }

    /// <summary>An arrowhead on the ground that points at the middle.</summary>
    private void Arrow(Vector3 place, float from, float far, float size, Color colour)
    {
        Vector2 way = Vector2.FromAngle(from), tip = new Vector2(place.X, place.Z) + way * far, back = tip + way * size, side = way.Orthogonal() * size;
        if (Battle.SignAt(Battle.OnLand(tip.X, tip.Y)) is { } t && Battle.SignAt(Battle.OnLand(back.X + side.X, back.Y + side.Y)) is { } a && Battle.SignAt(Battle.OnLand(back.X - side.X, back.Y - side.Y)) is { } b) Stroke([a, t, b], colour);
    }

    private void Stroke(Vector2[] line, Color colour)
    {
        DrawPolyline(line, new Color(Dark, 0.6f * colour.A), 6.5f, true);
        DrawPolyline(line, colour, 3.2f, true);
    }

}

/// <summary>The wheel of the four signs, as long as the key is held. A quick press shows a place without it.</summary>
public sealed partial class SignWheel(Hud hud) : HudPart(hud)
{
    private const float Outer = 128, Inner = 40, Away = 26;
    private const double Tap = 0.2;         // whoever is quicker than this sees no wheel

    /// <summary>The middle of the open wheel, for the self-test.</summary>
    public Vector2? Wheel => _from != null && Clock - _since >= Tap ? Middle : null;
    private Vector2? _from;                 // where the mouse was when the key went down
    private Vector3? _place;                // and the ground below it
    private double _since;

    public override void _Ready()
    {
        base._Ready();
        Battle.SignsWanted += () => (_from, _place, _since) = (Hud.Mouse, PlaceAt(Hud.Mouse), Clock);
    }

    private Vector3? PlaceAt(Vector2 point) => Hud.Part<Minimap>().PlaceAt(point) is { } far ? far : Battle.PointerOnScreen ? null : Battle.GroundUnder(point);

    public override void _Process(double delta)
    {
        if (Battle.Together != null)
        {
            Battle.HearSigns();
            if (_from != null && (Battle.Paused || !Battle.CanSign)) _from = null;
            else if (_from != null && !Keys.Holds(Act.Signs)) LetGo();
        }
        base._Process(delta);
    }

    /// <summary>What the mouse points at, or -1 in the middle.</summary>
    private int At => _from is { } from && Hud.Mouse - from is var way && way.Length() > Away ? Mathf.PosMod(Mathf.RoundToInt(Vector2.Up.AngleTo(way) / Mathf.Tau * SignMarks.All.Length), SignMarks.All.Length) : -1;

    private void LetGo()
    {
        int at = At;
        if (at >= 0) Battle.ShowSign(SignMarks.All[at].Kind, _place);
        else if (Clock - _since < Tap) Battle.ShowSign(SignKind.Look, _place);
        _from = null;
    }

    // The whole wheel is seen, also when the mouse is at the edge of the screen.
    private Vector2 Middle => _from!.Value.Clamp(Vector2.One * (Outer + 8), Size - Vector2.One * (Outer + 8));

    /// <summary>The cards of this picture, for the self-test.</summary>
    public int CardsShown { get; private set; }

    protected override void Paint(Snapshot now)
    {
        CardsShown = 0;
        if (Battle.Together == null) return;
        int row = 0;
        foreach (Battle.ShownSign sign in Battle.FriendSigns) if (sign.Sign.X < 0) PaintCard(sign, row++);
        if (Wheel is { } middle) PaintWheel(middle);
    }

    // ---- Without a place ----

    /// <summary>Thanks for nothing on the ground: the flag of the friend with the heart, where the other news of friends stand.</summary>
    private void PaintCard(Battle.ShownSign sign, int row)
    {
        float strength = Battle.StrengthOf(sign);
        FriendsPanel news = Hud.Part<FriendsPanel>();
        var flag = new Rect2(Size.X / 2 - 38 + row * 110, Math.Max(news.Bottom, Hud.Part<PowerPanel>().Bottom) + 16, 76, 48);
        DrawRect(flag.Grow(5), new Color(Dark, 0.8f * strength));
        if (Sides.NationOf(sign.Sign.Player) is { } nation) Look.Unmirrored(this, nation.Flag, flag, new Color(1, 1, 1, strength));
        DrawRect(flag, AllyMarks.ColourOf(sign.Sign.Player) with { A = strength }, false, 3);
        SignMarks.Pin(this, flag.End - new Vector2(2, 2), 0, 17, sign.Sign.Kind, AllyMarks.ColourOf(sign.Sign.Player) with { A = strength });
        CardsShown++;
    }

    // ---- The wheel ----

    private void PaintWheel(Vector2 middle)
    {
        int at = At;
        float step = Mathf.Tau / SignMarks.All.Length;
        DrawCircle(middle, Outer + 4, new Color(Dark, 0.84f), true, -1, true);
        DrawArc(middle, Outer + 3, 0, Mathf.Tau, 96, Brass, 2, true);
        if (at >= 0 && Works(at)) Sector(middle, at * step - Mathf.Pi / 2, step);
        for (int n = 0; n < SignMarks.All.Length; n++)
        {
            Vector2 place = middle + Vector2.Up.Rotated(n * step) * (Outer + Inner) / 2;
            float light = Works(n) ? 1 : 0.35f;
            Relief(this, SignMarks.All[n].Icon, place - new Vector2(0, 9), 36, n == at ? new Color(Gold, light) : new Color(Brass.Lightened(0.3f), light));
            string name = T(SignMarks.All[n].Name);
            Plain(this, place + new Vector2(0, 25), name, Shrunk(name, 16, 92, Title), new Color(n == at ? Gold : Ink, light), HorizontalAlignment.Center, Title);
        }
        DrawCircle(middle, Inner, new Color(Dark, 0.96f), true, -1, true);
        DrawArc(middle, Inner, 0, Mathf.Tau, 48, new Color(Brass, 0.7f), 1.5f, true);
        if (at >= 0) DrawLine(middle, middle + (Hud.Mouse - _from!.Value).Normalized() * (Inner - 8), Gold, 3, true);
        DrawCircle(middle, 4, Gold, true, -1, true);
        Area(new Rect2(middle - Vector2.One * Outer, Vector2.One * Outer * 2)); // a click meanwhile chooses no units

        bool Works(int n) => _place != null || SignMarks.All[n].Kind == SignKind.Thanks;
    }

    private void Sector(Vector2 middle, float at, float wide)
    {
        var shape = new List<Vector2>();
        for (int n = 0; n <= 16; n++) shape.Add(middle + Vector2.FromAngle(at - wide / 2 + wide * n / 16) * Outer);
        for (int n = 16; n >= 0; n--) shape.Add(middle + Vector2.FromAngle(at - wide / 2 + wide * n / 16) * Inner);
        DrawColoredPolygon([.. shape], new Color("24506f"));
        DrawPolyline([.. shape, shape[0]], Gold, 2.5f, true);
    }
}

// The same on the small map.
public sealed partial class Minimap
{
    /// <summary>The ground under a point of the screen on the small map, or null beside it.</summary>
    internal Vector3? PlaceAt(Vector2 point) => MapBox.HasPoint(point) && !Battle.HudHidden ? OnMap(point) is var at ? new Vector3(at.X, 0, at.Y) : null : null;

    /// <summary>The signs of friends in this picture, for the self-test.</summary>
    public int SignsShown { get; private set; }

    private void PaintSigns(Rect2 box, Vector2 scale)
    {
        SignsShown = 0;
        if (Battle.Together == null) return;
        foreach (Battle.ShownSign sign in Battle.FriendSigns)
        {
            if (sign.Sign.X < 0) continue;
            SignsShown++;
            Vector2 at = box.Position + new Vector2(sign.Place.X, sign.Place.Z) * scale;
            Color colour = AllyMarks.ColourOf(sign.Sign.Player) with { A = Battle.StrengthOf(sign) };
            float part = (float)(Battle.AgeOf(sign) * 0.8 % 1);
            DrawArc(at, 4 + 22 * part, 0, Mathf.Tau, 32, new Color(Dark, 0.6f * colour.A * (1 - part)), 5, true);
            DrawArc(at, 4 + 22 * part, 0, Mathf.Tau, 32, new Color(colour, colour.A * Mathf.Sqrt(1 - part)), 2.4f, true);
            // At the upper edge the pin would leave the map.
            float high = Math.Min(20, at.Y - box.Position.Y - 10);
            if (sign.Sign.Kind == SignKind.Thanks) { SignMarks.Pin(this, new Vector2(Math.Min(at.X + 15, box.End.X - 9), Math.Max(at.Y - 34, box.Position.Y + 9)), 0, 8, sign.Sign.Kind, colour); continue; }
            SignMarks.Pin(this, at, Math.Max(0, high), 10, sign.Sign.Kind, colour);
        }
    }
}
