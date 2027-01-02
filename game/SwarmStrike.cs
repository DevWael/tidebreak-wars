using Godot;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

/// <summary>The Thousand Wings: drones rise from their hive, circle over an area like birds, and dive one after the other.</summary>
public sealed partial class SwarmStrike(Terrain terrain, Effects effects) : StrikeLook(terrain, effects)
{
    private const float Height = 24, Size = 4.6f;
    private sealed class Wing { public Vector3 Place, Way = Vector3.Forward; public float Bank; public bool Seen; }
    private readonly Dictionary<int, Wing> _wings = [];
    private MultiMesh? _drones;
    private const float Stands = 80; // s: so long the wrecks stand where they went in
    private readonly List<(Vector3 Foot, Vector3 Way, float Since)> _fallen = [];
    private MultiMesh? _wrecks;
    private int _landed;

    /// <summary>A flying wing of 2 m with a thick body, a bent rear edge, a propeller behind it and two fins, nose along +z. Its colours are in its corners: pale edges, so that one sees its form from above.</summary>
    private static ArrayMesh Shape()
    {
        var points = new List<Vector3>();
        var colours = new List<Color>();
        void Leaf(Vector3 a, Vector3 b, Vector3 c, Color colour) { points.AddRange([a, b, c, a, c, b]); for (int n = 0; n < 6; n++) colours.Add(colour); }
        Color skin = new(0.105f, 0.120f, 0.135f), light = new(0.33f, 0.35f, 0.36f), dark = new(0.035f, 0.038f, 0.042f), mark = new(0.75f, 0.14f, 0.05f);
        foreach (int to in (ReadOnlySpan<int>)[-1, 1])
        {
            Vector3 At(float x, float y, float z) => new(x * to, y, z);
            Vector3 nose = At(0, 0.02f, 1.25f), root = At(0.20f, 0.10f, 0.62f), tip = At(1.22f, 0.05f, -0.62f), rear = At(1.02f, 0.04f, -0.86f), bend = At(0.42f, 0.07f, -0.40f), tail = At(0.13f, 0.08f, -0.62f), top = At(0, 0.30f, 0.12f), end = At(0, 0.17f, -0.66f);
            Vector3 inner = At(0.36f, 0.09f, 0.36f), outer = At(1.10f, 0.055f, -0.58f); // where the pale front edge ends
            Leaf(nose, root, top, skin); Leaf(root, tail, top, skin); Leaf(tail, end, top, dark);
            Leaf(root, tip, inner, light); Leaf(inner, tip, outer, light);
            Leaf(root, inner, bend, skin); Leaf(root, bend, tail, skin); Leaf(inner, outer, bend, skin); Leaf(outer, rear, bend, dark); Leaf(outer, tip, rear, mark);
            Vector3 fin = At(0.98f, 0.05f, -0.52f); Leaf(fin, rear, rear + Vector3.Up * 0.34f, light);
            Leaf(nose, At(0, -0.16f, 0), root, dark); Leaf(root, At(0, -0.16f, 0), tail, dark);
            Leaf(At(0, 0.12f, -0.72f), At(0.30f, 0.14f, -0.74f), At(0.30f, 0.05f, -0.74f), light);
        }
        var data = new Godot.Collections.Array();
        data.Resize((int)Mesh.ArrayType.Max);
        data[(int)Mesh.ArrayType.Vertex] = points.ToArray();
        data[(int)Mesh.ArrayType.Color] = colours.ToArray();
        data[(int)Mesh.ArrayType.Normal] = Enumerable.Range(0, points.Count / 3).SelectMany(n => Enumerable.Repeat((points[n * 3 + 2] - points[n * 3]).Cross(points[n * 3 + 1] - points[n * 3]).Normalized(), 3)).ToArray();
        var mesh = new ArrayMesh();
        Handed.Surface(mesh, data);
        mesh.SurfaceSetMaterial(0, new StandardMaterial3D { VertexColorUseAsAlbedo = true, Roughness = 0.45f, Metallic = 0.2f });
        // Its engine: a thin tongue of light behind it, so that one can follow each of them, at night too.
        var flame = new Godot.Collections.Array();
        flame.Resize((int)Mesh.ArrayType.Max);
        Vector3 middle = new(0, 0.05f, -0.6f), far = new(0, 0.05f, -3.4f);
        Color bright = new(1f, 0.30f, 0.05f), none = new(0, 0, 0);
        flame[(int)Mesh.ArrayType.Vertex] = new Vector3[] { middle + Vector3.Right * 0.13f, middle + Vector3.Left * 0.13f, far, middle + Vector3.Up * 0.11f, middle + Vector3.Down * 0.11f, far };
        flame[(int)Mesh.ArrayType.Color] = new[] { bright, bright, none, bright, bright, none };
        Handed.Surface(mesh, flame);
        mesh.SurfaceSetMaterial(1, new StandardMaterial3D { ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded, BlendMode = BaseMaterial3D.BlendModeEnum.Add, VertexColorUseAsAlbedo = true, CullMode = BaseMaterial3D.CullModeEnum.Disabled, DisableReceiveShadows = true });
        return mesh;
    }

