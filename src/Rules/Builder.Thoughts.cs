namespace TidebreakWars.Rules;

/// <summary>What the better computers think of besides the rest. Each one can be left out, to measure what it is worth: docs/clever.md.</summary>
[Flags]
internal enum Thought
{
    None = 0,
    /// <summary>It asks what its whole army cannot answer, and not only which unit is good.</summary>
    Answers = 1,
    /// <summary>A group that is losing its fight goes home together, as long as somebody is left.</summary>
    Lives = 2,
    /// <summary>It goes for what the enemy misses most, and not for what is nearest.</summary>
    Hurts = 4,
    /// <summary>It sends as many as an intruder needs, and only who can hit him. So nobody draws a whole army away with a few.</summary>
    Guards = 8,
    /// <summary>A few quick ones show themselves somewhere else before its army comes.</summary>
    Feints = 16,
    /// <summary>Who has no weapon gets out of the fire.</summary>
    Shelters = 32,
    /// <summary>Power comes before everything else: without it all guns are silent.</summary>
    Lights = 64,
    /// <summary>Raiders go for what is missed most of all that nobody guards, power plants too.</summary>
    Raids = 128,
    /// <summary>It does not set off against an army that it knows to be stronger, and asks for less with each low water that it lets pass.</summary>
    Weighs = 256,
    All = -1,
}

// Which computer has which thoughts.
public sealed partial class Builder
{
    /// <summary>For the match tool: the thoughts that a player has. In the game nobody sets it.</summary>
    internal static Func<Match, byte, Thought>? ThinksOf;

    private readonly Thought _thoughts;
    internal static readonly int[] Dial = [45, 150, 100, 180, 25, 0, 110, 12]; // TRIAL

    private static Thought Of(Match match, byte player, BotLevel level) => ThinksOf?.Invoke(match, player) ?? (match.Setup.Mission != null ? Thought.None : level switch
    {
        BotLevel.Hard => Thought.All,
        BotLevel.Admiral => Thought.All,
        _ => Thought.None,
    });

    private bool Has(Thought thought) => (_thoughts & thought) != 0;

    // ---- An answer ----
    // Which unit is good for its money says nothing about what the army lacks: ten good tanks are worth nothing against one airship
    // that none of them can hit. So what its army can hardly answer counts for more when it chooses the next unit.

    private const int Uncovered = 300;              // percent more that an enemy counts for whom nobody can answer
    private readonly int[] _gap = [100, 100, 100];  // for what flies, swims and stands on the ground: how much it counts, in percent

    private static int RealmOf(UnitType type) => type.Mover switch { Mover.Air => 0, Mover.Ship => 1, _ => 2 };

    /// <summary>Compares for each realm what it expects there with what of its own can fight it.</summary>
    private void FindGaps()
    {
        Array.Fill(_gap, 100);
        if (!Has(Thought.Answers)) return;
        Span<long> expects = stackalloc long[3], covers = stackalloc long[3];
        expects.Clear(); covers.Clear();
        foreach (UnitType enemy in _world.Types.All) if (enemy.Damage > 0) expects[RealmOf(enemy)] += _expects[enemy.Index];
        foreach (UnitType own in _world.Types.All)
        {
            if (_have[own.Index] == 0 || own.Damage == 0) continue;
            for (int realm = 0; realm < 3; realm++)
            {
                if (expects[realm] == 0) continue;
                long share = 0;                     // how well it does there, from 0 to 100
                foreach (UnitType enemy in _world.Types.All)
                {
                    if (_expects[enemy.Index] == 0 || enemy.Damage == 0 || RealmOf(enemy) != realm) continue;
                    long gain = Rate(own, enemy);
                    if (gain > 0) share += _expects[enemy.Index] * 100L * gain / (gain + Rate(enemy, own) + 1);
                }
                covers[realm] += _have[own.Index] * (share / expects[realm]) / 50; // half against half is an even fight
            }
        }
        for (int realm = 0; realm < 2; realm++) if (expects[realm] > 0) _gap[realm] = 100 + (int)(Uncovered * Math.Max(0, expects[realm] - covers[realm]) / expects[realm]);
    }

    // ---- Armies that live ----

    private const long OfFight = 75_000L * 75_000;  // square mm: who is this near takes part
    private const int Lost = 45;                    // a side with less than this share of the strength of the other loses nearly all it has, in percent

