using TidebreakWars.Rules;
using TidebreakWars.Saves;
using Xunit;

namespace TidebreakWars.Rules.Tests;

/// <summary>Allies who help each other: who can be asked, when a computer comes, and what marks a player sees.</summary>
public class AllyTests
{
    /// <summary>The first player is a person, everybody else a computer that is left without its first money, so that only the armies of the test are there.</summary>
    private static Match Start(string teams = "2v2", BotLevel level = BotLevel.Hard, string map = "Great Delta", SeaSpeed sea = SeaSpeed.LowWater) =>
        new(MatchSetup.Teams(4, map, teams, level, person: true) with { StartMoney = 0, Sea = sea, MapKnown = true });

    private static void Run(Match match, int seconds) { for (int t = 0; t < seconds * 20 && match.Winner < 0; t++) match.Step(); }

    private static List<AllyMark> Marks(Match match, int viewer = 0)
    {
        var marks = new List<AllyMark>();
        match.ReadMarks(viewer, marks);
        return marks;
    }

    private static int[] Army(Match match, int player, int count, int cell, Role role = Role.Tank)
    {
        int type = match.Own(player, role);
        int[] cells = [.. Around(match.World.Map, cell, 5).Where(c => match.World.Map.CanPark(Mover.Land, c)).Take(count)];
        return [.. cells.Select(c => match.World.Add(type, (byte)player, c))];
    }

    private static IEnumerable<int> Around(Map map, int cell, int step)
    {
        for (int ring = 0; ring < 14; ring++)
            for (int y = -ring; y <= ring; y++)
                for (int x = -ring; x <= ring; x++)
                    if (Math.Max(Math.Abs(x), Math.Abs(y)) == ring && map.Has(cell + x * step + y * step * map.Width)) yield return cell + x * step + y * step * map.Width;
    }

    private static int Home(Match match, int player) => match.World.Map.Home(match.World.StartOf(player), Mover.Land);

    /// <summary>A dry place that tanks of a player reach, about so far from his base and further from every enemy.</summary>
    private static int Place(Match match, int player, int metres)
    {
        Map map = match.World.Map;
        int home = Home(match, player);
        long far = metres * 1000L;
        return match.Camps.Where(c => map.Region(Mover.Land, c) == map.Region(Mover.Land, map.Front(match.World.StartOf(player))) && Enumerable.Range(0, match.Players.Length).All(p => match.World.SideOf(p) == match.World.SideOf(player) || map.Between(c, Home(match, p)) > 350_000L * 350_000))
            .MinBy(c => Math.Abs(map.Between(c, home) - far * far));
    }

    private static void Ask(Match match, int cell, int target = -1, int ally = -1, byte player = 0) => match.Give(new Command(player, OrderKind.AskAllies, cell, target, [], Type: ally));

    [Fact]
    public void An_ally_who_is_asked_goes_there_and_shows_it()
    {
        Match match = Start();
        Army(match, 1, 9, Home(match, 1) + 20 * match.World.Map.Width);
        int place = Place(match, 1, 350);
        Ask(match, place);
        Run(match, 8);
        AllyMark mark = Assert.Single(Marks(match));
        Assert.Equal((1, MarkKind.Coming, place), (mark.Player, mark.Kind, mark.Cell));
        for (int n = 0; n < 60 && Marks(match) is [{ Kind: MarkKind.Coming }]; n++) Run(match, 5);
        Assert.Equal(MarkKind.There, Assert.Single(Marks(match)).Kind);
        Run(match, 20); // the others arrive
        int there = Enumerable.Range(0, match.World.Count).Count(i => match.World.Alive[i] && match.World.Player[i] == 1 && match.World.TypeOf(i).Role == Role.Tank && match.World.Map.Between(match.World.CellOf(i), place) < 80_000L * 80_000);
        Assert.True(there >= 4, $"only {there} are there");
        Assert.Empty(Marks(match, 2)); // enemies see nothing of it
    }

    [Fact]
    public void Who_is_out_for_a_friend_turns_round_when_the_base_of_that_friend_may_fall()
    {
        Match match = Start();
        Army(match, 1, 24, Place(match, 0, 400)); // so far from each other neighbours are
        Ask(match, Place(match, 1, 350));
        Run(match, 8);
        Assert.Equal(CallKind.Hold, match.BuilderOf(1)!.Helping?.Kind);
        int[] foes = Army(match, 2, 7, Home(match, 0) + 40 * match.World.Map.Width);
        for (int n = 0; n < 10 && match.BuilderOf(1)!.Helping?.Kind != CallKind.Defend; n++) Run(match, 2);
        Assert.True(match.IsInAlarm(0));
        Assert.Equal((CallKind.Defend, (byte)0), (match.BuilderOf(1)!.Helping!.Value.Kind, match.BuilderOf(1)!.Helping!.Value.From));
        // When they are gone he does what he was asked for before.
        foreach (int i in foes) if (match.World.Alive[i]) match.World.Harm(i, int.MaxValue, 0);
        for (int n = 0; n < 20 && match.BuilderOf(1)!.Helping?.Kind != CallKind.Hold; n++) Run(match, 2);
        Assert.Equal(CallKind.Hold, match.BuilderOf(1)!.Helping?.Kind);
    }

