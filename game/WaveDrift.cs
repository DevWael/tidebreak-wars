using Godot;

namespace TidebreakWars.Game;

/// <summary>
/// What the wall of water carries along: trunks, planks and crates that tumble in its face. It leaves them behind one after
/// another, on wet ground. It also presses down the trees that it reaches.
/// </summary>
public sealed partial class WaveDrift : MultiMeshInstance3D
{
    private const int Most = 110;
    private readonly record struct Thing(float Across, float Behind, float Left, float Turn, Vector3 Size, float Spin);
    private readonly Thing[] _things = new Thing[Most];
    private readonly Vector3[] _lies = new Vector3[Most];
    private readonly Terrain _terrain;
    private float _wetted;

    public WaveDrift(Terrain terrain, int seed, float length, float half)
    {
        _terrain = terrain;
        var wood = new StandardMaterial3D { VertexColorUseAsAlbedo = true, VertexColorIsSrgb = true, Roughness = 0.85f };
        Multimesh = new MultiMesh { TransformFormat = MultiMesh.TransformFormatEnum.Transform3D, UseColors = true, Mesh = new BoxMesh { Size = Vector3.One, Material = wood }, InstanceCount = Most, VisibleInstanceCount = 0 };
        CustomAabb = Landscape.Field(terrain.Land, new Vector3(-50, -20, -50), new Vector3(740, 80, 676));
        var dice = new Random(seed);
        Color[] colours = [new("5a4430"), new("7b6245"), new("8d8272"), new("41362b"), new("93543a")];
        for (int n = 0; n < Most; n++)
        {
            float luck = dice.NextSingle();
            Vector3 size = luck < 0.45f ? new Vector3(0.55f, 0.55f, 4 + 4 * dice.NextSingle()) : luck < 0.8f ? new Vector3(1.1f, 0.18f, 3 + 2 * dice.NextSingle()) : Vector3.One * (1.2f + 0.8f * dice.NextSingle());
            size *= 1.45f;
            float behind = dice.NextSingle() * 9;
            _things[n] = new Thing((dice.NextSingle() * 2 - 1) * (half - 8), behind, Math.Min(length - behind - 3, length * (0.12f + 0.95f * Mathf.Sqrt(dice.NextSingle()))), dice.NextSingle() * Mathf.Tau, size, 0.8f + 1.6f * dice.NextSingle());
            _lies[n] = Vector3.Inf;
            Multimesh.SetInstanceColor(n, colours[dice.Next(colours.Length)] * (0.8f + 0.4f * dice.NextSingle()));
        }
    }

    /// <param name="stop">How far high ground lets the wave run, for a place across it.</param>
    /// <param name="fade">1 while all of it is there, 0 when it is gone.</param>
    public void Show(Vector3 from, Vector3 way, Vector3 side, float half, float run, float high, float level, float now, float fade, Snapshot world, Func<float, float> stop)
    {
        int shown = 0;
        for (int n = 0; n < Most; n++)
        {
            Thing thing = _things[n];
            float ends = Math.Min(thing.Left, stop(thing.Across) - 2);
            bool left = run >= ends + thing.Behind;
            Vector3 place;
            Basis turned;
            if (left)
            {
                if (_lies[n] == Vector3.Inf)
                {
                    place = from + way * ends + side * thing.Across;
                    _lies[n] = place with { Y = _terrain.Land.HeightAt(place.X, place.Z) + thing.Size.Y * 0.35f };
                }
                place = _lies[n];
                turned = new Basis(Vector3.Up, thing.Turn) * new Basis(Vector3.Back, 0.15f * Mathf.Sin(thing.Turn * 5));
                // What floats goes up and down.
                if (place.Y < level) { place.Y = level - 0.1f + 0.12f * Mathf.Sin(now * 1.3f + thing.Turn); turned = new Basis(Vector3.Right, 0.08f * Mathf.Sin(now * 1.1f + thing.Turn)) * turned; }
            }
            else
            {
                // It is lifted up the face of the wave, falls over the crest and is caught again.
                float round = now * thing.Spin * 0.55f + thing.Turn, lifted = 0.5f + 0.5f * Mathf.Sin(round);
                place = from + way * (run - 1.5f - 6 * lifted * lifted) + side * (thing.Across + 1.5f * Mathf.Sin(round * 0.7f));
                float ground = _terrain.Land.HeightAt(place.X, place.Z);
                place.Y = Math.Max(level, ground) + 0.3f + Math.Max(0, Math.Max(high, 2.2f) * (0.25f + 0.80f * lifted) - Math.Max(0, ground - level) * 0.8f);
                turned = new Basis(Vector3.Up, thing.Turn + round * 0.3f) * new Basis(Vector3.Right, round * 1.4f);
                if (high < 0.8f) { Hide(n); continue; }
            }
            if (!world.Knows(place)) { Hide(n); continue; }
            Multimesh.SetInstanceTransform(n, new Transform3D(turned * Basis.FromScale(thing.Size * Math.Max(fade, 0.001f)), place));
            shown = n + 1;
        }
        void Hide(int n) => Multimesh.SetInstanceTransform(n, new Transform3D(Basis.FromScale(Vector3.One * 0.001f), new Vector3(0, -50, 0)));
        Multimesh.VisibleInstanceCount = fade <= 0 ? 0 : shown;
        if (high < 0.8f) return;
        for (; _wetted < run; _wetted += 5)
        {
            for (float across = -half + 4; across < half - 3; across += 7)
            {
                if (_wetted > stop(across) - 2) continue;
                Vector3 place = from + way * _wetted + side * (across + 2 * Mathf.Sin(_wetted));
                if (_terrain.Land.HeightAt(place.X, place.Z) > level) _terrain.Trails.Stain(place, 5.5f, false, 190);
            }
            _terrain.Scenery?.Sweep(from + way * _wetted, way, half - 4, 5, level + high);
        }
    }
}
