using TidebreakWars.Rules;
using TidebreakWars.Saves;
using Xunit;

namespace TidebreakWars.Tests;

public class CharacterTests
{
    private static Match Between(string one, string other, BotLevel level = BotLevel.Medium, ulong seed = 3, string? map = null) =>
        new(MatchSetup.Bases(seed, level, level).With(one, other) with { Map = map ?? Map.WaddenSea });

    /// <summary>What the first player does in some matches: the match, who is out there, and whether this one was already out there.</summary>
    private static void Watch(string country, int matches, int minutes, Action<Match, int, bool, int> starts, BotLevel level = BotLevel.Medium)
    {
        string other = Country.Find(country)!.Union == Union.Nato ? "russia" : "germany";
        Parallel.For(1, matches + 1, n =>
        {
            Match match = Between(country, other, level, (ulong)n);
            var before = new Dictionary<int, (bool, int)>();
            while (match.Winner < 0 && match.World.Tick < minutes * 60 * Tide.TicksPerSecond)
            {
                match.Step();
                var now = match.BuilderOf(0)!.Out.ToDictionary(o => match.World.IdOf(o.Unit), o => (o.Raids, o.Way));
                foreach ((int id, (bool raids, int way)) in now) if (match.World.SlotOf(id) is >= 0 and var unit && (!before.TryGetValue(id, out var old) || old != (raids, way))) lock (before) starts(match, unit, raids, way);
                before = now;
            }
        });
    }

    [Fact]
    public void Every_country_has_a_character_and_no_two_are_alike()
    {
        Character[] usual = [.. Character.All.Where(c => c.Level == null)];
        Assert.Equal(Country.All.Select(c => c.Id).Order(), usual.Select(c => c.Country).Order());
        Assert.Equal(Character.All.Count, Character.All.Select(c => (c.Country, c.Level)).Distinct().Count());
        foreach (BotLevel level in Enum.GetValues<BotLevel>())
        {
            Character[] here = [.. Country.All.Select(c => Character.In(Character.All, new PlayerSetup(0, level, Country: c.Id)) with { Country = "", First = null, Level = null })];
            Assert.Equal(10, here.Distinct().Count());
            Assert.DoesNotContain(Character.None, here);
        }
    }

    [Fact]
    public void The_row_of_a_level_goes_before_the_row_for_all()
    {
        Character all = new("iran"), hard = new("iran", Raid: 9, Level: BotLevel.Hard);
        Assert.Same(hard, Character.In([all, hard], new PlayerSetup(0, BotLevel.Hard, Country: "iran")));
        Assert.Same(all, Character.In([all, hard], new PlayerSetup(0, BotLevel.Easy, Country: "iran")));
        Assert.Same(Character.None, Character.In([all, hard], new PlayerSetup(0, BotLevel.Hard, Country: "china")));
    }

    [Fact]
    public void A_wrong_table_is_found_when_it_is_read()
    {
        string table = Catalogue.BuiltIn("characters.csv");
        Assert.Throws<FormatException>(() => Character.Read(table.Replace("extractor:7", "castle:6")));
        Assert.Throws<FormatException>(() => Character.Read(table.Replace(",turn,", ",noon,")));
    }

    [Fact]
    public void Without_a_country_and_in_a_mission_nobody_has_a_character()
    {
        MatchSetup setup = MatchSetup.Bases(1, BotLevel.Medium, BotLevel.Medium).With("iran", null);
        Assert.Equal("iran", Character.Of(setup, 0).Country);
        Assert.Same(Character.None, Character.Of(setup, 1));
        Assert.Same(Character.None, Character.Of(setup with { Mission = "any" }, 0));
    }

    /// <summary>A battle of the war for the coast is no mission: whoever is the enemy there fights in the own way.</summary>
    [Fact]
    public void In_the_war_for_the_coast_the_enemy_has_his_character()
    {
        var war = Conquest.War.Begin(5, "egypt", BotLevel.Hard);
        Assert.True(war.Choose(Conquest.Coast.Regions.First(r => war.FightFor(r.Number) != null).Number));
        MatchSetup setup = war.Setup();
        Assert.NotNull(setup.Players[1].Country);
        Assert.Equal(setup.Players[1].Country, Character.Of(setup, 1).Country);
    }

