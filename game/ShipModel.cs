using Godot;

namespace TidebreakWars.Game;

/// <summary>The ghost ship. tools/blender/models/wrecks.py makes it at a quarter of its size, with the bow along +z and its keel at 0.</summary>
public static class ShipModel
{
    private const float Larger = 4, Finer = 330;

    public static void Put(Node3D under)
    {
        Mesh[] levels = UnitModels.LoadLevels("res://assets/scenery/ghost-ship.glb");
        ShaderMaterial paint = Scenery.Paint("ghost-ship");
        paint.SetShaderParameter("glow", 3f);
        Aabb box = levels[1].GetAabb().Merge(levels[2].GetAabb()); // the same for both, so that there is no distance at which neither is drawn
        foreach ((Mesh mesh, float from, float to) in ((Mesh, float, float)[])[(levels[1], 0, Finer), (levels[2], Finer, 0)])
            under.AddChild(new MeshInstance3D { Mesh = mesh, CustomAabb = box, MaterialOverride = paint, Scale = Vector3.One * Larger, VisibilityRangeBegin = from, VisibilityRangeEnd = to });
    }
}
