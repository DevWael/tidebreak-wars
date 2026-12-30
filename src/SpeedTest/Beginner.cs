using System.Globalization;
using System.Runtime.CompilerServices;
using TidebreakWars.Rules;

/// <summary>
/// Somebody who plays for the first time, against a computer: he builds what the menu offers, a few of everything, sends all he has to the enemy
/// start with one order, and whatever comes later after it in handfuls. He repairs nothing, uses no power and knows no counters. It shows whether
/// a level can be beaten without knowing the game, and what his army dies of.
/// </summary>
internal static class Beginner
{
    private const int Second = Tide.TicksPerSecond, Minute = 60 * Second;
    private const long There = 130_000;             // mm around the enemy start: he is in the base
    private static readonly string[] _coasts = [Map.WaddenSea, "White Sea", "Nile Delta", "Strait of Malacca"];
    private static readonly string[] _causes = ["turrets", "vehicles", "soldiers", "ships", "aircraft", "giants", "drowned", "mines, powers, sky"];
    private const int Drowned = 6, Other = 7;

    /// <param name="First">How many units he waits for before he attacks.</param>
    /// <param name="Handful">How many later ones he sends at once.</param>
    internal sealed record Style(string Name, int First, int Handful);

    /// <summary>What one match has shown.</summary>
    internal sealed class Tale
    {
        public string Name = "", Enemy = "", Coast = "";
        public double Won, Minutes, FirstAttack = -1, FirstThere = -1, LastThere = -1, OwnMoney;
        public int Sent, Lost, Reached, FirstWave, Defenders, DefenderWorth, FirstWorth, Turrets, Walls, Buildings, Cores, Attacks;
        public int[] Fell = new int[_causes.Length], Army = new int[4], Theirs = new int[4], Vents = new int[4], TheirVents = new int[4], Guns = new int[4]; // at 5, 10, 15 and 20 minutes: the armies in brine-fire, extractors, and turrets of the enemy
        public long[] Harm = new long[_causes.Length];
        public Dictionary<string, int> Killers = [];
        public Dictionary<int, int> VentHit = [];
        public double FirstVentLost = -1;
        public int VentsLost;
        public int LostThere, LostAway, LostHome, TheirLost;
        internal int[] LastHit = [];                // for each slot the type that hit it last, or -1
    }

    public static int Show(int matches, BotLevel level, string? coast, SeaSpeed sea, string[] words)
    {
        string? Said(string name) => words.FirstOrDefault(w => w.StartsWith(name + "="))?[(name.Length + 1)..];
        int from = int.Parse(Said("from") ?? "1"), most = int.Parse(Said("minutes") ?? "30");
        bool rich = words.Contains("rich"), story = words.Contains("story");
        string[] coasts = coast == null ? _coasts : coast.Split(',');
        Style[] styles = [.. new Style[] { new("sends", 15, 5), new("hoarder", 40, 40) }.Where(s => Said("style") is not { } only || s.Name == only)];
        var tales = new Tale[matches];
        var open = new ConditionalWeakTable<World, Tale>();
        World.Harmed = (world, by, victim, harm) =>
        {
            if (!open.TryGetValue(world, out Tale? tale) || world.Player[by] == world.Player[victim]) return;
            if (world.TypeOf(victim).OnVent && world.Player[victim] == tale.LastHit[^1]) tale.VentHit[world.Type[by]] = tale.VentHit.GetValueOrDefault(world.Type[by]) + harm;
            if (world.TypeOf(victim).IsBuilding || tale.LastHit.Length == 0 || tale.LastHit[^1] != world.Player[victim]) return;
            tale.Harm[CauseOf(world.TypeOf(by))] += (long)world.TypeOf(victim).Cost * harm / (world.TypeOf(victim).Health * 100);
            tale.LastHit[victim] = world.Type[by];
        };
        Parallel.For(0, matches, new ParallelOptions { MaxDegreeOfParallelism = int.Parse(Said("threads") ?? "2") }, n =>
        {
            tales[n] = Play(from + n, coasts[n % coasts.Length], styles[n / coasts.Length % styles.Length], level, sea, rich, most, open);
            if (story) lock (tales) Console.WriteLine(Line(tales[n]));
        });
        World.Harmed = null;
        Console.WriteLine($"{matches} matches against {level}{(rich ? ", unlimited money" : "")}, from {from}, at most {most} minutes, on {string.Join(", ", coasts)}");
        foreach (var part in tales.GroupBy(t => t.Name)) Tell(part.Key, [.. part]);
        foreach (var part in tales.GroupBy(t => t.Coast)) Console.WriteLine($"  {part.Key,-18} {Ends([.. part])}");
        if (styles.Length > 1) Tell("both", tales);
        return 0;
    }

