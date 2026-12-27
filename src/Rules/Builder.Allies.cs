namespace TidebreakWars.Rules;

// Allies who help each other. Whoever is asked looks whether he can bring enough in time over land and sea, and when he can he
// goes, and only then there is a mark. An army gathers at some distance, waits for that of the one who asked, and attacks with
// it. The own base always comes first. Who asks whom is in Match.Allies.cs.
public sealed partial class Builder
{
    // In a test of one computer against another, whether this one does without its allies.
    internal static Func<Match, byte, bool>? Alone;

    /// <param name="Delay">Ticks until it begins to think about what an ally wants.</param>
    /// <param name="Share">How much of its army it lends at most, in percent.</param>
    /// <param name="Least">Strength of the smallest army that it sends.</param>
    /// <param name="Holds">How long it stays where it was sent to hold the ground.</param>
    private sealed record HelpHabits(int Delay, int Share, int Least, int Holds);

    private HelpHabits OnHelp => _level switch
    {
        BotLevel.Easy => new(8 * Second, 45, 4, 60 * Second),
        BotLevel.Medium => new(2 * Second, 65, 8, 120 * Second),
        BotLevel.Hard => new(Second, 75, 10, 150 * Second),
        _ => new(Second / 2, 85, 10, 180 * Second),
    };

    private enum Stage : byte { Gathers, Goes, There }

    /// <summary>What it does for an ally at the moment, or together with him.</summary>
    private sealed class Errand
    {
        public int Number, Cell, Water, Target, Camp, Began, Until, Arrived, Waits, Strength, Seen;
        public byte From;
        public CallKind Kind;
        public Stage Stage;
    }

    private const int StaysOpen = 5 * Minute, OpenForComputers = 45 * Second; // how long it looks for a way to do what a person, or a computer, wants
    private const int TimeToSave = 75 * Second, TimeToAttack = 330 * Second; // who needs longer comes too late
    private const int AskRest = 3 * Minute;
    private const long Around110 = 110_000L * 110_000, AtGoal = 75_000L * 75_000;

    private Errand? _errand;
    private readonly List<int> _answered = [];      // the numbers of calls with which it is done
    private readonly List<int> _helpers = [];       // its units that are out for an ally
    private int _offer, _offeredAt = -1, _offeredFor = -1; // what it could bring, when it saw that, and for whose call
    private int _askAgain;                          // when it may ask for an army again

    private bool HasAllies { get { for (int p = 0; p < _match.Players.Length; p++) if (IsAlly(p)) return true; return false; } }
    private bool IsPerson(int player) => _match.Setup.Players[player].Computer == null;
    private bool StaysAlone => Alone?.Invoke(_match, _player) == true;

    /// <summary>Somebody wants something: it does not wait for its next round of thinking.</summary>
    internal void Hear(Call from) => _next = Math.Min(_next, _world.Tick + OnHelp.Delay);

    /// <summary>The mark that a player sees of this one, or nothing: only when its army is on its way for him, or for something that it asked him to do together.</summary>
    internal AllyMark? MarkFor(int viewer)
    {
        if (_errand is not { } e || _player == viewer || e.From != viewer && !(e.From == _player && _match.Calls.Any(c => c.From == _player && c.To == viewer && c.Shown >= 0 && c.Kind == CallKind.Attack))) return null;
        long x = 0, y = 0;
        int count = 0;
        foreach (int i in _helpers) if (_world.Alive[i] && _role[i] == Post.Helper && _world.Player[i] == _player) { x += _world.X[i]; y += _world.Y[i]; count++; }
        return new AllyMark(_player, e.Stage == Stage.There ? MarkKind.There : MarkKind.Coming, e.Cell, _world.SlotOf(e.Target), count == 0 ? -1 : Map.CellAt((int)(x / count), (int)(y / count)), e.Stage == Stage.There ? e.Arrived : e.Began);
    }

    /// <summary>What it does for whom now, since when, and since when it is there: for tests and the match tool.</summary>
    internal (CallKind Kind, byte From, int Began, int Arrived, int Target)? Helping => _errand is { } e ? (e.Kind, e.From, e.Began, e.Arrived, e.Target) : null;

