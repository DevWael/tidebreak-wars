using TidebreakWars.Rules;
using TidebreakWars.Saves;
using Xunit;

namespace TidebreakWars.Rules.Tests;

/// <summary>The plan that friends draw: what a shape says, when an arrow is due, and what computers do about it.</summary>
public class PlanTests
{
    private static (int X, int Y)[] Line(params int[] metres) => [.. Enumerable.Range(0, metres.Length / 2).Select(n => (metres[2 * n] * 1000, metres[2 * n + 1] * 1000))];

    /// <summary>A line as a hand draws it: many places, and none exactly where it should be.</summary>
    private static (int X, int Y)[] ByHand(ulong seed, params int[] metres)
    {
        var dice = new Random64(seed);
        (int X, int Y)[] corners = Line(metres);
        var line = new List<(int X, int Y)>();
        for (int n = 1; n < corners.Length; n++)
            for (int s = 0, steps = Math.Max(1, Math.Max(Math.Abs(corners[n].X - corners[n - 1].X), Math.Abs(corners[n].Y - corners[n - 1].Y)) / 8000); s < steps; s++) line.Add((corners[n - 1].X + (corners[n].X - corners[n - 1].X) * s / steps + dice.Next(5000) - 2500, corners[n - 1].Y + (corners[n].Y - corners[n - 1].Y) * s / steps + dice.Next(5000) - 2500));
        line.Add(corners[^1]);
        return [.. line];
    }

    private static int[] Circle(int turn, int most = 24) => [.. Enumerable.Range(0, most + 1).SelectMany(n => new[] { 300 + (int)(80 * Math.Cos((n + turn) * Math.PI / 12)), 300 + (int)(60 * Math.Sin((n + turn) * Math.PI / 12)) })];

    [Fact]
    public void The_shape_says_what_is_meant()
    {
        for (ulong seed = 1; seed < 60; seed++)
        {
            Assert.Equal(PlanKind.Go, Chalk.Read([ByHand(seed, 100, 100, 300, 160)])?.Kind);
            Assert.Equal(PlanKind.Go, Chalk.Read([ByHand(seed, 100, 100, 200, 300, 400, 300, 500, 120)])?.Kind); // around something
            Assert.Equal(PlanKind.Go, Chalk.Read([ByHand(seed, 100, 100, 400, 110, 100, 130, 120, 140)])?.Kind); // there and back: nothing is inside
            Assert.Equal(PlanKind.Hold, Chalk.Read([ByHand(seed, Circle((int)seed))])?.Kind);
            Assert.Equal(PlanKind.Hold, Chalk.Read([ByHand(seed, Circle((int)seed, 21))])?.Kind); // not quite closed
            Assert.Equal(PlanKind.Hold, Chalk.Read([ByHand(seed, Circle((int)seed, 27))])?.Kind); // a little too far
            Assert.Equal(PlanKind.Hold, Chalk.Read([ByHand(seed, 100, 100, 300, 100, 300, 250, 100, 250, 100, 105)])?.Kind);
            Assert.Equal(PlanKind.Avoid, Chalk.Read([ByHand(seed, 100, 100, 200, 200), ByHand(seed + 99, 200, 105, 105, 200)])?.Kind);
            Assert.Equal(PlanKind.Avoid, Chalk.Read([ByHand(seed, 100, 100, 200, 200, 200, 100, 100, 200)])?.Kind); // without letting go
        }
        Assert.Null(Chalk.Read([Line(100, 100, 105, 102)]));
        Assert.Null(Chalk.Read([]));
        Assert.Equal(PlanKind.Go, Chalk.Read([Line(100, 100, 200, 100), Line(100, 300, 200, 300)])?.Kind); // two lines beside each other are no cross
        Assert.All(Enumerable.Range(1, 30), seed => Assert.True(Chalk.Read([ByHand((ulong)seed, [.. Enumerable.Range(0, 60).SelectMany(n => new[] { n * 20, n % 2 * 90 })])])!.Value.Points.Length <= Chalk.MostPoints));
    }

