using TidebreakWars.Rules;
using TidebreakWars.Saves;
using Xunit;

namespace TidebreakWars.Rules.Tests;

/// <summary>What weather does in a fight, and what the computers make of it.</summary>
public class WeatherMindTests
{
    private const int Second = Tide.TicksPerSecond, Minute = 60 * Second;
    private static readonly Catalogue Types = Catalogue.Standard;
    private static readonly int Home = Today.Home(0, Mover.Land);

    private static WeatherClock Only(WeatherKind kind, int from = 2, int until = 1_000_000) => kind == WeatherKind.Clear ? new(WeatherChoice.None, 0, "") : new(new Spell(kind, from, until));

    // ---- Damage ----

    /// <summary>What a unit takes from a building that never falls, in a minute.</summary>
    private static long Harm(string id, WeatherKind kind)
    {
        var world = new World(3, 40, WorldSettings.WithBases) { Sky = Only(kind) };
        int unit = world.Add(Types.Find(id), 0, Home), target = world.Add(Types.Find("fusion-plant"), 1, Home + 20);
        long harm = 0;
        for (int t = 0; t < Minute; t++)
        {
            world.Step();
            (harm, world.Health[target]) = (harm + Types[world.Type[target]].Health * 100 - world.Health[target], Types[world.Type[target]].Health * 100);
        }
        Assert.True(harm > 0 && world.Alive[unit], $"{id} did nothing");
        return harm;
    }

    [Theory]
    [InlineData("skiff-lancer", true)]
    [InlineData("refractor", true)]
    [InlineData("coil-crawler", false)]     // lightning is energy too, but no laser
    [InlineData("panther", false)]
    public void Lasers_lose_what_the_table_says_and_lightning_and_shells_nothing(string id, bool laser)
    {
        long clear = Harm(id, WeatherKind.Clear);
        foreach (WeatherKind kind in new[] { WeatherKind.Fog, WeatherKind.Rain, WeatherKind.Snow, WeatherKind.Sand })
            Assert.InRange(100.0 * Harm(id, kind) / clear, laser ? Toll.Of(kind).Lasers - 3 : 99.9, laser ? Toll.Of(kind).Lasers + 3 : 100.1);
    }

