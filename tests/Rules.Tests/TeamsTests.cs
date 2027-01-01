using Xunit;

namespace TidebreakWars.Rules.Tests;

/// <summary>Matches of more than two teams, on the plain map with eight start places.</summary>
public class TeamsTests
{
    private static readonly Catalogue Types = Catalogue.Standard;
    private static MapPlan Eight => MapFile.Plan(Map.PracticeEight);

    /// <summary>Everybody is a person, so nothing happens by itself.</summary>
    private static Match Quiet(string teams, MatchMode mode = MatchMode.Bases, ulong seed = 5)
    {
        MatchSetup setup = MatchSetup.Teams(seed, Map.PracticeEight, teams, mode: mode);
        return new Match(setup with { Players = [.. setup.Players.Select((p, n) => p with { Computer = null, Start = n })] });
    }

    private static void Destroy(Match match, int side)
    {
        World world = match.World;
        for (int i = 0; i < world.Count; i++) if (world.Alive[i] && world.Team[i] == side && world.TypeOf(i).IsCore) world.Remove(i, EventKind.Destroyed);
    }

    [Fact]
    public void Allies_sit_beside_each_other_and_everybody_has_a_place_of_his_own()
    {
        var used = new HashSet<string>();
        foreach (string teams in new[] { "1v1", "1v1v1", "2v2", "2v2v2", "4v4", "1v7", "3v2v1", "1v1v1v1v1v1v1v1", "2v2v2v2" })
            for (ulong seed = 0; seed < 40; seed++)
            {
                MatchSetup setup = MatchSetup.Teams(seed, Map.PracticeEight, teams);
                int[] seat = Seating.Deal(setup, Eight)!;
                Assert.Equal(seat, Seating.Deal(setup, Eight));
                Assert.Equal(seat.Length, seat.Distinct().Count());
                Assert.All(seat, s => Assert.InRange(s, 0, 7));
                used.Add(teams + seat[0]);
                // Going around the map, each side comes once and in one piece.
                int[] around = [.. Enumerable.Range(0, 8).Select(s => Array.IndexOf(seat, s)).Where(p => p >= 0).Select(p => (int)setup.Players[p].Side)];
                int changes = Enumerable.Range(0, around.Length).Count(n => around[n] != around[(n + 1) % around.Length]);
                Assert.Equal(around.Distinct().Count(), changes);
                if (seat.Length <= 4) for (int a = 0; a < seat.Length; a++) for (int b = 0; b < a; b++) Assert.InRange(Math.Abs(seat[a] - seat[b]), 2, 6);
            }
        Assert.Equal(9 * 8, used.Count); // the first player starts everywhere
    }

    [Fact]
    public void A_colour_changes_nothing_in_a_match_and_a_save_keeps_it()
    {
        MatchSetup plain = MatchSetup.Duel(5, BotLevel.Easy, BotLevel.Easy);
        Match without = new(plain), with = new(plain with { Players = [.. plain.Players.Select((p, n) => p with { Colour = 6 - n })] });
        Saves.MatchState state = Saves.MatchState.Begin(with);
        for (int n = 0; n < 200; n++) { without.Step(); with.Step(); }
        Assert.Equal(without.World.Fingerprint(), with.World.Fingerprint());
        Assert.Equal([6, 5], Saves.MatchState.Load(state.Save()).Match.Setup.Players.Select(p => p.Colour!.Value));
        Assert.Equal([6, 5], Saves.SaveHead.Of(with, 0).Players.Select(p => p.Colour!.Value));
    }