    private static Match Start(SeaSpeed sea = SeaSpeed.LowWater, string teams = "2v2", BotLevel level = BotLevel.Hard, string map = "Great Delta") =>
        new(MatchSetup.Teams(4, map, teams, level, person: true) with { StartMoney = 0, Sea = sea, MapKnown = true });

    private static void Run(Match match, int seconds) { for (int t = 0; t < seconds * 20 && match.Winner < 0; t++) match.Step(); }
    private static int Home(Match match, int player) => match.World.Map.Home(match.World.StartOf(player), Mover.Land);
    private static List<PlanView> Seen(Match match, int side) { var all = new List<PlanView>(); match.ReadPlans(side, all); return all; }

    private static int[] Army(Match match, int player, int count, int cell)
    {
        Map map = match.World.Map;
        var units = new List<int>();
        for (int ring = 0; ring < 14; ring++)
            for (int y = -ring; y <= ring; y++)
                for (int x = -ring; x <= ring; x++)
                    if (Math.Max(Math.Abs(x), Math.Abs(y)) == ring && cell + x * 5 + y * 5 * map.Width is var at && map.Has(at) && map.CanPark(Mover.Land, at) && units.Count < count) units.Add(match.World.Add(match.Own(player, Role.Tank), (byte)player, at));
        return [.. units];
    }

    private static int Place(Match match, int player, int metres)
    {
        Map map = match.World.Map;
        int home = Home(match, player);
        return match.Camps.Where(c => map.Region(Mover.Land, c) == map.Region(Mover.Land, map.Front(match.World.StartOf(player))) && Enumerable.Range(0, match.Players.Length).All(p => match.World.SideOf(p) == match.World.SideOf(player) || map.Between(c, Home(match, p)) > 350_000L * 350_000))
            .MinBy(c => Math.Abs(map.Between(c, home) - metres * 1000L * metres * 1000L));
    }

    /// <summary>A ring around a place, in cells.</summary>
    private static int[] Ring(Map map, int cell, int metres) => [.. Enumerable.Range(0, 12).Select(n => map.CellAt(map.CentreX(cell) + (int)(metres * 1000 * Math.Cos(n * Math.PI / 6)), map.CentreY(cell) + (int)(metres * 1000 * Math.Sin(n * Math.PI / 6))))];

    [Fact]
    public void An_ally_follows_an_arrow_and_only_his_side_sees_it()
    {
        Match match = Start();
        int[] army = Army(match, 1, 9, Home(match, 1) + 20 * match.World.Map.Width);
        int place = Place(match, 1, 350);
        match.Give(Match.Draw(0, PlanKind.Go, [Home(match, 1), place]));
        Run(match, 8);
        PlanView plan = Assert.Single(Seen(match, match.Setup.Players[0].Side));
        Assert.Equal(2, plan.Coming);
        Assert.False(plan.Tidal);
        Assert.Empty(Seen(match, 1 - match.Setup.Players[0].Side));
        Run(match, 100);
        Assert.True(army.Count(i => match.World.Alive[i] && match.World.Map.Between(match.World.CellOf(i), place) < 75_000L * 75_000) >= 3);
        Assert.Empty(match.Plans); // it is done, and fades
    }

    [Fact]
    public void An_ally_holds_what_is_ringed_until_it_is_taken_back()
    {
        Match match = Start();
        int[] army = Army(match, 1, 9, Home(match, 1) + 20 * match.World.Map.Width);
        int place = Place(match, 1, 350);
        match.Give(Match.Draw(0, PlanKind.Hold, Ring(match.World.Map, place, 70)));
        Run(match, 110);
        PlanView plan = Assert.Single(Seen(match, match.Setup.Players[0].Side));
        Assert.Equal((2, 2), (plan.Coming, plan.There));
        Assert.True(army.Where(i => match.World.Alive[i]).Select(match.World.GoalOf).Concat(army.Select(match.World.CellOf)).Distinct().Count() > 5); // not in one heap
        match.Give(Match.Wipe(1, plan.Number));
        Run(match, 2);
        Assert.Single(match.Plans);                 // nobody takes back what another has drawn
        match.Give(Match.Wipe(0, plan.Number));
        Run(match, 5);
        Assert.Empty(match.Plans);
        Assert.DoesNotContain(army, i => match.World.Alive[i] && match.World.Order[i] == OrderKind.AttackMove && match.World.Map.Between(match.World.GoalOf(i), place) < 75_000L * 75_000);
    }