    [Theory]
    [InlineData("shrike")]
    [InlineData("hammerhead")]
    public void Aircraft_lose_what_the_table_says(string id)
    {
        long clear = Harm(id, WeatherKind.Clear);
        foreach (WeatherKind kind in new[] { WeatherKind.Fog, WeatherKind.Rain, WeatherKind.Snow, WeatherKind.Sand })
            Assert.InRange(100.0 * Harm(id, kind) / clear, Toll.Of(kind).Aircraft - 6, Toll.Of(kind).Aircraft + 6);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void A_turret_that_sees_less_far_than_it_shoots_still_answers_whoever_shoots_at_it(bool shoots)
    {
        var world = new World(1, 40, WorldSettings.WithBases) { Sky = Only(WeatherKind.Fog) };
        int turret = world.Add(Types.Find("sentinel-turret"), 0, Home), gun = world.Add(Types.Find("gun-truck"), 1, Home + 31);
        world.Stances[gun] = shoots ? Stance.HoldGround : Stance.HoldFire;
        world.OpenEyes(mapKnown: true, light: false);
        world.Views[1].Light(-1, world.X[turret], world.Y[turret], TeamView.FromAbove, 20_000, 100_000); // somebody else shows it the way
        for (int t = 0; t < 10 * Second; t++) world.Step();
        world.Health[gun] = world.TypeOf(gun).Health * 100; // the turret saw it until the fog was there
        int far = Numbers.Sqrt(world.DistanceBetween(turret, gun));
        Assert.InRange(far, world.EyesOf(turret) + 5000, world.RangeOf(turret));
        for (int t = 0; t < 20 * Second && world.Alive[gun]; t++) world.Step();
        Assert.Equal(shoots, !world.Alive[gun] || world.Health[gun] < world.TypeOf(gun).Health * 100);
    }

    // ---- Aircraft of the computers ----

    /// <summary>A computer with aircraft and a field, and something of the enemy that its side sees all the time, far from its own base.</summary>
    private static (Match Match, int[] Wing, Action Step) Airbase(string id, BotLevel level, WeatherClock sky)
    {
        var match = new Match(Today.Bases(4, null, level));
        World world = match.World;
        world.Sky = sky;
        int place = Enumerable.Range(0, world.Map.Cells).Where(c => world.CanPlace(Types.Find("airfield"), c)).MinBy(c => world.Map.Between(c, Today.Home(1, Mover.Land)));
        world.Add(Types.Find("airfield"), 1, place);
        int[] wing = [.. Enumerable.Range(0, 3).Select(_ => world.Add(Types.Find(id), 1, place))];
        int heart = Enumerable.Range(0, world.Count).First(i => world.Alive[i] && world.Player[i] == 0 && world.TypeOf(i).IsBuilding);
        world.Views[1].Light(-1, world.X[heart], world.Y[heart], TeamView.FromAbove, 60_000, 1_000_000);
        return (match, wing, () => { match.Step(); world.Health[heart] = world.TypeOf(heart).Health * 100; Assert.True(match.Winner < 0); }); // what they bomb never falls, so that the match goes on
    }

    private static bool IsOut(World world, int i) => world.Alive[i] && world.Kind[i] == Mover.Air && world.Air[i] != AirState.Landed && world.Map.Between(world.CellOf(i), Today.Home(1, Mover.Land)) > 150_000L * 150_000;

    [Theory]
    [InlineData("nightjar", BotLevel.Easy)]
    [InlineData("nightjar", BotLevel.Medium)]
    [InlineData("nightjar", BotLevel.Admiral)]
    [InlineData("cloudbreaker", BotLevel.Medium)]
    public void Computers_keep_aircraft_at_home_in_a_sandstorm_and_send_them_when_it_clears(string id, BotLevel level)
    {
        const int from = 40 * Second, until = 200 * Second;
        (Match clear, int[] early, Action go) = Airbase(id, level, Only(WeatherKind.Rain, 1_000_000, 2_000_000));
        bool went = false;
        while (clear.World.Tick < until && !went) { go(); went |= early.Any(i => IsOut(clear.World, i)); }
        Assert.True(went, "without a storm they go at once");
        (Match match, int[] wing, Action step) = Airbase(id, level, Only(WeatherKind.Sand, from, until));
        World world = match.World;
        while (world.Tick < until - 60 * Second) { step(); if (world.Tick > from + 45 * Second) Assert.DoesNotContain(wing, i => IsOut(world, i)); }
        Assert.All(wing, i => Assert.True(world.Alive[i]));
        bool after = false;
        while (!after && world.Tick < until + 90 * Second) { step(); after = wing.Any(i => IsOut(world, i)); }
        Assert.True(after, "they set off again when it has cleared");
    }

    [Fact]
    public void Bombers_on_their_way_turn_round_when_a_storm_comes()
    {
        // They set off before anybody has been told.
        const int from = 75 * Second;
        (Match match, int[] wing, Action step) = Airbase("nightjar", BotLevel.Medium, Only(WeatherKind.Sand, from, 1_000_000));
        World world = match.World;
        bool went = false;
        while (world.Tick < from + 45 * Second) { step(); went |= wing.Any(i => IsOut(world, i)); }
        Assert.True(went);
        Assert.All(wing, i => Assert.Equal(AirState.Landed, world.Air[i]));
    }

    // ---- The rest of what they think ----

    [Fact]
    public void They_know_how_much_of_a_match_has_weather()
    {
        Assert.Equal(0, new WeatherClock(WeatherChoice.None, 1, "fjords").Share);
        foreach (WeatherChoice choice in new[] { WeatherChoice.Sometimes, WeatherChoice.Often })
        {
            var sky = new WeatherClock(choice, 9, "fjords");
            Assert.InRange(100.0 * sky.Spells.Sum(s => (long)s.Until - s.From) / sky.Spells[^1].Until, sky.Share - 3, sky.Share + 3);
        }
    }

    [Fact]
    public void Lasers_and_aircraft_are_worth_a_little_less_where_there_is_weather()
    {
        Dictionary<string, int> Judge(WeatherChoice choice)
        {
            var match = new Match(MatchSetup.Bases(7, BotLevel.Medium, BotLevel.Medium) with { Map = "Salt Coast", Weather = choice });
            return new Builder(match, 0, BotLevel.Medium, 1).JudgeUnits().ToDictionary(j => j.Id, j => j.Worth);
        }
        Dictionary<string, int> none = Judge(WeatherChoice.None), often = Judge(WeatherChoice.Often), sometimes = Judge(WeatherChoice.Sometimes);
        // Not the Nightjar: its reach is so short that the whole numbers of its worth are too coarse to show 1%.
        foreach (string id in new[] { "hammerhead", "shrike", "refractor" })
        {
            Assert.InRange(often[id], none[id] * 80 / 100, none[id] - 1);
            Assert.InRange(sometimes[id], often[id], none[id]);
        }
        Assert.True(often["riflemen"] >= none["riflemen"]);
    }

    /// <summary>The fewest squads with which a computer attacks an army that it sees, at the first Ebb.</summary>
    private static int Dares(BotLevel level, WeatherClock sky)
    {
        string[] units = [.. Types.All.Where(t => !t.IsBuilding).Select(t => t.Id)]; // so that it has only what the test gives it
        for (int squads = 8; squads < 40; squads += 2)
        {
            var match = new Match(MatchSetup.Bases(1, null, level) with { Forbidden = units });
            World world = match.World;
            world.Sky = sky;
            int home = world.Map.Home(0, Mover.Land), own = world.Map.Home(1, Mover.Land);
            for (int n = 0; n < 12; n++) world.Add(Types.Find("panther"), 0, home + n % 4 * 6 + n / 4 * 6 * world.Map.Width);
            for (int n = 0; n < squads; n++) world.Add(Types.Find("missile-team"), 1, own + n % 8 * 2 + n / 8 * 2 * world.Map.Width);
            world.Views[1].Light(-1, world.Map.CentreX(home), world.Map.CentreY(home), TeamView.FromAbove, 80_000, 1_000_000);
            while (world.Tick < Tide.RisingAt && match.Winner < 0) match.Step();
            if (match.Log.Any(l => l.Command is { Player: 1, Kind: OrderKind.AttackMove } sent && sent.Units.Length > squads / 2 && world.Map.Between(sent.Cell, own) > 200_000L * 200_000)) return squads;
        }
        return int.MaxValue;
    }

    [Fact]
    public void An_army_that_is_nearly_large_enough_goes_when_it_gets_there_in_fog()
    {
        foreach (BotLevel level in new[] { BotLevel.Easy, BotLevel.Medium, BotLevel.Hard })
        {
            int clear = Dares(level, Only(WeatherKind.Fog, 1_000_000, 2_000_000)), fog = Dares(level, Only(WeatherKind.Fog));
            Assert.True(level == BotLevel.Easy ? fog == clear : fog < clear, $"{level}: {fog} squads in fog, {clear} without");
        }
    }

    [Theory]
    [MemberData(nameof(Wars))]
    public void Matches_with_weather_go_on_as_always(string map, string teams, SeaSpeed sea, MatchMode mode, BotLevel level)
    {
        var match = new Match(MatchSetup.Teams(12, map, teams, level, mode: mode) with { Sea = sea, Weather = WeatherChoice.Often, Landmarks = mode == MatchMode.Bases });
        World world = match.World;
        var stood = new int[match.Players.Length];
        var was = new Dictionary<int, int>();
        while (match.Winner < 0 && world.Tick < 10 * Minute)
        {
            match.Step();
            if (world.Tick % Minute != 0) continue;
            var moved = new int[stood.Length];
            var armed = new int[stood.Length];
            for (int i = 0; i < world.Count; i++)
            {
                if (!world.Alive[i] || world.TypeOf(i) is not { IsBuilding: false, Damage: > 0 }) continue;
                armed[world.Player[i]]++;
                if (!was.TryGetValue(world.IdOf(i), out int cell) || world.Map.Between(cell, world.CellOf(i)) > 8000L * 8000) moved[world.Player[i]]++;
                was[world.IdOf(i)] = world.CellOf(i);
            }
            for (int p = 0; p < stood.Length; p++)
            {
                stood[p] = moved[p] > 0 || armed[p] < 3 ? 0 : stood[p] + 1;
                Assert.True(stood[p] < 3, $"nobody of player {p} has moved for {stood[p]} minutes, at {world.Tick / Minute} min");
            }
        }
        Assert.True(match.Winner >= 0 || world.Tick >= 10 * Minute);
        Assert.True(world.LostInBattle.Sum() > 0 || match.Winner >= 0 || sea == SeaSpeed.HighWater, "nobody fights");
    }

    public static TheoryData<string, string, SeaSpeed, MatchMode, BotLevel> Wars()
    {
        var all = new TheoryData<string, string, SeaSpeed, MatchMode, BotLevel>();
        // The newest map comes last, so that every other keeps its sea and its level.
        MapPlan[] maps = [.. MapFile.All.Where(m => !m.Practice).OrderBy(m => m.Id == "ember")];
        for (int n = 0; n < maps.Length; n++)
        {
            int starts = maps[n].Starts.Length;
            all.Add(maps[n].Title, starts == 2 ? "1v1" : starts < 6 ? "2v2" : n % 2 == 0 ? "1v1v1v1" : "2v2", (SeaSpeed)(n % 5), MatchMode.Bases, (BotLevel)(n % 4));
            all.Add(maps[n].Title, "1v1", (SeaSpeed)((n + 2) % 5), MatchMode.Vents, (BotLevel)((n + 1) % 4));
        }
        all.Add(maps.First(m => m.Starts.Length == 8).Title, "2v2v2v2", SeaSpeed.Normal, MatchMode.Bases, BotLevel.Hard);
        return all;
    }

    [Fact]
    public void A_match_of_several_computers_goes_on_the_same_after_a_save_in_the_middle_of_a_storm()
    {
        MatchSetup setup = MatchSetup.Teams(3, "Storm Coast", "1v1", BotLevel.Admiral) with { Weather = WeatherChoice.Often };
        MatchState one = MatchState.Begin(new Match(setup));
        // The second spell: by then they have aircraft and armies.
        Spell spell = one.Match.World.Sky.Spells[1];
        while (one.Match.World.Tick < (spell.From + spell.Until) / 2 && one.Match.Winner < 0) one.Match.Step();
        Assert.True(one.Match.Winner < 0);
        Match loaded = MatchState.Load(one.Save()).Match;
        Assert.Null(MatchState.Difference(loaded, one.Match));
        while (loaded.World.Tick < spell.Until + 20 * Second && loaded.Winner < 0) { one.Match.Step(); loaded.Step(); }
        Assert.Equal(one.Match.Fingerprint(), loaded.Fingerprint());
        Assert.Null(MatchState.Difference(loaded, one.Match));
    }
}
