using TidebreakWars.Film;
using TidebreakWars.Rules;
using TidebreakWars.Saves;
using Xunit;

namespace TidebreakWars.Rules.Tests;

/// <summary>Which moments of a match a film shows. The cameras are tested by the self-test of the game.</summary>
public sealed class FilmTests
{
    private const int Second = Tide.TicksPerSecond, Minute = 60 * Second;

    private static Scout.Loss Lost(int tick, int x, int value, int side = 1, bool building = false, bool sea = false, int id = 7) => new(tick, x * 1000, 200_000, value, side, sea ? -1 : 1 - side, id, building, sea, false);

    /// <summary>What a scout would have written down of a match with these losses.</summary>
    private static Scout Seen(int ticks, int winner, params Scout.Loss[] losses)
    {
        var scout = new Scout { Setup = MatchSetup.Bases(1), Ticks = ticks, Winner = winner, Sides = 2 };
        scout.Losses.AddRange(losses.OrderBy(l => l.Tick));
        for (int n = 0; n * Second < ticks; n++) scout.Strength.Add([1000, 1000]);
        return scout;
    }

    private static void HasAnArc(Script script, int ticks)
    {
        Scene[] scenes = script.Scenes;
        Assert.InRange(scenes.Length, 2, 8);
        Assert.Equal((SceneKind.Opening, SceneKind.End), (scenes[0].Kind, scenes[^1].Kind));
        for (int n = 1; n < scenes.Length; n++) Assert.True(scenes[n].Tick > scenes[n - 1].Tick, $"scene {n} is not after the one before it");
        for (int n = 2; n < scenes.Length; n++) Assert.True(scenes[n].Tick - scenes[n - 1].Tick >= 20 * Second, $"scene {n} is the same moment as the one before it");
        Assert.All(scenes, s => Assert.InRange(s.Tick, 0, ticks));
        Assert.InRange(script.Climax, 1, scenes.Length - 1);
    }

    [Fact]
    public void The_same_tape_gives_the_same_film_and_watching_it_changes_nothing()
    {
        MatchSetup setup = MatchSetup.Teams(4, "Storm Coast", "1v1", BotLevel.Medium);
        (Script Script, ulong Print) Watch(bool watched)
        {
            var match = new Match(setup);
            match.World.KeepEvents = true;
            var scout = new Scout();
            while (match.Winner < 0 && match.World.Tick < 9 * Minute) { match.World.Events.Clear(); match.Step(); if (watched) scout.Note(match); }
            return (watched ? Editor.Cut(scout) : null!, match.Fingerprint());
        }
        var (one, first) = Watch(true);
        var (two, second) = Watch(true);
        Assert.Equal(first, second);
        Assert.Equal(first, Watch(false).Print);
        Assert.Equal(one.Scenes, two.Scenes);
        Assert.Equal((one.Name, one.Climax), (two.Name, two.Climax));
        HasAnArc(one, 9 * Minute);
        Assert.True(one.Scenes.Length >= 5, "nine minutes of war have more to show");
    }

    [Fact]
    public void The_largest_clash_and_the_falling_base_are_in_it()
    {
        Scout.Loss[] small = [.. Enumerable.Range(1, 12).Select(n => Lost(n * Minute, 100 + n * 20, 300, n % 2))];
        Script script = Editor.Cut(Seen(15 * Minute, 0, [.. small, .. Enumerable.Range(0, 9).Select(n => Lost(8 * Minute + 500 + n * 15, 300, 900, n % 2)), Lost(11 * Minute + 400, 400, 6000, building: true, id: 99), Lost(15 * Minute - 20, 420, 1500, building: true, id: 100)]));
        HasAnArc(script, 15 * Minute);
        Assert.Contains(script.Scenes, s => s.Kind == SceneKind.Clash && Math.Abs(s.Tick - 8 * Minute - 560) < 10 * Second);
        Assert.Contains(script.Scenes, s => s is { Kind: SceneKind.BaseFalls, Unit: 99 });
        Assert.Equal(100, script.Scenes[^1].Unit);
    }

