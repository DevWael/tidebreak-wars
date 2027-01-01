using Godot;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

/// <summary>
/// How ships lie in the water: a bow wave and arms of foam that fit each hull, and how it rocks. A small boat dances and lifts its bow
/// when it hurries and lies down into its turns, a battery of guns rolls slowly, leans out of them and heels over when it fires.
/// All of it is for the eye: the rules know nothing of it. What stays behind on the water is in Trails.cs.
/// </summary>
public sealed partial class Sailing : Node3D
{
    /// <summary>A hull at the water: half its width, where it begins and ends from the middle, and how long the model is.
    /// Dips: how far its stern may go down, in radians.</summary>
    public readonly record struct Hull(float Wide, float Stem, float Stern, float Long, float Dips = 0.19f);
    private const float Sea0 = 1.2f; // m: so high over the keel the sea stands at a model

    private readonly Throng _waves;
    private readonly Dictionary<string, Hull> _hulls = [];
    private readonly float[] _pace = new float[Snapshot.Capacity], _turn = new float[Snapshot.Capacity];
    private readonly Vector2[] _tilt = new Vector2[Snapshot.Capacity], _push = new Vector2[Snapshot.Capacity]; // over the bow and to the side: how far, and how fast
    private readonly float[] _eased = new float[Snapshot.Capacity]; // its pace a moment ago: when it starts the bow comes up, and when it stops it goes down
    private float _delta;
    private double _clock;

    public Sailing(Landscape land)
    {
        var paint = new ShaderMaterial { Shader = GD.Load<Shader>("res://hull_wave.gdshader"), RenderPriority = 1 };
        paint.Tell("sea_foam", GD.Load<Texture2D>("res://assets/terrain/sea_foam.webp"));
        _waves = new Throng(Throng.Empty(new PlaneMesh { Size = Vector2.One, SubdivideDepth = 7 }));
        AddChild(new MultiMeshInstance3D { Multimesh = _waves.Draw, MaterialOverride = paint, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off, CustomAabb = Landscape.Field(land, new Vector3(-50, -20, -50), new Vector3(600, 120, 600)) });
        MakeLines(land);
        AddChild(Life = new ShipLife(_everywhere));
    }

    /// <summary>For the self-test: how many ships draw a wave now.</summary>
    internal int Waves => _waves.Count;
    internal float PaceOf(int unit) => _pace[unit];

    /// <summary>A ship that throws up waves for others: where its bow is, where it goes, how fast and how long it is.</summary>
    private readonly record struct Maker(Vector2 Bow, Vector2 Way, float Pace, float Long);
    private const int MostMakers = 24; // more large ships than that do not hurry at once in one place
    private readonly List<Maker> _makers = [], _makersBefore = []; // of this picture, and of the one before it

    /// <summary>The swell under a hull and the wakes of large ships that it crosses: how far they tip it over the bow and to the side.</summary>
    private Vector2 Tossed(Vector3 place, float heading, float size, in Sea sea)
    {
        Vector2 bow = new(Mathf.Sin(heading), Mathf.Cos(heading)), side = new(bow.Y, -bow.X), lean = Vector2.Zero;
        if (sea.Field is { } field)
        {
            (float strong, float late) = field.At(place.X, place.Z, sea.Level);
            Vector2 way = field.WayAt(place.X, place.Z, sea.Level);
            // The same crest that one sees on the water lifts the bow and lets it go.
            lean += way * Mathf.Sin((float)(sea.Flow - late) / SeaField.Surge * Mathf.Tau) * strong * (1 + sea.Wind) * 0.075f / Mathf.Sqrt(size);
        }
        if (size < 1)
            foreach (Maker one in _makersBefore)
            {
                if (one.Long < size * 26) continue; // only what is larger
                Vector2 from = new Vector2(place.X, place.Z) - one.Bow;
                float behind = -from.Dot(one.Way), off = from.Dot(new Vector2(one.Way.Y, -one.Way.X)), arm = Math.Abs(off) - 0.33f * behind;
                if (behind < one.Long * 0.3f || behind > one.Long * 3 || Math.Abs(arm) > 7) continue;
                Vector2 rolls = (new Vector2(one.Way.Y, -one.Way.X) * Math.Sign(off) + one.Way * 0.4f).Normalized();
                lean += rolls * Mathf.Sin(arm * 0.9f) * Mathf.SmoothStep(7, 2, Math.Abs(arm)) * one.Pace * Mathf.SmoothStep(3, 1, behind / one.Long) * 0.16f / Mathf.Sqrt(size);
            }
        return new Vector2(-lean.Dot(bow), lean.Dot(side)).LimitLength(0.16f);
    }