    private static string Line(Tale t) => string.Create(CultureInfo.InvariantCulture, $"{t.Coast,-18} {t.Name,-8} against {t.Enemy,-12} {(t.Won == 1 ? "won" : t.Won == 0 ? "lost" : "open")} {t.Minutes:F1} min, attack {t.FirstAttack:F1}, sent {t.Sent} lost {t.Lost}, destroyed {t.Buildings} ({t.Cores}), army {string.Join('/', t.Army)} theirs {string.Join('/', t.Theirs)}, fell {string.Join(' ', t.Fell)}");

    private static string Ends(Tale[] all)
    {
        Tale[] won = [.. all.Where(t => t.Won == 1)];
        return string.Create(CultureInfo.InvariantCulture, $"won {won.Length}, lost {all.Count(t => t.Won == 0)}, open {all.Count(t => t.Won == 0.5)} of {all.Length} ({100.0 * won.Length / all.Length:F0}% won); {all.Average(t => t.Minutes):F1} minutes, a win {(won.Length > 0 ? won.Average(t => t.Minutes) : 0):F1} ({(won.Length > 0 ? won.Min(t => t.Minutes) : 0):F0} to {(won.Length > 0 ? won.Max(t => t.Minutes) : 0):F0})");
    }

    private static void Tell(string name, Tale[] all)
    {
        string Mean(Func<Tale, double> of, string form = "F1") => all.Average(of).ToString(form, CultureInfo.InvariantCulture);
        string Four(Func<Tale, int[]> of, string form = "F1") => string.Join(' ', Enumerable.Range(0, 4).Select(k => all.Where(t => t.Minutes >= 5 * k + 5).Select(t => (double)of(t)[k]).DefaultIfEmpty().Average().ToString(form, CultureInfo.InvariantCulture)));
        Console.WriteLine($"{name}: {Ends(all)}");
        Console.WriteLine($"  sent {Mean(t => t.Sent)}, lost {Mean(t => t.Lost)}; of the enemy destroyed: buildings {Mean(t => t.Buildings)}, of those that make something {Mean(t => t.Cores)}, units {Mean(t => t.TheirLost)}");
        Tale[] there = [.. all.Where(t => t.FirstThere >= 0)];
        if (there.Length > 0)
            Console.WriteLine(string.Create(CultureInfo.InvariantCulture, $"  first attack after {all.Where(t => t.FirstAttack >= 0).Select(t => t.FirstAttack).DefaultIfEmpty().Average():F1} min with {there.Average(t => t.FirstWave):F0} units for {there.Average(t => t.FirstWorth):F0}; {there.Average(t => 100.0 * t.Reached / Math.Max(1, t.FirstWave)):F0}% come into the base, the last {there.Average(t => t.LastThere - t.FirstThere):F0} s after the first; there stand {there.Average(t => t.Defenders):F1} units for {there.Average(t => t.DefenderWorth):F0}, {there.Average(t => t.Turrets):F1} turrets, {there.Average(t => t.Walls):F0} pieces of wall ({there.Length} matches)"));
        Console.WriteLine($"  army at 5, 10, 15, 20 min: his {Four(t => t.Army, "F0")}, the enemy's {Four(t => t.Theirs, "F0")}; extractors {Four(t => t.Vents)} and {Four(t => t.TheirVents)}, turrets of the enemy {Four(t => t.Guns)}; his money at the end {Mean(t => t.OwnMoney, "F0")}; waves of the enemy {Mean(t => t.Attacks)}");
        double fell = Math.Max(1, all.Sum(t => t.Fell.Sum())), harm = Math.Max(1, all.Sum(t => t.Harm.Sum()));
        Console.WriteLine($"  killed by: " + string.Join(", ", _causes.Select((c, k) => $"{c} {100 * all.Sum(t => t.Fell[k]) / fell:F0}% ({100 * all.Sum(t => t.Harm[k]) / harm:F0}% of the harm)")));
        Console.WriteLine($"  where: at the enemy base {100 * all.Sum(t => t.LostThere) / fell:F0}%, on the way {100 * all.Sum(t => t.LostAway) / fell:F0}%, at home {100 * all.Sum(t => t.LostHome) / fell:F0}%");
        Console.WriteLine($"  extractors lost {Mean(t => t.VentsLost)}, the first after {all.Where(t => t.FirstVentLost >= 0).Select(t => t.FirstVentLost).DefaultIfEmpty().Average():F1} min, before minute 5 in {all.Count(t => t.FirstVentLost is >= 0 and < 5)}: " + string.Join(", ", all.SelectMany(t => t.VentHit).GroupBy(k => k.Key).Select(g => (g.Key, Sum: g.Sum(k => (long)k.Value))).OrderByDescending(k => k.Sum).Take(8).Select(k => $"{Catalogue.Standard[k.Key].Id} {k.Sum / 100_000}")));
        Console.WriteLine("  the killers: " + string.Join(", ", all.SelectMany(t => t.Killers).GroupBy(k => k.Key).Select(g => (g.Key, Sum: g.Sum(k => k.Value))).OrderByDescending(k => k.Sum).Take(14).Select(k => $"{k.Key} {100 * k.Sum / fell:F0}%")));
    }

