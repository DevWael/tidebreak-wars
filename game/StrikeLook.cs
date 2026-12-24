using Godot;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

/// <summary>What the drawing of a strike needs in each picture.</summary>
/// <param name="Now">Seconds of the match. Everything follows them, so it stands still when the match does.</param>
/// <param name="Level">Of the sea, in m.</param>
/// <param name="Focus">What the camera looks at.</param>
/// <param name="Delta">Seconds since the last picture.</param>
public readonly record struct Moment(Snapshot World, float Now, float Level, Camera3D Camera, Vector3 Focus, float Delta);

/// <summary>How one weapon of mass destruction looks at work, from the order until the last trace of it is gone.</summary>
public abstract partial class StrikeLook(Terrain terrain, Effects effects) : Node3D
{
    protected readonly Terrain Terrain = terrain;
    protected readonly Effects Effects = effects;

    /// <summary>The flash on the screen, 0 to 1, how much the camera shakes, and how quiet everything else is.</summary>
    public float Flash { get; protected set; }
    public float Shake { get; protected set; }
    public float Hush { get; protected set; }
    /// <summary>The building it came from is at work: its doors are open.</summary>
    public bool Opens { get; protected set; }

    /// <param name="strike">The last that is known of it. The rules may have finished with it already.</param>
    /// <param name="over">The rules have.</param>
    /// <returns>False when nothing is left to draw.</returns>
    public abstract bool Draw(StrikeState strike, bool over, in Moment at);

    protected static float Seconds(int ticks) => ticks / (float)Tide.TicksPerSecond;

    /// <summary>1 beside the view, less far away.</summary>
    protected static float Nearness(Vector3 place, Vector3 focus, float reach = 420) => Mathf.Clamp(1.25f - (place - focus).Length() / reach, 0.12f, 1);

    public static StrikeLook For(Power power, Terrain terrain, Effects effects) => power.Works switch
    {
        Works.Wave => new WaveStrike(terrain, effects),
        _ => new MissileStrike(terrain, effects),
    };
}
