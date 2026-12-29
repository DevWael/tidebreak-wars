using System.Runtime.InteropServices;
using Godot;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

/// <summary>The marks of the minimap. Each has the shape of what it stands for and points where it looks. All marks of a layer are one drawing for the
/// graphics card, with soft edges, so that hundreds of them cost no more than a few.</summary>
public sealed class MapMarks
{
    /// <summary>A shape around the middle, with its front to the right. Every corner must be seen from the middle.</summary>
    public sealed class Shape
    {
        public readonly Vector2[] Corners, Out; // Out: where a corner goes when the edge moves out by one

        public Shape(params Vector2[] corners)
        {
            Corners = corners;
            Out = new Vector2[corners.Length];
            Lean();
        }

        /// <summary>Has to be said again after a corner has moved.</summary>
        public void Lean()
        {
            Vector2[] corners = Corners;
            for (int n = 0; n < corners.Length; n++)
            {
                Vector2 before = Side(corners[(n + corners.Length - 1) % corners.Length], corners[n]), after = Side(corners[n], corners[(n + 1) % corners.Length]);
                Vector2 middle = (before + after).Normalized();
                Out[n] = middle / Math.Max(0.6f, middle.Dot(before)); // a sharp corner does not run away
            }
            static Vector2 Side(Vector2 from, Vector2 to) => new Vector2((to - from).Y, (from - to).X).Normalized();
        }

        /// <summary>From one half: the other one is its reflection. The first and the last corner lie on the line between them.</summary>
        public static Shape Mirrored(params Vector2[] half) => new([.. half, .. half.Skip(1).Reverse().Skip(1).Select(c => new Vector2(c.X, -c.Y))]);
    }

    // Yours: a dot, an arrowhead, a hull and wings. Those of the enemy are diamonds in the same proportions: whoever does not tell red from blue still sees the difference.
    private static readonly Shape Dot = new([.. Enumerable.Range(0, 10).Select(n => Vector2.FromAngle(n * Mathf.Tau / 10))]);
    private static readonly Shape Arrow = Shape.Mirrored(new(1.2f, 0), new(-0.85f, 0.85f), new(-0.45f, 0));
    private static readonly Shape Hull = Shape.Mirrored(new(1.6f, 0), new(0.75f, 0.46f), new(-1.2f, 0.46f), new(-1.45f, 0.28f), new(-1.45f, 0));
    private static readonly Shape Wings = Shape.Mirrored(new(1.35f, 0), new(0.3f, 0.26f), new(-0.5f, 1.3f), new(-0.45f, 0.26f), new(-1.1f, 0.5f), new(-0.95f, 0));
    private static readonly Shape Diamond = Shape.Mirrored(new(1.15f, 0), new(0, 1.15f), new(-1.15f, 0));
    private static readonly Shape Kite = Shape.Mirrored(new(1.3f, 0), new(-0.15f, 0.82f), new(-1, 0));
    private static readonly Shape Lozenge = Shape.Mirrored(new(1.65f, 0), new(0, 0.6f), new(-1.5f, 0));
    private static readonly Shape Dart = Shape.Mirrored(new(1.2f, 0), new(-0.5f, 1.3f), new(-0.7f, 0));

    public static Shape Of(Mover kind, bool own) => kind switch
    {
        Mover.Foot => own ? Dot : Diamond,
        Mover.Ship => own ? Hull : Lozenge,
        Mover.Air => own ? Wings : Dart,
        _ => own ? Arrow : Kite,
    };

    /// <summary>How large it is drawn, in points: a heavy tank is more than a scout, but nothing covers its neighbours.</summary>
    public static float SizeOf(UnitType type) => type.Mover switch
    {
        Mover.Foot => 2,
        Mover.Ship => Math.Clamp(type.Reach / 5500f, 3.4f, 5.8f),
        Mover.Air => Math.Clamp(3.3f + type.Health / 2500f, 3.6f, 5.2f),
        _ => Math.Clamp(3.1f + type.Health / 2200f, 3.4f, 5),
    };

