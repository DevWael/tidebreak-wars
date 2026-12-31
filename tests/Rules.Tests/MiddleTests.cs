using TidebreakWars.Rules;
using TidebreakWars.Saves;
using Xunit;

namespace TidebreakWars.Rules.Tests;

/// <summary>A match that is decided ends soon: docs/middle-game.md.</summary>
public class MiddleTests
{
    /// <summary>A person against a computer whose army nobody has made yet. The computer has a power plant and barracks besides its main building.</summary>
    private static (Match Match, int Heart, int[] Others) Beaten(int tanks, bool person = false, List<MatchState>? states = null)
    {
        var match = new Match((MatchSetup.Bases(1, null, person ? null : BotLevel.Easy) with { MapKnown = true, StartMoney = 0 }).With("france", "china"), replay: states == null);
        states?.Add(MatchState.Begin(match));
        World world = match.World;
        world.KeepEvents = true;
        int home = world.Map.Home(1, Mover.Land), wide = world.Map.Width;
        foreach (Role role in (Role[])[Role.Power, Role.Barracks, Role.Power])
        {
            int type = match.Own(1, role), cell = Enumerable.Range(0, world.Map.Cells).Where(c => match.CheckPlace(1, type, c, false) == Site.Fine).MinBy(c => Math.Abs(c % wide - home % wide) + Math.Abs(c / wide - home / wide));
            world.Add(type, 1, cell);
        }
        for (int n = 0; n < tanks; n++) world.Add(match.Own(0, Role.Tank), 0, world.Map.Home(0, Mover.Land));
        Run(match, 6 * 60 * Tide.TicksPerSecond);
        int[] all = [.. Enumerable.Range(0, world.Count).Where(i => world.Alive[i] && world.Team[i] == 1 && world.TypeOf(i).IsBuilding)];
        return (match, all.Single(i => world.TypeOf(i).Role == Role.Command), [.. all.Where(i => world.TypeOf(i).Role != Role.Command)]);
    }

    private static void Run(Match match, int ticks) { for (int t = 0; t < ticks && match.Winner < 0; t++) { match.Step(); match.World.Events.Clear(); } }

    [Fact]
    public void The_heart_of_a_beaten_computer_takes_its_base_with_it_and_the_match_is_over()
    {
        (Match match, int heart, int[] rest) = Beaten(tanks: 12);
        match.World.Remove(heart, EventKind.Destroyed);
        var fell = new List<int>();
        for (int t = 0; t < 8 * Tide.TicksPerSecond && match.Winner < 0; t++)
        {
            match.Step();
            fell.AddRange(match.World.Events.Where(e => e.Kind == EventKind.Destroyed && rest.Contains(e.Unit)).Select(e => e.Unit));
            match.World.Events.Clear();
        }
        Assert.Equal(0, match.Winner);
        Assert.Equal(rest.Length, fell.Count);
        Assert.Equal(Role.Barracks, match.World.TypeOf(fell[^1]).Role); // with the last one that makes units the match is over, so it goes last
    }

    [Fact]
    public void Who_still_has_an_army_or_is_a_person_plays_on()
    {
        foreach ((int tanks, bool person) in ((int, bool)[])[(0, false), (12, true)])
        {
            (Match match, int heart, int[] rest) = Beaten(tanks, person);
            // Without tanks the other one has no more than a few vehicles, as the beaten one has.
            match.World.Remove(heart, EventKind.Destroyed);
            Run(match, 20 * Tide.TicksPerSecond);
            Assert.False(match.IsCollapsing(1));
            Assert.All(rest, i => Assert.True(match.World.Alive[i]));
            Assert.Equal(-1, match.Winner);
        }
    }

    [Fact]
    public void In_a_team_only_the_one_who_is_beaten_goes_and_his_friend_plays_on()
    {
        var match = new Match(MatchSetup.Teams(3, "Storm Coast", "2v2", BotLevel.Easy) with { MapKnown = true });
        World world = match.World;
        Run(match, 6 * 60 * Tide.TicksPerSecond);
        int beaten = Array.FindIndex(match.Setup.Players, p => p.Side == 1), friend = Array.FindLastIndex(match.Setup.Players, p => p.Side == 1);
        for (int n = 0; n < 30; n++) world.Add(match.Own(0, Role.Tank), 0, world.Map.Home(world.StartOf(0), Mover.Land));
        int friends = Buildings(friend);
        foreach (int i in Enumerable.Range(0, world.Count).Where(i => world.Alive[i] && world.Player[i] == beaten && world.TypeOf(i).Role is (Role.Command or Role.BaseVehicle)).ToArray()) world.Remove(i, EventKind.Destroyed);
        Run(match, 10 * Tide.TicksPerSecond);
        Assert.True(match.Players[beaten].Out);
        Assert.False(match.Players[friend].Out);
        Assert.Equal(0, Buildings(beaten));
        Assert.True(Buildings(friend) >= friends);
        Assert.Equal(-1, match.Winner);

        int Buildings(int player) => Enumerable.Range(0, world.Count).Count(i => world.Alive[i] && world.Player[i] == player && world.TypeOf(i) is { IsBuilding: true, IsOfPlace: false });
    }