    private static int CauseOf(UnitType by) => by.IsBuilding ? 0 : by.IsGiant ? 5 : by.Mover switch { Mover.Ship => 3, Mover.Air => 4, Mover.Foot => 2, _ => 1 };

    private static Tale Play(int seed, string coast, Style style, BotLevel level, SeaSpeed sea, bool rich, int most, ConditionalWeakTable<World, Tale> open)
    {
        // By turns he sits on each side of the map, and by turns in each union.
        byte own = (byte)(seed / 8 % 2), foe = (byte)(1 - own);
        Country[] nato = [.. Country.All.Where(c => c.Union == Union.Nato)], soviet = [.. Country.All.Where(c => c.Union != Union.Nato)];
        string a = nato[seed * 3 % nato.Length].Id, b = soviet[(seed + seed / 5) % soviet.Length].Id;
        if (seed / 16 % 2 == 1) (a, b) = (b, a);
        var players = new PlayerSetup[2];
        (players[own], players[foe]) = (new(own, null, Country: a), new(foe, level, Country: b));
        var setup = new MatchSetup((ulong)seed, players, Map: coast, Mode: MatchMode.Bases) with { Sea = sea, SeaFrom = Middle.Begins, UnlimitedMoney = rich, Boons = true, Giants = true, Landmarks = true, Weather = WeatherChoice.Sometimes };
        var match = new Match(setup);
        // before: the rules of 0.25. before=march or before=money: only that one as it was. of=me or of=him: only for the person or only for the computers.
        string old = Environment.GetCommandLineArgs().FirstOrDefault(a => a.StartsWith("before")) ?? "", of = Environment.GetCommandLineArgs().FirstOrDefault(a => a.StartsWith("of="))?[3..] ?? "all";
        for (int p = 0; p < match.Players.Length && old != ""; p++)
        {
            if (of == "me" && match.Setup.Players[p].Computer != null || of == "him" && match.Setup.Players[p].Computer == null) continue;
            if (old != "before=money") match.World.Wits[p] = Wit.All & ~Wit.Closes;
            if (old != "before=march") match.Players[p].Purse = Purse.Everybody;
        }
        World world = match.World;
        var tale = new Tale { Name = style.Name, Coast = coast, Enemy = b, LastHit = new int[world.X.Length + 1] };
        Array.Fill(tale.LastHit, -1);
        tale.LastHit[^1] = own;
        open.Add(world, tale);
        var pilot = new Pilot(match, own, foe, style, tale, (ulong)seed);
        world.KeepEvents = true;
        while (match.Winner < 0 && world.Tick < most * Minute)
        {
            pilot.Think();
            match.Step();
            pilot.Watch();
            world.Events.Clear();
        }
        open.Remove(world);
        (tale.Won, tale.Minutes, tale.OwnMoney) = (match.Winner == own ? 1 : match.Winner < 0 ? 0.5 : 0, world.Tick / (double)Minute, match.Players[own].Money);
        return tale;
    }

