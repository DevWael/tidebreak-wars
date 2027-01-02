using TidebreakWars.Rules;

/// <summary>
/// A person who is slow: he never touches the keyboard, and gives one order every eight seconds: one building, one unit, one place, or one order for all tanks at home. He knows the game a little: gold early,
/// two guns at the front, an army before he goes, and not into water that is about to rise. He repairs nothing, chooses no power, and builds no giant and no big weapon. He should win Easy always, and Medium about
/// one time in three: docs/fair-countries.md. Rules.Tests plays him too.
/// </summary>
internal sealed class SlowHand(Match match, byte own, byte foe, ulong seed)
{
    public const int Every = 8 * Second;
    private const int Second = Tide.TicksPerSecond, Minute = 60 * Second;
    private readonly int Later = match.Setup.Players[foe].Computer == BotLevel.Easy ? 8 : Wait.Later; // so many units he waits for before he sends more
    private readonly int First = match.Setup.Players[foe].Computer == BotLevel.Easy ? 14 : Wait.First; // and before he goes: he knows whom he has chosen
    private const long HisBase = 130_000, Close = 110_000; // mm
    private static readonly Role[] Plan = [Role.Power, Role.Extractor, Role.GoldRefinery, Role.Barracks, Role.Factory, Role.Extractor, Role.Turret, Role.Tech, Role.Power, Role.Extractor, Role.Turret, Role.Factory, Role.Power, Role.Extractor, Role.Turret, Role.AntiAir, Role.Turret, Role.Power];
    private static readonly Role[] Army = [Role.Tank, Role.Rifles, Role.Tank, Role.Rockets, Role.Tank, Role.Rifles];

    private readonly World _world = match.World;
    private readonly int _home = match.World.Map.Home(match.World.StartOf(own), Mover.Land), _goal = match.World.Map.Home(match.World.StartOf(foe), Mover.Land), _front = match.World.Map.Front(match.World.StartOf(own));
    private readonly HashSet<int> _sent = [];
    private int _next = (int)(seed % 8) * Second + Every, _tried, _card, _taker = -1, _defended = -Minute;
    internal static (int First, int Later) Wait = (26, 14);
    public int Orders { get; private set; }
    /// <summary>When he first went, in ticks, or -1.</summary>
    public int Went { get; private set; } = -1;

    private Map Map => _world.Map;
    private PlayerState Me => match.Players[own];
    private TeamView View => _world.Views[own];
    private long Far(int a, int b) { long x = Map.CentreX(a) - Map.CentreX(b), y = Map.CentreY(a) - Map.CentreY(b); return x * x + y * y; }
    private IEnumerable<int> Of(byte player) => Enumerable.Range(0, _world.Count).Where(i => _world.Alive[i] && _world.Player[i] == player && !_world.TypeOf(i).IsOfPlace);
    private static bool Fights(UnitType type) => type is { IsBuilding: false, Damage: > 0, IsGiant: false } && type.Role is not (Role.Scout or Role.GoldTruck) && type.Mover is not (Mover.Ship or Mover.Air);
    private bool Give(Command command) { match.Give(command); Orders++; return true; }
    private bool Send(OrderKind kind, int cell, IEnumerable<int> units) => Give(new Command(own, kind, cell, -1, [.. units.Select(_world.IdOf)]));

    public void Think()
    {
        if (_world.Tick < _next || Me.Out) return;
        _next = _world.Tick + Every;
        int[] mine = [.. Of(own)];
        _ = Defend(mine) || Place() || Truck(mine) || Take(mine) || Structure(mine) || Go(mine) || Unit(mine) || Look();
    }

    private bool Defend(int[] mine)
    {
        if (_world.Tick - _defended < 24 * Second) return false;
        int[] home = [.. mine.Where(i => Fights(_world.TypeOf(i)) && i != _taker && Far(_world.CellOf(i), _home) < 200_000L * 200_000)];
        int enemy = Of(foe).Where(i => !_world.TypeOf(i).IsBuilding && _world.TypeOf(i).Damage > 0 && _world.Kind[i] != Mover.Air && View.CanSee(i) && Far(_world.CellOf(i), _home) < Close * Close).OrderBy(i => Far(_world.CellOf(i), _home)).FirstOrDefault(-1);
        if (enemy < 0 || home.Length == 0) return false;
        _defended = _world.Tick;
        return Send(OrderKind.AttackMove, _world.CellOf(enemy), home);
    }

