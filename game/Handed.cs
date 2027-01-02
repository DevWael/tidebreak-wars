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

    /// <summary>
    /// A picture of a page. Pages come and go and ask for the same ones again and again. When nobody in C# holds one, the clean-up lets it go in the very moment in which the engine hands it out
    /// once more: "Handle is not initialized". So the small ones stay for good, all together some MB, and of the large ones those that were asked for last. docs/hunt.md
    /// </summary>
    public static Texture2D Picture(string name)
    {
        if (_small.TryGetValue(name, out Texture2D? kept)) return kept;
        int at = _large.FindIndex(l => l.Name == name);
        Texture2D picture = at >= 0 ? _large[at].Picture : Soft.Take(FileOf(name));
        if (picture.GetWidth() * picture.GetHeight() <= Small) return _small[name] = picture;
        if (at >= 0) _large.RemoveAt(at);
        _large.Add((name, picture));
        if (_large.Count > Large) _large.RemoveAt(0);
        return picture;
    }

    private static string FileOf(string name) => $"res://assets/menu/{name}.webp"; // no text

    /// <summary>The same, or nothing as long as it comes from the disk. Whoever gets nothing asks again with the next picture.</summary>
    public static Texture2D? PictureSoon(string name)
    {
        if (Soft.AtOnce || _small.ContainsKey(name) || _large.Exists(l => l.Name == name)) return Picture(name);
        Soft.Ask(FileOf(name));
        return Soft.Has(FileOf(name)) ? Picture(name) : null;
    }

    private const int Small = 100_000, Large = 10; // points of a small one; so many large ones
    private static readonly Dictionary<string, Texture2D> _small = [];
    private static readonly List<(string Name, Texture2D Picture)> _large = [];

    /// <summary>
    /// Lets go of a picture that was handed over, on whatever thread. The engine puts a picture that comes from another thread in a queue and lets go of it on the main thread later.
    /// Who lets go of it beside that at the same moment gets "Handle is not initialized". So here both happen on the main thread, one after the other. docs/hunt.md
    /// </summary>
    public static void Leave(Image picture)
    {
        if (OS.GetThreadCallerId() == OS.GetMainThreadId()) picture.Dispose();
        else Callable.From(picture.Dispose).CallDeferred();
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
