using Godot;

namespace TidebreakWars.Game;

/// <summary>
/// What explosions and sinking ships leave on the sea: rings of waves, boiling white water, and oil that drifts and burns. Only for the
/// eye. And whirls behind whatever stands in the tide. Everything flat is one drawing (water_mark.gdshader) and all flames are another (oil_fire.gdshader). It lies on the sea as high
/// as that stands now, and never on dry land. There are never more than the limits below; when one more comes, the oldest goes.
/// </summary>
public sealed partial class WaterMarks : Node3D
{
    private const int Rings = 64, Foams = 36, Oils = 14, Islands = 12, Cards = 3, Whirls = 40, Numbers = 20; // Islands of fire on each oil, Cards: flames on each island
    private const int Flat = Oils * 2 + Foams + Rings + Oils * Islands + Whirls, Flames = Oils * Islands * Cards;
    private static readonly float[] Share = [0.4f, 0.7f, 1]; // of the limits, for each step of the setting Effects
    private static readonly Vector3 Wind = new(0.938f, 0, 0.346f);
    private static readonly Color Fire = new(1f, 0.42f, 0.12f);
    private const float Drift = 0.32f; // m in a second

    private sealed class Patch
    {
        public Vector3 Place;
        public float Size, Age, Lasts, Seed;
        public (Vector2 Off, float From, float Until, float Size, float Seed)[] Fires = [];
    }

    private readonly List<Patch> _rings = [], _foams = [], _oils = [];
    private readonly Terrain _terrain;
    private readonly Effects _effects;
    private readonly MultiMesh _flat, _flames;
    private readonly ShaderMaterial _paint = new() { Shader = GD.Load<Shader>("res://water_mark.gdshader"), RenderPriority = 1 }, _fire = new() { Shader = GD.Load<Shader>("res://oil_fire.gdshader"), RenderPriority = 2 };
    private readonly float[] _flatList = new float[Flat * Numbers], _flameList = new float[Flames * (Numbers - 4)];
    private readonly List<(Vector3 Place, float Reach, float Strength)> _glows = [];
    private readonly Random _random = new(13);
    private float _now;

    public int Count => _rings.Count + _foams.Count + _oils.Count;

    public WaterMarks(Terrain terrain, Effects effects)
    {
        (_terrain, _effects) = (terrain, effects);
        terrain.Teach(_paint);
        _paint.Tell("waves", GD.Load<CompressedTexture2DArray>("res://assets/terrain/waves.webp"));
        _paint.Tell("foam_map", GD.Load<Texture2D>("res://assets/terrain/foam.webp"));
        _paint.Tell("lumps_map", Effects.LumpsMap);
        _fire.Tell("blaze_map", Effects.BlazeMap);
        _flat = new MultiMesh { TransformFormat = MultiMesh.TransformFormatEnum.Transform3D, UseColors = true, UseCustomData = true, Mesh = new PlaneMesh { Size = new Vector2(2, 2), SubdivideWidth = 5, SubdivideDepth = 5, Material = _paint }, InstanceCount = Flat, VisibleInstanceCount = 0 };
        _flames = new MultiMesh { TransformFormat = MultiMesh.TransformFormatEnum.Transform3D, UseColors = true, Mesh = new QuadMesh { Size = new Vector2(2, 2), Material = _fire }, InstanceCount = Flames, VisibleInstanceCount = 0 };
        foreach (MultiMesh all in (ReadOnlySpan<MultiMesh>)[_flat, _flames]) AddChild(new MultiMeshInstance3D { Multimesh = all, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off, CustomAabb = Landscape.Field(terrain.Land, new Vector3(-80, -20, -80), new Vector3(800, 120, 800)) });
    }

    private static int Step => Video.Get(Setting.Effects);
    private float Any(float from, float to) => from + (to - from) * _random.NextSingle();
    private bool Wet(Vector3 place) => _terrain.Land.HeightAt(place.X, place.Z) < _level - 0.15f;
    private float _level = 100; // before the first picture everything is wet

    private Patch Add(List<Patch> all, int most, Vector3 place, float size, float lasts)
    {
        if (all.Count >= Math.Max(2, (int)(most * Share[Step]))) all.RemoveAt(0);
        var patch = new Patch { Place = place, Size = size, Lasts = lasts, Seed = _random.NextSingle() };
        all.Add(patch);
        return patch;
    }

    /// <summary>Waves that run outwards in rings.</summary>
    /// <param name="size">As for a splash: 1 a shell, 3 a tank, 6 a large ship.</param>
    public void Ring(Vector3 place, float size)
    {
        size = Math.Clamp(size, 0.4f, 9);
        if (Wet(place)) Add(_rings, Rings, place, size, 1.8f + 0.85f * size);
    }

