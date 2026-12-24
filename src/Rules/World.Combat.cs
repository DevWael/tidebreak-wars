namespace TidebreakWars.Rules;

// Weapons, damage, repairs and what the water does to units.
public sealed partial class World
{
    private const int FieldRepairAfter = 10 * Tide.TicksPerSecond; // of peace
    private const int LookEvery = 8; // ticks between looks for a better target

    private readonly List<(int From, int Enemy)> _hits = [];
    public readonly int[] LostInBattle = new int[2];
    public readonly int[] LostToWater = new int[2];

    public int RangeOf(int i) => Locked[i] && Tick >= _busyUntil[i] ? RangeOf(Player[i], Type[i]) * 7 / 5 : RangeOf(Player[i], Type[i]);

    /// <summary>The range of a type that a player has, with what his country adds.</summary>
    public int RangeOf(int player, int type) => _edge[player].Range[type];

    /// <summary>Whether a unit may aim at another: its side must see it now.</summary>
    private bool Shows(int i, int other) => Views.Count == 0 ? Alive[other] : Views[Team[i]].CanSee(other);

    /// <summary>Whether a unit can go after another: its side has met it and has not seen it fall. It may not know yet that the other is lost.</summary>
    private bool Knows(int i, int other) => Shows(i, other) || Views.Count > 0 && Team[other] != Team[i] && Views[Team[i]].HasMet(other) && !Views[Team[i]].SawFall(other);

    /// <summary>The cell where another unit is, or where it was when its side last saw it.</summary>
    private int KnownPlace(int i, int other)
    {
        if (Shows(i, other) || Views.Count == 0) return CellOf(other);
        (int x, int y, _, _) = Views[Team[i]].LastSeen(other);
        return Map.CellAt(x, y);
    }

    private bool InRange(int i, int enemy)
    {
        long range = RangeOf(i);
        return DistanceBetween(i, enemy) <= range * range;
    }

    /// <summary>A unit on attack-move, or with its attack target in range, stands still while it shoots.</summary>
    private bool StopsToFight(int i) => Aim[i] >= 0 && !IsCaught(i) &&
        (Order[i] == OrderKind.AttackMove && _step[i] < 0 || Order[i] == OrderKind.Attack && Aim[i] == _target[i]);

    private void Fight(int i)
    {
        if (_reload[i] > 0) _reload[i]--;
        // The last order could not be finished. Behind a lock that the player ordered the plan has to wait.
        if (Order[i] == OrderKind.None && _plan[i].Count > 0 && (!Locked[i] || _ownLock[i])) NextWaypoint(i);
        if (Order[i] == OrderKind.Attack && (_target[i] < 0 || !Knows(i, _target[i]))) { _target[i] = -1; Halt(i); NextWaypoint(i); }
        if (Order[i] == OrderKind.ForceFire) { ShootPlace(i); return; }
        // Pursue the target, also when it has left the place this unit is driving to.
        if (Order[i] == OrderKind.Attack && (Tick + i) % 20 == 0 && !_queued[i] && !(Shows(i, _target[i]) && InRange(i, _target[i])))
        {
            int there = KnownPlace(i, _target[i]);
            if (!IsMoving(i) || _goal[i] >= 0 && Beyond(_goal[i], Map.CentreX(there), Map.CentreY(there), RangeOf(i))) Follow(i);
        }
        if (Aim[i] >= 0 && (!Shows(i, Aim[i]) || !InRange(i, Aim[i]))) Aim[i] = -1;
        if ((Tick + i) % LookEvery == 0) Aim[i] = Stances[i] == Stance.HoldFire && Order[i] is not (OrderKind.Attack or OrderKind.AttackMove) ? -1 : ChooseTarget(i);
        // Swamped tanks cannot fire. Beached ships can.
        if (Aim[i] < 0 || _reload[i] > 0 || Kind[i] == Mover.Land && IsCaught(i)) return;
        // Never waste a shot on something that falls to a friend's shell this very moment.
        if (_landing[Aim[i]] >= Health[Aim[i]] && !(Order[i] == OrderKind.Attack && Aim[i] == _target[i])) Aim[i] = ChooseTarget(i);
        if (Aim[i] >= 0 && _landing[Aim[i]] < Health[Aim[i]]) Fire(i, Aim[i]);
    }

