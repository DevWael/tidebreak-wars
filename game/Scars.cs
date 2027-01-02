using Godot;

namespace TidebreakWars.Game;

/// <summary>
/// What explosions leave in the ground: craters and burnt earth. Only for the eye. All of them are one drawing: scar.gdshader. There
/// are never more than the limits below; when one more comes, the oldest fades. The sea fills craters and makes them softer each time,
/// until nothing is left, and it washes burnt earth away.
/// </summary>
public sealed partial class Scars : Node3D
{
    private const int Craters = 160, Burns = 70, Numbers = 20; // Numbers of each in the list: its place (12), its look (4), its state (4)
    private const float Leaves = 2.5f, Soft = 210, Dries = 150, Washed = 14; // s: to fade, under water until it is gone, for a puddle, for burnt earth
    private static readonly float[] Share = [0.4f, 0.7f, 1]; // of the limits, for each step of the setting Effects

    private sealed class Scar
    {
        public bool Burnt;
        public Vector3 Place; // on the ground
        public float Radius, Age, Seed, Lasts, Water, Soft, Leaving;
    }

    private readonly List<Scar> _craters = [], _burns = [];
    private readonly Terrain _terrain;
    private readonly Effects _effects;
    private readonly MultiMesh _draw;
    private readonly ShaderMaterial _paint = new() { Shader = GD.Load<Shader>("res://scar.gdshader"), RenderPriority = -1 }; // before the sea, which lies over it
    private readonly float[] _list = new float[(Craters + Burns) * Numbers];
    private readonly Random _random = new(11);
    private float _now;

    public int Count => _craters.Count + _burns.Count;

    public Scars(Terrain terrain, Effects effects)
    {
        (_terrain, _effects) = (terrain, effects);
        terrain.Teach(_paint);
        _paint.Tell("land_colour", terrain.GroundPaint.GetShaderParameter(Telling.Name("land_colour")));
        _paint.Tell("lumps_map", Effects.LumpsMap);
        _draw = new MultiMesh { TransformFormat = MultiMesh.TransformFormatEnum.Transform3D, UseColors = true, UseCustomData = true, Mesh = new PlaneMesh { Size = new Vector2(2, 2), SubdivideWidth = 13, SubdivideDepth = 13, Material = _paint }, InstanceCount = Craters + Burns, VisibleInstanceCount = 0 };
        AddChild(new MultiMeshInstance3D { Multimesh = _draw, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off, CustomAabb = Landscape.Field(terrain.Land, new Vector3(-50, -20, -50), new Vector3(740, 120, 740)) });
    }

    private float Limit(int most) => most * Share[Video.Get(Setting.Effects)];

    /// <summary>A hole in the ground.</summary>
    /// <param name="radius">Of its rim, in m. The thrown earth flies about as far again. Under 1.4 it is only a dark pock.</param>
    public void Crater(Vector3 place, float radius)
    {
        radius = Math.Clamp(radius, 0.6f, 16);
        // Into an old hole: that one is new again, and a little larger.
        if (_craters.Find(c => c.Leaving <= 0 && c.Radius >= radius * 0.8f && Flat(c.Place, place) < c.Radius * 0.7f) is { } old)
        {
            (old.Age, old.Soft) = (Math.Min(old.Age, 4), old.Soft * 0.4f);
            if (radius > old.Radius * 0.7f) old.Radius = Math.Min(16, Math.Max(old.Radius, radius) * 1.03f);
            return;
        }
        Add(_craters, new Scar { Radius = radius, Lasts = float.MaxValue }, place, Craters);
    }

    /// <summary>Burnt earth: it glows for some seconds, then it is black, then ash. Snow melts around it.</summary>
    public void Burn(Vector3 place, float radius, float seconds)
    {
        radius = Math.Clamp(radius, 1, 40);
        if (_terrain.Land.HeightAt(place.X, place.Z) < _level - 0.2f) return;
        _terrain.Scenery?.Singe(place, radius * 1.5f + 3); // what stands beside it dries
        if (_burns.Find(b => b.Leaving <= 0 && b.Radius >= radius * 0.7f && Flat(b.Place, place) < b.Radius * 0.45f) is { } old)
        {
            (old.Age, old.Radius, old.Lasts) = (Math.Min(old.Age, 1.2f), Math.Max(old.Radius, radius), Math.Max(old.Lasts - old.Age, seconds));
            return;
        }
        // Where much has burnt already each new place is smaller and heals sooner, or the whole field is black and hides who stands on it.
        int near = _burns.Count(b => b.Leaving <= 0 && Flat(b.Place, place) < 26);
        if (near > 2) (radius, seconds) = (radius * 0.75f, seconds * 3 / (near + 1));
        Add(_burns, new Scar { Burnt = true, Radius = radius, Lasts = Math.Max(4, seconds) }, place, Burns);
    }