    internal sealed class Pilot
    {
        private readonly Match _match;
        private readonly World _world;
        private readonly byte _own, _foe;
        private readonly Style _style;
        private readonly Tale _tale;
        private readonly int _home, _goal, _front;
        private readonly Role[] _plan;
        private readonly HashSet<int> _sent = [], _first = [], _arrived = [];
        private Random64 _dice;
        private int _next, _tried, _card, _guard = -1, _visited = -Minute;

        public Pilot(Match match, byte own, byte foe, Style style, Tale tale, ulong seed)
        {
            (_match, _world, _own, _foe, _style, _tale) = (match, match.World, own, foe, style, tale);
            (_home, _goal, _front) = (Map.Home(_world.StartOf(own), Mover.Land), Map.Home(_world.StartOf(foe), Mover.Land), Map.Front(_world.StartOf(own)));
            _dice = new Random64(seed * 101 + 7);
            for (int n = 0; n < 5; n++) _dice.Next(2);
            _next = (20 + _dice.Next(11)) * Second;
            _card = _dice.Next(20);
            // In the order in which the menu lights them up.
            _plan = [Role.Power, Role.Extractor, Role.Barracks, Role.GoldRefinery, Role.Factory, Role.Extractor, Role.Turret, Role.Tech, Role.Power, Role.Extractor, Role.Turret, Role.Airfield, Role.Factory, Role.Power, Role.Extractor];
        }

        private static readonly bool _byMoney = Environment.GetCommandLineArgs().Contains("looks=money");
        private Map Map => _world.Map;
        private PlayerState Me => _match.Players[_own];
        private TeamView View => _world.Views[_own];
        private long Far(int a, int b) { long x = Map.CentreX(a) - Map.CentreX(b), y = Map.CentreY(a) - Map.CentreY(b); return x * x + y * y; }
        private bool Near(int cell, int place, long far) => Far(cell, place) < far * far;
        private IEnumerable<int> Of(byte player) => Enumerable.Range(0, _world.Count).Where(i => _world.Alive[i] && _world.Player[i] == player && !_world.TypeOf(i).IsOfPlace);
        private static bool Fights(UnitType type) => type is { IsBuilding: false, Damage: > 0, IsGiant: false } && type.Role is not (Role.Scout or Role.GoldTruck);
        private void Give(OrderKind kind, int cell, IEnumerable<int> units) => _match.Give(new Command(_own, kind, cell, -1, [.. units.Select(_world.IdOf)]));

        /// <summary>One order every few seconds: he looks, thinks and finds the button.</summary>
        public void Think()
        {
            if (_world.Tick < _next) return;
            _next = _world.Tick + (3 + _dice.Next(4)) * Second;
            int[] mine = [.. Of(_own)];
            if (PlaceBuilding() || Attack(mine) || TakeVent(mine) || OrderBuilding(mine)) return;
            // What he has ordered does not move: he orders no more. looks=money: he goes by the number of his money and not by the state of each job, which means
            // something else since only one at a time is paid for (docs/arrive-together.md).
            if (_byMoney ? Me.Money < 100 || Me.Queue.Any(j => j.Ready) : Me.Queue.Any(j => j.State == JobState.NoMoney || j.Ready)) return;
            OrderUnit(mine);
        }

