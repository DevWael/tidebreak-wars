using Godot;

namespace TidebreakWars.Game;

/// <summary>
/// Many of one shape that are told anew for every picture: they are written into a list here and go to the graphics card in one piece.
/// With the single steps of MultiMesh each of them would cost four calls into the engine. It starts small and grows with the army.
/// </summary>
public sealed class Throng(MultiMesh draw, Node3D? node = null)
{
    private readonly int _numbers = draw.UseCustomData ? 20 : 16; // of each: where it stands (12), its colour (4), what the shader is told (4)
    private readonly Rid _draw = draw.GetRid();
    private float[] _list = new float[8 * (draw.UseCustomData ? 20 : 16)];
    private int _shown = -1, _room, _young = Warm.Pictures;
    private bool _there = true;

    public MultiMesh Draw => draw;
    public int Count { get; private set; }

    /// <summary>An empty list for the graphics card, for models with a colour and four numbers for their shader.</summary>
    public static MultiMesh Empty(Mesh? mesh, bool more = true) => new() { TransformFormat = MultiMesh.TransformFormatEnum.Transform3D, UseColors = true, UseCustomData = more, Mesh = mesh, InstanceCount = 0 };

    /// <summary>A list that is drawn as a child of somebody. With nobody in it, it is not drawn at all: a match has some four hundred lists, and most are empty.</summary>
    public static Throng Under(Node parent, Mesh? mesh, Material paint, Aabb field, GeometryInstance3D.ShadowCastingSetting shadow = GeometryInstance3D.ShadowCastingSetting.On, bool more = true)
    {
        MultiMesh group = Empty(mesh, more);
        var node = new MultiMeshInstance3D { Multimesh = group, MaterialOverride = paint, CastShadow = shadow, CustomAabb = field };
        parent.AddChild(node);
        return new Throng(group, node);
    }

    public void Begin() => Count = 0;

    /// <summary>For a photo a fine shape throws its own shadow. Otherwise a coarse one does it for all.</summary>
    public void Casts(bool own)
    {
        var how = own ? GeometryInstance3D.ShadowCastingSetting.On : GeometryInstance3D.ShadowCastingSetting.Off;
        if (node is GeometryInstance3D drawn && drawn.CastShadow != how) drawn.CastShadow = how;
    }

    internal Material? Worn => (node as GeometryInstance3D)?.MaterialOverride;
    public void Wear(Material paint) { if (node is GeometryInstance3D drawn) drawn.MaterialOverride = paint; }

    public void Put(in Transform3D where, Color colour, Color more = default)
    {
        int at = Count++ * _numbers;
        if (at + _numbers > _list.Length) Array.Resize(ref _list, _list.Length * 2);
        Span<float> to = _list.AsSpan(at, _numbers);
        System.Runtime.InteropServices.MemoryMarshal.AsRef<Row>(System.Runtime.InteropServices.MemoryMarshal.AsBytes(to)).Be(where, colour);
        if (_numbers > 16) System.Runtime.InteropServices.MemoryMarshal.Write(System.Runtime.InteropServices.MemoryMarshal.AsBytes(to[16..]), more);
    }

    /// <summary>One of them as the graphics card wants it: where it stands, row by row, and four numbers.</summary>
    [System.Runtime.InteropServices.StructLayout(System.Runtime.InteropServices.LayoutKind.Sequential)]
    public struct Row
    {
        private float _xx, _yx, _zx, _ox, _xy, _yy, _zy, _oy, _xz, _yz, _zz, _oz;
        private Color _four;

        public void Be(in Transform3D where, Color four)
        {
            (_xx, _yx, _zx, _ox) = (where.Basis.X.X, where.Basis.Y.X, where.Basis.Z.X, where.Origin.X);
            (_xy, _yy, _zy, _oy) = (where.Basis.X.Y, where.Basis.Y.Y, where.Basis.Z.Y, where.Origin.Y);
            (_xz, _yz, _zz, _oz) = (where.Basis.X.Z, where.Basis.Y.Z, where.Basis.Z.Z, where.Origin.Z);
            _four = four;
        }
    }