    /// <summary>The sign on the roof of a building that matters, or none.</summary>
    public static string? SignOf(UnitType type) => type.Role switch
    {
        Role.Command => "best",
        Role.Power => "ability",
        Role.Barracks => "person",
        Role.Factory => "tank",
        Role.Yard => "anchor",
        Role.Airfield => "plane",
        Role.Tech => "gear",
        Role.Silo => "rocket",
        Role.GoldRefinery => "sell",
        Role.OilRefinery => "vent",
        Role.NationalWeapon => "nuclear",
        _ => null,
    };

    private readonly List<Vector2> _points = [];
    private readonly List<Color> _colours = [];
    private readonly List<int> _corners = [];

    private const float Soft = 0.5f;

    /// <param name="heading">As the battlefield counts it: 0 looks down the map, a quarter turn to its right.</param>
    public void Add(Shape shape, Vector2 at, float heading, float size, Color fill, Color edge, float line = 1.1f)
    {
        var turn = new Vector2(Mathf.Sin(heading), Mathf.Cos(heading));
        Ring(shape, at, turn, size, at, fill, fill, edge, line);
    }

    // The signs of the teams, upright, in the order of Sign. The two bars are one shape drawn twice.
    private static readonly Shape[] Signs =
    [
        Dot, Around(4, 1.15f, 1.15f), new(new(0, -1.2f), new(1.15f, 0.85f), new(-1.15f, 0.85f)), Around(10, 1.4f, 0.65f),
        new(new(-0.4f, -1.1f), new(0.4f, -1.1f), new(0.4f, -0.4f), new(1.1f, -0.4f), new(1.1f, 0.4f), new(0.4f, 0.4f), new(0.4f, 1.1f), new(-0.4f, 1.1f), new(-0.4f, 0.4f), new(-1.1f, 0.4f), new(-1.1f, -0.4f), new(-0.4f, -0.4f)),
        new(new(-0.9f, -0.9f), new(0.9f, -0.9f), new(0.9f, 0.9f), new(-0.9f, 0.9f)), new([.. Enumerable.Range(0, 6).Select(n => Vector2.FromAngle(n * Mathf.Tau / 6) * 1.1f)]),
        new(new(-0.34f, -1.1f), new(0.34f, -1.1f), new(0.34f, 1.1f), new(-0.34f, 1.1f)),
    ];

    /// <summary>Corners around the middle, the first at the top, in turns far and near.</summary>
    private static Shape Around(int corners, float far, float near) => new([.. Enumerable.Range(0, corners).Select(n => Vector2.FromAngle(n * Mathf.Tau / corners - Mathf.Pi / 2) * (n % 2 == 0 ? far : near))]);

    /// <summary>The sign of a team instead of the shape of a unit: see Sides.</summary>
    public void AddSign(Sign sign, Vector2 at, float size, Color fill, Color edge)
    {
        if (sign != Sign.Bars) { Add(Signs[(int)sign], at, Mathf.Pi / 2, size, fill, edge); return; }
        foreach (float aside in (float[])[-0.75f, 0.75f]) Add(Signs[(int)sign], at + new Vector2(aside * size, 0), Mathf.Pi / 2, size, fill, edge, 0.7f);
    }

    private static readonly Color Bar = new(0.04f, 0.03f, 0.03f, 0.75f);

    /// <summary>The ground of a building with cut corners: a roof that catches the light above, and a darker wall below.</summary>
    /// <param name="enemy">It has a dark bar across the roof, as his hulls have: the colour alone does not say it.</param>
    public void AddBuilding(Rect2 foot, Color colour, Color edge, bool enemy = false)
    {
        float cut = Math.Min(foot.Size.X, foot.Size.Y) * 0.22f;
        Block(foot, cut, colour.Darkened(0.45f), colour.Darkened(0.45f), edge, 1.2f);
        float wall = Math.Clamp(Math.Min(foot.Size.X, foot.Size.Y) * 0.16f, 0.7f, 1.8f);
        var roof = new Rect2(foot.Position + new Vector2(0.4f, 0.2f), foot.Size - new Vector2(0.8f, wall + 0.2f));
        Block(roof, cut * 0.9f, colour.Lightened(0.16f), colour.Darkened(0.08f), new Color(colour.Darkened(0.45f), 0), 0);
        if (!enemy) return;
        Vector2 middle = roof.GetCenter(), reach = roof.Size / 2;
        float thick = Math.Min(reach.X, reach.Y) * 0.24f;
        var bar = new Shape(new(middle.X + reach.X - 2 * thick, roof.Position.Y), new(roof.End.X, roof.Position.Y), new(middle.X - reach.X + 2 * thick, roof.End.Y), new(roof.Position.X, roof.End.Y));
        Ring(bar, Vector2.Zero, Straight, 1, middle, Bar, Bar, new Color(Bar, 0), 0);
    }

