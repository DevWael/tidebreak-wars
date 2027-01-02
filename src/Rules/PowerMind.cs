namespace TidebreakWars.Rules;

/// <summary>
/// How the computer deals with weapons of mass destruction: when it can afford one, where it strikes, and how it gets its
/// units out of a target area. It knows what its side has seen, and what everybody is told. The rest is in Builder.
/// </summary>
public sealed class PowerMind
{
    private Map Map => _world.Map;
    /// <param name="Reaction">Ticks between two looks.</param>
    /// <param name="From">The tick from which it thinks of building one.</param>
    /// <param name="Rest">Ticks it lets go by when it could strike: a slower commander.</param>
    /// <param name="Extractors">How many it wants to have first.</param>
    private sealed record Habits(int Reaction, int From, int Rest, int Extractors);

    private const int Second = Tide.TicksPerSecond, Minute = 60 * Second;
    private static Habits Of(BotLevel level) => level switch
    {
        BotLevel.Easy => new(4 * Second, 13 * Minute, 60 * Second, 2),
        BotLevel.Medium => new(2 * Second, 9 * Minute, 15 * Second, 3),
        BotLevel.Hard => new(1 * Second, 7 * Minute, 4 * Second, 3),
        _ => new(1 * Second, 7 * Minute, 2 * Second, 4),
    };

    private const int Margin = 6000;            // mm beyond the edge of a target area where units are safe
    private const int Army = 18;                // supply that guards the base while it saves
    private const int Enough = 2500;            // brine-fire that a strike should destroy
    private const int Patience = 2 * Minute;    // then a smaller target will do
    private const int Idle = 3 * Minute;
    private const int Spare = 8000;             // brine-fire that lies idle, for a second weapon

    private readonly Match _match;
    private readonly World _world;
    private readonly byte _player, _side;
    private readonly Habits _habits;
    private Random64 _dice;
    private int _next, _ready = -1;

    internal byte Who => _player;
    public PowerMind(Match match, byte player, BotLevel level, ulong seed)
    {
        (_match, _world, _player, _side, _habits) = (match, match.World, player, match.Setup.Players[player].Side, Of(level));
        if (Builder.IsGentle(match.Setup, player)) _habits = _habits with { From = Builder.GreatThings };
        _dice = new Random64(seed * 53 + (ulong)match.TurnOf(player) + 1);
        _next = 30 + _dice.Next(20);
        _admiral = level == BotLevel.Admiral && Builder.Plainly?.Invoke(match, player) != true;
    }

    private readonly bool _admiral;

    private PlayerState Me => _match.Players[_player];
    private TeamView View => _world.Views[_side];

    public void Think()
    {
        if (_world.Tick < _next || Me.Out) return;
        _next = _world.Tick + _habits.Reaction;
        Evacuate();
        Strike();
        Order();
    }

    // ---- Building one ----

    private int _asked = -1, _failed;            // the weapon that it has ordered, and how many found no place

    /// <summary>
    /// The weapon of its own country comes first, and the missile that everybody has only when there is no place for it. With a dice between the two China and France hardly ever fired their own.
    /// Who is rich has both in the end: they share one charge, so he only gains the choice.
    /// </summary>
    private void Order()
    {
        if (_world.Tick < _habits.From || Me.Queue.Any(j => Power.Of(_world.Types[j.Type]) != null)) return;
        int[] has = [.. _match.PowersOf(_player)];
        if (_asked >= 0) { if (!has.Any(i => _world.Type[i] == _asked)) _failed++; _asked = -1; }
        bool idle = _ready >= 0 && _world.Tick - _ready > Idle; // what it has finds nothing worth a strike: the wave of Egypt needs high water and low ground
        if (has.Length > (idle ? 1 : 0) && (Me.Money < Spare || Me.Supply < 2 * Army)) return;
        int extractors = 0;
        for (int i = 0; i < _world.Count; i++) if (_world.Alive[i] && _world.Player[i] == _player && _world.TypeOf(i).OnVent) extractors++;
        if (extractors < _habits.Extractors && !(_admiral && Me.Money > 30_000)) return;
        int[] choices = [.. Power.All.Where(p => !has.Any(i => _world.TypeOf(i).Id == p.Id)).OrderBy(p => p.Country == "" ? 1 : 0).Select(p => _world.Types.Find(p.Id)).Where(t => _match.WhyNot(_player, t) == Lack.None)];
        if (choices.Length == 0) return;
        int type = choices[_failed % choices.Length], price = _match.PriceOf(_player, type);
        // It takes the income of a minute or two, so there must be an army that holds out that long.
        if (Me.Income < 1500 && !(_admiral && Me.Money > 30_000) || Me.Supply < Army || Me.Money < price / 6 && Me.Supply < 2 * Army) return;
        if (Me.PowerMade - Me.PowerUsed + _world.Types[type].Power < 0)
        {
            int plant = Plant();
            if (plant >= 0 && Me.Queue.All(j => j.Type != plant)) Build(plant);
            return;
        }
        Build(type);
        _asked = type;
    }

