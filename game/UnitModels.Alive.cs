using Godot;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

/// <summary>A part that moves by itself.</summary>
/// <param name="Hinge">In m of the file, like Way, the line it turns around.</param>
/// <param name="Far">How far it turns, in radians.</param>
/// <param name="By">What moves it: 0 the hatch, 1 it turns round and round, 2 the tool, 3 it is a head that looks around.</param>
public readonly record struct Limb(Vector3 Hinge, Vector3 Way, float Far, int By);

/// <param name="Looks">The rim of the hatch out of which somebody looks.</param>
/// <param name="Pipes">Where its engine breathes out.</param>
public sealed record Limbs(Limb[] Parts, Vector3? Looks, Pipe[] Pipes);

public readonly record struct Pipe(Vector3 Place, Vector3 Way);

/// <summary>What a machine carries of the places where it was, each from 0 to 1. High is how high the water stood at it, in m.</summary>
public struct Dirt
{
    public float Mud, Dust, Snow, Wet, High;
}

// What a unit remembers and what moves on it without an order. The shader reads it from one small picture with two points for each unit, so it
// costs nothing for each corner or point: game/unit_dirt.gdshaderinc and docs/alive.md. Who decides about it is Alive.cs.
public partial class UnitModels
{
    private const int TellsWide = 128, TellsHigh = 64; // two points for each of 4096
    private readonly byte[] _tells4 = new byte[TellsWide * TellsHigh * 4];
    private readonly ImageTexture _tellsPicture = ImageTexture.CreateFromImage(Image.CreateEmpty(TellsWide, TellsHigh, false, Image.Format.Rgba8));
    private bool _toldNew, _movesNew;
    private readonly float[] _looks = new float[Snapshot.Capacity];   // where an idle turret looks, from ahead, in radians
    private readonly float[] _runs = new float[Snapshot.Capacity];    // how hard its engine shakes it, in m

    /// <summary>Whether a model has a hatch out of which somebody looks, and where.</summary>
    public static Vector3? LooksOf(UnitType type) => _limbs.GetValueOrDefault(type.Model)?.Looks;
    /// <summary>Where the engine of a model breathes out: without a place of its own at both sides of the back. In m as it is drawn.</summary>
    public static Pipe[] PipesOf(UnitType type)
    {
        if (_pipes.TryGetValue(type.Model, out Pipe[]? known)) return known;
        float size = SizeOf(type);
        if (_limbs.GetValueOrDefault(type.Model) is { Pipes.Length: > 0 } limbs) return _pipes[type.Model] = [.. limbs.Pipes.Select(p => p with { Place = p.Place * size })];
        Mount mount = MountOf(type);
        return _pipes[type.Model] = [new(new(mount.Half * 0.5f, mount.Low, mount.Rear), new(0, 0.3f, -1)), new(new(-mount.Half * 0.5f, mount.Low, mount.Rear), new(0, 0.3f, -1))];
    }

    /// <summary>For the self-test: models with wheels in the table, but none in the file. That happens when one is made anew: then they stand still, and lean with the body.</summary>
    internal static IEnumerable<string> WithoutTheirWheels() => _rolls.Where(r => r.Value.Wheels.Length > 0).Select(r => r.Key).Where(file =>
        !((ArrayMesh)LoadLevels($"res://assets/units/{file}.glb")[0]).SurfaceGetArrays(0)[(int)Mesh.ArrayType.TexUV2].AsVector2Array().Any(c => c.X is > 19.5f and < 49.5f));

    private static readonly Dictionary<string, Pipe[]> _pipes = [];
    /// <summary>Somebody looks out, but the model has no lid that opens: it gets one, see Crew.cs.</summary>
    public static bool NeedsLid(UnitType type) => _limbs.GetValueOrDefault(type.Model) is { Looks: not null } limbs && limbs.Parts.All(l => l.By != 0);
    public static bool Turning(UnitType type) => _limbs.GetValueOrDefault(type.Model)?.Parts.Any(l => l.By == 1) ?? false;
    public static bool HasTool(UnitType type) => _limbs.GetValueOrDefault(type.Model)?.Parts.Any(l => l.By == 2) ?? false;
    public static bool HasHead(UnitType type) => _limbs.GetValueOrDefault(type.Model)?.Parts.Any(l => l.By == 3) ?? false;
    /// <summary>Its tool is what it fires from: it rises when there is something to fire at.</summary>
    public static bool Raises(UnitType type) => type.Model == "thunderhead";
    public static bool TurnsItsGun(UnitType type) => _models.TryGetValue(type.Model, out int m) && Models[m] is { Turns: true, Lifts: 0, Style: "" };
    public static Rolls? RollsOf(UnitType type) => _rolls.GetValueOrDefault(type.Model);
    /// <summary>The tracks it leaves: how far from its middle, and half of how broad, in m. Wheels leave thin ones.</summary>
    public static (float Wide, float Broad, bool Rolls) TracksOf(UnitType type)
    {
        if (_tracks.TryGetValue(type.Index, out var known)) return known;
        return _tracks[type.Index] = RollsOf(type) is { Wheels.Length: > 0 } rolls ? (rolls.Wide * SizeOf(type), rolls.Belts ? 0.72f : 0.50f, true) : (2.1f, 0.8f, false);
    }
    private static readonly Dictionary<int, (float Wide, float Broad, bool Rolls)> _tracks = [];

