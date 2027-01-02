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
    public void Every_order_at_every_moment_does_no_harm_and_a_save_goes_the_same_way(int seed) => Play(seed, persons: false);

    /// <summary>Persons have things that computers do not: the gate of the refinery, walls of their own, a friend on their side. And the land does something great.</summary>
    [Theory]
    [MemberData(nameof(Seeds))]
    public void The_same_with_persons_their_walls_and_their_gates(int seed) => Play(seed, persons: true);

    private static void Play(int seed, bool persons)
    {
        var dice = new Random(seed);
        MapPlan map = MapFile.All.ToArray()[seed * 7 % MapFile.All.Count()];
        int people = Math.Max(2, Math.Min(4, map.Starts.Length));
        PlayerSetup[] players = [.. Enumerable.Range(0, people).Select(p => new PlayerSetup((byte)(p % 2), BotLevel.Hard))];
        var setup = new MatchSetup((ulong)seed, players, Map: map.Title, Mode: seed % 4 == 3 && !persons ? MatchMode.Vents : MatchMode.Bases, StartMoney: 20000, Landmarks: true, Boons: true, Giants: true);
        if (persons) setup = setup with { Players = [.. players.Select((p, n) => p with { Computer = n < 2 ? null : BotLevel.Hard, Country = n % 2 == 0 ? "egypt" : "russia" })], StartMoney = 60_000, Wild = true, Weather = WeatherChoice.Often, Hour = DayChoice.Changing, Shared = people > 2 };
        MatchState state = MatchState.Begin(new Match(setup));
        // A computer leads for the persons, so that there are trucks, refineries and an army to do nonsense with. They stay persons: the gate is theirs.
        if (persons) { state.Match.StandIn(0, BotLevel.Hard); state.Match.StandIn(1, BotLevel.Hard); }
        Match match = state.Match;
        Match? twin = null;
        int housed = 0;
        for (int tick = 0; tick < (persons ? 6000 : 3000) && match.Winner < 0; tick++)
        {
            if (tick % 5 == 0) { Hold(match); if (twin != null) Hold(twin); }
            if (persons && tick % 200 == 0) { int at = dice.Next(1000); Raid(match, at); if (twin != null) Raid(twin, at); }
            if (persons && tick % 20 == 0) for (int i = 0; i < match.World.Count; i++) if (match.World.Alive[i] && match.World.HousedIn(i) >= 0) housed++;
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
        Assert.True(match.World.Tick > 1500, $"over after {match.World.Tick} ticks: nothing was tried");
        if (persons && Environment.GetEnvironmentVariable("CHAOS") != null) Console.WriteLine($"{seed} {map.Title}: {match.World.Tick} ticks, {housed} looks at a truck behind a gate, {match.World.Count} slots");
    }

    // Somebody shoots his own main building sooner or later. It stands, so that there are matches to do nonsense in.
    private static void Hold(Match match)
    {
        World world = match.World;
        for (int i = 0; i < world.Count; i++) if (world.Alive[i] && world.TypeOf(i).KeepsAlive) world.Health[i] = world.TypeOf(i).Health * 100;
    }

    // A fast one comes beside a truck of a person, so that the gate has something to do.
    private static void Raid(Match match, int one)
    {
        World world = match.World;
        int[] trucks = [.. Enumerable.Range(0, world.Count).Where(i => world.Alive[i] && world.Player[i] < 2 && world.TypeOf(i).Role == Role.GoldTruck)];
        if (trucks.Length == 0) return;
        int truck = trucks[one % trucks.Length], here = world.CellOf(truck);
        int cell = Enumerable.Range(0, 900).Select(n => here + n % 30 - 15 + (n / 30 - 15) * world.Map.Width).FirstOrDefault(c => c >= 0 && c < world.Map.Cells && world.Map.CanPark(Mover.Land, c) && world.Map.Between(c, here) > 20_000L * 20_000, -1);
        if (cell < 0) return;
        int raider = world.Add(world.Types.Find("skiff-lancer"), (byte)(1 - world.Player[truck]), cell);
        world.Give(new Command(world.Player[raider], OrderKind.Attack, here, world.IdOf(truck), [world.IdOf(raider)]));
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
        int about = One();
        // Nobody sells his main building or gives up, or the match is over after a second and nothing was tried: so it was for most seeds until January 2027.
        int[] these = [.. Enumerable.Range(0, dice.Next(7)).Select(_ => One())];
        bool Keeps(int id) => world.SlotOf(id) is >= 0 and var slot && world.TypeOf(slot).KeepsAlive;
        if (kind == OrderKind.GiveUp || kind is OrderKind.Sell or OrderKind.FoldUp && (Keeps(about) || these.Any(Keeps))) kind = OrderKind.Move;
        return new Command(player, kind, Cell(), dice.Next(4) == 0 ? -1 : about, these, dice.Next(2) == 0, dice.Next(2) == 0 ? -1 : Cell(), dice.Next(2) == 0, dice.Next(3) == 0 ? -1 : dice.Next(Catalogue.Standard.Count), dice.Next(4) == 0);
    }
}