    /// <summary>White water that boils.</summary>
    public void Foam(Vector3 place, float size, float seconds)
    {
        if (!Wet(place)) return;
        // Where it boils already it goes on, so that somebody can also call it again and again.
        if (_foams.Find(f => f.Place.DistanceTo(place with { Y = f.Place.Y }) < f.Size * 0.4f && f.Size > size * 0.6f) is { } old) { (old.Lasts, old.Size) = (Math.Max(old.Lasts, old.Age + seconds), Math.Max(old.Size, size)); return; }
        Add(_foams, Foams, place, Math.Clamp(size, 1, 40), Math.Max(1, seconds));
    }

    /// <summary>Oil that spreads, drifts with the wind and burns, one island of fire after the other.</summary>
    /// <param name="radius">How far it spreads, in m.</param>
    public void Oil(Vector3 place, float radius, float seconds)
    {
        if (!Wet(place)) return;
        radius = Math.Clamp(radius, 3, 40);
        // Two ships that sink beside each other feed one fire.
        if (_oils.Find(o => o.Age < o.Lasts * 0.4f && new Vector2(o.Place.X - place.X, o.Place.Z - place.Z).Length() < o.Size * 0.4f) is { } old) { old.Lasts += seconds * 0.3f; return; }
        Patch oil = Add(_oils, Oils, place, radius, Math.Max(8, seconds));
        oil.Fires = new (Vector2, float, float, float, float)[Math.Clamp((int)(3 + radius * 0.5f), 4, Islands)];
        for (int n = 0; n < oil.Fires.Length; n++)
        {
            // The first in the middle burns at once and longest; the fire runs outwards.
            float far = Mathf.Sqrt((n + 0.15f) / oil.Fires.Length) * 0.74f, angle = n * 2.4f + oil.Seed * 6.3f;
            oil.Fires[n] = (Vector2.FromAngle(angle) * far * radius, far * 2.6f, oil.Lasts * Mathf.Lerp(0.88f, 0.34f, far) * Any(0.85f, 1.1f), Math.Clamp(radius * 0.17f, 1.1f, 3.2f) * (n == 0 ? 1.7f : n % 3 == 0 ? Any(1.0f, 1.3f) : Any(0.4f, 0.75f)), _random.NextSingle());
        }
    }

    private readonly List<(Vector2 Place, Vector2 Way, float Height, float Size, float Luck)> _rocks = []; // places behind a rock, for a tide that runs this way at this height of the sea
    private readonly List<(Vector2 Place, float Half, float Luck)> _stand = [];
    private bool _knowsRocks;
    private const float WhirlLasts = 11; // s
    internal int WhirlsShown { get; private set; }

    /// <summary>Something stands in the sea now, half as wide as this, in m: the tide makes whirls behind it. Call it before every Draw.</summary>
    public void Whirl(Vector3 place, float half, float luck) { if (Wet(place)) _stand.Add((new(place.X, place.Z), half, luck)); }

    private void FindRocks(SeaField sea)
    {
        _knowsRocks = true;
        const int apart = 24; // m
        var taken = new HashSet<(int, int, int)>();
        foreach (SeaField.Shore shore in sea.Steep)
        {
            if (!taken.Add(((int)shore.X / apart, (int)shore.Z / apart, (int)MathF.Round(shore.Height)))) continue;
            // Only what the tide can go around: the way through it, from the side of the waves, is short.
            Vector2 at = new(shore.X, shore.Z), way = sea.WayAt(shore.X, shore.Z, Math.Clamp(shore.Height, 0, 3));
            if (way.LengthSquared() < 0.25f) continue;
            way = way.Normalized();
            float Edge(float step, float until)
            {
                bool land = step < 0;
                for (float far = 0; Math.Abs(far) < until; far += step)
                {
                    float bed = _terrain.Land.HeightAt(at.X + way.X * far, at.Y + way.Y * far) - shore.Height;
                    if (bed > 0.3f) land = true; else if (land && bed < -0.9f) return far;
                }
                return float.NaN;
            }
            float behind = Edge(1, 48), front = Edge(-1, 14);
            float size = 3.8f + 3 * shore.Luck;
            if (!float.IsNaN(behind)) _rocks.Add((at + way * (behind + size), way, shore.Height, size, shore.Luck));
            if (!float.IsNaN(behind) && !float.IsNaN(front)) _rocks.Add((at + way * (front - size), -way, shore.Height, size, shore.Luck));
        }
    }

