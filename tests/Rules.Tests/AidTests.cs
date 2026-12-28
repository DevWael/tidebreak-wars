using TidebreakWars.Rules;
using TidebreakWars.Saves;
using Xunit;

namespace TidebreakWars.Rules.Tests;

/// <summary>What regions of the coast give to a start: it stands there on every map, it works, and it is in nobody's way.</summary>
public class AidTests
{
    private static readonly string[] _maps = ["Storm Coast", "Salt Coast", "Great Delta", "Northern Fjords", "Coral Isles"];
    private static readonly Aid[] _kinds = Enum.GetValues<Aid>();
    private static readonly Aid[] _full = [.. _kinds.SelectMany(a => Enumerable.Repeat(a, 3))];

    public static TheoryData<string, Union> Everywhere()
    {
        var all = new TheoryData<string, Union>();
        foreach (string map in _maps) foreach (Union union in Enum.GetValues<Union>()) all.Add(map, union);
        return all;
    }

    /// <summary>Everybody for himself, one on each start place, and nobody gives an order.</summary>
    private static Match Full(string map, Union union, Aid[]? aids, SeaSpeed sea = SeaSpeed.Normal) =>
        new(new MatchSetup(4, [.. MapFile.Plan(map).Starts.Select((_, n) => new PlayerSetup((byte)n, Army: union, Start: n, Aids: aids))], Map: map, Mode: MatchMode.Bases, Sea: sea));

    private static MatchSetup Neighbours(string map, int one, int other, Aid[]? first, Aid[]? second, BotLevel? level = BotLevel.Medium, Union union = Union.Nato) =>
        new(7, [new PlayerSetup(0, level, Army: union, Start: one - 1, Aids: first), new PlayerSetup(1, level, Army: union, Start: other - 1, Aids: second)], Map: map, Mode: MatchMode.Bases);

    private static int[] Of(Match match, int player, Func<UnitType, bool> kind) =>
        [.. Enumerable.Range(0, match.World.Count).Where(i => match.World.Alive[i] && match.World.Player[i] == player && kind(match.World.TypeOf(i)))];

    private static int Count(Match match, int player, params Role[] roles) => Of(match, player, t => roles.Contains(t.Role)).Length;

    private static void Run(Match match, int ticks) { for (int t = 0; t < ticks; t++) match.Step(); }

    // ---- What it is ----

    [Theory]
    [MemberData(nameof(Everywhere))]
    public void Each_one_stands_on_every_start_place(string map, Union union)
    {
        // In each match the start places have other kinds, so six matches show every kind on every place. Half of the places have three
        // of it and half one, and the other union has it the other way round: the ground is the same for both.
        for (int round = 0; round < _kinds.Length; round++)
            {
                Aid Kind(int p) => _kinds[(p + round) % _kinds.Length];
                int Times(int p) => (p + round + (int)union) % 2 == 0 ? 1 : 3;
                MatchSetup setup = new(4, [.. MapFile.Plan(map).Starts.Select((_, n) => new PlayerSetup((byte)n, Army: union, Start: n, Aids: [.. Enumerable.Repeat(Kind(n), Times(n))]))], Map: map, Mode: MatchMode.Bases);
                Match match = new(setup);
                for (int p = 0; p < match.Players.Length; p++)
                {
                    (Aid aid, int times) = (Kind(p), Times(p));
                    string where = $"{map}, {union}, start {p + 1}, {times} {aid}";
                    (int turrets, int flak, int tanks, int tech, int fields, int planes, int ships) =
                        (Count(match, p, Role.Turret), Count(match, p, Role.AntiAir), Count(match, p, Role.Tank), Count(match, p, Role.Tech), Count(match, p, Role.Airfield), Of(match, p, t => t.Mover == Mover.Air).Length, Of(match, p, t => t.Mover == Mover.Ship).Length);
                    bool all = times == 3;
                    Assert.True((turrets, flak) == (aid != Aid.Walls ? 1 : all ? 4 : 3, aid == Aid.Walls && all ? 1 : 0), $"{turrets} turrets and {flak} batteries: {where}");
                    Assert.True(tanks == 1 + (aid == Aid.Tanks ? Match.AidTanks(times) : 0), $"{tanks} tanks: {where}");
                    Assert.Equal(aid == Aid.Tanks ? 3 : 2, Count(match, p, Role.Raider));
                    Assert.True(tech == (aid == Aid.Sight ? 1 : 0), $"{tech} radars: {where}");
                    Assert.True(fields == (aid == Aid.Aircraft ? 1 : 0) && planes == (aid == Aid.Aircraft ? Match.AidAircraft(times, union) : 0), $"{fields} airfields, {planes} aircraft: {where}");
                    Assert.True(ships == (aid == Aid.Ship ? Match.AidShips(times) : 0), $"{ships} ships: {where}");
                    int walls = match.World.Walls.Count(w => w.Player == p && w.Health == Wall.Full * 100);
                    if (aid == Aid.Walls) Assert.True(walls >= 6 && match.World.Walls.Any(w => w.Player == p && w.Gate), $"{walls} pieces of wall: {where}"); else Assert.Equal(0, walls);
                    // What finds no place is paid for. Only the last wall may be missing.
                    int more = match.Players[p].Money - match.Setup.StartMoney - (aid == Aid.Money ? Match.AidMoney(times) : 0);
                    Assert.True(more == 0 || aid == Aid.Walls && all && more < 500, $"{more} brine-fire for something without a place: {where}");
                }
            }
    }

