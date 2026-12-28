using TidebreakWars.Rules;

namespace TidebreakWars.Game;

/// <summary>What makes the match of a day special. All of it is made of what every match can have.</summary>
public enum Twist : byte { Harbour, Vents, FastSea, LowWater, HighWater, UnlimitedMoney, LittleMoney, NoBigWeapons, NoAircraft, NoShips, NoTowers, MapOpen, Allies, FourTeams }

/// <summary>
/// The daily challenge: one match for everybody, worked out from the date alone. Nothing here asks a network, a clock or the
/// player's own choice, so all who play the same version of the game get the same day. docs/daily.md says how a day is made.
/// </summary>
/// <param name="Date">The day, by the player's own calendar.</param>
/// <param name="Setup">The match. Only the colours are the player's own.</param>
/// <param name="Twists">One or two.</param>
public sealed record Daily(DateOnly Date, MatchSetup Setup, Twist[] Twists)
{
    /// <summary>There are no challenges before this day.</summary>
    public static readonly DateOnly First = new(2026, 12, 1);
    /// <summary>In place of 6000: a power plant, an extractor and barracks, and then it has to be earned.</summary>
    public const int LittleMoney = 3000;

    /// <summary>For tests and pictures: this day in place of the real one.</summary>
    public static DateOnly? Pretended { get; set; }
    public static DateOnly Today => (Pretended ?? DateOnly.FromDateTime(DateTime.Now)) is var day && day < First ? First : day;

    public BotLevel Level => Setup.Players[^1].Computer!.Value;

    // ---- Which is which day ----

    public static int NumberOf(DateOnly date) => date.Year * 10000 + date.Month * 100 + date.Day;
    /// <summary>The day of a number, or null when there is no such day.</summary>
    public static DateOnly? DateOf(int number) => number is > 1_0000 and < 9999_9999 && number / 100 % 100 is >= 1 and <= 12 and var month && number % 100 is >= 1 and var day && day <= DateTime.DaysInMonth(number / 10000, month) ? new DateOnly(number / 10000, month, day) : null;

    // ---- How a day is made ----

    public static Daily Of(DateOnly date)
    {
        int day = date.DayNumber;
        var dice = new Dice((ulong)day * 0xD1342543DE82EF95UL + 1711); // another number than the step of the dice, or a day would throw what the day before threw second
        Country own = Country.All[Dealt(day, Country.All.Count, 1)];
        string map = CoastOf(date) ?? Maps[Dealt(day, Maps.Length, 2)];
        Twist[] twists = Pick(day, own, dice);
        bool Has(Twist twist) => twists.Contains(twist);

        // The week goes from easy to hard. Against three teams at once one level less is as much.
        BotLevel level = date.DayOfWeek switch
        {
            DayOfWeek.Monday or DayOfWeek.Tuesday => BotLevel.Easy, DayOfWeek.Wednesday or DayOfWeek.Thursday => BotLevel.Medium,
            DayOfWeek.Friday or DayOfWeek.Saturday => BotLevel.Hard, _ => BotLevel.Admiral,
        };
        if (Has(Twist.FourTeams) && level > BotLevel.Easy) level--;

        // The enemy is of the other union, and nobody has the country of another.
        List<Country> friends = [.. Country.All.Where(c => c.Union == own.Union && c != own)], enemies = [.. Country.All.Where(c => c.Union != own.Union)];
        Country Take(List<Country> from) { Country taken = from[dice.Throw(from.Count)]; from.Remove(taken); return taken; }
        PlayerSetup Computer(int side, List<Country> from) => new((byte)side, level, Country: Take(from).Id);
        PlayerSetup me = new(0, Country: own.Id);
        PlayerSetup[] players = Has(Twist.Allies) ? [me, Computer(0, friends), Computer(1, enemies), Computer(1, enemies)]
            : Has(Twist.FourTeams) ? [me, Computer(1, enemies), Computer(2, friends), Computer(3, enemies)] : [me, Computer(1, enemies)];

        bool bases = !Has(Twist.Vents);
        var setup = new MatchSetup(dice.Next() >> 1, players, Map: map, Mode: bases ? MatchMode.Bases : MatchMode.Vents, Landmarks: bases, Boons: bases, Weather: WeatherChoice.Sometimes, Harbour: Has(Twist.Harbour), MapKnown: Has(Twist.MapOpen),
            StartMoney: Has(Twist.LittleMoney) ? LittleMoney : 6000, UnlimitedMoney: Has(Twist.UnlimitedMoney), Weapons: Has(Twist.NoBigWeapons) ? MassWeapons.None : MassWeapons.All,
            Sea: Has(Twist.FastSea) ? SeaSpeed.Normal : Has(Twist.LowWater) ? SeaSpeed.LowWater : Has(Twist.HighWater) ? SeaSpeed.HighWater : MatchChoice.UsualSea,
            Forbidden: Forbidden(twists), Day: NumberOf(date));
        return new(date, MatchChoice.Near(setup), twists);
    }

    /// <summary>The same with colours: the one that the player always has, and others for the rest.</summary>
    public MatchSetup InColours(int own)
    {
        var free = new Queue<int>(Enumerable.Range(0, Sides.Colours).Where(c => c != own));
        return Setup with { Players = [.. Setup.Players.Select((p, n) => p with { Colour = n == 0 ? own : free.Dequeue() })] };
    }

    // In this order for ever: the order of the files may change. A new map does not come in by itself, or it would change the days that people have played.
    public static readonly string[] Maps = ["Storm Coast", "Salt Coast", "Great Delta", "Northern Fjords"]; // no text

    /// <summary>From this day on every fifth one is played on a coast that the game draws. The days before it stay what they were.</summary>
    public static readonly DateOnly FirstCoast = new(2027, 1, 9);
    private const int CoastEvery = 5; // no part of a week, so the coasts come on easy days and on hard ones

