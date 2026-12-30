namespace TidebreakWars.Rules;

// What defences can do besides shooting at one target: lightning that jumps, a beam that splits, a flame, a dome that
// swallows shells, a neighbour that makes stronger, an aura, and a tunnel. All of it hangs on traits and columns of the
// tables, so any unit can have it. docs/rules.md has the list.
public sealed partial class World
{
    // Which of these there are at all: most matches ask no further.
    private bool _hasDomes, _hasAuras, _hasTakers, _hasTunnels, _hasMirrors;

    private readonly int[] _store;                  // of a dome: what it can still swallow, in 1/100 of a hit point
    private readonly bool[] _empty;                // it was empty and does nothing until it is full again
    private readonly int[] _heat, _heatOn;          // percent that a beam has gained, and the id of the unit on which it rests
    private readonly int[] _bondDamage, _bondRange; // percent that its neighbours add
    private readonly bool[] _fed;                   // a neighbour gives it power

    private void Meet(UnitType type)
    {
        _hasDomes |= type.Dome > 0;
        _hasAuras |= type.Aura != null || type.Cheer != null;
        _hasScreens |= type.Screen > 0;
        _hasTakers |= Types.Bonds.Any(b => b.Taker == type.Index);
        _hasTunnels |= type.Tunnel;
        _hasMirrors |= type.Guns.Any(g => g.Heats > 0);
        MeetVehicle(type);
        MeetVessel(type);
        _hasLanders |= type.Grounded >= 0;
        _hasBroods |= type.Brood >= 0;
        _hasLifters |= type.Lifts > 0;
        _hasTransports |= type.Seats > 0;
    }

    /// <summary>It stands there with power and nothing has stopped it.</summary>
    private bool IsAtWork(int i) => !IsStopped(i) && !NoPower[i] && !IsCaught(i);

    private void RunDefences()
    {
        if (_hasDomes) FillDomes();
        if (_hasScreens) RaiseScreens();
        if (_hasVessels || Breakups.Count > 0) RunVessels();
        if (Tick % WorkEvery != 0) return;
        if (_hasVehicles || Map.HasRoads) RunVehicles();
        if (_hasTakers) FindBonds();
        if (_hasAuras) RunAuras();
        if (_hasTunnels) RunTunnels();
        if (_hasMirrors) CoolDown();
    }

    // ---- Lightning that jumps, and a beam that splits ----

    private readonly List<int> _struck = [];

    /// <summary>A shot goes on from its target to others beside it. Lightning jumps from one to the next, a beam splits at the first.</summary>
    private void Spread(Shot shot, Weapon gun, int target)
    {
        _struck.Clear();
        _struck.Add(target);
        int from = target, share = 100;
        for (int n = 0; n < gun.Arcs; n++)
        {
            int next = NearestVictim(shot.Team, gun, from);
            if (next < 0) return;
            _struck.Add(next);
            share = gun.Jumps || n == 0 ? share * gun.Keeps / 100 : share;
            _hits.Add((shot.Shooter, next, Taken(next, Types.Harm(gun, Body(next)) * shot.Power / 100 * share / 100, gun)));
            if (gun.Puts != null) Afflict(next, gun.Puts, OwnerOf(shot.Shooter));
            if (KeepEvents) Events.Add(new Event(EventKind.Arced, from, next, gun.Index, 0));
            if (gun.Jumps) from = next;
        }
    }

    private int NearestVictim(byte team, Weapon gun, int from, int over = 0)
    {
        int best = -1, bx = X[from] / BucketSize, by = Y[from] / BucketSize;
        long nearest = over > 0 ? (long)over * over : (long)gun.Over * gun.Over;
        for (int cy = Math.Max(0, by - 1); cy <= Math.Min(BucketsY - 1, by + 1); cy++)
            for (int cx = Math.Max(0, bx - 1); cx <= Math.Min(BucketsX - 1, bx + 1); cx++)
                for (int other = _bucketHead[cy * BucketsX + cx]; other >= 0; other = _bucketNext[other])
                {
                    if (Team[other] == team || !Alive[other] || IsUnder(other) || !CanBeHitBy(other, gun) || DistanceBetween(from, other) is var square && square >= nearest || Types.Harm(gun, Body(other)) == 0 || _struck.Contains(other)) continue;
                    (nearest, best) = (square, other);
                }
        return best;
    }

    // ---- The shield that covers who walks behind ----

    private bool _hasScreens;
    private readonly List<int> _screens = [];
    private readonly int[] _watch;                  // of who carries a shield: the id of the enemy towards whom he turns it, plus 1, or 0

