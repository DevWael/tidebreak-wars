using Godot;

namespace TidebreakWars.Game;

/// <summary>
/// Draws <see cref="SeaFloor"/>: at most one call for each kind and level, only for what is in view, and nothing where the sea is so deep that one does not see
/// through it. The lists are made anew when the camera has moved some metres, not in every picture.
/// </summary>
public sealed partial class SeaFloorView : Node3D
{
    private const float Through = 3.4f;     // m: the sea lets nothing through that lies deeper. See ground.gdshader
    private const float Near = 95, Small = 135, Last = 560; // m from the camera: fine shapes, small things, everything
    private static readonly float[] Share = [0, 0.55f, 1]; // of the setting Scenery
    private readonly Landscape _land;
    private readonly Throng[] _near, _far;
    private readonly ShaderMaterial _paint = new() { Shader = GD.Load<Shader>("res://seabed.gdshader") };
    private readonly ShaderMaterial _carpet = new() { Shader = GD.Load<Shader>("res://weed_carpet.gdshader"), RenderPriority = -4 }; // before the water
    private const float Leaves = 34; // m: from further away single leaves are only a flicker
    private SeaFloor? _floor;
    private (Vector3 Eye, Vector3 Ahead, float Level, float Share, int Clear, bool Dives)? _made;
    private int _young = Tuning;
    private const int Tuning = 12;          // pictures in which the graphics card gets its shaders ready
    /// <summary>What must stay free: vents, salvage and buildings. x, z and how wide.</summary>
    public List<Vector3> Clear { get; } = [];
    private int _clearKey;
    public int Drawn { get; private set; }
    public int Triangles { get; private set; }
    public double Cost { get; private set; } // ms, the last time that the lists were made

    public SeaFloorView(Landscape land)
    {
        _land = land;
        _carpet.Tell("tone", SeaFloor.ClimateOf(land.Id) switch { SeaClimate.Fire => new Vector3(0.36f, 0.42f, 0.42f), SeaClimate.Cold => new Vector3(0.80f, 0.82f, 0.85f), SeaClimate.Desert => new Vector3(1.45f, 1.30f, 1.05f), _ => new Vector3(0.85f, 0.9f, 0.85f) });
        int kinds = Enum.GetValues<SeaKind>().Length;
        Aabb field = new(new Vector3(-100, -50, -100), new Vector3(land.MapWide + 200, 120, land.MapHigh + 200));
        (_near, _far) = (new Throng[kinds], new Throng[kinds]);
        foreach (SeaKind kind in Enum.GetValues<SeaKind>())
        {
            bool dark = kind is SeaKind.Brain or SeaKind.Table or SeaKind.Staghorn or SeaKind.Basalt or SeaKind.Ribs or SeaKind.Stones or SeaKind.Smoker;
            _near[(int)kind] = Throng.Under(this, SeaShapes.Of(kind, true), _paint, field, dark ? GeometryInstance3D.ShadowCastingSetting.On : GeometryInstance3D.ShadowCastingSetting.Off);
            _far[(int)kind] = Throng.Under(this, SeaShapes.Of(kind, false), SeaShapes.IsCarpet(kind) ? _carpet : _paint, field, GeometryInstance3D.ShadowCastingSetting.Off);
        }
    }

    public ShaderMaterial Paint => _paint;

    /// <summary>Something new must stay free, or something is free again.</summary>
    public void Freed() => _clearKey++;