    [Fact]
    public void A_commander_likes_kinds_and_a_type_can_be_several()
    {
        Catalogue types = Catalogue.Standard;
        var one = new Character("", Heavy: 200, Float: 150, Air: 50);
        Assert.Equal(200, one.Likes(types[types.Find("halberd")]));
        Assert.Equal(300, one.Likes(types[types.Find("turtle")]));  // a tank that swims
        Assert.Equal(50, one.Likes(types[types.Find("nightjar")]));
        Assert.All(types.All, t => Assert.Equal(100, Character.None.Likes(t)));
    }

    [Fact]
    public void Who_never_raids_never_raids_and_others_do()
    {
        int russia = 0, iran = 0;
        Watch("russia", 3, 14, (_, _, raids, _) => { if (raids) Interlocked.Increment(ref russia); });
        Watch("iran", 3, 14, (_, _, raids, _) => { if (raids) Interlocked.Increment(ref iran); });
        Assert.Equal(0, russia);
        Assert.True(iran > 5, $"{iran}");
    }

    /// <summary>No computer spends all that it earns on new scouts, when the enemy shoots down every one that comes near: neither one that likes them nor any other.</summary>
    [Theory, InlineData("usa"), InlineData("germany")]
    public void Shooting_down_scouts_does_not_ruin_a_computer(string country)
    {
        int shot = 0;
        Parallel.For(1, 7, n =>
        {
            Match match = Between(country, "russia", BotLevel.Hard, (ulong)n);
            World world = match.World;
            int theirs = Enumerable.Range(0, world.Count).First(i => world.Alive[i] && world.Player[i] == 1 && world.TypeOf(i).Role == Role.Command);
            (long x, long y) = (world.X[theirs], world.Y[theirs]);
            while (match.Winner < 0 && world.Tick < 16 * 60 * Tide.TicksPerSecond)
            {
                match.Step();
                for (int i = 0; i < world.Count; i++)
                {
                    if (!world.Alive[i] || world.Player[i] != 0 || world.TypeOf(i).Role != Role.Scout || Math.Abs(world.X[i] - x) + Math.Abs(world.Y[i] - y) > 300_000) continue;
                    world.Remove(i, EventKind.Destroyed);
                    Interlocked.Increment(ref shot);
                }
            }
        });
        Assert.InRange(shot, 6, 6 * 15);
    }

    /// <summary>When the sea is back, fewer tanks are still out there of somebody who takes them home, and of somebody who stays nowhere for long, than of one who never turns round. In seconds for each tank that was sent.</summary>
    [Fact]
    public void Who_goes_home_is_not_out_there_when_the_sea_is_back()
    {
        double germany = Late("germany"), ukraine = Late("ukraine"), russia = Late("russia");
        Assert.True(germany < russia * 0.6 && ukraine < russia * 0.5, $"germany {germany:F1}, ukraine {ukraine:F1}, russia {russia:F1}");

        static double Late(string country)
        {
            int late = 0, sent = 0;
            Parallel.For(0, 192, n => // 96 were too few: in 384 matches it is 0.7 s for Ukraine and 0.9 s for Germany against 2.5 s for Russia, and four times 96 of them say 0.5 to 0.8 s and 0.5 to 1.4 s against 1.8 to 3.7 s
            {
                Match match = Between(country, Country.Find(country)!.Union == Union.Nato ? "russia" : "germany", BotLevel.Medium, (ulong)n / 2 + 1, n % 2 == 0 ? Map.WaddenSea : "Nile Delta");
                World world = match.World;
                var seen = new HashSet<int>();
                while (match.Winner < 0 && world.Tick < 24 * 60 * Tide.TicksPerSecond)
                {
                    match.Step();
                    if (world.Tick % Tide.TicksPerSecond != 0) continue;
                    int[] tanks = [.. match.BuilderOf(0)!.Out.Where(o => !o.Raids && world.Kind[o.Unit] == Mover.Land).Select(o => world.IdOf(o.Unit))];
                    foreach (int id in tanks) if (seen.Add(id)) Interlocked.Increment(ref sent);
                    if (world.Map.Clock.At(world.Tick) is >= Tide.RisingAt and < Tide.RisingAt + 20 * Tide.TicksPerSecond) Interlocked.Add(ref late, tanks.Length);
                }
            });
            return late / (double)Math.Max(1, sent);
        }
    }