    private bool Place()
    {
        foreach (Job job in Me.Queue.Where(j => j.Ready).ToArray())
        {
            UnitType type = _world.Types[job.Type];
            if (type.OnVent)
            {
                int vent = Enumerable.Range(0, match.Owner.Length).Where(v => match.Owner[v] == own && match.Extractors[v] < 0).OrderBy(v => Far(_home, Map.Vents[v].Cell)).FirstOrDefault(-1);
                if (vent < 0) continue;
                int at = Map.Vents[vent].Cell;
                bool legs = match.WantsLegs(job.Type, at);
                if (legs && match.CheckPlace(own, job.Type, at, legs) == Site.NoMoney) legs = false;
                if (match.CheckPlace(own, job.Type, at, legs) != Site.Fine) continue;
                return Give(new Command(own, OrderKind.Place, at, -1, [], Type: job.Type, Legs: legs));
            }
            int field = type.Role == Role.GoldRefinery ? Enumerable.Range(0, match.Gold.Length).Where(f => match.Gold[f].Seen[own] > 0).OrderBy(f => Far(match.Gold[f].Cell, _home)).FirstOrDefault(-1) : -1;
            int middle = field >= 0 ? match.Gold[field].Cell : type.Tab == Tab.Defences ? _front : _home;
            for (int n = 0; n < 900; n++)
            {
                double turn = _tried * 2.4, far = 4 + Math.Sqrt(_tried) * 1.6;
                _tried = (_tried + 1) % 2500;
                int x = middle % Map.Width + (int)(Math.Cos(turn) * far), y = middle / Map.Width + (int)(Math.Sin(turn) * far);
                if (x < 0 || y < 0 || x >= Map.Wide || y >= Map.High || y * Map.Width + x is var cell && match.CheckPlace(own, job.Type, cell, match.WantsLegs(job.Type, cell), tidy: true) != Site.Fine) continue;
                _tried = 0;
                return Give(new Command(own, OrderKind.Place, y * Map.Width + x, -1, [], Type: job.Type, Legs: match.WantsLegs(job.Type, y * Map.Width + x)));
            }
        }
        return false;
    }

    /// <summary>The refinery shows that it has no truck, and one press orders one.</summary>
    private bool Truck(int[] mine)
    {
        int type = match.Own(own, Role.GoldTruck);
        return match.HasGold && type >= 0 && mine.Any(i => _world.TypeOf(i).Role == Role.GoldRefinery) && mine.Count(i => _world.Type[i] == type) < 2 && !Me.Queue.Any(j => j.Type == type) && Order(type);
    }

    /// <summary>One vehicle goes from vent to vent on his own half, one after the other.</summary>
    private bool Take(int[] mine)
    {
        if (_taker < 0 || !_world.Alive[_taker] || _world.Player[_taker] != own) _taker = mine.Where(i => Fights(_world.TypeOf(i)) && !_sent.Contains(_world.IdOf(i))).OrderBy(i => _world.TypeOf(i).Role == Role.Raider ? 0 : 1).FirstOrDefault(-1);
        if (_taker < 0 || _world.Order[_taker] != OrderKind.None || _world.Aim[_taker] >= 0) return false;
        int vent = Enumerable.Range(0, match.Owner.Length).Where(v => match.Owner[v] != own && match.Extractors[v] < 0 && Map.Vents[v].Cell is var cell && Far(cell, _home) < Far(cell, _goal)).OrderBy(v => Far(_home, Map.Vents[v].Cell)).FirstOrDefault(-1);
        bool enough = match.Owner.Where((o, v) => o == own && match.Extractors[v] < 0).Any() || mine.Count(i => _world.TypeOf(i).OnVent) >= 5;
        if (vent >= 0 && !enough) return Far(_world.CellOf(_taker), Map.Vents[vent].Cell) > 12_000L * 12_000 && Send(OrderKind.Move, Map.Vents[vent].Cell, [_taker]);
        return false;
    }

