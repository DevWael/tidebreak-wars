using TidebreakWars.NewCoast;
using TidebreakWars.Rules;
using TidebreakWars.Saves;
using Xunit;

namespace TidebreakWars.Rules.Tests;

/// <summary>The walking island: docs/walking-island.md.</summary>
public class IsleTests
{
    private const int Second = Tide.TicksPerSecond;
    private static Match Begin(BotLevel level = BotLevel.Medium, int people = 1, BotLevel? who = null, ulong seed = 5) =>
        new(MatchSetup.AgainstIsle(seed, SkerryBay.Title, level, [.. Enumerable.Repeat(who, people)]));

    private static void Until(Match match, Func<bool> done, int seconds)
    {
        for (int t = 0; t < seconds * Second && !done() && match.Winner < 0; t++) match.Step();
        Assert.True(done(), $"not within {seconds} s; winner {match.Winner}, act {match.Isle!.Act}, {match.Isle.Gone} gone, it {match.Isle!.State} since {(match.World.Tick - match.Isle.Since) / Second} s at {match.Isle.X / 1000}, {match.Isle.Y / 1000}");
    }
    private static int[] Parts(Match match) => [.. match.Isle!.Parts.Select(match.World.SlotOf)];

    [Fact]
    public void It_lives_by_the_sea()
    {
        Match match = Begin(who: BotLevel.Hard);
        Isle isle = match.Isle!;
        (int x, int y) = (isle.X, isle.Y);
        Until(match, () => isle.State == IsleState.Rises, 160);
        Assert.Equal((x, y), (isle.X, isle.Y));     // until then it is an island
        Until(match, () => isle.State == IsleState.Sits, 480);
        Assert.Equal(TidePhase.Ebb, match.World.Map.Clock.Phase(match.World.Tick));
        Assert.True(isle.Walled);
        // One can drive up on it from the mud: every ramp leads to the deck.
        Map map = match.World.Map;
        (int dx, int dy) = isle.Place(0, 28_000);
        int deck = map.CellAt(dx, dy);
        foreach ((int side, int ahead) in new[] { (IslePlan.RampSide, IslePlan.RampEnd + 6000), (-IslePlan.RampSide, IslePlan.RampEnd + 6000), (IslePlan.SideRampEnd + 6000, IslePlan.SideRampAhead), (-IslePlan.SideRampEnd - 6000, IslePlan.SideRampAhead) })
        {
            (int fx, int fy) = isle.Place(side, ahead);
            Assert.True(CanWalk(map, map.CellAt(fx, fy), deck, isle), $"no way up from {side}, {ahead}");
        }
        Assert.Equal(IslePlan.Deck, map.OnIsle!.HeightAt(dx, dy));
        Until(match, () => isle.State == IsleState.Walks, 260);
        Assert.False(isle.Walled);
        Assert.Null(map.OnIsle);
    }

    // Over open cells, and no farther from the island than its ramps reach.
    private static bool CanWalk(Map map, int from, int to, Isle isle)
    {
        var seen = new HashSet<int> { from };
        var next = new Queue<int>([from]);
        while (next.TryDequeue(out int cell))
        {
            if (cell == to) return true;
            foreach (int near in new[] { cell - 1, cell + 1, cell - map.Width, cell + map.Width })
                if (!map.IsBlocked(near) && Math.Abs(map.CentreX(near) - isle.X) < 175_000 && Math.Abs(map.CentreY(near) - isle.Y) < 175_000 && seen.Add(near)) next.Enqueue(near);
        }
        return false;
    }

    [Fact]
    public void The_ground_is_as_it_was_when_it_goes_on()
    {
        Match match = Begin(who: BotLevel.Hard);
        Map map = match.World.Map;
        bool[] before = [.. Enumerable.Range(0, map.Cells).Select(map.IsBlocked)];
        Until(match, () => match.Isle!.Walled, 560);
        int[] walls = [.. match.Isle!.Walls];
        Assert.All(walls, c => Assert.True(map.IsBlocked(c) && !before[c]));
        Until(match, () => match.Isle!.State == IsleState.Walks, 260);
        Assert.All(walls, c => Assert.False(map.IsBlocked(c)));
    }

