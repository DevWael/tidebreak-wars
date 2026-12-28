using System.Diagnostics;
using System.Text.RegularExpressions;
using TidebreakWars.Conquest;
using TidebreakWars.Rules;
using TidebreakWars.Saves;
using CoastWar = TidebreakWars.Conquest.War;
using Match = TidebreakWars.Rules.Match;

/// <summary>
/// Looks for faults that nobody thought of. Whole matches with everything drawn by chance, and rules that hold in every
/// match: see Rules. Each match is saved once at a random moment and goes on beside the one that was never saved, and is
/// played again from its orders. The number of a match is all that is needed to play it again: hunt only=17.
/// See docs/hunt.md.
/// </summary>
internal static class Hunt
{
    private const int Second = Tide.TicksPerSecond, Minute = 60 * Second, Look = 5 * Second; // how often the rules are looked at
    private const int SolidFor = 2 * Minute, StuckFor = 4 * Minute, IdleFor = 6 * Minute;

    /// <summary>What was wrong, how often, and the first match in which it was.</summary>
    private sealed record Fault(int Match, int Tick, string Kind, string What);

    /// <summary>Tells what a unit has in mind: trace=SLOT,FROM,FOR,EVERY, all but the first in ticks. Together with only=.</summary>
    private static (int Slot, int From, int For, int Every)? Trace;

    /// <summary>Draws the ground around a unit at the first tick of its trace: ground.</summary>
    private static bool ShowGround;
    private static bool ShowSetup;  // tells the set-up of each match, for a test: setup
    private static bool Beside; // the loaded match runs beside the first one, and the first difference between them is told by name

    /// <summary># solid, ~ closed for it now, + never closed, . open now. A letter is a region other than its own, and v a step that is too high to its right or below.</summary>
    private static void DrawGround(Match match, int slot)
    {
        World world = match.World;
        Map map = world.Map;
        int here = world.CellOf(slot), own = map.Region(world.Kind[slot], here);
        Console.WriteLine($"  cell {here}, region {own}, height {map.Ground[here]}, retreat {map.RetreatTime(world.Team[slot], world.Kind[slot], world.SpeedOf(slot), here)}, safe {map.IsSafe(world.Team[slot], world.Kind[slot], here)}, closes in {map.UntilClosed(world.Kind[slot], here, world.Tick)}, opens in {map.UntilOpen(world.Kind[slot], here, world.Tick)}");
        var finder = new PathFinder(map) { Everywhere = true, ReservedUntil = [.. Enumerable.Range(0, world.Sides).Select(_ => new int[map.Cells])] };
        var way = new List<PathFinder.Stop>();
        finder.Begin(world.Team[slot], world.TypeOf(slot).Tread, world.SpeedOf(slot), here, PathFinder.Safety, world.Tick);
        Console.WriteLine($"  steps {map.StepsFrom(world.Kind[slot], here):x2}, barred {map.IsBarred(world.Kind[slot], here)}, ice {map.IsIce(here)}, blocked {map.IsBlocked(here)}, a way to safety without others: {finder.Go(int.MaxValue, way)}, {way.Count} stops, looked at {finder.Opened}");
        // What the rules say to a step to each side.
        foreach ((string side, int step) in new[] { ("left", -1), ("right", 1), ("up", -map.Width), ("down", map.Width) })
            Console.WriteLine($"  {side}: can step {map.CanStep(world.Kind[slot], here, here + step)}, walled {map.IsWalled(world.Team[slot], here + step)}, closed {map.IsClosed(world.Kind[slot], here + step, world.Tick)} and here {map.IsClosed(world.Kind[slot], here, world.Tick)}, leads nowhere {map.LeadsNowhere(world.Kind[slot], here, here + step)}, blocked {map.IsBlocked(here + step)}, barred {map.IsBarred(world.Kind[slot], here + step)}");
        for (int y = -20; y <= 20; y++)
        {
            string line = "", heights = "";
            for (int x = -38; x <= 38; x++)
            {
                int cell = here + y * map.Width + x;
                if (!map.Has(cell)) { line += ' '; continue; }
                bool step = map.CanStep(world.Kind[slot], cell, cell + 1) && map.CanStep(world.Kind[slot], cell, cell + map.Width);
                line += x == 0 && y == 0 ? '@' : map.IsBlocked(cell) ? '#' : map.Region(world.Kind[slot], cell) != own ? (char)('A' + Math.Abs(map.Region(world.Kind[slot], cell)) % 26) : !step ? 'v' : map.IsClosed(world.Kind[slot], cell, world.Tick) ? '~' : map.NeverCloses(world.Kind[slot], cell) ? '+' : '.';
                if (Math.Abs(x) <= 6 && Math.Abs(y) <= 6) heights += $"{map.Ground[cell],6}";
            }
            Console.WriteLine($"  {line}  {heights}");
        }
    }

