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
    /// <summary>Nobody follows an army alone: those who come after it are a group themselves.</summary>
    Groups = 4,
    /// <summary>It sends as many as an intruder needs, and only who can hit him. So nobody draws a whole army away with a few.</summary>
    Guards = 8,
    /// <summary>Who has broken off comes back with more, and not at once with what is left.</summary>
    Learns = 16,
    /// <summary>Power comes before everything else: without it all guns are silent.</summary>
    Lights = 64,
    All = -1,
}

// Which computer has which thoughts.
public sealed partial class Builder
{
    /// <summary>For the match tool: the thoughts that a player has. In the game nobody sets it.</summary>
    internal static Func<Match, byte, Thought>? ThinksOf;

    private readonly Thought _thoughts;
    internal static readonly int[] Dial = [45, 5, 90, 180]; // TRIAL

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
            (_beatenAt, _beatenBy) = (_world.Tick, Strength(group) * 3 / 2 + 2);
            int goal = Map.Front(_start);
            int[] home = [.. group.Where(i => _world.Kind[i] != Mover.Land || !_many || CanCross(_world.CellOf(i), goal, [i]))];
            if (home.Length == 0) continue;
            foreach (int i in home) (_role[i], _sentAt[i], _way[i], _gathers[i]) = (Post.Army, _world.Tick, -1, false);
            Give(OrderKind.Move, goal, home, cautious: true);
        }

        int Left(int i) => _world.Team[i] == _side || View.CanSee(i) ? (int)(_world.TypeOf(i).Cost * (long)_world.Health[i] / (_world.TypeOf(i).Health * 100)) : _world.TypeOf(i).Cost;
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

    // ---- Power ----

    /// <summary>Whether a power plant has to be built now, whatever else is going on.</summary>
    private bool NeedsPower => Has(Thought.Lights) && Me.LowPower && Queued(_plant) == 0 && !HasNoPlace(_plant) && _match.WhyNot(_player, _plant) == Lack.None;

    // ---- Not one by one ----

    private int _beatenAt = -1, _beatenBy;          // when it last broke off, and the strength that it needs before it goes again

    /// <summary>Whether those who are ready are a group that can do something by itself, and more than went the last time in vain.</summary>
    /// <param name="ready">Their strength.</param>
    private bool IsGroup(int ready, int needed)
    {
        if (Has(Thought.Groups) && ready < Math.Min(Dial[1], needed)) return false;
        return !Has(Thought.Learns) || _beatenAt < 0 || _world.Tick - _beatenAt > Dial[2] * Second || ready >= _beatenBy;
    }
}
