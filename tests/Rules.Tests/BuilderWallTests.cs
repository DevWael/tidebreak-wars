using TidebreakWars.Rules;
using Xunit;

namespace TidebreakWars.Rules.Tests;

/// <summary>How the computers build walls: with gates, where the ground helps, and never so that they shut themselves in.</summary>
public class BuilderWallTests
{
    private static Match Play(string map, BotLevel level, ulong seed, int players, int minutes, bool rich)
    {
        var match = new Match(new MatchSetup(seed, [.. Enumerable.Range(0, players).Select(n => new PlayerSetup((byte)n, level))], Map: map, Mode: MatchMode.Bases, UnlimitedMoney: rich));
        for (int t = 0; t < minutes * 60 * Tide.TicksPerSecond && match.Winner < 0; t++) match.Step();
        return match;
    }

    /// <summary>Whether a tank still gets from the front of a base to that of another player, through its own gates or none.</summary>
    private static bool GetsOut(Match match, int player, int other)
    {
        World world = match.World;
        var finder = new PathFinder(world.Map) { Margin = 100, Breaks = 1200, ReservedUntil = [.. Enumerable.Range(0, world.Sides).Select(_ => new int[world.Map.Cells])] };
        int from = Place(player), to = Place(other);
        return finder.Find(world.SideOf(player), Tread.Tracks, 150, from, to, world.Tick, []);

        // Open ground near the front: something may stand right there.
        int Place(int p) => Enumerable.Range(0, world.Map.Cells).Where(c => world.Map.CanPark(Mover.Land, c) && world.Map.NeverCloses(Mover.Land, c) && world.Map.Region(Mover.Land, c) == world.Map.Region(Mover.Land, world.Map.Home(world.StartOf(p), Mover.Land))).MinBy(c => world.Map.Between(c, world.Map.Front(world.StartOf(p))));
    }

    [Theory]
    [InlineData("Strait of Malacca", BotLevel.Hard, 3)]
    [InlineData("Wadden Sea", BotLevel.Admiral, 5)]
    [InlineData("Wadden Sea", BotLevel.Easy, 8)]
    public void Walls_of_a_computer_have_gates_and_shut_nobody_in(string map, BotLevel level, ulong seed)
    {
        Match match = Play(map, level, seed, 2, 8, rich: true);
        World world = match.World;
        Assert.NotEmpty(world.Walls);
        foreach (IGrouping<int, Wall> line in world.Walls.GroupBy(w => w.Line)) Assert.Contains(line, w => w.Gate || w.Gone);
        if (match.Winner >= 0) return;
        for (int p = 0; p < 2; p++) Assert.True(GetsOut(match, p, 1 - p), $"player {p}");
    }

    [Fact]
    public void Four_on_a_large_map_build_walls_and_get_out()
    {
        Match match = Play("Storm Coast", BotLevel.Hard, 2, 4, 7, rich: true);
        Assert.NotEmpty(match.World.Walls);
        if (match.Winner >= 0) return;
        for (int p = 0; p < 4; p++) if (!match.Players[p].Out) Assert.True(GetsOut(match, p, (p + 1) % 4), $"player {p}");
    }

    /// <summary>The owner of the game saw a wall alone in the middle of a computer's base: its gun was gone, or stood on the far side of it. Rounds of the war for the coast.</summary>
    [Theory]
    [InlineData("Salt Coast", 6228684060459613822, BotLevel.Hard, "iran", "aaabbbcccdddeeeff", BotLevel.Admiral, "germany", "bcccefff", WeatherChoice.None, 827917212, 19)]
    [InlineData("Storm Coast", 5830814258319091788, BotLevel.Medium, "ukraine", "aabcdeef", BotLevel.Medium, "egypt", "acdde", WeatherChoice.Often, 140772804, 28)]
    public void A_line_before_a_gun_has_its_gun_and_stands_further_out(string map, ulong seed, BotLevel one, string country, string gifts, BotLevel other, string rival, string itsGifts, WeatherChoice weather, int war, int minutes)
    {
        static Aid[] Of(string gifts) => [.. gifts.Select(g => (Aid)(g - 'a'))];
        var match = new Match(new MatchSetup(seed, [new PlayerSetup(0, one, Country: country, Colour: 0, Aids: Of(gifts)), new PlayerSetup(1, other, Country: rival, Colour: 1, Aids: Of(itsGifts))],
            Map: map, Mode: MatchMode.Bases, Sea: SeaSpeed.Slow, Landmarks: true, Boons: true, Weather: weather, Hour: DayChoice.Night, War: war));
        World world = match.World;
        int read = 0, lines = 0;
        var wrong = new List<string>();
        while (world.Tick < minutes * 60 * Tide.TicksPerSecond && match.Winner < 0)
        {
            match.Step();
            for (; read < match.Log.Count; read++)
            {
                Command order = match.Log[read].Command;
                if (order.Kind != OrderKind.Wall || match.BuilderOf(order.Player)?.IsShield(order.Cell, order.CellEnd) != true) continue;
                int home = Enumerable.Range(0, world.Count).Where(i => world.Alive[i] && world.Player[i] == order.Player && world.TypeOf(i).Role == Role.Command).Select(world.CellOf).OrderBy(c => world.Map.Between(c, world.Map.Home(world.StartOf(order.Player), Mover.Land))).FirstOrDefault(-1);
                if (home < 0) continue;
                lines++;
                Map land = world.Map;
                int middle = (order.Cell / land.Width + order.CellEnd / land.Width) / 2 * land.Width + (order.Cell % land.Width + order.CellEnd % land.Width) / 2;
                int[] guns = [.. Enumerable.Range(0, world.Count).Where(i => world.Alive[i] && world.Player[i] == order.Player && world.TypeOf(i).IsBuilding && world.TypeOf(i).Damage > 0).Select(world.CellOf).Where(g => land.Between(g, middle) < 50_000L * 50_000)];
                if (guns.Length == 0) wrong.Add($"player {order.Player}, minute {world.Tick / 60 / Tide.TicksPerSecond}: no gun behind it");
                else if (guns.All(g => land.Between(g, home) > land.Between(middle, home))) wrong.Add($"player {order.Player}, minute {world.Tick / 60 / Tide.TicksPerSecond}: it stands between its gun and the base");
            }
        }
        Assert.NotEqual(0, lines);
        Assert.True(wrong.Count == 0, $"{wrong.Count} of {lines}: {string.Join("; ", wrong)}");
    }

    [Fact]
    public void A_race_for_vents_has_no_walls()
    {
        var match = new Match(MatchSetup.Duel(3, BotLevel.Medium, BotLevel.Medium));
        for (int t = 0; t < 2000 && match.Winner < 0; t++) match.Step();
        Assert.Empty(match.World.Walls);
        Assert.False(match.World.Map.HasWalls);
    }
}
