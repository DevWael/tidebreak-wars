using TidebreakWars.Rules;
using TidebreakWars.Saves;
using Xunit;

namespace TidebreakWars.Rules.Tests;

/// <summary>Whole missions: each can be won and lost at every level, and saves and replays go through the same. A class for each campaign, so that they run side by side.</summary>
internal static class MissionPlays
{
    /// <summary>The missions of a campaign.</summary>
    public static TheoryData<string> Of(string campaign)
    {
        string[] all = [.. MissionPlan.All.Where(m => m.Campaign == campaign).Select(m => m.Id)];
        return all.Length > 0 ? [.. all] : throw new ArgumentException($"no campaign is called {campaign}");
    }

    private static Match Play(MissionPlan plan, BotLevel level, int skill, int minutes = 60, Action<Match>? each = null, int dice = 0)
    {
        MatchSetup setup = plan.Setup(level, plan.Players[0].Base && skill > 0 ? level : null);
        var match = new Match(setup with { Seed = setup.Seed + (ulong)dice });
        Go(match, new MissionPilot(match, skill), minutes * 60 * Tide.TicksPerSecond, each);
        return match;
    }

    internal static void Go(Match match, MissionPilot pilot, int until, Action<Match>? each = null)
    {
        while (match.Winner < 0 && match.World.Tick < until) { pilot.Think(); match.Step(); each?.Invoke(match); match.World.Events.Clear(); }
    }

    /// <summary>What is left of a mission that was played to its end: a save in the middle and who played it, and a fingerprint one minute and two minutes later.</summary>
    private sealed record Played(MatchSetup Setup, int Winner, int Tick, bool[] Done, byte[] Save, MissionPilot Pilot, ulong Saved, (int Tick, Command Command)[] Orders, int Until, ulong Print, ulong Later);

    /// <summary>The minute in which it is saved: in the middle, also of a short one.</summary>
    private static int Middle(MissionPlan plan) => plan.Minutes < 10 ? 4 : 9;

    // The one on Medium is played once, for three tests.
    private static readonly System.Collections.Concurrent.ConcurrentDictionary<string, Lazy<Played>> _medium = [];
    private static Played Medium(MissionPlan plan) => _medium.GetOrAdd(plan.Id, _ => new(() =>
    {
        // One match says little here too: This Seat Is Taken is won 12 to 14 times of 16 with other dice.
        Played played = MediumWith(plan, 0);
        for (ulong dice = 1; dice < 4 && played.Winner != 0; dice++) played = MediumWith(plan, dice);
        return played;
    })).Value;

    private static Played MediumWith(MissionPlan plan, ulong dice)
    {
        const int minute = 60 * Tide.TicksPerSecond;
        MatchSetup setup = plan.Setup(BotLevel.Medium, plan.Players[0].Base ? BotLevel.Medium : null);
        MatchState state = MatchState.Begin(new Match(setup with { Seed = setup.Seed + dice }));
        Match match = state.Match;
        var pilot = new MissionPilot(match, 100);
        // In the middle, with a goal that is reached, words that were said and units on their way.
        int middle = Middle(plan);
        Go(match, pilot, middle * minute);
        (byte[] save, MissionPilot then, ulong saved) = (state.Save(), pilot.For(match), match.Fingerprint());
        Go(match, pilot, (middle + 1) * minute);
        ((int, Command)[] orders, int until, ulong print) = ([.. match.Log], match.World.Tick, match.Fingerprint());
        Go(match, pilot, (middle + 2) * minute);
        ulong later = match.Fingerprint();
        Go(match, pilot, 60 * minute);
        return new Played(match.Setup, match.Winner, match.World.Tick, [.. match.Mission!.Done], save, then, saved, orders, until, print, later);
    }

    /// <summary>The way that is meant wins, on every level up to Hard at least, in the time that the page says.</summary>
    internal static void It_can_be_won(string id)
    {
        MissionPlan plan = MissionPlan.Find(id)!;
        Check(BotLevel.Easy, Play(plan, BotLevel.Easy, 100));
        Match hard = Play(plan, BotLevel.Hard, 100);
        for (int dice = 1; dice < 4 && hard.Winner != 0; dice++) hard = Play(plan, BotLevel.Hard, 100, dice: dice); // see below
        Check(BotLevel.Hard, hard);
        Wins(BotLevel.Medium, Medium(plan).Winner, Medium(plan).Tick, Medium(plan).Done);
        // On Hard and Admiral one lost truck decides, and one step to the side changes who is lost: the same pilot wins two of three when only the
        // dice are others (measured in docs/veteran.md). So one match says little. It can be won when one of four is; Cold Post, which has
        // the fewest units, needs two of six (it wins 15 of 30 on Admiral, 25 on Hard, 29 on Medium).
        bool cold = id == "nine3";
        int needed = cold ? 2 : 1, won = 0;
        List<string> all = [];
        foreach ((int skill, int dice) in (ReadOnlySpan<(int, int)>)(cold ? [(100, 0), (90, 0), (80, 0), (100, 1), (90, 1), (80, 1)] : [(100, 0), (100, 1), (100, 2), (100, 3)]))
        {
            if (won == needed) break;
            Match match = Play(plan, BotLevel.Admiral, skill, dice: dice);
            all.Add($"skill {skill}, dice {dice}: {match.Winner} after {match.World.Tick / (60 * Tide.TicksPerSecond)} minutes");
            if (match.Winner != 0) continue;
            won++;
            Check(BotLevel.Admiral, match);
        }
        Assert.True(won == needed, $"{plan.Title} on Admiral: {string.Join(", ", all)}");

        void Check(BotLevel level, Match match) => Wins(level, match.Winner, match.World.Tick, match.Mission!.Done);
        void Wins(BotLevel level, int winner, int tick, IReadOnlyList<bool> done)
        {
            int minutes = tick / (60 * Tide.TicksPerSecond);
            Assert.True(winner == 0, $"{plan.Title} on {level}: {winner} after {minutes} minutes");
            Assert.All(plan.Goals.Select((g, n) => (g, n)).Where(g => plan.Events.Any(e => e.Do.Any(d => d.Done == g.g.Id))), g => Assert.True(done[g.n], g.g.Text));
            Assert.InRange(minutes, id switch { "nine1" => 5, "ten1" => 7, "nine4" => 8, "ten5" => 9, "xi1" or "xi4" => 11, _ => id.StartsWith("xii") ? 10 : 12 }, 38); // Who waits less is through earlier: docs/mission-pace.md. The Toll on Easy and Relieved on Admiral take up to 36 with other dice, one time in four
        }
    }

