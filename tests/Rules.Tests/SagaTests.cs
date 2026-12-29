using TidebreakWars.Film;
using TidebreakWars.Rules;
using Xunit;

namespace TidebreakWars.Rules.Tests;

/// <summary>The living map of a match: what it notes, when it turned, and which moment is seen when.</summary>
public sealed class SagaTests
{
    private const int Second = Tide.TicksPerSecond;

    private static (Saga Saga, Match Match) Play(MatchSetup setup, int most, int eyes = -1)
    {
        var match = new Match(setup);
        match.World.KeepEvents = true;
        var (story, chart) = (new Story(), new Chart(eyes));
        while (match.Winner < 0 && match.World.Tick < most) { match.World.Events.Clear(); match.Step(); story.Note(match); chart.Note(match); }
        return (Saga.Of(chart, story, [.. setup.Players.Select(p => p.Side)], match.Winner, 0, match.World.Map), match);
    }

    // Two equal sides, and then one loses much at a chosen second and more and more afterwards.
    private static long[][] Worth(int seconds, int falls) => [.. Enumerable.Range(0, seconds).Select(n => new long[] { 10_000 + n * 20, n < falls ? 10_000 + n * 20 : Math.Max(500, 7000 + falls * 20 - (n - falls) * 20) })];

    [Fact]
    public void It_turned_where_much_was_lost_while_it_was_open_and_not_where_the_last_base_burned()
    {
        long[][] worth = Worth(900, 400);
        for (int n = 850; n < 900; n++) worth[n][1] = 100;
        Chart.Fight Fight(int second, int x, long lost) => new(second * Second, x, x, [500, lost]) { Until = (second + 10) * Second };
        Tipping.Point point = Tipping.Find(worth, [Fight(100, 1, 800), Fight(398, 2, 3000), Fight(845, 3, 9000)], [], 0)!.Value;
        Assert.InRange(point.Tick / Second, 390, 415);
        Assert.Equal((2, 0), (point.X, point.Side));
        Assert.Null(Tipping.Find(worth, [], [], -1));
    }

    [Fact]
    public void Who_fell_before_the_end_sees_when()
    {
        var match = new Match(MatchSetup.Teams(5, "Storm Coast", "1v1v1", BotLevel.Easy));
        match.World.KeepEvents = true;
        var (story, chart) = (new Story(), new Chart());
        var remove = typeof(World).GetMethod("Remove", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)!;
        while (match.Winner < 0 && match.World.Tick < 60 * Second)
        {
            match.World.Events.Clear();
            if (match.World.Tick == 20 * Second) for (int i = 0; i < match.World.Count; i++) if (match.World.Alive[i] && match.World.Team[i] == 0) remove.Invoke(match.World, [i, EventKind.Destroyed, -1]);
            match.Step(); story.Note(match); chart.Note(match);
        }
        Saga Of(int own) => Saga.Of(chart, story, [0, 1, 2], match.Winner, own, match.World.Map);
        Turn sign = Assert.Single(Of(0).Signs, t => t.Kind == TurnKind.Out);
        Assert.Equal(0, sign.Side);
        Assert.InRange(sign.Tick, 20 * Second, 25 * Second);
        Assert.Single(Of(1).Signs, t => t.Kind == TurnKind.Out);
    }

    [Fact]
    public void One_side_does_not_learn_from_where_an_unseen_enemy_came()
    {
        var match = new Match(MatchSetup.Teams(3, "Wadden Sea", "1v1", BotLevel.Hard));
        match.World.KeepEvents = true;
        var (one, all) = (new Chart(0), new Chart());
        var seen = new HashSet<(int, int, int)>();
        while (match.Winner < 0 && match.World.Tick < 420 * Second)
        {
            match.World.Events.Clear();
            match.Step();
            World world = match.World;
            for (int i = 0; i < world.Count; i++) if (world.Alive[i] && (world.Team[i] == 0 || world.Views[0].CanSee(i))) seen.Add((world.IdOf(i), world.X[i], world.Y[i]));
            one.Note(match); all.Note(match);
        }
        var list = typeof(Chart).GetField("_shooters", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)!;
        (int Tick, int Id, int Side, int X, int Y, int FromX, int FromY, int Worth)[] Of(Chart chart) => [.. (List<(int, int, int, int, int, int, int, int)>)list.GetValue(chart)!];
        bool Known((int Tick, int Id, int Side, int X, int Y, int FromX, int FromY, int Worth) s) => (s.FromX, s.FromY) == (s.X, s.Y) || seen.Contains((s.Id, s.FromX, s.FromY));
        Assert.Contains(Of(one), s => s.Side == 1);
        Assert.All(Of(one), s => Assert.True(Known(s)));
        Assert.Contains(Of(all), s => !Known(s));
    }

