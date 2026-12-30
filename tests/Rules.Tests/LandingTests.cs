using TidebreakWars.Rules;
using TidebreakWars.Saves;
using Xunit;

namespace TidebreakWars.Rules.Tests;

/// <summary>Transports in a whole match: saved and loaded, and as the computer uses them.</summary>
public class LandingTests
{
    private const int Second = Tide.TicksPerSecond, Minute = 60 * Second;

    [Fact]
    public void Who_is_inside_on_his_way_in_or_getting_out_is_so_after_loading()
    {
        (Match match, MatchState state) = StateTests.Play(Today.Bases(9, null, BotLevel.Medium) with { StartMoney = 20_000, Sea = SeaSpeed.HighWater }, 20);
        World world = match.World;
        int home = Today.Home(0, Mover.Land), harbour = Today.Home(0, Mover.Ship);
        int Id(string type, int cell) => world.IdOf(world.Add(world.Types.Find(type), 0, cell));
        int ship = Id("drawbridge", harbour), heli = Id("haversack", home + 20);
        int[] tanks = [Id("halberd", home), Id("halberd", home + 4)], men = [Id("riflemen", home + 20), Id("riflemen", home + 24), Id("riflemen", home + 60)];
        var copies = new List<Match>();
        void Give(OrderKind kind, int cell, int target, bool queue, params int[] units) { foreach (Match one in (Match[])[match, .. copies]) one.Give(new Command(0, kind, cell, target, units, Queue: queue)); }
        Give(OrderKind.Enter, -1, ship, false, tanks);
        Give(OrderKind.Enter, -1, heli, false, men);
        for (int t = 1; t <= 60 * Second; t++)
        {
            if (t == 25 * Second) { Give(OrderKind.Move, home + 40, -1, false, heli); Give(OrderKind.Leave, -1, -1, true, heli); Give(OrderKind.Leave, -1, -1, false, ship); }
            if (t % (5 * Second) == 3) copies.Add(MatchState.Load(state.Save()).Match);
            match.Step();
            foreach (Match copy in copies) copy.Step();
        }
        foreach (Match copy in copies) StateTests.Same(match, copy, "with transports");
    }

    /// <summary>At every level, with every sea: it lands somebody, whoever is ashore does something, and nobody is left in the end.</summary>
    [Theory]
    [InlineData(BotLevel.Easy, SeaSpeed.Normal)]
    [InlineData(BotLevel.Medium, SeaSpeed.Slow)]
    [InlineData(BotLevel.Hard, SeaSpeed.HighWater)]
    [InlineData(BotLevel.Admiral, SeaSpeed.LowWater)]
    public void The_computer_lands_and_leaves_nobody_ashore(BotLevel level, SeaSpeed sea)
    {
        int landings = 0, came = 0;
        for (ulong seed = 1; seed <= 12 && (landings == 0 || came == 0); seed++) // on Easy one of two matches is over before anybody lands
        {
            var match = new Match(MatchSetup.Teams(seed, "Wadden Sea", "1v1", level) with { Sea = sea });
            World world = match.World;
            world.KeepEvents = true;
            var stood = new int[world.X.Length];
            while (match.Winner < 0 && world.Tick < 32 * Minute && came == 0 | world.Tick % Minute != 0)
            {
                world.Events.Clear();
                match.Step();
                came += world.Events.Count(e => e.Kind == EventKind.WentOut);
                if (world.Tick % Second != 0) continue;
                for (int p = 0; p < 2; p++)
                    foreach (int i in match.BuilderOf(p)!.Ashore)
                    {
                        stood[i] = world.Order[i] == OrderKind.None && world.Aim[i] < 0 ? stood[i] + 1 : 0;
                        Assert.True(stood[i] < 120, $"{world.TypeOf(i).Name} stands at the shore at {world.Tick / Minute} min");
                    }
            }
            landings += match.BuilderOf(0)!.Landings + match.BuilderOf(1)!.Landings;
        }
        Assert.True(landings > 0 && came > 0, $"{landings} landings, {came} came out");
    }
}
