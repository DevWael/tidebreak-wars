using Godot;

namespace TidebreakWars.Game;

/// <summary>
/// Fish in shoals over reefs, weed and wrecks. Each shoal goes its rounds near its home and darts away from every ship and submarine that comes; when it is
/// quiet again it comes back. One call for each shoal in view, at most <see cref="Most"/>. The graphics card moves the single fish. docs/under-sea.md.
/// </summary>
public sealed partial class Shoals : Node3D
{
    private const int Most = 8, Fish = 56;
    private const float Far = 135, Shy = 20; // m: seen from so near, and afraid of what comes nearer than this
    private sealed class Shoal(MultiMeshInstance3D draw) { public readonly MultiMeshInstance3D Draw = draw; public int Home = -1; public Vector3 Off, Last; public float Fear, Turn; }
    private readonly List<Shoal> _all = [];
    private readonly Landscape _land;
    private readonly ShaderMaterial _paint = new() { Shader = GD.Load<Shader>("res://fish.gdshader") };
    private readonly MultiMesh _fish;
    private readonly List<(float Far, int Home)> _wanted = [];
    public int Shown { get; private set; }

    private static readonly Dictionary<SeaClimate, (string Back, string Side, string Stripe)[]> Coats = new()
    {
        [SeaClimate.Reef] = [("e8a21c", "ffd94a", "2b4fa8"), ("2a62c8", "4fa3f0", "f4e04a"), ("e0622a", "ff9a4a", "fff2dc")], [SeaClimate.Desert] = [("d98f1e", "ffd04a", "31406a"), ("2f7fb8", "7fd0e8", "f0e8a0")],
        [SeaClimate.Delta] = [("5a6238", "b8b48a", "3f4428")], [SeaClimate.Fire] = [("2e3a44", "a8bcc4", "c2562a")], [SeaClimate.Cold] = [("26404a", "c4d4d8", "4a6a70")], [SeaClimate.Temperate] = [("33494a", "c0cfc8", "566a5c")],
    };

    public Shoals(Landscape land)
    {
        _land = land;
        var dice = new Random(3);
        _fish = new MultiMesh { TransformFormat = MultiMesh.TransformFormatEnum.Transform3D, UseColors = true, UseCustomData = true, Mesh = Body(), InstanceCount = Fish };
        (string back, string side, string stripe) = Coats[SeaFloor.ClimateOf(land.Id)][land.Id.Length % Coats[SeaFloor.ClimateOf(land.Id)].Length];
        for (int n = 0; n < Fish; n++)
        {
            Vector3 off;
            do off = new Vector3(dice.NextSingle() * 2 - 1, dice.NextSingle() * 2 - 1, dice.NextSingle() * 2 - 1); while (off.LengthSquared() > 1);
            _fish.SetInstanceTransform(n, new Transform3D(Basis.FromScale(Vector3.One * (0.75f + 0.5f * dice.NextSingle())), off * new Vector3(1.7f, 0.65f, 2.6f)));
            _fish.SetInstanceColor(n, Colors.White);
            _fish.SetInstanceCustomData(n, new Color(dice.NextSingle(), dice.NextSingle(), 0, 0));
        }
        foreach ((string name, string code) in (ReadOnlySpan<(string, string)>)[("back", back), ("side", side), ("stripe", stripe)]) { Color c = new Color(code).SrgbToLinear(); _paint.Tell(name, new Vector3(c.R, c.G, c.B)); } // no text
    }

    /// <summary>A small fish, 40 cm long, its head towards +Z.</summary>
    private static Mesh Body()
    {
        (float Z, float High, float Wide)[] rings = [(0.20f, 0.004f, 0.004f), (0.13f, 0.045f, 0.022f), (0.03f, 0.072f, 0.030f), (-0.08f, 0.045f, 0.018f), (-0.145f, 0.012f, 0.006f)];
        List<Vector3> points = [], leans = [];
        List<Vector2> about = [];
        List<int> sides = [];
        foreach ((float z, float high, float wide) in rings)
            foreach ((float x, float y) in (ReadOnlySpan<(float, float)>)[(0, 1), (1, 0), (0, -1), (-1, 0)])
            {
                points.Add(new Vector3(x * wide, y * high, z));
                leans.Add(new Vector3(x, y * 0.6f, 0).Normalized());
                about.Add(new Vector2(z, y));
            }
        for (int ring = 0; ring < rings.Length - 1; ring++)
            for (int n = 0; n < 4; n++) { int a = ring * 4 + n, b = ring * 4 + (n + 1) % 4; sides.AddRange([a, b, b + 4, a, b + 4, a + 4]); }
        int tail = points.Count;
        foreach ((float y, float z) in (ReadOnlySpan<(float, float)>)[(0, -0.13f), (0.075f, -0.225f), (0, -0.185f), (-0.075f, -0.225f)]) { points.Add(new Vector3(0, y, z)); leans.Add(Vector3.Right); about.Add(new Vector2(z, 0.8f)); }
        sides.AddRange([tail, tail + 1, tail + 2, tail, tail + 2, tail + 3]);
        var lists = new Godot.Collections.Array();
        lists.Resize((int)Mesh.ArrayType.Max);
        (lists[(int)Mesh.ArrayType.Vertex], lists[(int)Mesh.ArrayType.Normal], lists[(int)Mesh.ArrayType.TexUV], lists[(int)Mesh.ArrayType.Index]) = (points.ToArray(), leans.ToArray(), about.ToArray(), sides.ToArray());
        var mesh = new ArrayMesh();
        Handed.Surface(mesh, lists);
        return mesh;
    }