    /// <summary>Who does nothing loses, and never waits for ever.</summary>
    internal static void It_can_be_lost(string id)
    {
        foreach (BotLevel level in (ReadOnlySpan<BotLevel>)[BotLevel.Easy, BotLevel.Admiral])
        {
            Match match = Play(MissionPlan.Find(id)!, level, 0, 75);
            Assert.True(match.Winner == 1, $"{id} on {level}: {match.Winner} after {match.World.Tick / 1200} minutes");
        }
    }

    internal static void A_saved_mission_goes_on_in_the_same_way(string id)
    {
        Played played = Medium(MissionPlan.Find(id)!);
        Match copy = MatchState.Load(played.Save).Match;
        Assert.Equal(played.Saved, copy.Fingerprint());
        Go(copy, played.Pilot.For(copy), (Middle(MissionPlan.Find(id)!) + 2) * 60 * Tide.TicksPerSecond);
        Assert.Equal(played.Later, copy.Fingerprint());
    }

    /// <summary>The orders of the mission are not in the log, because the mission gives them again.</summary>
    internal static void A_replay_shows_the_same(string id)
    {
        Played played = Medium(MissionPlan.Find(id)!);
        var replay = new Match(played.Setup, replay: true);
        int next = 0;
        while (replay.World.Tick < played.Until)
        {
            for (; next < played.Orders.Length && played.Orders[next].Tick == replay.World.Tick; next++) replay.Give(played.Orders[next].Command);
            replay.Step();
        }
        Assert.Equal(played.Print, replay.Fingerprint());
    }
}

public class StationNineMissionTests
{
    public static TheoryData<string> All => MissionPlays.Of("nine");
    [Theory, MemberData(nameof(All))] public void It_can_be_won(string id) => MissionPlays.It_can_be_won(id);
    [Theory, MemberData(nameof(All))] public void It_can_be_lost(string id) => MissionPlays.It_can_be_lost(id);
    [Theory, MemberData(nameof(All))] public void A_saved_mission_goes_on_in_the_same_way(string id) => MissionPlays.A_saved_mission_goes_on_in_the_same_way(id);
    [Theory, MemberData(nameof(All))] public void A_replay_shows_the_same(string id) => MissionPlays.A_replay_shows_the_same(id);
}

public class StationTenMissionTests
{
    public static TheoryData<string> All => MissionPlays.Of("ten");
    [Theory, MemberData(nameof(All))] public void It_can_be_won(string id) => MissionPlays.It_can_be_won(id);
    [Theory, MemberData(nameof(All))] public void It_can_be_lost(string id) => MissionPlays.It_can_be_lost(id);
    [Theory, MemberData(nameof(All))] public void A_saved_mission_goes_on_in_the_same_way(string id) => MissionPlays.A_saved_mission_goes_on_in_the_same_way(id);
    [Theory, MemberData(nameof(All))] public void A_replay_shows_the_same(string id) => MissionPlays.A_replay_shows_the_same(id);
}

public class StationElevenMissionTests
{
    public static TheoryData<string> All => MissionPlays.Of("xi");
    [Theory, MemberData(nameof(All))] public void It_can_be_won(string id) => MissionPlays.It_can_be_won(id);
    [Theory, MemberData(nameof(All))] public void It_can_be_lost(string id) => MissionPlays.It_can_be_lost(id);
    [Theory, MemberData(nameof(All))] public void A_saved_mission_goes_on_in_the_same_way(string id) => MissionPlays.A_saved_mission_goes_on_in_the_same_way(id);
    [Theory, MemberData(nameof(All))] public void A_replay_shows_the_same(string id) => MissionPlays.A_replay_shows_the_same(id);
}

public class StationTwelveMissionTests
{
    public static TheoryData<string> All => MissionPlays.Of("xii");
    [Theory, MemberData(nameof(All))] public void It_can_be_won(string id) => MissionPlays.It_can_be_won(id);
    [Theory, MemberData(nameof(All))] public void It_can_be_lost(string id) => MissionPlays.It_can_be_lost(id);
    [Theory, MemberData(nameof(All))] public void A_saved_mission_goes_on_in_the_same_way(string id) => MissionPlays.A_saved_mission_goes_on_in_the_same_way(id);
    [Theory, MemberData(nameof(All))] public void A_replay_shows_the_same(string id) => MissionPlays.A_replay_shows_the_same(id);
}