    /// <summary>All are told: the graphics card gets them.</summary>
    public void End()
    {
        // For the first pictures of a match one is drawn although nobody is there, too small to see: so the graphics card gets its shaders ready while the match loads.
        if (_young > 0 && Count == 0) Put(new Transform3D(Basis.FromScale(Vector3.One * 0.0001f), Vector3.Down * 50), Colors.Black);
        if (Count > 0)
        {
            if (_room != _list.Length) { _room = _list.Length; draw.InstanceCount = _room / _numbers; _shown = -1; }
            RenderingServer.MultimeshSetBuffer(_draw, _list);
        }
        if (_shown != Count) draw.VisibleInstanceCount = _shown = Count;
        if (_young > 0) _young--;
        else if (_there != Count > 0) { _there = Count > 0; if (node != null) node.Visible = _there; }
    }
}

/// <summary>What the graphics card has to see once before it is needed, or it would stop for a moment in the middle of the battle.</summary>
public static class Warm
{
    /// <summary>So many pictures are drawn behind the loading screen.</summary>
    public const int Pictures = 4;

    /// <summary>Draws something from the first picture on, wherever it is, and after that only when it is in view.</summary>
    public static T Up<T>(T one) where T : GeometryInstance3D
    {
        one.ExtraCullMargin = 2000;
        int left = Pictures;
        void Count()
        {
            if (!GodotObject.IsInstanceValid(one)) { ((SceneTree)Engine.GetMainLoop()).ProcessFrame -= Count; return; }
            if (!one.IsInsideTree() || --left > 0) return;
            one.ExtraCullMargin = 0;
            ((SceneTree)Engine.GetMainLoop()).ProcessFrame -= Count;
        }
        ((SceneTree)Engine.GetMainLoop()).ProcessFrame += Count;
        return one;
    }
}

/// <summary>The six sides of what a camera sees, for whoever leaves out what is not in view. The engine hands them over once for each picture.</summary>
public sealed class Edges
{
    private readonly Plane[] _sides = new Plane[6];
    private int _count;
    private Vector3 _eye;
    private float _points;

    public Vector3 Eye => _eye;

    public void Look(Camera3D camera)
    {
        _count = 0;
        if (!camera.IsInsideTree()) return;
        _eye = camera.GlobalPosition;
        _points = (Weigh.Lines > 0 ? Weigh.Lines : camera.GetWindow().Size.Y * camera.GetViewport().Scaling3DScale) / (2 * Mathf.Tan(Mathf.DegToRad(camera.Fov) / 2));
        _count = Of(camera, _sides);
    }

    // Seven kinds of things ask for the same camera in the same picture, and the engine makes a list of six objects for each answer.
    private static readonly Plane[] _last = new Plane[6];
    private static (ulong Picture, ulong Camera, Transform3D Stands, float Wide) _lastOf;
    private static int _lastCount;

    /// <summary>The sides of what a camera sees. The list of the engine is given back at once: what waits to be cleared away makes a clean-up longer.</summary>
    public static int Of(Camera3D camera, Span<Plane> into)
    {
        var now = (Engine.GetProcessFrames(), camera.GetInstanceId(), camera.GlobalTransform, camera.Fov);
        if (_lastOf != now)
        {
            _lastCount = 0;
            Godot.Collections.Array<Plane> sides = camera.GetFrustum();
            foreach (Plane side in sides) if (_lastCount < _last.Length) _last[_lastCount++] = side;
            ((Godot.Collections.Array)sides).Dispose();
            _lastOf = now;
        }
        int count = Math.Min(_lastCount, into.Length);
        _last.AsSpan(0, count).CopyTo(into);
        return count;
    }

    /// <summary>How many points of the picture something of this size is long at a place.</summary>
    public float PointsOf(Vector3 place, float size) => size * _points / Math.Max(1, (place - _eye).Length());

    /// <summary>Whether something of this size at a place could be in the picture.</summary>
    public bool See(Vector3 place, float size)
    {
        for (int n = 0; n < _count; n++) if (_sides[n].DistanceTo(place) > size) return false;
        return true;
    }
}