    public override bool Draw(StrikeState strike, bool over, in Moment at)
    {
        Flash = Shake = Hush = Dazzle = 0;
        if (_drones == null)
        {
            _drones = new MultiMesh { TransformFormat = MultiMesh.TransformFormatEnum.Transform3D, Mesh = Shape(), InstanceCount = strike.Power.Shots, VisibleInstanceCount = 0 };
            AddChild(new MultiMeshInstance3D { Multimesh = _drones, CustomAabb = Landscape.Field(Terrain.Land, new Vector3(-300, -50, -300), new Vector3(1400, 400, 1400)) });
        }
        ShowFallen(at.Now);
        float age = at.Now - Seconds(strike.Start), warning = Seconds(strike.Power.Warning);
        Opens = !over && age < 9;
        foreach (Wing wing in _wings.Values) wing.Seen = false;
        int shown = 0;
        Vector3 home = strike.Home with { Y = Terrain.Land.HeightAt(strike.Home.X, strike.Home.Z) + 5 };
        foreach (Hunter hunter in over ? [] : strike.Hunters)
        {
            var goal = new Vector3(hunter.X / 1000f, 0, hunter.Y / 1000f);
            float ground = Math.Max(Terrain.Land.HeightAt(goal.X, goal.Z), at.Level), own = hunter.Turn / 1000f;
            goal.Y = ground + Height * (0.7f + 0.6f * own) + 1.5f * Mathf.Sin(at.Now * 1.7f + hunter.Number);
            bool dives = hunter.Target >= 0;
            if (dives) goal.Y = ground + 1.5f;
            if (age < warning)
            {
                // From the hive to the area, in a long flock that wavers.
                float part = Mathf.Clamp((age - 1 - 3.5f * own) / (warning - 5), 0, 1);
                if (part <= 0) continue;
                Vector3 waver = new Vector3(Mathf.Sin(age * 1.9f + hunter.Number * 1.3f), 0.5f * Mathf.Sin(age * 2.7f + hunter.Number), Mathf.Cos(age * 1.6f + hunter.Number * 0.7f)) * 5 * Mathf.Sin(part * Mathf.Pi);
                goal = home.Lerp(goal, part) with { Y = Mathf.Lerp(home.Y, goal.Y, Mathf.SmoothStep(0, 0.2f, part)) } + waver;
            }
            if (!_wings.TryGetValue(hunter.Number, out Wing? wing)) _wings[hunter.Number] = wing = new Wing { Place = goal };
            wing.Seen = true;
            Vector3 before = wing.Place;
            // Downwards it is not faster than a dive.
            Vector3 next = before.DistanceTo(goal) > 60 ? goal : before.Lerp(goal, 1 - Mathf.Exp(-at.Delta * 8));
            if (dives) next.Y = Mathf.MoveToward(before.Y, goal.Y, at.Delta * 26);
            wing.Place = next;
            Vector3 way = next - before;
            if (way.Length() > at.Delta * 1.5f && at.Delta > 0)
            {
                way = wing.Way.Lerp(way.Normalized(), Math.Min(1, at.Delta * 9)).Normalized();
                wing.Bank = Mathf.Lerp(wing.Bank, Mathf.Clamp(wing.Way.Cross(way).Y * 14, -0.9f, 0.9f), Math.Min(1, at.Delta * 6));
                if (way.IsFinite() && way.LengthSquared() > 0.5f) wing.Way = way;
            }
            Basis turn = Basis.LookingAt(-wing.Way, Math.Abs(wing.Way.Y) > 0.98f ? Vector3.Forward : Vector3.Up) * new Basis(Vector3.Back, -wing.Bank);
            // Each has a red light at its tail that beats, one after the other: so the flock is seen as one thing that is awake.
            float beat = Mathf.PosMod(at.Now * 1.1f + own, 1);
            if (beat < 0.4f || dives) Effects.Glow(wing.Place - wing.Way * 2.5f, dives ? 4.5f : 3.2f, new Color(1.7f, 0.22f, 0.10f), 0.05f);
            // One that dives draws a line of smoke down the sky, so the eye follows it to where it hits.
            if (dives) Effects.Trace(wing.Place, wing.Way, 26, 1.8f, at.Delta);
            _drones.SetInstanceTransform(shown++, new Transform3D(turn.Scaled(Vector3.One * Size), wing.Place));
        }
        _drones.VisibleInstanceCount = shown;
        // Who is gone and has hit nothing was shot down.
        foreach ((int number, Wing wing) in _wings.Where(w => !w.Value.Seen).ToList())
        {
            _wings.Remove(number);
            if (!over && wing.Place.Y > Math.Max(Terrain.Land.HeightAt(wing.Place.X, wing.Place.Z), at.Level) + 7) Effects.Burst(wing.Place);
        }
        for (; _landed < strike.Landed.Length; _landed++)
        {
            Hit hit = strike.Landed[_landed];
            if (at.Now - Seconds(hit.Tick) > 0.6f) continue;
            var place = new Vector3(hit.X / 1000f, Math.Max(Terrain.Land.HeightAt(hit.X / 1000f, hit.Y / 1000f), at.Level) + 1, hit.Y / 1000f);
            Effects.Explode(place, 1.9f);
            Plumes.Ball(place + Vector3.Up * 2, 3.2f);
            Effects.Glow(place + Vector3.Up * 2, 17, new Color(1.4f, 0.85f, 0.4f), 0.28f);
            Shock.Send(place, 0.035f);
            if (place.Y > at.Level + 1.2f)
            {
                Terrain.Trails.Stain(place, 5, false, 235);
                Marks.Burn(StrikeMarks.Kind.Heat, place, 4.5f, at.Now, 14);
                Terrain.Scenery?.Fell(place, 7, true, 0.2f);
                if (_landed % 3 == 0) Plumes.Fire(place, 1.5f, 24);
                // It stands on its nose where it hit, like an arrow, and a thread of smoke goes up from it.
                if (_landed % 2 == 0)
                {
                    float turn = _landed * 2.4f;
                    _fallen.Add((place, new Vector3(Mathf.Sin(turn) * 0.55f, -1, Mathf.Cos(turn) * 0.55f).Normalized(), at.Now));
                    Plumes.Pillar(place + Vector3.Up * 2, 0.8f, 45, 0.8f, 1, 3);
                }
                Plumes.Chip(place + Vector3.Up, new Vector3(GD.Randf() * 6 - 3, 7, GD.Randf() * 6 - 3), new Vector3(3.2f, 0.22f, 2.2f), new Color(0.05f, 0.055f, 0.06f), 90, form: Plumes.Form.Plate);
            }
        }
        // Under the flock it gets a little darker.
        float near = Nearness(strike.At, at.Focus, 260);
        Dazzle = over ? 0 : 0.34f * near * Mathf.SmoothStep(warning - 6, warning, age);
        if (strike.Landed.Length > 0) Shake = 0.8f * near * Mathf.Exp((Seconds(strike.Landed[^1].Tick) - at.Now) / 0.2f);
        return !over || _fallen.Count > 0 && at.Now - _fallen[^1].Since < Stands;
    }