    /// <summary>What a side can do in a fight: what of the other each of its types can hit, by their price and what is left of them.</summary>
    /// <param name="own">For each type, what there is of it in money.</param>
    private long Force(ReadOnlySpan<int> own, ReadOnlySpan<int> other)
    {
        long all = 0, force = 0;
        foreach (int cost in other) all += cost;
        if (all == 0) { foreach (int cost in own) force += cost; return force; }
        for (int a = 0; a < own.Length; a++)
        {
            if (own[a] == 0) continue;
            long hits = 0;
            for (int b = 0; b < other.Length; b++) if (other[b] > 0 && _world.Types.GunFor(a, b) != null) hits += other[b];
            force += own[a] * hits / all;
        }
        return force;
    }

    /// <summary>
    /// Looks at each group that is out there and fights. What is clearly losing drives home, all at the same moment: what lives is repaired
    /// and comes back with the next attack, and what falls one by one only teaches the enemy.
    /// </summary>
    private void BreakOff()
    {
        if (!Has(Thought.Lives)) return;
        List<int> left = [.. _mine.Where(i => _role[i] is Post.Attacker or Post.Raider && _world.Kind[i] is not (Mover.Ship or Mover.Air))];
        Span<int> own = stackalloc int[_world.Types.Count], foes = stackalloc int[_world.Types.Count];
        while (left.Count > 0)
        {
            int first = left[0];
            int[] group = [.. left.Where(i => _world.DistanceBetween(i, first) < OfFight)];
            left.RemoveAll(group.Contains);
            int here = MiddleOf(group);
            if (Far(here, Base) < 130_000L * 130_000) continue; // at its own door nobody goes home
            foes.Clear();
            bool any = false;
            foreach ((int enemy, int at) in Enemies())
                if (_world.TypeOf(enemy).Damage > 0 && Far(at, here) < OfFight) { foes[_world.Type[enemy]] += Left(enemy); any = true; }
            if (!any) continue;
            own.Clear();
            foreach (int i in _mine) if (_world.TypeOf(i).Damage > 0 && Far(_world.CellOf(i), here) < OfFight) own[_world.Type[i]] += Left(i);
            if (Force(own, foes) * 100 >= Force(foes, own) * Dial[0]) continue;
            int goal = Map.Front(_start);
            int[] home = [.. group.Where(i => _world.Kind[i] != Mover.Land || !_many || CanCross(_world.CellOf(i), goal, [i]))];
            if (home.Length == 0) continue;
            foreach (int i in home) (_role[i], _sentAt[i], _way[i], _gathers[i]) = (Post.Army, _world.Tick, -1, false);
            Give(OrderKind.Move, goal, home, cautious: true);
        }

        int Left(int i) => _world.Team[i] == _side || View.CanSee(i) ? (int)(_world.TypeOf(i).Cost * (long)_world.Health[i] / (_world.TypeOf(i).Health * 100)) : _world.TypeOf(i).Cost;
    }

    // ---- What hurts ----

    /// <summary>What an enemy loses with a building, in money: its price, what it would earn in the next minutes, and what stands still without it.</summary>
    private long Misses(int building)
    {
        UnitType type = _world.TypeOf(building);
        int player = _world.Player[building];
        long worth = type.Cost + 3L * type.Income;
        if (IsPreyType(type)) worth += WorthARefinery / 2;
        if (type.IsCore) worth += type.Cost;
        if (type.Power > 0 || type.IsCore)
        {
            int made = 0, used = 0, guns = 0, same = 0;
            foreach ((int other, _) in Enemies())
            {
                if (_world.Player[other] != player || _world.TypeOf(other) is not { IsBuilding: true } its) continue;
                if (its.Power > 0) made += its.Power; else used -= its.Power;
                if (its.Damage > 0) guns += its.Cost;
                if (its.Index == type.Index) same++;
            }
            if (type.Power > 0 && made - type.Power < used) worth += guns / 2 + 1500; // his guns are silent then, and his factories slow
            if (type.IsCore && same == 1) worth += type.Cost;                          // and that is the only one it knows of
        }
        return worth;
    }

    private int _goes = Strong;                     // the strength of those for whom it looks for a target