    /// <summary>A line over a flat that lies between two dry places.</summary>
    private static int[] OverFlat(Match match, int player)
    {
        Map map = match.World.Map;
        int home = Home(match, player), region = map.Region(Mover.Land, map.Front(match.World.StartOf(player)));
        return match.Camps.Where(c => map.Region(Mover.Land, c) == region && map.Between(c, home) is > 150_000L * 150_000 and < 700_000L * 700_000 && map.CrossesFlats([home, c])).OrderBy(c => map.Between(c, home)).Select(c => new[] { home, c }).First();
    }

    [Fact]
    public void An_arrow_over_a_flat_waits_for_low_water()
    {
        Match match = Start(SeaSpeed.Normal);
        Map map = match.World.Map;
        int[] line = OverFlat(match, 1);
        while (map.Clock.Phase(match.World.Tick) != TidePhase.Flood) match.Step();
        int[] army = Army(match, 1, 9, Home(match, 1) + 20 * map.Width);
        match.Give(Match.Draw(0, PlanKind.Go, line));
        Run(match, 10);
        WarPlan plan = Assert.Single(match.Plans);
        Assert.True(plan.Tidal);
        Assert.True(plan.Due > match.World.Tick + 200, $"due {plan.Due}, now {match.World.Tick}");
        Assert.DoesNotContain(map.Under(line), c => map.EverOpen(Mover.Land, c) && map.IsClosed(Mover.Land, c, plan.Due));
        Assert.Equal(2, Seen(match, match.Setup.Players[0].Side)[0].Coming); // they say at once that they will come
        while (match.World.Tick < plan.Due - 20) { match.Step(); Assert.DoesNotContain(army, i => match.World.Alive[i] && map.Between(match.World.CellOf(i), line[1]) < 60_000L * 60_000); }
        Run(match, 130);
        Assert.True(army.Count(i => match.World.Alive[i] && map.Between(match.World.CellOf(i), line[1]) < 75_000L * 75_000) >= 3);
    }

    [Fact]
    public void Two_allies_share_two_drawings_out()
    {
        Match match = Start(teams: "3v1");
        foreach (int p in (int[])[1, 2]) Army(match, p, 8, Home(match, p) + 20 * match.World.Map.Width);
        match.Give(Match.Draw(0, PlanKind.Hold, Ring(match.World.Map, Place(match, 1, 250), 60)));
        match.Give(Match.Draw(0, PlanKind.Hold, Ring(match.World.Map, Place(match, 2, 250), 60)));
        Run(match, 12);
        Assert.All(Seen(match, match.Setup.Players[0].Side), plan => Assert.NotEqual(0, plan.Coming));
    }

    [Fact]
    public void Wild_orders_draw_nothing()
    {
        Match match = Start();
        int cell = Home(match, 0);
        foreach (Command wild in (Command[])[
            new(0, OrderKind.Draw, -1, -1, [cell, cell + 40], Type: 9), new(0, OrderKind.Draw, -1, -1, [cell, int.MaxValue], Type: 0), new(0, OrderKind.Draw, -1, -1, [cell], Type: 0),
            new(0, OrderKind.Draw, -1, -1, [.. Enumerable.Repeat(cell, 4000)], Type: 1), new(0, OrderKind.Draw, -1, -1, [cell, cell + 1, cell + 2], Type: 2), new(7, OrderKind.Draw, -1, -1, [cell, cell + 40], Type: 0), new(0, OrderKind.Draw, -1, 77, [])]) match.Give(wild);
        Run(match, 1);
        Assert.Empty(match.Plans);
        for (int n = 0; n < 30; n++) match.Give(Match.Draw(0, PlanKind.Go, [cell, cell + 40 + n]));
        Run(match, 1);
        Assert.Equal(Match.MostPlans, match.Plans.Count);
    }

