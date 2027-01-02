namespace TidebreakWars.Rules;

/// <summary>How often the weather changes in a match. The player decides before the match, for everybody.</summary>
public enum WeatherChoice : byte { None, Sometimes, Often }

public enum WeatherKind : byte { Clear, Fog, Rain, Snow, Sand }

/// <summary>Weather from one tick to another. In between everybody feels all of it.</summary>
public readonly record struct Spell(WeatherKind Kind, int From, int Until);

/// <summary>What a kind of weather leaves, in percent of what there is without it.</summary>
/// <param name="Sight">How far units and buildings see.</param>
/// <param name="Speed">Of whoever is on the ground. Ships and aircraft go on as always.</param>
/// <param name="Aircraft">What the weapons of aircraft do.</param>
/// <param name="Lasers">What lasers do.</param>
public readonly record struct Toll(int Sight, int Speed, int Aircraft, int Lasers)
{
    public static readonly Toll None = new(100, 100, 100, 100);

    public static Toll Of(WeatherKind kind) => kind switch
    {
        WeatherKind.Fog => new(65, 100, 80, 85),
        WeatherKind.Rain => new(85, 95, 90, 75),
        WeatherKind.Snow => new(75, 90, 75, 90),
        WeatherKind.Sand => new(65, 92, 65, 70),
        _ => None,
    };
}

/// <summary>
/// The weather of one match. Like the tide it follows from the tick alone, with the seed and the map: nothing changes in here
/// during a match. It is told a minute before, so a computer may only ask for Known and Now, never for what comes later.
/// </summary>
public sealed class WeatherClock
{
    public const int Told = 60 * Tide.TicksPerSecond;
    private const int Count = 128; // spells of a match: more than eleven hours of them

    public readonly WeatherChoice Choice;
    public Spell[] Spells { get; private set; }
    /// <summary>How much of a long match has weather, in percent. It says nothing about when.</summary>
    public readonly int Share;
    private readonly int _first, _every;

    /// <summary>What can come over a map: no snow in the delta, no sand in the fjords. A map that is not named here has fog and rain, and a coast that the game has drawn has that of the map that is like it.</summary>
    public static WeatherKind[] ClimateOf(string map) => MapFile.Alike(map) switch
    {
        "ember" => [WeatherKind.Rain, WeatherKind.Fog],
        "fjords" or "white-sea" or "estuary" => [WeatherKind.Snow, WeatherKind.Fog, WeatherKind.Rain],
        "salt-coast" or "nile-delta" or "sunken" or "rust" => [WeatherKind.Sand, WeatherKind.Fog],
        "coral" => [WeatherKind.Rain, WeatherKind.Fog],
        "great-delta" => [WeatherKind.Rain, WeatherKind.Fog, WeatherKind.Sand],
        _ => [WeatherKind.Fog, WeatherKind.Rain],
    };

    /// <param name="map">The id of the map.</param>
    public WeatherClock(WeatherChoice choice, ulong seed, string map)
    {
        Choice = choice;
        if (choice == WeatherChoice.None) { Spells = []; return; }
        const int second = Tide.TicksPerSecond;
        var dice = new Random64(seed * 0x9E3779B97F4A7C15UL + 22); // its own, so that nothing else of the match changes
        // One in each stretch of time, somewhere in it. After each it is clear for longer than the warning before the next.
        bool often = choice == WeatherChoice.Often;
        (_first, _every) = ((often ? 120 : 210) * second, (often ? 330 : 600) * second);
        (int shortest, int longest, int room) = often ? (120, 180, 60) : (150, 210, 240);
        Share = (shortest + longest) * second * 50 / _every;
        WeatherKind[] climate = ClimateOf(map);
        Spells = new Spell[Count];
        int last = -1;
        for (int n = 0; n < Count; n++)
        {
            int kind = last < 0 || climate.Length == 1 ? dice.Next(climate.Length) : (last + 1 + dice.Next(climate.Length - 1)) % climate.Length; // never the same twice in a row
            last = kind;
            int from = _first + n * _every + dice.Next(room + 1) * second;
            Spells[n] = new Spell(climate[kind], from, from + (shortest + dice.Next(longest - shortest + 1)) * second);
        }
    }

    /// <summary>One kind of weather from a tick on, for tests, measurements and pictures.</summary>
    public WeatherClock(params Spell[] spells) => (Choice, Spells, _every, Share) = (WeatherChoice.Often, spells, 0, 45);

    /// <summary>Somebody calls the weather: a mission. It never comes before the one that is there is over.</summary>
    internal void Call(WeatherKind kind, int from, int length)
    {
        if (Spells.Length > 0) from = Math.Max(from, Spells[^1].Until);
        Spells = [.. Spells, new Spell(kind, from, from + length)]; // a new row takes the place of the old one: the screen reads while the rules work
    }

    /// <summary>The number of the spell that lasts at a tick or comes next, or -1.</summary>
    public int NextAt(int tick)
    {
        int n = _every == 0 ? 0 : Math.Max(0, (tick - _first) / _every);
        while (n < Spells.Length && Spells[n].Until <= tick) n++;
        return n < Spells.Length ? n : -1;
    }

    /// <summary>The weather that lasts at a tick. Its kind is Clear when there is none.</summary>
    public Spell At(int tick) => NextAt(tick) is >= 0 and var n && Spells[n].From <= tick ? Spells[n] : default;

    /// <summary>The weather that lasts, or that everybody has been told of. Its kind is Clear when there is none.</summary>
    public Spell Known(int tick) => NextAt(tick) is >= 0 and var n && Spells[n].From - Told <= tick ? Spells[n] : default;
}