    [Fact]
    public void Money_comes_at_once_and_what_is_too_much_becomes_money()
    {
        Match match = new(Neighbours("Salt Coast", 3, 4, [Aid.Money], [.. Enumerable.Repeat(Aid.Tanks, 5)], null));
        Assert.Equal(6000 + Match.AidMoney(1), match.Players[0].Money);
        Assert.Equal(6000 + 2 * Match.AidLeft, match.Players[1].Money);
        Assert.Equal(1 + Match.AidTanks(3), Count(match, 1, Role.Tank));
        match = new(Neighbours("Salt Coast", 3, 4, [Aid.Money], null, null) with { UnlimitedMoney = true });
        Assert.Equal(match.Players[1].Money, match.Players[0].Money);
    }

    [Fact]
    public void Sight_is_for_his_side_alone()
    {
        Match match = new(Neighbours("Great Delta", 4, 5, [Aid.Sight], null, null));
        World world = match.World;
        Map map = world.Map;
        int one = map.Home(3, Mover.Land), other = map.Home(4, Mover.Land), middle = map.CellAt((map.CentreX(one) + map.CentreX(other)) / 2, (map.CentreY(one) + map.CentreY(other)) / 2);
        for (int look = 0; look < 2; look++)
        {
            Assert.Equal(100, world.Views[0].Vision.KnownPercent);
            Assert.InRange(world.Views[1].Vision.KnownPercent, 0, 20);
            Assert.True(world.Views[0].Sees(middle) && !world.Views[1].Sees(middle));
            Assert.False(world.Views[0].Sees(other));
            Run(match, 2400);
        }
        // The second shows the door of the enemy, the third his base.
        match = new(Neighbours("Great Delta", 4, 5, [Aid.Sight, Aid.Sight], null, null));
        Assert.True(match.World.Views[0].Sees(map.Front(4)));
        match = new(Neighbours("Great Delta", 4, 5, [Aid.Sight, Aid.Sight, Aid.Sight], null, null));
        Assert.True(match.World.Views[0].Sees(other));
        Assert.False(match.World.Views[1].Sees(one));
    }

    [Theory]
    [InlineData("france", "ricochet")]
    [InlineData("iran", "lenj")]
    [InlineData("ukraine", "lamplighter")] // its own ship has no gun
    [InlineData("russia", "black-ice")]
    [InlineData(null, "lamplighter")]
    public void The_ship_is_that_of_his_country(string? country, string ship)
    {
        Match match = new(new MatchSetup(3, [new PlayerSetup(0, Country: country, Start: 0, Aids: [Aid.Ship]), new PlayerSetup(1, Start: 7)], Map: "Coral Isles", Mode: MatchMode.Bases));
        Assert.Equal(ship, match.World.TypeOf(Of(match, 0, t => t.Mover == Mover.Ship)[0]).Id);
    }

