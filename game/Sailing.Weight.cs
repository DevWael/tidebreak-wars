using Godot;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

// How heavy a ship is: its bow comes up when it starts and goes down when it stops, the stern sits deep at speed, and its side stays wet from the waves. docs/ships.md
public sealed partial class Sailing
{
    /// <summary>Smoke, streams and birds of ships.</summary>
    public ShipLife Life { get; private set; } = null!;

    private readonly Vector2[] _surge = new Vector2[Snapshot.Capacity];  // how far the bow is up, in radians, and how fast that changes
    private readonly float[] _heave = new float[Snapshot.Capacity];      // how far the whole hull is up, in m
    private readonly Vector4[] _wet = new Vector4[Snapshot.Capacity];    // how wet, up to where, how much water still runs off, how deep it lay a moment ago
    private readonly int[] _wetId = new int[Snapshot.Capacity];
    private readonly float[] _calm = new float[Snapshot.Capacity];

    private static float HalfOf(float size) => 11 * size;
    private void Forget(int unit) => (_surge[unit], _heave[unit]) = (Vector2.Zero, 0);

    /// <summary>A spring that is slow in a large hull: it swings once over and comes to rest.</summary>
    private float Surges(int unit, float starts, float size)
    {
        float wanted = UnitModels.Weighs ? Math.Clamp(starts * 0.26f / Mathf.Sqrt(size), -0.065f, 0.075f) : starts * 0.10f / Mathf.Sqrt(size), beat = 2.6f / Mathf.Sqrt(size);
        (float at, float way) = (_surge[unit].X, _surge[unit].Y);
        for (float left = Math.Min(_delta, 0.25f); left > 1e-5f; left -= 0.025f)
        {
            float step = Math.Min(left, 0.025f);
            way += ((wanted - at) * beat * beat - way * 0.9f * beat) * step;
            at += way * step;
        }
        _surge[unit] = new Vector2(at, way);
        // At speed it digs itself a hollow and lies deeper in it. A light boat rises instead.
        _heave[unit] = UnitModels.Weighs ? _pace[unit] * (size < 0.75f ? 0.16f : -0.14f) + Math.Abs(at) * HalfOf(size) * 0.6f : 0; // the end that goes down stays over the water
        return at;
    }

    /// <summary>For the self-test: how far its bow is up, in radians.</summary>
    internal float BowOf(int unit) => _surge[unit].X;
    /// <summary>In m. Of the picture before this one.</summary>
    public float HeaveOf(int unit) => _heave[unit];
    /// <summary>How hard its engine pulls it away, 0 and more.</summary>
    public float StartsOf(int unit) => Math.Max(0, _pace[unit] - _eased[unit]);
    private float BrakesOf(int unit) => Math.Max(0, _eased[unit] - _pace[unit]);

    /// <summary>The sea wets its side as high as the waves reach, and what comes out of the sea stays wet for a while.</summary>
    /// <param name="deep">How high the sea stands over its keel, in m.</param>
    public float Soaks(int unit, UnitType type, int id, float deep, float delta)
    {
        ref Vector4 wet = ref _wet[unit];
        if (_wetId[unit] != id + 1) (_wetId[unit], wet, _calm[unit]) = (id + 1, new Vector4(0, deep > 0.8f ? deep + 0.22f : 0, 0, deep), 1);
        bool swims = deep > 0.8f;
        float reaches = Math.Max(deep, 0) + (swims ? 0.22f + 0.45f * _pace[unit] : 0);
        if (reaches >= wet.Y) wet.Y = Mathf.Lerp(wet.Y, reaches, 1 - Mathf.Exp(-3 * delta));
        else if (swims) wet.Y = Math.Max(reaches, wet.Y - delta * 0.09f); // it dries from above
        wet.X = swims ? 1 : Math.Max(0, wet.X - delta / 45);
        // Rising out of the water, by itself or because the sea leaves it.
        float rises = delta > 0 ? (wet.W - deep) / delta : 0;
        wet.Z = Math.Max(wet.Z - delta / 9, rises > 0.25f && wet.W > 0.3f ? Math.Min(1, wet.Z + delta * 2.5f) : 0);
        wet.W = deep;
        return wet.X;
    }

    /// <summary>What glides over the water and is no ship: only its pace and its turn are needed for the waves it draws.</summary>
    /// <param name="went">In m in the last tick.</param>
    public void Glides(int unit, UnitType type, float went, float turned)
    {
        float slow = 1 - Mathf.Exp(-3 * _delta);
        _pace[unit] = Mathf.Lerp(_pace[unit], Math.Clamp(went * 1000 / Math.Max(1, type.Speed), 0, 1), slow);
        _turn[unit] = Mathf.Lerp(_turn[unit], turned, slow);
        _eased[unit] = Mathf.Lerp(_eased[unit], _pace[unit], slow * 0.45f);
    }

    /// <summary>The same for what glides over the water: how much still runs off it on land.</summary>
    public float Leaves(int unit, int id, bool swims, float delta)
    {
        ref Vector4 wet = ref _wet[unit];
        if (_wetId[unit] != id + 1) (_wetId[unit], wet) = (id + 1, default);
        return wet.Z = swims ? 1 : Math.Max(0, wet.Z - delta / 8);
    }

    public float WetUpTo(int unit) => _wet[unit].Y;
    public float ShedsOf(int unit) => _wet[unit].Z;

    /// <summary>1 in peace, 0 in a fight and for a while after it: then the birds are gone.</summary>
    public float CalmOf(int unit) => _calm[unit];
    public void Calms(int unit, bool fights) => _calm[unit] = Mathf.MoveToward(_calm[unit], fights ? 0 : 1, _delta * (fights ? 0.5f : 0.06f));
}
