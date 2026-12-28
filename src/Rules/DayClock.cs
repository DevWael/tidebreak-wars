namespace TidebreakWars.Rules;

/// <summary>Which time of day a match has. The player decides before the match, for everybody. Changing: it begins by day, and the time goes on.</summary>
public enum DayChoice : byte { Day, Dusk, Night, Changing }

/// <summary>How light it is, for the rules. Morning counts as dusk.</summary>
public enum Daylight : byte { Day, Dusk, Night }

/// <summary>What the dark leaves, in percent of what there is by day.</summary>
/// <param name="Sight">How far units see. A building with light sees as by day.</param>
/// <param name="Finds">How near one has to be to find who hides: submarines, spies and whatever is hard to see.</param>
/// <param name="Aircraft">What the weapons of aircraft do to a target on the ground that no light falls on.</param>
public readonly record struct Gloom(int Sight, int Finds, int Aircraft)
{
    public static readonly Gloom None = new(100, 100, 100);

    public static Gloom Of(Daylight light) => light switch { Daylight.Dusk => new(85, 80, 80), Daylight.Night => new(70, 60, 60), _ => None };
}

/// <summary>
/// The time of day of one match. Like the tide it follows from the tick alone, and everybody knows it: a computer may ask for
/// any later moment. The times are real minutes at every speed of the sea.
/// </summary>
public sealed class DayClock(DayChoice choice)
{
    private const int Second = Tide.TicksPerSecond;
    /// <summary>When the sun has begun to set, when it is night, when morning comes, and when a new day begins, in ticks of a match with changing time.</summary>
    public const int DuskAt = 300 * Second, NightAt = 375 * Second, DawnAt = 645 * Second, Cycle = 720 * Second;

    public readonly DayChoice Choice = choice;
    /// <summary>The tick in which a mission ended the night, or -1.</summary>
    public int Morning { get; private set; } = -1;
    /// <summary>How long the sun needs then.</summary>
    public const int Rises = 40 * Second;
    internal void Dawn(int tick) { if (Morning < 0) Morning = tick; }

    public Daylight At(int tick) => Morning >= 0 && tick >= Morning ? tick - Morning < Rises ? Daylight.Dusk : Daylight.Day : Choice switch
    {
        DayChoice.Changing => (tick % Cycle) switch { < DuskAt => Daylight.Day, < NightAt => Daylight.Dusk, < DawnAt => Daylight.Night, _ => Daylight.Dusk },
        DayChoice.Dusk => Daylight.Dusk,
        DayChoice.Night => Daylight.Night,
        _ => Daylight.Day,
    };

    /// <summary>When the light changes next, or int.MaxValue when it stays.</summary>
    public int NextAt(int tick) => Choice != DayChoice.Changing ? int.MaxValue : tick - tick % Cycle + (tick % Cycle) switch { < DuskAt => DuskAt, < NightAt => NightAt, < DawnAt => DawnAt, _ => Cycle };

    /// <summary>What an average moment of a long match leaves of what aircraft do to targets without light, in percent.</summary>
    public int AircraftOnAverage => Choice switch
    {
        DayChoice.Changing => (DuskAt * 100 + (Cycle - DawnAt + NightAt - DuskAt) * Gloom.Of(Daylight.Dusk).Aircraft + (DawnAt - NightAt) * Gloom.Of(Daylight.Night).Aircraft) / Cycle,
        _ => Gloom.Of(At(0)).Aircraft,
    };
}
