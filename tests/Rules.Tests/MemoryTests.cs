using TidebreakWars.Commanders;
using TidebreakWars.Record;
using TidebreakWars.Rules;
using TidebreakWars.Saves;
using Xunit;

namespace TidebreakWars.Rules.Tests;

/// <summary>Rivals who remember: docs/rivals.md.</summary>
public class MemoryTests : RecordFolder
{
    private static readonly Meeting Flies = new(500, ComesBy.Air, Air: 12_000, Met: 14_000, Flew: 12_000), Sails = new(500, ComesBy.Sea, Sea: 12_000, Met: 14_000, Sailed: 12_000),
        Rushes = new(200, ComesBy.Land, Land: 12_000, Met: 14_000), Hides = new(900, ComesBy.Land, Land: 5000, Met: 8000, Walls: 9000), Usual = new(480, ComesBy.Land, Land: 9000, Air: 1000, Met: 20_000, Flew: 2000, Walls: 2000);

    private static MatchSetup Against(string rival, Recall? memory, BotLevel level = BotLevel.Medium, ulong seed = 5) =>
        MatchSetup.Bases(seed, null, level).With("france", rival) is var setup ? setup with { Players = [setup.Players[0], setup.Players[1] with { Memory = memory }] } : null!;

    private static ulong After(MatchSetup setup, int minutes)
    {
        var match = new Match(setup);
        for (int t = 0; t < minutes * 60 * Tide.TicksPerSecond && match.Winner < 0; t++) match.Step();
        return match.Fingerprint();
    }

    [Fact]
    public void Each_habit_shows_and_a_usual_match_shows_none()
    {
        foreach ((Meeting seen, Habit habit) in (ReadOnlySpan<(Meeting, Habit)>)[(Flies, Habit.Air), (Sails, Habit.Sea), (Rushes, Habit.Rush), (Hides, Habit.Walls)])
        {
            Assert.True(seen.Shows(habit) >= 75, $"{habit}: {seen.Shows(habit)}");
            Assert.All(Enum.GetValues<Habit>().Where(h => h != habit), h => Assert.True(seen.Shows(h) < Recall.Least, $"{habit} also shows {h}"));
            Assert.Equal(habit, Recall.From(0, [(seen, false)])!.Main);
        }
        Assert.All(Enum.GetValues<Habit>(), h => Assert.True(Usual.Shows(h) < Recall.Least));
        Assert.Null(Recall.From(0, [(Usual, false)]));
        Assert.Null(Recall.From(0, []));
        Assert.Null(Recall.From(0, [(new Meeting(200, ComesBy.Air, Air: 900, Met: 900, Flew: 900), false)])); // too little to learn from
    }

    [Fact]
    public void It_grows_surer_gets_careless_and_forgets_what_is_over()
    {
        int Air(params (Meeting, bool)[] newest) => Recall.From(0, newest)?.Air ?? 0;
        Assert.True(Air((Flies, false)) < Air((Flies, false), (Flies, false)) && Air((Flies, false), (Flies, false)) < Air((Flies, false), (Flies, false), (Flies, false)));
        Assert.True(Air((Flies, false), (Flies, false), (Flies, false)) > Air((Flies, true), (Flies, false), (Flies, false)));
        Assert.True(Air((Flies, true), (Flies, false), (Flies, false)) > Air((Flies, true), (Flies, true), (Flies, false)));
        Assert.True(Air((Flies, true), (Flies, true), (Flies, true), (Flies, true)) >= Recall.Least); // it never forgets altogether what goes on
        Assert.Equal(0, Air((Usual, false), (Usual, false), (Usual, false), (Flies, false)));
        Assert.Equal(Habit.Sea, Recall.From(0, [(Sails, false), (Flies, false)])!.Main); // the newest counts most
    }

    [Fact]
    public void A_memory_without_anything_in_it_changes_nothing()
    {
        Assert.Equal(After(Against("germany", null), 9), After(Against("germany", new Recall(0)), 9));
    }