    /// <param name="time">Of the match, in s: fish stand still with it.</param>
    /// <param name="ships">Everything that is in the water now.</param>
    public void Show(Camera3D camera, float level, double time, float delta, bool dives, List<Vector3> ships)
    {
        if (!(_land.Floor.Value is { IsCompletedSuccessfully: true } done) || Video.Get(Setting.Scenery) == 0) { foreach (Shoal one in _all) one.Draw.Visible = false; return; }
        IReadOnlyList<Vector3> homes = done.Result.Homes;
        Vector3 eye = camera.GlobalPosition;
        _wanted.Clear();
        float reach = dives ? 75 : Far;
        if (eye.Y < 130)
            for (int n = 0; n < homes.Count; n++)
            {
                float far = homes[n].DistanceTo(eye);
                // From above one only sees what swims near the surface.
                if (far > reach || !dives && level - HeightOf(homes[n], level) > 2.2f || !camera.IsPositionInFrustum(homes[n] + Vector3.Up) && far > 14) continue;
                _wanted.Add((far, n));
            }
        _wanted.Sort((a, b) => a.Far.CompareTo(b.Far));
        int most = Math.Min(_wanted.Count, Video.Get(Setting.Scenery) == 1 ? Most / 2 : Most);
        // Who is still wanted keeps his shoal, so that none jumps.
        foreach (Shoal one in _all) { bool stays = false; for (int n = 0; n < most; n++) stays |= _wanted[n].Home == one.Home; if (!stays) (one.Home, one.Draw.Visible) = (-1, false); }
        for (int n = 0; n < most; n++)
        {
            int home = _wanted[n].Home;
            if (_all.Any(s => s.Home == home)) continue;
            Shoal? free = _all.FirstOrDefault(s => s.Home < 0);
            if (free == null)
            {
                var draw = new MultiMeshInstance3D { Multimesh = _fish, MaterialOverride = _paint, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off, CustomAabb = new Aabb(new Vector3(-7, -4, -7), new Vector3(14, 8, 14)) };
                AddChild(draw);
                _all.Add(free = new Shoal(draw));
            }
            (free.Home, free.Off, free.Fear, free.Last, free.Turn) = (home, Vector3.Zero, 0, default, home);
        }
        Shown = most;
        foreach (Shoal one in _all) if (one.Home >= 0) Swim(one, homes[one.Home], level, time, delta, ships);
    }

    private static float HeightOf(Vector3 home, float level) => Math.Min(level - 0.9f, home.Y + 1.7f);

    private void Swim(Shoal one, Vector3 home, float level, double time, float delta, List<Vector3> ships)
    {
        float own = one.Home * 1.7f, t = (float)(time * 0.16 % 3600) + own;
        Vector3 at = home + new Vector3(6.5f * Mathf.Sin(t) + 2 * Mathf.Sin(t * 2.3f), 0, 5.5f * Mathf.Cos(t * 1.2f + own)) + one.Off;
        at.Y = Mathf.Lerp(HeightOf(home, level), Math.Min(level - 0.9f, home.Y + 3.2f), 0.5f + 0.5f * Mathf.Sin(t * 0.7f));
        Vector3 away = Vector3.Zero;
        foreach (Vector3 ship in ships)
        {
            Vector3 off = (at - ship) with { Y = 0 };
            float far = off.Length();
            if (far < Shy) away += off / Math.Max(far, 0.5f) * (1 - far / Shy);
        }
        bool afraid = away != Vector3.Zero;
        one.Fear = Mathf.MoveToward(one.Fear, afraid ? 1 : 0, delta * (afraid ? 5 : 0.35f));
        if (afraid) one.Off += away.LimitLength(1) * 11 * delta; else one.Off = one.Off.MoveToward(Vector3.Zero, 1.6f * delta);
        one.Off = one.Off.LimitLength(26);
        at.Y = Math.Max(at.Y, _land.HeightAt(at.X, at.Z) + 0.6f);
        Vector3 way = at - (one.Last == default ? at - new Vector3(Mathf.Cos(t), 0, -Mathf.Sin(t)) : one.Last);
        if (way.LengthSquared() > 1e-6f) one.Turn = Mathf.LerpAngle(one.Turn, Mathf.Atan2(way.X, way.Z), 1 - Mathf.Exp(-(1.5f + 6 * one.Fear) * delta));
        one.Last = at;
        // How far it is spread out tells the shader how afraid it is: no number of its own is needed for that.
        one.Draw.Visible = level - home.Y > 1.4f;
        one.Draw.Transform = new Transform3D(new Basis(Vector3.Up, one.Turn).Scaled(new Vector3(1, 1 + one.Fear * 0.001f, 1)), at);
    }
}
