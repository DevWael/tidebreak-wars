using System.Diagnostics;
using TidebreakWars.Rules;

// Runs matches without graphics.
//   dotnet run -c Release --project src/SpeedTest -- warstep WAR.json REGION win|lose|fight|show [level]   one round of a war that the game has written
//   dotnet run -c Release --project src/SpeedTest -- wholewar N LEVEL [player=LEVEL] [seed=K] [rule=best|random|first] [odds=P]   whole wars, a computer in the place of the player
//   dotnet run -c Release --project src/SpeedTest -- lasttogether N FRIENDS LEVEL [player] [seed]   the last battle of friends, a computer in the place of each
//   dotnet run -c Release --project src/SpeedTest -- crowd [units] [minutes] [replays] [buildings]   speed, and whether replays agree
//   dotnet run -c Release --project src/SpeedTest -- war [units] [minutes]                 speed while everybody fights, as many sides as the map has start places
//   dotnet run -c Release --project src/SpeedTest -- minds [units=50] [places=30] [kind=meet,hold,attack,fort] [without=Wit,Wit] [old=Wit] [new=Wit] [tanks] map="Wadden Sea,Salt Coast"     the same army on both sides, crews with
//                       all wits of World.Wits.cs against crews without them, each place both ways round. hold: the new ones stand and are attacked. attack: the other way round, fort: they attack turrets
//   dotnet run -c Release --project src/SpeedTest -- march [units=50] [trips=12] [move] [new=Wit] map="Wadden Sea,Salt Coast"     how an army arrives after a long way: when, how far apart, who is in front, and who is stuck
//   dotnet run -c Release --project src/SpeedTest -- arrive [units=25] [marches=120] [without=Wit] [old=Wit] [new=Wit] [foe=80] [apart=90] [far=600] [from=1] [threads=4] [sea=LowWater] map="Storm Coast,Great Delta"     an army that is sent far with one order against one that stands there: how far apart it arrives, and whether it wins
//   dotnet run -c Release --project src/SpeedTest -- drills [drill=gap,bridge] [unit=halberd] [n=12] [top=20] [without=Wit] [start=0] [track=FILE]     short scenes for every way of moving, the silliest first: docs/drills.md
//   dotnet run -c Release --project src/SpeedTest -- short     much is ordered and little money comes: when each thing is ready, by who gets the money first
//   dotnet run -c Release --project src/SpeedTest -- home [matches=6] [level=Easy] [minutes=6] [new=Wit] [story]     what a computer does to a player who gives no orders at all
//   dotnet run -c Release --project src/SpeedTest -- whole [matches=20] [level] [new=Wit] [old=Wit] [from=1000]     whole matches of two equal computers, the crews of one with all wits, the other's without
//   dotnet run -c Release --project src/SpeedTest -- clever [watch|duel] [matches=10] [from=1] [level=Admiral] [against=Hard] [teams=1v1] [story] [rich] [with=-1] [without=0]     what a computer loses and why, or what its thoughts (Builder.Thoughts.cs) are worth
//   dotnet run -c Release --project src/SpeedTest -- ladder [matches]                    each level against the one below, both ways round
//   dotnet run -c Release --project src/SpeedTest -- scripts [matches] [known]           each level against two simple ways to play
//   dotnet run -c Release --project src/SpeedTest -- bots [matches] [blue level] [red level] [from=1000]   computer against computer; from plays other matches than the first ones
//   dotnet run -c Release --project src/SpeedTest -- bases [matches] [blue level] [red level] [story] [pump=900] [change] [from=1000] [without=airfield,gull] [soviet=1] [rich] [wits=Wit] [less=Wit]   whole matches with bases;
//                       story prints the first one minute by minute, pump is what an extractor earns in a minute, change swaps the sides in every second match,
//                       from plays other matches than the first ones, without leaves units or buildings out, rich is unlimited money, powers are those of the commanders (countries too), wits=None lets all crews be as they were before World.Wits.cs, less=Careful takes one habit away
//   dotnet run -c Release --project src/SpeedTest -- face [matches] [level] map="Storm Coast"     what only one country has: what of it stands on the field after 5, 8 and 12 minutes
//   dotnet run -c Release --project src/SpeedTest -- sides [matches]                      what each side has and when, to find out why one wins more often
//   dotnet run -c Release --project src/SpeedTest -- duels [money] [eyes] [names ...]            every armed unit against every other for the same money, on open ground.
//                       The number is what is left of the row's money minus what is left of the column's, in percent: +60 wins clearly, 0 is even
//   dotnet run -c Release --project src/SpeedTest -- raid [money] [unit=a,b] [units=FILE] [guns=FILE]   how many seconds a main building, a factory and an extractor stand against so much money of fast vehicles, tanks or artillery
//   dotnet run -c Release --project src/SpeedTest -- countries [matches] [level] [plain] [why] [weapons=None] [only=egypt,iran] [bonuses=FILE] [units=FILE] [guns=FILE] [less=Wit]   is every country equally strong?
//                       each one plays that many matches against the others of its union, or with plain against a player without a country
//   dotnet run -c Release --project src/SpeedTest -- defences [minute=10]     what the computer of each country thinks of each defence, on the ground and against aircraft, and of each unit, from 0 to 1000
//   dotnet run -c Release --project src/SpeedTest -- check ["Wadden Sea"] [matches=40]     the rules for every map, see docs/maps.md
//   dotnet run -c Release --project src/SpeedTest -- own [FOLDER] [only=3,4] [repair] [titles]     twenty coasts as players draw them: time, length of the code, what the judge says, and pictures. See docs/own-coast.md
//   dotnet run -c Release --project src/SpeedTest -- room ["Salt Coast"]     how much room each start place has to build on, and where second bases fit
//   dotnet run -c Release --project src/SpeedTest -- economy 1v1 [matches] [level] [minutes=30] [from=1] [threads=3] [without=TYPE,TYPE] [only=vents] [rich] [story]     what each player earns and from where, and what becomes of second bases
//   dotnet run -c Release --project src/SpeedTest -- armies 2v2 [matches] [level] [minutes=60] [from=1] [threads=4] [rich] [noplaces] [nopowers] [nogiants] [nowild] [sea=Normal] [seafrom=0] [weather=None] [old] [trace] [table=FILE] [course=FILE] [vents=FILE] [half=mines|walls|houses|spies] [nospies] [nolift] [units=FILE] [guns=FILE] [bonuses=FILE] map="Storm Coast"     countries against each other,
//                       union against union: who wins, and of each type how often it is built and what it destroys for what is lost of it. table= writes a row for each player and type
//   dotnet run -c Release --project src/SpeedTest -- fair [matches=50] [Medium,Hard] [maps="Storm Coast,Salt Coast"] [out=fair.tsv] [from=1] [minutes=45] [threads=4] [only=egypt] [bonuses=FILE] [units=FILE] [guns=FILE]     the usual match on every coast of the menu,
//                       a row for each match in a file that can go on later. tools/fair.py makes the tables from it: docs/fair-countries.md
//   dotnet run -c Release --project src/SpeedTest -- slow [matches=40] [Easy,Medium] [maps="Storm Coast,Salt Coast"] [from=1] [minutes=45] [threads=4] [story]     somebody slow, one order every eight seconds and no keyboard, against a level
//   dotnet run -c Release --project src/SpeedTest -- gold [seeds=6] [story] [map="Salt Coast"]     where the gold lies, and whether it is fair
//   dotnet run -c Release --project src/SpeedTest -- houses [matches] [level] [from=1] [teams=1v1] [minutes=40] [threads=3] [map="Great Delta"]     half of the computers use houses and the others do not: who wins, and what happens in the houses
//   dotnet run -c Release --project src/SpeedTest -- circle [map="Salt Coast"]     what fits into the circle around the base building of each start place
//   dotnet run -c Release --project src/SpeedTest -- walls [map="Salt Coast"]     where the computers would build walls: the narrow places near each start place
//   dotnet run -c Release --project src/SpeedTest -- wars [wars=300]     whole wars for the coast, with dice in the place of the matches: how long they are, and that none gets stuck
//   dotnet run -c Release --project src/SpeedTest -- places [seeds=6] [story] [from=1] [map="Salt Coast"]     where the places to capture lie, and how far it is to them from each start place
//   dotnet run -c Release --project src/SpeedTest -- harbours [seeds=6] [story] [from=1] [players=2,4,8] [map="Salt Coast"]     king of the harbour: where the harbours lie, and how far each player has it to them
//   dotnet run -c Release --project src/SpeedTest -- powers [matches] [minute=14] [only=high-dam]   what each weapon of mass destruction destroys in a grown base
//   dotnet run -c Release --project src/SpeedTest -- growth [matches]                    how both sides grow minute by minute: shows why one side of a map wins too often
//   dotnet run -c Release --project src/SpeedTest -- ways [trips] [metres] [story] [from=0] map="Practice for eight"     the quick search for ways on a large map against one that looks everywhere
//   dotnet run -c Release --project src/SpeedTest -- teams 1v1v1v1 [matches] [level] [minutes=45] [vents] [story] [from=1000] [threads=1] [first=Admiral] [rich] [places] [harbour] [countries]   matches of several teams on "Practice for eight" or another large map;
//                       threads=1 is for measuring the time of a tick, more are for counting wins
//   dotnet run -c Release --project src/SpeedTest -- characters [matches] [level] [from=0] [war] [only=usa,iran] [half=without,with] [until=10,60] [minutes=60] [rich] [places] [teams=1v1] [threads=4] [table=FILE] [counters=FILE] [to=FILE] map="Storm Coast"     each country with and
//                       without the character of its commander in the same matches: a row for each, with who won and what the enemy saw. tools/characters.py reads them
//   dotnet run -c Release --project src/SpeedTest -- rivals [pairs=40] [level] [habit=air,rush,sea,walls,none] [brings=air] [sure=100] [row=10] [player=Hard] [gift=15] [only=usa,iran] [rich] [alone] [from=0] [threads=4]     what the memory of a rival is worth
//                       against somebody with a fixed habit, each match with and without it. brings: it expects something else. row: matches in a row, in which it learns. own: the own match of each rival, how long it is. See docs/rivals.md
//   dotnet run -c Release --project src/SpeedTest -- mines 1v1 [matches] [level] [minutes=45] [who=half|other|all|none] [from=1] [threads=3] [story]     what computers do with mines, and whether they win with them
//   dotnet run -c Release --project src/SpeedTest -- pairs [matches] [level] [from=1000] [known] [places] [vents] [why] [only=1-2,3-4] map="Storm Coast"     every start place against every other: is one of them too strong? why also tells what both have every three minutes
//   dotnet run -c Release --project src/SpeedTest -- rows [matches] [level] [from=1] [places] [only=1,3] map="Storm Coast"     two against two on four start places in a row, from every start place on
//   dotnet run -c Release --project src/SpeedTest -- starts 4 [matches=40] [level=Hard] [places] [harbour] [minutes=60] [from=1] [threads=4] [seats=2-4] [without=TYPE,TYPE] [out=FILE] map="Salt Coast"     what each start place is worth: 4 or 8 players each for himself, or 2v2 and 4v4.
//                       The countries take turns over the start places. Also when each is attacked first and by whom, who brings it down, and its money, army, vents and places over time. Slow sea, if sea= does not say otherwise
//   dotnet run -c Release --project src/SpeedTest -- allies 2v2 [pairs] [level] [minutes=45] [from=1] [threads=1] [story] [both] [nobody] map="Great Delta"     teams who help each other against teams who do not,
//                       each match twice with the sides changed. With both everybody helps, with nobody nobody does: to compare the time of a tick
//   dotnet run -c Release --project src/SpeedTest -- boons 1v1 [pairs] [level] [minutes=40] [from=1] [threads=3] [only=Smoke,Hold] [both|nobody|off] [story] map="Storm Coast"     computers with powers against computers without them,
//                       each match twice with the sides changed: who wins, what they earn, and how often each power is used. off: a match without powers, both and nobody: to compare the time of a tick
//   dotnet run -c Release --project src/SpeedTest -- spies 1v1 [matches] [level] [minutes=60] [who=half|all|none] [from=1] [threads=3] [story] map="Wadden Sea"     what the spies of computers steal, and whether whoever has them wins more often
//   dotnet run -c Release --project src/SpeedTest -- aids [matches] [level] [from=1] [only=Ship,All] [times=1] [set=Ship,Money] [against=Walls] [threads=3] [countries] [why] [story] [where]     the aids of the conquest: equal neighbours on the big maps, one side with an aid.
//                       from: another part of the same row of matches. times: so many of one kind. set: these together, against others or nothing. countries: both have the same one, each in turn. why: how both grow. where: only shows what stands where with three of each
//   dotnet run -c Release --project src/SpeedTest -- asked 3v3 [matches] [level] [threads=1] [story] [countries=usa,iran,...] map="Great Delta"     a person who only asks for help: how often his allies come, how soon and with how much
//   dotnet run -c Release --project src/SpeedTest -- medals [matches] [level] [from=1] [kind=bases]   can the medals be won? A computer on that level plays for the player
//   dotnet run -c Release --project src/SpeedTest -- seas        what the sea of each map is worth to a fleet: yards, width of the lanes, what guns reach from the water
//   dotnet run -c Release --project src/SpeedTest -- fleets 1v1v1v1 [matches] [level] [minutes=45] [from=1] [countries=usa,iran] [threads=3] map="Storm Coast"     what computers of both unions do at sea: yards, ships, and what those destroy
//   dotnet run -c Release --project src/SpeedTest -- seapower 8 Hard maps="Storm Coast,Salt Coast" seas=Slow,HighWater [kinds] [lift=none|half|tide|fleet|all] [teams=1v1] [from=1] [minutes=45] [threads=4]     who wins with ships: what goes into them, what they destroy, where and at which water, who sinks them. lift=none: they reach no further at high water; half: one side of each match; tide: one side does not wait for high water
//                       moments: landings at high water with ships that fire over them, for tools/look.sh
//   dotnet run -c Release --project src/SpeedTest -- bombs [matches] [level] maps="Storm Coast,Wadden Sea" [from=1] [minutes=30] [threads=4] [teams=1v1] [atonce]     when the first weapon of mass destruction falls, against the first high water after the start, and what it takes
//   dotnet run -c Release --project src/SpeedTest -- wild [matches=0] [level] map="Ember Island" [teams=1v1] [from=1] [threads=3] [table]     the wild land: each place alone, then matches with it and without it
//   dotnet run -c Release --project src/SpeedTest -- isle [matches] [level] [players=1] [of=Medium] [from=1] [threads=3] [story]     matches against the walking island: how long, who wins, what is left of it, how the acts fall
//   dotnet run -c Release --project src/SpeedTest -- giants [matches] [level] [teams=1v1] [from=1] [threads=3] [off] [story] [full]     when giants come, what becomes of them, and whether their owners win. off: the same matches without them. full: everybody has one after three minutes, and the time of a tick is measured
//   dotnet run -c Release --project src/SpeedTest -- beginner [matches=64] [level=Easy] [style=sends|hoarder] [rich] [from=1] [minutes=30] [threads=2] [story] map="White Sea"     somebody who plays for the first time: whether he wins, and what his army dies of
//   dotnet run -c Release --project src/SpeedTest -- talk [matches] [vents] [story]        what the enemy commanders say and when; story prints every line
//   dotnet run -c Release --project src/SpeedTest -- saves [matches=8] [minutes=5] [late=20] [from=0]   matches with everything drawn by chance, saved at some moment, loaded and played on beside the one that was never saved
//   dotnet run -c Release --project src/SpeedTest -- prints [minutes=6] [only=WORD] [threads=3] [times]   48 different matches, each with its fingerprint: run it before and after a change that should change nothing, and compare
//   dotnet run -c Release --project src/SpeedTest -- rhythm [from=5] [to=20] [seed=3] [most=10] [poor]   the longest single ticks of the owner's match, what each was made of, and whether they come in a rhythm
//   dotnet run -c Release --project src/SpeedTest -- ticks [minutes=15] [seed=5] [teams=1v1v1v1v1v1] [nospies]   the heaviest match we know, half minute by half minute: six rich Admirals on the map for eight
//   dotnet run -c Release --project src/SpeedTest -- begins [teams=1v1v1v1v1v1v1v1] [level=Hard] [times=5] [hold] map="Storm Coast"   how long a match takes to begin when its land is ready
//   dotnet run -c Release --project src/SpeedTest -- hunt [matches=20] [minutes=60] [from=0] [threads=3] [seconds=600] [only=17] [once] [story] [kind=bases|survival|mission|vents|harbour|wild|giants] [less=Stuck]   looks for faults: matches with everything
//                       drawn by chance, rules that always hold, a save in the middle of each and a replay of each third. once leaves save and replay out. See docs/hunt.md
//   dotnet run -c Release --project src/SpeedTest -- replays [teams=1v1] [level] [minutes=30] [from=1] map="Great Delta"     a match, and the same from its replay: whether it is the same, how large it is, how long everything takes
//   dotnet run -c Release --project src/SpeedTest -- waves [matches] [level of the waves] [level of the player] [friend=Medium] [people=3] [rich] [places] [story] [most=20] [from=1] map="Storm Coast"     survival with a computer in the place of the player
//   dotnet run -c Release --project src/SpeedTest -- upgrades [count=20] [worth=8000] [only=arc-rounds,fire-shells] [threads=3] [from=1]     an army with an upgrade against one with more units for the same money
//   dotnet run -c Release --project src/SpeedTest -- upgrades matches [count=20] [level=Medium] [only=usa,iran] [threads=3] [from=1]     whole matches of two equal computers, of which one buys upgrades: who wins, what is bought and when
//   dotnet run -c Release --project src/SpeedTest -- story FOLDER     what the story says about each tape of a folder: when it turned, the fights, the attacks. For tools/story_sheet.py
//   dotnet run -c Release --project src/SpeedTest -- music [1v1] [level] [minutes=45] [from=1] [bars] [vents|survival|harbour] [giants] [speed=1] [line=FILE] map="Storm Coast"     the line of the music over a match: what plays when, and why. See docs/battle-music.md
// armies, countries and characters play the usual match of the game (slow sea, weather, powers, giants, places): only what is said differs. See Usual.cs.
// Add map="White Sea" to play on another map than Wadden Sea, and sea=Slow, VerySlow, LowWater or HighWater for another tide (medals, talk, bots, bases, sides, scripts, countries, check, teams).
// weather=Often or Sometimes brings fog, rain, snow and sand (teams, bases, countries, bots, ladder). skyless=half lets half of the computers not look at it, skyless=other the other half of
// the same matches (teams, bases): always play both. threads=2 leaves the other processors alone.
string? named = args.FirstOrDefault(a => a.StartsWith("map="))?[4..];
string map = named ?? Map.WaddenSea;
SeaSpeed sea = Enum.Parse<SeaSpeed>(args.FirstOrDefault(a => a.StartsWith("sea="))?[4..] ?? "Normal", true);
// day=Dusk, Night or Changing: another time of day, in the same modes. skyless= counts for it too.
DayChoice day = Enum.Parse<DayChoice>(args.FirstOrDefault(a => a.StartsWith("day="))?[4..] ?? "Day", true);
WeatherChoice weather = Enum.Parse<WeatherChoice>(args.FirstOrDefault(a => a.StartsWith("weather="))?[8..] ?? "None", true);
// Half of the computers do not look at the sky: skyless=half, and skyless=other for the same matches with the sides changed.
string? skyless = args.FirstOrDefault(a => a.StartsWith("skyless="))?[8..];
if (skyless != null) Builder.Skyless = (match, player) => skyless == "all" || IsSkyless(match.Setup, match.Setup.Players[player].Side);
// characters=none: every computer fights as before there were characters. characters=FILE: another table than that of the game. In all modes but "characters", which has table=.
string? characters = args.FirstOrDefault(a => a.StartsWith("characters="))?[11..];
if (characters != null && (characters == "none" ? [] : Character.Read(File.ReadAllText(characters))) is var others) Builder.CharacterFor = (match, player) => Character.In(others, match.Setup.Players[player]);
args = [.. args.Where(a => !a.StartsWith("map=") && !a.StartsWith("characters=") && !a.StartsWith("sea=") && !a.StartsWith("weather=") && !a.StartsWith("day=") && !a.StartsWith("skyless="))];
Match.AtOnce = args.Contains("atonce"); // the first weapon of mass destruction does not wait for the end of the high water
args = [.. args.Where(a => a != "atonce")];
string mode = args.Length > 0 ? args[0] : "crowd";
// Every mode that plays with computers says in its first line what match that is, and whether it is the usual one.
var habits = Builder.CharacterFor;
Builder.CharacterFor = (match, player) => { Usual.Note(match.Setup); return habits?.Invoke(match, player); };
int Number(int index, int normal) => args.Length > index ? int.Parse(args[index]) : normal;
var parallel = new ParallelOptions { MaxDegreeOfParallelism = int.Parse(args.FirstOrDefault(a => a.StartsWith("threads="))?[8..] ?? $"{Math.Max(1, Environment.ProcessorCount - 1)}") };
if (mode == "ways") return Ways.Show(map, Number(1, 40), args.Length > 2 && int.TryParse(args[2], out int metres) ? metres : 600, args.Contains("story"), ulong.Parse(args.FirstOrDefault(a => a.StartsWith("from="))?[5..] ?? "0"), sea);
if (mode == "isle") return IsleCheck.Run([.. args.Skip(1)]);
if (mode == "own") return OwnCheck.Run([.. args.Skip(1)]);
if (mode == "check") return MapCheck.All(args.Skip(1).FirstOrDefault(a => !a.StartsWith("matches=")), int.Parse(args.FirstOrDefault(a => a.StartsWith("matches="))?[8..] ?? "0"), sea);
if (mode == "replays") return ReplayCheck.Run(args.Length > 1 ? args[1] : "1v1", map, int.Parse(args.FirstOrDefault(a => a.StartsWith("minutes="))?[8..] ?? "30"), Level(2), ulong.Parse(args.FirstOrDefault(a => a.StartsWith("from="))?[5..] ?? "1"));
if (mode == "film") return FilmCheck.Run(args.Length > 1 ? args[1] : "1v1", named ?? "Storm Coast", int.Parse(args.FirstOrDefault(a => a.StartsWith("minutes="))?[8..] ?? "45"), Level(2), ulong.Parse(args.FirstOrDefault(a => a.StartsWith("from="))?[5..] ?? "1"), sea, args);
if (mode == "story") return StoryCheck.Run(args[1], parallel, args.Contains("back"));
if (mode == "trailer") return TrailerCheck.Run(args.Length > 1 ? args[1] : "1v1", named ?? "Storm Coast", int.Parse(args.FirstOrDefault(a => a.StartsWith("minutes="))?[8..] ?? "30"), Level(2), ulong.Parse(args.FirstOrDefault(a => a.StartsWith("from="))?[5..] ?? "1"), sea, args);
if (mode == "music") return MusicCheck.Run(args.Length > 1 ? args[1] : "1v1", named ?? "Storm Coast", int.Parse(args.FirstOrDefault(a => a.StartsWith("minutes="))?[8..] ?? "45"), Level(2), ulong.Parse(args.FirstOrDefault(a => a.StartsWith("from="))?[5..] ?? "1"), sea, day, args);
if (mode == "harbours") return HarbourCheck.Show(named, Number(1, 6), ulong.Parse(args.FirstOrDefault(a => a.StartsWith("from="))?[5..] ?? "1"), args.Contains("story"), Environment.GetCommandLineArgs().Any(a => a.StartsWith("sea=")) ? sea : null);
if (mode == "tr") { SeenDrill.Run(args[1], WitsOf("without", Wit.None), (w, u) => { if (w.Tick % 200 == 0 && u.Count > 20) Console.WriteLine($"{w.Tick / 20} {w.Map.Clock.Phase(w.Tick)} " + string.Join(" ", u.Select(i => w.Alive[i] ? $"{w.CellOf(i) % w.Map.Width},{w.CellOf(i) / w.Map.Width}{(w.IsMoving(i) ? "m" : "")}{w.Order[i].ToString()[..1]}" : "-"))); }); return 0; }
if (mode == "seen") { foreach (SeenResult one in SeenDrill.RunAll(args.FirstOrDefault(a => a.StartsWith("drill="))?[6..].Split(',') is { } seen ? d => seen.Contains(d) : null, WitsOf("without", Wit.None))) Console.WriteLine(one); return 0; }
if (mode == "rest") return Rest.Show(named ?? "Storm Coast", args[1..], WitsOf("without", Wit.None));
if (mode == "parks") { List<ParkResult> parks = ParkDrill.RunAll(args.FirstOrDefault(a => a.StartsWith("drill="))?[6..].Split(',') is { } some ? d => some.Contains(d) : null, WitsOf("without", Wit.None)); Console.WriteLine(ParkResult.Head); foreach (ParkResult one in parks) Console.WriteLine(one); return 0; }
if (mode == "duties") { List<DutyResult> duties = OrderDrill.RunAll((d, u) => (args.FirstOrDefault(a => a.StartsWith("order="))?[6..].Split(',').Contains(d) ?? true) && (args.FirstOrDefault(a => a.StartsWith("unit="))?[5..].Split(',').Contains(u) ?? true), WitsOf("without", Wit.None)); Console.WriteLine(DutyResult.Head); foreach (DutyResult one in duties) Console.WriteLine(one); Console.WriteLine($"{duties.Count} orders, silly points {duties.Sum(d => d.Silly):F0}, failed {duties.Sum(d => d.Failed)}, print {duties.OrderBy(r => (r.Order, r.Who)).Aggregate(0UL, (sum, r) => sum * 1099511628211UL ^ r.Print):X16}"); return 0; }
AbilityDrill.Without = mode == "abilities" ? WitsOf("without", Wit.None) : Wit.None;
if (mode == "abilities" && args.Contains("count")) return AbilityCount.Show((named ?? "Storm Coast,Great Delta").Split(','), Number(2, 10), Level(3), args);
if (mode == "abilities" && args.Contains("played")) return AbilityDrill.Played(Number(2, 10), Number(3, 25));
if (mode == "abilities") { List<Promise> all = AbilityDrill.RunAll(args.FirstOrDefault(a => a.StartsWith("only="))?[5..]); foreach (Promise one in all) Console.WriteLine(one); Console.WriteLine($"{all.Count} promises, {all.Count(p => !p.Holds)} not kept"); return 0; }
if (mode == "drills") return DrillShow.Show(args[1..]);
if (mode == "prints") return Prints.Show(args[1..]);
if (mode == "ticks") return Ticks.Show(args[1..]);
if (mode == "peaks") return Peaks.Run(args[1..]);
if (mode == "rhythm") return Rhythm.Show(args[1..]);
if (mode == "begins") return Begins.Show(args[1..]);
if (mode == "seas") return SeaCheck.All(named);
if (mode == "places") return PlaceCheck.Show(named, Number(1, 6), ulong.Parse(args.FirstOrDefault(a => a.StartsWith("from="))?[5..] ?? "1"), args.Contains("story"), sea);
if (mode == "houses") return HouseCheck.Show(named ?? "Great Delta", Number(1, 6), Level(2), args);
if (mode == "shores") return LandingCheck.Shores();
if (mode == "landings") return LandingCheck.Show(named ?? "Wadden Sea", Number(1, 6), Level(2), sea, args);
if (mode == "room") { Room.Show(args.Skip(1).FirstOrDefault()); return 0; }
if (mode == "economy") return Economy.Show(named ?? "Great Delta", args.Length > 1 ? args[1] : "1v1", Number(2, 6), Level(3), args);
if (mode == "fronts" && args.Length > 1 && args[1] == "arrive") return Fronts.Arrive(named ?? "Storm Coast", Number(2, 7), Level(3), args);
if (mode == "fronts" && args.Contains("helps")) return Fronts.Helps(args);
if (mode == "fronts") return Fronts.Show(Number(1, 12000), args[1..]);
if (mode == "armies") return Armies.Show(named ?? "Great Delta", args.Length > 1 ? args[1] : "1v1", Number(2, 12), Level(3), args);
if (mode == "fair")
{
    string Said(string name, string normal) => args.FirstOrDefault(a => a.StartsWith(name + "="))?[(name.Length + 1)..] ?? normal;
    return FairCount.Show(Number(1, 50), [.. (args.Length > 2 && !args[2].Contains('=') ? args[2] : "Medium,Hard").Split(',').Select(l => Enum.Parse<BotLevel>(l, true))], Said("maps", string.Join(',', UsualSeats.Pairs.Keys)).Split(','), Said("out", "fair.tsv"), args);
}
if (mode == "slow")
{
    string Said(string name, string normal) => args.FirstOrDefault(a => a.StartsWith(name + "="))?[(name.Length + 1)..] ?? normal;
    return SlowHand.Show(Number(1, 40), [.. (args.Length > 2 && !args[2].Contains('=') ? args[2] : "Easy,Medium").Split(',').Select(l => Enum.Parse<BotLevel>(l, true))], Said("maps", string.Join(',', UsualSeats.Pairs.Keys)).Split(','), args);
}
if (mode == "spots") return Spots.Show(named ?? "Ember Island", Number(1, 1) - 1, int.Parse(args.FirstOrDefault(a => a.StartsWith("near="))?[5..] ?? "140"), int.Parse(args.FirstOrDefault(a => a.StartsWith("far="))?[4..] ?? "330"), args.Contains("floods"));
if (mode == "gold") return GoldCheck.Show(named, Number(1, 6), args.Contains("story"));
if (mode == "walls") { WallCheck.Show(named); return 0; }
if (mode == "circle") return Room.Circle(named);
if (mode == "talk") return TalkCheck.Show(Number(1, 40), map, sea, !args.Contains("vents"), args.Contains("story"), parallel);
if (mode == "teams")
{
    string Word(string name, string normal) => args.FirstOrDefault(a => a.StartsWith(name + "="))?[(name.Length + 1)..] ?? normal;
    return Teams.Show(named ?? Map.PracticeEight, args.Length > 1 ? args[1] : "1v1v1v1", Number(2, 1), Level(3), int.Parse(Word("minutes", "45")), args.Contains("vents") ? MatchMode.Vents : MatchMode.Bases, args.Contains("story"), ulong.Parse(Word("from", "1")), int.Parse(Word("threads", "1")), sea, weather, day, skyless is "half" or "other" ? IsSkyless : null);
}
if (mode == "starts")
{
    string? Said(string name) => args.FirstOrDefault(a => a.StartsWith(name + "="))?[(name.Length + 1)..];
    return StartCheck.Show(named ?? "Storm Coast", args.Length > 1 ? args[1] : "4", Number(2, 40), args.Length > 3 && Enum.TryParse(args[3], true, out BotLevel strong) ? strong : BotLevel.Hard, int.Parse(Said("minutes") ?? "60"), Environment.GetCommandLineArgs().Any(a => a.StartsWith("sea=")) ? sea : SeaSpeed.Slow, args.Contains("places"), ulong.Parse(Said("from") ?? "1"), int.Parse(Said("threads") ?? "4"), Said("out"), Said("seats")?.Split('-').Select(n => int.Parse(n) - 1).ToArray(), Said("without")?.Split(','), args.Contains("harbour"));
}
if (mode == "mines")
{
    string Word(string name, string normal) => args.FirstOrDefault(a => a.StartsWith(name + "="))?[(name.Length + 1)..] ?? normal;
    return MineCheck.Show(named ?? "Storm Coast", args.Length > 1 ? args[1] : "1v1", Number(2, 6), Level(3), int.Parse(Word("minutes", "45")), Word("who", "half"), ulong.Parse(Word("from", "1")), int.Parse(Word("threads", "3")), sea, args.Contains("story"));
}
if (mode == "spies")
{
    string Word(string name, string normal) => args.FirstOrDefault(a => a.StartsWith(name + "="))?[(name.Length + 1)..] ?? normal;
    return SpyCheck.Show(named ?? "Wadden Sea", args.Length > 1 ? args[1] : "1v1", Number(2, 40), Level(3), int.Parse(Word("minutes", "60")), Word("who", "half"), ulong.Parse(Word("from", "1")), int.Parse(Word("threads", "3")), args.Contains("story"));
}
if (mode == "aids") return AidCheck.Show(named, sea, args);
if (mode == "boons") return BoonCheck.Show(named ?? "Storm Coast", args.Length > 1 ? args[1] : "1v1", Number(2, 6), Level(3), sea, args);
if (mode == "upgrades")
{
    string? Word(string name) => args.FirstOrDefault(a => a.StartsWith(name + "="))?[(name.Length + 1)..];
    int threads = int.Parse(Word("threads") ?? "3");
    ulong from = ulong.Parse(Word("from") ?? "1");
    return args.Contains("matches") ? UpgradeCheck.Matches(map, int.Parse(Word("count") ?? "20"), Enum.Parse<BotLevel>(Word("level") ?? "Medium", true), Word("only"), from, threads, sea)
        : UpgradeCheck.Fights(int.Parse(Word("count") ?? "20"), int.Parse(Word("worth") ?? "8000"), Word("only"), map, threads, from);
}
if (mode == "asked") return Allies.Asked(named ?? "Great Delta", args.Length > 1 ? args[1] : "2v2", Number(2, 4), Level(3), args);
if (mode == "allies") return Allies.Show(named ?? "Great Delta", args.Length > 1 ? args[1] : "2v2", Number(2, 4), Level(3), args);
if (mode == "rivals") return Rivals.Show(map, Number(1, 40), Level(2), sea, args);
if (mode == "clever") return Clever.Run(map, args);
if (mode == "middle") return Middle.Show(named ?? "Storm Coast", sea, args.Length > 1 ? args[1] : "1v1", Number(2, 6), Level(3), args);
if (mode == "face") return OwnFace.Show(map, Level(2), Number(1, 10), sea);
if (mode == "characters") return Characters.Show(map, Level(2), Number(1, 20), sea, args);
if (mode == "fleets")
{
    string? Said(string name) => args.FirstOrDefault(a => a.StartsWith(name + "="))?[(name.Length + 1)..];
    return FleetCheck.Show(named ?? "Storm Coast", args.Length > 1 ? args[1] : "1v1v1v1", Number(2, 4), Level(3), int.Parse(Said("minutes") ?? "45"), ulong.Parse(Said("from") ?? "1"), sea, Said("countries")?.Split(',') ?? [], int.Parse(Said("threads") ?? "3"));
}
if (mode == "bombs")
{
    string? Said(string name) => args.FirstOrDefault(a => a.StartsWith(name + "="))?[(name.Length + 1)..];
    return Bombs.Show(Number(1, 24), Level(2), Said("maps")?.Split(',') ?? ["Storm Coast", "Salt Coast", "Northern Fjords", "Wadden Sea", "White Sea", "Strait of Malacca"], Said("teams") ?? "1v1", ulong.Parse(Said("from") ?? "1"), int.Parse(Said("minutes") ?? "30"), int.Parse(Said("threads") ?? "4"));
}
if (mode == "seapower") // seapower 10 Hard map="Wadden Sea,Storm Coast" seas=Slow,HighWater kinds
{
    string? Said(string name) => args.FirstOrDefault(a => a.StartsWith(name + "="))?[(name.Length + 1)..];
    if (args.Contains("moments")) return SeaMoments.Show(Said("maps")?.Split(',') ?? ["Wadden Sea"], [.. (Said("seas") ?? "Slow").Split(',').Select(s => Enum.Parse<SeaSpeed>(s, true))], Number(1, 12), Level(2), int.Parse(Said("minutes") ?? "30"), ulong.Parse(Said("from") ?? "1"), int.Parse(Said("threads") ?? "4"), Said("teams") ?? "1v1");
    return SeaPower.Show(Said("maps")?.Split(',') ?? ["Wadden Sea", "Storm Coast", "Salt Coast", "Northern Fjords", "Strait of Malacca"], [.. (Said("seas") ?? "Normal,Slow,VerySlow,LowWater,HighWater").Split(',').Select(s => Enum.Parse<SeaSpeed>(s, true))], Number(1, 4), Level(2), int.Parse(Said("minutes") ?? "45"), ulong.Parse(Said("from") ?? "1"), int.Parse(Said("threads") ?? "4"), Said("teams") ?? "1v1", args.Contains("kinds"), Said("lift"));
}
if (mode == "together") return WarTogether.Show(args);
if (mode == "warstep") return WholeWar.Step(args[1..]);
if (mode == "wholewar") return WholeWar.Whole(args[1..]);
if (mode == "lastfleet") return LastFleet.Run(args[1..]);
if (mode == "lasttogether") return LastTogether.Run(args[1..]);
if (mode == "wars") { WarCheck.Run(Number(1, 300)); return 0; }
if (mode == "hunt") return Hunt.Run(args[1..]) == 0 ? 0 : 1;
if (mode == "ferries") return Ferries.Run(args[1..]) == 0 ? 0 : 1;
if (mode == "missions") { Missions.Run(args[1..]); return 0; }
if (mode == "pace") { Pace.Run(args[1..]); return 0; }
if (mode == "ground") return Ground.Show(args[1..]);
if (mode == "sharp") { Sharp.Run(args[1..]); return 0; }
if (mode == "waves")
{
    string? Said(string name) => args.FirstOrDefault(a => a.StartsWith(name + "="))?[(name.Length + 1)..];
    return Waves.Show(named ?? "Storm Coast", Number(1, 6), Level(2), Level(3), Said("friend") is { } ally ? Enum.Parse<BotLevel>(ally, true) : null, int.Parse(Said("people") ?? "1"), args.Contains("rich"), args.Contains("places"), args.Contains("story"), int.Parse(Said("most") ?? "40"), ulong.Parse(Said("from") ?? "1"), sea, parallel);
}
if (mode == "pairs") return Teams.Pairs(map, Number(1, 20), args.Length > 2 && Enum.TryParse(args[2], true, out BotLevel each) ? each : BotLevel.Medium, ulong.Parse(args.FirstOrDefault(a => a.StartsWith("from="))?[5..] ?? "1"), args.Contains("known"), args.FirstOrDefault(a => a.StartsWith("only="))?[5..], sea);
if (mode == "rows") return Teams.Rows(map, Number(1, 12), args.Length > 2 && Enum.TryParse(args[2], true, out BotLevel all) ? all : BotLevel.Medium, ulong.Parse(args.FirstOrDefault(a => a.StartsWith("from="))?[5..] ?? "1"), args.FirstOrDefault(a => a.StartsWith("only="))?[5..], sea);
if (mode == "saves") return SaveCheck.Run(Number(1, 8), Number(2, 5), Number(3, 20), Number(4, 0));
if (mode == "sides") return Sides(Number(1, 60));
if (mode == "growth") return Growth.Show(map, Number(1, 40));
if (mode == "duels") return Duels(Number(1, 4000), [.. args.Skip(2).Where(a => a != "eyes")], args.Contains("eyes"));
if (mode == "raid") return Raid.Run(Number(1, 5000), args.FirstOrDefault(a => a.StartsWith("unit="))?[5..].Split(',') ?? [], new Catalogue(args.FirstOrDefault(a => a.StartsWith("units=")) is { } tried ? File.ReadAllText(tried[6..]) : Catalogue.BuiltIn("units.csv"), Catalogue.BuiltIn("damage.csv"), args.FirstOrDefault(a => a.StartsWith("guns=")) is { } tried2 ? File.ReadAllText(tried2[5..]) : null));
if (mode == "minds") return Minds.Show(Number(1, 50), Number(2, 30), [.. map.Split(',')], args.FirstOrDefault(a => a.StartsWith("kind="))?[5..].Split(',') ?? Minds.Kinds,
    WitsOf("new", Wit.All) & ~WitsOf("without", Wit.None), WitsOf("old", Wit.None), ulong.Parse(args.FirstOrDefault(a => a.StartsWith("from="))?[5..] ?? "1"), int.Parse(args.FirstOrDefault(a => a.StartsWith("threads="))?[8..] ?? "3"), args.Contains("tanks"));