    // ---- It works ----

    [Theory]
    [MemberData(nameof(Everywhere))]
    public void Ships_are_safe_at_every_tide_and_aircraft_stand_on_their_pads(string map, Union union)
    {
        foreach (SeaSpeed sea in new[] { SeaSpeed.Normal, SeaSpeed.LowWater, SeaSpeed.HighWater })
        {
            Match match = Full(map, union, [Aid.Ship, Aid.Ship, Aid.Ship, Aid.Aircraft, Aid.Aircraft, Aid.Aircraft], sea);
            World world = match.World;
            for (int p = 0; p < match.Players.Length; p++)
            {
                foreach (int ship in Of(match, p, t => t.Mover == Mover.Ship)) Assert.True(world.Map.NeverCloses(Mover.Ship, world.CellOf(ship)), $"{world.TypeOf(ship).Id} at start {p + 1} can lie dry");
                foreach (int jet in Of(match, p, t => t.NeedsPad)) Assert.True(world.Air[jet] == AirState.Landed && world.TypeOf(world.FieldOf(jet)).Role == Role.Airfield, $"{world.TypeOf(jet).Id} at start {p + 1} has no pad");
            }
            int all = Enumerable.Range(0, world.Count).Count(i => world.Alive[i]);
            if (sea != SeaSpeed.Normal) continue; // a sea that stands still does nothing to them later
            Run(match, world.Map.Clock.Cycle + 200);
            Assert.Equal(all, Enumerable.Range(0, world.Count).Count(i => world.Alive[i]));
            Assert.True(Enumerable.Range(0, world.Count).All(i => world.Kind[i] != Mover.Ship || !world.IsCaught(i)));
        }
    }

    [Theory]
    [InlineData(Union.Nato)]
    [InlineData(Union.Soviet)]
    public void What_a_region_gives_needs_no_power(Union union)
    {
        Match with = new(Neighbours("Storm Coast", 5, 6, _full, null, null, union));
        Run(with, 40);
        Assert.Equal((with.Players[1].PowerMade, with.Players[1].PowerUsed), (with.Players[0].PowerMade, with.Players[0].PowerUsed));
        // Only the airfield counts as usual as soon as there is a plant.
        with.World.Add(with.Own(0, Role.Power), 0, with.World.Map.Home(4, Mover.Land) + 40 * with.World.Map.Width);
        Run(with, 2);
        Assert.Equal(with.Players[1].PowerUsed + 20, with.Players[0].PowerUsed);
        Assert.False(with.Players[0].LowPower);
        // Even when the base has none: the turrets of the region go on, the first one of the base does not.
        int more = with.World.Add(with.Own(0, Role.Factory), 0, with.World.Map.Home(4, Mover.Land) + 40);
        with.World.Add(with.Own(0, Role.Yard), 0, with.World.Map.Harbour(4));
        with.World.Add(with.Own(0, Role.Factory), 0, with.World.Map.Home(4, Mover.Land) - 40);
        with.World.Add(with.Own(0, Role.Tech), 0, with.World.Map.Home(4, Mover.Land) - 40 * with.World.Map.Width);
        Run(with, 2);
        Assert.True(more >= 0 && with.Players[0].LowPower);
        int[] guns = Of(with, 0, t => t.IsBuilding && t.Damage > 0);
        Assert.All(guns.Where(with.IsSupplied), i => Assert.False(with.World.NoPower[i]));
        Assert.True(guns.Count(with.IsSupplied) == 4);
    }

    // ---- In nobody's way ----

