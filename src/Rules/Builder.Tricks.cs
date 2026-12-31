namespace TidebreakWars.Rules;

// What a person sees of a computer that thinks: it takes a losing group home, and it shows itself in one place and comes in another.
// It wins as much with it as without: docs/clever.md. How much of it a commander does follows from their character.
public sealed partial class Builder
{
    /// <summary>For the match tool: how often a group turned round, and how often a few led the enemy away.</summary>
    internal int Turned { get; private set; }
    internal int Feigned { get; private set; }

    /// <summary>For the match tool: the last of them, when it was, where they were, where they went and who.</summary>
    internal (string What, int Tick, int From, int To, int[] Who) LastTrick { get; private set; } = ("", -1, -1, -1, []);

    /// <summary>For the match tool: what it does with its army, and why it does not finish.</summary>
    internal string Plans
    {
        get
        {
            if (_rival < 0) return "no rival";
            int home = HomeOf(_rival);
            string roles = string.Join(" ", _mine.Where(i => _world.Alive[i] && _world.TypeOf(i).Damage > 0).GroupBy(i => (_role[i], Kind: _world.Kind[i] switch { Mover.Ship => "ships", Mover.Air => "air", _ => "land" })).OrderByDescending(g => Strength(g)).Take(7).Select(g => $"{g.Key.Item1}/{g.Key.Kind} {Strength(g)}{(g.Key.Item1 == Post.Attacker ? $" ({g.Average(i => Metres(_world.CellOf(i), home)):F0} m off, {Strength(g.Where(i => _world.Order[i] == OrderKind.None && _world.Aim[i] < 0))} idle, {Strength(g.Where(i => _gathers[i]))} gather)" : "")}"));
            return $"{(Finishes ? "FINISHES" : "")}{(Hides() ? " HIDES" : "")} fears {FearedThere()} there, {Feared()} in all, power {_power[_rival]}; assembly {(_assembly < 0 ? "none" : $"{Metres(_assembly, home)} m, {Strength(AtAssembly())} there, wants {ToFinish(FearedThere(), Strength(_mine.Where(i => _world.Kind[i] != Mover.Ship)))}")}; knows {KnownCores(_rival)} cores; waited {_waited}, attacks {_attacks}; supply {Me.Supply}; {roles}";
        }
    }

    // ---- Armies that live ----

    private const long OfFight = 75_000L * 75_000;  // square mm: who is this near takes part
    private const long OfSeaFight = 100_000L * 100_000; // the same at sea
    private const int LongWay = 450_000;            // mm: from further away nobody turns round
    private const int AFew = 4;                     // a strength
    private const int RestsFor = 60 * Second;       // so long whoever has broken off is left alone at most, or until he is home
    private readonly int[] _restsUntil;                 // for each unit

    /// <summary>Whether it is still on its way home from a fight that was lost. Nobody sends it back into that.</summary>
    private bool Rests(int i) => _restsUntil[i] > _world.Tick && Far(_world.CellOf(i), Base) > 130_000L * 130_000;

