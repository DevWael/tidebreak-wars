using Godot;

namespace TidebreakWars.Game;

// Below the flag of a person flies a small pennant in his colour with his crest: two who lead the same country are told apart by it. docs/own-name.md
public partial class Flags
{
    private const float Long = 6.0f, Tall = 3.5f, Under = 0.55f; // in m, and the gap below the flag
    private readonly List<MeshInstance3D> _pennants = [];
    private readonly Dictionary<Texture2D, ShaderMaterial> _painted = [];
    private static ArrayMesh? _swallow;
    private int _flown;

    /// <summary>How many fly now, for the self-test.</summary>
    internal int Flown => _flown;

    /// <summary>On the pole of the flag that was drawn before it, as high as that is hoisted.</summary>
    /// <param name="called">The person with his crest.</param>
    public void Pennant(string called, Color colour, Vector3 place, float size, float hoist = 1)
    {
        int crest = Together.Called.CrestOf(called);
        if (!Crest.IsThere(crest) || hoist <= 0.05f) return;
        if (_flown == _pennants.Count)
        {
            var one = new MeshInstance3D { Mesh = _swallow ??= Swallow(), CastShadow = GeometryInstance3D.ShadowCastingSetting.DoubleSided };
            AddChild(one);
            _pennants.Add(one);
        }
        Texture2D cloth = Crest.Cloth(crest, colour);
        if (!_painted.TryGetValue(cloth, out ShaderMaterial? paint))
        {
            _painted[cloth] = paint = new ShaderMaterial { Shader = _shader };
            paint.Tell("flag_map", cloth);
            paint.Tell("phase", _painted.Count * 2.3f + 1);
        }
        MeshInstance3D pennant = _pennants[_flown++];
        float top = Mathf.Lerp(High / 2 + 0.3f, Pole - High / 2 - 0.2f, hoist) - High / 2 - Under;
        pennant.Visible = true;
        pennant.MaterialOverride = paint;
        // It comes out of the foot of the pole with the flag.
        float grown = Mathf.Clamp(top / Tall, 0.02f, 1);
        pennant.Transform = new Transform3D(new Basis(Vector3.Up, _turn) * Basis.FromScale(Vector3.One * size), place) * new Transform3D(Basis.FromScale(new Vector3(Long, Tall * grown, 1)), new Vector3(0.1f, top - Tall * grown / 2, 0));
    }

    /// <summary>Makes what these will need, while the match loads: a cloth from the disk and a crest that is painted take 5 ms, and would take them in the middle of a picture.</summary>
    public void Ready(IEnumerable<(Nation? Nation, string? Called, Color Colour)> who)
    {
        foreach ((Nation? nation, string? called, Color colour) in who)
        {
            Draw(nation, Vector3.Zero, 1);
            if (called != null) Pennant(called, colour, Vector3.Zero, 1);
        }
        (_next, _flown) = (0, 0);
        End();
    }

    private void BeginPennants() => _flown = 0;
    private void EndPennants() { for (int n = _flown; n < _pennants.Count; n++) _pennants[n].Visible = false; }

    private const float Notch = 0.30f;
    /// <summary>How much of its height the cloth still has at a part of its length.</summary>
    private static float Width(float far) => 1 - 0.38f * Mathf.SmoothStep(0.45f, 1, far);

    /// <summary>The edge of the cloth, for the light seam along it: from 0 to 1 both ways.</summary>
    internal static IEnumerable<Vector2> Edge()
    {
        for (int n = 0; n <= 10; n++) yield return new(n / 10f, 0.5f - Width(n / 10f) / 2);
        yield return new(1 - Notch, 0.5f);
        for (int n = 10; n >= 0; n--) yield return new(n / 10f, 0.5f + Width(n / 10f) / 2);
    }

    /// <summary>One part wide and one high, smaller towards its end and with two tails. The cloth lies on it as it is, so the crest keeps its shape.</summary>
    private static ArrayMesh Swallow()
    {
        const int along = 16, up = 6;
        var points = new List<Vector3>();
        var cloth = new List<Vector2>();
        var order = new List<int>();
        for (int y = 0; y <= up; y++)
            for (int x = 0; x <= along; x++)
            {
                float side = 2f * y / up - 1, far = x / (float)along * (1 - Notch * (1 - Math.Abs(side))), high = side / 2 * Width(far);
                points.Add(new Vector3(far, high, 0));
                cloth.Add(new Vector2(far, 0.5f - high));
                if (x == along || y == up) continue;
                int at = y * (along + 1) + x;
                order.AddRange([at, at + along + 1, at + 1, at + 1, at + along + 1, at + along + 2]);
            }
        var all = new Godot.Collections.Array();
        all.Resize((int)Mesh.ArrayType.Max);
        all[(int)Mesh.ArrayType.Vertex] = points.ToArray();
        all[(int)Mesh.ArrayType.Normal] = Enumerable.Repeat(Vector3.Back, points.Count).ToArray();
        all[(int)Mesh.ArrayType.TexUV] = cloth.ToArray();
        all[(int)Mesh.ArrayType.Index] = order.ToArray();
        var mesh = new ArrayMesh();
        Handed.Surface(mesh, all);
        return mesh;
    }
}
