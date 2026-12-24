using Godot;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

/// <summary>Simple shapes that can be told apart by outline: a low tank, a wedge on a skirt, and a long ship.</summary>
public static class UnitShapes
{
    public static readonly Color[] TeamColour = [new("2f7fd0"), new("c8412f")];
    public static readonly float[] Height = [3.4f, 3f, 6.5f];
    private static readonly Color Dark = new("4a5157"), Paint = Colors.White;

    public static Mesh Build(Mover kind)
    {
        var tool = new SurfaceTool();
        tool.Begin(Mesh.PrimitiveType.Triangles);
        switch (kind)
        {
            case Mover.Tank:
                Add(tool, new BoxMesh { Size = new Vector3(5.2f, 1.3f, 7.6f) }, new Vector3(0, 0.75f, 0), Dark);
                Add(tool, new PrismMesh { Size = new Vector3(4.6f, 0.9f, 7f) }, new Vector3(0, 1.8f, 0), Paint);
                Add(tool, new BoxMesh { Size = new Vector3(3f, 1.1f, 3.2f) }, new Vector3(0, 2.6f, -0.4f), Paint);
                Add(tool, new BoxMesh { Size = new Vector3(0.5f, 0.5f, 5f) }, new Vector3(0, 2.7f, 3.4f), Dark);
                break;
            case Mover.Hover:
                Add(tool, new CylinderMesh { TopRadius = 1.9f, BottomRadius = 2.3f, Height = 0.9f, RadialSegments = 10 }, new Vector3(0, 0.45f, -1), Dark);
                Add(tool, new BoxMesh { Size = new Vector3(3.4f, 1f, 4.4f) }, new Vector3(0, 1.2f, -0.6f), Paint);
                Add(tool, new CylinderMesh { TopRadius = 0.1f, BottomRadius = 1.7f, Height = 2.6f, RadialSegments = 4 }, new Vector3(0, 1.2f, 2.6f), Paint, new Vector3(Mathf.Pi / 2, 0, 0));
                Add(tool, new BoxMesh { Size = new Vector3(2.6f, 1.6f, 0.5f) }, new Vector3(0, 2.2f, -2.7f), Dark);
                break;
            default:
                Add(tool, new BoxMesh { Size = new Vector3(6.4f, 2.4f, 18f) }, new Vector3(0, 1.4f, -2.5f), Dark);
                Add(tool, new CylinderMesh { TopRadius = 0.2f, BottomRadius = 4.4f, Height = 6.5f, RadialSegments = 4 }, new Vector3(0, 1.4f, 9.6f), Dark, new Vector3(Mathf.Pi / 2, 0, 0));
                Add(tool, new BoxMesh { Size = new Vector3(5f, 1f, 14f) }, new Vector3(0, 3f, -3f), Paint);
                Add(tool, new BoxMesh { Size = new Vector3(3.6f, 3.4f, 5f) }, new Vector3(0, 5f, -3.5f), Paint);
                Add(tool, new BoxMesh { Size = new Vector3(2.4f, 1.2f, 2.6f) }, new Vector3(0, 3.6f, 4.6f), Paint);
                Add(tool, new BoxMesh { Size = new Vector3(0.5f, 0.5f, 4f) }, new Vector3(0, 3.8f, 7.4f), Dark);
                break;
        }
        tool.SetMaterial(new StandardMaterial3D { VertexColorUseAsAlbedo = true, VertexColorIsSrgb = true, Roughness = 0.75f });
        return tool.Commit();
    }

    private static void Add(SurfaceTool into, PrimitiveMesh part, Vector3 place, Color colour, Vector3 turn = default)
    {
        Godot.Collections.Array data = part.GetMeshArrays();
        Vector3[] points = data[(int)Mesh.ArrayType.Vertex].AsVector3Array(), normals = data[(int)Mesh.ArrayType.Normal].AsVector3Array();
        Basis basis = Basis.FromEuler(turn);
        foreach (int index in data[(int)Mesh.ArrayType.Index].AsInt32Array())
        {
            into.SetColor(colour);
            into.SetNormal(basis * normals[index]);
            into.AddVertex(basis * points[index] + place);
        }
    }
}
