namespace TidebreakWars.Rules;

public enum TidePhase { Ebb, Rising, Flood, Falling }

/// <summary>The shared eight-minute tide. Every value follows from the tick number alone.</summary>
/// <remarks>It was five minutes until the owner played it: "the sea was changing so fast". Now each side has 150 seconds for a plan at Ebb and at Flood.</remarks>
public static class Tide
{
    public const int TicksPerSecond = 20;
    public const int Cycle = 480 * TicksPerSecond;
    public const int RisingAt = 150 * TicksPerSecond;
    public const int FloodAt = 240 * TicksPerSecond;
    public const int FallingAt = 390 * TicksPerSecond;
    public const int FloodLevel = 3000; // mm above the Ebb waterline

    public static TidePhase Phase(int tick) => (tick % Cycle) switch
    {
        < RisingAt => TidePhase.Ebb,
        < FloodAt => TidePhase.Rising,
        < FallingAt => TidePhase.Flood,
        _ => TidePhase.Falling,
    };

    /// <summary>Height of the water in mm at a tick.</summary>
    public static int Level(int tick)
    {
        int t = tick % Cycle;
        if (t < RisingAt) return 0;
        if (t < FloodAt) return (t - RisingAt) * FloodLevel / (FloodAt - RisingAt);
        if (t < FallingAt) return FloodLevel;
        return FloodLevel - (t - FallingAt) * FloodLevel / (Cycle - FallingAt);
    }

    /// <summary>Ticks since the sea left ground of a height, or int.MaxValue when it never came. Before the first Flood of a match everything is dry.</summary>
    public static int SinceLeft(int ground, int tick)
    {
        if (ground >= FloodLevel || tick < FallingAt) return int.MaxValue;
        int left = FallingAt + (FloodLevel - Math.Max(0, ground)) * (Cycle - FallingAt) / FloodLevel;
        return (tick % Cycle - left + Cycle) % Cycle;
    }

    /// <summary>Ticks until a phase begins; 0 while it lasts.</summary>
    public static int TicksUntil(TidePhase phase, int tick)
    {
        if (Phase(tick) == phase) return 0;
        int begins = phase switch { TidePhase.Ebb => 0, TidePhase.Rising => RisingAt, TidePhase.Flood => FloodAt, _ => FallingAt };
        return (begins - tick % Cycle + Cycle) % Cycle;
    }

    public static int TicksToNextPhase(int tick) => Phase(tick) switch
    {
        TidePhase.Ebb => RisingAt - tick % Cycle,
        TidePhase.Rising => FloodAt - tick % Cycle,
        TidePhase.Flood => FallingAt - tick % Cycle,
        _ => Cycle - tick % Cycle,
    };
}