    private void HelpAllies()
    {
        if (_match.Calls.Count == 0 && _errand == null || StaysAlone) return;
        if (_errand is { } errand) { Run(errand); if (_errand != null) return; }
        _answered.RemoveAll(n => !_match.Calls.Any(c => c.Number == n));
        if (_match.Calls.Any(c => c.From == _player && c.Kind != CallKind.Defend && _world.Tick - c.Since > OpenForComputers) && !SomebodyHelps()) _match.Give(new Command(_player, OrderKind.AskAllies, -1, -1, []));
        if (_match.IsInAlarm(_player)) return;      // the own base first
        Call? best = null;
        foreach (Call call in _match.Calls)
        {
            bool own = call.From == _player && call.Kind == CallKind.Attack;
            if (call.Kind == CallKind.Defend && Environment.GetEnvironmentVariable("NODEFEND") != null) continue;
            if (call.To != _player && !own || _answered.Contains(call.Number)) continue;
            int age = _world.Tick - call.Since;
            if (age < OnHelp.Delay || call.Kind != CallKind.Defend && age > (IsPerson(call.From) ? StaysOpen : OpenForComputers)) continue;
            if (best == null || Weight(call) > Weight(best)) best = call;
        }
        if (best != null) Consider(best);

        // A person comes before a computer, and a base before everything that can wait.
        int Weight(Call c) => (c.Kind == CallKind.Defend ? 4 : 0) + (IsPerson(c.From) ? 2 : 0) + (c.From == _player ? 1 : 0);
    }

    private bool SomebodyHelps() { for (int p = 0; p < _match.Players.Length; p++) if (IsAlly(p) && _match.BuilderOf(p)?._errand is { } e && e.From == _player) return true; return false; }

    // ---- Whether it can help ----

    /// <summary>The strength of enemies that it knows of around a place, or has to expect there.</summary>
    private int Defended(int cell)
    {
        int danger = 0;
        foreach ((int at, int more) in _armed) if (Far(at, cell) < Around110) danger += more;
        // Whoever is attacked at home brings all that he has, and a part of it to whatever stands further out.
        for (int p = 0; p < _match.Players.Length; p++)
            if (IsEnemy(p) && Far(cell, HomeOf(p)) is var far) danger = Math.Max(danger, far < 250_000L * 250_000 ? _power[p] : far < 500_000L * 500_000 ? _power[p] / 2 : 0);
        return danger;
    }

    /// <summary>The strength of the others who go for the same: near the place, or on their way to it.</summary>
    /// <param name="near">Only those who are so near already, in mm.</param>
    private int Together(Call call, int cell, long near)
    {
        long worth = 0;
        for (int i = 0; i < _world.Count; i++)
        {
            if (!_world.Alive[i] || _world.Team[i] != _side || _world.Player[i] == _player || _world.TypeOf(i) is not { Damage: > 0, Jet: false, IsBuilding: false } type || _world.Kind[i] == Mover.Ship) continue;
            long far = Far(_world.CellOf(i), cell);
            if (far > near * near) continue;
            // Another computer on the same errand gathers first, so its units have another goal for a while.
            if (_match.BuilderOf(_world.Player[i])?._errand is { } same && same.From == call.From && same.Kind == call.Kind) { if (_match.BuilderOf(_world.Player[i])!._role[i] == Post.Helper) worth += type.Cost; continue; }
            int goal = _world.TargetOf(i) is >= 0 and var prey ? _world.CellOf(prey) : _world.GoalOf(i);
            if (far < 150_000L * 150_000 || goal >= 0 && Far(goal, cell) < 150_000L * 150_000 || goal >= 0 && call.From == _world.Player[i] && Far(goal, cell) * 4 < far) worth += type.Cost;
        }
        return (int)(worth / OneStrong);
    }