if (mode == "short") return Short.Show(args);
if (mode == "arrive" && args.Contains("obey")) return Arrive.Obey(int.Parse(args.FirstOrDefault(a => a.StartsWith("units="))?[6..] ?? "12"), [.. map.Split(',')], args);
if (mode == "arrive") return Arrive.Show(Number(1, 25), Number(2, 120), [.. map.Split(',')], sea, WitsOf("new", Wit.All) & ~WitsOf("without", Wit.None), WitsOf("old", Wit.All), ulong.Parse(args.FirstOrDefault(a => a.StartsWith("from="))?[5..] ?? "1"), int.Parse(args.FirstOrDefault(a => a.StartsWith("threads="))?[8..] ?? "4"), args);
if (mode == "home") return Minds.Home(map, Number(1, 6), args.Length > 2 ? Enum.Parse<BotLevel>(args[2], true) : BotLevel.Easy, WitsOf("new", Wit.All) & ~WitsOf("without", Wit.None), Number(3, 6), args.Contains("story"));
if (mode == "beginner") return Beginner.Show(Number(1, 64), args.Length > 2 && Enum.TryParse(args[2], true, out BotLevel against) ? against : BotLevel.Easy, named, sea, args);
if (mode == "whole") return Minds.Whole(map, Number(1, 20), args.Length > 2 ? Enum.Parse<BotLevel>(args[2], true) : BotLevel.Medium, WitsOf("new", Wit.All) & ~WitsOf("without", Wit.None), WitsOf("old", Wit.None), ulong.Parse(args.FirstOrDefault(a => a.StartsWith("from="))?[5..] ?? "1000"));
if (mode == "march") return Minds.March(Number(1, 50), Number(2, 12), [.. map.Split(',')], WitsOf("new", Wit.All) & ~WitsOf("without", Wit.None), args.Contains("move") ? OrderKind.Move : OrderKind.AttackMove, 3);
if (mode == "war") return War(Number(1, 300), Number(2, 3));
if (mode == "scripts") return Scripts(Number(1, 20), args.Contains("known"));
if (mode == "ladder") return Ladder(Number(1, 20));
if (mode == "powers") return Powers(Number(1, 12));
if (mode == "countries") return Countries(Number(1, 40), Level(2));
if (mode == "defences") return Defences(Number(1, 10));
if (mode == "medals") return MedalCheck.All(Number(1, 10), ulong.Parse(args.FirstOrDefault(a => a.StartsWith("from="))?[5..] ?? "1"), map, sea, args.FirstOrDefault(a => a.StartsWith("kind="))?[5..] ?? "", args.Length > 2 && Enum.TryParse(args[2], true, out BotLevel player) ? player : BotLevel.Admiral, parallel);
if (mode == "wild") return WildCheck.Show(map, Number(1, 0), Level(2), args.FirstOrDefault(a => a.StartsWith("teams="))?[6..] ?? "1v1", sea, ulong.Parse(args.FirstOrDefault(a => a.StartsWith("from="))?[5..] ?? "1"), args.Contains("table"), new() { MaxDegreeOfParallelism = int.Parse(args.FirstOrDefault(a => a.StartsWith("threads="))?[8..] ?? "3") });
if (mode == "giants") return GiantCheck.Show(map, Number(1, 6), Level(2), args.FirstOrDefault(a => a.StartsWith("teams="))?[6..] ?? "1v1", sea, ulong.Parse(args.FirstOrDefault(a => a.StartsWith("from="))?[5..] ?? "1"), args.Contains("off"), args.Contains("story"), args.Contains("full"), parallel);
if (mode == "largest") return Largest.Show(map, Number(1, 6), Level(2), args.FirstOrDefault(a => a.StartsWith("teams="))?[6..] ?? "1v1", ulong.Parse(args.FirstOrDefault(a => a.StartsWith("from="))?[5..] ?? "1"), args.Contains("story"), parallel);
if (mode == "bases") return Bases(Number(1, 12), Level(2), Level(3), args.Contains("story"));
return mode == "bots" ? Bots(Number(1, 20), Level(2), Level(3)) : Crowds(Number(1, 300), Number(2, 20), Number(3, 10), Number(4, 0));

