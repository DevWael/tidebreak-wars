using TidebreakWars.Rules;
using TidebreakWars.Saves;
using Xunit;

namespace TidebreakWars.Rules.Tests;

/// <summary>To play on from a moment of a match that is over.</summary>
public sealed class ComebackTests
{
    private const int Minute = Chronicle.Minute;

    // A person against a computer. What a second computer would order is given as a person gives it: before a tick, and not in the middle of it.
    private static (Tape Tape, ulong At, int Tick) Played(int minutes, int moment, Func<Match, Command?>? also = null, MatchSetup? other = null)
    {
        MatchSetup setup = other ?? MatchSetup.Teams(4, "Wadden Sea", "1v1", BotLevel.Hard);
        setup.Players[0] = setup.Players[0] with { Computer = null };
        var model = new Match(setup);
        model.StandIn(0, BotLevel.Medium);
        while (model.World.Tick < minutes * Minute && model.Winner < 0) model.Step();
        var orders = new Queue<(int Tick, Command Command)>(model.Log.Where(o => o.Command.Player == 0));
        var match = new Match(setup);
        match.World.KeepEvents = true;
        var chronicle = new Chronicle();
        ulong at = 0;
        while (match.World.Tick < minutes * Minute && match.Winner < 0)
        {
            chronicle.Print(match);
            if (match.World.Tick == moment) at = match.Fingerprint();
            while (orders.Count > 0 && orders.Peek().Tick <= match.World.Tick) match.Give(orders.Dequeue().Command);
            if (also?.Invoke(match) is { } more) match.Give(more);
            match.World.Events.Clear();
            match.Step();
            chronicle.Note(match);
        }
        chronicle.Print(match);
        return (Tape.Of(match, chronicle), at, moment);
    }

    private static Comeback Wait(Comeback back) { while (!back.Done) Thread.Sleep(5); return back; }

    [Fact]
    public void The_match_with_thinking_computers_is_the_same_one_and_goes_on_from_any_moment()
    {
        (Tape tape, ulong print, int tick) = Played(7, 4 * Minute + 333);
        using Comeback back = Wait(new Comeback(tape, 0));
        Assert.Null(back.Wrong);
        Assert.Equal(tape.Ticks, back.Proven);
        MatchState state = back.At(tick);
        Assert.Equal((tick, print), (state.Match.World.Tick, state.Match.Fingerprint()));
        // It is a match like every other one: the computer goes on giving orders, and it can be saved and loaded.
        int before = state.Match.Log.Count(o => o.Command.Player == 1);
        MatchState again = MatchState.Load(state.Save());
        for (int n = 0; n < Minute; n++) { state.Match.Step(); again.Match.Step(); }
        Assert.True(state.Match.Log.Count(o => o.Command.Player == 1) > before);
        Assert.Equal(state.Match.Fingerprint(), again.Match.Fingerprint());
        // And its own tape is whole from the first tick on.
        Tape next = Tape.Of(state.Match, new Chronicle());
        (MatchState shown, Projector projector) = Projector.Begin(next);
        while (shown.Match.World.Tick < next.Ticks) projector.Step(shown.Match);
        Assert.Equal(next.Last, shown.Match.Fingerprint());
    }

    [Theory]
    [InlineData("isle"), InlineData("isle with a friend"), InlineData("survival"), InlineData("harbour")]
    public void So_it_is_against_the_island_the_waves_and_at_the_harbour(string kind)
    {
        MatchSetup setup = kind switch
        {
            "isle" => MatchSetup.AgainstIsle(4, NewCoast.SkerryBay.Title, BotLevel.Hard, [BotLevel.Hard]),
            "isle with a friend" => MatchSetup.AgainstIsle(5, NewCoast.SkerryBay.Title, BotLevel.Hard, BotLevel.Hard, BotLevel.Medium),
            "survival" => MatchSetup.Bases(6, BotLevel.Hard, BotLevel.Hard) with { Survival = true, Boons = true, Giants = true },
            _ => MatchSetup.Bases(7, BotLevel.Hard, BotLevel.Hard) with { Harbour = true, Boons = true, Giants = true, Wild = true, Landmarks = true },
        };
        (Tape tape, ulong print, int tick) = Played(9, 5 * Minute + 77, other: setup);
        using Comeback back = Wait(new Comeback(tape, 0));
        Assert.Null(back.Wrong);
        Assert.Equal(tape.Ticks, back.Proven);
        Assert.Equal(print, back.At(tick).Match.Fingerprint());
    }

    [Fact]
    public void What_the_game_itself_orders_a_computer_is_ordered_again()
    {
        static Command? Visit(Match match)
        {
            World world = match.World;
            int unit = Enumerable.Range(0, world.Count).FirstOrDefault(i => world.Alive[i] && world.Player[i] == 1 && world.Kind[i] != Mover.Fixed, -1);
            return world.Tick % 200 != 100 || world.Tick > Minute || unit < 0 ? null : new Command(1, OrderKind.Move, world.CellOf(world.IdOf(unit) % world.Count), -1, [world.IdOf(unit)]);
        }
        (Tape tape, _, _) = Played(3, 1, Visit);
        using Comeback without = Wait(new Comeback(tape, 0)), with = Wait(new Comeback(tape, 0, also: Visit));
        Assert.NotNull(without.Wrong);
        Assert.Null(with.Wrong);
        Assert.Equal(tape.Ticks, with.Proven);
    }

    [Fact]
    public void A_match_that_runs_another_way_is_only_offered_as_far_as_it_is_the_same()
    {
        (Tape tape, _, _) = Played(5, 1);
        tape.Chronicle.Prints[3]++;
        using Comeback back = Wait(new Comeback(tape, 0));
        Assert.Equal(2 * Minute, back.Proven);
        Assert.NotNull(back.Wrong);
        Assert.Throws<BrokenSaveException>(() => back.At(2 * Minute + 1));
        Assert.Equal(2 * Minute, back.At(2 * Minute).Match.World.Tick);
    }

    [Fact]
    public void It_keeps_its_memory()
    {
        (Tape tape, _, _) = Played(7, 1);
        using Comeback all = Wait(new Comeback(tape, 0)), few = Wait(new Comeback(tape, 0, all.Memory / 2));
        Assert.True(few.Memory <= all.Memory / 2);
        Assert.Equal(5 * Minute + 7, few.At(5 * Minute + 7).Match.World.Tick);
    }
}