    [Theory]
    [InlineData("Storm Coast"), InlineData(Map.PracticeEight)]
    public void Friends_in_survival_begin_as_near_to_each_other_as_the_coast_allows(string map)
    {
        MapPlan plan = MapFile.Plan(map);
        int places = plan.Starts.Length;
        double Apart(int one, int two) => Math.Sqrt(Math.Pow(plan.Starts[one].Land[0] - plan.Starts[two].Land[0], 2) + Math.Pow(plan.Starts[one].Land[1] - plan.Starts[two].Land[1], 2));
        double Nearest(int place, params int[] taken) => Enumerable.Range(0, places).Where(p => p != place && !taken.Contains(p)).Min(p => Apart(place, p));
        var used = new HashSet<int>();
        for (ulong seed = 0; seed < 40; seed++)
        {
            MatchSetup setup = MatchSetup.SurviveTogether(seed, map, BotLevel.Easy, null, BotLevel.Easy, null);
            int[] seat = Seating.Deal(setup, plan)!;
            Assert.Equal(seat.Length, seat.Distinct().Count());
            Assert.True(Apart(seat[0], seat[2]) == Nearest(seat[0]) || Apart(seat[0], seat[2]) == Nearest(seat[2]), $"{seat[0]} and {seat[2]}");
            used.Add(seat[0]);
            // Who has chosen keeps his place, and his friend comes to him. Two who have chosen are left where they are.
            setup.Players[0] = setup.Players[0] with { Start = (int)seed % places };
            seat = Seating.Deal(setup, plan)!;
            Assert.Equal(setup.Players[0].Start, seat[0]);
            Assert.Equal(Nearest(seat[0]), Apart(seat[0], seat[2]));
            setup.Players[2] = setup.Players[2] with { Start = ((int)seed + places / 2) % places };
            seat = Seating.Deal(setup, plan)!;
            Assert.Equal((setup.Players[0].Start, setup.Players[2].Start), (seat[0], seat[2]));
        }
        Assert.True(used.Count > places / 2); // and not always in the same corner
    }

    [Fact]
    public void Whoever_chooses_a_start_place_gets_it()
    {
        MatchSetup setup = MatchSetup.Teams(3, Map.PracticeEight, "2v2v1");
        setup.Players[3] = setup.Players[3] with { Start = 6 };
        setup.Players[0] = setup.Players[0] with { Start = 1 };
        int[] seat = Seating.Deal(setup, Eight)!;
        Assert.Equal((1, 6), (seat[0], seat[3]));
        Assert.Contains(seat[1], new[] { 0, 2 });
        Assert.Contains(seat[2], new[] { 5, 7 });
        Assert.Equal(5, seat.Distinct().Count());
        setup.Players[2] = setup.Players[2] with { Start = 6 };
        Assert.Throws<ArgumentException>(() => Seating.Deal(setup, Eight));
        Assert.Throws<ArgumentException>(() => Seating.Deal(MatchSetup.Teams(1, Map.PracticeEight, "5v4"), Eight));
        Assert.Throws<ArgumentException>(() => MatchSetup.Teams(1, Map.PracticeEight, "1vx"));
        Assert.Null(Seating.Deal(Today.Bases(1), MapFile.Plan(Map.PracticeBases)));
        Assert.Throws<ArgumentException>(() => new Match(MatchSetup.Teams(1, Map.PracticeBases, "1v1v1"))); // two places, three sides
    }

    [Fact]
    public void Every_base_starts_on_good_ground()
    {
        Match match = Quiet("1v1v1v1v1v1v1v1");
        World world = match.World;
        for (int p = 0; p < 8; p++)
        {
            int[] own = [.. Enumerable.Range(0, world.Count).Where(i => world.Player[i] == p)];
            Assert.Equal([Role.Command, Role.Turret, Role.Tank, Role.Raider, Role.Raider], own.Select(i => world.TypeOf(i).Role));
            foreach (int i in own)
            {
                if (world.TypeOf(i).IsBuilding) Assert.Equal(Footing.Dry, world.Map.FootingOf(world.TypeOf(i), world.CellOf(i)));
                Assert.True(world.Map.InBase(p, world.CellOf(i)));
                Assert.False(world.Map.InEnemyBase(p, world.CellOf(i)));
                for (int side = 0; side < 8; side++) Assert.Equal(side == p, world.Views[side].CanSee(i));
            }
        }
    }

