using TidebreakWars.Rules;
using TidebreakWars.Saves;
using Xunit;

namespace TidebreakWars.Rules.Tests;

/// <summary>The photo mode goes back some seconds. It begins at a save, so that it need not play the whole match again.</summary>
public sealed class PhotoTests : IDisposable
{
    private readonly string _folder = Directory.CreateTempSubdirectory("tidebreak-photo").FullName;
    public void Dispose() => Directory.Delete(_folder, true);

    private static (Match Match, Chronicle Chronicle, byte[] Saved, Dictionary<int, ulong> Prints) Play(ulong seed, int ticks, int savedAt)
    {
        MatchState state = MatchState.Begin(new Match(MatchSetup.Bases(seed, BotLevel.Hard, BotLevel.Medium)));
        var chronicle = new Chronicle();
        var prints = new Dictionary<int, ulong>();
        byte[] saved = [];
        for (Match match = state.Match; match.World.Tick < ticks && match.Winner < 0; chronicle.Note(match))
        {
            if (match.World.Tick == savedAt) saved = state.Save();
            match.World.KeepEvents = true;
            chronicle.Print(match);
            prints[match.World.Tick] = match.Fingerprint();
            match.World.Events.Clear();
            match.Step();
        }
        return (state.Match, chronicle, saved, prints);
    }

    [Fact]
    public async Task The_last_seconds_from_a_save_are_those_of_the_match()
    {
        int savedAt = 2 * Chronicle.Minute + 130, now = 4 * Chronicle.Minute + 7;
        var (match, chronicle, saved, prints) = Play(3, now, savedAt);
        using var timeline = new Timeline(Tape.Of(match, chronicle), from: saved);
        foreach (int tick in (int[])[now - 400, now - 20, now - 399, savedAt])
        {
            (MatchState there, Projector projector) = await timeline.Reach(tick);
            Assert.Equal((tick, prints[tick]), (there.Match.World.Tick, there.Match.Fingerprint()));
            for (int n = 0; n < 60 && there.Match.World.Tick < now - 1; n++) projector.Step(there.Match);
            Assert.Equal(prints[there.Match.World.Tick], there.Match.Fingerprint());
        }
        await timeline.Reach(now);
        Assert.Null(timeline.Wrong);
        // Before the save there is nothing: it stays at the first moment that it has.
        (MatchState first, _) = await timeline.Reach(10);
        Assert.Equal(savedAt, first.Match.World.Tick);
    }

    [Fact]
    public async Task A_save_of_another_match_or_a_broken_one_is_not_used()
    {
        int now = Chronicle.Minute + 300;
        var (match, chronicle, _, prints) = Play(3, now, 100);
        byte[] other = Play(4, 200, 100).Saved;
        foreach (byte[] wrong in (byte[][])[other, [], [1, 2, 3], other[..(other.Length / 2)]])
        {
            Assert.False(Timeline.Fits(Tape.Of(match, chronicle), wrong));
            using var timeline = new Timeline(Tape.Of(match, chronicle), from: wrong);
            (MatchState there, _) = await timeline.Reach(50);
            Assert.Equal((50, prints[50]), (there.Match.World.Tick, there.Match.Fingerprint()));
            await timeline.Reach(now);
            Assert.Null(timeline.Wrong);
        }
    }

    [Fact]
    public void The_shelf_gives_the_newest_save_before_a_moment_and_changes_nothing()
    {
        var shelf = new SaveShelf(_folder, "1.0", "A");
        void Put(string match, int tick) => Assert.Null(shelf.Save(new SaveHead { Name = $"{match} {tick}", Kind = SaveKind.Named, Match = match, Map = "Wadden Sea", Mode = "Bases", Tick = tick, Players = [new(0, "france"), new(1, "russia", "Hard")] }, [9], [(byte)(tick / 100)], [1]));
        Put("one", 100); Put("one", 200); Put("one", 300); Put("two", 250);
        string[] before = [.. Directory.GetFiles(_folder).Order().Select(f => f + File.GetLastWriteTimeUtc(f).Ticks)];
        Assert.Equal([2], shelf.Before("one", 299)!);
        Assert.Equal([3], shelf.Before("one", 300)!);
        Assert.Equal([2], shelf.Before("one", 300, state => state[0] != 3)!); // the newest is of another way
        Assert.Null(shelf.Before("one", 300, _ => false));
        Assert.Null(shelf.Before("one", 99));
        Assert.Null(shelf.Before("three", 999));
        Assert.Equal(before, Directory.GetFiles(_folder).Order().Select(f => f + File.GetLastWriteTimeUtc(f).Ticks));
        foreach (string file in Directory.GetFiles(_folder)) File.WriteAllBytes(file, [1, 2, 3]);
        Assert.Null(shelf.Before("one", 300));
    }
}