    [Fact]
    public void The_film_ends_with_the_last_building_of_the_one_who_lost()
    {
        Script script = Editor.Cut(Seen(6 * Minute, 0, Lost(6 * Minute - 60, 300, 2000, building: true, id: 5), Lost(6 * Minute - 30, 310, 800, building: true, id: 6), Lost(6 * Minute - 10, 100, 9000, side: 0, building: true, id: 8)));
        Assert.Equal((SceneKind.End, 6), (script.Scenes[^1].Kind, script.Scenes[^1].Unit));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(30)]
    [InlineData(20 * Second)]
    [InlineData(60 * Second)]
    [InlineData(3 * Minute)]
    public void A_match_in_which_nothing_happened_has_a_short_film(int ticks)
    {
        Script script = Editor.Cut(Seen(ticks, -1));
        Assert.Equal(2, script.Scenes.Length);
        Assert.Equal((SceneKind.Opening, SceneKind.End), (script.Scenes[0].Kind, script.Scenes[1].Kind));
        Assert.InRange(Score.For(script).Length, 12, 80);
    }

    [Fact]
    public void Many_who_drown_give_the_battle_its_name()
    {
        Script script = Editor.Cut(Seen(12 * Minute, 0, [Lost(5 * Minute, 100, 900), .. Enumerable.Range(0, 8).Select(n => Lost(7 * Minute + n * 20, 220, 900, sea: true)), Lost(12 * Minute - 10, 400, 2000, building: true)]));
        Assert.Contains(script.Scenes, s => s.Kind == SceneKind.Tide);
        Assert.Equal(BattleName.Tide, script.Name);
    }

    [Fact]
    public void A_giant_that_falls_is_the_great_moment_and_gives_the_battle_its_name()
    {
        // A battle as large as many are, and later the giant.
        Scout seen = Seen(20 * Minute, 0, [.. Enumerable.Range(0, 14).Select(n => Lost(12 * Minute + n * 15, 300, 900, n % 2)), Lost(20 * Minute - 10, 400, 2000, building: true)]);
        seen.Found.Add(new Scene(SceneKind.GiantFalls, 15 * Minute, 200_000, 200_000, 40_000) { Unit = 77, Side = 0 });
        Script script = Editor.Cut(seen);
        HasAnArc(script, 20 * Minute);
        Assert.Equal((SceneKind.GiantFalls, 77), (script.Scenes[script.Climax].Kind, script.Scenes[script.Climax].Unit));
        Assert.Equal(BattleName.Giant, script.Name);
    }

    [Fact]
    public void A_giant_that_falls_at_the_very_end_is_the_end()
    {
        Scout seen = Seen(20 * Minute, 0, Lost(5 * Minute, 300, 900), Lost(20 * Minute - 10, 400, 2000, building: true, id: 5));
        seen.Found.Add(new Scene(SceneKind.GiantFalls, 20 * Minute - 8 * Second, 200_000, 200_000, 40_000) { Unit = 77, Side = 0 });
        Script script = Editor.Cut(seen);
        HasAnArc(script, 20 * Minute);
        Assert.Equal((SceneKind.End, 77, 0), (script.Scenes[^1].Kind, script.Scenes[^1].Unit, script.Scenes[^1].Side));
    }

    [Fact]
    public void A_base_that_falls_apart_is_worth_more_than_one_house_of_the_same_price()
    {
        Script script = Editor.Cut(Seen(6 * Minute, 0, [Lost(2 * Minute, 100, 4000, building: true, id: 1), .. Enumerable.Range(0, 4).Select(n => Lost(4 * Minute + n * 20, 400, 1000, building: true, id: 10 + n)), Lost(6 * Minute - 5, 420, 900, building: true, id: 20)]));
        Scene one = script.Scenes.First(s => s.Kind == SceneKind.BaseFalls && s.Tick < 3 * Minute), many = script.Scenes.First(s => s.Kind == SceneKind.BaseFalls && s.Tick > 3 * Minute);
        Assert.True(many.Worth > one.Worth, $"{many.Worth} is not more than {one.Worth}");
    }