    /// <summary>The cheapest building that makes power, or -1.</summary>
    private int Plant()
    {
        int best = -1;
        foreach (UnitType type in _world.Types.All)
            if (type.IsBuilding && type.Power > 0 && _match.WhyNot(_player, type.Index) == Lack.None && (best < 0 || type.Cost < _world.Types[best].Cost)) best = type.Index;
        return best;
    }

    private void Build(int type) => _match.Give(new Command(_player, OrderKind.Build, -1, -1, [_match.MakerFor(_player, type)], Type: type));

    // ---- Striking ----

    private void Strike()
    {
        if (Steers()) return;
        if (_match.Countdown(_player) != 0 || _match.IsHeld(_player)) { _ready = -1; return; }
        if (_ready < 0) _ready = _world.Tick + _habits.Rest + _dice.Next(1 + _habits.Rest / 2);
        if (_world.Tick < _ready) return;
        Look();
        SortByPlace();
        Plan? best = null;
        long least = _world.Tick - _ready > Patience ? Enough / 4 : Enough, highest = 0;
        foreach (int building in _match.PowersOf(_player))
        {
            Power power = Power.Of(_world.TypeOf(building))!;
            // A wave is worth waiting for the sea: at Flood it runs up to ground that it never reaches at Ebb.
            if (power.Works == Works.Wave && !_world.Map.Clock.Still && _world.Map.Clock.Phase(_world.Tick + power.Warning) != TidePhase.Flood && _world.Tick - _ready < Math.Min(2 * Tide.Cycle, _world.Map.Clock.Cycle)) continue;
            int[]? deep = power.Works == Works.Wave ? System.Buffers.ArrayPool<int>.Shared.Rent(_match.CornersOfMap) : null;
            if (deep != null) _match.CountDeep(deep);
            _worthByX.Clear();
            foreach ((int unit, _, _) in _theirsByX) if (_world.TypeOf(unit) is var type) _worthByX.Add(type.Cost * Math.Min(MostHarm(power, type), type.Health) / type.Health * (type.IsBuilding ? 100 : 35) / 100);
            // Some thousand ideas, and each only reads: so they are weighed side by side. What cannot be worth as much as the best so far is not weighed to its end. Of equals the first idea wins, as if they were weighed in turn.
            int[][] ideas = [.. Ideas(power)];
            var worth = new long[ideas.Length];
            long most = least;
            int good = -1;
            long atLeast = most;
            Parallel.For(0, ideas.Length, n =>
            {
                worth[n] = long.MinValue;
                long enough = Volatile.Read(ref atLeast) - 1;
                if (_match.AimAt(power, ideas[n], deep) is not { } places || Bound(power, places) <= enough) return;
                worth[n] = Worth(power, places, _world.Tick + power.Warning, enough);
                for (long known = Volatile.Read(ref atLeast); worth[n] > known && Interlocked.CompareExchange(ref atLeast, worth[n], known) is var other && other != known; known = other) { }
            });
            for (int n = 0; n < ideas.Length; n++) if (worth[n] > most) (most, good) = (worth[n], n);
            // Who has two takes the other one next time, unless this one would break much more.
            if (good >= 0 && (_world.Type[building] == _last ? most * 6 / 10 : most) is var score && score > highest) (highest, best) = (score, new Plan(_world.Type[building], power, ideas[good]));
            if (deep != null) System.Buffers.ArrayPool<int>.Shared.Return(deep);
        }
        _theirsByX.Clear();
        _ownByX.Clear();
        _worthByX.Clear();
        if (best is not { } plan) return;
        _last = plan.Type;
        _match.Give(new Command(_player, OrderKind.Strike, plan.Cells[0], -1, plan.Power.Aim == Aim.Places ? plan.Cells : [], CellEnd: plan.Cells.Length > 1 ? plan.Cells[1] : -1, Type: plan.Type));
    }