    /// <summary>What a hull must know of the sea of this moment.</summary>
    public readonly record struct Sea(SeaField? Field, double Flow, float Level, float Wind);

    public void Begin(float delta)
    {
        _makersBefore.Clear();
        _makersBefore.AddRange(_makers);
        _makers.Clear();
        _waves.Begin();
        _lines.Begin();
        Life.Begin(delta);
        foreach (Throng bodies in _bodies.Values) bodies.Begin();
        (_delta, _clock) = (delta, _clock + delta);
    }
    public void End() { _waves.End(); _lines.End(); Life.End(); foreach (Throng bodies in _bodies.Values) bodies.End(); }

    /// <summary>Read from the model itself, so a new hull has its wave at once.</summary>
    public Hull HullOf(UnitType type)
    {
        if (_hulls.TryGetValue(type.Model, out Hull known)) return known;
        float reach = Math.Max(1, type.Reach / 1000f);
        var hull = new Hull(reach * 0.28f, reach * 0.95f, -reach * 0.95f, UnitModels.LengthOf(type));
        string file = $"res://assets/units/{type.Model}.glb";
        if (ResourceLoader.Exists(file) && UnitModels.LoadLevels(file)[2] is ArrayMesh shape)
        {
            // Everything between 0.8 and 1.8 m above the keel: the sea stands at 1.2 m.
            float wide = 0, stem = float.MinValue, stern = float.MaxValue;
            Godot.Collections.Array lists = shape.SurfaceGetArrays(0);
            foreach (Vector3 point in lists[(int)Mesh.ArrayType.Vertex].AsVector3Array())
                if (type.Mover == Mover.Hover ? point.Y is > 0.05f and < 0.9f : point.Y is > 0.8f and < 1.8f) (wide, stem, stern) = (Math.Max(wide, Math.Abs(point.X)), Math.Max(stem, point.Z), Math.Min(stern, point.Z));
            if (wide > 0.3f && stem - stern > 2) hull = hull with { Wide = Math.Min(wide, (stem - stern) * 0.24f), Stem = stem, Stern = stern };
            // The lowest deck over the stern: what looks up there.
            float deck = float.MaxValue;
            Vector3[] points = lists[(int)Mesh.ArrayType.Vertex].AsVector3Array(), ways = lists[(int)Mesh.ArrayType.Normal].AsVector3Array();
            for (int n = 0; n < points.Length && n < ways.Length; n++)
                if (ways[n].Y > 0.75f && points[n].Y > Sea0 + 0.2f && points[n].Z < hull.Stern + 0.12f * hull.Long && Math.Abs(points[n].X) < hull.Wide) deck = Math.Min(deck, points[n].Y);
            if (type.Mover == Mover.Ship && deck < 20 && type.Dives == 0) hull = hull with { Dips = Math.Clamp((deck - Sea0 - 0.35f) / -hull.Stern, 0.02f, 0.19f) };
        }
        return _hulls[type.Model] = hull;
    }

    /// <summary>It fired: the whole hull gives way, a large gun in a small hull most.</summary>
    /// <param name="away">Where the shot goes, from the bow, in radians.</param>
    public void Shot(int unit, UnitType type, float away, float strong) =>
        _push[unit] = (_push[unit] + new Vector2(-Mathf.Cos(away), Mathf.Sin(away)) * strong / Math.Clamp(HullOf(type).Long / 20, 0.5f, 1.6f)).LimitLength(0.6f);