    [Fact]
    public void What_vanishes_with_a_side_did_not_fall_in_battle()
    {
        var match = new Match(MatchSetup.Teams(5, "Storm Coast", "1v1v1", BotLevel.Easy));
        match.World.KeepEvents = true;
        var chart = new Chart();
        while (match.World.Tick < 30 * Second)
        {
            match.World.Events.Clear();
            // Only its buildings fall, and its vehicles vanish.
            if (match.World.Tick == 20 * Second) for (int i = 0; i < match.World.Count; i++) if (match.World.Alive[i] && match.World.Team[i] == 0 && match.World.Kind[i] == Mover.Fixed) typeof(World).GetMethod("Remove", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)!.Invoke(match.World, [i, EventKind.Destroyed, 0]);
            match.Step(); chart.Note(match);
        }
        Assert.True(match.IsOut(0));
        Assert.DoesNotContain(chart.Losses, l => l.Side == 0 && !l.Building);
        Assert.All(chart.Houses.Where(h => h.Side == 0), h => Assert.NotEqual(int.MaxValue, h.Until));
    }

    [Fact]
    public void A_big_weapon_that_did_it_is_the_turning_point()
    {
        Tipping.Point point = Tipping.Find(Worth(900, 400), [], [new Chart.Blow(380 * Second, 400 * Second, 0, 0, 0, 7, 8)], 0)!.Value;
        Assert.Equal((400 * Second, TurnKind.Strike, 7, 8), (point.Tick, point.Kind, point.X, point.Y));
    }

    [Fact]
    public void A_race_turned_with_the_vent_after_which_the_lead_grew()
    {
        long[][] points = [.. Enumerable.Range(0, 600).Select(n => new long[] { n * 20 + Math.Max(0, n - 300) * 20, n * 20 })];
        Tipping.Point point = Tipping.InRace(points, [(20 * Second, 0, 0), (100 * Second, 1, 1), (300 * Second, 2, 0), (580 * Second, 3, 0)], v => (v, v), 0)!.Value;
        Assert.Equal((300 * Second, 2, TurnKind.Vent), (point.Tick, point.X, point.Kind));
    }

    [Fact]
    public void Every_match_takes_twenty_seconds_and_the_time_goes_slower_where_it_turned()
    {
        foreach (int ticks in (int[])[300, 12_000, 72_000])
        {
            int turned = ticks / 2;
            var clock = new StoryClock(ticks, [new Chart.Loss(ticks / 4, 0, 0, 900, 0, 0, false, false)], new Tipping.Point(turned, turned, turned, 0, 0, 0, TurnKind.Battle));
            Assert.Equal((0, ticks), (clock.TickAt(0), clock.TickAt(StoryClock.Lasts)));
            double last = 0;
            for (double at = 0.1; at < StoryClock.Lasts; at += 0.1) { double tick = clock.TickAt(at); Assert.True(tick >= last && Math.Abs(clock.SecondsAt(tick) - at) < 0.02); last = tick; }
            if (ticks > 300) Assert.True(clock.SecondsAt(turned + ticks / 100) - clock.SecondsAt(turned) > 1.5 * (clock.SecondsAt(ticks * 0.9 + ticks / 100) - clock.SecondsAt(ticks * 0.9)));
        }
    }

    [Fact]
    public void Eight_sides_and_what_only_one_of_them_saw()
    {
        MatchSetup setup = MatchSetup.Teams(4, "Coral Isles", "1v1v1v1v1v1v1v1", BotLevel.Medium);
        (Saga all, Match match) = Play(setup, 5 * 60 * Second);
        (Saga own, _) = Play(setup, 5 * 60 * Second, 0);
        Assert.Equal(8, all.Houses.Select(h => h.Side).Distinct().Count());
        Assert.Equal(match.World.Sides, all.Strength[0].Length);
        // An enemy that he has not seen is not on his map, not as an army, a building or a strength.
        Assert.True(own.Houses.Count(h => h.Side != 0) < all.Houses.Count(h => h.Side != 0));
        Assert.Equal(all.Houses.Count(h => h.Side == 0), own.Houses.Count(h => h.Side == 0));
        Assert.Equal(0, own.Strength[30].Skip(1).Sum());
        Assert.Null(own.Turned);
        Assert.Empty(own.Signs);
        Assert.All(own.Chart.Money, m => Assert.All(m.Skip(1), money => Assert.Equal(-1, money)));
    }

    [Fact]
    public void A_whole_match_has_its_fights_attacks_and_its_end()
    {
        // Some matches of two equal computers are still open after 40 minutes. This is about one that has ended, whichever it is.
        (Saga saga, Match match) = Enumerable.Range(4, 6).Select(seed => Play(MatchSetup.Teams((ulong)seed, "Wadden Sea", "1v1", BotLevel.Hard, mode: MatchMode.Bases), 40 * 60 * Second)).First(played => played.Match.Winner >= 0);
        Assert.True(match.Winner >= 0 && saga.Turned is { } turned && turned.Side == match.Winner);
        Assert.NotEmpty(saga.Pushes);
        Assert.All(saga.Pushes, p => Assert.True(p.From <= p.Until && p.Worth > 0));
        Assert.InRange(saga.Signs.Length, 1, 4);
        Assert.Equal(TurnKind.End, saga.Signs[^1].Kind);
        Assert.InRange(saga.Lessons.Length, 0, Lesson.Most);
        Assert.Equal(saga.Losses.Length, saga.Losses.Count(l => l.Tick <= match.World.Tick));
    }
}