    [Fact]
    public void Walls_below_it_and_on_it_are_gone()
    {
        Match match = Begin(people: 2, who: BotLevel.Hard);
        Isle isle = match.Isle!;
        World world = match.World;
        Map map = world.Map;
        int Standing() => world.Walls.Count(w => !w.Gone && isle.Local(world.MiddleOf(w).X, world.MiddleOf(w).Y) is var (s, a) && IslePlan.HeightAt(s, a) >= 0);
        void Lay()
        {
            // A line across its whole middle, and one more that ends beside it.
            for (int side = -160_000; side <= 160_000; side += 8000)
                if (isle.Place(side, 20_000) is var (x, y) && map.CellAt(x, y) is var cell && map.WallGround(cell) == Site.Fine && map.WallAt(cell) < 0) world.RaiseWall(cell, 0, 1, false, 0);
        }
        Until(match, () => isle.State == IsleState.Kneels, 560);
        Lay();
        Assert.True(Standing() > 10, $"{Standing()} pieces");
        Until(match, () => isle.Walled, 60);
        Assert.Equal(0, Standing());
        Assert.Contains(world.Walls, w => !w.Gone);  // what stands beside it stays
        Lay();                                      // on its deck
        Assert.True(Standing() > 3, $"{Standing()} pieces on it");
        Until(match, () => !isle.Walled, 260);
        Assert.Equal(0, Standing());
    }

    [Fact]
    public void Everybody_sees_where_it_will_hit_before_it_does()
    {
        Match match = Begin(who: BotLevel.Hard);
        var shown = new Dictionary<(int, int, int), int>();
        int hits = 0;
        match.World.KeepEvents = true;
        for (int t = 0; t < 900 * Second && hits < 25 && match.Winner < 0; t++)
        {
            match.World.Events.Clear();
            match.Step();
            foreach (IsleMark mark in match.Isle!.Marks) shown.TryAdd((mark.X, mark.Y, mark.Part), match.World.Tick);
            foreach (Event e in match.World.Events.Where(e => e.Kind == EventKind.IsleHits)) { hits++; Assert.True(match.World.Tick - shown[(e.X, e.Y, e.Unit)] >= 4 * Second - 1); }
        }
        Assert.True(hits > 5, $"{hits} hits");
    }

    [Fact]
    public void Who_has_nothing_to_do_leaves_a_red_ring()
    {
        Match match = Begin();
        Until(match, () => match.Isle!.State == IsleState.Walks, 200);
        World world = match.World;
        int home = world.Map.Front(world.StartOf(0)), tank = world.Add(world.Types.Find("halberd"), 0, home);
        match.Isle!.Marks.Add(new IsleMark(world.X[tank], world.Y[tank], world.X[tank], world.Y[tank], 15_000, world.Tick, world.Tick + 4 * Second, 0));
        IsleMark mark = match.Isle.Marks[^1];
        for (int t = 0; t < 4 * Second - 2; t++) match.Step();
        Assert.True(Match.FromMark(mark, world.X[tank], world.Y[tank]) > 0);
    }