    private sealed record Plan(int Type, Power Power, int[] Cells);
    private int _last = -1;                     // the weapon that it fired last

    // What this side knows of the enemy, and what it has itself: filled once for each decision.
    private readonly List<(int Unit, int X, int Y)> _known = [], _own = [];

    /// <summary>The enemies it sees and the buildings it remembers, and its own.</summary>
    private void Look()
    {
        _known.Clear();
        _own.Clear();
        for (int i = 0; i < _world.Count; i++)
        {
            if (_world.Team[i] == _side) { if (_world.Alive[i]) _own.Add((i, _world.X[i], _world.Y[i])); }
            else if (View.CanSee(i)) _known.Add((i, _world.X[i], _world.Y[i]));
            else if (View.Remembers(i) && _world.TypeOf(i).IsBuilding) _known.Add((i, View.LastSeen(i).X, View.LastSeen(i).Y));
        }
    }

    /// <summary>Places worth a thought: each building it knows, and the middle between any two that stand near each other.</summary>
    private List<int> Targets()
    {
        var targets = new List<int>();
        var found = new HashSet<int>();
        (int Unit, int X, int Y)[] known = [.. _known.Where(k => _world.TypeOf(k.Unit) is { IsBuilding: true, IsOfPlace: false })];
        for (int a = 0; a < known.Length; a++)
            for (int b = a; b < known.Length; b++)
                if (Math.Abs((long)known[a].X - known[b].X) < 70_000 && Math.Abs((long)known[a].Y - known[b].Y) < 70_000 && Map.CellAt((known[a].X + known[b].X) / 2, (known[a].Y + known[b].Y) / 2) is var cell && found.Add(cell)) targets.Add(cell);
        return targets;
    }

    /// <summary>The clicks a player could try with this weapon.</summary>
    private IEnumerable<int[]> Ideas(Power power)
    {
        List<int> targets = Targets();
        switch (power.Aim)
        {
            case Aim.Places:
                // The best places one after the other, and not two in the same one.
                var chosen = new List<int>();
                foreach (int cell in targets.OrderByDescending(t => Worth(power, [(Map.CentreX(t), Map.CentreY(t))], _world.Tick, long.MinValue)).ThenBy(t => t))
                    if (chosen.Count < power.Shots && chosen.All(c => Map.Between(c, cell) > (long)power.Outer * power.Outer)) chosen.Add(cell);
                while (chosen.Count is > 0 && chosen.Count < power.Shots) chosen.Add(chosen[0]);
                if (chosen.Count > 0) yield return [.. chosen];
                break;
            case Aim.Line or Aim.Way:
                foreach (int target in targets)
                    for (int way = 0; way < 16; way += power.Aim == Aim.Line ? 1 : 2)
                    {
                        if (power.Aim == Aim.Line && way >= 8) break; // the other half is the same line
                        // A way runs over its target in the first third, where it is strongest.
                        int back = power.Aim == Aim.Line ? 0 : power.Length / 3, from = Shift(target, way + 8, back), to = Shift(target, way, 40_000);
                        if (from >= 0 && to >= 0) yield return [from, to];
                    }
                break;
            default:
                foreach (int target in targets) yield return [target];
                break;
        }
    }

    /// <summary>The cell this far from another, in one of sixteen directions, or -1 when it lies off the map.</summary>
    private int Shift(int cell, int way, int far)
    {
        long x = Map.CentreX(cell) + (long)_ways[way % 16].X * far / 1000, y = Map.CentreY(cell) + (long)_ways[way % 16].Y * far / 1000;
        return x < 0 || y < 0 || x >= Map.Width * Map.CellSize || y >= Map.Height * Map.CellSize ? -1 : Map.CellAt((int)x, (int)y);
    }

