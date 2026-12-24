namespace TidebreakWars.Rules;

// Weapons, damage, repairs and what the water does to units.
public sealed partial class World
{
    private const int LookEvery = 8; // ticks between looks for a better target

    private readonly List<(int From, int Enemy)> _hits = [];
    public readonly int[] LostInBattle = new int[2];
    public readonly int[] LostToWater = new int[2];

    private bool InRange(int i, int enemy)
    {
        long range = MoverData.Range[(int)Kind[i]];
        return DistanceBetween(i, enemy) <= range * range;
    }

    /// <summary>A unit on attack-move, or with its attack target in range, stands still while it shoots.</summary>
    private bool StopsToFight(int i) => Aim[i] >= 0 && !IsCaught(i) &&
        (Order[i] == OrderKind.AttackMove || Order[i] == OrderKind.Attack && Aim[i] == _target[i]);

    private void Fight(int i)
    {
        if (_reload[i] > 0) _reload[i]--;
        if (Order[i] == OrderKind.Attack && (_target[i] < 0 || !Alive[_target[i]])) { _target[i] = -1; Halt(i); }
        if (Order[i] == OrderKind.Attack && !IsMoving(i) && !_queued[i] && !InRange(i, _target[i]) && (Tick + i) % 20 == 0) Follow(i);
        if (Aim[i] >= 0 && (!Alive[Aim[i]] || !InRange(i, Aim[i]))) Aim[i] = -1;
        if ((Tick + i) % LookEvery == 0) Aim[i] = ChooseTarget(i);
        // Swamped tanks cannot fire. Beached ships can.
        if (Aim[i] < 0 || _reload[i] > 0 || Kind[i] == Mover.Tank && IsCaught(i)) return;
        Fire(i, Aim[i]);
    }

    /// <summary>The target formula from the object reference: damage, a possible kill and staying on target, over distance.</summary>
    private int ChooseTarget(int i)
    {
        if (Order[i] == OrderKind.Attack && _target[i] >= 0 && InRange(i, _target[i])) return _target[i];
        int kind = (int)Kind[i], best = -1;
        long bestScore = 0, range = MoverData.Range[kind];
        for (int enemy = 0; enemy < Count; enemy++)
        {
            if (!Alive[enemy] || Team[enemy] == Team[i]) continue;
            long square = DistanceBetween(i, enemy);
            if (square > range * range) continue;
            int damage = MoverData.Damage[kind] * MoverData.Against[kind][(int)Kind[enemy]];
            long score = MoverData.Against[kind][(int)Kind[enemy]] * (damage >= Health[enemy] ? 3 : 2) * (enemy == Aim[i] ? 5 : 4);
            score = score * 1_000_000 / (1000 + 1000 * Numbers.Sqrt(square) / range);
            if (score > bestScore) { bestScore = score; best = enemy; }
        }
        return best;
    }

    private void Fire(int i, int enemy)
    {
        int kind = (int)Kind[i];
        _reload[i] = MoverData.Reload[kind];
        bool hit = !_moved[enemy] || _random.Next(100) < MoverData.HitChance[kind];
        Note(hit ? EventKind.Shot : EventKind.Miss, i, enemy);
        if (hit) _hits.Add((i, enemy));
    }

    /// <summary>All hits of a tick land together, so nobody wins by being first in the list.</summary>
    private void Resolve()
    {
        foreach ((int from, int enemy) in _hits) Hit(from, enemy);
        _hits.Clear();
    }

    private void Hit(int i, int enemy)
    {
        if (!Alive[enemy]) return;
        int kind = (int)Kind[i];
        Health[enemy] -= MoverData.Damage[kind] * MoverData.Against[kind][(int)Kind[enemy]];
        _lastHit[enemy] = Tick;
        if (Health[enemy] <= 0) { LostInBattle[Team[enemy]]++; Destroy(enemy, EventKind.Destroyed); return; }
        // An idle unit under fire from out of its range goes for the attacker, if the tide lets it come back.
        if (Order[enemy] != OrderKind.None || Aim[enemy] >= 0 || DistanceBetween(i, enemy) > 95_000L * 95_000) return;
        int place = FiringPlace(enemy, i);
        if (place < 0 || !Near(enemy, place, 40_000) || IsTrap(Team[enemy], Kind[enemy], place, Tick + 100)) return;
        Order[enemy] = OrderKind.AttackMove;
        _goal[enemy] = place;
        _cautious[enemy] = true;
        Request(enemy);
    }

    private void Destroy(int i, EventKind how)
    {
        Alive[i] = false;
        Aim[i] = -1;
        Release(i);
        Halt(i);
        Note(how, i, -1);
    }

    /// <summary>Water damage for swamped tanks and repairs at home.</summary>
    private void Weather()
    {
        for (int i = 0; i < Count; i++)
        {
            if (!Alive[i]) continue;
            int full = MoverData.Health[(int)Kind[i]] * 100;
            if (Kind[i] == Mover.Tank && IsCaught(i))
            {
                Health[i] -= full * 3 / 100 / Tide.TicksPerSecond; // 3% a second
                if (Health[i] <= 0) { LostToWater[Team[i]]++; Destroy(i, EventKind.Drowned); }
            }
            else if (Health[i] < full && Tick - _lastHit[i] > 5 * Tide.TicksPerSecond && Map.InBase(Team[i], CellOf(i)))
                Health[i] = Math.Min(full, Health[i] + full * 2 / 100 / Tide.TicksPerSecond); // 2% a second
        }
    }
}
