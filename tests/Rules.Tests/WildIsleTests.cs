using TidebreakWars.NewCoast;
using TidebreakWars.Rules;
using TidebreakWars.Saves;
using Xunit;
using Xunit.Abstractions;

namespace TidebreakWars.Rules.Tests;

/// <summary>
/// Matches against the walking island in which anything happens at any time: parts go in every order, bases fall, units, trucks, walls and wrecks lie where it
/// kneels, units and money are given, all is saved and loaded. WILD_ISLES=200 dotnet test --filter Wild_isles for more, WILD_FROM=17 for others.
/// </summary>
public class WildIsleTests(ITestOutputHelper output)
{
    private const int Second = Tide.TicksPerSecond;
    private static int Number(string name, int usual) => int.TryParse(Environment.GetEnvironmentVariable(name), out int n) ? n : usual;

    [Fact]
    public void Wild_isles_come_to_an_end_and_go_on_the_same_after_a_save()
    {
        int from = Number("WILD_FROM", 1), count = Number("WILD_ISLES", 4);
        var faults = new System.Collections.Concurrent.ConcurrentDictionary<int, string>();
        Parallel.For(from, from + count, new ParallelOptions { MaxDegreeOfParallelism = Number("WILD_BESIDE", 4) }, seed =>
        {
            var story = new List<string>();
            try { output.WriteLine($"{seed}: {Play(seed, story)}"); }
            catch (Exception problem) { faults[seed] = $"{(problem is Fault ? problem.Message : problem.ToString())}\n    {string.Join("\n    ", story.TakeLast(30))}"; }
        });
        foreach ((int seed, string fault) in faults.OrderBy(f => f.Key)) output.WriteLine($"FAULT {seed}: {fault}");
        Assert.True(faults.IsEmpty, $"{faults.Count} of {count}: {string.Join("\n", faults.OrderBy(f => f.Key).Take(5).Select(f => $"{f.Key}: {f.Value}"))}");
    }

    private sealed class Fault(string what) : Exception(what);

