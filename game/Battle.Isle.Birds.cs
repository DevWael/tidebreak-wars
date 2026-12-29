using Godot;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

// Gulls live on the walking island. They say how large it is, and they are the first to know: when it stirs, breaks or falls, all of them fly up.
// And how the view keeps above it, or whoever looks from near would be inside the rock.
public partial class Battle
{
    private const int IsleGulls = 170;
    private MultiMesh? _isleGulls;
    private float _isleRound;                               // how far they have flown, so that they can fly faster and never jump
    private float _isleRaise;                               // how much higher the view is over it

    private void FlyIsleGulls(IsleView isle, float tick, float delta)
    {
        if (_isleGulls == null)
        {
            _isleGulls = new MultiMesh { TransformFormat = MultiMesh.TransformFormatEnum.Transform3D, UseCustomData = true, Mesh = SeaLife.GullShape(), InstanceCount = IsleGulls };
            AddChild(new MultiMeshInstance3D { Multimesh = _isleGulls, MaterialOverride = new ShaderMaterial { Shader = GD.Load<Shader>("res://gull.gdshader") }, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off, CustomAabb = new Aabb(-4000, -100, -4000, 8000, 400, 8000) });
        }
        float Since(int from) => from > 0 ? (tick - from) / Tide.TicksPerSecond : float.MaxValue;
        float stirred = Math.Min(isle.State is IsleState.Rises or IsleState.Shakes ? Since(isle.Since) : float.MaxValue, Math.Min(Since(isle.Broke), Math.Min(Since(isle.Turned), Since(isle.FellAt))));
        // Up and out within three seconds, and home again in a minute.
        float wild = stirred > 90 ? 0 : Mathf.SmoothStep(0, 3, stirred) * Mathf.SmoothStep(80, 18, stirred);
        _isleRound += delta * (1 + 1.4f * wild);
        float size = 0.85f * Math.Clamp(_zoom / 140, 0.8f, 1.5f); // two m from tip to tip, and only a little more from far, or they would make it small
        Vector3 peak = _isle!.On(new Vector3(0, 0, -12));
        for (int n = 0; n < IsleGulls; n++)
        {
            float luck = n * 0.618f % 1, other = n * 0.377f % 1, near = 14 + 58 * luck * luck, wide = Mathf.Lerp(near * (n % 4 == 0 ? 1.5f : 1), 70 + 90 * other, wild);
            float speed = (6.5f + 3 * other) / near * (n % 3 == 0 ? -1 : 1), angle = n * 2.4f + _isleRound * speed;
            (float sin, float cos) = MathF.SinCos(angle);
            float high = (n % 4 == 0 ? 30 + 12 * other : 62 + 26 * other) + 3 * MathF.Sin(_isleRound * 0.5f + n) + wild * (14 + 24 * luck);
            Vector3 at = peak + new Vector3(cos * wide, high, sin * wide * 0.85f), ahead = new Vector3(-sin, 0, cos) * Math.Sign(speed);
            Basis turn = Basis.LookingAt(-ahead, Vector3.Up) * new Basis(Vector3.Back, -0.4f * Math.Sign(speed));
            float glide = Mathf.SmoothStep(-0.2f, 0.5f, MathF.Sin(_isleRound * 0.8f + n * 3)) * (1 - wild);
            _isleGulls.SetInstanceTransform(n, new Transform3D(turn.Scaled(Vector3.One * size), at));
            _isleGulls.SetInstanceCustomData(n, new Color(Mathf.Lerp(1, 0.12f, glide), (_isleRound * 14 + n * 7) % Mathf.Tau, 0, 0));
        }
        _isleGulls.VisibleInstanceCount = _night is { Dark: > 0.75f } ? IsleGulls / 4 : IsleGulls;
    }

    /// <summary>How much higher the view has to be over the island. From far it changes nothing.</summary>
    private float RaisedOverIsle(float delta)
    {
        if (Now.Isle is not { } isle) return 0;
        Vector2 off = new Vector2(_focus.X, _focus.Z) - isle.Place, face = isle.Face.Normalized();
        float side = off.X * face.Y - off.Y * face.X, ahead = off.Dot(face), oval = new Vector2(side / (IslePlan.Wide / 1000f), ahead / (IslePlan.Long / 1000f)).Length();
        float deck = IsleView.FloorAt(_terrain.Land, isle.Place.X, isle.Place.Y) + (IslePlan.Deck + IslePlan.Stands * isle.LiftAt(Now.Tick)) / 1000f;
        float wanted = isle.FellAt > 0 ? 0 : Math.Max(0, deck) * Mathf.SmoothStep(1.5f, 0.95f, oval) * Mathf.SmoothStep(330, 200, _zoom);
        return _isleRaise = delta <= 0 || Math.Abs(wanted - _isleRaise) < 0.01f ? wanted : Mathf.Lerp(_isleRaise, wanted, 1 - Mathf.Exp(-3.5f * delta));
    }
}