    /// <summary>When there is nothing else to do the same vehicle looks at what is still dark on his half.</summary>
    private bool Look()
    {
        if (_taker < 0 || !_world.Alive[_taker] || _world.Player[_taker] != own || _world.Order[_taker] != OrderKind.None || _world.Aim[_taker] >= 0) return false;
        int dark = -1, here = _world.CellOf(_taker), step = Map.Wide / 24;
        for (int y = step / 2; y < Map.High; y += step)
            for (int x = step / 2; x < Map.Wide; x += step)
                if (y * Map.Width + x is var cell && !View.Knows(cell) && Far(cell, _home) < Far(cell, _goal) && Map.Region(_world.Kind[_taker], cell) == Map.Region(_world.Kind[_taker], here) && (dark < 0 || Far(here, cell) < Far(here, dark))) dark = cell;
        return dark >= 0 && Send(OrderKind.Move, dark, [_taker]);
    }

    private bool Structure(int[] mine)
    {
        if (Me.Queue.Any(j => _world.Types[j.Type].IsBuilding)) return false;
        if (Me.LowPower) return Order(match.Own(own, Role.Power));
        var wanted = new Dictionary<int, int>();
        foreach (Role role in Plan)
        {
            int type = match.Own(own, role);
            if (type < 0 || match.WhyNot(own, type) != Lack.None) continue;
            int so = wanted[type] = wanted.GetValueOrDefault(type) + 1;
            if (mine.Count(i => _world.Type[i] == type) >= so || role == Role.Extractor && !match.Owner.Where((o, v) => o == own && match.Extractors[v] < 0).Any()) continue;
            return Order(type);
        }
        return false;
    }

    /// <summary>All that stand at home go as one, when the way stays dry for long enough. Who has nothing left to shoot at goes for the nearest building that he knows.</summary>
    private bool Go(int[] mine)
    {
        int[] idle = [.. mine.Where(i => i != _taker && Fights(_world.TypeOf(i)) && !_world.IsAboard(i) && _world.Order[i] == OrderKind.None)];
        int[] home = [.. idle.Where(i => !_sent.Contains(_world.IdOf(i)))];
        if (home.Length >= (Went < 0 ? First : Later) && IsDry(home))
        {
            if (Went < 0) Went = _world.Tick;
            foreach (int i in home) _sent.Add(_world.IdOf(i));
            return Send(OrderKind.AttackMove, _goal, home);
        }
        int[] done = [.. idle.Where(i => _world.Aim[i] < 0 && _sent.Contains(_world.IdOf(i)))];
        if (done.Length == 0) return false;
        int next = Of(foe).Where(i => _world.TypeOf(i).IsBuilding && (View.CanSee(i) || View.Remembers(i))).OrderBy(i => Far(_world.CellOf(i), _world.CellOf(done[0]))).FirstOrDefault(-1);
        if (next < 0 && done.All(i => Far(_world.CellOf(i), _goal) < 60_000L * 60_000)) return false;
        return Send(OrderKind.AttackMove, next >= 0 ? _world.CellOf(next) : _goal, done);
    }

    private bool IsDry(int[] units)
    {
        if (Map.Clock.Still || match.Road(_world.StartOf(own), _world.StartOf(foe)) >= 0) return true;
        long way = Numbers.Sqrt(Far(_home, _goal)) * 5L / 4;
        return Map.Clock.Phase(_world.Tick) == TidePhase.Ebb && Map.Clock.TicksToNextPhase(_world.Tick) > way / Math.Max(1, (long)units.Average(i => _world.TypeOf(i).Speed));
    }