    /// <summary>
    /// With less than this share of the strength of the other side its attackers turn round, in percent. Below 45 a group loses nearly all it has.
    /// Who goes home early anyway does so here too, and who hardly ever does fights to the last.
    /// </summary>
    private int Lost => _character.Home < 25 ? 0 : _character.Home + 10;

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
        if (Has(Thought.Hauls) && Lost > 0) HaulOff();
        if (!Has(Thought.Lives) || Lost == 0) return;
        List<int> left = [.. _mine.Where(i => _role[i] is Post.Attacker or Post.Raider && _world.Kind[i] is not (Mover.Ship or Mover.Air))];
        if (left.Count == 0) return;
        // Allies and giants fight beside it too.
        int[] friends = [.. Enumerable.Range(0, _world.Count).Where(i => _world.Alive[i] && _world.Team[i] == _side && _world.TypeOf(i).Damage > 0 && !_world.IsAboard(i))];
        Span<int> own = stackalloc int[_world.Types.Count], foes = stackalloc int[_world.Types.Count];
        while (left.Count > 0)
        {
            int first = left[0];
            int[] group = [.. left.Where(i => _world.DistanceBetween(i, first) < OfFight)];
            left.RemoveAll(group.Contains);
            int here = MiddleOf(group);
            // At its own door nobody goes home, and from far away nobody comes back in time: on large coasts it won nothing and saved hardly anything.
            if (Far(here, Base) is < 130_000L * 130_000 or > (long)LongWay * LongWay) continue;
            foes.Clear();
            bool any = false;
            foreach ((int enemy, int at) in Enemies())
                if (_world.TypeOf(enemy).Damage > 0 && Far(at, here) < OfFight) { foes[_world.Type[enemy]] += Left(enemy); any = true; }
            if (!any) continue;
            own.Clear();
            foreach (int i in friends) if (Far(_world.CellOf(i), here) < OfFight) own[_world.Type[i]] += Left(i);
            if (Force(own, foes) * 100 >= Force(foes, own) * Lost) continue;
            // A few who are apart from the others fall back to them and not to the base.
            if (group.Sum(i => _world.TypeOf(i).Cost) < AFew * OneStrong && Others(group, here) is >= 0 and var others)
            {
                foreach (int i in group) _sentAt[i] = _world.Tick;
                Give(OrderKind.Move, others, group, cautious: true);
                continue;
            }
            int goal = Map.Front(_start);
            // All of them or nobody: who stayed behind because the sea is in his way would fall alone.
            if (group.Any(i => _world.Kind[i] == Mover.Land && !CanCross(_world.CellOf(i), goal, [i]))) continue;
            foreach (int i in group) (_role[i], _sentAt[i], _way[i], _gathers[i], _restsUntil[i]) = (Post.Army, _world.Tick, -1, false, _world.Tick + RestsFor);
            Give(OrderKind.Move, goal, group, cautious: true);
            Turned++;
            LastTrick = ("turns round", _world.Tick, here, goal, group);
        }