    /// <summary>The units that get to a place in time, whoever is there first comes first. Those who cannot get there, or would be caught by the sea, are not in it.</summary>
    private List<(int Unit, int Time)> WhoGets(int cell, int water, bool urgent, bool all)
    {
        var found = new List<(int Unit, int Time)>();
        int most = urgent ? TimeToSave : TimeToAttack;
        bool land = CanReach(cell, false);
        int region = Map.Region(Mover.Land, Map.Front(_start));
        foreach (int i in _mine)
        {
            UnitType type = _world.TypeOf(i);
            if (_role[i] != Post.Army && !(all && _role[i] == Post.Attacker) || type is not { Damage: > 0, Jet: false, OnlySinks: false, Dives: 0, OnlyProtects: false } || _world.Aim[i] >= 0 || _world.Health[i] < type.Health * 60) continue;
            int here = _world.CellOf(i), goal = _world.Kind[i] == Mover.Ship ? water : cell;
            if (goal < 0) continue;
            int time = TimeFor(here, goal, [i]);
            // Nobody turns an attack of his own round for something that is over when he gets there.
            if (time > (urgent && _role[i] == Post.Attacker ? most / 2 : most)) continue;
            bool can = _world.Kind[i] switch
            {
                Mover.Air => true,
                Mover.Ship => CanSail(i, goal) && !Map.IsClosed(Mover.Ship, goal, _world.Tick + time + 60 * Second),
                Mover.Hover => Map.Region(Mover.Hover, here) == Map.Region(Mover.Hover, cell) || Far(here, cell) < AtGoal,
                _ => land && Map.Region(Mover.Land, here) == region && CanCross(here, cell, [i]) && (Map.NeverCloses(Mover.Land, cell) || TimeToCross() > time + 40 * Second),
            };
            if (can) found.Add((i, time));
        }
        found.Sort((a, b) => a.Time != b.Time ? a.Time.CompareTo(b.Time) : a.Unit.CompareTo(b.Unit));
        return found;
    }

    /// <summary>Looks whether it can do what somebody wants, and goes when it can.</summary>
    private void Consider(Call call)
    {
        HelpHabits habits = OnHelp;
        bool urgent = call.Kind == CallKind.Defend;
        int cell = call.Cell;
        if (Gone(call.Target, cell)) { _answered.Add(call.Number); return; }
        int water = NearestWater(cell);
        if (Far(water, cell) > 60_000L * 60_000) water = -1;
        List<(int Unit, int Time)> free = WhoGets(cell, water, urgent, IsPerson(call.From) || call.From == _player);
        // What those who were seen near its own base call for stays there, and so does a part of the army.
        int all = Strength(_mine.Where(i => _world.Kind[i] != Mover.Fixed && !_world.TypeOf(i).Jet)), most = Math.Min(all * habits.Share / 100, all - NeededAtHome() * 5 / 4), can = Math.Min(most, Strength(free.Select(f => f.Unit)));
        (_offer, _offeredAt, _offeredFor) = (Math.Max(0, can), _world.Tick, call.From);
        int danger = Defended(cell), needed = danger * (urgent ? 120 : IsPerson(call.From) ? 100 : 140) / 100 * Me.Bonus.Taken / 100;
        int others = Math.Max(Together(call, cell, 600_000), call.From == _player ? 0 : OfferOf(call.From, call.From)), least = call.Kind == CallKind.Hold && danger == 0 ? habits.Least * 3 / 4 : habits.Least;
        for (int p = 0; p < _match.Players.Length; p++) if (IsAlly(p) && p != call.From) others += OfferOf(p, call.From);
        if (Environment.GetEnvironmentVariable("WHY") != null) Console.WriteLine($"    {_world.Tick/1200.0:F2} {_player} for {call.From} {call.Kind}: can {can} most {most} free {Strength(free.Select(f => f.Unit))} of {all}, home {NeededAtHome()}, others {others}, danger {danger}, far {Metres(Base, cell)}, cross {TimeToCross()/20}s reach {CanReach(cell,false)}");
        int[] bombers = call.Target >= 0 && !urgent ? BombersFor(cell) : [];
        if (call.From == _player && !SomebodyHelps() && !_match.Calls.Any(c => c.From == _player && IsPerson(c.To) && Together(call, cell, 600_000) >= 5)) return; // alone it does what it would do anyway
        if (can < least || can + others < needed)
        {
            // Nobody gets there but aircraft: they alone, when they can finish it.
            if (bombers.Length > 0 && _world.SlotOf(call.Target) is >= 0 and var prey && Harm(bombers, prey) * 2 >= _world.TypeOf(prey).Health * 100L) Begin(call, bombers, -1, water, danger);
            return;
        }
        int strong = 0, enough = Math.Max(least, urgent ? needed * 3 / 2 : can);
        var go = new List<int>();
        foreach ((int unit, _) in free)
        {
            if (strong >= Math.Min(can, enough) * OneStrong) break;
            go.Add(unit);
            strong += _world.TypeOf(unit).Cost;
        }
        Begin(call, [.. go], urgent || danger == 0 ? -1 : CampBefore(cell, go), water, danger);
    }