    // The same two lists from left to right, and half the size of the largest thing in them, in mm. A computer weighs thousands
    // of places at once, and most of what stands on the map is far away from each of them.
    private readonly List<(int Unit, int X, int Y)> _theirsByX = [], _ownByX = [];
    private readonly List<long> _worthByX = []; // what each of theirs counts when it stands where the weapon does most
    private int _halfOfLargest;

    private void SortByPlace()
    {
        _halfOfLargest = 0;
        foreach ((var from, var to) in new[] { (_known, _theirsByX), (_own, _ownByX) })
        {
            to.Clear();
            to.AddRange(from);
            to.Sort((a, b) => a.X != b.X ? a.X.CompareTo(b.X) : a.Unit.CompareTo(b.Unit));
            foreach ((int unit, _, _) in to) if (_world.TypeOf(unit) is var type) _halfOfLargest = Math.Max(_halfOfLargest, Math.Max(type.Wide, type.Deep) * Map.CellSize / 2);
        }
    }

    /// <summary>The ground on which a strike can do any harm. Of a line of hits only what lies beside it counts, and its box is nearly empty when it runs from corner to corner.</summary>
    private readonly record struct Field(int Left, int Top, int Right, int Bottom, bool Line, long WayX, long WayY, long Beside, int X, int Y)
    {
        public bool Holds(int x, int y) => y >= Top && y <= Bottom && (!Line || Math.Abs(WayX * (y - Y) - WayY * (x - X)) <= Beside);
    }

    private Field FieldOf(Power power, (int X, int Y)[] places)
    {
        int reach = _halfOfLargest + 1 + power.Works switch { Works.Shells => ShellsReach, Works.Beam => BeamReach, Works.Storm or Works.Wave => power.Outer, _ => Math.Max(power.Outer, power.Spread) };
        (int left, int top, int right, int bottom) = (int.MaxValue, int.MaxValue, int.MinValue, int.MinValue);
        foreach ((int x, int y) in places) (left, top, right, bottom) = (Math.Min(left, x), Math.Min(top, y), Math.Max(right, x), Math.Max(bottom, y));
        bool line = power is { Works: Works.Hits, Aim: Aim.Line };
        long wx = line ? places[1].X - places[0].X : 0, wy = line ? places[1].Y - places[0].Y : 0;
        return new Field(left - reach, top - reach, right + reach, bottom + reach, line, wx, wy, (reach + 3L) * (Numbers.Sqrt(wx * wx + wy * wy) + 1), places[0].X, places[0].Y);
    }

    /// <summary>The first of a list from left to right that is not further left than this.</summary>
    private static int First(List<(int Unit, int X, int Y)> all, int left)
    {
        (int from, int to) = (0, all.Count);
        while (from < to) { int middle = (from + to) / 2; if (all[middle].X < left) from = middle + 1; else to = middle; }
        return from;
    }

    /// <summary>What a strike there would destroy at most: all that stands on its ground. It is found much faster than what it would destroy.</summary>
    private long Bound(Power power, (int X, int Y)[] places)
    {
        Field field = FieldOf(power, places);
        ReadOnlySpan<(int Unit, int X, int Y)> all = System.Runtime.InteropServices.CollectionsMarshal.AsSpan(_theirsByX);
        long sum = 0;
        for (int n = First(_theirsByX, field.Left); n < all.Length && all[n].X <= field.Right; n++) if (field.Holds(all[n].X, all[n].Y)) sum += _worthByX[n];
        return sum;
    }

    /// <summary>
    /// What a strike there would destroy, in brine-fire, as far as this side knows. Own losses count double, and units run away.
    /// Only a strike worth more than "most" is weighed to the end: own losses can only make it worth less.
    /// </summary>
    private long Worth(Power power, (int X, int Y)[] places, int tick, long most)
    {
        Field field = FieldOf(power, places);
        long sum = Sum(_theirsByX, 1);
        return power.Works == Works.Swarm || sum <= most ? sum : sum - Sum(_ownByX, 2);

        long Sum(List<(int Unit, int X, int Y)> all, int times)
        {
            long sum = 0;
            for (int n = First(all, field.Left); n < all.Count && all[n].X <= field.Right; n++)
                if (all[n] is var (unit, x, y) && field.Holds(x, y)) sum += times * Loss(power, places, unit, x, y, tick) * (_world.TypeOf(unit).IsBuilding ? 100 : 35) / 100;
            return sum;
        }
    }