        // The middle of the nearest own group that is large enough and nearer than the base. Or -1.
        int Others(int[] few, int here)
        {
            int best = -1;
            long nearest = Far(here, Base);
            foreach (int i in friends)
            {
                if (_world.Player[i] != _player || _role[i] != Post.Attacker || few.Contains(i) || _world.Kind[i] is Mover.Ship or Mover.Air || Far(_world.CellOf(i), here) is var far && (far < OfFight || far >= nearest)) continue;
                if (friends.Where(o => _world.Player[o] == _player && _world.DistanceBetween(o, i) < OfFight).Sum(o => _world.TypeOf(o).Cost) < 2 * AFew * OneStrong || !CanCross(here, _world.CellOf(i), few)) continue;
                (nearest, best) = (far, _world.CellOf(i));
            }
            return best;
        }
    }

    /// <summary>The same for ships. Their guns reach further, and home is the harbour.</summary>
    private void HaulOff()
    {
        List<int> left = [.. _mine.Where(i => _role[i] == Post.Sailor && IsOfFleet(i))];
        if (left.Count == 0) return;
        int[] friends = [.. Enumerable.Range(0, _world.Count).Where(i => _world.Alive[i] && _world.Team[i] == _side && _world.TypeOf(i).Damage > 0 && !_world.IsAboard(i))];
        int harbour = Map.Harbour(_start);
        Span<int> own = stackalloc int[_world.Types.Count], foes = stackalloc int[_world.Types.Count];
        while (left.Count > 0)
        {
            int first = left[0];
            int[] group = [.. left.Where(i => _world.DistanceBetween(i, first) < OfSeaFight)];
            left.RemoveAll(group.Contains);
            int here = MiddleOf(group);
            if (Far(here, harbour) < 130_000L * 130_000) continue; // at its own door it stays
            foes.Clear();
            bool any = false;
            foreach ((int enemy, int at) in Enemies())
                if (_world.TypeOf(enemy).Damage > 0 && Far(at, here) < OfSeaFight) { foes[_world.Type[enemy]] += Left(enemy); any = true; }
            if (!any) continue;
            own.Clear();
            foreach (int i in friends) if (Far(_world.CellOf(i), here) < OfSeaFight) own[_world.Type[i]] += Left(i);
            if (Force(own, foes) * 100 >= Force(foes, own) * Lost) continue;
            foreach (int i in group) (_role[i], _sentAt[i], _way[i], _restsUntil[i]) = (Post.Army, _world.Tick, -1, _world.Tick + RestsFor);
            Give(OrderKind.Move, harbour, group, cautious: true);
            Turned++;
        }
    }

    /// <summary>What a unit is worth with the health that it has, as far as it can see that.</summary>
    private int Left(int i) => _world.Team[i] == _side || View.CanSee(i) ? (int)(_world.TypeOf(i).Cost * (long)_world.Health[i] / (_world.TypeOf(i).Health * 100)) : _world.TypeOf(i).Cost;

    // ---- A feint ----

    private const int Decoys = 9;                   // the group of a split attack that only shows itself: _wing
    private int _feintAt = -1, _feintFrom, _feintFor, _nextFeint; // where a few show themselves, since when, how long the army waits, and when it thinks of the next one
    private bool _feintRuns;                        // they turn round when somebody comes for them

    /// <summary>Who keeps everybody together does not split them for this, and who keeps at a distance or takes the hurt ones home does not risk a few.</summary>
    private bool IsBold => _character.Fronts > 0 && _character.Home < 40;

    /// <summary>
    /// Before a large attack sets off, its quickest go to another place of the enemy and are seen there. The army follows when the guards have
    /// turned round. Only against somebody who has an army to send, and only when what stays is enough by itself. One time in four it comes
    /// without, and each time the wait is another and the few either fight there or run: who has seen it once does not know the next one.
    /// </summary>
    /// <returns>Whether the army waits for that.</returns>
    private bool Feigns(int[] ready, int target)
    {
        if (!Has(Thought.Feints) || !IsBold) return false;
        int tick = _world.Tick;
        if (_feintAt >= 0)
        {
            if (tick - _feintFrom < _feintFor) return true;
            _feintAt = -1;
            return false;
        }
        if (tick < _nextFeint || Strength(ready) < 8 || Feared() < 4) return false;
        int other = OtherPlace([target]);
        if (other < 0) return false;
        int most = Math.Min(5, Strength(ready) / 3) * OneStrong, sent = 0;
        int[] quick = [.. ready.Where(i => _world.TypeOf(i) is { Armour: not Armour.Heavy, Speed: >= Quick }).OrderByDescending(_world.SpeedOf).ThenBy(i => i).TakeWhile(i => (sent += _world.TypeOf(i).Cost) <= most)];
        if (quick.Length < 2 || _many && !CanCross(Base, other, quick)) return false;
        // The army sets off when the few are about to be seen.
        int wait = Math.Clamp(TimeFor(_world.CellOf(quick[0]), other, quick) * (60 + _dice.Next(41)) / 100, 12 * Second, 50 * Second);
        if (!Map.Clock.Still && TimeToCross() is > 0 and var left && left < wait + 70 * Second) return false; // it would come too late for the flats
        _nextFeint = tick + (3 * 60 + _dice.Next(120)) * Second;
        if (_dice.Next(4) == 0) return false;
        (_feintAt, _feintFrom, _feintFor, _feintRuns) = (other, tick, wait, _dice.Next(2) == 0);
        foreach (int i in quick) (_role[i], _wing[i], _gathers[i]) = (Post.Attacker, Decoys, false);
        Give(OrderKind.AttackMove, other, quick, cautious: true);
        Feigned++;
        LastTrick = (_feintRuns ? "feint that runs" : "feint that fights", tick, target, other, quick);
        return true;
    }

    /// <summary>The army follows its few also when the usual moment to set off has just passed. There was time enough for the flats when they went.</summary>
    private bool FollowsFeint => _feintAt >= 0 && _world.Tick - _feintFrom < _feintFor + 20 * Second;

    /// <summary>Whoever once went ahead and goes with the army now belongs to it again.</summary>
    private void RejoinArmy(int[] ready)
    {
        if (Has(Thought.Feints)) foreach (int i in ready) if (_wing[i] == Decoys) _wing[i] = 0;
    }

    /// <summary>The few run as soon as as many come for them as they are: then they have what they wanted.</summary>
    private void MindDecoys()
    {
        if (!_feintRuns) return;
        int[] few = [.. _mine.Where(i => _role[i] == Post.Attacker && _wing[i] == Decoys)];
        if (few.Length == 0) return;
        int here = MiddleOf(few), comes = 0;
        if (Far(here, Base) < 130_000L * 130_000) return;
        foreach ((int enemy, int at) in Enemies())
            if (!_world.TypeOf(enemy).IsBuilding && _world.TypeOf(enemy).Damage > 0 && View.CanSee(enemy) && Far(at, here) < OfFight) comes += _world.TypeOf(enemy).Cost;
        if (comes < few.Sum(i => _world.TypeOf(i).Cost)) return;
        foreach (int i in few) (_role[i], _wing[i], _sentAt[i], _way[i], _restsUntil[i]) = (Post.Army, 0, _world.Tick, -1, _world.Tick + RestsFor);
        Give(OrderKind.Move, Map.Front(_start), few, cautious: true);
    }
}
