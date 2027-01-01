using Godot;

namespace TidebreakWars.Game;

/// <summary>How an aircraft goes down.</summary>
public enum FallKind : byte
{
    Spiral,     // a fighter: it rolls over the wing that was hit, faster and faster
    Leaf,       // all wing: it hangs, slips to one side and to the other, and turns flat
    Dive,       // heavy or fast: nose down, far ahead, with a slow roll
    Flutter,    // light: it swings like a sheet of paper, and turns
    Whirl,      // what hangs under a rotor: it turns around itself, slowly at first
    Drop,       // a bird: it folds up and falls head first
    Tumble,     // small things turn over and over
    Sinks,      // gas: where the rules have it
}

public sealed partial class Collapse
{
    private Func<float, Vector3>? _falls;
    private Func<float, Basis>? _leans;

    /// <summary>Where a place on an aircraft is while it falls in one piece.</summary>
    public Vector3 At(Vector3 spot, float time) => _carry is { } carry && _scene.How == Ruin.Crash ? carry(0, Math.Min(time, Bang)) * spot : spot;

    /// <summary>Each kind in its own way. Every one begins as it flew, and is down after 1.6 to 2.8 s.</summary>
    private void FallsAs(Vector3 speed, float side, float wind)
    {
        Basis frame = _scene.Stands.Basis.Orthonormalized();
        Vector3 nose = frame.Z, across = frame.X, flat = Flat(speed) == Vector3.Zero ? Flat(nose) : Flat(speed), beside = new(flat.Z, 0, -flat.X);
        float beat = Any(0.9f, 1.1f);
        (Func<float, Vector3> Falls, Func<float, Basis> Leans) both = _scene.Down switch
        {
            FallKind.Leaf => (t => speed * (t * 0.80f - 0.10f * t * t) + beside * side * (3.2f * Mathf.Sin(t * 2.5f * beat) * Math.Min(1, t)) + Vector3.Down * (2.2f * t * t + 0.35f * t * t * t) + Vector3.Up * (0.7f * Mathf.Sin(t * 5 * beat) * Math.Min(1, t)),
                t => new Basis(Vector3.Up, side * 0.55f * t * t) * new Basis(nose, -side * (0.75f * Mathf.Sin(t * 2.5f * beat + 0.6f) * Math.Min(1, t * 1.5f) + 0.15f * t)) * new Basis(across, 0.22f * Mathf.Sin(t * 1.9f))),
            FallKind.Dive => (t => speed * (t * 1.02f) + beside * side * 0.9f * t * t + Vector3.Down * (1.0f * t * t + 1.25f * t * t * t),
                t => new Basis(beside, Math.Min(0.95f, 0.16f * t + 0.24f * t * t)) * new Basis(flat, -side * (0.35f * t + 0.32f * t * t))),
            FallKind.Flutter => (t => speed * (t * 0.55f) + beside * side * (4.2f * Mathf.Sin(t * 3.1f * beat) * Math.Min(1, t)) + Vector3.Up * (1.8f * t * Mathf.Exp(-1.6f * t)) + Vector3.Down * (1.1f * t * t + 0.75f * t * t * t), // light as it is, it takes its time
                t => new Basis(Vector3.Up, side * 1.9f * t) * new Basis(nose, -side * 1.05f * Mathf.Sin(t * 3.1f * beat + 0.5f) * Math.Min(1, t * 2)) * new Basis(across, 0.45f * Mathf.Sin(t * 4.1f))),
            FallKind.Whirl => (t => speed * (t * 0.72f) + (beside * Mathf.Sin(t * t * 2.3f) + flat * (1 - Mathf.Cos(t * t * 2.3f))) * side * 1.5f + Vector3.Down * (2.4f * t * t + 0.9f * t * t * t),
                t => new Basis(Vector3.Up, side * (0.6f * t + 2.3f * t * t)) * new Basis(across, 0.12f + 0.16f * t + 0.34f * Mathf.Sin(t * 2.7f) * Math.Min(1, t)) * new Basis(nose, -side * (0.12f + 0.24f * t + 0.42f * Mathf.Sin(t * 3.6f + 0.4f) * Math.Min(1, t)))), // and its tail swings
            FallKind.Drop => (t => speed * (t * 0.62f) + Vector3.Up * (2.6f * t * Mathf.Exp(-1.4f * t)) + Vector3.Down * (3.4f * t * t + 0.8f * t * t * t),
                t => new Basis(beside, -0.35f * Mathf.Sin(Math.Min(1, t * 1.6f) * Mathf.Pi) + 1.25f * Mathf.SmoothStep(0.45f, 1.5f, t)) * new Basis(flat, -side * (0.25f * t + 0.5f * t * t))),
            _ => (t => speed * (t * 0.8f) + beside * side * 1.2f * t * t + Vector3.Down * 4.2f * t * t,
                t => new Basis(new Vector3(0.7f * side, 0.5f, 0.5f).Normalized(), 9 * t + 2 * t * t)),
        };
        (_falls, _leans) = both;
    }
}
