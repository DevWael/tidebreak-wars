using TidebreakWars.Rules;
using TidebreakWars.Saves;
using Xunit;

namespace TidebreakWars.Rules.Tests;

/// <summary>A replay is the same match, also after a jump and when the match was saved and loaded on its way.</summary>
public sealed class WatchTests
{
    /// <summary>Every so many ticks a match gives its fingerprint, to compare a jump with it. At every tick that would take longer than the match.</summary>
    private const int Often = 50;
    private static int Round(int tick) => tick / Often * Often;
    /// <summary>For so many ticks a match goes on after a jump before it is compared again.</summary>
    private const int Further = 150;

    /// <param name="also">Ticks to which somebody jumps later and that are none of those above.</param>
    private static (Match Match, Chronicle Chronicle, Dictionary<int, ulong> Prints) Play(MatchSetup setup, int ticks, int savedAt = -1, params int[] also)
    {
        MatchState state = MatchState.Begin(new Match(setup));
        var chronicle = new Chronicle();
        var prints = new Dictionary<int, ulong> { [0] = state.Match.Fingerprint() };
        while (state.Match.World.Tick < ticks && state.Match.Winner < 0)
        {
            // As the game does it: the screen with its chronicle and the match are saved between two ticks, and both are read again.
            if (state.Match.World.Tick == savedAt) (state, chronicle, savedAt) = (MatchState.Load(state.Save()), Things.Read<Chronicle>(Things.Write(chronicle)), -1);
            Match match = state.Match;
            match.World.KeepEvents = true;
            chronicle.Print(match);
            match.World.Events.Clear();
            match.Step();
            chronicle.Note(match);
            if (match.World.Tick % Often == 0 || also.Contains(match.World.Tick) || also.Contains(match.World.Tick - Further)) prints[match.World.Tick] = match.Fingerprint();
        }
        return (state.Match, chronicle, prints);
    }

    /// <summary>The timeline plays the whole tape and compares its minutes and its end by itself. What a jump finds is compared with the real match.</summary>
    private static async Task Compare(Tape tape, Dictionary<int, ulong> prints, params int[] ticks)
    {
        using var timeline = new Timeline(tape);
        prints[tape.Ticks] = tape.Last;
        foreach (int tick in ticks)
        {
            (MatchState there, Projector projector) = await timeline.Reach(tick);
            Assert.Equal((tick, prints[tick]), (there.Match.World.Tick, there.Match.Fingerprint()));
            for (int n = 0; n < Further && there.Match.World.Tick < tape.Ticks; n++) projector.Step(there.Match);
            Assert.Equal(prints[there.Match.World.Tick], there.Match.Fingerprint());
        }
        await timeline.Reach(tape.Ticks);
        Assert.Null(timeline.Wrong);
        Assert.Equal(tape.Ticks, timeline.End);
    }

    [Fact]
    public async Task Powers_and_a_held_sea_are_the_same_in_a_replay_and_after_a_jump()
    {
        var match = new Match(MatchSetup.Teams(5, "Storm Coast", "1v1", BotLevel.Medium) with { Boons = true, StartMoney = 20000 });
        var chronicle = new Chronicle();
        match.World.KeepEvents = true;
        int held = -1;
        var prints = new Dictionary<int, ulong>();
        int[] after = [50, 300, 700];
        while (match.Winner < 0 && match.World.Tick < 25 * Chronicle.Minute && (held < 0 || match.World.Tick < held + 900))
        {
            chronicle.Print(match);
            // The computer plays for player 0, only the sea is held by the test, as soon as he can.
            if (match.OffersFor(0).Contains(BoonKind.Hold)) match.Give(new Command(0, OrderKind.ChooseBoon, -1, -1, [], Type: (int)BoonKind.Hold));
            if (held < 0 && match.WhyNotBoon(0, BoonKind.Hold) == BoonLack.None) { match.Give(new Command(0, OrderKind.UseBoon, 0, -1, [], Type: (int)BoonKind.Hold)); held = match.World.Tick; }
            match.World.Events.Clear();
            match.Step();
            chronicle.Note(match);
            if (match.World.Tick % Often == 0 || held > 0 && after.Any(a => match.World.Tick - held - a is 0 or Further)) prints[match.World.Tick] = match.Fingerprint();
        }
        Assert.True(held > 0, "nobody could hold the sea");
        Assert.True(match.World.Map.Clock.HeldUntil(match.World.Tick) > 0);
        await Compare(Things.Read<Tape>(Things.Write(Tape.Of(match, chronicle))), prints, held + after[1], held + after[2], Round(held - 100), held + after[0]);
    }

    public static TheoryData<string, SeaSpeed, bool, bool> Kinds => new()
    {
        { "1v1", SeaSpeed.Normal, true, false }, { "1v1", SeaSpeed.LowWater, false, true }, { "2v2", SeaSpeed.HighWater, true, true }, { "2v1v1", SeaSpeed.Slow, true, false }, { "1v7", SeaSpeed.VerySlow, true, true },
    };