        private bool PlaceBuilding()
        {
            foreach (Job job in Me.Queue.Where(j => j.Ready).ToArray())
            {
                UnitType type = _world.Types[job.Type];
                if (type.OnVent)
                {
                    int vent = Enumerable.Range(0, _match.Owner.Length).Where(v => _match.Owner[v] == _own && _match.Extractors[v] < 0).OrderBy(v => Far(_home, Map.Vents[v].Cell)).FirstOrDefault(-1);
                    if (vent < 0) continue;
                    int at = Map.Vents[vent].Cell;
                    bool legs = _match.WantsLegs(job.Type, at); // the mouse has them on where the sea comes
                    if (legs && _match.CheckPlace(_own, job.Type, at, legs) == Site.NoMoney) legs = false;
                    if (_match.CheckPlace(_own, job.Type, at, legs) != Site.Fine) continue;
                    _match.Give(new Command(_own, OrderKind.Place, at, -1, [], Type: job.Type, Legs: legs));
                    return true;
                }
                int middle = type.Tab == Tab.Defences ? _front : _home;
                for (int n = 0; n < 400; n++)
                {
                    double turn = _tried * 2.4, far = 6 + Math.Sqrt(_tried) * 1.6;
                    _tried = (_tried + 1) % 2500;
                    int x = middle % Map.Width + (int)(Math.Cos(turn) * far), y = middle / Map.Width + (int)(Math.Sin(turn) * far);
                    if (x < 0 || y < 0 || x >= Map.Wide || y >= Map.High || y * Map.Width + x is var cell && _match.CheckPlace(_own, job.Type, cell, _match.WantsLegs(job.Type, cell), tidy: true) != Site.Fine) continue;
                    _match.Give(new Command(_own, OrderKind.Place, y * Map.Width + x, -1, [], Type: job.Type, Legs: _match.WantsLegs(job.Type, y * Map.Width + x)));
                    _tried = 0;
                    return true;
                }
            }
            return false;
        }

        /// <summary>All that stand at home go to the enemy start. Those who are done there go for the nearest building that he sees.</summary>
        private bool Attack(int[] mine)
        {
            int[] ready = [.. mine.Where(i => i != _guard && Fights(_world.TypeOf(i)) && !_world.IsAboard(i) && _world.Order[i] == OrderKind.None && !Near(_world.CellOf(i), _goal, There))];
            int[] home = [.. ready.Where(i => !_sent.Contains(_world.IdOf(i)))];
            if (home.Length >= (_tale.FirstAttack < 0 ? _style.First : _style.Handful))
            {
                foreach (int i in ready) _sent.Add(_world.IdOf(i));
                if (_tale.FirstAttack < 0)
                {
                    _tale.FirstAttack = _world.Tick / (double)Minute;
                    foreach (int i in ready) { _first.Add(_world.IdOf(i)); _tale.FirstWorth += _world.TypeOf(i).Cost; }
                    _tale.FirstWave = ready.Length;
                }
                _tale.Sent = _sent.Count;
                Give(OrderKind.AttackMove, _goal, ready);
                return true;
            }
            int[] done = [.. mine.Where(i => Fights(_world.TypeOf(i)) && _world.Order[i] == OrderKind.None && _world.Aim[i] < 0 && _sent.Contains(_world.IdOf(i)))];
            if (done.Length == 0) return false;
            int next = Of(_foe).Where(i => _world.TypeOf(i).IsBuilding && (View.CanSee(i) || View.Remembers(i))).OrderBy(i => Far(_world.CellOf(i), _world.CellOf(done[0]))).FirstOrDefault(-1);
            int goal = next >= 0 ? _world.CellOf(next) : _goal;
            if (next < 0 && done.All(i => Near(_world.CellOf(i), _goal, 60_000))) return false;
            Give(OrderKind.AttackMove, goal, done);
            return true;
        }

