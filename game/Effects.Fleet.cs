using Godot;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

// The star shells of the ships. Their guns: see Effects.Special.cs.
public partial class Effects
{
    private static readonly Color Magnesium = new(1.9f, 1.75f, 1.35f);

    /// <summary>A star shell on its way up. Call it every frame.</summary>
    public void FlareRises(Vector3 place, float delta, bool drone = false)
    {
        Add(Kind.Light, place, Vector3.Zero, 3.4f, 0, Math.Max(0.05f, delta * 1.5f), drone ? Turbine : Magnesium * 0.9f);
        if (_random.NextSingle() < delta * 60) Add(Kind.Smoke, place, Around(0.4f), 0.75f, 1.2f, Any(1.3f, 2.1f), new Color(0.95f, 0.95f, 0.93f, 0.7f));
    }

    /// <summary>It burns in the air and makes the ground below bright. Call it every frame.</summary>
    public void FlareBurns(Vector3 lamp, Vector3 ground, float strength, float delta)
    {
        float flickers = strength * Any(0.85f, 1.1f);
        Add(Kind.Light, lamp, Vector3.Zero, 5.2f, 0, Math.Max(0.05f, delta * 1.5f), Magnesium * flickers);
        Add(Kind.Light, lamp, Vector3.Zero, 17, 0, Math.Max(0.05f, delta * 1.5f), Magnesium * 0.34f * flickers);
        Add(Kind.Glow, ground + Vector3.Up * 0.3f, Vector3.Zero, 30, 0, Math.Max(0.05f, delta * 1.5f), Magnesium * 0.45f * flickers);
        if (_random.NextSingle() < delta * 7) { float turn = Any(0, Mathf.Tau); Add(Kind.Beam, lamp, ground + new Vector3(Mathf.Sin(turn), 0, Mathf.Cos(turn)) * 20 - lamp, 0.5f, 0, 0.4f, (Magnesium * 0.5f) with { A = Spindle }); }
        Add(Kind.Light, ground + Vector3.Up * 2, Vector3.Zero, 24, 0, Math.Max(0.05f, delta * 1.5f), Magnesium * 0.12f * flickers);
        if (_random.NextSingle() < delta * 16) Add(Kind.Smoke, lamp + Vector3.Up, Vector3.Up * 2 + Around(0.5f), 0.9f, 2, Any(1.6f, 2.8f), new Color(0.9f, 0.9f, 0.88f, 0.55f));
        if (_random.NextSingle() < delta * 14) Add(Kind.Spark, lamp, Vector3.Down * 3 + Around(1.5f), 0.08f, 0, Any(0.4f, 0.9f), Magnesium);
    }
}
