using Godot;

namespace TidebreakWars.Game;

/// <summary>The ghost ship: tools/blender/models/wrecks.py makes it, at a quarter of its size.</summary>
public static class ShipModel
{
    public static void Put(Node3D under)
    {
        under.AddChild(new MeshInstance3D { Mesh = new BoxMesh { Size = new Vector3(20, 11, 112) }, Position = new Vector3(0, 5.5f, 0) });
        under.AddChild(new MeshInstance3D { Mesh = new BoxMesh { Size = new Vector3(16, 18, 10) }, Position = new Vector3(0, 20, -40) });
    }
}