bool IsSkyless(MatchSetup setup, int side) => skyless != "all" && side % 2 == (int)((setup.Seed + (skyless == "other" ? 1UL : 0)) % 2);

BotLevel Level(int index) => args.Length > index ? Enum.Parse<BotLevel>(args[index], true) : BotLevel.Medium;

int Crowds(int units, int minutes, int replays, int buildings)
{
    int ticks = minutes * 60 * Tide.TicksPerSecond;
    var results = new (Crowd Crowd, double[] Times, int Searches, int LongestQueue)[replays];
    // The first match runs alone, so its timing is not disturbed. The replays then share the processor.
    results[0] = Play();
    Parallel.For(1, replays, parallel, r => results[r] = Play());
    var first = results[0];
    World world = first.Crowd.World;
    ulong print = world.Fingerprint();
    double[] sorted = [.. first.Times.Order()];
    Console.WriteLine($"{units} units, {first.Crowd.Buildings} buildings, {minutes} minute match, {replays} replays");
    Console.WriteLine($"  time per tick      average {sorted.Average():F2} ms, 99% under {sorted[(int)(ticks * 0.99)]:F2} ms, worst {sorted[^1]:F2} ms (limit 50 ms)");
    Console.WriteLine($"  path searches      {first.Searches} ({(double)first.Searches / ticks:F1} a tick), longest queue {first.LongestQueue}");
    Console.WriteLine($"  caught by water    {100.0 * world.CaughtByWater / world.UnitTicks:F3}% of unit time");
    Console.WriteLine($"  stuck              {100.0 * world.Stuck / world.UnitTicks:F3}% of unit time");
    Console.WriteLine($"  hulls overlap      {world.Overlap / world.UnitTicks} mm on average");
    Console.WriteLine($"  orders finished    {100.0 * world.OrdersDone / first.Crowd.OrdersGiven:F0}% of {first.Crowd.OrdersGiven}");
    int same = results.Count(r => r.Crowd.World.Fingerprint() == print);
    Console.WriteLine($"  same result        {same} of {replays} replays, fingerprint {print:X16}");
    return same == replays ? 0 : 1;

    (Crowd, double[], int, int) Play()
    {
        var crowd = new Crowd(units, 1961, buildings, new Map(map));
        var times = new double[ticks];
        int searches = 0, longest = 0;
        for (int t = 0; t < ticks; t++)
        {
            long start = Stopwatch.GetTimestamp();
            crowd.Step();
            times[t] = Stopwatch.GetElapsedTime(start).TotalMilliseconds;
            searches += crowd.World.Searches;
            longest = Math.Max(longest, crowd.World.Waiting);
        }
        return (crowd, times, searches, longest);
    }
}

