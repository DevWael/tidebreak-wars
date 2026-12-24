using Godot;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

/// <summary>The floats that a crossing rig lays on the water around itself. They unfold when it stands still and come in when it leaves.</summary>
public sealed partial class Pontoons : MultiMeshInstance3D
{
    /// <summary>How high their road lies above the water, in m.</summary>
    public const float High = 0.55f;
    private const float Piece = 4.4f;
    private readonly float[] _open = new float[1000];
    private readonly int[] _whose = new int[1000];
    private int _next;

    public Pontoons()
    {
        var steel = new ShaderMaterial { Shader = GD.Load<Shader>("res://legs.gdshader") };
        Multimesh = new MultiMesh { TransformFormat = MultiMesh.TransformFormatEnum.Transform3D, UseColors = true, UseCustomData = true, Mesh = new BoxMesh { Size = new Vector3(Piece - 0.25f, 0.7f, Piece - 0.25f) }, InstanceCount = 800, VisibleInstanceCount = 0 };
        MaterialOverride = steel;
        CustomAabb = new Aabb(new Vector3(-50, -20, -50), new Vector3(Landscape.MapWide + 100, 60, Landscape.MapHigh + 100));
    }

    public void Begin() => _next = 0;

    /// <param name="reach">Of the floats, in m.</param>
    /// <param name="still">The rig stands on water that is deep enough.</param>
    public void Draw(int unit, int id, Vector3 place, float heading, float reach, bool still, float level, Color paint, float delta, Func<Vector3, float> ground)
    {
        if (_whose[unit] != id) (_whose[unit], _open[unit]) = (id, 0);
        _open[unit] = Mathf.MoveToward(_open[unit], still ? 1 : 0, delta / 2.5f);
        if (_open[unit] <= 0) return;
        var turn = new Basis(Vector3.Up, heading);
        int most = (int)(reach / Piece);
        for (int x = -most; x <= most; x++)
            for (int z = -most; z <= most; z++)
            {
                float far = Mathf.Sqrt(x * x + z * z) * Piece;
                // The rig itself is the middle.
                if (far > reach || Math.Abs(x) < 1 && Math.Abs(z) < 2 || _next >= Multimesh.InstanceCount) continue;
                float open = Mathf.Clamp(_open[unit] * 2 - far / reach, 0, 1);
                if (open <= 0) continue;
                Vector3 at = place + turn * new Vector3(x * Piece, 0, z * Piece) * (0.4f + 0.6f * open);
                if (ground(at) > level - 0.2f) continue;
                at.Y = level + High - 0.35f + 0.06f * Mathf.Sin(level * 40 + x * 1.7f + z * 2.3f + Time.GetTicksMsec() * 0.0012f) - 1.2f * (1 - open);
                Multimesh.SetInstanceTransform(_next, new Transform3D(turn, at));
                Multimesh.SetInstanceColor(_next, paint);
                Multimesh.SetInstanceCustomData(_next++, default);
            }
    }

    public void End() => Multimesh.VisibleInstanceCount = _next;
}