        /// <summary>One of his first vehicles goes from vent to vent.</summary>
        private bool TakeVent(int[] mine)
        {
            if (_match.Owner.Where((o, v) => o == _own && _match.Extractors[v] < 0).Any() || mine.Count(i => _world.TypeOf(i).OnVent) >= 4) return false; // one after the other
            if (_guard < 0 || !_world.Alive[_guard] || _world.Player[_guard] != _own) _guard = mine.Where(i => _world.TypeOf(i).Role == Role.Raider).FirstOrDefault(-1);
            if (_guard < 0) _guard = mine.Where(i => Fights(_world.TypeOf(i)) && _world.Kind[i] == Mover.Land && !_sent.Contains(_world.IdOf(i))).FirstOrDefault(-1);
            if (_guard < 0 || _world.Order[_guard] != OrderKind.None || _world.Aim[_guard] >= 0) return false;
            int vent = Enumerable.Range(0, _match.Owner.Length).Where(v => _match.Owner[v] != _own && _match.Extractors[v] < 0 && Map.Vents[v].Cell is var cell && Far(cell, _home) < Far(cell, _goal)).OrderBy(v => Far(_home, Map.Vents[v].Cell)).FirstOrDefault(-1);
            if (vent < 0 || Near(_world.CellOf(_guard), Map.Vents[vent].Cell, 12_000)) return false;
            Give(OrderKind.Move, Map.Vents[vent].Cell, [_guard]);
            return true;
        }

        private bool OrderBuilding(int[] mine)
        {
            if (Me.Queue.Any(j => _world.Types[j.Type].IsBuilding)) return false;
            var wanted = new Dictionary<int, int>();
            foreach (Role role in _plan)
            {
                int type = _match.Own(_own, role);
                if (type < 0 || _match.WhyNot(_own, type) != Lack.None) continue;
                int so = wanted[type] = wanted.GetValueOrDefault(type) + 1;
                if (mine.Count(i => _world.Type[i] == type) >= so || role == Role.Extractor && !_match.Owner.Where((o, v) => o == _own && _match.Extractors[v] < 0).Any()) continue;
                return Order(type);
            }
            if (Me.LowPower) return Order(_match.Own(_own, Role.Power));
            return Me.Money > 4000 && mine.Count(i => _world.TypeOf(i).Role == Role.Factory) < 4 && Order(_match.Own(_own, Me.PowerMade - Me.PowerUsed < 20 ? Role.Power : Role.Factory));
        }

        private bool Order(int type)
        {
            int maker = _match.MakerFor(_own, type);
            if (maker < 0 || _match.WhyNot(_own, type) != Lack.None) return false;
            _match.Give(new Command(_own, OrderKind.Build, -1, -1, [maker], Type: type));
            return true;
        }

        /// <summary>Card after card through the pages of the menu, without a thought of what the enemy has. Where two are in the queue already he waits for them.</summary>
        private void OrderUnit(int[] mine)
        {
            int[] makers = [.. mine.Where(i => _world.TypeOf(i).Role is Role.Factory or Role.Barracks or Role.Airfield).DistinctBy(i => _world.Type[i])];
            int[] cards = [.. makers.SelectMany(i => _match.Offers(_own, _world.Type[i])).Distinct().Where(t => _world.Types[t].Upgrade == null && Fights(_world.Types[t]) && _match.WhyNot(_own, t) == Lack.None)];
            if (cards.Length == 0) return;
            int card = cards[_card % cards.Length], maker = _match.MakerFor(_own, card);
            Job[] busy = [.. Me.Queue.Where(j => j.Maker == maker)];
            if (busy.Length >= 2 && busy.All(j => j.State != JobState.NoPad)) return;
            _card += 1 + _dice.Next(3);
            if (busy.Length < 2) _match.Give(new Command(_own, OrderKind.Build, -1, -1, [maker], Type: card));
        }