    /// <param name="dives">The camera is under water: then one sees everything around it, however deep it lies.</param>
    public void Show(Camera3D camera, float level, bool dives)
    {
        if (_floor == null) { if (_land.Floor.Value is { IsCompletedSuccessfully: true } done) _floor = done.Result; else return; }
        float share = Easing.Scenery(Share);
        Vector3 eye = camera.GlobalPosition, ahead = -camera.GlobalBasis.Z;
        bool same = _made is { } old && old.Dives == dives && Math.Abs(old.Level - level) < 0.12f && old.Share == share && old.Clear == _clearKey && old.Ahead.Dot(ahead) > 0.9994f && old.Eye.DistanceTo(eye) < (dives ? 2.5f : 3 + 0.03f * eye.Y);
        if (same && _young <= 0) return;
        if (_young > 0) _young--;
        long start = System.Diagnostics.Stopwatch.GetTimestamp();
        _made = (eye, ahead, level, share, _clearKey, dives);
        foreach (Throng one in _near) one.Begin();
        foreach (Throng one in _far) one.Begin();
        (Drawn, Triangles) = (0, 0);
        if (share > 0) Gather(camera, eye, level, share, dives);
        foreach (Throng one in _near) one.End();
        foreach (Throng one in _far) one.End();
        Cost = System.Diagnostics.Stopwatch.GetElapsedTime(start).TotalMilliseconds;
    }

    private readonly List<Vector3> _clearHere = [];

    private void Gather(Camera3D camera, Vector3 eye, float level, float share, bool dives)
    {
        Span<Plane> edges = stackalloc Plane[6];
        edges = edges[..Edges.Of(camera, edges)];
        const float half = SeaFloor.Cell / 2f;
        float reach = dives ? 130 : Last;
        int x0 = Math.Max(0, (int)((eye.X - reach) / SeaFloor.Cell)), x1 = Math.Min(_floor!.Across - 1, (int)((eye.X + reach) / SeaFloor.Cell)), z0 = Math.Max(0, (int)((eye.Z - reach) / SeaFloor.Cell)), z1 = Math.Min(_floor.Down - 1, (int)((eye.Z + reach) / SeaFloor.Cell));
        for (int z = z0; z <= z1; z++)
            for (int x = x0; x <= x1; x++)
            {
                ReadOnlySpan<SeaFloor.Item> all = _floor.At(x, z);
                if (all.Length == 0) continue;
                var middle = new Vector3(x * SeaFloor.Cell + half, all[0].Place.Y, z * SeaFloor.Cell + half);
                float far = middle.DistanceTo(eye);
                if (far > reach + half) continue;
                bool out_ = false;
                foreach (Plane edge in edges) out_ |= edge.DistanceTo(middle) > half * 1.6f + 6; // some metres more, for the way until the next time
                if (out_) continue;
                _clearHere.Clear();
                foreach (Vector3 free in Clear) if (Math.Abs(free.X - middle.X) < half + free.Z && Math.Abs(free.Y - middle.Z) < half + free.Z) _clearHere.Add(free);
                // The first ones of a square are the largest. From far away the last ones are smaller than a point.
                int most = (int)Math.Ceiling(all.Length * share * (far > 260 ? Mathf.Lerp(1, 0.35f, Math.Min(1, (far - 260) / 260)) : 1));
                for (int n = 0; n < most; n++)
                {
                    ref readonly SeaFloor.Item one = ref all[n];
                    if (!dives && level - one.Place.Y > Through) continue;
                    float away = one.Place.DistanceTo(eye), high = SeaShapes.HeightOf(one.Kind) * one.Size;
                    if (high < 0.33f && away > Small && one.Kind is not (SeaKind.Crust or SeaKind.Mussels)) continue;
                    bool free = true;
                    foreach (Vector3 clear in _clearHere) free &= (one.Place.X - clear.X) * (one.Place.X - clear.X) + (one.Place.Z - clear.Y) * (one.Place.Z - clear.Y) > clear.Z * clear.Z;
                    if (!free) continue;
                    bool carpet = SeaShapes.IsCarpet(one.Kind), fine = away < (dives ? carpet ? 48 : 34 : carpet ? Leaves : Near) * (0.6f + 0.4f * Math.Min(2.5f, high));
                    (fine ? _near : _far)[(int)one.Kind].Put(new Transform3D(new Basis(Vector3.Up, one.Turn).Scaled(Vector3.One * one.Size), one.Place), Colors.White, new Color(one.Luck, one.Size, high, 0));
                    Drawn++;
                    Triangles += SeaShapes.TrianglesOf(one.Kind, fine);
                }
            }
    }
}