    /// <summary>What an ally has just seen that it could bring for somebody's call, or what it has sent already.</summary>
    private int OfferOf(int player, int from) => _match.BuilderOf(player) is not { } other ? 0
        : other._errand is { } e ? e.From == from ? Strength(other._helpers.Where(i => _world.Alive[i])) : 0
        : other._offeredFor == from && _world.Tick - other._offeredAt < 10 * Second ? other._offer : 0;

    /// <summary>Whether what should be destroyed is no longer an enemy, as far as anybody of its side can know.</summary>
    private bool Gone(int target, int cell)
    {
        if (target < 0) return false;
        int slot = _world.SlotOf(target);
        return slot < 0 ? View.Sees(cell) : _world.Team[slot] == _side || View.SawFall(slot) || !_world.TypeOf(slot).IsBuilding && !View.CanSee(slot) && _world.Tick - View.LastSeen(slot).Tick > 25 * Second;
    }

    /// <summary>Dry ground before a place where an army gathers, out of the reach of those who are there, or -1 when it is so near that they go at once.</summary>
    private int CampBefore(int cell, List<int> units)
    {
        int[] land = [.. units.Where(i => _world.Kind[i] is not (Mover.Ship or Mover.Air))];
        if (land.Length == 0) return -1;
        int from = MiddleOf(land), whole = Metres(from, cell), best = -1, least = int.MaxValue;
        if (whole < 330) return -1;
        int region = Map.Region(Mover.Land, Map.Front(_start));
        foreach (int camp in _match.Camps)
        {
            int left = Metres(camp, cell);
            if (left is < 170 or > 300 || Metres(from, camp) + left * 2 is var way && way >= least || way > whole * 3 / 2 + left) continue;
            if (Map.Region(Mover.Land, camp) != region || Guarded(camp) || !CanCross(from, camp, land)) continue;
            (least, best) = (way, camp);
        }
        return best;
    }

    // ---- On the way ----

    private void Begin(Call call, int[] units, int camp, int water, int danger)
    {
        int tick = _world.Tick, time = units.Length == 0 ? 0 : units.Max(i => TimeFor(_world.CellOf(i), call.Cell, [i]));
        _errand = new Errand
        {
            Number = call.Number, From = call.From, Kind = call.Kind, Cell = call.Cell, Water = water, Target = call.Target, Camp = camp, Began = tick, Until = tick + time * 3 / 2 + 3 * Minute,
            Stage = camp >= 0 ? Stage.Gathers : Stage.Goes, Waits = -1, Strength = Math.Max(1, Strength(units)), Seen = danger,
        };
        foreach (Call c in _match.Calls) if (c == call || call.From == _player && c.From == _player) _answered.Add(c.Number);
        _helpers.Clear();
        _helpers.AddRange(units);
        foreach (int i in units) (_role[i], _sentAt[i], _way[i], _gathers[i]) = (Post.Helper, tick, -1, false);
        March(_errand, units);
    }

    /// <summary>It is over: whoever is near an enemy goes on fighting him, the others go home.</summary>
    private void End(bool fights)
    {
        foreach (int i in _helpers) if (_role[i] == Post.Helper) (_role[i], _sentAt[i], _way[i]) = (fights && !_world.TypeOf(i).Jet ? Post.Attacker : Post.Army, 0, -1);
        int[] back = fights ? [] : [.. _helpers.Where(i => !_world.TypeOf(i).Jet && _world.Kind[i] != Mover.Ship && Far(_world.CellOf(i), Base) > 200_000L * 200_000 && (_world.Kind[i] != Mover.Land || CanCross(_world.CellOf(i), Map.Front(_start), [i])))];
        if (back.Length > 0) Give(OrderKind.Move, Map.Front(_start), back, cautious: true);
        _errand = null;
        _helpers.Clear();
    }

    private void March(Errand e, IEnumerable<int> units)
    {
        int land = e.Stage == Stage.Gathers ? e.Camp : e.Cell;
        foreach (IGrouping<int, int> part in units.Where(i => !_world.TypeOf(i).Jet).GroupBy(i => _world.Kind[i] == Mover.Ship ? e.Water : land))
            if (part.Key >= 0) { foreach (int i in part) (_way[i], _sentAt[i]) = (part.Key, _world.Tick); Give(OrderKind.AttackMove, part.Key, part, cautious: true); }
    }

