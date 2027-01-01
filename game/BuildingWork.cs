using Godot;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

/// <summary>
/// Things that work on buildings: a crane that lifts something, fans, laundry on a line, a lamp on a mast. They move quickly while the building makes
/// something, now and then while it waits, and stand still without power. Where they stand is in the list below. See docs/working-buildings.md.
/// </summary>
public partial class BuildingWork : Node3D
{
    private enum What { Crane, Fan, Laundry, Beacon, Belt, Drone, Piston }

    /// <param name="Place">On the model, in m.</param>
    /// <param name="Turn">Where it looks at rest, in radians.</param>
    /// <param name="Steep">Of a belt: how steep it goes up, in radians. Long: how long it is, in m.</param>
    private sealed record Thing(What What, Vector3 Place, float Turn = 0, float Size = 1, float Steep = 0, float Long = 0);

    /// <summary>What came with docs/bases-work.md. It stands apart, so that one can count what it costs.</summary>
    private static readonly Dictionary<string, Thing[]> Later = new()
    {
        ["ironward-foundry"] = [new(What.Belt, new(-9.6f, 1.9f, 10), Mathf.Pi, 1, 0.926f, 15.2f)],
        ["field-hospital"] = [new(What.Laundry, new(4.9f, 0.3f, 4.2f), -0.75f, 0.72f)],
    };

    private const int MostDrones = 10;

    private static readonly Dictionary<string, Thing[]> Things = new()
    {
        ["concord-hq"] = [new(What.Crane, new(10, 0.6f, 9), 2.4f, 0.8f), new(What.Fan, new(-6.9f, 5, -1.5f), Size: 1.1f), new(What.Fan, new(-6.9f, 4.8f, 2), Size: 1.1f)],
        ["concord-hangar"] = [new(What.Beacon, new(-2, 7.2f, 8.5f))],
        ["concord-barracks"] = [new(What.Fan, new(1.2f, 4.6f, -1.2f)), new(What.Fan, new(4.9f, 4.6f, -1.2f))],
        ["concord-navalyard"] = [new(What.Crane, new(9.5f, 2.6f, -4.5f), 3.4f, 1.15f), new(What.Crane, new(-9, 2.6f, 9), 0.6f, 0.85f), new(What.Beacon, new(-12.5f, 15.3f, 0)), new(What.Beacon, new(12.5f, 15.3f, 0))],
        ["concord-goldworks"] = [new(What.Crane, new(9.5f, 3, -2.2f), 0.4f, 0.8f), new(What.Beacon, new(-9.7f, 13.7f, -7.7f))],
        ["concord-oilworks"] = [new(What.Beacon, new(-6, 14.7f, -4.5f))],
        ["concord-airfield"] = [new(What.Laundry, new(-16, 0.6f, 4.5f), 1.57f, 0.8f)],
        ["ironward-bastion"] = [new(What.Crane, new(9, 0.6f, 12.6f), 0.9f, 1)],
        ["ironward-hall"] = [new(What.Laundry, new(6.3f, 6.3f, 3.5f), 0, 0.8f)],
        ["ironward-foundry"] = [new(What.Crane, new(12.6f, 0.6f, 9.2f), 0.9f, 1)],
        ["ironward-drydock"] = [new(What.Crane, new(9.2f, 3.0f, -5), 3.4f, 1.2f), new(What.Crane, new(9.2f, 3.0f, 9), 0.6f, 0.85f), new(What.Beacon, new(-13, 14.8f, 0)), new(What.Beacon, new(13, 14.8f, 0))],
        ["ironward-goldworks"] = [new(What.Crane, new(-10.4f, 0.5f, -1.4f), 0.4f, 0.95f)],
        ["ironward-oilworks"] = [new(What.Fan, new(-3, 0.5f, -4.6f), Size: 1.2f)],
        // On ships: docs/ships.md
        ["groundswell"] = [new(What.Laundry, new(-0.2f, 2.95f, -13.6f), 0, 0.52f)],
        ["saltkeep"] = [new(What.Laundry, new(0, 4.8f, -8.1f), 0, 0.5f)],
        ["lenj"] = [new(What.Laundry, new(2.5f, 2.9f, -1.2f), 1.57f, 0.5f)],
        ["oxcart"] = [new(What.Laundry, new(0, 3.8f, -11.1f), 0, 0.5f)],
        ["ironward-techworks"] = [new(What.Crane, new(-6.1f, 7.3f, 1.4f), 0.5f, 0.75f), new(What.Fan, new(7.2f, 0.5f, 3), Size: 1.1f)],
    };