    private void ShowFallen(float now)
    {
        if (_fallen.Count == 0) return;
        if (_wrecks == null)
        {
            var burnt = new StandardMaterial3D { AlbedoColor = new Color("2b2d30"), Roughness = 0.8f, Metallic = 0.3f, CullMode = BaseMaterial3D.CullModeEnum.Disabled };
            ArrayMesh shape = Shape(), body = new();
            Handed.Surface(body, shape.SurfaceGetArrays(0)); // without its flame
            body.SurfaceSetMaterial(0, burnt);
            _wrecks = new MultiMesh { TransformFormat = MultiMesh.TransformFormatEnum.Transform3D, Mesh = body, InstanceCount = 40, VisibleInstanceCount = 0 };
            AddChild(new MultiMeshInstance3D { Multimesh = _wrecks, CustomAabb = Landscape.Field(Terrain.Land, new Vector3(-20, -50, -20), new Vector3(700, 200, 700)) });
        }
        int count = Math.Min(40, _fallen.Count);
        for (int n = 0; n < count; n++)
        {
            (Vector3 foot, Vector3 way, float since) = _fallen[n];
            float sinks = 11 * Mathf.SmoothStep(Stands - 9, Stands, now - since);
            _wrecks.SetInstanceTransform(n, new Transform3D(Basis.LookingAt(-way, Vector3.Right).Scaled(Vector3.One * 5.4f), foot - way * (2.6f - sinks)));
        }
        _wrecks.VisibleInstanceCount = count;
    }
}