    [Fact]
    public void Who_moves_with_the_water_sends_no_tank_while_it_stands()
    {
        int moving = 0, standing = 0;
        Watch("egypt", 4, 18, (match, unit, raids, _) =>
        {
            if (raids || match.World.Kind[unit] is Mover.Ship or Mover.Air) return;
            SeaClock clock = match.World.Map.Clock;
            TidePhase phase = clock.Phase(match.World.Tick);
            // A moment after the sea has gone still counts.
            Interlocked.Increment(ref phase == TidePhase.Falling || phase == TidePhase.Ebb && Tide.RisingAt - clock.TicksToNextPhase(match.World.Tick) <= 50 * Tide.TicksPerSecond ? ref moving : ref standing);
        });
        Assert.True(moving > 10 && standing == 0, $"{moving} while it moves, {standing} while it stands");
    }

    /// <summary>In how many places far from home somebody of a country is out at the same time, at most, and how long it is in three or more, in seconds for each match.</summary>
    private static (double Most, double Seconds) PlacesAtOnce(string country)
    {
        int sum = 0, seconds = 0;
        Parallel.For(1, 25, n => // 12 were too few: in 60 matches it is 53 s against 15 s, in the first 12 of them 54 s against 22 s
        {
            Match match = Between(country, Country.Find(country)!.Union == Union.Nato ? "russia" : "germany", BotLevel.Medium, (ulong)n);
            World world = match.World;
            int most = 0, home = Enumerable.Range(0, world.Count).First(i => world.Alive[i] && world.Player[i] == 0 && world.TypeOf(i).Role == Role.Command);
            (long homeX, long homeY) = (world.X[home], world.Y[home]);
            for (int t = 1; t < 20 * 60 * Tide.TicksPerSecond && match.Winner < 0; t++)
            {
                match.Step();
                if (t % Tide.TicksPerSecond != 0) continue;
                int[] far = [.. match.BuilderOf(0)!.Out.Select(o => o.Unit).Where(i => Math.Abs(world.X[i] - homeX) + Math.Abs(world.Y[i] - homeY) > 150_000)];
                var places = new List<int>();
                foreach (int i in far) if (!places.Exists(p => Near(p, i, 2))) places.Add(i);
                most = Math.Max(most, places.Count);
                if (places.Count >= 3) Interlocked.Increment(ref seconds);
            }
            Interlocked.Add(ref sum, most);

            bool Near(int a, int b, int times = 1) => Math.Abs(world.X[a] - world.X[b]) + Math.Abs(world.Y[a] - world.Y[b]) < 50_000 * times;
        });
        return (sum / 24.0, seconds / 24.0);
    }

    [Fact]
    public void Who_comes_from_all_sides_is_in_more_places_at_once()
    {
        var (iran, china) = (PlacesAtOnce("iran"), PlacesAtOnce("china"));
        Assert.True(iran.Seconds > 2 * china.Seconds + 10, $"iran {iran}, china {china}");
    }

    /// <summary>The computers keep what they remember of places, and what they are about to look at.</summary>
    [Theory, InlineData("usa", "iran"), InlineData("ukraine", "north-korea")]
    public void A_saved_match_goes_on_in_the_same_way(string one, string other)
    {
        MatchState state = MatchState.Begin(Between(one, other, BotLevel.Hard));
        for (int t = 0; t < 9 * 60 * Tide.TicksPerSecond; t++) state.Match.Step();
        Match copy = MatchState.Load(state.Save()).Match;
        for (int t = 0; t < 4 * 60 * Tide.TicksPerSecond; t++) { state.Match.Step(); copy.Step(); }
        Assert.Equal(state.Match.Fingerprint(), copy.Fingerprint());
    }
}