    private void RaiseScreens()
    {
        _screens.Clear();
        for (int i = 0; i < Count; i++)
        {
            if (!Alive[i] || TypeOf(i).Screen == 0 || _stunned[i] || IsSwimming(i) || _landsAt[i] != 0) continue;
            _screens.Add(i);
            if ((Tick + _beat[i]) % WorkEvery != 0) continue;
            // He turns the shield to the nearest enemy who can shoot.
            int nearest = -1;
            long least = 110_000L * 110_000;
            for (int other = 0; other < Count; other++)
                if (Alive[other] && Team[other] != Team[i] && TypeOf(other).Damage > 0 && DistanceBetween(i, other) is var far && far < least && Shows(i, other)) (least, nearest) = (far, other);
            _watch[i] = nearest < 0 ? 0 : IdOf(nearest) + 1;
        }
    }

    /// <summary>What is left of a direct shot when a friend holds his shield before the target: he stands before it, and the shot comes from his front.</summary>
    private int Screened(int target, Shot shot, Weapon gun, int harm)
    {
        if (_screens.Count == 0 || !gun.IsDirect || Kind[target] == Mover.Fixed) return harm;
        foreach (int i in _screens)
        {
            if (Team[i] != Team[target] || !Alive[i]) continue;
            long fx = shot.FromX - X[i], fy = shot.FromY - Y[i], front = fx * FaceX[i] + fy * FaceY[i];
            // Within about 50 degrees to each side of where he looks.
            if (front <= 0 || front / 1000 * (front / 1000) < (fx * fx + fy * fy) * 41 / 100) continue;
            if (i != target)
            {
                long tx = X[target] - X[i], ty = Y[target] - Y[i];
                if (tx * tx + ty * ty > Square(TypeOf(i).Screen) || tx * FaceX[i] + ty * FaceY[i] > 1_500_000) continue; // too far away, or before him
            }
            return harm * (100 - TypeOf(i).Screens) / 100;
        }
        return harm;
    }

    // ---- Who lies still ----

    private readonly int[] _movedAt;                // for who hides when he lies still: the tick in which he last moved
    private const int LiesDown = 2 * Tide.TicksPerSecond;
    private const int Settles = 4 * Tide.TicksPerSecond; // who looks like a tree needs longer, so it is no tree between two shots

    /// <summary>It lies still, and is only seen from near.</summary>
    public bool IsLying(int i) => StillOf(i) > 0 && Tick - Math.Max(_movedAt[i], Born[i]) >= (TypeOf(i).Poses ? Settles : LiesDown);

    // ---- Flames ----

    /// <summary>A flame, or a stream of cold, goes as far as it reaches and touches every enemy on its way.</summary>
    private void Sear(Shot shot, Weapon gun)
    {
        long dx = shot.ToX - shot.FromX, dy = shot.ToY - shot.FromY;
        int far = Math.Max(1, Numbers.Sqrt(dx * dx + dy * dy)), long_ = SlotOf(shot.Shooter) is >= 0 and var shooter ? Math.Max(far, BaseReach(shooter, gun)) : far, wide = gun.Blast / 2;
        for (int i = 0; i < Count; i++)
        {
            if (Team[i] == shot.Team || !Alive[i]) continue;
            long px = X[i] - shot.FromX, py = Y[i] - shot.FromY;
            if (Math.Abs(px) > long_ + 20_000 || Math.Abs(py) > long_ + 20_000) continue;
            int harm = Types.Harm(gun, Body(i));
            if (harm == 0 || IsUnder(i)) continue;
            // The place of the flame that is nearest to it.
            long along = Math.Clamp((px * dx + py * dy) / far, 0, long_);
            if (FarFrom(i, (int)(shot.FromX + dx * along / far), (int)(shot.FromY + dy * along / far), wide) >= wide) continue;
            if (!CanBeHitBy(i, gun)) continue;
            _hits.Add((shot.Shooter, i, Taken(i, harm * shot.Power / 100, gun)));
            if (gun.Puts != null) Afflict(i, gun.Puts, OwnerOf(shot.Shooter));
        }
    }

    // ---- The beam that gets hotter ----

    /// <summary>How much stronger the next shot is because the last ones hit the same target, in percent.</summary>
    private int Heat(int i, Weapon gun, int enemy)
    {
        if (gun.Heats == 0) return 0;
        int id = enemy < 0 ? 0 : IdOf(enemy) + 1;
        _heat[i] = id > 0 && id == _heatOn[i] ? Math.Min(gun.Hottest, _heat[i] + gun.Heats) : 0;
        _heatOn[i] = id;
        return _heat[i];
    }

