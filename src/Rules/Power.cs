namespace TidebreakWars.Rules;

/// <summary>What a player points at when he uses a weapon of mass destruction.</summary>
/// <remarks>Place: one place. Line: from one place to another. Places: three places, one after the other. Way: a place and a direction. Steered: a place that he moves while it works.</remarks>
public enum Aim : byte { Place, Line, Places, Way, Steered }

/// <summary>A weapon of mass destruction: one row of data/game/powers.csv. The building it needs is a row of units.csv with the same id.</summary>
public sealed class Power
{
    /// <summary>All of them, in the order of the table.</summary>
    public static readonly IReadOnlyList<Power> All = [.. Row.Read(Catalogue.BuiltIn("powers.csv")).Select((row, n) => new Power(n, row))];

    /// <summary>Ticks until the first strike, and until each later one.</summary>
    public const int FirstCharge = 5 * 60 * Tide.TicksPerSecond, NextCharge = 6 * 60 * Tide.TicksPerSecond;

    public readonly int Index;
    public readonly string Id;
    public readonly Aim Aim;
    /// <summary>The missile that everybody can build. The others belong to one country each.</summary>
    public readonly bool Nuclear;
    public readonly int Leaves;             // ticks after the order: until then the strike ends with its building
    public readonly int Warning;            // ticks from the order to the first hit
    public readonly int Lasts;              // ticks from the first hit to the last
    public readonly int Shots;
    public readonly int Inner, Outer;       // mm: full damage up to here, and none from here
    public readonly int Units, Structures;  // hit points that one hit takes in its middle
    public readonly int Edge;               // percent of that at the outer edge
    public readonly int Fallout, FalloutLasts; // mm and ticks

    private Power(int index, Row row)
    {
        Index = index;
        (Id, Aim, Nuclear) = (row.Text("id"), row.Choice<Aim>("aim"), row.Number("nuclear") > 0);
        int Ticks(string column) => row.Parts(column, 1000 / Tide.TicksPerSecond);
        (Leaves, Warning, Lasts, Shots) = (Ticks("leaves_ms"), Ticks("warning_ms"), Ticks("lasts_ms"), row.Number("shots", 1));
        (Inner, Outer) = (row.Number("inner_m") * 1000, row.Number("outer_m", 1) * 1000);
        (Units, Structures, Edge) = (row.Number("units"), row.Number("structures"), row.Number("edge_percent"));
        (Fallout, FalloutLasts) = (row.Number("fallout_m") * 1000, Ticks("fallout_ms"));
        if (Warning < 10 * Tide.TicksPerSecond) throw row.Wrong("warning_ms", "everybody gets at least 10 seconds to react");
        if (Leaves > Warning) throw row.Wrong("leaves_ms", "it has to leave before it hits");
    }

    /// <summary>The power that a type of building gives, or null.</summary>
    public static Power? Of(UnitType type) => All.FirstOrDefault(p => p.Id == type.Id);

    public bool IsAllowed(MassWeapons weapons) => weapons == MassWeapons.All || weapons == MassWeapons.National && !Nuclear;

    /// <summary>What one hit takes from something at a distance from its middle, in hit points.</summary>
    public int HarmAt(int distance, bool building)
    {
        int full = building ? Structures : Units;
        if (distance >= Outer) return 0;
        return distance <= Inner ? full : (int)((long)full * (100L * (Outer - Inner) - (100L - Edge) * (distance - Inner)) / (100L * (Outer - Inner)));
    }
}

/// <summary>A weapon of mass destruction at work, from the order to the last trace of it.</summary>
public sealed class Strike(int number, Power power, byte player, int start, int source, (int X, int Y)[] places)
{
    /// <summary>Counts all strikes of a match.</summary>
    public readonly int Number = number;
    public readonly Power Power = power;
    public readonly byte Player = player;
    /// <summary>The tick of the order.</summary>
    public readonly int Start = start;
    /// <summary>The id of the building it came from.</summary>
    public readonly int Source = source;
    /// <summary>Where it was aimed, in mm.</summary>
    public readonly (int X, int Y)[] Places = places;
    /// <summary>The tick of the first hit.</summary>
    public int Hits => Start + Power.Warning;
    /// <summary>Hits so far.</summary>
    public int Done { get; internal set; }
    /// <summary>The highest the sea has stood since it hit, in mm: fallout below that is washed away.</summary>
    public int Washed { get; internal set; } = int.MinValue;
    public bool HasFallout(int tick) => Power.Fallout > 0 && Done > 0 && tick < Hits + Power.FalloutLasts;
}