    [Theory]
    [MemberData(nameof(Everywhere))]
    public void Nobody_is_locked_in(string map, Union union)
    {
        Match match = Full(map, union, _full), plain = Full(map, union, null);
        World world = match.World;
        for (int p = 0; p < match.Players.Length; p++)
        {
            bool[] now = Reached(match, p), before = Reached(plain, p);
            for (int q = 0; q < match.Players.Length; q++)
                Assert.True(now[Beside(world, q)] == before[Beside(world, q)], $"{map}, {union}: a tank of start {p + 1} does not get to start {q + 1} any more");
            // Every unit of his drives on the same ground, and no building stands on a ramp.
            foreach (int unit in Of(match, p, t => t.Mover == Mover.Land)) Assert.True(now[world.CellOf(unit)], $"{map}, {union}, start {p + 1}: {world.TypeOf(unit).Id} is shut in");
            foreach (int building in Of(match, p, t => t.IsBuilding))
                foreach (int cell in world.Map.Under(world.TypeOf(building), world.CellOf(building))) Assert.False(world.Map.IsRamp(cell));
            // The yard still has its place.
            Assert.True(match.CheckPlace(p, match.Own(p, Role.Yard), world.Map.Harbour(p) + world.Map.ShiftFor(world.Types[match.Own(p, Role.Yard)], p), false) == plain.CheckPlace(p, match.Own(p, Role.Yard), world.Map.Harbour(p) + world.Map.ShiftFor(world.Types[match.Own(p, Role.Yard)], p), false));
        }

        // A cell right behind the front turret, where nothing stands in either match.
        static int Beside(World world, int q) => world.CellOf(Enumerable.Range(0, world.Count).First(i => world.Player[i] == q && world.TypeOf(i).Role == Role.Raider));
    }

    /// <summary>All cells where a tank of a player gets to from his base, at some tide. Own walls stand in its way, those of others can be broken.</summary>
    private static bool[] Reached(Match match, int player)
    {
        World world = match.World;
        Map map = world.Map;
        var seen = new bool[map.Cells];
        var queue = new Queue<int>();
        int from = world.CellOf(Of(match, player, t => t.Role == Role.Tank)[0]);
        seen[from] = true;
        queue.Enqueue(from);
        ReadOnlySpan<int> ways = [-map.Width - 1, -map.Width, -map.Width + 1, -1, 1, map.Width - 1, map.Width, map.Width + 1];
        while (queue.TryDequeue(out int at))
        {
            int steps = map.StepsFrom(Mover.Land, at);
            for (int n = 0; n < 8; n++)
                if ((steps >> n & 1) != 0 && at + ways[n] is var next && !seen[next] && !(map.WallAt(next) >= 0 && !map.IsEnemyWall(player, next) && map.IsWalled(player, next))) { seen[next] = true; queue.Enqueue(next); }
        }
        return seen;
    }

    // ---- The match around it ----

    [Fact]
    public void A_match_without_aids_is_what_it_was()
    {
        Match none = new(Neighbours("Salt Coast", 6, 7, null, null)), empty = new(Neighbours("Salt Coast", 6, 7, [], []));
        Run(none, 3000);
        Run(empty, 3000);
        Assert.Equal(none.Fingerprint(), empty.Fingerprint());
        // A race for vents has no bases, so nothing comes.
        Match race = new(MatchSetup.Duel(5, BotLevel.Easy, BotLevel.Easy)), gifted = new(race.Setup with { Players = [.. race.Setup.Players.Select(p => p with { Aids = _full })] });
        Run(race, 600);
        Run(gifted, 600);
        Assert.Equal(race.Fingerprint(), gifted.Fingerprint());
    }

    [Theory]
    [InlineData("Northern Fjords", 6, 7)]
    [InlineData("Coral Isles", 1, 2)]
    public void It_goes_on_in_the_same_way_after_loading_and_from_its_orders(string map, int one, int other)
    {
        MatchSetup setup = Neighbours(map, one, other, _full, [Aid.Aircraft, Aid.Walls, Aid.Sight], BotLevel.Hard, Union.Soviet);
        var match = new Match(setup);
        MatchState state = MatchState.Begin(match);
        MatchState first = MatchState.Load(state.Save());
        Assert.Null(MatchState.Difference(match, first.Match));
        Run(match, 2500);
        MatchState later = MatchState.Load(state.Save());
        Assert.Null(MatchState.Difference(match, later.Match));
        Assert.Equal(_full, later.Match.Setup.Players[0].Aids);
        Run(first.Match, 2500);
        Assert.Equal(match.Fingerprint(), first.Match.Fingerprint());
        Run(match, 1200);
        Run(later.Match, 1200);
        Assert.Equal(match.Fingerprint(), later.Match.Fingerprint());
        var again = new Match(setup, replay: true);
        foreach ((int tick, Command command) in match.Log) { while (again.World.Tick < tick) again.Step(); again.Give(command); }
        while (again.World.Tick < match.World.Tick) again.Step();
        Assert.Equal(match.Fingerprint(), again.Fingerprint());
    }

