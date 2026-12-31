using Godot;

namespace TidebreakWars.Game;

/// <summary>
/// Ripe corn, stubble and hay catch fire where a shell lands or a wreck falls. The fire creeps a little with the wind, stays in its field, and leaves black
/// ground. Only for the eye: nobody is hurt by it, and what the rules burn they burn themselves.
/// </summary>
public sealed class LandFire(LandPlan plan, Landscape land)
{
    private const int Most = 14; // of them at a time: more would be a wall of smoke before the army
    private const float Lasts = 11;
    private readonly record struct Fire(Vector3 At, double Since, int Left);
    private readonly List<Fire> _fires = [];
    private readonly Random _dice = new(7);
    private double _last = -9;

    public int Count => _fires.Count;

    /// <summary>Something hot has come down here.</summary>
    /// <param name="left">How often it may still go on from there.</param>
    public void Light(Vector3 at, double now, float rain, int left = 4)
    {
        if (_fires.Count >= Most || rain > 0.2f || !plan.Burns(at.X, at.Z) || _fires.Exists(f => (f.At - at).LengthSquared() < 9)) return;
        _fires.Add(new Fire(at with { Y = land.HeightAt(at.X, at.Z) }, now, left));
    }

    /// <summary>Once for each picture.</summary>
    public void Draw(double now, float delta, float level, float rain, Vector3 wind, Effects effects, Scars scars, Trails trails)
    {
        for (int n = _fires.Count - 1; n >= 0; n--)
        {
            Fire fire = _fires[n];
            float age = (float)(now - fire.Since) / Lasts;
            if (age is < 0 or >= 1 || fire.At.Y < level || rain > 0.5f) { _fires.RemoveAt(n); continue; }
            effects.Burn(fire.At + Vector3.Up * 0.4f, 0.42f * Mathf.Sin(Mathf.Pi * Math.Clamp(age * 1.15f, 0, 1)), delta, 0.6f);
        }
        if (now - _last < 1.6 || _fires.Count == 0) return;
        _last = now;
        Fire from = _fires[_dice.Next(_fires.Count)];
        scars.Burn(from.At, 3.4f, 80);
        trails.Stain(from.At, 3.0f, false, 200); // what stood there is gone
        if (from.Left > 0) Light(from.At + (wind.Normalized() * 1.4f + new Vector3(_dice.NextSingle() - 0.5f, 0, _dice.NextSingle() - 0.5f) * 3).Normalized() * 4.4f, now, rain, from.Left - 1);
    }
}