    /// <summary>
    /// The enemy worth most to shoot at now: what each second of fire destroys, raised for the kind this unit
    /// prefers, for enemies that can hurt it or are shooting at friends, and for the one it already aims at.
    /// </summary>
    private int ChooseTarget(int i)
    {
        int best = -1, reachable = 0;
        int[] prefers = TypeOf(i).Prefers;
        long bestScore = 0, range = RangeOf(i);
        for (int enemy = 0; enemy < Count; enemy++)
        {
            if (Team[enemy] == Team[i] || !Shows(i, enemy)) continue;
            long square = DistanceBetween(i, enemy);
            if (square > range * range || Blow(i, enemy) == 0) continue;
            reachable++;
            long theirs = RangeOf(enemy);
            int threat = 100 + (square <= theirs * theirs ? 50 : 0) + (Aim[enemy] >= 0 && DistanceBetween(i, Aim[enemy]) < 30_000L * 30_000 ? 50 : 0);
            long score = Prize(i, enemy) * prefers[(int)TypeOf(enemy).Armour] * threat * (enemy == Aim[i] ? 5 : 4);
            // Already lost to shots on their way.
            if (_landing[enemy] >= Health[enemy] || _pending[enemy] - (enemy == Aim[i] ? Blow(i, enemy) : 0) >= Health[enemy]) score = score * 3 / 10;
            score = score * 1000 / (1000 + 1000 * Numbers.Sqrt(square) / range);
            if (score > bestScore) { bestScore = score; best = enemy; }
        }
        _inReach[i] = reachable;
        return Order[i] == OrderKind.Attack && _target[i] >= 0 && Shows(i, _target[i]) && InRange(i, _target[i]) ? _target[i] : best;
    }

    private void Fire(int i, int enemy)
    {
        _reload[i] = TypeOf(i).Reload;
        bool hit = !_moved[enemy] || _random.Next(100) < HitChance(i, enemy);
        Note(hit ? EventKind.Shot : EventKind.Miss, i, enemy);
        if (hit) { _hits.Add((i, enemy)); _landing[enemy] += Blow(i, enemy); } else ShowsHimself(i, enemy);
    }

    /// <summary>Nobody can shoot at a side without showing it where he stands.</summary>
    private void ShowsHimself(int i, int enemy) { if (Views.Count > 0 && Team[enemy] != Team[i]) Views[Team[enemy]].ShotBy(i); }

    /// <summary>All hits of a tick land together, so nobody wins by being first in the list.</summary>
    private void Resolve()
    {
        foreach ((int from, int enemy) in _hits) Hit(from, enemy);
        _hits.Clear();
        Array.Clear(_landing, 0, Count);
    }

    private void Hit(int i, int enemy)
    {
        if (!Alive[enemy]) return;
        ShowsHimself(i, enemy);
        // Sea legs are where a building breaks: a third more damage.
        Health[enemy] -= Legs[enemy] ? Blow(i, enemy) * 4 / 3 : Blow(i, enemy);
        _lastHit[enemy] = Tick;
        _attacker[enemy] = i;
        Nerve[enemy] = Math.Max(100, Nerve[enemy] - TypeOf(i).Damage * 60 / TypeOf(enemy).Health);
        if (Health[enemy] <= 0) { if (Kind[enemy] != Mover.Fixed) LostInBattle[Team[enemy]]++; Shake(enemy); Destroy(enemy, EventKind.Destroyed); return; }
    }