int Duels(int money, string[] only, bool eyes)
{
    Catalogue types = Catalogue.Standard;
    UnitType[] all = [.. types.All.Where(t => !t.IsBuilding && t.Damage > 0 && (only.Length == 0 || only.Contains(t.Id)))];
    var result = new int[all.Length, all.Length];
    Parallel.For(0, all.Length * all.Length, parallel, at =>
    {
        (UnitType row, UnitType column) = (all[at / all.Length], all[at % all.Length]);
        if (row == column || types.GunFor(row.Index, column.Index) == null && types.GunFor(column.Index, row.Index) == null) return;
        int sum = 0;
        for (int round = 0; round < 6; round++) sum += Fight(row, column, (ulong)round + 1, round % 2 == 1);
        result[at / all.Length, at % all.Length] = sum / 6;
    });
    string Short(UnitType t) => t.Id.Length > 6 ? t.Id[..6] : t.Id;
    Console.WriteLine($"{"",-16}" + string.Concat(all.Select(t => $"{Short(t),7}")));
    for (int r = 0; r < all.Length; r++)
        Console.WriteLine($"{all[r].Id,-16}" + string.Concat(Enumerable.Range(0, all.Length).Select(c => r == c || types.GunFor(all[r].Index, all[c].Index) == null && types.GunFor(all[c].Index, all[r].Index) == null ? "      ." : $"{result[r, c],7}")));
    return 0;

    int Fight(UnitType row, UnitType column, ulong seed, bool turned)
    {
        // Ships need water and tanks need sand: with ships it is Flood and the others stand on the shore.
        bool ships = row.Mover == Mover.Ship || column.Mover == Mover.Ship;
        var world = new World(seed, 80, WorldSettings.WithBases);
        if (ships) while (world.Tick < Tide.FloodAt + 100) world.Step();
        UnitType[] sides = turned ? [column, row] : [row, column];
        for (byte player = 0; player < 2; player++)
            for (int n = 0, count = Math.Max(1, (money + sides[player].Cost / 2) / sides[player].Cost); n < count; n++)
            {
                bool swims = sides[player].Mover is Mover.Ship or Mover.Hover or Mover.Air;
                int x = !ships ? 112 + (player == 0 ? -20 : 20) : swims ? 116 : 84, y = (ships ? 60 : 100) + (n - count / 2) * 3;
                world.Add(sides[player].Index, player, y * world.Map.Width + (ships && sides[0].Mover == sides[1].Mover ? 116 + (player == 0 ? -18 : 18) : x));
            }
        for (int i = 0; i < world.Count; i++) world.Auto[i] = true;
        int[] start = [Worth(0), Worth(1)];
        if (eyes) world.OpenEyes(mapKnown: true, light: false); // each side only shoots at what it sees, which matters for whoever hides
        for (int t = 0; t < 90 * Tide.TicksPerSecond && Worth(0) > 0 && Worth(1) > 0; t++)
        {
            if (t % 100 == 0)
                for (byte player = 0; player < 2; player++)
                {
                    int[] own = [.. Enumerable.Range(0, world.Count).Where(i => world.Alive[i] && world.Player[i] == player)], foes = [.. Enumerable.Range(0, world.Count).Where(i => world.Alive[i] && world.Player[i] != player)];
                    int there = world.Map.CellAt((int)foes.Average(i => world.X[i]), (int)foes.Average(i => world.Y[i]));
                    world.Give(new Command(player, OrderKind.AttackMove, there, -1, [.. own.Select(world.IdOf)]));
                }
            world.Step();
        }
        int left = 100 * Worth(0) / start[0] - 100 * Worth(1) / start[1];
        return turned ? -left : left;

        int Worth(int player)
        {
            long sum = 0;
            for (int i = 0; i < world.Count; i++) if (world.Alive[i] && world.Player[i] == player) sum += (long)world.TypeOf(i).Cost * world.Health[i] / (world.TypeOf(i).Health * 100);
            return (int)sum;
        }
    }
}