        /// <summary>Only counts, for the table: it sees what he does not.</summary>
        public void Watch()
        {
            foreach (Event e in _world.Events)
            {
                if (e.Kind is not (EventKind.Destroyed or EventKind.Drowned)) continue;
                UnitType type = _world.TypeOf(e.Unit);
                if (_world.Player[e.Unit] == _foe)
                {
                    if (type.IsBuilding) { _tale.Buildings++; if (type.IsCore) _tale.Cores++; } else _tale.TheirLost++;
                    continue;
                }
                if (type.OnVent) { _tale.VentsLost++; if (_tale.FirstVentLost < 0) _tale.FirstVentLost = _world.Tick / (double)Minute; }
                if (type.IsBuilding || !Fights(type)) continue;
                if (_sent.Contains(_world.IdOf(e.Unit))) _tale.Lost++;
                int by = _tale.LastHit[e.Unit], cause = e.Kind == EventKind.Drowned ? Drowned : by < 0 ? Other : CauseOf(_world.Types[by]);
                _tale.Fell[cause]++;
                string name = by >= 0 && cause != Drowned ? _world.Types[by].Id : _causes[cause];
                _tale.Killers[name] = _tale.Killers.GetValueOrDefault(name) + 1;
                int cell = _world.CellOf(e.Unit);
                if (Near(cell, _goal, There + 40_000)) _tale.LostThere++; else if (Near(cell, _home, There)) _tale.LostHome++; else _tale.LostAway++;
                _tale.LastHit[e.Unit] = -1;
            }
            int tick = _world.Tick;
            if (tick % (5 * Minute) == 0 && tick / (5 * Minute) is >= 1 and <= 4 and var part)
            {
                (_tale.Army[part - 1], _tale.Theirs[part - 1]) = (Of(_own).Where(i => Fights(_world.TypeOf(i))).Sum(i => _world.TypeOf(i).Cost), Of(_foe).Where(i => Fights(_world.TypeOf(i))).Sum(i => _world.TypeOf(i).Cost));
                (_tale.Vents[part - 1], _tale.TheirVents[part - 1], _tale.Guns[part - 1]) = (Of(_own).Count(i => _world.TypeOf(i).OnVent), Of(_foe).Count(i => _world.TypeOf(i).OnVent), Of(_foe).Count(i => _world.TypeOf(i) is { IsBuilding: true, Damage: > 0 }));
            }
            if (tick % (10 * Second) == 0 && Of(_foe).Count(i => Fights(_world.TypeOf(i)) && Near(_world.CellOf(i), _home, There)) >= 2)
            {
                if (tick - _visited > Minute) _tale.Attacks++;
                _visited = tick;
            }
            if (tick % 10 != 0) return;
            for (int i = 0; i < _world.Count; i++) if (_world.Alive[i] && _world.Born[i] >= tick - 10) _tale.LastHit[i] = -1; // a new one in an old slot
            if (_first.Count == 0 || _arrived.Count == _first.Count) return;
            foreach (int id in _first)
            {
                if (_arrived.Contains(id) || _world.SlotOf(id) is not (>= 0 and var i) || !Near(_world.CellOf(i), _goal, There)) continue;
                _arrived.Add(id);
                (_tale.Reached, _tale.LastThere) = (_arrived.Count, tick / (double)Second);
                if (_tale.FirstThere >= 0) continue;
                _tale.FirstThere = _tale.LastThere;
                int[] there = [.. Of(_foe).Where(u => Near(_world.CellOf(u), _goal, There + 40_000) && _world.TypeOf(u).Damage > 0)];
                int[] army = [.. there.Where(u => !_world.TypeOf(u).IsBuilding)];
                (_tale.Defenders, _tale.DefenderWorth, _tale.Turrets) = (army.Length, army.Sum(u => _world.TypeOf(u).Cost), there.Length - army.Length);
                _tale.Walls = _world.Walls.Count(w => w.Player == _foe);
            }
        }
    }
}