    [Fact]
    public void Every_scene_has_its_bars_and_the_music_ends_with_the_last_blow()
    {
        for (int minutes = 1; minutes <= 90; minutes += minutes < 12 ? 1 : 7)
        {
            int ticks = minutes * Minute;
            Script script = Editor.Cut(Seen(ticks, 0, [.. Enumerable.Range(1, minutes * 2 - 1).Select(n => Lost(n * Minute / 2, 100 + n * 37 % 400, 200 + n * 7919 % 4000, n % 2, n % 5 == 0)), Lost(ticks - 5, 400, 2000, building: true)]));
            HasAnArc(script, ticks);
            Score score = Score.For(script);
            Assert.Equal(script.Scenes.Length - 1, score.Units.Length);
            Assert.All(score.Units, u => Assert.True(u * score.Piece.Unit >= 3.5, $"{minutes} minutes: a scene of {u * score.Piece.Unit:F1} s"));
            Assert.Equal(score.Piece.End, score.Entrance + score.Title + score.Units.Sum());
            Assert.Contains(score.Entrance, score.Piece.Entrances);
            foreach (int units in score.Units)
            {
                int[] shots = score.Shots(units);
                Assert.Equal(units, shots.Sum());
                Assert.All(shots, s => Assert.InRange(s * score.Piece.Unit, 1.3, 9));
            }
        }
    }

    [Fact]
    public async Task Who_sees_only_his_own_side_gets_a_film_without_the_secrets_of_the_other()
    {
        MatchSetup setup = MatchSetup.Teams(4, "Storm Coast", "1v1", BotLevel.Medium);
        var match = new Match(setup);
        var chronicle = new Chronicle();
        match.World.KeepEvents = true;
        while (match.Winner < 0 && match.World.Tick < 7 * Minute) { chronicle.Print(match); match.World.Events.Clear(); match.Step(); chronicle.Note(match); }
        Scout all = new(), own = new(0);
        using var timeline = new Timeline(Tape.Of(match, chronicle), watch: m => { all.Note(m); own.Note(m); });
        await timeline.Reach(match.World.Tick);
        while (!timeline.Done) await Task.Delay(5);
        Assert.Null(timeline.Wrong);
        Assert.Equal(all.Losses.Count(l => l.Side == 0), own.Losses.Count(l => l.Side == 0));
        Assert.True(own.Losses.Count <= all.Losses.Count);
        Assert.All(own.Losses, l => Assert.Contains(l, all.Losses));
    }

    [Fact]
    public void The_last_main_building_of_a_player_is_worth_more_than_its_price()
    {
        var match = new Match(MatchSetup.Teams(4, "Storm Coast", "1v1", BotLevel.Medium));
        World world = match.World;
        world.KeepEvents = true;
        var scout = new Scout();
        void Step() { world.Events.Clear(); match.Step(); scout.Note(match); }
        while (Enumerable.Range(0, world.Count).Count(i => world.Alive[i] && world.Team[i] == 1 && world.TypeOf(i).IsCore) < 3 && world.Tick < 900 * Second) Step();
        int main = Enumerable.Range(0, world.Count).First(i => world.Alive[i] && world.Team[i] == 1 && world.TypeOf(i).Role == Role.Command), id = world.IdOf(main);
        typeof(World).GetMethod("Remove", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)!.Invoke(world, [main, EventKind.Destroyed, -1]);
        scout.Note(match); // with the event of the blow
        Step();
        Step();
        Assert.Equal(Math.Max(100, world.TypeOf(main).Cost) + 4000, scout.Losses.Last(l => l.Id == id).Value);
    }
}