    [Fact]
    public void Its_acts_follow_what_it_has_lost()
    {
        Match match = Begin();
        Isle isle = match.Isle!;
        Until(match, () => isle.State == IsleState.Walks, 200);
        int[] parts = Parts(match);
        Assert.True(match.World.IsShut(parts[IslePlan.Heart]));     // the heart lies behind the rock
        for (int n = 0; n < IslePlan.Breaks; n++) match.LosePart(n);
        match.Step();
        Assert.Equal(2, isle.Act);
        Assert.True(isle.BrokeAt > 0);
        for (int n = IslePlan.Breaks; n < IslePlan.Opens; n++) match.LosePart(n);
        match.Step();
        Assert.Equal(3, isle.Act);
        Assert.False(match.World.IsShut(parts[IslePlan.Heart]));
        match.LosePart(IslePlan.Heart);
        match.Step();
        Assert.True(isle.FellAt > 0);
        Assert.Equal(-1, match.Winner);                             // everybody sees it fall first
        for (int t = 0; t < IslePlan.FallsFor + 2; t++) match.Step();
        Assert.Equal(0, match.Winner);
    }

    [Fact]
    public void It_wins_when_nobody_has_a_base_any_more()
    {
        Match match = Begin(BotLevel.Easy);
        for (int t = 0; t < 45 * 60 * Second && match.Winner < 0; t++) match.Step();
        Assert.Equal(1, match.Winner);
        Assert.InRange(match.World.Tick / Second / 60, 8, 32);     // who does nothing sees it come for a while
    }

    [Theory, InlineData(1), InlineData(2), InlineData(3), InlineData(4)]
    public void Friends_have_places_beside_each_other_and_it_is_made_for_so_many(int people)
    {
        Match match = Begin(people: people);
        Assert.Equal(people, match.Isle!.Defenders);
        Assert.Equal(people + 1, match.Setup.Players.Length);
        int[] seats = MatchSetup.IsleSeats(people);
        Assert.Equal(seats.Length, seats.Distinct().Count());
        for (int p = 0; p < people; p++) Assert.Equal(0, match.World.SideOf(p));
        Assert.Equal(1, match.World.SideOf(people));
    }

    [Theory, InlineData(100), InlineData(170), InlineData(400), InlineData(500), InlineData(530), InlineData(700)]
    public void A_saved_match_goes_on_the_same(int seconds)
    {
        (Match one, MatchState state) = StateTests.Play(MatchSetup.AgainstIsle(5, SkerryBay.Title, BotLevel.Medium, BotLevel.Medium, BotLevel.Medium), seconds * Second);
        if (seconds == 700) { for (int n = 0; n < 6; n++) one.LosePart(n); one.Step(); }
        Match two = MatchState.Load(state.Save()).Match;
        StateTests.Same(one, two, "at once");
        for (int t = 0; t < 45 * Second; t++) { one.Step(); two.Step(); }
        StateTests.Same(one, two, "after 45 seconds");
        Assert.Equal(one.World.Map.OnIsle, two.World.Map.OnIsle);
    }

    [Fact]
    public void The_same_match_is_the_same_everywhere()
    {
        Match one = Begin(who: BotLevel.Hard, people: 3, seed: 9), two = Begin(who: BotLevel.Hard, people: 3, seed: 9);
        for (int t = 0; t < 600 * Second; t++) { one.Step(); two.Step(); }
        Assert.Equal(one.Fingerprint(), two.Fingerprint());
    }

    /// <summary>Who went up on it and opened its heart shall not be punished for it: he has a moment for the heart, and then his units get off by themselves.</summary>
    [Fact]
    public void Who_stands_on_it_when_its_heart_opens_gets_off_in_time()
    {
        Match match = Begin(BotLevel.Easy);
        Until(match, () => match.Isle!.State == IsleState.Sits, 700);
        Isle isle = match.Isle!;
        int tank = match.World.Types.Find("halberd");
        int[] up = [.. new[] { 45_000, -45_000, 0 }.Select(side => { (int x, int y) = isle.Place(side, 30_000); return match.World.IdOf(match.World.Add(tank, 0, match.World.Map.CellAt(x, y))); })];
        match.Give(new Command(0, OrderKind.SetStance, (int)Stance.HoldFire, -1, up)); // or three tanks win the match in this moment
        for (int n = 0; n < IslePlan.Opens; n++) match.LosePart(n);
        int opened = match.World.Tick;
        Until(match, () => isle.State == IsleState.Walks, 90);
        Assert.InRange((match.World.Tick - opened) / Second, 30, 50);
        Assert.All(up, id => Assert.True(match.World.SlotOf(id) >= 0));
    }