    /// <summary>The place where an army does most harm: what the enemy misses there, by the way to it and by what guards it. Or -1.</summary>
    private int Sorest(int from, int strength)
    {
        int best = -1;
        long most = 0;
        foreach ((int enemy, int at) in Enemies())
        {
            if (_many && _world.Player[enemy] != _rival || _world.TypeOf(enemy) is not { IsBuilding: true, Damage: 0, OnWater: false, IsOfPlace: false } || !CanReach(at, false)) continue;
            int danger = 0;
            long beside = 0;
            foreach ((int cell, int more) in _armed) if (Far(cell, at) < OfFight) danger += more;
            foreach ((int other, int cell) in Enemies()) if (other != enemy && _world.Player[other] == _world.Player[enemy] && _world.TypeOf(other).IsBuilding && Far(cell, at) < 40_000L * 40_000) beside += _world.TypeOf(other).Cost;
            long worth = (Misses(enemy) + beside / 4) * 1000 / (Metres(from, at) + Dial[1]) * strength / (strength + danger * Dial[2] / 100 + 1);
            if (worth > most) (most, best) = (worth, at);
        }
        return best;
    }

    // ---- Not to be fooled ----

    /// <summary>
    /// Guards for each group of intruders at its base, the one that threatens most first: those who are near and can hit him, until they are
    /// clearly stronger. The others stay where they are, for whoever comes next.
    /// </summary>
    /// <returns>Whether somebody is at its base.</returns>
    private bool Guard()
    {
        var left = new List<(int Unit, int Cell)>();
        foreach ((int enemy, int at) in Enemies())
            if (!_world.TypeOf(enemy).IsBuilding && View.CanSee(enemy) && (_buildings.Exists(b => Far(at, MiddleOf(b, _world.X[b], _world.Y[b])) < 75_000L * 75_000) || _trucks.Count > 0 && _world.TypeOf(enemy).Damage > 0 && IsAtTruck(at))) left.Add((enemy, at));
        if (left.Count == 0) return false;
        var groups = new List<(int Cell, long Threat, int[] Foes)>();
        while (left.Count > 0)
        {
            int at = left[0].Cell, cost = 0;
            int[] foes = new int[_world.Types.Count];
            foreach ((int enemy, int cell) in left) if (Far(cell, at) < 60_000L * 60_000) { foes[_world.Type[enemy]] += _world.TypeOf(enemy).Cost; cost += _world.TypeOf(enemy).Damage > 0 ? _world.TypeOf(enemy).Cost : 100; }
            left.RemoveAll(e => Far(e.Cell, at) < 60_000L * 60_000);
            long stake = 500;
            foreach (int b in _buildings) if (Far(_world.CellOf(b), at) < 90_000L * 90_000) stake += _world.TypeOf(b).Cost * (_world.TypeOf(b).IsCore ? 2 : 1);
            groups.Add((at, Math.Min(stake, 12_000) * cost, foes));
        }
        List<int> free = [.. _mine.Where(i => _role[i] == Post.Army && _world.TypeOf(i) is { Damage: > 0, Jet: false, OnlySinks: false } && _world.Aim[i] < 0 && _world.Tick - _sentAt[i] > 5 * Second)];
        int[] own = new int[_world.Types.Count];
        foreach ((int cell, _, int[] foes) in groups.OrderByDescending(g => g.Threat).ThenBy(g => g.Cell))
        {
            if (free.Count == 0) break;
            Array.Clear(own);
            // Who fights there already, and those on their way.
            foreach (int i in _mine) if (!free.Contains(i) && _world.TypeOf(i).Damage > 0 && Far(_world.CellOf(i), cell) < 60_000L * 60_000) own[_world.Type[i]] += _world.TypeOf(i).Cost;
            foreach (int b in _buildings) if (_world.TypeOf(b).Damage > 0 && !_world.NoPower[b] && Far(_world.CellOf(b), cell) < OfFight) own[_world.Type[b]] += _world.TypeOf(b).Cost;
            var guards = new List<int>();
            foreach (int i in free.OrderBy(i => Far(_world.CellOf(i), cell)).ThenBy(i => i))
            {
                if (Force(own, foes) * 100 >= Force(foes, own) * Dial[3] && Force(own, foes) > 0) break;
                if (!CanHit(_world.Type[i], foes) || !MayGo(i, cell) || _many && _world.Kind[i] == Mover.Land && !CanCross(_world.CellOf(i), cell, [i])) continue;
                own[_world.Type[i]] += _world.TypeOf(i).Cost;
                guards.Add(i);
            }
            if (guards.Count == 0) continue;
            foreach (int i in guards) _sentAt[i] = _world.Tick;
            free.RemoveAll(guards.Contains);
            Give(OrderKind.AttackMove, cell, guards, cautious: true);
        }
        return true;
    }

    private bool CanHit(int type, int[] foes)
    {
        for (int b = 0; b < foes.Length; b++) if (foes[b] > 0 && _world.Types.GunFor(type, b) != null) return true;
        return false;
    }

    // ---- A feint ----