    private float _level;
    private static float Flat(Vector3 a, Vector3 b) => new Vector2(a.X - b.X, a.Z - b.Z).Length();

    private void Add(List<Scar> all, Scar scar, Vector3 place, int most)
    {
        scar.Place = place with { Y = _terrain.Land.HeightAt(place.X, place.Z) };
        scar.Seed = _random.NextSingle();
        // Small ones go first. It fades while there is still room; in the worst case it is simply gone.
        if (all.Count(s => s.Leaving <= 0) >= Limit(most) - 6 && (all.Find(s => s.Leaving <= 0 && s.Radius < 1.4f) ?? all.Find(s => s.Leaving <= 0)) is { } oldest) oldest.Leaving = 0.001f;
        if (all.Count >= most) all.RemoveAt(all.FindIndex(s => s.Leaving > 0) is >= 0 and var fading ? fading : 0);
        all.Add(scar);
    }

    private bool _none;

    /// <summary>Call it every frame.</summary>
    /// <param name="delta">0 while the match stands still.</param>
    public void Draw(float level, Vector3 focus, float zoom, float delta)
    {
        _level = level;
        _now = (_now + delta) % 3600;
        _paint.Tell("level", level);
        _paint.Tell("now", _now);
        _paint.Tell("to_sun", _terrain.Sun.GlobalBasis.Z);
        _paint.Tell("sky", new Color(_terrain.Land.Air.SkyTop).Lerp(new Color(_terrain.Land.Air.SkyHorizon), 0.45f));
        int shown = 0;
        float reach = zoom * 1.5f + 60;
        Go(_burns);
        Go(_craters);
        // Always one, or the first would hold up a frame. It is too small to see.
        bool none = shown == 0;
        if (none) Put(shown++, new Vector3(0, -50, 0), 0.0001f, new Color(1, 0, 1, 0), default);
        if (!none || !_none) RenderingServer.MultimeshSetBuffer(_draw.GetRid(), _list); // with nothing there the list stays as it is
        _none = none;
        _draw.VisibleInstanceCount = shown;

        void Go(List<Scar> all)
        {
            for (int n = 0; n < all.Count; n++)
            {
                Scar scar = all[n];
                Grow(scar, level, delta);
                if (scar.Leaving >= Leaves) { all.RemoveAt(n--); continue; }
                if (Flat(scar.Place, focus) > reach) continue;
                float there = Mathf.Clamp(scar.Age * 8, 0, 1) * (1 - scar.Leaving / Leaves) * (scar.Radius < 1.4f ? 0.75f : 1);
                Put(shown++, scar.Place, scar.Radius * (scar.Burnt ? 1.75f : 2.5f), new Color(scar.Burnt ? 1 : 0, scar.Seed, scar.Radius, there), new Color(scar.Age, scar.Water, scar.Soft, 0));
            }
        }
    }

    private void Grow(Scar scar, float level, float delta)
    {
        bool under = level > scar.Place.Y + 0.05f;
        scar.Age += delta;
        if (scar.Age > scar.Lasts - Leaves || scar.Leaving > 0) scar.Leaving += delta;
        if (scar.Burnt)
        {
            if (under) { scar.Age += delta * 8; scar.Leaving += delta * Leaves / Washed; }
            return;
        }
        if (under) (scar.Water, scar.Soft) = (1, Math.Min(1, scar.Soft + delta / Soft));
        else scar.Water = Math.Max(0, scar.Water - delta / Dries);
        if (scar.Soft >= 0.92f) scar.Leaving += delta;
        // It steams while it is new.
        if (!under && scar is { Age: < 9, Radius: >= 1.4f } && _random.NextSingle() < delta * 2.2f * (1 - scar.Age / 9) * Math.Min(2, scar.Radius / 3)) _effects.Reek(scar.Place, scar.Radius);
    }

    private void Put(int at, Vector3 place, float half, Color look, Color state)
    {
        at *= Numbers;
        (_list[at], _list[at + 1], _list[at + 2], _list[at + 3]) = (half, 0, 0, place.X);
        (_list[at + 4], _list[at + 5], _list[at + 6], _list[at + 7]) = (0, 1, 0, place.Y < -40 ? -50 : 0); // its height comes from the ground
        (_list[at + 8], _list[at + 9], _list[at + 10], _list[at + 11]) = (0, 0, half, place.Z);
        (_list[at + 12], _list[at + 13], _list[at + 14], _list[at + 15]) = (look.R, look.G, look.B, look.A);
        (_list[at + 16], _list[at + 17], _list[at + 18], _list[at + 19]) = (state.R, state.G, state.B, state.A);
    }
}
