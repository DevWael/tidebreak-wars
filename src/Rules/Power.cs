namespace TidebreakWars.Rules;

/// <summary>What a player points at when he uses a weapon of mass destruction.</summary>
/// <remarks>Place: one place. Line: from one place to another. Places: as many as it has shots, one after the other. Way: a place and a direction. Steered: a place that he moves while it works.</remarks>
public enum Aim : byte { Place, Line, Places, Way, Steered }

/// <summary>How it does its harm. Eleven weapons are made from these parts.</summary>
/// <remarks>
/// Hits: at places that are fixed when it is launched. Shells: one after the other where the player steers them. Beam: burns
/// all the time where he steers it. Bolts: at random in a wide circle, half of them at something that stands there, harder
/// over water. Wave: a wall of water that runs over all lowland in its way. Storm: a circle that wanders and blinds. Swarm:
/// small hunters that look for the enemy in a circle and can be shot down.
/// </remarks>
public enum Works : byte { Hits, Shells, Beam, Bolts, Wave, Storm, Swarm }

/// <summary>A weapon of mass destruction: one row of data/game/powers.csv. The building it needs is a row of units.csv with the same id.</summary>
public sealed class Power
{
    /// <summary>All of them, in the order of the table.</summary>
    public static readonly IReadOnlyList<Power> All = Read(Catalogue.BuiltIn("powers.csv"));

    /// <summary>Ticks until the first strike, and until each later one.</summary>
    public const int FirstCharge = 5 * 60 * Tide.TicksPerSecond, NextCharge = 6 * 60 * Tide.TicksPerSecond;

    public readonly int Index;
    public readonly string Id;
    /// <summary>The id of the country it belongs to, or nothing for the nuclear missile that everybody can build.</summary>
    public readonly string Country;
    public readonly Aim Aim;
    public readonly Works Works;
    public readonly int Leaves;             // ticks after the order: until then the strike ends with its building
    public readonly int Warning;            // ticks from the order to the first hit
    public readonly int Lasts;              // ticks from the first hit to the last
    public readonly int Shots;
    public readonly int Inner, Outer;       // mm: full damage up to here, and none from here. Half the width of a wave
    public readonly int Spread;             // mm around the target in which the shots lie
    public readonly int Length;             // mm: of a line, or of the way of a wave or storm
    public readonly int Speed;              // mm per tick
    public readonly int Units, Structures;  // hit points that one hit takes in its middle; of a beam and a storm in a second
    public readonly int Edge;               // percent of that at the outer edge
    public readonly int Fallout, FalloutLasts; // mm and ticks
    public readonly int Health;             // of what flies and can be shot down: the bomber, or one hunter of a swarm

    public bool Nuclear => Country == "";
    /// <summary>How far from its target it can do harm at most, for the red area.</summary>
    public int Reach => Spread + Outer;
    /// <summary>How many places the player has to choose.</summary>
    public int Clicks => Aim switch { Aim.Line or Aim.Way => 2, Aim.Places => Shots, _ => 1 };

    /// <param name="table">The text of powers.csv. Experiments pass their own.</param>
    public static Power[] Read(string table) => [.. Row.Read(table).Select((row, n) => new Power(n, row))];

    private Power(int index, Row row)
    {
        Index = index;
        (Id, Country, Aim, Works) = (row.Text("id"), row.Text("country"), row.Choice<Aim>("aim"), row.Choice<Works>("works"));
        int Ticks(string column) => row.Parts(column, 1000 / Tide.TicksPerSecond);
        int Metres(string column) => row.Number(column) * 1000;
        (Leaves, Warning, Lasts, Shots) = (Ticks("leaves_ms"), Ticks("warning_ms"), Ticks("lasts_ms"), row.Number("shots", 1));
        (Inner, Outer, Spread, Length, Speed) = (Metres("inner_m"), Metres("outer_m"), Metres("spread_m"), Metres("length_m"), row.Parts("speed_mm_s", Tide.TicksPerSecond));
        (Units, Structures, Edge) = (row.Number("units"), row.Number("structures"), row.Number("edge_percent"));
        (Fallout, FalloutLasts, Health) = (Metres("fallout_m"), Ticks("fallout_ms"), row.Number("health"));
        if (Warning < 10 * Tide.TicksPerSecond) throw row.Wrong("warning_ms", "everybody gets at least 10 seconds to react");
        if (Leaves > Warning) throw row.Wrong("leaves_ms", "it has to leave before it hits");
        if (Outer == 0 || Inner > Outer) throw row.Wrong("outer_m", "it has to reach further than its middle");
        if (Aim is Aim.Line or Aim.Way && Length == 0) throw row.Wrong("length_m", "a line needs a length");
    }