    /// <summary>A beam that rests on nobody is cold again.</summary>
    private void CoolDown()
    {
        for (int i = 0; i < Count; i++) if (_heatOn[i] > 0 && (Aim[i] < 0 || !IsAtWork(i))) (_heat[i], _heatOn[i]) = (0, 0);
    }

    /// <summary>What its beam has gained, in percent.</summary>
    public int HeatOf(int i) => _heat[i];

    // ---- The dome ----

    /// <summary>What a dome can still swallow, from 0 to 1000. While it charges from nothing this grows, but it swallows nothing.</summary>
    public int StoreOf(int i) => TypeOf(i).Dome == 0 ? 0 : (int)(_store[i] * 1000L / (TypeOf(i).Store * 100L));
    /// <summary>Whether a dome stands now.</summary>
    public bool HasDome(int i) => TypeOf(i).Dome > 0 && !_empty[i] && Alive[i] && IsAtWork(i);

    /// <summary>For tests and pictures: a dome that stands at once.</summary>
    public void Charge(int i) => (_store[i], _empty[i]) = (TypeOf(i).Store * 100, false);

    private readonly List<int> _domes = [];

    private void FillDomes()
    {
        _domes.Clear();
        for (int i = 0; i < Count; i++)
        {
            if (!Alive[i] || TypeOf(i).Dome == 0) continue;
            if (!IsAtWork(i)) continue;
            int full = TypeOf(i).Store * 100;
            _store[i] = Math.Min(full, _store[i] + TypeOf(i).Refill * 100 / Tide.TicksPerSecond);
            if (_store[i] == full) _empty[i] = false;
            if (!_empty[i]) _domes.Add(i);
        }
    }

    /// <summary>A dome of the other side swallows a shot that comes from outside.</summary>
    private bool IsSwallowed(Shot shot, Weapon gun)
    {
        (int x, int y) = shot.At(Tick);
        foreach (int i in _domes)
        {
            if (Team[i] == shot.Team || _empty[i] || !Alive[i]) continue;
            long dx = X[i] - x, dy = Y[i] - y, reach = TypeOf(i).Dome, fx = X[i] - shot.FromX, fy = Y[i] - shot.FromY;
            if (dx * dx + dy * dy > reach * reach || fx * fx + fy * fy <= reach * reach) continue;
            _store[i] -= gun.Damage * shot.Power;
            if (_store[i] <= 0) { (_store[i], _empty[i]) = (0, true); Note(EventKind.DomeDown, i, -1); }
            if (KeepEvents) Events.Add(new Event(EventKind.Swallowed, i, gun.Index, x, y));
            return true;
        }
        return false;
    }

    // ---- Neighbours ----

    /// <summary>What a building gains by its neighbours, in percent of a shot and of the range.</summary>
    public (int Damage, int Range, bool Power) BondOf(int i) => (_bondDamage[i], _bondRange[i], _fed[i]);

    private void FindBonds()
    {
        for (int i = 0; i < Count; i++)
        {
            if (!Alive[i]) continue;
            foreach (Bond bond in Types.Bonds)
            {
                if (bond.Taker != Type[i]) continue;
                int near = 0;
                for (int other = 0; other < Count && near < bond.Most; other++)
                    if (Type[other] == bond.Giver && other != i && Alive[other] && Team[other] == Team[i] && !IsStopped(other) && !NoPower[other] && !IsSwimming(other) && DistanceBetween(i, other) <= (long)bond.Reach * bond.Reach) near++;
                (_bondDamage[i], _bondRange[i], _fed[i]) = (near * bond.Damage, near * bond.Range, near > 0 && bond.Power);
                if (near > 0) break; // the first of its bonds that has somebody
            }
        }
    }

    /// <summary>A neighbour gives it power, so it does not go dark.</summary>
    internal bool IsFed(int i) => _fed[i];

    private int Reaching(int i, int range) => Lifted(i, (_bondRange[i] == 0 ? range : range * (100 + _bondRange[i]) / 100) * (_within[i] == 0 ? 100 : WindowRange) / 100);

    // ---- What works on everybody near ----