    [Theory]
    [InlineData("Wadden Sea", "2v2")]
    [InlineData("Storm Coast", "2v2v2")]
    public void Allies_can_all_have_them(string map, string teams)
    {
        MatchSetup setup = MatchSetup.Teams(8, map, teams);
        var match = new Match(setup with { Players = [.. setup.Players.Select(p => p with { Aids = _full })] });
        for (int p = 0; p < setup.Players.Length; p++) Assert.True(Count(match, p, Role.Airfield) == 1 && Of(match, p, t => t.Mover == Mover.Ship).Length == Match.AidShips(3) || match.Players[p].Money > setup.StartMoney + Match.AidMoney(3));
        Run(match, 2400);
        MatchSetup waves = MatchSetup.Survive(3, map, BotLevel.Easy, BotLevel.Medium);
        match = new Match(waves with { Players = [waves.Players[0] with { Aids = _full }, waves.Players[1]] });
        Run(match, 2400);
        Assert.Equal(1, Count(match, 0, Role.Tech));
    }

    [Theory]
    [InlineData(BotLevel.Easy, Union.Nato)]
    [InlineData(BotLevel.Medium, Union.Soviet)]
    [InlineData(BotLevel.Hard, Union.Nato)]
    [InlineData(BotLevel.Admiral, Union.Soviet)]
    public void Computers_build_on_as_usual(BotLevel level, Union union)
    {
        // The same computer with and without them. Easy takes seven minutes to its first factory with aids and six without: it rests long
        // after each building, and the airfield wants a second plant first. More than one such building later would be a stalled plan.
        (Match with, int factory) = Until(_full);
        (_, int usual) = Until(null);
        if (with.Winner == 0) return;
        Assert.True(factory <= usual + 75 * Tide.TicksPerSecond, $"the first factory stands at {factory / 1200.0:F1} min, and without aids at {usual / 1200.0:F1}");
        Assert.True(Count(with, 0, Role.Power) > 0 && Count(with, 0, Role.Extractor) > 0, "nothing of its plan stands");
        Assert.False(with.Players[0].LowPower);
        Assert.True(Count(with, 0, Role.Airfield) == 1 && Count(with, 0, Role.Tech) == 1); // no second one while it is poor

        (Match, int) Until(Aid[]? aids)
        {
            var match = new Match(Neighbours("Great Delta", 5, 6, aids, null, level, union));
            while (match.Winner < 0 && match.World.Tick < 10 * 1200 && Count(match, 0, Role.Factory) == 0) match.Step();
            int stands = match.World.Tick;
            while (aids != null && match.Winner < 0 && match.World.Tick < 7 * 1200) match.Step();
            return (match, stands);
        }
    }

    [Theory]
    [InlineData("Salt Coast", 7, 8, Union.Nato)]
    [InlineData("Coral Isles", 3, 4, Union.Soviet)]
    public void Computers_come_to_an_end(string map, int one, int other, Union union)
    {
        // Some matches of two equal computers go on for more than an hour, also without aids: one in thirty here, 8 of 200 on Wadden Sea.
        // So a second match may do what the first did not. One that stands still because of the aids would do so in both.
        for (ulong seed = 7; seed < 9; seed++)
        {
            var match = new Match(Neighbours(map, one, other, _full, _full, BotLevel.Medium, union) with { Seed = seed });
            while (match.Winner < 0 && match.World.Tick < 50 * 1200) match.Step();
            Assert.True(match.World.Tick > 3 * 1200);
            if (match.Winner >= 0) return;
        }
        Assert.Fail("two matches without an end");
    }
}