    private readonly Throng[] _lists;
    private readonly float[] _pace = new float[Snapshot.Capacity], _done = new float[Snapshot.Capacity]; // of each building: how busy it is, and how much its things have moved

    public BuildingWork(Landscape land)
    {
        var paint = new ShaderMaterial { Shader = GD.Load<Shader>("res://busy.gdshader") };
        Aabb field = Landscape.Field(land, new Vector3(-50, -20, -50), new Vector3(600, 120, 600));
        _lists = [.. Enum.GetValues<What>().Select(w => Throng.Under(this, Shape(w), paint, field, w == What.Beacon ? GeometryInstance3D.ShadowCastingSetting.Off : GeometryInstance3D.ShadowCastingSetting.On))];
    }

    private double _clock;
    public void Begin(float delta) { _clock += delta; foreach (Throng list in _lists) list.Begin(); }
    public void End() { foreach (Throng list in _lists) list.End(); }

    public static bool Has(string model) => Things.ContainsKey(model);

    /// <summary>All things of one building, or of a ship.</summary>
    /// <param name="where">Where its model stands.</param>
    /// <param name="colour">Of its side.</param>
    /// <param name="busy">It makes something.</param>
    /// <param name="load">How far its great weapon is loaded.</param>
    /// <param name="zoom">How far away the camera is, in m.</param>
    /// <param name="clock">The clock of the building, in radians: BuildingModels.ClockOf.</param>
    public void Draw(int slot, string model, in Transform3D where, Color colour, bool busy, bool asleep, float delta, float load = 0, float zoom = 0, float clock = 0)
    {
        bool rich = BuildingLife.Rich && zoom < 300, hive = rich && model == "drone-hive", pump = rich && model == "concord-extractor";
        if (!Things.ContainsKey(model) && !(rich && Later.ContainsKey(model)) && !hive && !pump) return;
        _pace[slot] = Mathf.MoveToward(_pace[slot], asleep ? 0 : busy ? 1 : 0.28f, delta * 0.5f);
        float done = _done[slot] = (_done[slot] + _pace[slot] * delta) % 7200;
        if (Things.TryGetValue(model, out Thing[]? things)) Put(things, slot, where, colour, done, asleep);
        if (!rich) return;
        if (Later.TryGetValue(model, out things)) Put(things, slot, where, colour, done, asleep);
        if (pump) _lists[(int)What.Piston].Put(new Transform3D(where.Basis, where * new Vector3(0, 9.55f + 0.85f * (1 + Mathf.Sin(clock * 2)), 0)), colour, new Color(0, 0, 0, 1)); // in step with its steam and its collars
        if (hive && !asleep) Swarm(slot, where, colour, load);
    }

    /// <summary>Small drones of the hive try their wings: one or two while it is empty, a swarm when it is loaded. Each leaves its cell, goes around and comes home.</summary>
    private void Swarm(int slot, in Transform3D where, Color colour, float load)
    {
        for (int n = 0; n < MostDrones; n++)
        {
            float starts = n / (float)MostDrones;
            if (n > 0 && load < starts) break;
            double clock = _clock / (15 + n % 4 * 2.3) + n * 0.618 + slot * 0.37;
            float round = (float)(clock - Math.Floor(clock)), way = n % 2 == 0 ? 1 : -1;
            // Its cell, and the ring in which it flies.
            int cell = (n * 7 + 3) % 18;
            float ring = cell < 6 ? 3.8f : 7.0f, around = Mathf.Tau * (cell < 6 ? cell / 6f : (cell - 6) / 12f) + 0.26f;
            var home = new Vector3(ring * Mathf.Sin(around), cell < 6 ? 8.1f : 5.1f, ring * Mathf.Cos(around));
            float flies = Mathf.SmoothStep(0.06f, 0.20f, round) * Mathf.SmoothStep(0.95f, 0.82f, round), rises = Mathf.SmoothStep(0, 0.10f, round) * Mathf.SmoothStep(1, 0.92f, round);
            if (rises <= 0.01f) continue;
            Vector3 On(float r) { float a = around + way * r * Mathf.Tau * 2, far = 8.2f + 1.6f * Mathf.Sin(r * 17 + n); return new Vector3(far * Mathf.Sin(a), 11.2f + n % 5 * 0.9f + 0.9f * Mathf.Sin(r * 23 + n * 2), far * Mathf.Cos(a)); }
            Vector3 at = (home + Vector3.Up * 2.4f * rises).Lerp(On(round), flies), next = (home + Vector3.Up * 2.4f * rises).Lerp(On(round + 0.004f), flies), goes = next - at;
            var turn = new Basis(Vector3.Up, goes.LengthSquared() > 1e-6f ? Mathf.Atan2(goes.X, goes.Z) : 0) * new Basis(Vector3.Right, 0.22f * flies) * new Basis(Vector3.Back, -0.25f * way * flies);
            _lists[(int)What.Drone].Put(new Transform3D(where.Basis * turn, where * at), colour, new Color(0, 0, (float)(_clock * 31 % Mathf.Tau), 1));
        }
    }