Wit WitsOf(string word, Wit normal) => args.FirstOrDefault(a => a.StartsWith(word + "="))?[(word.Length + 1)..].Split(',').Aggregate(Wit.None, (all, one) => all | Enum.Parse<Wit>(one, true)) ?? normal;

int War(int units, int minutes)
{
    var land = new Map(map, 1961, MatchMode.Vents);
    int sides = land.Plan.Starts.Length;
    var world = new World(1961, units, WorldSettings.Match, map: land, sides: [.. Enumerable.Range(0, sides).Select(n => (byte)n)]);
    int tank = world.Types.Find("halberd"), skiff = world.Types.Find("skiff-lancer"), ship = world.Types.Find("lamplighter");
    for (int i = 0; i < units; i++)
    {
        int type = (i / sides % 5) switch { 3 => skiff, 4 => ship, _ => tank };
        world.Add(type, (byte)(i % sides), world.Map.Home(i % sides, world.Types[type].Mover));
        world.Give(new Command((byte)(i % sides), OrderKind.SetAuto, 1, -1, [i]));
    }
    var times = new List<double>();
    long inFight = 0;
    for (int t = 0; t < minutes * 60 * Tide.TicksPerSecond; t++)
    {
        // Everyone is sent to a vent every 40 seconds, and nobody dies, so the fight stays as large as it can be.
        if (t % 800 == 0)
            for (int team = 0; team < sides; team++)
                for (int part = 0; part < 3; part++)
                    world.Give(new Command((byte)team, OrderKind.AttackMove, world.Map.Vents[(part + t / 800 + (sides > 2 ? team * 3 : 0)) % world.Map.Vents.Length].Cell, -1, [.. Enumerable.Range(0, units).Where(i => i % sides == team && i / sides % 3 == part)]));
        for (int i = 0; i < units; i++) { world.Health[i] = Math.Max(world.Health[i], world.TypeOf(i).Health * 50); if (world.Aim[i] >= 0) inFight++; }
        long start = Stopwatch.GetTimestamp();
        world.Step();
        times.Add(Stopwatch.GetElapsedTime(start).TotalMilliseconds);
    }
    double[] sorted = [.. times.Order()];
    Console.WriteLine($"{units} units, {minutes} minutes, {100 * inFight / ((long)units * times.Count)}% of them shooting, {Enumerable.Range(0, units).Count(i => world.Alive[i])} left");
    Console.WriteLine($"  time per tick      average {times.Average():F2} ms, 99% under {sorted[times.Count * 99 / 100]:F2} ms, worst {sorted[^1]:F2} ms (limit 50 ms)");
    return 0;
}

Match Play(ulong seed, BotLevel blue, BotLevel red)
{
    var match = new Match(MatchSetup.Duel(seed, blue, red) with { Map = map, Sea = sea, Weather = weather, Hour = day });
    while (match.Winner < 0 && match.World.Tick < 40 * 60 * Tide.TicksPerSecond) match.Step();
    return match;
}