    /// <summary>The most that Loss can find for something, wherever it stands, in hit points.</summary>
    private static long MostHarm(Power power, UnitType type)
    {
        long full = type.IsBuilding ? power.Structures : power.Units, seconds = power.Lasts / Tide.TicksPerSecond;
        switch (power.Works)
        {
            case Works.Hits when power.Aim == Aim.Line:
                // Of all in the line only those that are near enough for it.
                long apart = Math.Max(1, power.Length / (power.Shots - 1) - 4), near = 2L * power.Outer + (type.Wide + type.Deep) * Map.CellSize;
                return full * Math.Min(power.Shots, near / apart + 2);
            case Works.Hits when power.Spread == 0: return full * power.Clicks;
            case Works.Hits or Works.Bolts or Works.Swarm:
                long wide = power.Outer * 7L / 10 + type.Wide * Map.CellSize / 2;
                return power.Works == Works.Swarm ? full * power.Shots / 8 : full * 6 / 10 * power.Shots * wide * wide / ((long)power.Spread * power.Spread);
            case Works.Shells: return full * power.Shots / 5;
            case Works.Beam: return full * seconds / 4;
            case Works.Storm: return full * 2 * power.Outer * Tide.TicksPerSecond / Math.Max(1, power.Speed) / Tide.TicksPerSecond / Tide.TicksPerSecond * 7 / 10;
            default: return full;
        }
    }

    private const int ShellsReach = 30_000, BeamReach = 45_000; // mm around the first place to which the player can still lead them

    /// <summary>What one unit or building would lose, in brine-fire.</summary>
    private long Loss(Power power, (int X, int Y)[] places, int unit, int x, int y, int tick)
    {
        UnitType type = _world.TypeOf(unit);
        long harm = 0, full = type.IsBuilding ? power.Structures : power.Units, seconds = power.Lasts / Tide.TicksPerSecond;
        switch (power.Works)
        {
            case Works.Hits when power.Aim == Aim.Line:
                for (int n = 0; n < power.Shots; n++) harm += At(places[0].X + (int)((long)(places[1].X - places[0].X) * n / (power.Shots - 1)), places[0].Y + (int)((long)(places[1].Y - places[0].Y) * n / (power.Shots - 1)));
                break;
            case Works.Hits when power.Spread == 0:
                foreach ((int px, int py) in places) harm += At(px, py);
                break;
            case Works.Hits or Works.Bolts or Works.Swarm:
                // Many small ones: as many as fall on a place on average, with more for what is large.
                if (Near(places[0].X, places[0].Y) >= power.Spread) return 0;
                long wide = power.Outer * 7L / 10 + type.Wide * Map.CellSize / 2;
                harm = power.Works == Works.Swarm ? full * power.Shots / 8 : full * 6 / 10 * power.Shots * wide * wide / ((long)power.Spread * power.Spread);
                break;
            case Works.Shells: harm = Near(places[0].X, places[0].Y) < ShellsReach ? full * power.Shots / 5 : 0; break;
            case Works.Beam: harm = Near(places[0].X, places[0].Y) < BeamReach ? full * seconds / 4 : 0; break;
            case Works.Storm: harm = FromLine(places, x, y) < power.Outer * 7 / 10 ? full * 2 * power.Outer * Tide.TicksPerSecond / Math.Max(1, power.Speed) / Tide.TicksPerSecond / Tide.TicksPerSecond * 7 / 10 : 0; break;
            case Works.Wave:
                int run = Along(places, x, y, power.Length);
                if (FromLine(places, x, y) < power.Outer && _world.Map.Ground[Map.CellAt(x, y)] <= Match.TopOfWave(_world.Map.Clock, power, tick + run / Math.Max(1, power.Speed), run)) harm = _world.Legs[unit] ? full * 4 / 10 : full;
                break;
        }
        return harm <= 0 ? 0 : type.Cost * Math.Min(harm, type.Health) / type.Health;

        int Near(int px, int py)
        {
            long dx = Math.Max(0, Math.Abs((long)x - px) - type.Wide * Map.CellSize / 2), dy = Math.Max(0, Math.Abs((long)y - py) - type.Deep * Map.CellSize / 2);
            return Numbers.Sqrt(dx * dx + dy * dy);
        }
        int At(int px, int py) => Math.Max(Math.Abs((long)x - px) - type.Wide * Map.CellSize / 2, Math.Abs((long)y - py) - type.Deep * Map.CellSize / 2) >= power.Outer ? 0 : power.HarmAt(Near(px, py), type.IsBuilding);
    }