    private void Run(Errand e)
    {
        int tick = _world.Tick;
        _helpers.RemoveAll(i => !_mine.Contains(i) || _role[i] != Post.Helper);
        Call? call = _match.Calls.FirstOrDefault(c => c.Number == e.Number);
        int slot = _world.SlotOf(e.Target);
        if (slot >= 0 && View.CanSee(slot)) e.Cell = _world.CellOf(slot);
        if (call == null || _match.IsInAlarm(_player) && e.Stage != Stage.There || tick > e.Until && e.Stage != Stage.There) { Say(call == null ? "nocall" : _match.IsInAlarm(_player) ? "alarm" : "time"); End(false); return; }
        if (Gone(e.Target, e.Cell)) { Say("gone"); End(true); return; }
        if (e.Kind == CallKind.Defend) e.Cell = call.Cell;
        foreach (int i in _helpers.ToArray())
            if (!_world.TypeOf(i).Jet && _world.Health[i] < _world.TypeOf(i).Health * 25 && _world.Aim[i] < 0) { _role[i] = Post.Army; _helpers.Remove(i); }
        int strong = Strength(_helpers);
        if (_helpers.Count == 0 || strong * 3 < e.Strength) { Say($"beaten {strong} of {e.Strength}"); End(false); return; }  // beaten
        // When they learn on the way that far more is waiting there than anybody thought, they turn round.
        int danger = Defended(e.Cell);
        if (e.Stage != Stage.There && e.Kind != CallKind.Defend && danger > e.Seen * 3 / 2 + 5 && danger * 10 > (strong + Together(call, e.Cell, 600_000)) * 12) { Say($"more {danger} than {e.Seen}, strong {strong} + {Together(call, e.Cell, 600_000)}"); End(e.From == _player); return; }
        void Say(string why) { if (Environment.GetEnvironmentVariable("WHY") != null) Console.WriteLine($"END {_player} {e.Kind} {e.Stage} {why} after {(tick - e.Began) / 20}"); }

        if (e.Stage == Stage.Gathers && Gathered(e, call, strong)) { e.Stage = Stage.Goes; March(e, _helpers); }
        else
        {
            int[] idle = [.. _helpers.Where(i => _world.Order[i] == OrderKind.None && _world.Aim[i] < 0 && tick - _sentAt[i] > 6 * Second && Far(_world.CellOf(i), _world.Kind[i] == Mover.Ship ? e.Water : e.Stage == Stage.Gathers ? e.Camp : e.Cell) > 30_000L * 30_000)];
            if (idle.Length > 0) March(e, idle);
        }
        SendBombs(e, slot);
        if (e.Stage == Stage.Goes)
        {
            int there = Strength(_helpers.Where(i => Far(_world.CellOf(i), _world.Kind[i] == Mover.Ship ? e.Water : e.Cell) < AtGoal || _world.Aim[i] >= 0 && Far(_world.CellOf(i), e.Cell) < Around110));
            if (there * 5 >= strong * 2) (e.Stage, e.Arrived) = (Stage.There, tick);
        }
        if (e.Stage != Stage.There) return;
        if (slot >= 0) StormFor(e, slot, danger);
        int stays = tick - e.Arrived;
        bool quiet = danger == 0;
        switch (e.Kind)
        {
            case CallKind.Hold when stays > OnHelp.Holds && quiet || stays > 5 * Minute || LeavesForSea(e): End(false); break;
            case CallKind.Attack when stays > 4 * Minute || LeavesForSea(e): End(false); break;
        }
    }

    /// <summary>Whether tanks stand on ground that the sea takes soon.</summary>
    private bool LeavesForSea(Errand e) => !Map.NeverCloses(Mover.Land, e.Cell) && !Map.Clock.Still && TimeToCross() < 25 * Second && _helpers.Any(i => _world.Kind[i] is Mover.Land or Mover.Foot);