    /// <summary>A building as a part of a base: a flat ground without an edge, that runs into the next one.</summary>
    public void AddGround(Rect2 foot, Color colour) => Block(foot, Math.Min(foot.Size.X, foot.Size.Y) * 0.15f, colour, colour, colour, 0);

    /// <summary>A building that was there when somebody looked last: only its outline.</summary>
    public void AddMemory(Rect2 foot, Color colour)
    {
        float cut = Math.Min(foot.Size.X, foot.Size.Y) * 0.22f;
        Block(foot, cut, new Color(0.02f, 0.05f, 0.07f, 0.55f), new Color(0.02f, 0.05f, 0.07f, 0.55f), new Color(colour, 0.9f), 1.1f);
    }

    private readonly Shape _block = new(new Vector2[8]); // one for all buildings: it is asked for again and again

    private void Block(Rect2 box, float cut, Color top, Color bottom, Color edge, float line)
    {
        Vector2 a = box.Position, b = box.End;
        Vector2[] c = _block.Corners;
        (c[0], c[1], c[2], c[3]) = (new(a.X + cut, a.Y), new(b.X - cut, a.Y), new(b.X, a.Y + cut), new(b.X, b.Y - cut));
        (c[4], c[5], c[6], c[7]) = (new(b.X - cut, b.Y), new(a.X + cut, b.Y), new(a.X, b.Y - cut), new(a.X, a.Y + cut));
        _block.Lean();
        Ring(_block, Vector2.Zero, Straight, 1, box.GetCenter(), top, bottom, edge, line);
    }

    private static readonly Vector2 Straight = new(1, 0);
    private static Vector2 Turned(Vector2 v, Vector2 to) => new(v.X * to.X - v.Y * to.Y, v.X * to.Y + v.Y * to.X);

    /// <summary>The filling, its edge, and a soft end of both. Top and bottom are the colours of the upper and the lower corners. The shape is moved to a place, turned and made larger.</summary>
    private void Ring(Shape shape, Vector2 to, Vector2 turn, float size, Vector2 middle, Color top, Color bottom, Color edge, float line)
    {
        int first = _points.Count, count = shape.Corners.Length;
        Put(middle, top.Lerp(bottom, 0.5f));
        for (int n = 0; n < count; n++)
        {
            (Vector2 at, Vector2 away) = (to + Turned(shape.Corners[n] * size, turn), Turned(shape.Out[n], turn));
            Put(at, at.Y <= middle.Y ? top : bottom);
            Put(at + away * Soft, edge);
            Put(at + away * (Soft + line), edge);
            Put(at + away * (2 * Soft + line), new Color(edge, 0));
        }
        for (int n = 0; n < count; n++)
        {
            int a = first + 1 + n * 4, b = first + 1 + (n + 1) % count * 4;
            Three(first, a, b);
            for (int k = 0; k < 3; k++) { Three(a + k, a + k + 1, b + k); Three(b + k, a + k + 1, b + k + 1); }
        }
        void Put(Vector2 at, Color colour) { _points.Add(at); _colours.Add(colour); }
        void Three(int a, int b, int c) { _corners.Add(a); _corners.Add(b); _corners.Add(c); }
    }

    /// <summary>Draws what was added since the last time.</summary>
    public void Draw(Control on)
    {
        // Straight from the lists: with a thousand units a copy is nearly 1 MB at each paint, and only the large clean-ups of C# take such pieces away. Those stop the battle.
        if (_corners.Count > 0) RenderingServer.CanvasItemAddTriangleArray(on.GetCanvasItem(), CollectionsMarshal.AsSpan(_corners), CollectionsMarshal.AsSpan(_points), CollectionsMarshal.AsSpan(_colours), [], [], [], new Rid(), -1);
        _points.Clear();
        _colours.Clear();
        _corners.Clear();
    }
}