    [Fact]
    public void A_friend_can_give_money_and_units()
    {
        Match match = new(MatchSetup.AgainstIsle(3, SkerryBay.Title, BotLevel.Easy, null, null));
        for (int t = 0; t < 40; t++) match.Step();
        int his = match.Players[1].Money, unit = Enumerable.Range(0, match.World.Count).First(i => match.World.Alive[i] && match.World.Player[i] == 0 && match.CanBeGiven(i));
        match.Give(new Command(0, OrderKind.GiveMoney, 500, -1, [], Type: 1));
        match.Give(new Command(0, OrderKind.GiveUnits, -1, -1, [match.World.IdOf(unit)], Type: 1));
        for (int t = 0; t < 3; t++) match.Step();
        Assert.InRange(match.Players[1].Money, his + 500, his + 600);
        Assert.Equal(1, match.World.Player[unit]);
    }

    /// <summary>Whoever of its crews somebody has taken over is his: he does not vanish because he stands still.</summary>
    [Fact]
    public void Who_was_taken_over_from_it_stays()
    {
        Match match = Begin();
        World world = match.World;
        Until(match, () => match.Isle!.State == IsleState.Walks, 200);
        int home = world.Map.Front(world.StartOf(0)), i = world.Add(world.Types.Find("halberd"), 1, home), id = world.IdOf(i);
        match.IsleCrews.Add(new IsleRaider(id, -1, world.X[i], world.Y[i], world.Tick));
        world.Join(i, 0);
        match.Give(new Command(0, OrderKind.SetStance, (int)Stance.HoldFire, -1, [id]));
        for (int t = 0; t < 70 * Second; t++) { match.Isle.Marks.Clear(); match.Step(); }
        Assert.True(world.SlotOf(id) >= 0, "he is gone");
    }

    [Fact]
    public void Who_loses_his_last_base_among_friends_gets_back_what_he_had_paid_and_all_hear_of_it()
    {
        Match match = new(MatchSetup.AgainstIsle(3, SkerryBay.Title, BotLevel.Easy, null, null));
        World world = match.World;
        for (int t = 0; t < 40; t++) match.Step();
        int plant = Enumerable.Range(0, world.Types.Count).First(t => world.Types[t] is { Role: Role.Power } && match.WhyNot(0, t) == Lack.None);
        match.Give(new Command(0, OrderKind.Build, -1, -1, [match.MakerFor(0, plant)], Type: plant));
        for (int t = 0; t < 100; t++) match.Step();
        int paid = match.Players[0].Queue.Sum(j => j.Paid), money = match.Players[0].Money;
        Assert.True(paid > 0);
        world.KeepEvents = true;
        world.Events.Clear();
        for (int i = 0; i < world.Count; i++) if (world.Alive[i] && world.Player[i] == 0 && world.TypeOf(i).KeepsAlive) world.Remove(i, EventKind.Destroyed);
        match.Step();
        Assert.Empty(match.Players[0].Queue);
        Assert.InRange(match.Players[0].Money, money + paid, money + paid + 100);
        Assert.Contains(world.Events, e => e is { Kind: EventKind.PlayerDown, Unit: 0 });
        Assert.True(match.Winner < 0 && !match.Players[0].Out);
        int vehicle = world.Add(match.Own(1, Role.BaseVehicle), 1, world.Map.Front(world.StartOf(1)));
        match.Give(new Command(1, OrderKind.GiveUnits, -1, -1, [world.IdOf(vehicle)], Type: 0));
        for (int t = 0; t < 2; t++) match.Step();
        Assert.Contains(world.Events, e => e is { Kind: EventKind.PlayerUp, Unit: 0 });
    }
}