    [Fact]
    public void A_team_without_a_building_is_out_and_the_last_team_wins()
    {
        Match match = Quiet("1v2v1");
        World world = match.World;
        world.KeepEvents = true;
        match.Step();
        Destroy(match, 0);
        match.Step();
        Assert.Contains(world.Events, e => e.Kind == EventKind.SideOut && e.Unit == 0);
        Assert.True(match.IsOut(0) && match.Players[0].Out && match.Winner < 0);
        Assert.DoesNotContain(Enumerable.Range(0, world.Count), i => world.Alive[i] && world.Team[i] == 0);
        // One of two allies loses everything: the other takes over what is left, and the side goes on.
        for (int i = 0; i < world.Count; i++) if (world.Alive[i] && world.Player[i] == 1 && world.TypeOf(i).IsCore) world.Remove(i, EventKind.Destroyed);
        world.Events.Clear();
        match.Step();
        Assert.True(match.Players[1].Out && !match.IsOut(1) && match.Winner < 0);
        Assert.DoesNotContain(world.Events, e => e.Kind == EventKind.SideOut);
        Assert.Contains(world.Events, e => e.Kind == EventKind.PlayerOut && e.Unit == 1 && e.Other == 2);
        Assert.Contains(Enumerable.Range(0, world.Count), i => world.Alive[i] && world.Team[i] == 1 && world.StartOf(world.Player[i]) == 2 && world.TypeOf(i).Role == Role.Tank);
        Destroy(match, 1);
        match.Step();
        Assert.Equal(2, match.Winner);
    }

    [Fact]
    public void When_the_last_teams_fall_together_one_of_them_wins_and_nobody_who_was_out()
    {
        Match match = Quiet("1v1v1");
        Destroy(match, 1);
        match.Step();
        Destroy(match, 0);
        Destroy(match, 2);
        match.Step();
        Assert.Contains(match.Winner, new[] { 0, 2 });
    }

    [Fact]
    public void A_vent_changes_hands_among_three_teams()
    {
        Match match = Quiet("1v1v1", MatchMode.Vents);
        World world = match.World;
        int vent = Array.FindIndex(world.Map.Vents, v => v.Start < 0), cell = world.Map.Vents[vent].Cell;
        int Tank(byte player) => world.Add(Types.Find("halberd"), player, cell);
        for (int i = 0; i < world.Count; i++) world.Stances[i] = Stance.HoldFire;
        void Run(int ticks) { for (int t = 0; t < ticks; t++) match.Step(); }
        int first = Tank(0);
        world.Stances[first] = Stance.HoldFire;
        Run(Match.CaptureTime + 5);
        Assert.Equal((0, 0, 1), (match.Owner[vent], match.Taker[vent], match.VentsTaken[0]));
        Assert.True(match.Points[0] > 0 && match.Points[1] == 0);
        world.Remove(first, EventKind.Destroyed);
        int second = Tank(2);
        world.Stances[second] = Stance.HoldFire;
        Run(Match.CaptureTime); // what the first has done is undone, and he still holds it
        Assert.Equal((0, 0), (match.Owner[vent], match.Capture[vent]));
        int third = Tank(1);
        world.Stances[third] = Stance.HoldFire;
        Run(3);
        Assert.True(match.Contested[vent]);
        world.Remove(third, EventKind.Destroyed);
        Run(Match.CaptureTime + 1);
        Assert.Equal((2, 2, 1), (match.Owner[vent], match.Taker[vent], match.VentsTaken[2]));
    }

    [Fact]
    public void In_a_race_all_vents_lie_on_the_seabed_and_the_first_with_enough_points_wins()
    {
        var map = new Map(Map.PracticeEight, 4, MatchMode.Vents);
        Assert.InRange(map.Vents.Length, 9, 30);
        Assert.Contains(map.Vents, v => v.Start < 0);
        Assert.All(map.Vents, v => Assert.True(!map.IsClosed(Mover.Land, v.Cell, 0) && map.IsClosed(Mover.Land, v.Cell, Tide.FloodAt) && !map.IsClosed(Mover.Ship, v.Cell, Tide.FloodAt)));
        Match match = Quiet("1v1v1", MatchMode.Vents);
        match.Points[1] = match.PointsToWin * Tide.TicksPerSecond;
        match.Points[2] = match.Points[1] - 1;
        match.Step();
        Assert.Equal(1, match.Winner);
    }