    private static int Along((int X, int Y)[] line, int x, int y, int length)
    {
        long dx = line[1].X - line[0].X, dy = line[1].Y - line[0].Y;
        return (int)Math.Clamp(((x - line[0].X) * (dx / 100) + (y - line[0].Y) * (dy / 100)) / Math.Max(1, length / 100), 0, length);
    }

    private static int FromLine((int X, int Y)[] line, int x, int y)
    {
        long dx = line[1].X - line[0].X, dy = line[1].Y - line[0].Y, along = Math.Clamp(((x - line[0].X) / 100 * (dx / 100) + (y - line[0].Y) / 100 * (dy / 100)) * 1000 / Math.Max(1, dx / 100 * (dx / 100) + dy / 100 * (dy / 100)), 0, 1000);
        long ox = x - (line[0].X + dx * along / 1000), oy = y - (line[0].Y + dy * along / 1000);
        return Numbers.Sqrt(ox * ox + oy * oy);
    }

    /// <summary>While a beam or shells are at work it leads them to what is worth most nearby. Returns whether it is busy with that.</summary>
    private bool Steers()
    {
        Strike? strike = _match.Strikes.FirstOrDefault(s => s.Player == _player && s.Power.Aim == Aim.Steered && _world.Tick < s.Ends);
        if (strike == null) return false;
        Look();
        int best = -1;
        long most = 0;
        foreach ((int unit, int x, int y) in _known)
        {
            long dx = x - strike.X, dy = y - strike.Y, far = Numbers.Sqrt(dx * dx + dy * dy);
            UnitType type = _world.TypeOf(unit);
            if (far > 90_000 || _own.Any(o => Math.Abs(o.X - x) < strike.Power.Outer && Math.Abs(o.Y - y) < strike.Power.Outer)) continue;
            // The last fifth of a command building cannot be burnt away.
            if (type.Makes.Contains(type.Index) && _world.Health[unit] <= type.Health * 21) continue;
            // What is nearly gone first, then what is dear and near.
            long worth = type.Cost * 100_000L / (15_000 + far) * (150 - Math.Min(100, _world.Health[unit] / type.Health)) / 100;
            if (worth > most) (most, best) = (worth, Map.CellAt(x, y));
        }
        if (best >= 0) _match.Give(new Command(_player, OrderKind.Steer, best, -1, []));
        return true;
    }

    // ---- Getting away ----

    /// <summary>Everybody hears the siren and sees the red area. Units inside go straight out, the shortest way that is open.</summary>
    private void Evacuate()
    {
        foreach (Strike strike in _match.Strikes)
        {
            if (strike.Player == _player && strike.Power.Works == Works.Swarm || _world.Tick >= strike.Ends) continue;
            for (int i = 0; i < _world.Count; i++)
            {
                if (!_world.Alive[i] || _world.Player[i] != _player || _world.Kind[i] == Mover.Fixed || Match.FromDanger(strike, _world.X[i], _world.Y[i]) >= Margin) continue;
                if (_world.Order[i] == OrderKind.Move && _world.GoalOf(i) is >= 0 and var goal && Match.FromDanger(strike, Map.CentreX(goal), Map.CentreY(goal)) >= Margin - 2000) continue; // on its way
                int way = _match.WayOut(i, strike, Margin);
                if (way >= 0) _match.Give(new Command(_player, OrderKind.Move, way, -1, [_world.IdOf(i)]));
            }
        }
    }

    // The sixteen directions, 1000 long.
    private static readonly (int X, int Y)[] _ways = [(1000, 0), (924, 383), (707, 707), (383, 924), (0, 1000), (-383, 924), (-707, 707), (-924, 383), (-1000, 0), (-924, -383), (-707, -707), (-383, -924), (0, -1000), (383, -924), (707, -707), (924, -383)];
}