    private void Put(Thing[] things, int slot, in Transform3D where, Color colour, float done, bool asleep)
    {
        for (int n = 0; n < things.Length; n++)
        {
            Thing thing = things[n];
            var at = new Transform3D(where.Basis * new Basis(Vector3.Up, thing.Turn) * Basis.FromScale(Vector3.One * thing.Size), where * thing.Place);
            Color pose = new(0, 0, 0, asleep ? 0 : 1);
            if (thing.What == What.Crane) (pose.R, pose.G) = Lift(done / 13 + slot * 0.37f + n * 0.43f);
            else if (thing.What == What.Fan) pose.B = (done * 5.5f + n) % Mathf.Tau;
            else if (thing.What == What.Belt) { at.Basis *= new Basis(Vector3.Right, -thing.Steep); pose = new(done * 0.10f % 1, thing.Long, 0, asleep ? 0 : 1); }
            _lists[(int)thing.What].Put(at, colour, pose);
        }
    }

    /// <summary>One round of a crane: down for the load, up, over, down, and back.</summary>
    /// <returns>Its angle, and how deep the hook hangs in m.</returns>
    private static (float Angle, float Deep) Lift(float round)
    {
        float at = round - Mathf.Floor(round);
        float over = Mathf.SmoothStep(0.22f, 0.46f, at) - Mathf.SmoothStep(0.72f, 0.96f, at);
        float deep = Mathf.SmoothStep(0.0f, 0.10f, at) - Mathf.SmoothStep(0.12f, 0.24f, at) + Mathf.SmoothStep(0.46f, 0.57f, at) - Mathf.SmoothStep(0.60f, 0.72f, at);
        return (over * 1.9f - 0.95f, 0.6f + 2.6f * deep);
    }

    // ---- Shapes ----