    [Fact]
    public void A_match_with_a_plan_can_be_saved_and_played_again()
    {
        Match match = Start(SeaSpeed.Normal);
        MatchState state = MatchState.Begin(match);
        Army(match, 1, 9, Home(match, 1) + 20 * match.World.Map.Width);
        Match other = MatchState.Load(state.Save()).Match;
        Command drawn = Match.Draw(0, PlanKind.Hold, Ring(match.World.Map, Place(match, 1, 350), 70)), arrow = Match.Draw(0, PlanKind.Go, OverFlat(match, 1));
        foreach (Match m in (Match[])[match, other]) { m.Give(drawn); m.Give(arrow); Run(m, 40); }
        Assert.Equal(match.Fingerprint(), other.Fingerprint());
        Match later = MatchState.Load(state.Save()).Match;
        Assert.Equal(2, later.Plans.Count);
        foreach (Match m in (Match[])[match, later]) Run(m, 60);
        Assert.Equal(match.Fingerprint(), later.Fingerprint());
    }

    [Fact]
    public void What_an_ally_cannot_do_keeps_him_from_nothing_else()
    {
        Match match = Start();
        Map map = match.World.Map;
        Army(match, 1, 9, Home(match, 1) + 20 * map.Width);
        // Tanks cannot stand anywhere near this ring.
        int sea = Enumerable.Range(0, map.High / 20 * (map.Wide / 20)).Select(n => (n / (map.Wide / 20) * 20 + 10) * map.Width + n % (map.Wide / 20) * 20 + 10)
            .First(c => map.Has(c) && Enumerable.Range(0, 25 * 25).All(n => c + (n % 25 - 12) * 5 + (n / 25 - 12) * 5 * map.Width is var at && (!map.InGrid(at) || !map.EverOpen(Mover.Land, at))));
        match.Give(Match.Draw(0, PlanKind.Hold, [sea, sea + 8, sea + 8 * map.Width]));
        Run(match, 2);
        match.Give(Match.Draw(0, PlanKind.Go, [Home(match, 1), Place(match, 1, 350)]));
        Run(match, 12);
        Assert.Contains(Seen(match, match.Setup.Players[0].Side), p => p.Kind == PlanKind.Go && p.Coming == 2);
    }

    [Fact]
    public void An_arrow_that_waits_can_be_taken_back_in_every_tick()
    {
        Match match = Start(SeaSpeed.Normal);
        Map map = match.World.Map;
        Run(match, 185);
        int home = Home(match, 0), over = match.Camps.Where(c => map.CrossesFlatsFrom(home, c)).OrderBy(c => map.Between(c, home)).First();
        for (int phase = 0; phase < 20; phase++)
        {
            match.Give(Match.Draw(0, PlanKind.Go, [home, over]));
            for (int t = 0; t < 3 + phase; t++) match.Step();
            WarPlan plan = match.Plans.Last();
            Assert.True(plan.Tidal);
            match.Give(Match.Wipe(0, plan.Number));
            for (int t = 0; t < 9; t++) match.Step();
            Assert.Empty(match.Plans);
        }
    }

    [Fact]
    public void A_line_longer_than_any_way_says_nothing()
    {
        Match match = Start();
        Map map = match.World.Map;
        int one = Home(match, 0), other = Home(match, 3);
        match.Give(Match.Draw(0, PlanKind.Go, [.. Enumerable.Range(0, Chalk.MostPoints).Select(n => n % 2 == 0 ? one : other)]));
        for (int n = 0; n < 60; n++) match.Give(Match.Draw(0, PlanKind.Hold, Ring(map, one, 60)));
        Run(match, 1);
        Assert.Equal(Match.MostPlans, match.Plans.Count);
        Assert.All(match.Plans, p => Assert.Equal(PlanKind.Hold, p.Kind));
    }
}