    private static string Play(int seed, List<string> story)
    {
        var dice = new Random(seed);
        int people = dice.Next(1, 5);
        BotLevel?[] who = [.. Enumerable.Range(0, people).Select(_ => dice.Next(4) == 0 ? (BotLevel?)null : (BotLevel)dice.Next(4))];
        var level = (BotLevel)dice.Next(4);
        MatchSetup setup = MatchSetup.AgainstIsle((ulong)seed, SkerryBay.Title, level, who) with { Landmarks = dice.Next(2) == 0, Boons = dice.Next(2) == 0, Giants = dice.Next(2) == 0, Wild = dice.Next(2) == 0, UnlimitedMoney = dice.Next(5) == 0 };
        story.Add($"{level} against {string.Join(", ", who.Select(w => w?.ToString() ?? "nobody"))}");
        var match = new Match(setup);
        MatchState state = MatchState.Begin(match);
        World world = match.World;
        Isle isle = match.Isle!;
        void Tell(string what) => story.Add($"{world.Tick / Second} s, act {isle.Act}, {isle.State} since {(world.Tick - isle.Since) / Second}: {what}");
        bool rough = dice.Next(3) == 0;     // somebody takes it apart quickly
        int saves = 0;
        while (match.Winner < 0)
        {
            int until = world.Tick + dice.Next(1, 60 * Second);
            while (world.Tick < until && match.Winner < 0) { Step(match); }
            if (match.Winner >= 0) break;
            int[] mine = [.. Enumerable.Range(0, world.Count).Where(i => world.Alive[i] && world.Player[i] < people && !world.TypeOf(i).IsOfPlace)];
            switch (dice.Next(rough ? 12 : 16))
            {
                case 0 or 1 or 10 or 11 when isle.State != IsleState.Sleeps && isle.FellAt == 0:
                    int part = dice.Next(IslePlan.Heart);
                    Tell($"loses {IslePlan.Parts[part].Kind} {part}");
                    match.LosePart(part);
                    if (isle.Act == 3 && dice.Next(3) == 0) { Tell("loses its heart"); match.LosePart(IslePlan.Heart); }
                    break;
                case 2 when dice.Next(people == 1 ? 8 : 3) == 0:
                    int poor = dice.Next(people);
                    Tell($"player {poor} loses his base");
                    foreach (int i in mine) if (world.Player[i] == poor && world.TypeOf(i).KeepsAlive) world.Remove(i, EventKind.Destroyed);
                    break;
                case 3 or 4: // somebody is below it, or on it
                    Role[] kinds = [Role.Tank, Role.Rifles, Role.Raider, Role.GoldTruck, Role.Engineer, Role.Artillery, Role.Warship, Role.Transport];
                    for (int n = dice.Next(1, 12); n > 0; n--)
                    {
                        (int x, int y) = isle.Place(dice.Next(-150_000, 150_000), dice.Next(-110_000, 110_000));
                        if (x < 0 || y < 0 || x >= world.Map.Wide * Map.CellSize || y >= world.Map.High * Map.CellSize) continue;
                        Role role = kinds[dice.Next(kinds.Length)];
                        int[] fits = [.. Enumerable.Range(0, world.Types.Count).Where(t => world.Types[t].Role == role)];
                        if (fits.Length > 0) world.Add(fits[dice.Next(fits.Length)], (byte)dice.Next(people), world.Map.CellAt(x, y));
                    }
                    Tell("units are below it");
                    break;
                case 5 when mine.Length > 0 && people > 1:
                    byte giver = (byte)dice.Next(people), to = (byte)((giver + dice.Next(1, people)) % people);
                    match.Give(new Command(giver, OrderKind.GiveUnits, -1, -1, [.. mine.Where(i => world.Player[i] == giver && match.CanBeGiven(i)).Take(dice.Next(1, 20)).Select(world.IdOf)], Type: to));
                    match.Give(new Command(giver, OrderKind.GiveMoney, dice.Next(1, 3000), -1, [], Type: to));
                    Tell($"{giver} gives to {to}");
                    break;
                case 6 when mine.Length > 0:
                    int[] some = [.. mine.Where(_ => dice.Next(5) == 0)];
                    foreach (int i in some) world.Remove(i, EventKind.Destroyed);
                    Tell($"{some.Length} are lost");
                    break;
                case 7 when mine.Length > 0: // all of a person go up on it
                    byte goes = (byte)dice.Next(people);
                    (int dx, int dy) = isle.Place(dice.Next(-60_000, 60_000), dice.Next(10_000, 45_000));
                    match.Give(new Command(goes, OrderKind.Move, world.Map.CellAt(Math.Clamp(dx, 0, world.Map.Wide * Map.CellSize - 1), Math.Clamp(dy, 0, world.Map.High * Map.CellSize - 1)), -1, [.. mine.Where(i => world.Player[i] == goes && world.Kind[i] != Mover.Fixed).Select(world.IdOf)]));
                    Tell($"all of {goes} go to it");
                    break;
                case 12 or 13 when isle.State != IsleState.Sleeps && isle.FellAt == 0 && dice.Next(8) == 0: // the last base and the heart in the same tick
                    Tell("all is lost at once");
                    foreach (int i in mine) if (world.TypeOf(i).KeepsAlive) world.Remove(i, EventKind.Destroyed);
                    match.LosePart(IslePlan.Heart);
                    while (match.Winner < 0) Step(match);
                    if (match.Winner != 0) throw new Fault("the last base and the heart fell together, and nobody has won");
                    break;
                case 8 or 9:
                    Tell("saved");
                    saves++;
                    MatchState loaded = MatchState.Load(state.Save());
                    Alike(match, loaded.Match, "at once");
                    int also = dice.Next(1, 40 * Second);
                    for (int t = 0; t < also; t++) { match.Step(); loaded.Match.Step(); }
                    Alike(match, loaded.Match, $"after {also} ticks");
                    if (dice.Next(2) == 0) { (state, match) = (loaded, loaded.Match); (world, isle) = (match.World, match.Isle!); }
                    break;
            }
        }
        return $"{level} against {people}, {world.Tick / Second / 60} minutes, winner {match.Winner}, act {isle.Act}, {isle.Gone} gone, {saves} saves";
    }

    private static void Alike(Match one, Match two, string when)
    {
        if (one.Fingerprint() != two.Fingerprint() || MatchState.Difference(one, two) != null) throw new Fault($"not the same {when}: {MatchState.Difference(one, two)}");
        if (one.World.Map.OnIsle != two.World.Map.OnIsle) throw new Fault($"another ground {when}");
    }

    private static void Step(Match match)
    {
        match.Step();
        World world = match.World;
        Isle isle = match.Isle!;
        if (world.Tick > 60 * 60 * Second) throw new Fault("after an hour there is no winner");
        if (match.Winner == match.Setup.Players[^1].Side && isle.FellAt != 0) throw new Fault("it lies in the sea and has won");
        if (world.Tick % 20 != 0 || match.Winner >= 0) return;
        if (isle.State is not (IsleState.Sleeps or IsleState.Walks or IsleState.Tramples) && isle.FellAt == 0 && world.Tick - isle.Since > Tide.Cycle) throw new Fault($"it does nothing but {isle.State} for {(world.Tick - isle.Since) / Second} s");
        if (isle.State == IsleState.Walks && world.Tick - isle.Since > 2 * Tide.Cycle) throw new Fault($"it walks for {(world.Tick - isle.Since) / Second} s, from {isle.X / 1000}, {isle.Y / 1000} to {isle.GoalX / 1000}, {isle.GoalY / 1000}");
        if (!isle.Walled && world.Map.OnIsle != null) throw new Fault("it is gone, and its ground is still there");
        if (isle.X < 0 || isle.Y < 0 || isle.X > world.Map.Wide * Map.CellSize || isle.Y > world.Map.High * Map.CellSize) throw new Fault("it has left the map");
        foreach (IsleRaider crew in match.IsleCrews) if (world.SlotOf(crew.Id) is >= 0 and var i && !world.Alive[i]) throw new Fault("a dead crew is led");
    }
}
