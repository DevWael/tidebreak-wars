using System.Diagnostics;
using Godot;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

/// <summary>
/// Proves that the days can be won, without a picture: godot --headless --path game -- --daily=366 lays out so many days and
/// asks each what a player needs. With --daily=play,FROM,STEP,DAYS computers play some of them,
/// the one in the player's place as good as the others, and with --daily=better,FROM,STEP,DAYS one level better. A step of 7 would only be Tuesdays.
/// </summary>
public static class DailyCheck
{
    public static int Run(string what)
    {
        string[] words = what.Split(',');
        return words[0] is "play" or "better" ? Play(int.Parse(words[1]), int.Parse(words[2]), int.Parse(words[3]), words[0] == "better") : Year(int.Parse(words[0]));
    }

    private static int Year(int days)
    {
        Daily[] all = [.. Enumerable.Range(0, days).Select(n => Daily.Of(Daily.First.AddDays(n)))];
        var wrong = new List<string>[days];
        Parallel.For(0, days, new ParallelOptions { MaxDegreeOfParallelism = 3 }, n => wrong[n] = Wrong(all[n]));
        for (int n = 0; n < days; n++) foreach (string line in wrong[n]) GD.Print($"FAIL {Told(all[n])}: {line}");
        foreach (Twist twist in Enum.GetValues<Twist>()) GD.Print($"{twist}: {all.Count(d => d.Twists.Contains(twist))} days");
        foreach (var group in all.GroupBy(d => d.Setup.Map)) GD.Print($"{group.Key}: {group.Count()} days");
        foreach (var group in all.GroupBy(d => d.Setup.Players[0].Country)) GD.Print($"{group.Key}: {group.Count()} days");
        int bad = wrong.Count(w => w.Count > 0);
        GD.Print($"{days} days, {bad} of them wrong, {all.Count(d => d.Twists.Length == 1)} with one special rule");
        return bad == 0 ? 0 : 1;
    }

    /// <summary>What keeps a player from winning this day. Nothing, if all is well.</summary>
    /// <param name="built">Whether to lay out the match too, which takes a second or so. Without it only what the set-up says is looked at.</param>
    public static List<string> Wrong(Daily day, bool built = true)
    {
        var wrong = new List<string>();
        MatchSetup setup = day.Setup;
        Country own = Country.Find(setup.Players[0].Country)!;
        if (day.Twists.Length is not (1 or 2) || day.Twists.Length == 2 && !Daily.Fit(day.Twists[0], day.Twists[1]) || !day.Twists.All(t => Daily.Suits(t, own))) wrong.Add("the special rules do not go together");
        if (setup.Players.Select(p => p.Country).Distinct().Count() != setup.Players.Length) wrong.Add("two have the same country");
        if (!built) return wrong;
        Match match;
        try { match = new Match(setup); } // about the harbour it throws when there is none that all reach
        catch (Exception problem) { return [.. wrong, problem.Message]; }
        World world = match.World;
        Map map = world.Map;
        int Home(int player, Mover mover) => map.Region(mover, map.Home(world.StartOf(player), mover));
        bool Near(Mover mover, int enemy) => mover == Mover.Air || Home(0, mover) == Home(enemy, mover);
        // The bases lie on land. Without a tide only the units whose ground never closes count.
        bool Goes(Mover mover) => mover switch { Mover.Land or Mover.Foot => setup.Sea != SeaSpeed.HighWater || !map.IsClosed(mover, map.Home(world.StartOf(0), mover), 0), Mover.Ship => setup.Sea != SeaSpeed.LowWater, _ => true };
        UnitType[] army = [.. Enumerable.Range(0, world.Types.Count).Where(t => match.HasBases ? match.IsFor(0, t) : Enumerable.Range(0, world.Count).Any(i => world.Alive[i] && world.Player[i] == 0 && world.Type[i] == t))
            .Select(t => world.Types[t]).Where(t => !t.IsBuilding && t.Guns.Length > 0 && t.CannotAttack != "anything on the ground")];
        foreach (int enemy in Enumerable.Range(0, setup.Players.Length).Where(p => setup.Players[p].Side != 0))
        {
            Mover[] ways = [.. army.Select(t => t.Mover).Distinct().Where(m => Goes(m) && Near(m, enemy))];
            // Ships alone take no base that lies inland.
            if (!ways.Any(m => m is Mover.Land or Mover.Foot or Mover.Hover or Mover.Air)) wrong.Add($"nothing of the player reaches the base of {setup.Players[enemy].Country}");
        }
        if (match.HasBases)
        {
            foreach (Role role in (ReadOnlySpan<Role>)[Role.Power, Role.Extractor, Role.Barracks, Role.Factory])
                if (!Enumerable.Range(0, world.Types.Count).Any(t => world.Types[t].Role == role && match.IsFor(0, t))) wrong.Add($"no {role} can be built");
            int first = ((ReadOnlySpan<Role>)[Role.Power, Role.Extractor, Role.Barracks]).ToArray().Sum(role => match.PriceOf(0, match.Own(0, role)));
            if (!setup.UnlimitedMoney && first > setup.StartMoney) wrong.Add($"the first buildings cost {first}");
        }
        return wrong;
    }

    private static int Play(int from, int step, int days, bool better)
    {
        var lines = new string[days];
        int won = 0, open = 0;
        Parallel.For(0, days, new ParallelOptions { MaxDegreeOfParallelism = 3 }, n =>
        {
            Daily day = Daily.Of(Daily.First.AddDays(from + n * step));
            long begun = Stopwatch.GetTimestamp();
            var match = new Match(day.Setup with { Players = [.. day.Setup.Players.Select((p, n) => p with { Computer = n == 0 && better && day.Level < BotLevel.Admiral ? day.Level + 1 : day.Level })] });
            while (match.Winner < 0 && match.World.Tick < 70 * 60 * Tide.TicksPerSecond) match.Step();
            if (match.Winner == 0) Interlocked.Increment(ref won);
            if (match.Winner < 0) Interlocked.Increment(ref open);
            GD.Print($"{(match.Winner == 0 ? "won " : match.Winner < 0 ? "open" : "lost")} after {match.World.Tick / 60.0 / Tide.TicksPerSecond:F1} min: {Told(day)} ({Stopwatch.GetElapsedTime(begun).TotalSeconds:F0} s)");
        });
        GD.Print($"{days} days, the computer in the place of the player won {won}, {open} open");
        return 0;
    }

    private static string Told(Daily day) => $"{day.Date:yyyy-MM-dd ddd}, {day.Setup.Map}, {string.Join(" against ", day.Setup.Players.GroupBy(p => p.Side).Select(g => string.Join("+", g.Select(p => p.Country))))}, {day.Level}, {string.Join(" and ", day.Twists)}";
}