    /// <summary>The power that a type of building gives, or null.</summary>
    public static Power? Of(UnitType type) { for (int p = 0; p < All.Count; p++) if (All[p].Id == type.Id) return All[p]; return null; }

    public bool IsAllowed(MassWeapons weapons) => weapons == MassWeapons.All || weapons == MassWeapons.National && !Nuclear;

    /// <summary>What one hit takes from something at a distance from its middle, in hit points.</summary>
    public int HarmAt(int distance, bool building)
    {
        int full = building ? Structures : Units;
        if (distance >= Outer) return 0;
        return distance <= Inner ? full : (int)((long)full * (100L * (Outer - Inner) - (100L - Edge) * (distance - Inner)) / (100L * (Outer - Inner)));
    }
}

/// <summary>A place that will be hit, and when.</summary>
public readonly record struct Hit(int Tick, int X, int Y);

/// <summary>One hunter of a swarm. Number is its own for its whole flight. Target is the id of what it dives at, or -1 while it looks.</summary>
public record struct Hunter(int X, int Y, int Target, int Health, int Turn, int Number);

/// <summary>A weapon of mass destruction at work, from the order to the last trace of it.</summary>
public sealed class Strike
{
    /// <summary>Counts all strikes of a match.</summary>
    public required int Number { get; init; }
    public required Power Power { get; init; }
    public required byte Player { get; init; }
    /// <summary>The tick of the order.</summary>
    public required int Start { get; init; }
    /// <summary>The id of the building it came from, and where that stood.</summary>
    public required int Source { get; init; }
    public (int X, int Y) From { get; init; }
    /// <summary>Where it was aimed, in mm. A line and a way have two: the beginning and the end.</summary>
    public required (int X, int Y)[] Places { get; init; }
    /// <summary>What is still to be hit, the next first.</summary>
    public List<Hit> Plan { get; } = [];
    /// <summary>What has been hit so far, for the drawing.</summary>
    public List<Hit> Landed { get; } = [];
    /// <summary>What was shot down a moment before it would have hit, with the tick of that.</summary>
    public List<Hit> Stopped { get; } = [];
    /// <summary>The hunters of a swarm that are left.</summary>
    public List<Hunter> Hunters { get; } = [];
    /// <summary>The tick of the first hit, and the tick after the last.</summary>
    public int Hits => Start + Power.Warning;
    public int Ends => Hits + Power.Lasts;
    /// <summary>Hits so far. For a beam, a wave and a storm: 1 when it has begun.</summary>
    public int Done { get; internal set; }
    /// <summary>Where a beam, a wave or a storm is now, or where the next shell will land, in mm.</summary>
    public int X { get; internal set; }
    public int Y { get; internal set; }
    /// <summary>Where the player wants a beam or the shells to go.</summary>
    public int WantX { get; internal set; }
    public int WantY { get; internal set; }
    /// <summary>What is left of something that flies there and can be shot down.</summary>
    public int Health { get; internal set; }
    /// <summary>The highest the sea has stood since it hit, in mm: fallout below that is washed away.</summary>
    public int Washed { get; internal set; } = int.MinValue;
    /// <summary>Who has been caught by a wave: it hits everybody once.</summary>
    internal List<int> Caught { get; } = [];
    public bool HasFallout(int tick) => Power.Fallout > 0 && Done > 0 && tick < Hits + Power.FalloutLasts;
}