int Ladder(int count)
{
    for (BotLevel level = BotLevel.Admiral; level > BotLevel.Easy; level--)
    {
        // Every match is played twice with the sides changed, so a better side of the map cannot help anyone.
        var won = new bool[count];
        var lead = new int[count];
        Parallel.For(0, count, parallel, n =>
        {
            int side = n % 2;
            Match match = side == 0 ? Play((ulong)(n / 2) + 1, level, level - 1) : Play((ulong)(n / 2) + 1, level - 1, level);
            won[n] = match.Winner == side;
            lead[n] = match.Score(side) - match.Score(1 - side);
        });
        Console.WriteLine($"{level} beats {level - 1} in {won.Count(w => w)} of {count} matches, by {lead.Average():F0} points on average");
    }
    return 0;
}

// Two players that never think. They know where the vents are, as a person does who has played before.
// One sends the whole army to the nearest vent it does not hold, every 20 seconds, as a
// beginner does. The other gives every unit one vent for good. Easy should lose to both, and Medium should beat both
// although it has to look for the vents first.
int Scripts(int count, bool known)
{
    foreach (BotLevel level in new[] { BotLevel.Easy, BotLevel.Medium, BotLevel.Hard })
        foreach (bool spread in new[] { false, true })
        {
            var lead = new int[count];
            Parallel.For(0, count, parallel, n =>
            {
                byte me = (byte)(n % 2);
                var match = new Match(MatchSetup.Duel((ulong)(n / 2) + 1, me == 0 ? null : level, me == 0 ? level : null) with { MapKnown = known, Map = map, Sea = sea });
                World world = match.World;
                while (match.Winner < 0)
                {
                    if (world.Tick % 400 == 10)
                        for (int v = 0, vents = world.Map.Vents.Length; v < vents; v++)
                        {
                            int[] units = [.. Enumerable.Range(0, world.Count).Where(i => world.Alive[i] && world.Team[i] == me && (!spread || i / 2 % vents == v && world.Order[i] == OrderKind.None))];
                            if (units.Length == 0) continue;
                            long x = units.Sum(i => (long)world.X[i]) / units.Length, y = units.Sum(i => (long)world.Y[i]) / units.Length;
                            int vent = spread ? v : Enumerable.Range(0, vents).OrderBy(w => match.Owner[w] == me).ThenBy(w => Math.Abs(world.Map.Vents[w].X - x) + Math.Abs(world.Map.Vents[w].Y - y)).First();
                            match.Give(new Command(me, OrderKind.AttackMove, world.Map.Vents[vent].Cell, -1, [.. units.Select(world.IdOf)]));
                            if (!spread) break;
                        }
                    match.Step();
                }
                lead[n] = match.Score(me) - match.Score(1 - me);
            });
            Console.WriteLine($"{(spread ? "A spread army" : "One big army "),-14} beats {level,-6} in {lead.Count(l => l > 0)} of {count} matches, by {lead.Average():F0} points on average");
        }
    return 0;
}

int Bots(int count, BotLevel blue, BotLevel red)
{
    var results = new Match[count];
    int from = int.Parse(args.FirstOrDefault(a => a.StartsWith("from="))?[5..] ?? "0");
    Parallel.For(0, count, parallel, n => results[n] = Play((ulong)(n + from) + 1, blue, red));
    double[] leads = [.. results.Select(m => (double)m.Score(0) - m.Score(1))];
    double mean = leads.Average(), error = Math.Sqrt(leads.Sum(l => (l - mean) * (l - mean)) / count / count);
    double Minutes(Match m) => m.World.Tick / 60.0 / Tide.TicksPerSecond;
    double Each(Func<Match, double> value) => results.Average(value);
    Console.WriteLine($"{count} matches, {blue} against {red}");
    Console.WriteLine($"  blue wins          {100.0 * results.Count(m => m.Winner == 0) / count:F0}%   not finished {results.Count(m => m.Winner < 0)}   blue leads by {mean:F0} ± {error:F0} points");
    Console.WriteLine($"  length             {results.Min(Minutes):F1} to {results.Max(Minutes):F1} minutes, average {Each(Minutes):F1}");
    Console.WriteLine($"  final score        winner {Each(m => m.Points.Max() / 20.0):F0}, loser {Each(m => m.Points.Min() / 20.0):F0}");
    Console.WriteLine($"  vents change hands {Each(m => m.VentsTaken.Sum()):F0} times, lead changes {Each(m => m.LeadChanges):F1}");
    Console.WriteLine($"  lost in battle     {Each(m => m.World.LostInBattle.Sum()):F0} units");
    Console.WriteLine($"  lost to water      {Each(m => m.World.LostToWater.Sum()):F1} units; caught: tanks {Each(m => 100.0 * m.World.CaughtByKind[0] / m.World.UnitTicks):F2}%, ships {Each(m => 100.0 * m.World.CaughtByKind[2] / m.World.UnitTicks):F2}% of all unit time");
    Console.WriteLine($"  stuck              {Each(m => 100.0 * m.World.Stuck / m.World.UnitTicks):F1}% of unit time, hulls overlap {Each(m => m.World.Overlap / (double)m.World.UnitTicks):F0} mm");
    // Compare this line before and after a change that should not alter the game.
    Console.WriteLine($"  all matches        fingerprint {results.Aggregate(0UL, (sum, m) => sum * 1099511628211UL ^ m.Fingerprint()):X16}");
    return 0;
}

int Bases(int count, BotLevel blue, BotLevel red, bool story)
{
    string? pump = args.FirstOrDefault(a => a.StartsWith("pump="))?[5..];
    string? tried = args.FirstOrDefault(x => x.StartsWith("units="))?[6..]; // another units.csv
    var types = tried != null ? new Catalogue(File.ReadAllText(tried), Catalogue.BuiltIn("damage.csv")) : pump == null ? null : new Catalogue(Catalogue.BuiltIn("units.csv").Replace(",720,vent", $",{pump},vent"), Catalogue.BuiltIn("damage.csv"));
    var played = new (Match Match, double Tick, double Worst, Dictionary<string, int> First, int Cells, int Things, int Army)[count];
    // soviet=1: every match is NATO against the Soviet Union, with the sides changed each time. soviet=2: both are Soviet.
    int soviet = int.Parse(args.FirstOrDefault(a => a.StartsWith("soviet="))?[7..] ?? "0");
    int SovietOf(ulong seed) => (int)(seed / 2 % 2);
    var lines = new List<string>();
    int from = int.Parse(args.FirstOrDefault(a => a.StartsWith("from="))?[5..] ?? "0") / 2 * 2; // even, so that change still knows who is who
    Parallel.For(0, count, parallel, n => played[n] = PlayBases((ulong)(n + from) + 1, n == 0 && story ? lines : null));
    foreach (string line in lines) Console.WriteLine(line);
    double Minutes(Match m) => m.World.Tick / 60.0 / Tide.TicksPerSecond;
    double Each(Func<Match, double> value) => played.Average(p => value(p.Match));
    Console.WriteLine($"{count} matches with bases on {map}, {blue} against {red}");
    if (args.Contains("change")) Console.WriteLine($"  {blue} wins against {red} {played.Where((p, n) => p.Match.Winner == n % 2).Count()} of {count}");
    Console.WriteLine($"  blue wins          {played.Count(p => p.Match.Winner == 0)}, red {played.Count(p => p.Match.Winner == 1)}, not finished {played.Count(p => p.Match.Winner < 0)}");
    if (skyless is "half" or "other") Console.WriteLine($"  who looks at the sky wins {played.Count(p => p.Match.Winner >= 0 && !IsSkyless(p.Match.Setup, p.Match.Winner))}, who does not {played.Count(p => p.Match.Winner >= 0 && IsSkyless(p.Match.Setup, p.Match.Winner))} of {count}");
    if (soviet == 1) Console.WriteLine($"  the Soviet Union wins {played.Where((p, n) => p.Match.Winner >= 0 && p.Match.Winner == SovietOf((ulong)(n + from) + 1)).Count()} of {count}");
    Console.WriteLine($"  length             {string.Join(" ", played.Select(p => Minutes(p.Match)).Order().Select(m => $"{m:F0}"))} minutes, average {Each(Minutes):F1}");
    Console.WriteLine($"  earned             {Each(m => m.Players.Average(p => p.Earned) / Minutes(m)):F0} a minute for each player, left at the end {Each(m => m.Players.Average(p => p.Money)):F0}");
    Console.WriteLine($"  lost in battle     {Each(m => m.World.LostInBattle.Sum()):F0} units, to water {Each(m => m.World.LostToWater.Sum()):F1}");
    Console.WriteLine($"  stuck              {Each(m => 100.0 * m.World.Stuck / m.World.UnitTicks):F1}% of unit time, caught by water {Each(m => 100.0 * m.World.CaughtByWater / m.World.UnitTicks):F1}%");
    Console.WriteLine($"  time per tick      average {played.Average(p => p.Tick):F2} ms, worst {played.Max(p => p.Worst):F1} ms; most cells searched in one tick {played.Max(p => p.Cells)}");
    Console.WriteLine($"  most at one time   {played.Max(p => p.Things)} units and buildings, {played.Average(p => p.Things):F0} on average; largest army {played.Max(p => p.Army)}, on average {played.Average(p => p.Army):F0}");
    Console.WriteLine($"  walls              {Each(m => m.World.Walls.Count):F0} pieces, {Each(m => m.World.Walls.Count(w => w.Gate)):F1} of gates, {Each(m => m.World.Walls.Count(w => w.Gone)):F0} gone at the end; none in {played.Count(p => p.Match.World.Walls.Count == 0)} matches");
    foreach (string id in played.SelectMany(p => p.First.Keys).Distinct())
        Console.WriteLine($"  first {id,-16} {TimeSpan.FromSeconds(played.Where(p => p.First.ContainsKey(id)).Average(p => p.First[id]) / Tide.TicksPerSecond):m\\:ss} (in {played.Count(p => p.First.ContainsKey(id))} matches)");
    Console.WriteLine($"  all matches        fingerprint {played.Aggregate(0UL, (sum, p) => sum * 1099511628211UL ^ p.Match.Fingerprint()):X16}");
    return 0;

    (Match, double, double, Dictionary<string, int>, int, int, int) PlayBases(ulong seed, List<string>? tell)
    {
        bool turned = args.Contains("change") && seed % 2 == 0;
        var match = new Match((turned ? MatchSetup.Bases(seed, red, blue) : MatchSetup.Bases(seed, blue, red)) with { Boons = args.Contains("powers"), Map = map, Sea = sea, Weather = weather, Hour = day, UnlimitedMoney = args.Contains("rich"), Forbidden = [.. (args.FirstOrDefault(x => x.StartsWith("without="))?[8..].Split(',') ?? [])] } is var setup && soviet > 0 ? setup with { Players = [.. setup.Players.Select((p, n) => p with { Army = soviet == 2 || n == SovietOf(seed) ? Union.Soviet : Union.Nato })] } : setup, types: types);
        World world = match.World;
        if (args.Any(a => a.StartsWith("wits=") || a.StartsWith("less="))) Array.Fill(world.Wits, WitsOf("wits", Wit.All) & ~WitsOf("less", Wit.None));
        var first = new Dictionary<string, int>();
        double total = 0, worst = 0;
        int lost = 0, cells = 0, things = 0, army = 0;
        while (match.Winner < 0 && world.Tick < 45 * 60 * Tide.TicksPerSecond)
        {
            long start = Stopwatch.GetTimestamp();
            match.Step();
            double time = Stopwatch.GetElapsedTime(start).TotalMilliseconds;
            total += time;
            cells = Math.Max(cells, world.CellsSearched);
            worst = Math.Max(worst, time);
            (things, army) = (Math.Max(things, world.Alive.AsSpan(0, world.Count).Count(true)), Math.Max(army, match.Players.Max(p => p.Supply)));
            if (time > 40 && tell != null) tell.Add($"  slow tick {world.Tick}: {time:F0} ms, {world.CellsSearched} cells searched");
            if (world.Tick % 20 == 0) for (int i = 0; i < world.Count; i++) if (world.Alive[i] && world.Born[i] > 0) first.TryAdd(world.TypeOf(i).Id, world.Born[i]);
            if (world.LostInBattle.Sum() > 0 && lost == 0) { lost = 1; first.TryAdd("loss in battle", world.Tick); }
            if (tell == null || world.Tick % (60 * Tide.TicksPerSecond) != 0 && match.Winner < 0) continue;
            tell.Add($"{world.Tick / 1200,3} min {world.Map.Clock.Phase(world.Tick),-8}" + string.Join("  |", match.Players.Select((p, n) =>
            {
                var own = Enumerable.Range(0, world.Count).Where(i => world.Alive[i] && world.Player[i] == n).GroupBy(i => world.TypeOf(i)).OrderBy(g => g.Key.Index).Select(g => $"{g.Count()} {string.Concat(g.Key.Name.Where(char.IsUpper))}{string.Concat(g.Key.Name.Where(char.IsLower).Take(2))}");
                return $" {p.Money,5} +{p.Income,4} power {p.PowerMade - p.PowerUsed,3}: {string.Join(" ", own)}";
            })) + $"   vents {string.Concat(match.Owner.Select((o, v) => o < 0 ? "." : match.Extractors[v] < 0 ? "br"[o].ToString() : "BR"[o].ToString()))} lost {string.Join("/", world.LostInBattle)}");
        }
        return (match, total / world.Tick, worst, first, cells, things, army);
    }
}