    private void RunAuras()
    {
        for (int i = 0; i < Count; i++)
        {
            if (!Alive[i] || (TypeOf(i).Aura ?? TypeOf(i).Cheer) is not { } what || !IsAtWork(i) || TypeOf(i).Grounded >= 0 && !IsGrounded(i) || IsSwimming(i) || IsCopy(i) || TypeOf(i).Joins > 0 && _ring[i] == 0) continue; // a single wagon is no fort
            bool cheers = TypeOf(i).Cheer != null;
            int reach = cheers ? TypeOf(i).CheerReach : TypeOf(i).AuraReach, over = reach / BucketSize + 1, bx = X[i] / BucketSize, by = Y[i] / BucketSize;
            for (int cy = Math.Max(0, by - over); cy <= Math.Min(BucketsY - 1, by + over); cy++)
                for (int cx = Math.Max(0, bx - over); cx <= Math.Min(BucketsX - 1, bx + over); cx++)
                    for (int other = _bucketHead[cy * BucketsX + cx]; other >= 0; other = _bucketNext[other])
                        if (Team[other] == Team[i] == cheers && other != i && DistanceBetween(i, other) < (long)reach * reach && !IsUnder(other)) Afflict(other, what, Player[i]);
        }
    }

    // ---- The one that pays back, and the one that ducks ----

    /// <summary>A part of a hit goes back to whoever is near enough.</summary>
    private void PayBack(int victim, int from, int harm)
    {
        UnitType type = TypeOf(victim);
        if (DistanceTo(victim, X[from], Y[from]) > type.ReturnsWithin || !IsAtWork(victim)) return;
        int back = (int)Math.Min(harm, 100L * type.Health) * type.Returns / 100;
        Harm(from, back, Player[victim]);
        if (KeepEvents) Events.Add(new Event(EventKind.PaidBack, victim, from, X[from], Y[from]));
    }

    /// <summary>For a gun that lies under the ground between its shots: whether it is down now.</summary>
    public bool IsDown(int i) => TypeOf(i).Buried > 0 && Aim[i] < 0 && _reload[i] <= Math.Max(0, TypeOf(i).Reload - 3 * Tide.TicksPerSecond);

    // ---- Tunnels ----

    private const int Mouth = 6000;                 // mm: so near to its walls a soldier goes in

    /// <summary>The other end of a tunnel: the next one that its player has, or -1.</summary>
    public int OtherEnd(int tunnel)
    {
        for (int n = 1; n < Count; n++)
            if ((tunnel + n) % Count is var other && Alive[other] && Player[other] == Player[tunnel] && TypeOf(other).Tunnel && !IsStopped(other)) return other;
        return -1;
    }

    /// <summary>Soldiers who were sent to a mouth walk in there and come out at the other end.</summary>
    private void RunTunnels()
    {
        for (int i = 0; i < Count; i++)
        {
            if (!Alive[i] || Kind[i] != Mover.Foot || Order[i] != OrderKind.Move || _goal[i] < 0 || _landsAt[i] != 0 || IsSwimming(i) || IsStunned(i)) continue;
            int bx = X[i] / BucketSize, by = Y[i] / BucketSize, mouth = -1;
            for (int cy = Math.Max(0, by - 1); cy <= Math.Min(BucketsY - 1, by + 1) && mouth < 0; cy++)
                for (int cx = Math.Max(0, bx - 1); cx <= Math.Min(BucketsX - 1, bx + 1) && mouth < 0; cx++)
                    for (int other = _bucketHead[cy * BucketsX + cx]; other >= 0 && mouth < 0; other = _bucketNext[other])
                        if (TypeOf(other).Tunnel && Alive[other] && Team[other] == Team[i] && !IsStopped(other) && DistanceTo(other, X[i], Y[i]) <= Mouth && DistanceTo(other, Map.CentreX(_goal[i]), Map.CentreY(_goal[i])) <= Mouth) mouth = other;
            if (mouth < 0 || OtherEnd(mouth) is not (>= 0 and var end)) continue;
            int cell = WayOut(i, end);
            if (cell < 0) continue; // no room there now
            (X[i], Y[i]) = (_checkX[i], _checkY[i]) = (Map.CentreX(cell), Map.CentreY(cell));
            Reserve(i, cell, 60);
            Note(EventKind.CameThrough, i, end);
            Arrive(i);
        }
    }

    /// <summary>A free place beside a tunnel on the same ground as itself, at its front if there is one, or -1. It never lets anybody out at the foot of a cliff.</summary>
    private int WayOut(int soldier, int end)
    {
        int far = TypeOf(end).Reach + 3000, ground = Map.Region(Mover.Foot, CellOf(end)), fx = FaceX[end], fy = FaceY[end];
        for (int side = 0; side < 4; side++, (fx, fy) = (-fy, fx))
        {
            int front = Map.CellAt(X[end] + fx * far / 1000, Y[end] + fy * far / 1000);
            if (FreePlace(soldier, Player[soldier], Mover.Foot, front, ground, 5) is >= 0 and var cell) return cell;
        }
        return -1;
    }
}
