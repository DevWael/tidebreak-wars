using TidebreakWars.Rules;
using System.Diagnostics;
// Fingerprints of many two-sided matches on the old maps. args: minutes, short|all
int minutes = args.Length > 0 ? int.Parse(args[0]) : 8;
string[] maps = [.. MapFile.All.Where(m => m.Starts.Length == 2).Select(m => m.Title).Order(StringComparer.Ordinal)];
string[] nations = [.. Country.All.Select(c => c.Id)];
var jobs = new List<(string Name, Func<List<ulong>> Run)>();
ulong seed = 11;
foreach (string map in maps) foreach (MatchMode mode in new[] { MatchMode.Vents, MatchMode.Bases })
{
    BotLevel[] levels = [BotLevel.Easy, BotLevel.Medium, BotLevel.Hard, BotLevel.Admiral];
    int k = jobs.Count;
    string a = nations[k * 2 % nations.Length], b = nations[(k * 2 + 5) % nations.Length];
    ulong s = seed++;
    Add($"{map} {mode} duel {a}-{b}", new MatchSetup(s, [new(0, levels[k % 4], Country: a), new(1, levels[(k + 1) % 4], Country: b)], Map: map, Mode: mode));
    if (k % 4 < 2) Add($"{map} {mode} 2v1", new MatchSetup(s + 100, [new(0, BotLevel.Medium), new(1, BotLevel.Hard), new(0, BotLevel.Easy)], Map: map, Mode: mode));
}
Add("six vents", new MatchSetup(77, [new(0, BotLevel.Medium), new(1, BotLevel.Hard), new(0, BotLevel.Easy), new(1, BotLevel.Medium), new(0, BotLevel.Admiral), new(1, BotLevel.Easy)], Mode: MatchMode.Vents));
Add("four bases", new MatchSetup(78, [new(0, BotLevel.Medium), new(1, BotLevel.Hard), new(0, BotLevel.Easy), new(1, BotLevel.Medium)], Mode: MatchMode.Bases));
foreach (string map in maps) { string m = map; jobs.Add(($"{map} crowd", () => { var c = new Crowd(200, 1961, 20, new Map(m)); return Play(() => c.Step(), () => c.World.Fingerprint(), Math.Max(2, minutes / 2)); })); }
var results = new string[jobs.Count];
var watch = Stopwatch.StartNew();
Parallel.For(0, jobs.Count, new ParallelOptions { MaxDegreeOfParallelism = 3 }, n => { var t = Stopwatch.StartNew(); results[n] = jobs[n].Name + ": " + string.Join(" ", jobs[n].Run().Select(p => p.ToString("X16"))); Console.Error.WriteLine($"{t.Elapsed.TotalSeconds:F1}s {jobs[n].Name}"); });
foreach (string line in results) Console.WriteLine(line);
Console.Error.WriteLine($"{jobs.Count} matches in {watch.Elapsed.TotalSeconds:F0}s");
void Add(string name, MatchSetup setup) => jobs.Add((name, () => { var m = new Match(setup); return Play(() => m.Step(), () => m.Fingerprint(), setup.Mode == MatchMode.Bases ? minutes * 4 : minutes); }));
List<ulong> Play(Action step, Func<ulong> print, int minutes) { var list = new List<ulong>(); for (int t = 1; t <= minutes * 1200; t++) { step(); if (t % 2400 == 0) list.Add(print()); } return list; }