// Every match is played twice with the sides changed. A country is changed when it wins more than 53% or less than 47%,
// but only many matches can say that: the number behind ± is one standard error.
// What the computer of each country thinks of each defence, against what it knows of the enemy at some minute of a match.
int Defences(int minute)
{
    var lines = new string[Country.All.Count];
    Parallel.For(0, lines.Length, parallel, c =>
    {
        Country me = Country.All[c];
        var match = new Match(MatchSetup.Bases(7) with { Players = [new(0, BotLevel.Medium, me.Bonus, me.Id), new(1, BotLevel.Medium, null, null, me.Union == Union.Nato ? Union.Soviet : Union.Nato)] });
        for (int t = 0; t < minute * 60 * Tide.TicksPerSecond && match.Winner < 0; t++) match.Step();
        lines[c] = $"  {me.Id,-12} " + string.Join("  ", new Builder(match, 0, BotLevel.Medium, 1).Judge().OrderByDescending(j => j.Ground).Select(j => $"{j.Id} {j.Ground}/{j.Air}"))
            + "\n      units:  " + string.Join("  ", new Builder(match, 0, BotLevel.Medium, 1).JudgeUnits().OrderByDescending(j => j.Worth).Select(j => $"{j.Id} {j.Worth}"));
    });
    foreach (string line in lines) Console.WriteLine(line);
    return 0;
}

int Countries(int count, BotLevel level)
{
    string? Option(string name) => args.FirstOrDefault(a => a.StartsWith(name + "="))?[(name.Length + 1)..];
    string[]? only = Option("only")?.Split(',');
    IReadOnlyList<Country> all = Option("bonuses") is { } file ? Country.Read(File.ReadAllText(file)) : Country.All;
    // Other tables than those of the game, so that numbers can be tried without building anything.
    Catalogue? types = Option("units") == null && Option("guns") == null ? null
        : new Catalogue(Option("units") is { } units ? File.ReadAllText(units) : Catalogue.BuiltIn("units.csv"), Catalogue.BuiltIn("damage.csv"), Option("guns") is { } guns ? File.ReadAllText(guns) : null);
    MassWeapons weapons = Enum.Parse<MassWeapons>(Option("weapons") ?? "None", true);
    Console.WriteLine(Usual.Say(Map.WaddenSea, level) + $"; mass weapons {weapons}");
    Country[] tested = [.. all.Where(c => only?.Contains(c.Id) != false)];
    var won = new double[tested.Length, count];
    var minutes = new double[tested.Length, count];
    // What each side had, for "why": extractors after 5 and 10 minutes, brine-fire earned by then, and units lost by then.
    var facts = new double[tested.Length, count, 2, 6];
    var strikes = new double[tested.Length, count, 2];
    // For "why": how much of its army is its special unit after 6, 10 and 14 minutes, in percent of the price of all that can fight.
    var special = new double[tested.Length, count, 3];
    int[] looks = [6 * 1200, 10 * 1200, 14 * 1200];
    // In how many matches it had each kind of defence, and how many of them at one time at most.
    var guards = new System.Collections.Concurrent.ConcurrentDictionary<(int Country, string Id, int Match), int>();
    // The same for each kind of soldier, and what those with a trick did with it.
    var soldiers = new System.Collections.Concurrent.ConcurrentDictionary<(int Country, string Id, int Match), int>();
    var vehicles = new System.Collections.Concurrent.ConcurrentDictionary<(int Country, string Id, int Match), int>();
    var tricks = new System.Collections.Concurrent.ConcurrentDictionary<(int Country, EventKind Kind), int>();
    Parallel.For(0, tested.Length * count, parallel, n =>
    {
        (int c, int m) = (n % tested.Length, n / tested.Length);
        Country me = tested[c];
        Country[] others = [.. all.Where(o => o.Union == me.Union && o.Id != me.Id)];
        Country? other = args.Contains("plain") ? null : others[m / 2 % others.Length];
        int side = m % 2;
        PlayerSetup mine = new(0, level, me.Bonus, me.Id), theirs = new(0, level, other?.Bonus, other?.Id, me.Union);
        var match = new Match(Usual.Of(MatchSetup.Bases((ulong)(m / 2) + 1)) with { Players = side == 0 ? [mine, theirs with { Side = 1 }] : [theirs, mine with { Side = 1 }], Weapons = weapons }, types: types);
        if (args.Any(a => a.StartsWith("wits=") || a.StartsWith("less="))) Array.Fill(match.World.Wits, WitsOf("wits", Wit.All) & ~WitsOf("less", Wit.None));
        while (match.Winner < 0 && match.World.Tick < 60 * 60 * Tide.TicksPerSecond)
        {
            match.Step();
            if (args.Contains("why"))
            {
                match.World.KeepEvents = true;
                foreach (Event happened in match.World.Events)
                {
                    bool did = happened.Kind is EventKind.SetOff or EventKind.Copied or EventKind.StormRaised or EventKind.Charging or EventKind.ThrownBack or EventKind.Raised or EventKind.FromAmbush && match.World.Player[happened.Unit] == side;
                    bool done = happened.Kind is EventKind.Charmed or EventKind.Lifted && match.World.Player[happened.Other] == side || happened.Kind == EventKind.Hauled && happened.Other >= 0 && match.World.Player[happened.Unit] != side;
                    if (did || done) tricks.AddOrUpdate((c, happened.Kind), 1, (_, old) => old + 1);
                }
                match.World.Events.Clear();
            }
            if (match.World.Tick % 200 == 0 && args.Contains("why"))
                foreach (var kind in Enumerable.Range(0, match.World.Count).Where(i => match.World.Alive[i] && match.World.Player[i] == side && !match.World.IsCopy(i) && match.World.TypeOf(i).Tab is Tab.Infantry or Tab.Aircraft && !match.World.IsYoung(i)).GroupBy(i => match.World.TypeOf(i).Id))
                    soldiers.AddOrUpdate((c, kind.Key, m), kind.Count(), (_, old) => Math.Max(old, kind.Count()));
            if (match.World.Tick % 200 == 0 && args.Contains("why"))
                foreach (var kind in Enumerable.Range(0, match.World.Count).Where(i => match.World.Alive[i] && match.World.Player[i] == side && match.World.TypeOf(i).Tab == Tab.Vehicles).GroupBy(i => match.World.TypeOf(i).Id))
                    vehicles.AddOrUpdate((c, kind.Key, m), kind.Count(), (_, old) => Math.Max(old, kind.Count()));
            if (match.World.Tick % 200 == 0 && args.Contains("why"))
                foreach (var kind in Enumerable.Range(0, match.World.Count).Where(i => match.World.Alive[i] && match.World.Player[i] == side && match.World.Born[i] > 0 && match.World.TypeOf(i).Tab == Tab.Defences).GroupBy(i => match.World.TypeOf(i).Id))
                    guards.AddOrUpdate((c, kind.Key, m), kind.Count(), (_, old) => Math.Max(old, kind.Count()));
            if (Array.IndexOf(looks, match.World.Tick) is >= 0 and var look)
            {
                World world = match.World;
                int[] army = [.. Enumerable.Range(0, world.Count).Where(i => world.Alive[i] && world.Player[i] == side && !world.TypeOf(i).IsBuilding)];
                special[c, m, look] = 100.0 * army.Where(i => world.TypeOf(i).Army == me.Id).Sum(i => world.TypeOf(i).Cost) / Math.Max(1, army.Sum(i => world.TypeOf(i).Cost));
            }
            int at = match.World.Tick == 5 * 1200 ? 0 : match.World.Tick == 10 * 1200 ? 1 : -1;
            if (at >= 0)
                for (int who = 0; who < 2; who++)
                {
                    int p = who == 0 ? side : 1 - side;
                    facts[c, m, who, at] = match.Extractors.Count(e => e >= 0 && match.World.Player[e] == p);
                    facts[c, m, who, 2 + at] = match.Players[p].Earned;
                    facts[c, m, who, 4 + at] = match.World.LostInBattle[p] + match.World.LostToWater[p];
                }
        }
        (strikes[c, m, 0], strikes[c, m, 1]) = (match.Players[side].Strikes, match.Players[1 - side].Strikes);
        (won[c, m], minutes[c, m]) = (match.Winner < 0 ? 0.5 : match.Winner == side ? 1 : 0, match.World.Tick / 60.0 / Tide.TicksPerSecond);
    });
    Console.WriteLine($"{count} matches for each country, {level}, weapons of mass destruction: {weapons}, against {(args.Contains("plain") ? "its own union without a country" : "the others of its union")}");
    for (int c = 0; c < tested.Length; c++)
    {
        double share = Enumerable.Range(0, count).Average(m => won[c, m]), length = Enumerable.Range(0, count).Average(m => minutes[c, m]);
        Console.WriteLine($"  {tested[c].Id,-14} wins {100 * share,3:F0}% ± {100 * Math.Sqrt(share * (1 - share) / count):F0}, {length:F0} minutes");
        double struck = Enumerable.Range(0, count).Average(m => strikes[c, m, 0]), hit = Enumerable.Range(0, count).Average(m => strikes[c, m, 1]);
        if (struck + hit > 0) Console.WriteLine($"      strikes for each match: {struck:F1} of its own, {hit:F1} of the other");
        if (!args.Contains("why")) continue;
        Console.WriteLine($"      special unit in its army after 6, 10 and 14 minutes: {string.Join(", ", Enumerable.Range(0, 3).Select(l => $"{Enumerable.Range(0, count).Average(m => special[c, m, l]):F0}%"))}");
        Console.WriteLine($"      defences, in how many of {count} matches and how many at a time: {string.Join(", ", guards.Where(g => g.Key.Country == c).GroupBy(g => g.Key.Id).OrderByDescending(g => g.Count()).Select(g => $"{g.Key} {g.Count()} ({g.Average(x => x.Value):F1})"))}");
        foreach ((string what, Tab tab) in new[] { ("soldiers", Tab.Infantry), ("aircraft", Tab.Aircraft) })
            Console.WriteLine($"      {what} in the same way: {string.Join(", ", soldiers.Where(g => g.Key.Country == c && Catalogue.Standard[Catalogue.Standard.Find(g.Key.Id)].Tab == tab).GroupBy(g => g.Key.Id).OrderByDescending(g => g.Count()).Select(g => $"{g.Key} {g.Count()} ({g.Average(x => x.Value):F1})"))}");
        Console.WriteLine($"      vehicles in the same way: {string.Join(", ", vehicles.Where(g => g.Key.Country == c).GroupBy(g => g.Key.Id).OrderByDescending(g => g.Count()).Select(g => $"{g.Key} {g.Count()} ({g.Average(x => x.Value):F1})"))}");
        Console.WriteLine($"      tricks for each match: {string.Join(", ", tricks.Where(g => g.Key.Country == c).OrderBy(g => g.Key.Kind).Select(g => $"{g.Key.Kind} {g.Value / (double)count:F1}"))}");
        string Pair(int fact) => $"{Enumerable.Range(0, count).Average(m => facts[c, m, 0, fact]):F1} to {Enumerable.Range(0, count).Average(m => facts[c, m, 1, fact]):F1}";
        Console.WriteLine($"      after 5 and 10 minutes, it to the other: extractors {Pair(0)}, {Pair(1)}; earned {Pair(2)}, {Pair(3)}; lost {Pair(4)}, {Pair(5)}");
    }
    return 0;
}

