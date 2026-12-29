using System.Diagnostics;
using TidebreakWars.Rules;

/// <summary>
/// Many different matches, each with its fingerprint: who makes the rules quicker without changing them runs this before and after and
/// compares the two lists. prints [minutes=6] [only=WORD] [threads=3] [times]. With times each line also says what a tick took; use threads=1 for that.
/// </summary>
internal static class Prints
{
    public static int Show(string[] words)
    {
        string? Said(string name) => words.FirstOrDefault(w => w.StartsWith(name + "="))?[(name.Length + 1)..];
        int until = int.Parse(Said("minutes") ?? "6") * 60 * Tide.TicksPerSecond;
        (string Name, Func<ulong> Play)[] all = [.. Matches(until).Where(m => Said("only") is not { } only || m.Name.Contains(only))];
        var lines = new string[all.Length];
        Parallel.For(0, all.Length, new ParallelOptions { MaxDegreeOfParallelism = int.Parse(Said("threads") ?? "3") }, n =>
        {
            long from = Stopwatch.GetTimestamp();
            lines[n] = $"{all[n].Play():X16} {all[n].Name}" + (words.Contains("times") ? $"  {Stopwatch.GetElapsedTime(from).TotalSeconds:F1} s" : "");
        });
        foreach (string line in lines) Console.WriteLine(line);
        return 0;
    }

    private static IEnumerable<(string Name, Func<ulong> Play)> Matches(int until)
    {
        yield return ("the crowd of the speed test", () =>
        {
            var crowd = new Crowd(Crowd.ProofUnits, Crowd.ProofSeed);
            for (int t = 0; t < Tide.Cycle; t++) crowd.Step();
            return crowd.World.Fingerprint();
        });
        foreach (MissionPlan plan in MissionPlan.All)
            yield return ($"mission {plan.Id}", () =>
            {
                var match = new Match(plan.Setup(BotLevel.Medium, plan.Players[0].Base ? BotLevel.Medium : null));
                var pilot = new MissionPilot(match);
                while (match.Winner < 0 && match.World.Tick < until * 3 / 2) { pilot.Think(); match.Step(); match.World.Events.Clear(); }
                return match.Fingerprint();
            });
        // Every map with another sea, weather, hour, level and kind of match each time.
        int turn = 0;
        BotLevel[] levels = [BotLevel.Medium, BotLevel.Admiral, BotLevel.Hard, BotLevel.Easy];
        string[] unions = ["usa", "russia", "china", "iran", "france", "germany", "turkey", "japan"];
        string?[] countries = [.. unions.Select(u => Country.Find(u) == null ? null : u)];
        foreach (string map in MapFile.All.Select(m => m.Title).Order(StringComparer.Ordinal))
        {
            int places = MapFile.Plan(map).Starts.Length;
            foreach (bool bases in (bool[])[true, false])
            {
                int n = turn++;
                string teams = places == 2 ? n % 4 == 0 ? "2v2" : "1v1" : (n % 6) switch { 0 => "1v1v1v1", 1 => "2v2v2", 2 => "4v4", 3 => "1v1v1v1v1v1", 4 => "1v3", _ => "2v2v2v2" };
                if (places > 2 && teams.Sum(c => char.IsDigit(c) ? c - '0' : 0) > places) teams = "1v1v1";
                MatchSetup setup = MatchSetup.Teams((ulong)(n * 7 + 3), map, teams, levels[n % 4], mode: bases ? MatchMode.Bases : MatchMode.Vents) with
                {
                    Sea = (SeaSpeed)(n / 2 % 5), Weather = (WeatherChoice)(n % 3), Hour = (DayChoice)(n % 4), UnlimitedMoney = bases && n % 4 == 0, Boons = bases && n % 6 < 4, Giants = bases && n % 8 < 6,
                    Landmarks = bases && places > 2, Harbour = bases && places > 2 && n % 4 == 2,
                };
                setup = setup.With([.. setup.Players.Select((_, p) => countries[(p + n) % countries.Length])]);
                yield return ($"{map}, {teams}, {setup.Mode}, {levels[n % 4]}, {setup.Sea}, {setup.Weather}, {setup.Hour}{(setup.UnlimitedMoney ? ", rich" : "")}", () => Play(setup, until));
            }
        }
        yield return ("six rich Admirals on Practice for eight", () => Play(MatchSetup.Teams(5, Map.PracticeEight, "1v1v1v1v1v1", BotLevel.Admiral) with { UnlimitedMoney = true }, until * 2));
        yield return ("survival on Storm Coast", () => Play(MatchSetup.Survive(4, "Storm Coast", BotLevel.Hard, BotLevel.Hard, BotLevel.Medium), until * 2));
    }

    private static ulong Play(MatchSetup setup, int until)
    {
        var match = new Match(setup);
        while (match.Winner < 0 && match.World.Tick < until) { match.Step(); match.World.Events.Clear(); }
        return match.Fingerprint();
    }
}