    private int _feintAt = -1, _feintFrom, _nextFeint; // where a few show themselves, since when, and when it thinks of the next one

    /// <summary>
    /// Before a large attack sets off, its quickest go to another place of the enemy and are seen there. The army follows half a minute later,
    /// when the guards have turned round. Only against somebody who has an army to send, and only when what stays is enough by itself.
    /// </summary>
    /// <returns>Whether the army waits for that.</returns>
    private bool Feigns(int[] ready, int target)
    {
        if (!Has(Thought.Feints) || Spreads) return false;
        if (_feintAt >= 0)
        {
            if (_world.Tick - _feintFrom < Dial[4] * Second) return true;
            _feintAt = -1;
            return false;
        }
        if (_world.Tick < _nextFeint || Strength(ready) < Dial[7] || Feared() < 6) return false;
        int other = OtherPlace([target]);
        if (other < 0) return false;
        int most = Math.Min(5, Strength(ready) / 5) * OneStrong, sent = 0;
        int[] quick = [.. ready.Where(i => _world.TypeOf(i).Armour != Armour.Heavy).OrderByDescending(_world.SpeedOf).ThenBy(i => i).TakeWhile(i => (sent += _world.TypeOf(i).Cost) <= most)];
        if (quick.Length < 2 || _many && !CanCross(Base, other, quick)) return false;
        (_feintAt, _feintFrom, _nextFeint) = (other, _world.Tick, _world.Tick + 4 * Minute);
        foreach (int i in quick) (_role[i], _wing[i]) = (Post.Attacker, 9);
        Give(OrderKind.AttackMove, other, quick, cautious: true);
        return true;
    }

    // ---- Out of the fire ----

    /// <summary>Engineers, jammers and healers near an enemy who can hit them go to where friends are and he is not.</summary>
    private void Shelter()
    {
        if (!Has(Thought.Shelters)) return;
        foreach (int i in _mine)
        {
            if (_world.TypeOf(i) is not { Damage: 0, Seats: 0 } type || type.Role == Role.Scout || _role[i] is not Post.Army || _world.IsInside(i) || _world.Order[i] is OrderKind.Attack || _world.Tick - _sentAt[i] < 6 * Second) continue;
            int here = _world.CellOf(i), at = -1;
            long nearest = 60_000L * 60_000;
            foreach ((int enemy, int cell) in Enemies())
                if (_world.TypeOf(enemy).Damage > 0 && View.CanSee(enemy) && _world.Types.GunFor(_world.Type[enemy], type.Index) != null && Far(cell, here) is var far && far < nearest) (nearest, at) = (far, cell);
            if (at < 0) continue;
            // Behind the building of its own that is nearest to it and out of his reach.
            int best = -1;
            long least = long.MaxValue;
            foreach (int b in _buildings)
            {
                int cell = MiddleOf(b, _world.X[b], _world.Y[b]);
                if (_world.TypeOf(b).OnVent || Far(cell, at) < 95_000L * 95_000 || Far(cell, here) is var way && way >= least || Guarded(cell)) continue;
                (least, best) = (way, cell);
            }
            if (best < 0) continue;
            _sentAt[i] = _world.Tick;
            Give(OrderKind.Move, best, [i], cautious: true);
        }
    }

    // ---- Power ----

    /// <summary>Whether a power plant has to be built now, whatever else is going on.</summary>
    private bool NeedsPower => Has(Thought.Lights) && Me.LowPower && Queued(_plant) == 0 && !HasNoPlace(_plant) && _match.WhyNot(_player, _plant) == Lack.None;

    // ---- Raids ----

    private bool IsWorthRaid(UnitType type) => IsPreyType(type) || Has(Thought.Raids) && type is { IsBuilding: true, Power: > 0, OnWater: false, Damage: 0 };

    /// <summary>How near a prey counts for raiders: a power plant without which all guns are silent may be further away than an extractor.</summary>
    private long PreyWay(int from, int prey, int at) => Has(Thought.Raids) ? (Metres(from, at) + 100) * 10_000_000L / Math.Max(1, Misses(prey)) : Far(from, at);

    // ---- Whether to go ----

    private int _letPass;                           // low waters without an attack

    /// <summary>The strength that an attack by land needs at least, by what it knows of the enemy.</summary>
    private int Weighed(int needed)
    {
        if (!Has(Thought.Weighs) || Spreads) return needed;
        int feared = Feared() * Dial[6] / 100;
        for (int n = 0; n < Math.Min(4, _letPass); n++) feared = feared * 3 / 4;
        return Math.Max(needed, feared);
    }
}