    [Fact]
    public void A_main_building_that_engineers_take_leaves_the_rest_of_the_base_to_them()
    {
        (Match match, int heart, int[] rest) = Beaten(tanks: 12);
        World world = match.World;
        world.Health[heart] = world.TypeOf(heart).Health * 10; // a tenth
        for (int i = 0; i < world.Count; i++) if (world.Alive[i] && world.Team[i] == 1 && world.TypeOf(i).Damage > 0) world.Remove(i, EventKind.Sold); // nobody else has a part in this
        int crew = -1, bastion = world.Type[heart];
        for (int t = 0; t < 40 && world.Alive[heart] && world.Team[heart] == 1; t++)
        {
            if (crew < 0 || !world.Alive[crew]) crew = world.Add(match.Own(0, Role.Engineer), 0, world.CellOf(heart) - 12 * world.Map.Width);
            match.Give(new Command(0, OrderKind.Attack, -1, world.IdOf(heart), [world.IdOf(crew)]));
            Run(match, 5 * Tide.TicksPerSecond);
        }
        Assert.Contains(Enumerable.Range(0, world.Count), i => world.Alive[i] && world.Team[i] == 0 && world.Type[i] == bastion);
        Run(match, 10 * Tide.TicksPerSecond);
        Assert.False(match.IsCollapsing(1));
        Assert.Contains(rest, i => world.Alive[i] && world.Team[i] == 1);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Among_three_sides_only_those_at_his_base_have_beaten_him(bool there)
    {
        var match = new Match(MatchSetup.Teams(3, "Storm Coast", "1v1v1", BotLevel.Easy) with { MapKnown = true });
        World world = match.World;
        Run(match, 6 * 60 * Tide.TicksPerSecond);
        int[] hearts = [.. Enumerable.Range(0, world.Count).Where(i => world.Alive[i] && world.Player[i] == 1 && world.TypeOf(i).Role is (Role.Command or Role.BaseVehicle))];
        for (int n = 0; n < 40; n++) world.Add(match.Own(0, Role.Tank), 0, world.Map.Home(world.StartOf(there ? 1 : 0), Mover.Land));
        foreach (int i in hearts) world.Remove(i, EventKind.Destroyed);
        Run(match, Tide.TicksPerSecond + 5);
        Assert.Equal(there, match.IsCollapsing(1));
    }

    /// <summary>Two persons against two computers with the usual sea of the game: the setup goes to a file and back, and the tape plays to the same end.</summary>
    [Fact]
    public void A_match_with_a_friend_that_began_at_high_water_is_the_same_as_a_replay()
    {
        MatchSetup four = MatchSetup.Teams(7, "Storm Coast", "2v2", BotLevel.Hard);
        var match = new Match(four with { Sea = SeaSpeed.Slow, SeaFrom = 300, Landmarks = true, Boons = true, Giants = true, Wild = true, Players = [.. four.Players.Select((p, n) => n < 2 ? p with { Computer = null } : p)] });
        Assert.Equal(TidePhase.Flood, match.World.Map.Clock.Phase(0));
        for (int second = 0; second < 7 * 60; second++)
        {
            // Both persons send what they have to the middle now and then.
            if (second % 60 == 20) foreach (byte p in (byte[])[0, 1]) match.Give(new Command(p, OrderKind.AttackMove, match.World.Map.Cells / 2 + match.World.Map.Width / 2, -1, [.. Enumerable.Range(0, match.World.Count).Where(i => match.World.Alive[i] && match.World.Player[i] == p && !match.World.TypeOf(i).IsBuilding).Select(match.World.IdOf)]));
            Run(match, Tide.TicksPerSecond);
        }
        (SaveTrouble trouble, _, Tape? tape) = ReplayFile.Open(ReplayFile.Pack(ReplayHead.Of(match, 0, ReplayResult.Won) with { Match = "four", Played = new DateTime(2026, 12, 30), Build = ReplayFile.Build }, Tape.Of(match, new Chronicle())), ReplayFile.Build);
        Assert.Equal(SaveTrouble.None, trouble);
        Assert.Equal(300, tape!.Setup.SeaFrom);
        (MatchState state, Projector projector) = Projector.Begin(tape);
        while (state.Match.World.Tick < tape.Ticks) { projector.Step(state.Match); state.Match.World.Events.Clear(); }
        Assert.Equal(tape.Last, state.Match.Fingerprint());
    }

    [Fact]
    public void A_match_saved_in_the_middle_of_it_goes_on_as_the_other()
    {
        var states = new List<MatchState>();
        (Match match, int heart, _) = Beaten(tanks: 12, states: states);
        match.World.Remove(heart, EventKind.Destroyed);
        while (!match.IsCollapsing(1)) match.Step();
        Match loaded = MatchState.Load(states[0].Save()).Match;
        Run(match, 200); Run(loaded, 200);
        Assert.Equal(0, loaded.Winner);
        Assert.Equal(match.Fingerprint(), loaded.Fingerprint());
    }

    [Theory]
    [InlineData(25, 10, false, true)]
    [InlineData(24, 0, false, false)]   // too few to end anything
    [InlineData(50, 21, false, false)]
    [InlineData(50, 25, true, true)]    // who has begun does not turn round for a little less
    [InlineData(50, 26, true, false)]
    public void A_match_is_won_with_two_and_a_half_times_the_army(int own, int theirs, bool already, bool won) => Assert.Equal(won, Builder.IsWon(own, theirs, already));
}
