namespace TidebreakWars.Rules;

/// <summary>How fast the sea comes and goes in a match. The player decides before the match, for everybody.</summary>
/// <remarks>Normal: a whole tide in 8 minutes. Slow: 16. VerySlow: 32. LowWater and HighWater: the sea stands still in the whole match, at the Ebb or at the Flood.</remarks>
public enum SeaSpeed : byte { Normal, Slow, VerySlow, LowWater, HighWater }

/// <summary>
/// The tide of one match. The map carries it, so matches with different tides can run side by side. Tide has the numbers of
/// the normal tide; here a tick of the match becomes a tick of that tide, and times to wait become real ticks again.
/// </summary>
public sealed class SeaClock(SeaSpeed speed)
{
    public static readonly SeaClock Normal = new(SeaSpeed.Normal);
    /// <summary>A time that never comes, from TicksUntil, TicksToNextPhase and the waiting times of the map. Do not add to it.</summary>
    public const int Never = int.MaxValue;

    public readonly SeaSpeed Speed = speed;
    /// <summary>The sea does not move in this match.</summary>
    public readonly bool Still = speed >= SeaSpeed.LowWater;
    /// <summary>How many ticks of the match make one of the normal tide.</summary>
    public readonly int Slower = speed switch { SeaSpeed.Slow => 2, SeaSpeed.VerySlow => 4, _ => 1 };
    /// <summary>The whole tide in ticks. For a sea that stands still that of the normal one, for things that go by it.</summary>
    public int Cycle => Tide.Cycle * Slower;

    /// <summary>The moment of the normal tide that a tick shows, from 0 to Tide.Cycle.</summary>
    public int At(int tick) => Still ? Speed == SeaSpeed.HighWater ? Tide.FloodAt : 0 : Slower == 1 ? tick % Tide.Cycle : tick / Slower % Tide.Cycle;

    public TidePhase Phase(int tick) => Tide.Phase(At(tick));

    /// <summary>Height of the water in mm at a tick.</summary>
    public int Level(int tick) => Tide.Level(At(tick));

    /// <summary>Ticks since the sea left ground of a height, or int.MaxValue when it never came.</summary>
    public int SinceLeft(int ground, int tick) =>
        Still || Tide.SinceLeft(ground, tick / Slower) is not (< int.MaxValue and var since) ? int.MaxValue : since * Slower + tick % Slower;

    /// <summary>Ticks until a moment of the normal tide comes round again, 0 when it is now. Never when the sea stands still.</summary>
    public int Until(int moment, int tick) => Still ? Never : (moment * Slower - tick % Cycle + Cycle) % Cycle;

    /// <summary>Ticks until a phase begins; 0 while it lasts, and Never when it does not come.</summary>
    public int TicksUntil(TidePhase phase, int tick) => Phase(tick) == phase ? 0 : Until(phase switch { TidePhase.Ebb => 0, TidePhase.Rising => Tide.RisingAt, TidePhase.Flood => Tide.FloodAt, _ => Tide.FallingAt }, tick);

    /// <summary>Ticks until the phase that lasts is over, or Never.</summary>
    public int TicksToNextPhase(int tick) => Still ? Never : TicksUntil((TidePhase)(((int)Phase(tick) + 1) % 4), tick);
}