    public static float SizeOf(UnitType type) => _models.TryGetValue(type.Model, out int m) ? Models[m].Scale : 1;

    /// <summary>Where the rim of the hatch is now, with the turret, and which way is up and ahead there.</summary>
    public Transform3D RimOf(int unit, UnitType type)
    {
        Model model = Models[_models[type.Model]];
        Vector3 rim = _limbs[type.Model].Looks!.Value;
        Basis turns = new(Vector3.Up, model.Turns ? _turret[unit] : 0);
        return _pose[unit] * new Transform3D(turns, (model.Ring + turns * (rim - model.Ring)) * model.Scale);
    }

    /// <summary>The end of an arm that is a tool and sits on what turns: how far it is down now, from 0 to 1.</summary>
    public Vector3 TipDown(int unit, UnitType type, float down)
    {
        Model model = Models[_models[type.Model]];
        Limb arm = _limbs[type.Model].Parts[0];
        Vector3 tip = arm.Hinge + new Basis(arm.Way.Normalized(), arm.Far * down) * (model.Ring + model.Muzzle - arm.Hinge);
        return _pose[unit] * ((model.Ring + new Basis(Vector3.Up, _turret[unit]) * (tip - model.Ring)) * model.Scale);
    }

    /// <summary>What it carries of the ground.</summary>
    public void Soil(int unit, in Dirt dirt) => Write(unit, 0, dirt.Mud, dirt.Dust, dirt.Snow, dirt.High / 4, dirt.Wet);

    /// <summary>How its parts stand.</summary>
    /// <param name="hatch">0 closed, 1 open.</param>
    /// <param name="turned">Of what turns: a part of one round.</param>
    /// <param name="tool">0 at rest, 1 where it works.</param>
    public void Moves(int unit, float hatch, float turned, float tool)
    {
        int at = At(unit) + 5;
        bool before = _toldNew;
        _toldNew = false;
        Set(at, hatch); Set(at + 1, turned); Set(at + 2, tool);
        (_movesNew, _toldNew) = (_movesNew | _toldNew, _toldNew | before);
    }

    /// <summary>An idle turret looks there, and the engine shakes the hull so far, in m.</summary>
    public void Idles(int unit, float looks, float runs) => (_looks[unit], _runs[unit]) = (looks, runs);

    private static int At(int unit) => (unit + 1) * 8;
    private void Write(int unit, int from, float a, float b, float c, float d, float e) { int at = At(unit) + from; Set(at, a); Set(at + 1, b); Set(at + 2, c); Set(at + 3, d); Set(at + 4, e); }
    private void Set(int at, float value)
    {
        byte now = (byte)(Math.Clamp(value, 0, 1) * 255 + 0.5f);
        if (_tells4[at] == now) return;
        (_tells4[at], _toldNew) = (now, true);
    }

    /// <summary>Whether something of this size at a place could be in the picture.</summary>
    public bool Sees(Vector3 place, float size) => _edges.See(place, size + 6);

    private void SendTells()
    {
        // Dirt can wait for a moment. What moves cannot.
        if (!_toldNew || !_movesNew && _picture % 6 != 0) return;
        _movesNew = false;
        _toldNew = false;
        using Image picture = Image.CreateFromData(TellsWide, TellsHigh, false, Image.Format.Rgba8, _tells4);
        _tellsPicture.Update(picture);
    }

    private void TellLimbs(string file, ShaderMaterial paint)
    {
        paint.SetShaderParameter("tells", _tellsPicture);
        if (!_limbs.TryGetValue(file, out Limbs? limbs)) return;
        var at = new Vector4[8];
        var way = new Vector4[8];
        for (int n = 0; n < limbs.Parts.Length; n++)
        {
            Limb limb = limbs.Parts[n];
            (at[n], way[n]) = (new Vector4(limb.Hinge.X, limb.Hinge.Y, limb.Hinge.Z, limb.By), new Vector4(limb.Way.X, limb.Way.Y, limb.Way.Z, limb.Far));
        }
        paint.SetShaderParameter("limb_at", at);
        paint.SetShaderParameter("limb_way", way);
    }

    private Vector3 _dustPaint = new(0.36f, 0.26f, 0.145f), _mudPaint = new(0.085f, 0.058f, 0.034f);

    /// <summary>The colours of the dust and the mud of this coast, in linear light.</summary>
    public void Grounds(Vector3 dust, Vector3 mud)
    {
        (_dustPaint, _mudPaint) = (dust, mud);
        foreach (ShaderMaterial? paint in _paints) if (paint != null) TellGrounds(paint);
    }

    private void TellGrounds(ShaderMaterial paint) { paint.SetShaderParameter("dust_paint", _dustPaint); paint.SetShaderParameter("mud_paint", _mudPaint); }

    /// <summary>The engine runs: the hull trembles on its springs. For who is near only.</summary>
    private void Trembles(int unit)
    {
        if (_runs[unit] <= 0) return;
        float t = (float)(_clock % 100);
        _drawn.Heave += _runs[unit] * (Mathf.Sin(t * 57 + unit) + 0.6f * Mathf.Sin(t * 83 + unit * 2.1f));
        _drawn.Roll += _runs[unit] * 0.35f * Mathf.Sin(t * 49 + unit * 1.3f);
    }
}
