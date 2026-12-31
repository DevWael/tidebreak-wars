using Godot;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

// New buildings are put together where they stand, and sold ones are taken apart again: RiseModel cuts them, building.gdshader moves the parts. docs/working-buildings.md.
public partial class BuildingModels
{
    private static Shader? _risingShader;
    /// <summary>The paint of buildings with the lines for new ones. Broken buildings do it in the same way: Breakage.TornOf.</summary>
    internal static Shader RisingShader => _risingShader ??= new Shader { Code = GD.Load<Shader>("res://building.gdshader").Code.Replace("shader_type spatial;", "shader_type spatial;\nrender_mode cull_disabled;\n#define RISES") }; // no text

    private readonly Dictionary<int, Throng> _raised = []; // by model
    private double _handed = -1;
    /// <summary>How far each new building was in the last picture, or 1.</summary>
    private readonly float[] _risen = [.. Enumerable.Repeat(1f, Snapshot.Capacity)];

    /// <summary>In how many seconds a building is put together: small defences quickly, large ones slowly.</summary>
    public static float SpanOf(UnitType type) => Math.Max(type.Wide, type.Deep) * Map.CellSize / 1000f is var wide && type.Role == Role.Command ? 5 : Math.Clamp(1.1f + 0.105f * wide, 1.5f, 4.2f);

    /// <summary>Whether a building was still being put together in the last picture.</summary>
    public bool IsRising(int slot) => _risen[slot] < 1;

    /// <summary>Whether it is put together like those of the Soviet Union.</summary>
    public static bool IsBrick(UnitType type) => type.Army == "soviet" || type.Model.StartsWith("ironward") || RedPaint.Contains(type.Model); // no text

    /// <summary>The parts of a type, or nothing as long as they are cut.</summary>
    public RiseModel? RisingOf(UnitType type) => _models.TryGetValue(type.Model, out int m) ? PartsOf(m, IsBrick(type)) : null;

    /// <summary>Asks for the shape of a type while the match loads, so that nothing stops when the first one is placed.</summary>
    public void ReadParts(UnitType type) => RiseModel.Read(type.Model, SkinOf(type).Levels);
    /// <summary>Whether something of this size could be in the picture.</summary>
    public bool Sees(Vector3 place, float size) => _edges.See(place, size);

    private RiseModel? PartsOf(int m, bool brick) => RiseModel.Of(Models[m].File, brick, () => Standins.Levels($"res://assets/buildings/{Models[m].File}.glb"));

    /// <summary>One that is put together or taken apart.</summary>
    /// <param name="part">How far it is, from 0 to 1.</param>
    /// <returns>False when there is nothing to show yet.</returns>
    private bool PutRising(int m, bool brick, in Transform3D where, Color colour, Color pose, float part)
    {
        if (PartsOf(m, brick) is not { } parts) return false;
        if (!_raised.TryGetValue(m, out Throng? list))
        {
            if (_handed == _clock) return false; // one new shape in a picture, however many are placed at once
            _handed = _clock;
            Load(m);
            var paint = (ShaderMaterial)_paints[m].Duplicate();
            paint.Shader = RisingShader;
            _raised[m] = list = Add(parts.Shape, paint, GeometryInstance3D.ShadowCastingSetting.On);
            list.Begin();
        }
        list.Put(where, colour, pose with { G = part });
        return true;
    }

    /// <summary>A sold building goes the way back.</summary>
    /// <param name="part">1 while it is still whole, 0 when nothing is left.</param>
    public void TakeApart(UnitType type, int team, int player, Transform3D where, float part)
    {
        if (!_models.TryGetValue(type.Model, out int m) || !_edges.See(where.Origin, Models[m].Long + 6)) return;
        PutRising(m, IsBrick(type), where, Paint.Of(team, player), new Color(0, 0, 0, part < 0.9f ? 1 : 0), part);
        if (Models[m].Beside is { } beside) PutRising(_models[beside], IsBrick(type), where, Paint.Of(team, player), new Color(0, 0, 0, 1), part);
    }
}
