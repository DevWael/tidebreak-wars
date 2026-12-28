using Godot;

namespace TidebreakWars.Game;

/// <summary>
/// Hands a picture to the engine and holds it until the engine has it. C# gives the engine only the address. When nobody uses the picture
/// afterwards, the clean-up of C# may take it in the middle of the call: "Handle is not initialized", or the program ends. So a picture that was
/// made for one call never goes into ImageTexture.CreateFromImage or SetImage directly. See docs/hunt.md.
/// </summary>
public static class Handed
{
    public static ImageTexture Texture(Image picture)
    {
        var made = ImageTexture.CreateFromImage(picture);
        GC.KeepAlive(picture);
        return made;
    }

    /// <summary>Shows another picture, which is let go afterwards.</summary>
    public static void Over(ImageTexture old, Image picture)
    {
        old.SetImage(picture);
        picture.Dispose();
        GC.KeepAlive(old);
    }

    /// <summary>One more surface of triangles for a mesh.</summary>
    public static void Surface(ArrayMesh mesh, Godot.Collections.Array points, Mesh.ArrayFormat flags = 0)
    {
        mesh.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, points, flags: flags);
        GC.KeepAlive(points);
        GC.KeepAlive(mesh);
    }
}
