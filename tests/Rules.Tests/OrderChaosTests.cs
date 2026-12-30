using TidebreakWars.Rules;
using TidebreakWars.Saves;
using Xunit;

namespace TidebreakWars.Rules.Tests;

/// <summary>Hands that do nonsense, in the rules: orders of every kind to whoever is there, also to those who are dying in the same tick, buildings that are sold while they are built. A save in the middle has to go the same way.</summary>
/// <remarks>CHAOS=60 plays that many seeds instead of 4.</remarks>
public class OrderChaosTests
{
    private static readonly OrderKind[] Kinds = [.. Enum.GetValues<OrderKind>()];

    public static TheoryData<int> Seeds() { var all = new TheoryData<int>(); for (int n = 1; n <= int.Parse(Environment.GetEnvironmentVariable("CHAOS") ?? "4"); n++) all.Add(n); return all; }

    [Theory]
    [MemberData(nameof(Seeds))]
    public void Every_order_at_every_moment_does_no_harm_and_a_save_goes_the_same_way(int seed)
    {
        var dice = new Random(seed);
        MapPlan map = MapFile.All.ToArray()[seed * 7 % MapFile.All.Count()];
        int people = Math.Max(2, Math.Min(4, map.Starts.Length));
        PlayerSetup[] players = [.. Enumerable.Range(0, people).Select(p => new PlayerSetup((byte)(p % 2), BotLevel.Hard))];
        MatchState state = MatchState.Begin(new Match(new MatchSetup((ulong)seed, players, Map: map.Title, Mode: seed % 4 == 3 ? MatchMode.Vents : MatchMode.Bases, StartMoney: 20000, Landmarks: true, Boons: true, Giants: true)));
        Match match = state.Match;
        Match? twin = null;
        for (int tick = 0; tick < 3000 && match.Winner < 0; tick++)
        {
            for (int n = dice.Next(4); n > 0; n--)
            {
                Command order = Wild(match, dice, people);
                match.Give(order);
                twin?.Give(order);
            }
            match.Step();
            match.World.Events.Clear();
            if (twin != null)
            {
                twin.Step();
                twin.World.Events.Clear();
                if (tick % 50 == 0) Assert.True(match.Fingerprint() == twin.Fingerprint(), $"the save goes another way before tick {tick}, {map.Title}");
            }
            if (tick % 700 == 650) twin = MatchState.Load(state.Save()).Match;
        }
    }

    private static Command Wild(Match match, Random dice, int people)
    {
        World world = match.World;
        byte player = (byte)dice.Next(people);
        // Mostly his own, and gladly somebody who has hardly any life left.
        int One() { int best = dice.Next(world.Count); for (int n = 0; n < 12; n++) { int other = dice.Next(world.Count); if (world.Player[other] == player && (world.Player[best] != player || world.Alive[other] && world.Health[other] < world.Health[best])) best = other; } return world.IdOf(best); }
        int near = world.CellOf(dice.Next(world.Count));
        int Cell() => dice.Next(5) switch { 0 => -1, 1 => dice.Next(world.Map.Cells), 2 => dice.Next(4), _ => Math.Clamp(near + dice.Next(-6, 7) + world.Map.Width * dice.Next(-6, 7), 0, world.Map.Cells - 1) };
        OrderKind kind = dice.Next(3) == 0 ? new[] { OrderKind.Sell, OrderKind.Place, OrderKind.Build, OrderKind.Cancel, OrderKind.Repair }[dice.Next(5)] : Kinds[dice.Next(Kinds.Length)];
        return new Command(player, kind, Cell(), dice.Next(4) == 0 ? -1 : One(), [.. Enumerable.Range(0, dice.Next(7)).Select(_ => One())], dice.Next(2) == 0, dice.Next(2) == 0 ? -1 : Cell(), dice.Next(2) == 0, dice.Next(3) == 0 ? -1 : dice.Next(Catalogue.Standard.Count), dice.Next(4) == 0);
    }
}