    /// <summary>Whether they have waited long enough before the attack: for their own ones, and for the army of whoever asked when that is near.</summary>
    private bool Gathered(Errand e, Call call, int strong)
    {
        int tick = _world.Tick, there = Strength(_helpers.Where(i => _world.Kind[i] == Mover.Ship || Far(_world.CellOf(i), e.Camp) < AtGoal));
        if (there == 0) return false;
        if (e.Waits < 0) e.Waits = tick;
        int waited = tick - e.Waits;
        if (!Map.NeverCloses(Mover.Land, e.Cell) || !CanCross(e.Camp, e.Cell, _helpers)) { if (TimeToCross() < TimeFor(e.Camp, e.Cell, _helpers) + 45 * Second) return true; } // the sea does not wait
        bool fighting = Together(call, e.Cell, 130_000) >= 4;
        if (fighting && there * 2 >= strong) return true;       // they have begun without them
        if (there * 5 < strong * 4 && waited < 45 * Second) return false;
        int coming = Together(call, e.Cell, 900_000), beside = Together(call, e.Cell, 330_000);
        return coming < 5 || beside * 10 >= coming * 7 || waited > 100 * Second;
    }

    /// <summary>Whoever stands at what should be destroyed shoots at that, as soon as those who defend it are weaker.</summary>
    private void StormFor(Errand e, int slot, int danger)
    {
        if (!View.CanSee(slot) || danger * 3 > Strength(_helpers) * 2 && _world.TypeOf(slot).Damage == 0) return;
        int[] there = [.. _helpers.Where(i => !_world.TypeOf(i).Jet && _world.Order[i] != OrderKind.Attack && _world.DistanceBetween(i, slot) < AtGoal && _world.Types.GunFor(_world.Type[i], _world.Type[slot]) != null)];
        if (there.Length > 0) _match.Give(new Command(_player, OrderKind.Attack, -1, e.Target, [.. there.Select(_world.IdOf)]));
    }

    // ---- Aircraft ----

    private bool BombsForAlly => _errand is { Target: >= 0, Kind: CallKind.Attack };

    private int[] BombersFor(int cell) => [.. _mine.Where(i => _world.TypeOf(i) is { Jet: true, Role: Role.Bomber } type && _world.Order[i] == OrderKind.None && _world.Ammo[i] == type.Ammo && _world.Health[i] > type.Health * 60 && Flak(_world.CellOf(i), cell) <= type.Cost * 2)];

    private long Harm(int[] bombers, int target) => bombers.Sum(i => (long)_world.Types.Blow(_world.Type[i], _world.Type[target]) * _world.TypeOf(i).Ammo * 8 / 10);

    /// <summary>The bombers strike what an ally wants destroyed when the army is at it, or at once when nobody else gets there.</summary>
    private void SendBombs(Errand e, int slot)
    {
        if (e.Kind != CallKind.Attack || slot < 0 || e.Stage != Stage.There && _helpers.Any(i => !_world.TypeOf(i).Jet)) return;
        int[] ready = [.. BombersFor(e.Cell).Where(i => _world.Types.Blow(_world.Type[i], _world.Type[slot]) > 0)];
        if (ready.Length > 0) _match.Give(new Command(_player, OrderKind.Attack, -1, e.Target, [.. ready.Select(_world.IdOf)]));
    }

    // ---- Attacks of its own, at the same time as those of its allies ----

    private const int LeavesWith = 20 * Second;     // so long after an ally has set off from the assembly it still goes with him
    private int _setOff = -1;                       // when it last set off from the assembly

    /// <summary>The computers on its side who fight the same enemy.</summary>
    private IEnumerable<Builder> Partners()
    {
        if (StaysAlone || Environment.GetEnvironmentVariable("NOSHARE") != null) yield break;
        for (int p = 0; p < _match.Players.Length; p++) if (IsAlly(p) && _match.BuilderOf(p) is { } other && other._rival == _rival && other._assemblyOf == _rival && other._assembly >= 0 && !other.StaysAlone) yield return other;
    }

    private int SharedAssembly(int target, int[] units)
    {
        foreach (Builder other in Partners())
            if (other._mine.Any(i => other._role[i] == Post.Attacker && other._gathers[i]) && Metres(other._assembly, target) is > 120 and < 500 && Map.Region(Mover.Land, other._assembly) == Map.Region(Mover.Land, Base) && !Guarded(other._assembly) && CanCross(Base, other._assembly, units)) return other._assembly;
        return -1;
    }