    private bool Unit(int[] mine)
    {
        if (Me.Queue.Any(j => j.State == JobState.NoMoney)) return false; // what he has ordered does not move
        int[] makers = [.. mine.Where(i => _world.TypeOf(i).Role is Role.Factory or Role.Barracks).DistinctBy(i => _world.Type[i])];
        int[] cards = [.. makers.SelectMany(i => match.Offers(own, _world.Type[i])).Distinct().Where(t => _world.Types[t].Upgrade == null && Fights(_world.Types[t]) && match.WhyNot(own, t) == Lack.None)];
        if (cards.Length == 0) return false;
        Role role = Army[_card++ % Army.Length];
        int card = Me.Money > 5000 ? cards.MaxBy(t => _world.Types[t].Cost) : cards.Where(t => _world.Types[t].Role == role).Append(cards.Where(t => _world.Types[t].Mover != Mover.Foot).DefaultIfEmpty(cards[0]).MinBy(t => _world.Types[t].Cost)).First();
        return Order(card);
    }

    private bool Order(int type)
    {
        int maker = type < 0 ? -1 : match.MakerFor(own, type);
        return maker >= 0 && match.WhyNot(own, type) == Lack.None && Give(new Command(own, OrderKind.Build, -1, -1, [maker], Type: type));
    }

    /// <summary>The usual match on a coast of the menu, one against one, with him in it: by turns on each place and with each country.</summary>
    public static Match Begin(ulong seed, string map, BotLevel level, out byte own)
    {
        string[] names = Armies.Draw(seed, [1, 1]);
        own = (byte)(seed / 50 % 2);
        byte his = own;
        MatchSetup setup = UsualMatch.Counted(MatchSetup.Teams(seed, map, "1v1", level));
        string[] words = Environment.GetCommandLineArgs(); // nobombs, nogiants, nopowers, noyards: without these, to find out what beats him
        setup = setup with { Weapons = words.Contains("nobombs") ? MassWeapons.None : setup.Weapons, Giants = setup.Giants && !words.Contains("nogiants"), Boons = setup.Boons && !words.Contains("nopowers"), Forbidden = words.Contains("noyards") ? ["naval-yard", "dry-dock"] : words.Contains("noplanes") ? ["airfield", "mast"] : setup.Forbidden };
        return new Match(setup with { Players = [.. setup.Players.Select((p, n) => p with { Country = names[n], Computer = n == his ? null : level })] });
    }