    /// <summary>Force attack: shells land on a place and hurt anyone there, friends too.</summary>
    private void ShootPlace(int i)
    {
        int cell = _fireAt[i];
        bool stands = cell >= 0 && _firing[i] == 0 && !IsMoving(i) && _goal[i] < 0 && _later[i] < 0 && !_queued[i] && !Near(i, cell, RangeOf(i));
        // The sea lies on every place from which it could shoot. When it leaves one, the unit goes there.
        if (stands && (Tick + i) % 20 == 0 && FiringPlace(i, cell) is >= 0 and var place) { _goal[i] = place; Request(i); return; }
        // With more to do it goes on after a while, or at once when it can never get there.
        if (_plan[i].Count > 0 && (_firing[i] > 0 ? Tick - _firing[i] >= RouteForecast.ForceFireTicks : cell < 0 || stands && (Tick + i) % 20 == 0 && FiringPlace(i, cell, ever: true) < 0))
        {
            Halt(i);
            NextWaypoint(i);
            return;
        }
        if (cell < 0 || !Near(i, cell, RangeOf(i))) return;
        if (IsMoving(i)) { _path[i].Clear(); _next[i] = 0; _goal[i] = -1; }
        Aim[i] = -1;
        FaceTowards(i, Map.CentreX(cell) - X[i], Map.CentreY(cell) - Y[i]);
        if (_reload[i] > 0 || Kind[i] == Mover.Land && IsCaught(i)) return;
        _reload[i] = TypeOf(i).Reload;
        if (_firing[i] == 0) _firing[i] = Tick;
        if (KeepEvents) Events.Add(new Event(EventKind.GroundShot, i, -1, Map.CentreX(cell), Map.CentreY(cell)));
        for (int other = 0; other < Count; other++) if (Alive[other] && other != i && (Kind[other] == Mover.Fixed ? AtWalls(other, cell, 5000) : Near(other, cell, 5000))) _hits.Add((i, other));
    }

    /// <summary>Whether a place is on a building or this near to its walls.</summary>
    private bool AtWalls(int building, int cell, long distance)
    {
        UnitType type = TypeOf(building);
        long dx = Math.Max(0, Math.Abs(X[building] - Map.CentreX(cell)) - type.Wide * Map.CellSize / 2), dy = Math.Max(0, Math.Abs(Y[building] - Map.CentreY(cell)) - type.Deep * Map.CellSize / 2);
        return dx * dx + dy * dy < distance * distance;
    }

    private void Destroy(int i, EventKind how)
    {
        Alive[i] = false;
        Aim[i] = -1;
        if (Kind[i] == Mover.Fixed) Map.Block(TypeOf(i), CellOf(i), false);
        else if (Settings.Bases && how != EventKind.Sold) Lost.Add((Type[i], X[i], Y[i]));
        Release(i);
        Halt(i);
        _plan[i].Clear();
        _free.Enqueue((i, Tick + SlotFree));
        Note(how, i, -1);
    }

    /// <summary>Whether the sea stops a building at a tick: more than wading depth around it, and no sea legs.</summary>
    public bool IsFlooded(int building, int tick) => !Legs[building] && !TypeOf(building).OnWater && Map.IsClosed(Mover.Land, CellOf(building), tick);

    /// <summary>Repairs a unit by a share of its full health, in 1/10000.</summary>
    internal void Mend(int i, int share) => Health[i] = (int)Math.Min(TypeOf(i).Health * 100L, Health[i] + TypeOf(i).Health * (long)share / 100);

    /// <summary>Ticks since the last hit.</summary>
    internal int Quiet(int i) => Tick - _lastHit[i];

    /// <summary>Water damage for swamped tanks and repairs at home.</summary>
    private void Weather()
    {
        for (int i = 0; i < Count; i++)
        {
            if (!Alive[i]) continue;
            int full = TypeOf(i).Health * 100;
            // Some countries repair their vehicles in the field.
            if (Tick % Tide.TicksPerSecond == 0 && Health[i] < full && _edge[Player[i]].Mends[Type[i]] is > 0 and var share && Quiet(i) > FieldRepairAfter && !IsCaught(i)) Mend(i, share);
            if (Kind[i] == Mover.Fixed)
            {
                bool wet = IsFlooded(i, Tick);
                if (wet != Offline[i]) Note((Offline[i] = wet) ? EventKind.Offline : EventKind.Online, i, Player[i]);
            }
            else if (Kind[i] == Mover.Land && IsCaught(i))
            {
                Health[i] -= full * (Map.IsIce(CellOf(i)) ? 12 : 3) / 100 / Tide.TicksPerSecond; // 3% a second, and who breaks through the ice sinks in eight seconds
                if (Health[i] <= 0) { LostToWater[Team[i]]++; Destroy(i, EventKind.Drowned); }
            }
            else if (Health[i] < full && Kind[i] != Mover.Fixed && !Settings.Bases && Tick - _lastHit[i] > 5 * Tide.TicksPerSecond && Map.InBase(Team[i], CellOf(i)))
                Health[i] = Math.Min(full, Health[i] + full * 2 / 100 / Tide.TicksPerSecond); // 2% a second
        }
    }
}