    // Each comes up close behind what stands there, is carried away by the tide, and goes; then comes the next, on the other side.
    private int DrawWhirls(int shown, Vector2 focus, float reach, float level)
    {
        WhirlsShown = 0;
        float race = _terrain.Race, strong = Mathf.SmoothStep(0.05f, 0.6f, Math.Abs(race));
        if (_terrain.Swell is { } sea && strong > 0)
        {
            if (!_knowsRocks) FindRocks(sea);
            int most = (int)(Whirls * Share[Step]);
            foreach ((Vector2 place, float half, float luck) in _stand)
            {
                if (place.DistanceSquaredTo(focus) > reach * reach) continue;
                Vector2 way = sea.WayAt(place.X, place.Y, level) * Math.Sign(race);
                bool left = (int)MathF.Floor(_now / WhirlLasts + luck) % 2 == 0;
                One(place + way * half * 0.9f, way, new Vector2(-way.Y, way.X) * (left ? 1 : -1) * half * 0.35f, 2.6f + half * 0.3f, luck, left);
            }
            foreach ((Vector2 place, Vector2 way, float height, float size, float luck) in _rocks)
            {
                if (WhirlsShown >= most) break;
                if (place.DistanceSquaredTo(focus) > reach * reach) continue;
                if (Math.Abs(height - level) < 0.55f && way.Dot(sea.WayAt(place.X, place.Y, level)) * race > 0) One(place, way, Vector2.Zero, size, luck, luck > 0.5f);
            }

            void One(Vector2 from, Vector2 way, Vector2 side, float size, float luck, bool left)
            {
                float turns = _now / WhirlLasts + luck, age = turns - MathF.Floor(turns);
                Vector2 at = from + side + way * age * 6;
                if (WhirlsShown >= most || level - _terrain.Land.HeightAt(at.X, at.Y) < 0.8f) return;
                WhirlsShown++;
                Put(shown++, new Vector3(at.X, 0, at.Y), size * 1.3f, new Color(4, Mathf.PosMod(luck * 7 + MathF.Floor(turns) * 0.37f, 1), size * (0.55f + 0.45f * age), strong * MathF.Sin(age * MathF.PI)), new Color(age * WhirlLasts, left ? 1 : -1, 1, 0));
            }
        }
        _stand.Clear();
        return shown;
    }

    private bool _still, _dark; // nothing lay on the water, or burned there, in the last picture

