using Godot;

namespace TidebreakWars.Game;

// What all machines share: the grain of paint, steel, cloth and wood from near, and the signs of their crews. docs/vehicle-skins.md
public partial class UnitModels
{
    private const string SkinFile = "res://assets/units/skin.webp", SignsFile = "res://assets/units/signs.webp";
    /// <summary>Read before the first battle: see Ahead.cs.</summary>
    internal static readonly string[] Shared = [SkinFile, SignsFile];

    internal static void TellSkin(ShaderMaterial paint)
    {
        paint.SetShaderParameter("skin_map", Ahead.Load<Texture2D>(SkinFile));
        paint.SetShaderParameter("signs_map", Ahead.Load<Texture2D>(SignsFile));
    }
}