    public static int Run(string[] words)
    {
        ShowGround = words.Contains("ground");
        Beside = words.Contains("beside");
        ShowSetup = words.Contains("setup");
        if (words.FirstOrDefault(w => w.StartsWith("trace=")) is { } eye) Trace = eye[6..].Split(',').Select(int.Parse).ToArray() is [var slot, var since, var during, var every] ? (slot, since, during, every) : throw new ArgumentException(eye);
        string? Said(string name) => words.FirstOrDefault(w => w.StartsWith(name + "="))?[(name.Length + 1)..];
        int from = int.Parse(Said("from") ?? "0"), matches = int.Parse(Said("matches") ?? "20"), minutes = int.Parse(Said("minutes") ?? "60"), threads = int.Parse(Said("threads") ?? "3");
        if (Said("only") is { } only) (from, matches) = (int.Parse(only), 1);
        // For how many seconds new matches are begun. A long hunt is stopped by the clock and not by a number of matches.
        int seconds = int.Parse(Said("seconds") ?? "1000000");
        string[] faultless = Said("less")?.Split(',') ?? []; // rules that are not looked at
        bool twice = !words.Contains("once"), story = words.Contains("story");
        var faults = new List<Fault>();
        long start = Stopwatch.GetTimestamp();
        int played = 0;
        Parallel.For(from, from + matches, new ParallelOptions { MaxDegreeOfParallelism = threads }, (n, loop) =>
        {
            if (Stopwatch.GetElapsedTime(start).TotalSeconds > seconds) { loop.Stop(); return; }
            var game = new Game(n, minutes, twice, Said("map"), Said("kind"), story);
            game.Play();
            lock (faults)
            {
                played++;
                Console.WriteLine(game.Line);
                foreach (Fault fault in game.Faults.Where(f => !faultless.Contains(f.Kind)))
                {
                    faults.Add(fault);
                    Console.WriteLine($"      {fault.Kind} at {fault.Tick / (double)Minute:F1} min (tick {fault.Tick}): {fault.What}");
                }
            }
        });
        Console.WriteLine($"\n{played} matches in {Stopwatch.GetElapsedTime(start).TotalMinutes:F1} min, {faults.Count} faults in {faults.Select(f => f.Match).Distinct().Count()} of them");
        foreach (var kind in faults.GroupBy(f => f.Kind is "Exception" or "Computer does nothing" ? $"{f.Kind}: {Regex.Replace(f.What, @"-?\d+", "#")}" : $"{f.Kind}: {f.What.Split(" of player")[0]}").OrderByDescending(g => g.Count()).Take(60))
            Console.WriteLine($"  {kind.Count(),5} x {(kind.Key.Length > 170 ? kind.Key[..170] : kind.Key)}   first in {kind.First().Match}");
        return faults.Count;
    }

    /// <summary>One match, and everything that is known about it.</summary>
    private sealed class Game(int number, int minutes, bool twice, string? onMap, string? kind, bool story)
    {
        public readonly List<Fault> Faults = [];
        public string Line = "";
        private readonly Random _dice = new(number);
        private readonly HashSet<string> _told = []; // each fault once in a match
        private Match _match = null!;
        private MatchSetup _setup = null!;
        private MissionPilot? _pilot;
        private bool _all, _awake;    // everybody gets a giant after some minutes; and whether the save waits for one that wakes or falls
        private int _wild = -1; // a player who gives orders without sense, beside those of his computer
        private readonly List<(int Tick, Command Command)> _given = [];
        // Where each unit was when it last got somewhere, and since when.
        private readonly Dictionary<int, (int X, int Y, int Since, OrderKind Order, int Goal)> _still = [];
        private readonly Dictionary<int, int> _solid = []; // since when a unit stands where nobody can
        private readonly Dictionary<int, int> _falls = [];
        private readonly Dictionary<int, (int Far, int Since)> _docks = [];
        private int[] _lastOrder = [];
        private int _read; // orders of the log that were looked at

        private readonly List<(int Tick, bool On)> _saving = []; // when the computer beside a pilot began to save its money, and when it stopped
        private void Save(Match copy, int tick) { if (_saving.FindLastIndex(s => s.Tick <= tick) is >= 0 and var n && copy.BuilderOf(0) is { } mate) mate.Saves = _saving[n].On; }

        public void Play()
        {
            string at = "making the match";
            try
            {
                _setup = Draw();
                if (ShowSetup) Console.WriteLine("  " + System.Text.Json.JsonSerializer.Serialize(_setup));
                _match = new Match(_setup);
                _match.World.KeepEvents = true;
                if (_setup.Mission != null) _pilot = new MissionPilot(_match, _dice.Next(30, 101));
                MatchState state = MatchState.Begin(_match);
                var chronicle = new Chronicle();
                _lastOrder = new int[_setup.Players.Length];
                int end = minutes * Minute, saveAt = _dice.Next(Minute, Math.Max(2 * Minute, end * 2 / 3));
                _awake = _match.HasGiants && _dice.Next(3) > 0;
                bool falling = _dice.Next(2) == 0;
                byte[]? saved = null;
                Match? beside = null;
                int passed = 0;
                bool parted = false;
                int savedAt = 0, printsBefore = 0, shown = -1; // since when a side shows its last buildings
                long time = 0, late = 0, worst = 0;
                var ticks = Stopwatch.StartNew();
                at = "playing";
                while (_match.Winner < 0 && _match.World.Tick < end)
                {
                    if (_match.World.Tick % Chronicle.Minute == 0) chronicle.Print(_match);
                    _match.World.Events.Clear();
                    if (_all && _match.World.Tick == 4 * Minute) RaiseAll();
                    // The most delicate moments of a match: a giant wakes, or falls.
                    if (_awake && _match.World.Giants.Any(g => _match.World.SlotOf(g.Unit) is >= 0 and var i && _match.World.IsHelpless(i) && g.Falls == falling) && _dice.Next(80) == 0)
                    {
                        _awake = false;
                        (saved, savedAt, printsBefore) = (state.Save(), _match.World.Tick, (_match.World.Tick + Chronicle.Minute - 1) / Chronicle.Minute);
                        if (_match.World.Tick % Chronicle.Minute == 0) printsBefore++;
                        Line = falling ? ", saved in a fall" : ", saved while one wakes";
                        saveAt = -1;
                    }
                    if (shown < 0 && _match.World.Tick % Second == 0 && Enumerable.Range(0, _match.World.Sides).Any(side => _match.ShowsLast(side) && !_match.IsOut(side)))
                    {
                        shown = _match.World.Tick;
                        if (saveAt > shown || number % 2 == 0) { (saved, savedAt, printsBefore) = (state.Save(), shown, chronicle.Prints.Count); saveAt = -1; }
                    }
                    if (_match.World.Tick == saveAt && !(_all && _match.World.Tick < 5 * Minute)) (saved, savedAt, printsBefore) = (state.Save(), saveAt, chronicle.Prints.Count);
                    if (Beside && saved != null && beside == null) (beside, passed) = (MatchState.Load(saved).Match, _given.Count);
                    int before = _match.Log.Count;
                    _pilot?.Think();
                    if (_pilot != null)
                    {
                        // The pilot stands beside the match, also when a computer plays with him: his orders, and whether that computer saves its money for him.
                        for (int n = before; n < _match.Log.Count; n++) _given.Add(_match.Log[n]);
                        if (_match.BuilderOf(0) is { } mate && (_saving.Count == 0 || _saving[^1].On != mate.Saves)) _saving.Add((_match.World.Tick, mate.Saves));
                    }
                    if (_wild >= 0 && _dice.Next(12) == 0) { _given.Add((_match.World.Tick, Nonsense())); _match.Give(_given[^1].Command); }
                    long now = Stopwatch.GetTimestamp();
                    _match.Step();
                    long took = Stopwatch.GetTimestamp() - now;
                    if (beside != null && !parted)
                    {
                        for (; passed < _given.Count; passed++) beside.Give(_given[passed].Command);
                        Save(beside, _match.World.Tick - 1);
                        beside.Step();
                        beside.World.Events.Clear();
                        beside.World.Events.AddRange(_match.World.Events); // only for the pictures and sounds
                        if (MatchState.Difference(_match, beside) is { } way) { parted = true; Console.WriteLine($"  Loaded at {savedAt}, not the same at {_match.World.Tick}: {way}"); }
                    }
                    time += took;
                    late = (late * 599 + took * 1000) / 600; // the mean of the last half minute
                    worst = Math.Max(worst, late);
                    chronicle.Note(_match);
                    for (; _read < _match.Log.Count; _read++)
                    {
                        _lastOrder[_match.Log[_read].Command.Player] = _match.Log[_read].Tick;
                        if (_match.Log[_read].Command.Kind == OrderKind.Wall) Shields(_match.Log[_read].Command);
                    }
                    if (_match.World.Tick % Look == 0) Rules();
                    if (Trace is { } eye && _match.World.Tick >= eye.From && _match.World.Tick < eye.From + eye.For && _match.World.Tick % eye.Every == 0 && _match.World.Alive[eye.Slot]) Console.WriteLine($"  {_match.World.Tick} {_match.World.TypeOf(eye.Slot).Id} {_match.World.MindOf(eye.Slot)}");
                    if (Trace is { } who && _match.World.Tick >= who.From && _match.World.Tick < who.From + who.For && _match.World.Tick % who.Every == 0 && _match.World.BoardsOf(who.Slot) is >= 0 and var ferry) Console.WriteLine($"      called by {_match.World.TypeOf(ferry).Id} {_match.World.MindOf(ferry)}, {_match.World.SeatsTaken(ferry)} of {_match.World.TypeOf(ferry).Seats} seats, {_match.World.SeatsTaken(ferry, coming: true)} with those who come");
                    if (ShowGround && Trace is { } spot && _match.World.Tick == spot.From) DrawGround(_match, spot.Slot);
                    if (story && _match.World.Tick % (2 * Minute) == 0) Tell();
                }
                double ms = 1000.0 / Stopwatch.Frequency;
                int last = _match.World.Tick;
                Line = $"{number}: {Named()}{Line}: {(_match.Winner < 0 ? "not over" : $"side {_match.Winner} won")} after {last / (double)Minute:F0} min, {_match.World.Count} slots, {time * ms / last:F2} ms a tick, at the slowest {worst * ms / 1000:F1}{(shown < 0 ? "" : $", last buildings shown at {shown / (double)Minute:F1}{(savedAt == shown ? " and saved then" : "")}")}";
                if (_match.Winner < 0 && minutes >= 60 && _wild < 0 && !_setup.Survival) Say("No end", string.Join(", ", Enumerable.Range(0, _setup.Players.Length).Select(p => $"{_match.ArmySize(p)} units {_match.Players[p].Money} money")));
                if (!twice) return;
                at = "after loading";
                if (saved != null)
                {
                    Match copy = MatchState.Load(saved).Match;
                    // The wild one and the pilot stand beside the match, so their orders were written down.
                    var own = _given.Where(o => o.Tick >= savedAt).ToList();
                    int given = 0, until = Math.Min(last, savedAt + 10 * Minute), minute = printsBefore;
                    while (copy.World.Tick < until && copy.Winner < 0)
                    {
                        while (given < own.Count && own[given].Tick <= copy.World.Tick) copy.Give(own[given++].Command);
                        Save(copy, copy.World.Tick);
                        if (copy.World.Tick > savedAt && copy.World.Tick % Chronicle.Minute == 0 && minute < chronicle.Prints.Count && copy.Fingerprint() != chronicle.Prints[minute++]) { Say("Loaded match goes another way", $"saved at {savedAt}, other at {copy.World.Tick}"); break; }
                        copy.Step();
                    }
                }
                at = "as a replay";
                if (number % 5 == 0 && !_all)
                {
                    Tape tape = Things.Read<Tape>(Things.Write(Tape.Of(_match, chronicle)));
                    (MatchState again, Projector projector) = Projector.Begin(tape);
                    while (again.Match.World.Tick < last)
                    {
                        if (again.Match.World.Tick % Chronicle.Minute == 0 && again.Match.Fingerprint() != tape.Chronicle.Prints[again.Match.World.Tick / Chronicle.Minute]) { Say("Replay goes another way", $"at {again.Match.World.Tick}"); return; }
                        int before = again.Match.World.Tick;
                        projector.Step(again.Match);
                        if (again.Match.World.Tick == before) break;
                    }
                    if (again.Match.Fingerprint() != tape.Last) Say("Replay goes another way", "at the end");
                }
            }
            catch (Exception e)
            {
                string[] where = [.. (e.StackTrace ?? "").Split('\n').Take(4).Select(l => Regex.Replace(l.Trim(), @" in .*/", " in "))];
                Say("Exception", $"{at}: {e.GetType().Name} {e.Message} {string.Join(" < ", where)}");
                if (Line == "") Line = $"{number}: {(_setup == null ? "no set-up" : Named())}: BROKEN";
            }
        }

        private string Named() => $"{_setup.Map}, {(_setup.Mission ?? (_setup.Survival ? "survival" : _setup.Harbour ? "harbour" : _setup.War != 0 ? "coast" : _setup.Mode.ToString()))}, {string.Join(" ", _setup.Players.Select(p => $"{p.Side}{p.Country?[..2]}{(p.Computer?.ToString() ?? "-")[0]}"))}, "
            + $"{_setup.Sea}, {_setup.Weather}, {_setup.Hour}{(_setup.UnlimitedMoney ? ", rich" : "")}{(_setup.Landmarks ? ", places" : "")}{(_setup.Boons ? ", powers" : "")}{(_all ? ", a giant for everybody" : _setup.Giants ? ", giants" : "")}{(_wild >= 0 ? ", wild" : "")}";

        private void Say(string kind, string what)
        {
            if (_told.Add(kind == "Stuck" ? "Stuck " + what.Split(" of ")[0] : kind + Regex.Replace(what, @"\d+", "")) && Faults.Count < 40) Faults.Add(new(number, _match?.World.Tick ?? 0, kind, what));
        }

        private void Tell()
        {
            World world = _match.World;
            Console.WriteLine($"  {world.Tick / Minute} min  " + string.Join("  ", Enumerable.Range(0, _setup.Players.Length).Select(p => $"{p}:{(_match.Players[p].Out ? "out" : $"{_match.ArmySize(p)}u {Enumerable.Range(0, world.Count).Count(i => world.Alive[i] && world.Player[i] == p && world.Kind[i] == Mover.Fixed)}b ${_match.Players[p].Money} +{_match.Players[p].Income} q{_match.Players[p].Queue.Count}")}")));
        }

        /// <summary>A match as the owner could choose it, with a leaning to what he plays most: with bases on the big maps.</summary>
        private MatchSetup Draw()
        {
            ulong seed = (ulong)_dice.NextInt64();
            MapPlan[] maps = [.. MapFile.All.Where(m => !m.Practice)], big = [.. maps.Where(m => m.Starts.Length > 2)];
            MapPlan map = onMap != null ? MapFile.Plan(onMap) : _dice.Next(6) == 0 ? maps[_dice.Next(maps.Length)] : big[_dice.Next(big.Length)];
            int what = kind switch { "bases" => 10, "survival" => 0, "mission" => 2, "vents" => 3, "harbour" => 4, "wild" => 6, "giants" => 8, "coast" => 20, _ => _dice.Next(20) };
            BotLevel Level() => (BotLevel)_dice.Next(4);
            string Land() => Country.All[_dice.Next(Country.All.Count)].Id;
            if (what == 2)
            {
                MissionPlan plan = MissionPlan.All[_dice.Next(MissionPlan.All.Count())];
                BotLevel level = Level();
                return plan.Setup(level, plan.Players[0].Base ? level : null);
            }
            if (what == 20) return OfTheCoast(seed, (BotLevel)_dice.Next(4), Level(), Land());
            var wish = new MatchSetup(seed, [], Map: map.Title, Mode: what == 3 ? MatchMode.Vents : MatchMode.Bases, Sea: _dice.Next(2) == 0 ? SeaSpeed.Normal : (SeaSpeed)_dice.Next(5), MapKnown: _dice.Next(3) == 0, UnlimitedMoney: _dice.Next(4) == 0,
                Weapons: (MassWeapons)Math.Max(0, _dice.Next(5) - 2), Landmarks: map.Starts.Length > 2 && _dice.Next(4) > 0, Weather: (WeatherChoice)_dice.Next(3), Hour: (DayChoice)_dice.Next(4), Boons: what != 3 && _dice.Next(4) > 0, Harbour: what == 4, Giants: what != 3 && (what is 8 or 9 || _dice.Next(5) > 0));
            if (what <= 1)
            {
                MatchSetup waves = MatchSetup.Survive(seed, map.Title, Level(), Level(), _dice.Next(2) == 0 ? Level() : null);
                return wish with { Survival = true, Players = [.. waves.Players.Select(p => p with { Country = Land() })] };
            }
            // Mostly few players, sometimes a full map.
            int starts = map.Starts.Length, players = starts == 2 ? _dice.Next(5) == 0 ? _dice.Next(2, 7) : 2 : _dice.Next(4) == 0 ? _dice.Next(5, starts + 1) : _dice.Next(2, 5), sides = Math.Min(players, _dice.Next(2, starts + 1));
            if (what is 6 or 7) _wild = 0;
            _all = what is 8 or 9; // a giant for everybody
            BotLevel same = Level();
            bool even = _dice.Next(2) == 0;
            return wish with { Players = [.. Enumerable.Range(0, players).Select(p => new PlayerSetup((byte)(p % sides), even ? same : Level(), Country: _dice.Next(12) == 0 ? null : Land()))] };
        }

        /// <summary>A round of a war for the coast, with a computer in the place of the player. Dice stood for the matches of the rounds before it.</summary>
        private MatchSetup OfTheCoast(ulong seed, BotLevel start, BotLevel own, string country)
        {
            int[] Open(CoastWar war) => [.. Coast.Regions.Select(r => r.Number).Where(r => war.FightFor(r) != null)];
            CoastWar war = CoastWar.Begin(seed, country, start);
            for (int rounds = _dice.Next(14); rounds > 0; rounds--)
            {
                CoastWar before = CoastWar.Read(war.Write())!;
                war.Choose(_dice.GetItems(Open(war), 1)[0]);
                war.Finish(_dice.Next(3) > 0);
                if (war.Over) { war = before; break; }
            }
            war.Choose(_dice.GetItems(Open(war), 1)[0]);
            MatchSetup fight = war.Setup();
            return fight with { Players = [fight.Players[0] with { Computer = own }, .. fight.Players[1..]] };
        }

        /// <summary>Every player who is still in gets a giant beside his base, as if his dock had just finished it. No order says so, so there is no replay of such a match.</summary>
        private void RaiseAll()
        {
            World world = _match.World;
            for (byte p = 0; p < _setup.Players.Length; p++)
                if (!_match.Players[p].Out && _match.Own(p, Role.Giant) is >= 0 and var giant) world.Add(giant, p, world.Map.Front(world.StartOf(p)));
        }

        // ---- Rules that always hold ----

        private void Rules()
        {
            World world = _match.World;
            Map map = world.Map;
            int tick = world.Tick;
            for (int i = 0; i < world.Count; i++)
            {
                if (!world.Alive[i]) continue;
                UnitType type = world.TypeOf(i);
                string Who() => $"{type.Id} of player {world.Player[i]} at {world.X[i] / 1000},{world.Y[i] / 1000}, slot {i}, {world.Order[i]}";
                if (world.Player[i] >= _setup.Players.Length) { Say("No owner", Who()); continue; }
                if (world.Team[i] != world.SideOf(world.Player[i])) Say("Wrong side", Who());
                if (_match.Players[world.Player[i]].Out && !_setup.Survival) Say("Belongs to somebody who is out", Who());
                if (world.Health[i] <= 0 || world.Health[i] > type.Health * 100) Say("Health", $"{world.Health[i]} of {type.Health * 100} {Who()}");
                if (world.X[i] < 0 || world.Y[i] < 0 || world.X[i] >= map.Wide * Map.CellSize || world.Y[i] >= map.High * Map.CellSize) { Say("Off the map", Who()); continue; }
                if (world.Kind[i] is Mover.Fixed or Mover.Air || world.IsInside(i) || world.IsLifted(i) || world.CrossingOf(i) != Crossing.None || type.IsSnare) { _still.Remove(world.IdOf(i)); continue; }
                int cell = map.CellAt(world.X[i], world.Y[i]);
                // Whoever is made begins inside his factory, and a new building may come down on somebody who drives off: only who stays there is wrong.
                bool solid = !type.IsGiant && map.IsBlocked(cell), walled = !type.IsGiant && map.HasWalls && world.Kind[i] != Mover.Foot && map.IsWalled(world.Team[i], cell);
                if (!solid && !walled) _solid.Remove(world.IdOf(i));
                else if (_solid.TryAdd(world.IdOf(i), tick)) { }
                else if (tick - _solid[world.IdOf(i)] >= SolidFor) Say(solid ? "Stands in something solid" : "Stands in a wall", $"{Who()}: {world.MindOf(i)}");
                Stands(i, tick);
            }
            for (int p = 0; p < _setup.Players.Length; p++)
            {
                PlayerState player = _match.Players[p];
                if (player.Money < 0) Say("Money", $"{player.Money} of player {p}");
                if (player.Queue.Any(j => j.Paid < 0 || j.Work < 0)) Say("Job", $"paid {player.Queue.Min(j => j.Paid)} of player {p}");
                if (player.Out && player.Queue.Count > 0) Say("Job of somebody who is out", $"player {p}");
            }
            if (tick % (30 * Second) == 0) { Ground(); Computers(tick); Docks(tick); }
            if (tick % Minute == 0)
                foreach (int id in _still.Keys.Where(id => world.SlotOf(id) < 0).ToList()) _still.Remove(id);
        }

        /// <summary>Nobody has an order for minutes and gets nowhere.</summary>
        private void Stands(int i, int tick)
        {
            World world = _match.World;
            int id = world.IdOf(i), goal = world.GoalOf(i);
            OrderKind order = world.Order[i];
            bool wants = order is OrderKind.Move or OrderKind.AttackMove or OrderKind.Attack or OrderKind.Retreat or OrderKind.Harvest or OrderKind.Unfold && !world.WaitsForTide(i)
                || order == OrderKind.Enter && !(world.BoardsOf(i) is >= 0 and var ferry && world.Destination(ferry) >= 0); // his ship may have a long way
            UnitType type = world.TypeOf(i);
            if (order == OrderKind.AttackMove && (type.Guards > 0 || type.Hacks > 0 || type.Helps)) wants = false; // it protects others and goes no further than it is safe
            long dx = 0, dy = 0;
            if (_still.TryGetValue(id, out var was)) (dx, dy) = (world.X[i] - was.X, world.Y[i] - was.Y);
            if (!wants || world.Aim[i] >= 0 || world.HasToWait(i) || was.Since == 0 || was.Order != order || was.Goal != goal || dx * dx + dy * dy > 4000L * 4000) { _still[id] = (world.X[i], world.Y[i], tick, order, goal); return; }
            if (tick - was.Since < StuckFor) return;
            Say("Stuck", $"{world.TypeOf(i).Id} of player {world.Player[i]} with {order} at {world.X[i] / 1000},{world.Y[i] / 1000} to {(goal >= 0 ? $"{world.Map.CentreX(goal) / 1000},{world.Map.CentreY(goal) / 1000}" : "nowhere")}, slot {i}: {world.MindOf(i)}{(world.IsCaught(i) ? ", caught by the sea" : "")}{(_setup.Players[world.Player[i]].Computer == null ? ", a person's" : "")}");
        }

        /// <summary>A dock with a giant in it finishes it some day, and every giant is known to the rules.</summary>
        private void Docks(int tick)
        {
            World world = _match.World;
            foreach (Giant giant in world.Giants)
                if (world.SlotOf(giant.Unit) is >= 0 and var i && giant.Falls && !_falls.TryAdd(giant.Unit, tick) && tick - _falls[giant.Unit] > Minute) Say("Never falls down", $"{world.TypeOf(i).Id} of player {world.Player[i]}");
            for (int i = 0; i < world.Count; i++)
            {
                if (!world.Alive[i]) continue;
                if (world.TypeOf(i).IsGiant && world.Giants.All(g => g.Unit != world.IdOf(i))) Say("A giant that nobody leads", $"{world.TypeOf(i).Id} of player {world.Player[i]}");
                if (world.TypeOf(i).Role != Role.GiantDock) continue;
                int far = _match.GiantAt(i), id = world.IdOf(i);
                if (far < 0 || !_docks.TryGetValue(id, out var was) || was.Far != far) { _docks[id] = (far, tick); continue; }
                if (tick - was.Since > 5 * Minute) Say("Dock stands still", $"{world.TypeOf(i).Id} of player {world.Player[i]} at {far / 10}%, money {_match.Players[world.Player[i]].Money}, {(_match.Players[world.Player[i]].LowPower ? "low power" : "power")}, {(world.Offline[i] ? "flooded" : "dry")}, {_match.Players[world.Player[i]].Queue.FirstOrDefault(j => j.Maker == id).State}, {(_setup.Players[world.Player[i]].Computer)}");
            }
        }

        /// <summary>No two buildings on the same ground.</summary>
        private void Ground()
        {
            World world = _match.World;
            var taken = new Dictionary<int, int>();
            for (int i = 0; i < world.Count; i++)
            {
                if (!world.Alive[i] || !world.TypeOf(i).IsBuilding) continue;
                foreach (int cell in world.Map.Under(world.TypeOf(i), world.CellOf(i)))
                    if (!taken.TryAdd(cell, i)) { Say("Two on the same ground", $"{world.TypeOf(i).Id} and {world.TypeOf(taken[cell]).Id} at {world.X[i] / 1000},{world.Y[i] / 1000}"); break; }
            }
        }

        /// <summary>No computer stops doing anything while it has money and something to make it with.</summary>
        private void Computers(int tick)
        {
            World world = _match.World;
            if (_setup.Mission != null) return;
            for (int p = 0; p < _setup.Players.Length; p++)
            {
                if (_setup.Players[p].Computer == null || _match.Players[p].Out || _setup.Survival && p == _setup.Players.Length - 1) continue;
                if (tick - _lastOrder[p] < IdleFor) continue;
                if (_setup.Mode == MatchMode.Vents && _match.ArmySize(p) == 0) continue;
                Say("Computer does nothing", $"player {p} ({_setup.Players[p].Computer}) since minute {_lastOrder[p] / Minute}, money {_match.Players[p].Money}, {_match.ArmySize(p)} units, {Enumerable.Range(0, world.Count).Count(i => world.Alive[i] && world.Player[i] == p && world.TypeOf(i).IsBuilding)} buildings, {_match.Players[p].Queue.Count} jobs. He has {string.Join(" ", Enumerable.Range(0, world.Count).Where(i => world.Alive[i] && world.Player[i] == p).Take(12).Select(i => world.TypeOf(i).Id))}, and waits for {string.Join(" ", _match.Players[p].Queue.Take(6).Select(j => $"{world.Types[j.Type].Id} ({j.State}, work {j.Work}, from {(world.SlotOf(j.Maker) is >= 0 and var m ? world.TypeOf(m).Id : "nobody")})"))}");
            }
        }

        /// <summary>A computer builds a line before a gun: the gun has to be there, and not on the far side of the base.</summary>
        private void Shields(Command order)
        {
            World world = _match.World;
            Map map = world.Map;
            if (_match.BuilderOf(order.Player)?.IsShield(order.Cell, order.CellEnd) != true) return;
            int home = Enumerable.Range(0, world.Count).Where(i => Has(i) && world.TypeOf(i).Role == Role.Command).Select(world.CellOf).OrderBy(c => world.Map.Between(c, world.Map.Home(world.StartOf(order.Player), Mover.Land))).FirstOrDefault(-1);
            if (home < 0) return;
            int middle = (order.Cell / map.Width + order.CellEnd / map.Width) / 2 * map.Width + (order.Cell % map.Width + order.CellEnd % map.Width) / 2;
            int[] guns = [.. Enumerable.Range(0, world.Count).Where(i => Has(i) && world.TypeOf(i).IsBuilding && world.TypeOf(i).Damage > 0).Select(world.CellOf).Where(g => map.Between(g, middle) < 50_000L * 50_000)];
            string who = $"of player {order.Player} at {middle % map.Width},{middle / map.Width}";
            if (guns.Length == 0) Say("A wall without a gun", who);
            else if (guns.All(g => map.Between(g, home) > map.Between(middle, home))) Say("A wall between its gun and the base", who);

            bool Has(int i) => world.Alive[i] && world.Player[i] == order.Player;
        }

        // ---- Orders without sense ----

        /// <summary>An order that a hand on the mouse could give, sensible or not. It may do nothing, but it must never break anything.</summary>
        private Command Nonsense()
        {
            World world = _match.World;
            byte player = (byte)_wild;
            int[] own = [.. Enumerable.Range(0, world.Count).Where(i => world.Alive[i] && world.Player[i] == player)];
            int[] seen = [.. Enumerable.Range(0, world.Count).Where(i => world.Alive[i] && world.Views[world.SideOf(player)].Sees(world.CellOf(i)))];
            int[] some = own.Length == 0 ? [] : _dice.Next(4) switch { 0 => own, 1 => [own[_dice.Next(own.Length)]], _ => [.. own.Where(_ => _dice.Next(4) == 0)] };
            // Mostly near something of his own, sometimes anywhere.
            int Place()
            {
                if (own.Length == 0 || _dice.Next(4) == 0) return world.Map.CellAt(_dice.Next(world.Map.Wide) * Map.CellSize, _dice.Next(world.Map.High) * Map.CellSize);
                int near = own[_dice.Next(own.Length)];
                return world.Map.CellAt(Math.Clamp(world.X[near] + _dice.Next(-90_000, 90_000), 0, world.Map.Wide * Map.CellSize - 1), Math.Clamp(world.Y[near] + _dice.Next(-90_000, 90_000), 0, world.Map.High * Map.CellSize - 1));
            }
            OrderKind[] kinds = Enum.GetValues<OrderKind>();
            OrderKind order = _dice.Next(3) == 0 ? (OrderKind[])[OrderKind.Build, OrderKind.Place, OrderKind.Wall, OrderKind.Sell, OrderKind.Repair] is var often ? often[_dice.Next(often.Length)] : default : kinds[_dice.Next(kinds.Length)];
            int cell = Place(), target = seen.Length > 0 && _dice.Next(3) > 0 ? world.IdOf(seen[_dice.Next(seen.Length)]) : -1, type = _dice.Next(-1, world.Types.Kinds.Count);
            List<Job> ready = [.. _match.Players[player].Queue.Where(j => j.Ready)];
            if (order == OrderKind.Place && ready.Count > 0) type = ready[_dice.Next(ready.Count)].Type;
            if (order == OrderKind.UseBoon || order == OrderKind.ChooseBoon) type = _dice.Next(-1, 30);
            if (order == OrderKind.AskAllies) type = _dice.Next(-1, _setup.Players.Length);
            if (order is OrderKind.Sell) some = [.. some.Where(i => !world.TypeOf(i).KeepsAlive || _dice.Next(200) == 0).Take(1)]; // or he is out after a minute
            if (order is OrderKind.SetStance) cell = _dice.Next(4);
            if (order is OrderKind.SetAuto or OrderKind.SetCare or OrderKind.SetAtOnce or OrderKind.Repair) cell = _dice.Next(-1, 6);
            if (order is OrderKind.AwaitTide) cell = _dice.Next(4);
            int end = _dice.Next(2) == 0 ? -1 : Place();
            if (order is OrderKind.LayMines) target = _dice.Next(-1, 2);
            return new Command(player, order, cell, target, [.. some.Select(world.IdOf)], CellEnd: end, Queue: _dice.Next(4) == 0, Type: type, Legs: _dice.Next(3) == 0);
        }
    }
}