    private static ArrayMesh Shape(What what)
    {
        List<Vector3> points = [], normals = [];
        List<Vector2> stuff = [], parts = [];
        const int steel = 0, side = 1, wood = 2, cloth = 3, sand = 4, black = 5, ore = 6, glow = 7;
        void Face(Vector3 a, Vector3 b, Vector3 c, Vector3 d, int of, int part, float top, float low)
        {
            Vector3 normal = (c - a).Cross(b - a).Normalized();
            foreach ((Vector3 at, float hangs) in (ReadOnlySpan<(Vector3, float)>)[(a, top), (b, top), (c, low), (a, top), (c, low), (d, low)]) { points.Add(at); normals.Add(normal); stuff.Add(new Vector2(of, 0)); parts.Add(new Vector2(part, hangs)); }
        }
        void Box(Vector3 middle, Vector3 size, int of, int part = 0, Basis? turn = null)
        {
            Basis t = turn ?? Basis.Identity;
            foreach ((Vector3 n, Vector3 u, Vector3 v) in (ReadOnlySpan<(Vector3, Vector3, Vector3)>)[(Vector3.Up, Vector3.Right, Vector3.Forward), (Vector3.Right, Vector3.Forward, Vector3.Up), (Vector3.Left, Vector3.Back, Vector3.Up), (Vector3.Back, Vector3.Right, Vector3.Up), (Vector3.Forward, Vector3.Left, Vector3.Up), (Vector3.Down, Vector3.Right, Vector3.Back)])
            {
                Vector3 h = size / 2;
                Vector3 At(int x, int y) => middle + t * ((n + u * x + v * y) * h);
                Face(At(-1, 1), At(1, 1), At(1, -1), At(-1, -1), of, part, 0, 0);
            }
        }
        void Beam(Vector3 from, Vector3 to, float thick, int of, int part = 0)
        {
            Vector3 along = (to - from).Normalized(), aside = along.Cross(Math.Abs(along.Y) > 0.9f ? Vector3.Right : Vector3.Up).Normalized();
            Box((from + to) / 2, new(thick, thick, from.DistanceTo(to)), of, part, new Basis(aside, along.Cross(aside), along));
        }
        switch (what)
        {
            case What.Crane:
                // A foot, a mast in the colour of the side, a long arm with a weight behind, a rope and a crate.
                Box(new(0, 0.2f, 0), new(1.5f, 0.4f, 1.5f), steel);
                foreach ((float x, float z) in (ReadOnlySpan<(float, float)>)[(-0.32f, -0.32f), (0.32f, -0.32f), (0.32f, 0.32f), (-0.32f, 0.32f)]) Beam(new(x, 0.4f, z), new(x, 3.5f, z), 0.10f, steel);
                for (int n = 0; n < 4; n++)
                {
                    var turned = new Basis(Vector3.Up, n * Mathf.Pi / 2);
                    for (int k = 0; k < 3; k++) Beam(turned * new Vector3(k % 2 == 0 ? -0.32f : 0.32f, 0.4f + k * 1.03f, 0.32f), turned * new Vector3(k % 2 == 0 ? 0.32f : -0.32f, 1.43f + k * 1.03f, 0.32f), 0.06f, steel);
                }
                Box(new(0, 3.9f, 0), new(1.1f, 0.9f, 1.2f), side, 1);
                Box(new(0, 4.0f, 0.62f), new(0.8f, 0.5f, 0.06f), black, 1);
                // The arm: three bars and what holds them together, thinner to its end, and two ropes from the top of the mast.
                Vector3 On(int bar, float at) => new((bar - 1) * Mathf.Lerp(0.30f, 0.12f, at), Mathf.Lerp(4.25f, 4.72f, at) + (bar == 1 ? Mathf.Lerp(0.50f, 0.18f, at) : 0), Mathf.Lerp(0.5f, 5.35f, at));
                for (int bar = 0; bar < 3; bar++) Beam(On(bar, 0), On(bar, 1), 0.09f, bar == 1 ? side : steel, 1);
                for (int n = 0; n < 6; n++) foreach (int bar in (ReadOnlySpan<int>)[0, 2]) { Beam(On(bar, n / 6f), On(1, (n + 0.5f) / 6), 0.05f, steel, 1); Beam(On(1, (n + 0.5f) / 6), On(bar, (n + 1) / 6f), 0.05f, steel, 1); }
                Beam(new(0, 6.2f, 0.4f), On(1, 0.92f), 0.04f, black, 1);
                Beam(new(0, 6.2f, 0.4f), new(0, 4.5f, -1.7f), 0.04f, black, 1);
                Box(new(0, 4.1f, -1.5f), new(1.0f, 0.8f, 0.9f), steel, 1);
                Box(new(0, 5.3f, 0.4f), new(0.14f, 1.9f, 0.14f), steel, 1);
                foreach (float x in (ReadOnlySpan<float>)[-0.05f, 0.05f]) Face(new(x - 0.05f, 4.7f, 5.1f), new(x + 0.05f, 4.7f, 5.1f), new(x + 0.05f, 4.7f, 5.1f), new(x - 0.05f, 4.7f, 5.1f), black, 3, 0, 1);
                Box(new(0, 4.15f, 5.1f), new(1.35f, 1.0f, 1.35f), wood, 2);
                Box(new(0, 4.15f, 5.1f), new(1.42f, 0.16f, 1.42f), steel, 2);
                break;
            case What.Fan:
                for (int n = 0; n < 4; n++) Box(new Basis(Vector3.Up, n * Mathf.Pi / 2) * new Vector3(0, 0.25f, 1.05f), new(2.1f, 0.5f, 0.12f), steel, 0, new Basis(Vector3.Up, n * Mathf.Pi / 2));
                Box(new(0, 0.06f, 0), new(2, 0.1f, 2), black);
                for (int n = 0; n < 4; n++) { var turn = new Basis(Vector3.Up, n * Mathf.Pi / 2); Box(turn * new Vector3(0, 0.36f, 0.5f), new(0.42f, 0.05f, 0.84f), steel, 5, turn * new Basis(Vector3.Back, 0.35f)); }
                Box(new(0, 0.38f, 0), new(0.3f, 0.14f, 0.3f), side, 5);
                break;
            case What.Laundry:
                foreach (float x in (ReadOnlySpan<float>)[-2.9f, 2.9f]) Box(new(x, 1.1f, 0), new(0.12f, 2.2f, 0.12f), wood);
                Box(new(0, 2.1f, 0), new(5.8f, 0.04f, 0.04f), black);
                for (int n = 0; n < 6; n++)
                {
                    float x = -2.3f + n * 0.92f, wide = n % 3 == 1 ? 0.72f : 0.5f, long_ = n % 3 == 1 ? 1.5f : n % 3 == 0 ? 0.9f : 1.15f;
                    int of = n == 2 ? side : n % 2 == 0 ? cloth : sand;
                    for (int s = 0; s < 3; s++) Face(new(x - wide / 2, 2.1f - long_ * s / 3, 0), new(x + wide / 2, 2.1f - long_ * s / 3, 0), new(x + wide / 2, 2.1f - long_ * (s + 1) / 3, 0), new(x - wide / 2, 2.1f - long_ * (s + 1) / 3, 0), of, 4, s / 3f, (s + 1) / 3f);
                }
                break;
            case What.Belt:
                // Lumps of ore, one behind the other. The shader carries them along: UV2.y says how far each is when the clock begins.
                for (int n = 0; n < 15; n++)
                {
                    float share = n / 15f, large = 0.25f + 0.13f * (n * 7 % 5) / 4f;
                    int from = points.Count;
                    Box(new(-0.28f, large * 0.5f, 0), new(large * 1.5f, large * 1.2f, large * 1.6f), n % 4 == 1 ? glow : ore, 7, new Basis(new Vector3(0.4f, 1, 0.2f).Normalized(), n * 1.3f));
                    Box(new(0.30f, large * 0.45f, 0.22f), new(large * 1.3f, large, large * 1.2f), ore, 7, new Basis(new Vector3(0.1f, 1, 0.5f).Normalized(), n * 2.1f));
                    for (int k = from; k < points.Count; k++) parts[k] = new Vector2(7, share);
                }
                break;
            case What.Drone:
                Box(new(0, 0, 0), new(0.34f, 0.22f, 0.62f), side);
                Box(new(0, 0.02f, 0.30f), new(0.20f, 0.14f, 0.16f), black);
                foreach (float turn in (ReadOnlySpan<float>)[Mathf.Pi / 4, -Mathf.Pi / 4]) Box(new(0, 0.06f, 0), new(0.08f, 0.06f, 1.5f), steel, 0, new Basis(Vector3.Up, turn));
                foreach ((float x, float z) in (ReadOnlySpan<(float, float)>)[(0.53f, 0.53f), (-0.53f, 0.53f), (-0.53f, -0.53f), (0.53f, -0.53f)]) Box(new(x, 0.14f, z), new(0.60f, 0.02f, 0.60f), sand, 0, new Basis(Vector3.Up, 0.4f));
                break;
            case What.Piston:
                // The rod of a pump with its heavy head. It comes up out of the tank and goes down again.
                foreach (float turn in (ReadOnlySpan<float>)[0, Mathf.Pi / 4])
                {
                    var t = new Basis(Vector3.Up, turn);
                    Box(new(0, -0.6f, 0), new(0.46f, 2.6f, 0.46f), steel, 0, t);
                    Box(new(0, 0.72f, 0), new(1.24f, 0.42f, 1.24f), black, 0, t);
                    Box(new(0, 1.05f, 0), new(0.96f, 0.26f, 0.96f), side, 0, t);
                }
                break;
            case What.Beacon:
                Box(new(0, 0.5f, 0), new(0.10f, 1, 0.10f), steel);
                foreach (float turn in (ReadOnlySpan<float>)[0, Mathf.Pi / 4]) Box(new(0, 1.08f, 0), new(0.20f, 0.26f, 0.20f), black, 6, new Basis(Vector3.Up, turn));
                Box(new(0, 1.24f, 0), new(0.30f, 0.05f, 0.30f), steel);
                break;
        }
        var data = new Godot.Collections.Array();
        data.Resize((int)Mesh.ArrayType.Max);
        (data[(int)Mesh.ArrayType.Vertex], data[(int)Mesh.ArrayType.Normal], data[(int)Mesh.ArrayType.TexUV], data[(int)Mesh.ArrayType.TexUV2]) = (points.ToArray(), normals.ToArray(), stuff.ToArray(), parts.ToArray());
        var mesh = new ArrayMesh();
        Handed.Surface(mesh, data);
        return mesh;
    }
}
