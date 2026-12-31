using Godot;

namespace TidebreakWars.Game;

// The armoury shows more models than fit: far ones have a stand-in, and get their own shapes and paint when somebody comes near. See Standins.cs.
public partial class UnitModels
{
    /// <summary>The model takes what Standins says now. Nothing for one that was never drawn: it will ask itself.</summary>
    internal void Renew(string file)
    {
        if (!_models.TryGetValue(file, out int m) || _paints[m] is not { } paint) return;
        Mesh[] levels = _skins[m] = Standins.Levels($"res://assets/units/{file}.glb");
        for (int level = 0; level < Levels; level++) _groups[m * Levels + level]!.Draw.Mesh = levels[level];
        for (int far = 0; far < 2; far++) _shadows[m * 2 + far]!.Draw.Mesh = levels[2 + far];
        foreach (ShaderMaterial one in (ReadOnlySpan<ShaderMaterial>)[paint, _solid[m]])
        {
            one.SetShaderParameter("colour_map", Standins.Paint($"res://assets/units/{file}_colour.webp"));
            one.SetShaderParameter("detail_map", Standins.Paint($"res://assets/units/{file}_detail.webp"));
        }
    }
}

public partial class BuildingModels
{
    internal void Renew(string file)
    {
        if (!_models.TryGetValue(file, out int m) || _paints[m] is not { } paint) return;
        Mesh[] levels = _meshes[m] = Standins.Levels($"res://assets/buildings/{file}.glb");
        for (int level = 0; level < Levels; level++) _groups[m * Levels + level]!.Draw.Mesh = levels[level];
        _shadows[m]!.Draw.Mesh = levels[Models[m].Light ? 3 : 2];
        paint.SetShaderParameter("colour_map", Standins.Paint($"res://assets/buildings/{file}_colour.webp"));
        paint.SetShaderParameter("detail_map", Standins.Paint($"res://assets/buildings/{file}_detail.webp"));
    }

    /// <summary>The files of a building, with what always stands around it.</summary>
    internal static string[] PartsOf(string file) => Models.FirstOrDefault(m => m.File == file)?.Beside is { } beside ? [file, beside] : [file];
}

public partial class GiantModels
{
    /// <summary>The parts of a giant.</summary>
    internal static string[] PartsOf(string giant) => [.. Files.Where(f => f.StartsWith(giant))];

    internal void Renew(string file)
    {
        if (!_files.TryGetValue(file, out int m)) return;
        Mesh[] levels = Standins.Levels($"res://assets/units/{file}.glb");
        for (int level = 0; level < Levels; level++) _groups[m * Levels + level].Draw.Mesh = levels[level];
        _shadows[m].Draw.Mesh = levels[2];
        if (_paintOf[m] is not { } paint) return;
        paint.SetShaderParameter("colour_map", Standins.Paint($"res://assets/units/{file}_colour.webp"));
        paint.SetShaderParameter("detail_map", Standins.Paint($"res://assets/units/{file}_detail.webp"));
    }
}
