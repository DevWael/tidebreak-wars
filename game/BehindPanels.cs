using Godot;

namespace TidebreakWars.Game;

/// <summary>
/// The panels cover up to a fifth of the battle, and their glass is as good as opaque. All ground, sea and smoke behind them was worked out all the same. So
/// a flat piece lies right before the camera wherever a panel is: what is behind it is hidden, and the graphics card leaves it out. See docs/speed.md.
/// </summary>
public sealed partial class BehindPanels : MeshInstance3D
{
    /// <summary>A layer of its own: a second camera, such as that for the picture of a save, has no panels before it and leaves this one out.</summary>
    public const uint Layer = 1u << 19;
    private const float Rim = 9; // the edge of a panel is not straight, and lets the world through at its corners
    /// <summary>To compare: --panels-hide-nothing, and the speed test.</summary>
    internal static bool Off { get; set; } = OS.GetCmdlineUserArgs().Contains("--panels-hide-nothing"); // no text

    private sealed class Part { public readonly List<Vector2> Now = []; } // corners, three for each triangle
    private static readonly Dictionary<CanvasItem, Part> _parts = [];

    private readonly ImmediateMesh _shape = new();
    private readonly List<Vector2> _all = [], _shown = [];

    public BehindPanels()
    {
        (Mesh, CastShadow, ExtraCullMargin, CustomAabb) = (_shape, ShadowCastingSetting.Off, 16384, new Aabb(-Vector3.One, 2 * Vector3.One));
        Layers = Layer;
        MaterialOverride = new ShaderMaterial { Shader = GD.Load<Shader>("res://behind_panels.gdshader") };
    }

    /// <summary>A panel paints its frame. Called while it paints.</summary>
    internal static void Note(CanvasItem on, Rect2 box)
    {
        if (box.Size.X < 60 || box.Size.Y < 36) return;
        Note(on, [box.Position, new(box.End.X, box.Position.Y), box.End, new(box.Position.X, box.End.Y)]);
    }

    /// <summary>The same for steel of any shape.</summary>
    internal static void Note(CanvasItem on, Vector2[] outline)
    {
        if (on is not HudPart) return; // pages and menus have no battle behind them that anybody waits for
        if (!_parts.TryGetValue(on, out Part? part))
        {
            _parts[on] = part = new Part();
            Part mine = part;
            on.Draw += () => mine.Now.Clear(); // the engine says so before the panel paints, so what it does not paint again is gone
            on.TreeExiting += () => mine.Now.Clear();
        }
        foreach (Vector2[] inner in Geometry2D.OffsetPolygon(outline, -Rim))
            foreach (int corner in Geometry2D.TriangulatePolygon(inner)) part.Now.Add(inner[corner]);
    }

    public override void _EnterTree() => RenderingServer.FramePreDraw += Lay;

    public override void _ExitTree()
    {
        RenderingServer.FramePreDraw -= Lay;
        foreach (CanvasItem one in _parts.Keys.Where(p => !IsInstanceValid(p)).ToArray()) _parts.Remove(one);
    }

    private void Lay()
    {
        _all.Clear();
        if (!Off && IsInsideTree())
        {
            Viewport view = GetViewport();
            Vector2 size = view.GetVisibleRect().Size;
            foreach ((CanvasItem one, Part part) in _parts)
            {
                if (part.Now.Count == 0 || !IsInstanceValid(one) || !one.IsInsideTree() || one.GetViewport() != view || !one.IsVisibleInTree() || !Solid(one)) continue;
                Transform2D way = one.GetGlobalTransformWithCanvas();
                foreach (Vector2 corner in part.Now) _all.Add(way * corner / size);
            }
        }
        if (_all.Count == _shown.Count && _all.SequenceEqual(_shown)) return;
        _shown.Clear();
        _shown.AddRange(_all);
        _shape.ClearSurfaces();
        if (_all.Count == 0) return;
        _shape.SurfaceBegin(Mesh.PrimitiveType.Triangles);
        foreach (Vector2 at in _all) _shape.SurfaceAddVertex(new Vector3(at.X * 2 - 1, 1 - at.Y * 2, 0));
        _shape.SurfaceEnd();
    }

    private static bool Solid(CanvasItem one)
    {
        float seen = one.SelfModulate.A;
        for (Node? node = one; node is CanvasItem item; node = node.GetParent()) seen *= item.Modulate.A;
        return seen > 0.98f;
    }
}