// Real matches, played by two computers until both have grown a base. Then one of them gets the weapon, knows where the enemy
// stands, and strikes as well as it can, at the time of its choice. The enemy runs away as well as he can. What he loses in
// the next minutes counts, less what he loses without a strike.
int Powers(int count)
{
    string? Option(string name) => args.FirstOrDefault(a => a.StartsWith(name + "="))?[(name.Length + 1)..];
    int minute = int.Parse(Option("minute") ?? "14");
    string[]? only = Option("only")?.Split(',');
    Power?[] tested = [null, .. Power.All.Where(p => only?.Contains(p.Id) != false)];
    var lost = new double[tested.Length, count, 2];
    var own = new double[tested.Length, count];
    var none = new int[tested.Length];
    Parallel.For(0, tested.Length * count, parallel, n =>
    {
        (int p, int m) = (n % tested.Length, n / tested.Length);
        byte me = (byte)(m % 2), other = (byte)(1 - me);
        var match = new Match(MatchSetup.Bases((ulong)(m / 2) + 1, BotLevel.Medium, BotLevel.Medium) with { Map = map, Sea = sea, Weapons = MassWeapons.None });
        World world = match.World;
        while (match.Winner < 0 && world.Tick < minute * 1200) match.Step();
        if (match.Winner >= 0) { none[p]++; return; }
        if (tested[p] is { } power)
        {
            int home = world.Map.Home(me, Mover.Land);
            foreach (string id in new[] { "fusion-plant", "fusion-plant", "fusion-plant", power.Id })
            {
                int type = world.Types.Find(id), cell = Enumerable.Range(0, world.Map.Cells).Where(c => world.Map.Between(c, home) < 260_000L * 260_000 && world.CanPlace(type, c)).OrderBy(c => world.Map.Between(c, home)).FirstOrDefault(-1);
                if (cell >= 0) world.Add(type, me, cell);
            }
            match.Players[me].Charge = match.ChargeNeeded(me);
            for (int i = 0; i < world.Count; i++) if (world.Alive[i] && world.Player[i] == other && world.Kind[i] == Mover.Fixed) world.Views[me].Light(-1, world.X[i], world.Y[i], TeamView.FromAbove, 60_000, world.Tick + 6000);
        }
        // A strike comes when the sea is right for it: the time until then is not counted.
        int until = world.Tick + 6000;
        while (tested[p] != null && match.Strikes.Count == 0 && world.Tick < until && match.Winner < 0) match.Step();
        if (tested[p] != null && match.Strikes.Count == 0) { none[p]++; return; }
        int[] health = [.. world.Health], ids = [.. Enumerable.Range(0, world.Count).Select(world.IdOf)], types = [.. world.Type];
        bool[] alive = [.. world.Alive];
        byte[] whose = [.. world.Player];
        int end = world.Tick + 50 * Tide.TicksPerSecond;
        while (world.Tick < end && match.Winner < 0) match.Step();
        for (int i = 0; i < ids.Length; i++)
        {
            if (!alive[i]) continue;
            UnitType type = world.Types[types[i]];
            double value = type.Cost * Math.Max(0, health[i] - (world.SlotOf(ids[i]) == i ? world.Health[i] : 0)) / (type.Health * 100.0);
            if (whose[i] == other) lost[p, m, type.IsBuilding ? 0 : 1] += value; else own[p, m] += value;
        }
    });
    double Mean(int p, Func<int, double> value) => Enumerable.Range(0, count).Sum(value) / Math.Max(1, count - none[p]);
    double nothing = Mean(0, m => lost[0, m, 0] + lost[0, m, 1]), average = 0;
    var rows = new List<(string Id, double Houses, double Units, double Own)>();
    for (int p = 1; p < tested.Length; p++) rows.Add((tested[p]!.Id, Mean(p, m => lost[p, m, 0]) - Mean(0, m => lost[0, m, 0]), Mean(p, m => lost[p, m, 1]) - Mean(0, m => lost[0, m, 1]), Mean(p, m => own[p, m]) - Mean(0, m => own[0, m])));
    average = rows.Where(r => r.Id != "missile-silo").Average(r => r.Houses + r.Units);
    Console.WriteLine($"{count} matches after {minute} minutes on {map}. Without a strike the enemy loses {nothing:F0} in the same time. All numbers in brine-fire");
    foreach (var row in rows) Console.WriteLine($"  {row.Id,-17} {row.Houses + row.Units,6:F0}  {100 * (row.Houses + row.Units) / average,4:F0}% of the average   buildings {row.Houses,5:F0}, units {row.Units,5:F0}, own losses {row.Own,5:F0}, no strike in {none[Array.FindIndex(tested, t => t?.Id == row.Id)]}");
    return 0;
}


// What each side has and when, on average, to find out why one of them wins more often.
int Sides(int count)
{
    int[] minutes = [2, 4, 5, 6, 8, 10, 12, 15];
    var types = Catalogue.Standard;
    var have = new double[count, minutes.Length, 2, types.Count + 3];
    var born = new List<(string, int, int)>[count];
    int from = int.Parse(args.FirstOrDefault(a => a.StartsWith("from="))?[5..] ?? "0");
    Parallel.For(0, count, parallel, n =>
    {
        var match = new Match(MatchSetup.Bases((ulong)(n + from) + 1, BotLevel.Medium, BotLevel.Medium) with { Map = map, Sea = sea });
        World w = match.World;
        born[n] = [];
        var seen = new HashSet<(int, int)>();
        while (match.Winner < 0 && w.Tick <= minutes[^1] * 1200)
        {
            match.Step();
            for (int i = 0; i < w.Count; i++) if (w.Alive[i] && w.Born[i] == w.Tick - 1) { if (seen.Add((w.Team[i], w.Type[i]))) born[n].Add((w.TypeOf(i).Id, w.Team[i], w.Tick)); }
            int at = w.Tick % 1200 == 0 ? Array.IndexOf(minutes, w.Tick / 1200) : -1;
            if (at < 0) continue;
            for (int i = 0; i < w.Count; i++) if (w.Alive[i]) have[n, at, w.Team[i], w.Type[i]]++;
            for (int t = 0; t < 2; t++) { have[n, at, t, types.Count] = match.Players[t].Earned; have[n, at, t, types.Count + 1] = w.LostInBattle[t]; have[n, at, t, types.Count + 2] = match.Players[t].Money; }
        }
    });
    Console.WriteLine("first made, blue and red, in seconds");
    foreach (var g in born.SelectMany(b => b).GroupBy(b => b.Item1)) Console.WriteLine($"  {g.Key,-16} {string.Join("  ", g.GroupBy(b => b.Item2).OrderBy(b => b.Key).Select(b => $"{b.Average(x => x.Item3) / 20.0,6:F1} (in {b.Count()})"))}");
    for (int k = 0; k < types.Count + 3; k++)
    {
        double All(int at, int t) => Enumerable.Range(0, count).Average(n => have[n, at, t, k]);
        if (Enumerable.Range(0, minutes.Length).All(a => All(a, 0) + All(a, 1) == 0)) continue;
        Console.WriteLine($"  {(k < types.Count ? types[k].Id : k == types.Count ? "earned" : k == types.Count + 1 ? "lost" : "money"),-16}" + string.Concat(minutes.Select((m, a) => $" {m,2}: {All(a, 0),5:0.#} {All(a, 1),5:0.#} |")));
    }
    return 0;
}
