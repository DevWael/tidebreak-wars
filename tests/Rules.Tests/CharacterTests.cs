using TidebreakWars.Rules;
using TidebreakWars.Saves;
using Xunit;

namespace TidebreakWars.Tests;

public class CharacterTests
{
    private static Match Between(string one, string other, BotLevel level = BotLevel.Medium, ulong seed = 3, string? map = null) =>
        new(MatchSetup.Bases(seed, level, level).With(one, other) with { Map = map ?? Map.WaddenSea });

    /// <summary>What the first player does in some matches: the match, who is out there, and whether this one was already out there.</summary>
    private static void Watch(string country, int matches, int minutes, Action<Match, int, bool, int> starts, BotLevel level = BotLevel.Medium)
    {
        string other = Country.Find(country)!.Union == Union.Nato ? "russia" : "germany";
        Parallel.For(1, matches + 1, n =>
        {
            Match match = Between(country, other, level, (ulong)n);
            var before = new Dictionary<int, (bool, int)>();
            while (match.Winner < 0 && match.World.Tick < minutes * 60 * Tide.TicksPerSecond)
            {
                match.Step();
                var now = match.BuilderOf(0)!.Out.ToDictionary(o => match.World.IdOf(o.Unit), o => (o.Raids, o.Way));
                foreach ((int id, (bool raids, int way)) in now) if (match.World.SlotOf(id) is >= 0 and var unit && (!before.TryGetValue(id, out var old) || old != (raids, way))) lock (before) starts(match, unit, raids, way);
                before = now;
            }
        });
    }

    [Fact]
    public void Every_country_has_a_character_and_no_two_are_alike()
    {
        Assert.Equal(Country.All.Select(c => c.Id).Order(), Character.All.Select(c => c.Country).Order());
        Assert.Equal(10, Character.All.Select(c => c with { Country = "", First = null }).Distinct().Count());
        Assert.DoesNotContain(Character.None, Character.All.Select(c => c with { Country = "", First = null }));
    }

    [Fact]
    public void A_wrong_table_is_found_when_it_is_read()
    {
        string table = Catalogue.BuiltIn("characters.csv");
        Assert.Throws<FormatException>(() => Character.Read(table.Replace("airfield:6", "castle:6")));
        Assert.Throws<FormatException>(() => Character.Read(table.Replace(",turn,", ",noon,")));
    }

    [Fact]
    public void Without_a_country_and_in_a_mission_nobody_has_a_character()
    {
        MatchSetup setup = MatchSetup.Bases(1, BotLevel.Medium, BotLevel.Medium).With("iran", null);
        Assert.Equal("iran", Character.Of(setup, 0).Country);
        Assert.Same(Character.None, Character.Of(setup, 1));
        Assert.Same(Character.None, Character.Of(setup with { Mission = "any" }, 0));
    }

    [Fact]
    public void A_commander_likes_kinds_and_a_type_can_be_several()
    {
        Catalogue types = Catalogue.Standard;
        var one = new Character("", Heavy: 200, Float: 150, Air: 50);
        Assert.Equal(200, one.Likes(types[types.Find("halberd")]));
        Assert.Equal(300, one.Likes(types[types.Find("turtle")]));  // a tank that swims
        Assert.Equal(50, one.Likes(types[types.Find("nightjar")]));
        Assert.All(types.All, t => Assert.Equal(100, Character.None.Likes(t)));
    }

    [Fact]
    public void Who_never_raids_never_raids_and_others_do()
    {
        int russia = 0, ukraine = 0;
        Watch("russia", 3, 14, (_, _, raids, _) => { if (raids) Interlocked.Increment(ref russia); });
        Watch("ukraine", 3, 14, (_, _, raids, _) => { if (raids) Interlocked.Increment(ref ukraine); });
        Assert.Equal(0, russia);
        Assert.True(ukraine > 20, $"{ukraine}");
    }

    [Fact]
    public void Who_moves_with_the_water_sends_no_tank_while_it_stands()
    {
        int moving = 0, standing = 0;
        Watch("egypt", 4, 18, (match, unit, raids, _) =>
        {
            if (raids || match.World.Kind[unit] is Mover.Ship or Mover.Air) return;
            SeaClock clock = match.World.Map.Clock;
            TidePhase phase = clock.Phase(match.World.Tick);
            // A moment after the sea has gone still counts.
            Interlocked.Increment(ref phase == TidePhase.Falling || phase == TidePhase.Ebb && Tide.RisingAt - clock.TicksToNextPhase(match.World.Tick) <= 50 * Tide.TicksPerSecond ? ref moving : ref standing);
        });
        Assert.True(moving > 10 && standing == 0, $"{moving} while it moves, {standing} while it stands");
    }

    [Fact]
    public void Raids_of_a_swarm_go_to_several_places_at_once()
    {
        int most = 0;
        Parallel.For(1, 5, n =>
        {
            Match match = Between("iran", "germany", BotLevel.Medium, (ulong)n);
            for (int t = 0; t < 14 * 60 * Tide.TicksPerSecond && match.Winner < 0; t++)
            {
                match.Step();
                int places = match.BuilderOf(0)!.Out.Where(o => o.Raids).Select(o => o.Way).Distinct().Count();
                lock (this) most = Math.Max(most, places);
            }
        });
        Assert.True(most >= 2, $"{most}");
    }

    /// <summary>The computers keep what they remember of places, and what they are about to look at.</summary>
    [Theory, InlineData("usa", "iran"), InlineData("ukraine", "north-korea")]
    public void A_saved_match_goes_on_in_the_same_way(string one, string other)
    {
        MatchState state = MatchState.Begin(Between(one, other, BotLevel.Hard));
        for (int t = 0; t < 9 * 60 * Tide.TicksPerSecond; t++) state.Match.Step();
        Match copy = MatchState.Load(state.Save()).Match;
        for (int t = 0; t < 4 * 60 * Tide.TicksPerSecond; t++) { state.Match.Step(); copy.Step(); }
        Assert.Equal(state.Match.Fingerprint(), copy.Fingerprint());
    }
}