    [Fact]
    public void Any_enemy_counts_for_jammers_and_hidden_boats()
    {
        Match match = Quiet("1v1v1");
        World world = match.World;
        int here = world.Map.Home(0, Mover.Land), drone = world.Add(Types.Find("gull"), 0, here);
        Assert.False(world.IsJammed(drone));
        int jammer = Types.All.First(t => t.Jams > 0).Index;
        world.Add(jammer, 2, here + 3);
        match.Step();
        Assert.True(world.IsJammed(drone));
        int sea = world.Map.Home(0, Mover.Ship), boat = world.Add(Types.All.First(t => t.Dives > 0).Index, 0, sea);
        Assert.False(world.IsSeenByEnemy(boat));
        world.Add(Types.Find("lamplighter"), 2, sea + 4);
        match.Step();
        Assert.True(world.IsSeenByEnemy(boat) && world.Views[2].CanSee(boat) && !world.Views[1].CanSee(boat));
    }

    [Fact]
    public void Safe_ground_is_that_of_everybody_but_the_enemies_and_the_way_there_is_measured_right()
    {
        World world = Quiet("2v1").World; // places 0 and 1 are allies, 2 is the enemy, the rest is empty
        Map map = world.Map;
        int[] home = [.. Enumerable.Range(0, 8).Select(s => map.Home(s, Mover.Land) + 12)];
        Assert.Equal([true, true, false, true], home.Take(4).Select(c => map.IsSafe(0, Mover.Land, c)));
        Assert.Equal([false, false, true, true], home.Take(4).Select(c => map.IsSafe(1, Mover.Land, c)));
        for (int cell = 0; cell < map.Cells; cell += 977)
            for (int side = 0; side < 2; side++)
            {
                int time = map.RetreatTime(side, Mover.Land, 325, cell);
                Assert.Equal(map.IsSafe(side, Mover.Land, cell), time == 0);
            }
        // Beside the enemy's base it takes longer than for him.
        int near = Enumerable.Range(0, map.Cells).First(c => map.EverOpen(Mover.Land, c) && map.RetreatTime(1, Mover.Land, 325, c) is > 0 and < 200 && map.IsAtStart(2, c, 10));
        Assert.True(map.RetreatTime(0, Mover.Land, 325, near) > map.RetreatTime(1, Mover.Land, 325, near));
    }

    [Fact]
    public void Everybody_hears_who_destroyed_something()
    {
        Match match = Quiet("1v1v1");
        World world = match.World;
        world.KeepEvents = true;
        int tank = Types.Find("halberd"), home = world.Map.Front(world.StartOf(0));
        int victim = world.Add(tank, 0, home), hunter = world.Add(tank, 2, home + 6);
        world.Mend(hunter, 10_000);
        world.Health[victim] = 100;
        int by = -2;
        for (int t = 0; t < 600 && by == -2; t++)
        {
            world.Events.Clear();
            match.Step();
            foreach (Event e in world.Events) if (e.Kind == EventKind.Destroyed && e.Unit == victim) by = e.Other;
        }
        Assert.Equal(2, by);
        world.Events.Clear();
        world.Harm(hunter, int.MaxValue, 1);
        Assert.Contains(world.Events, e => e.Kind == EventKind.Destroyed && e.Unit == hunter && e.Other == 1);
    }

    [Theory]
    [InlineData("2v2v2", MatchMode.Bases, 3)]
    [InlineData("1v2v1", MatchMode.Vents, 1)]
    public void A_match_of_several_teams_can_be_played_again(string teams, MatchMode mode, int minutes)
    {
        MatchSetup setup = MatchSetup.Teams(9, Map.PracticeEight, teams, mode: mode);
        var first = new Match(setup);
        for (int t = 0; t < minutes * 1200; t++) first.Step();
        var again = new Match(setup, replay: true);
        int next = 0;
        while (again.World.Tick < first.World.Tick)
        {
            while (next < first.Log.Count && first.Log[next].Tick == again.World.Tick) again.Give(first.Log[next++].Command);
            again.Step();
        }
        Assert.True(first.Log.Count > 20);
        Assert.Equal(first.Fingerprint(), again.Fingerprint());
    }
}