    /// <summary>How a ship that floats leans now. Call it once for each in every frame.</summary>
    /// <param name="went">How far it came over the water in the last tick, in m. The tide that lifts it does not count.</param>
    /// <param name="turned">How far it turned in the last tick, in radians.</param>
    /// <param name="sea">The waves that it lies in.</param>
    public Basis Rock(int unit, UnitType type, float went, float turned, bool isNew, Vector3 place, float heading, in Sea sea)
    {
        float size = Math.Clamp(HullOf(type).Long / 22, 0.4f, 1.5f), now = (float)_clock, own = unit * 1.7f;
        if (isNew) { (_pace[unit], _turn[unit], _tilt[unit], _push[unit], _eased[unit]) = (0, 0, Vector2.Zero, Vector2.Zero, 0); Forget(unit); }
        float slow = 1 - Mathf.Exp(-2.2f * _delta / size);
        _pace[unit] = Mathf.Lerp(_pace[unit], Math.Clamp(went * 1000 / Math.Max(1, type.Speed), 0, 1), slow);
        _turn[unit] = Mathf.Lerp(_turn[unit], turned, slow);
        _eased[unit] = Mathf.Lerp(_eased[unit], _pace[unit], slow * 0.45f);
        // A spring brings it back upright, and it swings a little too far.
        (Vector2 tilt, Vector2 push) = (_tilt[unit], _push[unit]);
        for (float left = Math.Min(_delta, 0.2f); left > 0; left -= 0.02f)
        {
            float step = Math.Min(left, 0.02f);
            push -= (tilt * (9 / size) + push * 1.6f) * step;
            tilt += push * step;
        }
        (_tilt[unit], _push[unit]) = (tilt, push);
        bool weighs = UnitModels.Weighs;
        float light = Math.Max(0, 1.05f - size), starts = weighs ? _pace[unit] - _eased[unit] : 0;
        float pitch = 0.017f / size * Mathf.Sin(now * 1.15f / Mathf.Sqrt(size) + own) - (weighs ? 0.085f : 0.045f) * _pace[unit] * light - Surges(unit, starts, size) + tilt.X;
        // A light, quick boat lies down into a curve. A large ship leans out of it, slowly and far.
        float curve = !weighs ? Math.Clamp(_turn[unit] * 1.5f, -0.10f, 0.10f) : size < 0.75f ? -Math.Clamp(_turn[unit] * 4.5f, -0.21f, 0.21f) : Math.Clamp(_turn[unit] * 5.5f, -0.19f, 0.19f) * (0.35f + 0.65f * _pace[unit]);
        float roll = 0.030f / Mathf.Sqrt(size) * Mathf.Sin(now * 0.92f / Mathf.Sqrt(size) + own * 1.3f) + curve + tilt.Y;
        Vector2 tossed = Tossed(place, heading, size, sea);
        (pitch, roll) = (pitch + tossed.X, roll + tossed.Y);
        // The deck of an open hold lies less than a meter over the sea: it must not lean so far that the sea stands in it.
        if (type.Role == Role.Transport) return Basis.FromEuler(new Vector3(Math.Clamp(pitch * 0.45f, -0.045f, 0.045f), 0, Math.Clamp(roll * 0.45f, -0.075f, 0.075f)));
        // Nor may the stern go so low that the sea goes over its deck.
        return Basis.FromEuler(new Vector3(Math.Clamp(pitch, -HullOf(type).Dips, 0.19f), 0, Math.Clamp(roll, -0.28f, 0.28f)));
    }

    private const float Reaches = 3; // hulls behind the bow; the same number is in hull_wave.gdshader

    /// <summary>The water that it moves. Nothing when it lies still.</summary>
    /// <param name="light">1 for a hull in the water, less for one that flies on wings.</param>
    /// <param name="deep">How far a submarine has gone down, in m: then only its tower cuts the water.</param>
    public void Wave(int unit, UnitType type, Vector3 place, float heading, float level, float light = 1, float deep = 0)
    {
        float pace = _pace[unit] * light;
        if (pace < 0.06f) return;
        Hull hull = deep > 0.5f ? CutAt(type, deep) : HullOf(type);
        float all = hull.Stem - hull.Stern, across = 2 * (hull.Wide + 0.36f * all * Reaches), along = (Reaches + 0.05f) * all;
        // Its middle lies behind the ship: the arms are longer than the hull.
        float back = hull.Stem + 0.05f * all - along / 2;
        var way = new Vector3(Mathf.Sin(heading), 0, Mathf.Cos(heading));
        if (pace > 0.3f && all > 14 && _makers.Count < MostMakers) _makers.Add(new Maker(new Vector2(place.X, place.Z) + new Vector2(way.X, way.Z) * hull.Stem, new Vector2(way.X, way.Z), pace, all));
        Transform3D where = new(new Basis(Vector3.Up, heading) * Basis.FromScale(new Vector3(across, 1, along)), new Vector3(place.X, level + 0.07f, place.Z) + way * back);
        float bend = Math.Clamp(_turn[unit] / Math.Max(0.05f, _pace[unit] * type.Speed / 1000f) * 0.5f, -0.02f, 0.02f);
        _waves.Put(where, new Color(0.5f + bend / 0.04f, unit * 0.618f % 1, 0), new Color(pace, hull.Wide, hull.Stem, hull.Stern));
    }
}