    [Theory, InlineData(Habit.Air), InlineData(Habit.Sea), InlineData(Habit.Rush), InlineData(Habit.Walls)]
    public void A_memory_changes_the_match_and_a_replay_and_a_save_have_it(Habit habit)
    {
        MatchSetup setup = Against("germany", new Recall(0, habit == Habit.Air ? 100 : 0, habit == Habit.Sea ? 100 : 0, habit == Habit.Rush ? 100 : 0, habit == Habit.Walls ? 100 : 0));
        ulong with = After(setup, 9);
        Assert.NotEqual(After(Against("germany", null), 9), with);
        MatchState state = MatchState.Begin(new Match(setup));
        for (int t = 0; t < 5 * 60 * Tide.TicksPerSecond; t++) state.Match.Step();
        Match copy = MatchState.Load(state.Save()).Match;
        Assert.Equal(setup.Players[1].Memory, copy.Setup.Players[1].Memory);
        for (int t = 0; t < 4 * 60 * Tide.TicksPerSecond; t++) { state.Match.Step(); copy.Step(); }
        Assert.Equal(with, state.Match.Fingerprint());
        Assert.Equal(with, copy.Fingerprint());
        Assert.Equal(state.Match.NotesOf(1), copy.NotesOf(1));
    }

    [Fact]
    public void Only_one_person_against_computers_with_bases_is_remembered()
    {
        MatchSetup usual = Against("russia", null);
        Assert.True(Recall.IsFor(usual));
        Assert.False(Recall.IsFor(usual with { Mode = MatchMode.Vents }));
        Assert.False(Recall.IsFor(usual with { Survival = true }));
        Assert.False(Recall.IsFor(usual with { Day = 20261227 }));
        Assert.False(Recall.IsFor(usual with { War = 1 }));
        Assert.False(Recall.IsFor(usual with { Mission = "x" }));
        Assert.False(Recall.IsFor(MatchSetup.Bases(1)));                                   // two persons
        Assert.False(Recall.IsFor(MatchSetup.Bases(1, BotLevel.Easy, BotLevel.Easy)));     // none
        Assert.Null(new Match(MatchSetup.Bases(1, BotLevel.Easy, BotLevel.Easy)).NotesOf(1));
        Assert.NotNull(new Match(usual).NotesOf(1));
        PlayedMatch[] past = [Kept(1, PlayedMatch.Win, Flies)];
        Assert.NotNull(Rivalry.Bring(usual, past).Players[1].Memory);
        Assert.Null(Rivalry.Bring(usual, past).Players[0].Memory);
        Assert.Equal(usual with { Day = 20261227 }, Rivalry.Bring(usual with { Day = 20261227 }, past));
        Assert.Null(Rivalry.Bring(Against("iran", null), past).Players[1].Memory);         // another commander knows nothing of it
    }

    private static PlayedMatch Kept(int n, string result, Meeting seen, Recall? brought = null) => Played.One(n, result) with { Rivals = [new(1, seen, brought)] };

    [Fact]
    public void The_record_keeps_what_they_know_and_a_broken_line_harms_nothing()
    {
        PlayedMatch one = Kept(1, PlayedMatch.Loss, Flies, new Recall(0, Air: 70)), old = Played.One(2);
        RecordBook book = Book(Head + one.Line() + "\n" + one.Line().Replace("\"air\":12000", "\"air\":-5").Replace("\"seed\":1", "\"seed\":9") + "\n" + old.Line() + "\n");
        Assert.Equal(2, book.Matches.Count);
        Assert.Equal(one.Rivals![0], book.Matches[0].Rivals![0]);
        Assert.Null(book.Matches[1].Rivals);
        Rivalry russia = Rivalry.Of(book.Matches, "russia");
        Assert.Equal((1, 1, Standing.Even, true), (russia.Won, russia.Lost, russia.Standing, russia.WantsRevenge)); // older matches count for the score
        Assert.Equal(BotLevel.Medium, russia.Best);
        Assert.NotNull(russia.Remembers(0));
        Assert.True(book.Delete());
        Assert.All(Rivalry.All(book.Matches), r => Assert.Equal(Standing.Unmet, r.Standing));
        Assert.Null(PlayedMatch.Read(one.Line().Replace("\"place\":1", "\"place\":7")));
        Assert.Null(PlayedMatch.Read(one.Line().Replace("\"place\":1", "\"place\":0"))); // the player himself
    }

