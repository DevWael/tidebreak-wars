using Godot;

namespace TidebreakWars.Game;

/// <summary>
/// Hands a picture to the engine and holds it until the engine has it. C# gives the engine only the address. When nobody uses the picture
/// afterwards, the clean-up of C# may take it in the middle of the call: "Handle is not initialized", or the program ends. The step src/Holder
/// of the build does the same for every call; here it stands in words, and for what the engine makes inside a call. See docs/hunt.md.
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
        // Without these two the call makes empty ones itself, and nobody holds them.
        var (blend, coarser) = (new Godot.Collections.Array<Godot.Collections.Array>(), new Godot.Collections.Dictionary());
        mesh.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, points, blend, coarser, flags);
        GC.KeepAlive(points);
        GC.KeepAlive(blend);
        GC.KeepAlive(coarser);
        GC.KeepAlive(mesh);
    }

    // For src/Holder, which puts one of these behind every call of the engine that gets such a value.
    [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.NoInlining)]
    internal static void Hold(ref Variant value) { }
    [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.NoInlining)]
    internal static void Hold(ref Callable value) { }
}
