using Godot;

namespace TidebreakWars.Game;

/// <summary>A bolt of lightning like a tree: a crooked stem from the cloud to the ground, with branches that branch again. One drawing.</summary>
public sealed partial class Bolt : MultiMeshInstance3D
{
    private const int Most = 200;
    public const float Lasts = 0.42f; // seconds
    private readonly List<(Transform3D Where, float Seed, float Weak)> _pieces = new(Most);

    public Bolt(Landscape land)
    {
        Multimesh = new MultiMesh { TransformFormat = MultiMesh.TransformFormatEnum.Transform3D, UseColors = true, UseCustomData = true, Mesh = new QuadMesh { Size = new Vector2(2, 2), Material = Effects.PuffPaint() }, InstanceCount = Most, VisibleInstanceCount = 0 };
        CastShadow = ShadowCastingSetting.Off;
        CustomAabb = Landscape.Field(land, new Vector3(-50, -20, -50), new Vector3(740, 180, 676));
    }

    /// <param name="place">Where it hits.</param>
    /// <param name="high">Of the cloud, in m.</param>
    public void Strike(Vector3 place, float high, int seed)
    {
        var random = new Random(seed);
        float Off(float reach) => (random.NextSingle() - 0.5f) * 2 * reach;
        _pieces.Clear();
        const int joints = 24;
        Vector3 start = place with { Y = high } + new Vector3(Off(16), 0, Off(16)), from = start, bend = Vector3.Zero, wander = Vector3.Zero;
        for (int n = 1; n <= joints; n++)
        {
            float part = n / (float)joints;
            // Long bends, and short sharp ones on top of them.
            if (n % 5 == 1) bend = new Vector3(Off(6), 0, Off(6));
            wander = wander.Lerp(bend, 0.45f);
            Vector3 to = n == joints ? place : start.Lerp(place, part) + (wander + new Vector3(Off(1.9f), Off(1.0f), Off(1.9f))) * Math.Min(1, 3.5f * (1 - part));
            Link(from, to, 1.75f, 1);
            if (n is > 1 and < joints - 1 && random.NextSingle() < 0.42f) Branch(to, new Vector3(Off(1), -0.45f - 0.4f * random.NextSingle(), Off(1)).Normalized(), 1.15f, 4 + random.Next(4), 0.62f);
            from = to;
        }
        // Sparks of light creep over the ground where it hits.
        for (int n = 0; n < 6; n++)
        {
            float turn = (n + random.NextSingle()) * Mathf.Tau / 6;
            Vector3 at = place + Vector3.Up * 0.5f, way = new(Mathf.Cos(turn), 0.05f, Mathf.Sin(turn));
            for (int k = 0; k < 3; k++) { Vector3 next = at + way * (2.6f - 0.5f * k) + new Vector3(Off(0.9f), Off(0.25f), Off(0.9f)); Link(at, next, 0.75f - 0.18f * k, 0.8f); at = next; }
        }

        void Branch(Vector3 at, Vector3 way, float thick, int length, float bright)
        {
            for (int n = 0; n < length; n++)
            {
                Vector3 next = at + way * (5.2f - 0.35f * n) + new Vector3(Off(2.1f), Off(1), Off(2.1f));
                if (next.Y < place.Y + 5) return;
                Link(at, next, thick, bright);
                at = next;
                (thick, bright) = (thick * 0.84f, bright * 0.90f);
                if (n is > 0 and < 4 && thick > 0.4f && random.NextSingle() < 0.38f) Branch(at, (way + new Vector3(Off(1), Off(0.3f), Off(1))).Normalized(), thick * 0.72f, 2 + random.Next(3), bright * 0.8f);
            }
        }

        void Link(Vector3 a, Vector3 b, float thick, float bright)
        {
            if (_pieces.Count < Most) _pieces.Add((new Transform3D(new Basis(Vector3.Right * thick, Vector3.Up, (b - a) * 0.53f), (a + b) / 2), random.NextSingle(), bright));
        }
    }

    /// <param name="age">Seconds since it hit. It is there at once and goes out softly, the branches first.</param>
    public void Show(float age)
    {
        if (age >= Lasts || _pieces.Count == 0) { Multimesh.VisibleInstanceCount = 0; return; }
        for (int n = 0; n < _pieces.Count; n++)
        {
            (Transform3D where, float seed, float weak) = _pieces[n];
            Multimesh.SetInstanceTransform(n, where);
            Multimesh.SetInstanceColor(n, new Color(0.42f, 0.66f, 1.7f) * (1.5f * weak));
            Multimesh.SetInstanceCustomData(n, new Color(7, Mathf.Clamp(age / Lasts / (0.65f + 0.35f * weak), 0, 1), seed, 0));
        }
        Multimesh.VisibleInstanceCount = _pieces.Count;
    }
}