    [Fact]
    public void A_record_that_somebody_has_changed_gives_no_nonsense()
    {
        Assert.Equal(0, (Rushes with { First = int.MaxValue }).Shows(Habit.Rush));
        Assert.True((Flies with { Met = int.MaxValue, Walls = int.MaxValue }).Teaches);
        PlayedMatch strange = Played.One(1) with { Players = [new(0, "france"), new(1, "russia", "7")] };
        Assert.Null(Rivalry.Of([strange], "russia").Best);
        // Two of the same country: the one who has seen more tells the other.
        PlayedMatch two = Played.One(1) with { Players = [new(0, "france"), new(1, "russia", "Medium"), new(1, "russia", "Medium")], Rivals = [new(1, new Meeting()), new(2, Flies)] };
        Assert.Equal(Habit.Air, Rivalry.Of([two], "russia").Remembers(0)?.Main);
    }

    [Fact]
    public void With_three_sides_nobody_keeps_notes_but_an_old_memory_still_counts()
    {
        MatchSetup three = MatchSetup.Teams(3, "Storm Coast", "1v1v1", BotLevel.Easy, person: true).With("france", "russia", "iran");
        Assert.Null(new Match(three).NotesOf(1));
        Assert.NotNull(Rivalry.Bring(three, [Kept(1, PlayedMatch.Win, Flies)]).Players[1].Memory);
    }

    [Fact]
    public void Who_does_something_else_than_expected_has_fooled_it()
    {
        Assert.True(new RivalNote(1, Sails, new Recall(0, Air: 70)).Fooled);
        Assert.False(new RivalNote(1, Flies, new Recall(0, Air: 70)).Fooled);
        Assert.False(new RivalNote(1, Flies).Fooled);
    }

    [Fact]
    public void Every_rival_has_a_short_line_for_every_case()
    {
        string[] all = [.. Remark.All];
        Assert.Equal(140, all.Length);
        Assert.Equal(140, all.Distinct().Count());
        Assert.All(all, l => Assert.True(l.Length <= 70 && l == l.Trim() && ".!?".Contains(l[^1]), l));
        foreach (Country country in Country.All)
        {
            Assert.All(Remark.Before, about => Assert.NotNull(Remark.Of(country.Id, "before", about)));
            Assert.All(Remark.After, about => Assert.NotNull(Remark.Of(country.Id, "after", about)));
            Assert.NotNull(Preparation.All.Single(p => p.Country == country.Id));
        }
        Assert.Null(Remark.Greets("usa", null, false, null));
        Assert.Equal(Remark.Of("usa", "before", "air"), Remark.Greets("usa", new Recall(0, Air: 70), false, false));
        Assert.Equal(Remark.Of("usa", "before", "fooled"), Remark.Greets("usa", new Recall(0, Air: 70), true, false));
        Assert.Equal(Remark.Of("usa", "after", "air"), Remark.Parts("usa", null, Flies, false));
        Assert.Equal(Remark.Of("usa", "after", "fooled"), Remark.Parts("usa", new Recall(0, Sea: 70), Flies, false));
        Assert.Null(Remark.Parts("usa", null, Usual, false));
        Assert.Null(Remark.Parts("usa", null, Flies, true)); // who has won learns nothing
    }
}