    [Fact]
    public void The_same_again_takes_it_back()
    {
        Match match = Start();
        Army(match, 1, 9, Home(match, 1) + 20 * match.World.Map.Width);
        int place = Place(match, 1, 350);
        Ask(match, place);
        Run(match, 8);
        Assert.Single(Marks(match));
        Ask(match, place + 4);
        Run(match, 5);
        Assert.Empty(match.Calls);
        Assert.Empty(Marks(match));
        Assert.Null(match.BuilderOf(1)!.Helping);
    }

    [Fact]
    public void With_too_few_nobody_comes_and_there_is_no_mark()
    {
        Match match = Start();
        Army(match, 1, 1, Home(match, 1) + 20 * match.World.Map.Width);
        Ask(match, Place(match, 1, 350));
        for (int n = 0; n < 6; n++) { Run(match, 5); Assert.Empty(Marks(match)); }
    }

    [Fact]
    public void Nobody_drives_into_a_sea_that_is_there()
    {
        Match match = Start(sea: SeaSpeed.HighWater);
        Map map = match.World.Map;
        Army(match, 1, 9, Home(match, 1) + 20 * map.Width);
        int wet = Enumerable.Range(0, map.Cells).Where(c => c % 7 == 0 && map.Has(c) && map.IsClosed(Mover.Land, c, 0) && map.Region(Mover.Hover, c) == map.Region(Mover.Hover, Home(match, 1)) && map.Between(c, Home(match, 1)) > 300_000L * 300_000).MinBy(c => map.Between(c, Home(match, 1)));
        Ask(match, wet);
        for (int n = 0; n < 6; n++) { Run(match, 5); Assert.DoesNotContain(Marks(match), m => m.Kind == MarkKind.Coming); }
    }

    [Fact]
    public void Only_the_one_who_is_asked_comes()
    {
        Match match = Start("3v3");
        foreach (int p in new[] { 1, 2 }) Army(match, p, 9, Home(match, p) + 20 * match.World.Map.Width);
        Ask(match, Place(match, 2, 300), ally: 2);
        Run(match, 10);
        Assert.Equal(2, Assert.Single(Marks(match)).Player);
        Assert.Equal(2, Assert.Single(match.Calls).To);
    }

    [Fact]
    public void Enemies_and_persons_cannot_be_asked_by_a_person()
    {
        Match match = Start();
        Assert.True(match.HasHelpers(0));
        Assert.False(match.IsHelper(0, 0) || match.IsHelper(0, 2));
        Ask(match, Place(match, 1, 300), ally: 2);
        Ask(match, Place(match, 1, 300), ally: 77);
        Ask(match, int.MaxValue);
        Run(match, 1);
        Assert.Empty(match.Calls);
        var alone = new Match(MatchSetup.Teams(4, "Great Delta", "1v1", BotLevel.Easy, person: true));
        Assert.False(alone.HasHelpers(0));
    }

    [Fact]
    public void A_base_that_may_fall_asks_by_itself_and_a_person_sees_one_ring()
    {
        Match match = Start();
        int home = Home(match, 1);
        // Out in front of it, so that somebody has to come.
        int[] foes = Army(match, 2, 14, home + 30 * match.World.Map.Width);
        Run(match, 4);
        Assert.True(match.IsInAlarm(1));
        AllyMark ring = Assert.Single(Marks(match), m => m.Kind == MarkKind.Asks);
        Assert.Equal(1, ring.Player);
        foreach (int i in foes) if (match.World.Alive[i]) match.World.Harm(i, int.MaxValue, 0);
        Run(match, 3);
        Assert.False(match.IsInAlarm(1));
        Assert.Empty(Marks(match));
        // Again a moment later: the next ring has to wait.
        Army(match, 2, 14, home + 30 * match.World.Map.Width);
        Run(match, 4);
        Assert.Empty(Marks(match));
    }

    [Fact]
    public void Nobody_asks_in_a_match_without_allies()
    {
        var match = new Match(MatchSetup.Teams(4, Map.PracticeEight, "1v1v1", BotLevel.Hard));
        for (int n = 0; n < 60 && match.Winner < 0; n++) { Run(match, 10); Assert.Empty(match.Calls); }
        Assert.DoesNotContain(match.Log, order => order.Command.Kind == OrderKind.AskAllies);
    }

    [Fact]
    public void A_request_goes_on_after_loading()
    {
        MatchState state = MatchState.Begin(Start());
        Match match = state.Match;
        Army(match, 1, 9, Home(match, 1) + 20 * match.World.Map.Width);
        Ask(match, Place(match, 1, 350));
        Run(match, 10);
        Assert.Single(Marks(match));
        Match loaded = MatchState.Load(state.Save()).Match;
        Assert.Equal(Marks(match), Marks(loaded));
        for (int n = 0; n < 20; n++)
        {
            Run(match, 5);
            Run(loaded, 5);
            Assert.Equal(match.Fingerprint(), loaded.Fingerprint());
            Assert.Equal(Marks(match), Marks(loaded));
        }
    }
}