    /// <summary>Call it every frame.</summary>
    /// <param name="delta">0 while the match stands still.</param>
    public void Draw(float level, Vector3 focus, float zoom, NightView? night, float delta)
    {
        _level = level;
        _now = (_now + delta) % 3600;
        _paint.Tell("level", level);
        _paint.Tell("flow", _terrain.SeaPaint.GetShaderParameter(Telling.Name("flow")));
        _paint.Tell("now", _now);
        _paint.Tell("to_sun", _terrain.Sun.GlobalBasis.Z);
        _paint.Tell("sky", new Color(_terrain.Land.Air.SkyTop).Lerp(new Color(_terrain.Land.Air.SkyHorizon), 0.4f));
        _fire.Tell("now", _now);
        foreach (List<Patch> all in (ReadOnlySpan<List<Patch>>)[_oils, _foams, _rings])
        {
            foreach (Patch patch in all) patch.Age += delta;
            all.RemoveAll(p => p.Age >= p.Lasts);
        }
        int shown = 0, flames = 0;
        float reach = zoom * 1.5f + 60;
        _glows.Clear();
        bool Near(Patch patch) => new Vector2(patch.Place.X - focus.X, patch.Place.Z - focus.Z).Length() < reach + patch.Size * 2;

        foreach (Patch oil in _oils)
        {
            oil.Place += Wind * Drift * delta;
            if (!Near(oil)) continue;
            // It spreads quickly at first and is drawn out along the wind.
            float spread = 1 - 0.70f * Mathf.Exp(-oil.Age / 3.2f), burnt = oil.Age / oil.Lasts, slim = 1 + 0.35f * Math.Min(1, oil.Age / 25);
            Put(shown++, oil.Place, oil.Size * spread * 2.2f, new Color(0, oil.Seed, oil.Size * spread, Math.Min(1, oil.Age * 1.5f) * Mathf.SmoothStep(1, 0.88f, burnt)), new Color(oil.Age, burnt, slim, 0));
            // What was made of wood swims up after it, and stays while the oil is there.
            Put(shown++, oil.Place, oil.Size * 2.2f, new Color(5, oil.Seed, oil.Size * (0.7f + 0.8f * spread), Mathf.SmoothStep(1.5f, 5, oil.Age) * Mathf.SmoothStep(1, 0.9f, burnt)), new Color(oil.Age, 0, 1, 0));
            foreach ((Vector2 off, float from, float until, float size, float seed) in oil.Fires)
            {
                float strength = Mathf.SmoothStep(from, from + 1.2f, oil.Age) * Mathf.SmoothStep(until, until - oil.Lasts * 0.16f, oil.Age);
                if (strength <= 0.02f) continue;
                Vector3 place = oil.Place + new Vector3(off.X, 0, off.Y) * spread;
                if (!Wet(place)) continue;
                place.Y = level;
                float wide = size * (0.45f + 0.55f * strength);
                _glows.Add((place, wide * 3.6f, strength * 0.55f)); // more, and the sea looks like burning land
                for (int n = 0; n < 1 + Step; n++)
                {
                    float angle = seed * 40 + n * 2.1f;
                    PutFlame(flames++, place + new Vector3(Mathf.Cos(angle), 0, Mathf.Sin(angle)) * wide * (n == 0 ? 0 : 1.2f), wide * (n == 0 ? 1.75f : 0.95f), new Color(strength, Mathf.PosMod(seed + n * 0.37f, 1), 0.46f + 0.32f * Mathf.PosMod(seed * 7 + n * 0.41f, 1), 0));
                }
                if (_random.NextSingle() < delta * 1.7f * strength) _effects.OilSmoke(place, wide * 0.8f);
            }
        }
        shown = DrawWhirls(shown, new Vector2(focus.X, focus.Z), reach, level);
        foreach (Patch foam in _foams)
        {
            if (!Near(foam)) continue;
            float left = Mathf.SmoothStep(foam.Lasts, foam.Lasts * 0.45f, foam.Age), grown = 1 - 0.6f * Mathf.Exp(-foam.Age * 1.8f);
            Put(shown++, foam.Place, foam.Size * grown * 1.35f, new Color(1, foam.Seed, foam.Size * grown, left * Math.Min(1, foam.Age * 5)), new Color(foam.Age, 0, 1, 0));
        }
        foreach (Patch ring in _rings)
        {
            if (!Near(ring)) continue;
            // It starts fast and slows down.
            float run = ring.Size * 0.5f + (2.6f + 1.5f * ring.Size) * 2.4f * (1 - Mathf.Exp(-ring.Age / 2.4f)), left = 1 - ring.Age / ring.Lasts;
            Put(shown++, ring.Place, run + ring.Size + 1.5f, new Color(2, ring.Seed, ring.Size, left * Math.Min(1, 0.45f + ring.Size * 0.18f) * Math.Min(1, ring.Age * 6)), new Color(ring.Age, run, 1, 0));
        }
        foreach ((Vector3 place, float wide, float strength) in _glows)
        {
            Put(shown++, place, wide * 1.25f, new Color(3, Mathf.PosMod(place.X * 0.137f, 1), wide, strength), default);
            night?.Glow(place, wide * 3.6f, Fire * (0.15f * strength * (0.92f + 0.08f * Mathf.Sin(_now * 3 + place.X))));
        }
        // With nothing on the water the lists stay as they are and are not sent again.
        (bool still, bool dark) = (shown == 0, flames == 0);
        // Always one, or the first would hold up a frame. It is too small to see.
        if (shown == 0) Put(shown++, focus with { Y = -50 }, 0.0001f, new Color(2, 0, 1, 0), default, -50);
        if (flames == 0) PutFlame(flames++, focus with { Y = -50 }, 0.0001f, default);
        if (!still || !_still) RenderingServer.MultimeshSetBuffer(_flat.GetRid(), _flatList);
        if (!dark || !_dark) RenderingServer.MultimeshSetBuffer(_flames.GetRid(), _flameList);
        (_flat.VisibleInstanceCount, _flames.VisibleInstanceCount) = (shown, flames);
        (_still, _dark) = (still, dark);
    }

    private void Put(int at, Vector3 place, float half, Color look, Color state, float? height = null)
    {
        Lay(_flatList, at *= Numbers, place with { Y = height ?? _level + 0.04f }, half);
        Paint(_flatList, at + 12, look);
        Paint(_flatList, at + 16, state);
    }

    private void PutFlame(int at, Vector3 place, float half, Color look)
    {
        Lay(_flameList, at *= Numbers - 4, place, half);
        Paint(_flameList, at + 12, look);
    }

    private static void Lay(float[] list, int at, Vector3 place, float half)
    {
        (list[at], list[at + 1], list[at + 2], list[at + 3]) = (half, 0, 0, place.X);
        (list[at + 4], list[at + 5], list[at + 6], list[at + 7]) = (0, half, 0, place.Y);
        (list[at + 8], list[at + 9], list[at + 10], list[at + 11]) = (0, 0, half, place.Z);
    }

    private static void Paint(float[] list, int at, Color colour) => (list[at], list[at + 1], list[at + 2], list[at + 3]) = (colour.R, colour.G, colour.B, colour.A);
}
