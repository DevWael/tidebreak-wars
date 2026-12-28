using Godot;

namespace TidebreakWars.Game;

/// <summary>
/// Many of one shape that are told anew for every picture: they are written into a list here and go to the graphics card in one piece.
/// With the single steps of MultiMesh each of them would cost four calls into the engine. It starts small and grows with the army.
/// </summary>
public sealed class Throng(MultiMesh draw)
{
    private readonly int _numbers = draw.UseCustomData ? 20 : 16; // of each: where it stands (12), its colour (4), what the shader is told (4)
    private readonly Rid _draw = draw.GetRid();
    private float[] _list = new float[8 * (draw.UseCustomData ? 20 : 16)];
    private int _shown = -1, _room;

    public MultiMesh Draw => draw;
    public int Count { get; private set; }

    /// <summary>An empty list for the graphics card, for models with a colour and four numbers for their shader.</summary>
    public static MultiMesh Empty(Mesh? mesh, bool more = true) => new() { TransformFormat = MultiMesh.TransformFormatEnum.Transform3D, UseColors = true, UseCustomData = more, Mesh = mesh, InstanceCount = 0 };

    public void Begin() => Count = 0;

    public void Put(in Transform3D where, Color colour, Color more = default)
    {
        int at = Count++ * _numbers;
        if (at + _numbers > _list.Length) Array.Resize(ref _list, _list.Length * 2);
        Span<float> to = _list.AsSpan(at, _numbers);
        (Vector3 x, Vector3 y, Vector3 z, Vector3 o) = (where.Basis.X, where.Basis.Y, where.Basis.Z, where.Origin);
        (to[0], to[1], to[2], to[3]) = (x.X, y.X, z.X, o.X);
        (to[4], to[5], to[6], to[7]) = (x.Y, y.Y, z.Y, o.Y);
        (to[8], to[9], to[10], to[11]) = (x.Z, y.Z, z.Z, o.Z);
        (to[12], to[13], to[14], to[15]) = (colour.R, colour.G, colour.B, colour.A);
        if (_numbers > 16) (to[16], to[17], to[18], to[19]) = (more.R, more.G, more.B, more.A);
    }

    /// <summary>All are told: the graphics card gets them.</summary>
    /// <param name="never">There is always one, or the first would hold up a picture. With nothing to show it is too small to see.</param>
    public void End(bool never = false)
    {
        if (never && Count == 0) Put(new Transform3D(Basis.FromScale(Vector3.One * 0.0001f), Vector3.Down * 50), Colors.Black);
        if (Count > 0)
        {
            if (_room != _list.Length) { _room = _list.Length; draw.InstanceCount = _room / _numbers; _shown = -1; }
            RenderingServer.MultimeshSetBuffer(_draw, _list);
        }
        if (_shown != Count) draw.VisibleInstanceCount = _shown = Count;
    }
}

/// <summary>The six sides of what a camera sees, for whoever leaves out what is not in view. The engine hands them over once for each picture.</summary>
public sealed class Edges
{
    private readonly Plane[] _sides = new Plane[6];
    private int _count;

    public void Look(Camera3D camera)
    {
        _count = 0;
        if (!camera.IsInsideTree()) return;
        foreach (Plane side in camera.GetFrustum()) if (_count < 6) _sides[_count++] = side;
    }

    /// <summary>Whether something of this size at a place could be in the picture.</summary>
    public bool See(Vector3 place, float size)
    {
        for (int n = 0; n < _count; n++) if (_sides[n].DistanceTo(place) > size) return false;
        return true;
    }
}