    /// <summary>The coast of a day, or null on a day with one of the maps. It has dice of its own, so everything else of the day is as it would be without it.</summary>
    private static string? CoastOf(DateOnly date) => date < FirstCoast || (date.DayNumber - FirstCoast.DayNumber) % CoastEvery != 0 ? null
        : NewCoast.Coast.TitleOf(1 + new Dice((ulong)date.DayNumber * 0x94D049BB133111EBUL + 4409).Throw(NewCoast.Coast.MostNumber));

    /// <summary>What nobody can make on this day, or null.</summary>
    private static string[]? Forbidden(Twist[] twists)
    {
        string[] none = [.. Enumerable.Range(0, Catalogue.Standard.Count).Select(n => Catalogue.Standard[n]).Where(t => twists.Any(twist => twist switch
        {
            Twist.NoAircraft => t.Mover == Mover.Air || t.Role == Role.Airfield,
            Twist.NoShips => t.Mover == Mover.Ship || t.Role == Role.Yard || t.Id is "harpoon-pier" or "strike-submarine",
            Twist.NoTowers => t.Role is Role.Turret or Role.AntiAir or Role.Defence || t.Id == "workshop-walker", // it sets up a turret
            _ => false,
        })).Select(t => t.Id)];
        return none.Length == 0 ? null : none;
    }

    /// <summary>One twist, and on every second day another one that goes with it. The first ones come from a pack of cards, so all of them come round.</summary>
    private static Twist[] Pick(int day, Country own, Dice dice)
    {
        int all = Enum.GetValues<Twist>().Length;
        int[] pack = Pack(day / all, all, 3);
        // A card that does not suit is laid aside for another one. What yesterday and tomorrow deal stays away, and even and odd
        // days choose from different halves: so nothing comes on two days running.
        int yesterday = Dealt(day - 1, all, 3), tomorrow = Dealt(day + 1, all, 3);
        Twist[] free = [.. Enum.GetValues<Twist>().Where(t => (int)t % 2 == day % 2 && (int)t != yesterday && (int)t != tomorrow && Suits(t, own))];
        Twist first = (Twist)pack[day % all];
        if (!Suits(first, own)) first = free[dice.Throw(free.Length)];
        if (dice.Throw(2) == 0) return [first];
        Twist[] second = [.. free.Where(t => Fit(first, t))];
        return second.Length == 0 ? [first] : [first, second[dice.Throw(second.Length)]];
    }

    /// <summary>A day never takes away what the player's country is good at.</summary>
    public static bool Suits(Twist twist, Country own) => twist switch
    {
        Twist.NoAircraft => own.Bonus.Aircraft == 100,
        Twist.NoShips => own.Bonus is { BoatPace: 100, BoatPrice: 100 },
        Twist.LowWater => own.Bonus is { BoatPace: 100, BoatPrice: 100, Wading: 0 },
        Twist.HighWater => own.Bonus is { HeavyDamage: 100, Wading: 0 },
        _ => true,
    };

    /// <summary>Two of a kind are one too many, and some take each other the ground: without a tide and without what the sea that is left carries, nobody reaches anybody.</summary>
    public static bool Fit(Twist one, Twist other)
    {
        if (one == other) return false;
        if (one > other) (one, other) = (other, one);
        static int KindOf(Twist t) => t switch
        {
            Twist.Harbour or Twist.Vents => 0, Twist.FastSea or Twist.LowWater or Twist.HighWater => 1, Twist.UnlimitedMoney or Twist.LittleMoney => 2, Twist.Allies or Twist.FourTeams => 3, _ => 10 + (int)t,
        };
        return KindOf(one) != KindOf(other) && (one, other) switch
        {
            // Without bases there is nothing to buy or to build. The race lives from the tide.
            (Twist.Vents, not (Twist.FastSea or Twist.MapOpen or Twist.Allies or Twist.FourTeams)) => false,
            (Twist.HighWater, Twist.NoAircraft or Twist.NoShips) => false,
            (Twist.LowWater, Twist.NoShips) => false,
            _ => true,
        };
    }

    // ---- Chance that everybody has alike ----

    /// <summary>One of so many, dealt like cards: all of them come once before one comes again.</summary>
    private static int Dealt(int day, int count, int which) => Pack(day / count, count, which)[day % count];

    private static int[] Pack(int round, int count, int which)
    {
        int[] pack = Shuffled(round, count, which);
        // Never the same on two days, one after the other. The last card of a pack stays where it is.
        if (count > 2 && Shuffled(round - 1, count, which)[^1] == pack[0]) (pack[0], pack[1]) = (pack[1], pack[0]);
        return pack;
    }

    private static int[] Shuffled(int round, int count, int which)
    {
        var dice = new Dice((ulong)round * 0xBF58476D1CE4E5B9UL + (ulong)which * 2654435761UL);
        int[] pack = [.. Enumerable.Range(0, count)];
        for (int n = count - 1; n > 0; n--) { int other = dice.Throw(n + 1); (pack[n], pack[other]) = (pack[other], pack[n]); }
        return pack;
    }

    /// <summary>Own dice: those of .NET may roll otherwise in a later version.</summary>
    private sealed class Dice(ulong state)
    {
        private ulong _state = state;
        public ulong Next()
        {
            ulong x = _state += 0x9E3779B97F4A7C15UL;
            x = (x ^ x >> 30) * 0xBF58476D1CE4E5B9UL;
            x = (x ^ x >> 27) * 0x94D049BB133111EBUL;
            return x ^ x >> 31;
        }
        public int Throw(int sides) => (int)(Next() % (ulong)sides);
    }
}