    /// <summary>The strength of allies who stand where it gathers.</summary>
    private int AlliesAt(int assembly) => Partners().Sum(o => Far(o._assembly, assembly) > AtGoal ? 0 : Strength(o._mine.Where(i => o._role[i] == Post.Attacker && _world.Alive[i] && _world.Kind[i] != Mover.Ship && Far(_world.CellOf(i), assembly) < 80_000L * 80_000)));

    /// <summary>Whether an ally is on his way to the same assembly with an army that is worth waiting for. When he has just set off nobody waits.</summary>
    private bool WaitsForAlly()
    {
        if (_world.Tick - _gatheredSince > Patience * 2 / 3) return false;
        foreach (Builder other in Partners())
        {
            if (Far(other._assembly, _assembly) > AtGoal || other._setOff >= 0 && _world.Tick - other._setOff < LeavesWith) continue;
            if (Strength(other._mine.Where(i => other._role[i] == Post.Attacker && other._gathers[i] && _world.Alive[i] && Far(_world.CellOf(i), _assembly) is > 80_000L * 80_000 and < 700_000L * 700_000)) >= Follows) return true;
        }
        return false;
    }

    /// <summary>An ally has set off a moment ago.</summary>
    private bool GoesWithAlly() => Partners().Any(o => Far(o._assembly, _assembly) < AtGoal && o._setOff >= 0 && _world.Tick - o._setOff < LeavesWith);

    /// <summary>
    /// The strength of its rival that stands at the bases of its allies now, far from his own: who attacks them has left his
    /// own base open. To strike there helps them more than to come too late.
    /// </summary>
    private int AwayAtAllies()
    {
        if (_rival < 0 || _hurtsAllies[_rival] == 0 || StaysAlone) return 0;
        long away = 0;
        foreach ((int enemy, int at) in _known)
            if (_world.Player[enemy] == _rival && _world.TypeOf(enemy) is { IsBuilding: false, Damage: > 0, Jet: false } type && View.CanSee(enemy) && Far(at, HomeOf(_rival)) > 450_000L * 450_000 && IsAtBuilding(at, mine: false)) away += type.Cost;
        return (int)(away / OneStrong);
    }

    // ---- What it asks for ----

    /// <summary>
    /// It wants to attack and is too weak alone. When its allies have what is missing it asks them, once, and goes when they go.
    /// A person is only asked when the computers are not enough.
    /// </summary>
    private void AskForArmy(int goal, int[] ready, int needed)
    {
        int own = Strength(ready);
        if (!_presses || _errand != null || _world.Tick < _askAgain || own < 8 || own * 3 < needed || StaysAlone || !HasAllies || _match.IsInAlarm(_player) || !CanCross(Base, goal, ready)) return;
        if (_match.Calls.Any(c => c.From == _player && c.Kind != CallKind.Defend)) return;
        // Two armies go for what decides the match: what makes the buildings and units of their rival.
        if (Goal(Base, false, true) is >= 0 and var heart && CanCross(Base, heart, ready)) goal = heart;
        int target = -1, spare = 0, person = -1, near = 0;
        foreach ((int enemy, int at) in Enemies()) if (_world.TypeOf(enemy).IsBuilding && _world.Player[enemy] == _rival && Far(at, goal) < 12_000L * 12_000) { target = enemy; break; }
        if (target < 0) return; // it does not know what is there
        _askAgain = _world.Tick + AskRest;
        for (int p = 0; p < _match.Players.Length; p++)
        {
            if (!IsAlly(p) || _match.IsInAlarm(p)) continue;
            int army = 0;
            for (int i = 0; i < _world.Count; i++) if (_world.Alive[i] && _world.Player[i] == p && _world.TypeOf(i) is { Damage: > 0, Jet: false, IsBuilding: false } type && _world.Kind[i] != Mover.Ship && Metres(_world.CellOf(i), goal) < 1300) army += type.Cost;
            army = army / OneStrong * 6 / 10;
            if (IsPerson(p)) { if (_match.MayRing(p) && army > near) (person, near) = (p, army); }
            else if (_match.BuilderOf(p) is { _errand: null } other && !other.StaysAlone && other._rival == _rival) spare += army;
        }
        if (person < 0 || own + spare >= needed || own + spare + near < needed) return; // computers who fight the same enemy gather at one place anyway
        _match.Give(new Command(_player, OrderKind.AskAllies, goal, _world.IdOf(target), [], Type: person));
    }
}