    /// <summary>slow [matches] [Easy,Medium] maps= [from=1] [minutes=45] [threads=4] [every=8] [story]: how often he wins.</summary>
    public static int Show(int matches, BotLevel[] levels, string[] maps, string[] args)
    {
        string Said(string name, string normal) => args.FirstOrDefault(a => a.StartsWith(name + "="))?[(name.Length + 1)..] ?? normal;
        ulong from = ulong.Parse(Said("from", "1"));
        int minutes = int.Parse(Said("minutes", "45"));
        // calm=Army,Vents: what Medium holds back against him, or None. docs/fair-countries.md.
        if (Said("calm", "") is { Length: > 0 } calm) Builder.CalmOf = (_, _) => Enum.Parse<Calm>(calm);
        if (Said("plan", "") is { Length: > 0 } plan && plan.Split(',').Select(int.Parse).ToArray() is var five) (Builder.CalmUntil, Builder.CalmArmy, Builder.CalmVents, Builder.CalmAttack, Builder.CalmCatches) = (five[0] * Minute, five[1], five[2], five[3] * Minute, five[4]); // plan=12,13,3,10,4
        if (Said("wait", "") is { Length: > 0 } wait && wait.Split(',') is var two) Wait = (int.Parse(two[0]), int.Parse(two[1]));
        object gate = new();
        foreach (BotLevel level in levels)
        {
            var rows = new (string Map, int Won, double Minutes, double Went, int Orders, string Country, int[] Army)[matches];
            Parallel.For(0, matches, new ParallelOptions { MaxDegreeOfParallelism = int.Parse(Said("threads", "4")) }, n =>
            {
                ulong seed = from + (ulong)n;
                string map = maps[n % maps.Length];
                Match match = Begin(seed, map, level, out byte own);
                var hand = new SlowHand(match, own, (byte)(1 - own), seed);
                int[] army = new int[8]; // his and the enemy's, at minute 5, 8, 11 and 15
                int[] at = [5, 8, 11, 15];
                while (match.Winner < 0 && match.World.Tick < minutes * Minute)
                {
                    hand.Think();
                    match.Step();
                    match.World.Events.Clear();
                    if (args.Contains("purse") && match.World.Tick % (2 * Minute) == 0) lock (gate) Console.WriteLine($"  {seed} minute {match.World.Tick / Minute}: " + string.Join(" | ", new[] { own, (byte)(1 - own) }.Select(p => Enumerable.Range(0, match.World.Count).Where(i => match.World.Alive[i] && match.World.Player[i] == p).ToArray() is var all ? $"money {match.Players[p].Money} income {match.Players[p].Income} vents {all.Count(i => match.World.TypeOf(i).OnVent)} trucks {all.Count(i => match.World.TypeOf(i).Role == Role.GoldTruck)} army {all.Where(i => !match.World.TypeOf(i).IsBuilding).Sum(i => match.World.TypeOf(i).Cost)} buildings {all.Count(i => match.World.TypeOf(i).IsBuilding)} guns {all.Count(i => match.World.TypeOf(i) is { IsBuilding: true, Damage: > 0 })} earned {string.Join(",", Enum.GetValues<Source>().Select(s => $"{s}:{match.Players[p].EarnedFrom(s)}"))}" : "")) + $" | queue {string.Join(",", match.Players[own].Queue.Select(j => match.World.Types[j.Type].Id + ":" + j.State))}");
                    for (int k = 0; k < at.Length; k++) if (match.World.Tick == at[k] * Minute) for (int i = 0; i < match.World.Count; i++) if (match.World.Alive[i] && !match.World.TypeOf(i).IsBuilding) army[2 * k + (match.World.Player[i] == own ? 0 : 1)] += match.World.TypeOf(i).Cost;
                }
                rows[n] = (map, match.Winner < 0 ? -1 : match.Winner == own ? 1 : 0, match.World.Tick / (double)Minute, hand.Went / (double)Minute, hand.Orders, match.Setup.Players[own].Country!, army);
                if (args.Contains("story")) lock (gate) Console.WriteLine($"{level} {seed} {map} {rows[n].Country}: {rows[n].Won} after {rows[n].Minutes:F1}, went {rows[n].Went:F1}, {hand.Orders} orders, armies {string.Join(' ', army)}");
            });
            string Tell(IEnumerable<(string Map, int Won, double Minutes, double Went, int Orders, string Country, int[] Army)> some) => some.ToArray() is var s ? $"won {s.Count(r => r.Won == 1)}, lost {s.Count(r => r.Won == 0)}, open {s.Count(r => r.Won < 0)} of {s.Length} ({100.0 * s.Count(r => r.Won == 1) / s.Length:F0}%)" : "";
            Console.WriteLine($"{level}: {Tell(rows)}; {rows.Average(r => r.Minutes):F1} minutes, lost after {rows.Where(r => r.Won == 0).Select(r => r.Minutes).DefaultIfEmpty().Average():F1}, he goes at {rows.Where(r => r.Went >= 0).Select(r => r.Went).DefaultIfEmpty().Average():F1}; armies at 5, 8, 11, 15: {string.Join(", ", Enumerable.Range(0, 4).Select(k => rows.Where(r => r.Army[2 * k] + r.Army[2 * k + 1] > 0).ToArray() is { Length: > 0 } there ? $"{there.Average(r => r.Army[2 * k]):F0}/{there.Average(r => r.Army[2 * k + 1]):F0}" : "-"))}");
            foreach (var map in rows.GroupBy(r => r.Map)) Console.WriteLine($"  {map.Key,-18} {Tell(map)}");
            foreach (var land in rows.GroupBy(r => r.Country).OrderBy(g => g.Key)) Console.WriteLine($"  {land.Key,-18} {Tell(land)}");
        }
        return 0;
    }
}
