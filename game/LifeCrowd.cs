using Godot;

namespace TidebreakWars.Game;

/// <summary>Draws the living things of a map: one call for each kind and level of detail, and nothing for what nobody can see.</summary>
public sealed partial class LifeCrowd : Node3D
{
    private const int Numbers = 20; // of one in the list: where it stands (12), its colour and bend (4), how it moves (4)
    /// <summary>Points on the screen: larger things get the fine model, smaller ones nothing at all.</summary>
    private const float Fine = 34, Least = 4;

    private sealed class Group
    {
        public required MultiMesh Crowd;
        public required Node3D Draw;
        public float[] List = new float[16 * Numbers];
        public int Count, Shown;
    }

    private readonly Group?[] _groups = new Group?[Enum.GetValues<LifeKind>().Length * 2];
    private readonly ShaderMaterial _living = new() { Shader = GD.Load<Shader>("res://life.gdshader") }, _things = new() { Shader = GD.Load<Shader>("res://life.gdshader") };
    private readonly Landscape? _land;
    private readonly Plane[] _edges = new Plane[6];
    private int _sides;
    private Vector3 _eye;
    private float _points, _drawn; // how large 1 m is at a distance of 1 m: in the window, and in the 3D picture, which may have fewer points

    /// <summary>How many were drawn in the last picture, with how many triangles and calls.</summary>
    public int Drawn { get; private set; }
    public int Triangles { get; private set; }
    public int Calls { get; private set; }

    public LifeCrowd(Landscape? land)
    {
        _land = land;
        _things.Tell("stays", 1f);
    }

    /// <summary>What colours of skin the people of this land have: from 0, fair, to 1, deep brown.</summary>
    public void Dress(Vector2 skins) => _living.Tell("skins", skins);

    /// <summary>From far away people, animals and cars are drawn a little larger, or nobody would notice them from the normal height.</summary>
    public float Grown { get; private set; } = 1;

    /// <summary>How many points of the 3D picture 1 m is at a distance of 1 m.</summary>
    public float Points => _drawn;

    public void Begin(Camera3D camera, float zoom)
    {
        Grown = 1 + 0.4f * Mathf.SmoothStep(80, 200, zoom);
        foreach (Group? group in _groups) if (group != null) group.Count = 0;
        _sides = 0;
        if (camera.IsInsideTree()) _sides = Edges.Of(camera, _edges);
        _eye = camera.GlobalPosition;
        _points = camera.GetWindow().Size.Y / (2 * Mathf.Tan(Mathf.DegToRad(camera.Fov) / 2));
        _drawn = _points * camera.GetViewport().Scaling3DScale;
    }

    /// <summary>Whether something of this size would be seen at a place, for whoever wants to save the work.</summary>
    public bool Sees(Vector3 place, float size)
    {
        for (int n = 0; n < _sides; n++) if (_edges[n].DistanceTo(place) > size) return false;
        return size * _points / (place - _eye).Length() > Least;
    }

    /// <param name="dye">The colour of this one.</param>
    /// <param name="bend">How far the back is bent.</param>
    /// <param name="phase">See life.gdshader: where it is in its step, how far it steps or whether its lamp is lit, how far arms, neck or wings are lifted, and how far they work.</param>
    public void Put(LifeKind kind, in Transform3D where, Color dye, float bend = 0, float phase = 0, float stride = 0, float lift = 0, float work = 0)
    {
        Basis b = LifeModels.Grows(kind) ? where.Basis.Scaled(Vector3.One * Grown) : where.Basis;
        float size = LifeModels.SizeOf(kind) * b.Y.Length();
        for (int n = 0; n < _sides; n++) if (_edges[n].DistanceTo(where.Origin) > size + 3) return; // and its shadow
        float seen = size * _points / (where.Origin - _eye).Length();
        if (seen < Least) return;
        bool far = seen * _drawn < Fine * _points;
        int at = (int)kind * 2 + (far ? 1 : 0);
        Group group = _groups[at] ??= Make(kind, far);
        if ((group.Count + 1) * Numbers > group.List.Length) Array.Resize(ref group.List, group.List.Length * 2);
        Span<float> to = group.List.AsSpan(group.Count++ * Numbers, Numbers);
        (to[0], to[1], to[2], to[3]) = (b.X.X, b.Y.X, b.Z.X, where.Origin.X);
        (to[4], to[5], to[6], to[7]) = (b.X.Y, b.Y.Y, b.Z.Y, where.Origin.Y);
        (to[8], to[9], to[10], to[11]) = (b.X.Z, b.Y.Z, b.Z.Z, where.Origin.Z);
        (to[12], to[13], to[14], to[15]) = (dye.R, dye.G, dye.B, bend);
        (to[16], to[17], to[18], to[19]) = (phase, stride, lift, work);
    }

    private Group Make(LifeKind kind, bool far)
    {
        ArrayMesh mesh = far ? LifeModels.Far(kind) : LifeModels.Near(kind);
        var crowd = new MultiMesh { TransformFormat = MultiMesh.TransformFormatEnum.Transform3D, UseColors = true, UseCustomData = true, Mesh = mesh, InstanceCount = 16, VisibleInstanceCount = 0 };
        var draw = new MultiMeshInstance3D { Multimesh = crowd, MaterialOverride = LifeModels.Stays(kind) ? _things : _living, CustomAabb = Landscape.Field(_land, new Vector3(-50, -20, -50), new Vector3(740, 120, 680)), CastShadow = GeometryInstance3D.ShadowCastingSetting.On };
        AddChild(draw);
        return new Group { Crowd = crowd, Draw = draw };
    }

    public void End()
    {
        (Drawn, Triangles, Calls) = (0, 0, 0);
        foreach (Group? group in _groups)
        {
            if (group == null) continue;
            if (group.Count > 0)
            {
                if (group.Crowd.InstanceCount * Numbers != group.List.Length) group.Crowd.InstanceCount = group.List.Length / Numbers;
                group.Crowd.Buffer = group.List;
                Drawn += group.Count;
                Calls++;
                Triangles += group.Count * ((ArrayMesh)group.Crowd.Mesh).SurfaceGetArrayLen(0) / 3;
            }
            if (group.Shown != group.Count) { group.Crowd.VisibleInstanceCount = group.Shown = group.Count; group.Draw.Visible = group.Count > 0; }
        }
    }
}