    [Theory, MemberData(nameof(Kinds))]
    public async Task A_replay_is_the_same_match_at_every_moment(string teams, SeaSpeed sea, bool bases, bool saved)
    {
        MatchSetup setup = MatchSetup.Teams(5, "Storm Coast", teams, BotLevel.Hard, mode: bases ? MatchMode.Bases : MatchMode.Vents) with { Sea = sea, Landmarks = bases, StartMoney = 20000 };
        if (setup.Players.Length > MapFile.Plan(setup.Map).Starts.Length) setup = setup with { Map = "Great Delta" };
        const int long_ = 2 * Chronicle.Minute + 400;
        (Match match, Chronicle chronicle, Dictionary<int, ulong> prints) = Play(setup, long_, saved ? Chronicle.Minute : -1, 2 * Chronicle.Minute + 1);
        Tape tape = Things.Read<Tape>(Things.Write(Tape.Of(match, chronicle)));
        Assert.Equal(3, tape.Chronicle.Prints.Count);
        Assert.Equal(match.Log.Count, tape.Orders.Length);
        await Compare(tape, prints, 2000, 700, long_, 0, 2 * Chronicle.Minute + 1);
    }

    [Fact]
    public async Task The_same_weather_comes_in_a_replay_also_after_a_jump_into_the_middle_of_it()
    {
        MatchSetup setup = MatchSetup.Teams(5, "Salt Coast", "1v1", BotLevel.Hard) with { Weather = WeatherChoice.Often, StartMoney = 20000 };
        (Match match, Chronicle chronicle, Dictionary<int, ulong> prints) = Play(setup, 6 * Chronicle.Minute);
        Spell spell = match.World.Sky.Spells[0];
        Assert.InRange(spell.Until, 1000, match.World.Tick);
        Tape tape = Things.Read<Tape>(Things.Write(Tape.Of(match, chronicle)));
        await Compare(tape, prints, Round((spell.From + spell.Until) / 2), Round(spell.From - 20), Round(spell.Until - 20), 0);
        using var timeline = new Timeline(tape);
        Assert.Equal(Toll.Of(spell.Kind), (await timeline.Reach((spell.From + spell.Until) / 2)).State.Match.World.Toll);
    }

    [Fact]
    public async Task Survival_can_be_watched_too()
    {
        (Match match, Chronicle chronicle, Dictionary<int, ulong> prints) = Play(MatchSetup.Survive(3, "Storm Coast", BotLevel.Medium, BotLevel.Hard, BotLevel.Medium), 4 * Chronicle.Minute, 1000);
        await Compare(Tape.Of(match, chronicle), prints, 4000, 100, 2500);
    }

    [Fact]
    public async Task A_whole_match_of_teams_tells_its_important_moments()
    {
        (Match match, Chronicle chronicle, Dictionary<int, ulong> prints) = Play(MatchSetup.Teams(1, "Storm Coast", "1v1", BotLevel.Medium) with { StartMoney = 20000 }, 30 * Chronicle.Minute);
        Assert.Equal(HighlightKind.FirstFight, chronicle.Highlights[0].Kind);
        Assert.Equal(1, chronicle.Highlights.Count(h => h.Kind == HighlightKind.FirstFight));
        Assert.All(chronicle.Highlights.Zip(chronicle.Highlights.Skip(1)), pair => Assert.True(pair.First.Tick <= pair.Second.Tick));
        Assert.Equal(match.Players.Sum(p => p.Strikes), chronicle.Highlights.Count(h => h.Kind == HighlightKind.Strike));
        await Compare(Tape.Of(match, chronicle), prints, Round(match.World.Tick / 2));
    }

    [Fact]
    public async Task A_tape_of_another_match_ends_before_it_goes_wrong()
    {
        (Match match, Chronicle chronicle, _) = Play(MatchSetup.Bases(2, BotLevel.Hard, BotLevel.Hard), 3 * Chronicle.Minute + 1);
        Tape tape = Tape.Of(match, chronicle);
        tape.Chronicle.Prints[2]++;
        using var timeline = new Timeline(tape);
        (MatchState end, _) = await timeline.Reach(tape.Ticks);
        Assert.NotNull(timeline.Wrong);
        Assert.Equal((Chronicle.Minute, Chronicle.Minute), (timeline.End, end.Match.World.Tick));
    }

    [Fact]
    public async Task Wild_orders_stop_nothing_but_the_replay()
    {
        (Match match, Chronicle chronicle, _) = Play(MatchSetup.Bases(2, BotLevel.Hard, BotLevel.Hard), 300);
        Tape tape = Tape.Of(match, chronicle);
        tape.Orders = [.. tape.Orders, (300, new Command(0, OrderKind.Place, int.MaxValue, int.MinValue, [int.MaxValue], Type: 999_999)), (300, new Command(1, OrderKind.Move, -77, -5, [-1, 1 << 30]))];
        tape.Ticks = 302;
        (MatchState there, _) = Projector.Begin(tape);
        bool threw = false;
        try { Projector straight = new(tape); while (there.Match.World.Tick < 302) straight.Step(there.Match); tape.Last = there.Match.Fingerprint(); }
        catch (Exception) { threw = true; }
        using var timeline = new Timeline(tape);
        await timeline.Reach(302);
        Assert.Equal(threw, timeline.Wrong != null); // the rules may refuse such orders or stop with a fault: both are fine
        Assert.Equal(threw ? 0 : 302, timeline.End);
    }

    [Fact]
    public async Task When_the_room_is_full_fewer_states_stay_and_every_moment_can_still_be_reached()
    {
        (Match match, Chronicle chronicle, _) = Play(MatchSetup.Bases(4, BotLevel.Easy, BotLevel.Easy), 6 * Chronicle.Minute);
        Tape tape = Tape.Of(match, chronicle);
        using var timeline = new Timeline(tape, room: 1);
        (MatchState there, _) = await timeline.Reach(5 * Chronicle.Minute);
        Assert.InRange(timeline.States, 1, 2);
        Assert.Equal(chronicle.Prints[5], there.Match.Fingerprint());
    }
}
