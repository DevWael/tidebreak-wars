namespace TidebreakWars.Rules;

/// <summary>Somebody whom a magnet holds: the ids of the two, and the number of the condition in which it keeps him.</summary>
public readonly record struct Hold(int Unit, int By, int What);

/// <summary>Ground that burns after a shot.</summary>
/// <param name="Shooter">The id of who did it.</param>
public readonly record struct Ember(int X, int Y, int Until, byte Team, int Shooter, int Gun);

// What the vehicles of the big arsenal can do besides driving and shooting: charge a shot, pull somebody, join their armour,
// throw light back, freeze a road, burn the ground, repair others and put up a gun. All of it hangs on traits and columns of the
// tables, so any unit can have it. docs/rules.md has the list.
public sealed partial class World
{
    /// <summary>So many neighbours at most join their armour to one wagon.</summary>
    public const int MostJoined = 3;
    /// <summary>How far to each side ice grows around who freezes the sea, in mm.</summary>
    public const int PavesWithin = 9000;
    /// <summary>How wide the ground burns, in mm to each side.</summary>
    public const int EmberReach = 3500;
    private const int HaulPace = 850;                       // mm a tick
    private const int Afloat = 125;                         // percent of the damage that a tank takes while it swims

    private bool _hasVehicles;                              // most matches ask no further
    private readonly int[] _ring;                           // how many neighbours have joined their armour to it
    private readonly int[] _charge, _chargeOn, _chargedAt;  // ticks of a shot that charges, the id at which it is aimed plus 1, or -1 for a place, and the last tick of it
    private readonly int[] _holdsUntil;                     // of a magnet: the tick until which it holds somebody
    private readonly bool[] _hauled;                        // it is on its way to a magnet
    public readonly List<Hold> Holdings = [];
    public readonly List<Ember> Embers = [];

    private bool _hasWalls;                                 // somebody can fire a wall of fire: World.Turns.cs

    private void MeetVehicle(UnitType type)
    {
        _hasWalls |= type.Ability.Effect == Effect.FireWall;
        _hasVehicles |= _hasWalls || HasTask(type) || type.Mirrors > 0 || type.Swims > 0 || type.IsGiant || type.Guns.Any(g => g.Pulls || g.Embers > 0);
    }

    private static bool HasTask(UnitType type) => type.Joins > 0 || type.Tends > 0 || type.Paves;

    private void RunVehicles()
    {
        for (int i = 0; i < Count; i++)
        {
            if (!Alive[i] || !HasTask(TypeOf(i)) || _landsAt[i] != 0) continue;
            if (TypeOf(i).Joins > 0) _ring[i] = Neighbours(i);
            if (TypeOf(i).Tends > 0 && !_stunned[i] && !IsCopy(i)) Tend(i);
            if (TypeOf(i).Paves && !_stunned[i] && !IsCopy(i)) Map.Pave(X[i] + FaceX[i] * 3, Y[i] + FaceY[i] * 3, PavesWithin, Tick);
        }
        if (Holdings.Count > 0) Holdings.RemoveAll(h => !StillHolds(h));
        if (Embers.Count > 0) Burn();
        if (Map.HasRoads) RunRoads();
    }

    // ---- Armour that joins ----

    /// <summary>How many of its neighbours have joined their armour to it, from 0 to MostJoined.</summary>
    public int JoinedOf(int i) => _ring[i];

    private int Neighbours(int i)
    {
        if (_moved[i] || _stunned[i] || IsCopy(i)) return 0;
        long reach = Square(TypeOf(i).Joins);
        int near = 0, bx = X[i] / BucketSize, by = Y[i] / BucketSize;
        for (int cy = Math.Max(0, by - 1); cy <= Math.Min(BucketsY - 1, by + 1); cy++)
            for (int cx = Math.Max(0, bx - 1); cx <= Math.Min(BucketsX - 1, bx + 1); cx++)
                for (int other = _bucketHead[cy * BucketsX + cx]; other >= 0; other = _bucketNext[other])
                    if (other != i && Type[other] == Type[i] && Team[other] == Team[i] && !_moved[other] && !_stunned[other] && !IsCopy(other) && DistanceBetween(i, other) <= reach) near++;
        return Math.Min(MostJoined, near);
    }

    // ---- What its hull does with a hit ----

    /// <summary>It swims, and is slow and easy to hit.</summary>
    public bool IsAfloat(int i) => TypeOf(i).Swims > 0 && CellOf(i) is var cell && !Map.IsDeck(cell) && Map.Clock.Level(Tick) - Map.Ground[cell] > Map.WadeDepth && !Map.IsFrozen(cell, Tick);

    private int Hulled(int i, int harm, Weapon? gun)
    {
        UnitType type = TypeOf(i);
        if (type.Mirrors > 0 && gun is { IsLight: true }) harm = harm * (100 - type.Mirrors) / 100;
        if (type.Settles > 0 && IsSettled(i)) harm = harm * type.Settles / 100;
        if (_ring[i] > 0 && gun is { IsDirect: true }) harm = harm * (100 - _ring[i] * type.Joint) / 100;
        return IsAfloat(i) ? harm * Afloat / 100 : harm;
    }

    /// <summary>A mirror sends a beam or a bolt of light back to whoever shot, as strong as it would hurt him.</summary>
    private void ThrowBack(Shot shot, Weapon gun, int target)
    {
        if (SlotOf(shot.Shooter) is not (>= 0 and var from) || Team[from] == Team[target] || _stunned[target]) return;
        int harm = (int)((long)Types.Harm(gun, Body(from)) * shot.Power / 100 * TypeOf(target).Mirrors / 100);
        _hits.Add((IdOf(target), from, Taken(from, harm, gun)));
        if (KeepEvents) Events.Add(new Event(EventKind.ThrownBack, target, from, gun.Index, 0));
    }

    // ---- A shot that has to charge ----

    /// <summary>How far a shot has charged, from 0 to 1000, and at whom it is aimed: the slot, or -1 for nobody.</summary>
    public (int Part, int At) ChargeOf(int i)
    {
        if (_charge[i] == 0 || Tick - _chargedAt[i] > 2 || TypeOf(i).Guns.Max(g => g.Charge) is not (> 0 and var all)) return (0, -1);
        return (Math.Min(1000, _charge[i] * 1000 / all), _chargeOn[i] > 0 ? SlotOf(_chargeOn[i] - 1) : -1);
    }

    private bool KeepsAim(int i) => _charge[i] > 0 && Tick - _chargedAt[i] <= 2 && Aim[i] >= 0 && IdOf(Aim[i]) + 1 == _chargeOn[i]
        && Stances[i] != Stance.HoldFire && !(Order[i] == OrderKind.Attack && _target[i] != Aim[i]); // an order counts at once

    /// <summary>The cell at which it charges a shot, when it was told to shoot at a place, or -1.</summary>
    public int ChargesAt(int i) => _charge[i] > 0 && Tick - _chargedAt[i] <= 2 && Order[i] == OrderKind.ForceFire ? _fireAt[i] : -1;

    /// <summary>Whether a weapon can fire at somebody now. One that charges needs its last seconds for that, while it stands and aims.</summary>
    private bool IsLoaded(int i, Weapon gun, int enemy)
    {
        if (gun.Charge == 0) return _reload[i] <= 0;
        if (_reload[i] > gun.Charge || _moved[i] || !CanFire(i, gun)) return false;
        int on = enemy < 0 ? -1 : IdOf(enemy) + 1;
        if (_chargeOn[i] != on || Tick - _chargedAt[i] > 2)
        {
            (_charge[i], _chargeOn[i]) = (0, on);
            if (enemy >= 0) Note(EventKind.Charging, i, enemy);
        }
        // Whoever is aimed at sees by whom.
        if (enemy >= 0 && _charge[i] % WorkEvery == 0) ShowsHimself(i, enemy);
        _chargedAt[i] = Tick;
        if (++_charge[i] < gun.Charge || _reload[i] > 0) return false;
        _charge[i] = 0;
        return true;
    }

    // ---- A magnet ----

    /// <summary>The magnet that holds a unit, or -1.</summary>
    public int HolderOf(int i)
    {
        foreach (Hold hold in Holdings) if (hold.Unit == IdOf(i)) return SlotOf(hold.By);
        return -1;
    }

    /// <summary>Ticks for which a magnet still holds somebody.</summary>
    public int HoldLeft(int i) => Math.Max(0, _holdsUntil[i] - Tick);

    /// <summary>Whether a magnet gets hold of something: what drives or sails, is not too heavy and has had some rest from the last one.</summary>
    private bool CanPull(int i, Weapon gun)
    {
        if (Kind[i] is Mover.Foot or Mover.Air or Mover.Fixed || TypeOf(i).Single || _landsAt[i] != 0) return false;
        if (Sufferings.Count > 0) { int id = IdOf(i); foreach (Suffering one in Sufferings) if (one.Unit == id && one.What == gun.Puts!.Index && Tick < one.Again) return false; }
        return true;
    }

    /// <summary>Pulls a unit in a straight line as near as it can stand, on ground from which it can drive home again.</summary>
    private void Haul(int i, int by, Condition what)
    {
        Suffering held = Sufferings.First(s => s.Unit == IdOf(i) && s.What == what.Index);
        var hold = new Hold(held.Unit, by < 0 ? -1 : IdOf(by), held.What);
        if (by < 0) { EndHold(hold); return; }
        Holdings.Add(hold);
        _holdsUntil[by] = _busyUntil[by] = held.Until;
        Note(EventKind.Hauled, i, by);
        if (_landsAt[i] != 0 || !Alive[i]) return;
        int far = Numbers.Sqrt(DistanceBetween(i, by)), here = CellOf(i), region = Map.Region(Kind[i], here);
        for (int near = TypeOf(by).Reach + TypeOf(i).Reach + 2500; near < far - 4000; near += Map.CellSize)
        {
            int cell = Map.CellAt((int)(X[by] + (long)(X[i] - X[by]) * near / far), (int)(Y[by] + (long)(Y[i] - Y[by]) * near / far));
            if (!CanLand(i, cell) || Map.Region(Kind[i], cell) != region) continue;
            Unlock(i);
            _hauled[i] = true;
            (_overX[i], _overY[i], _downAt[i], _setOffAt[i], _landsAt[i]) = (X[i], Y[i], cell, Tick, Tick + Math.Max(8, (far - near) / HaulPace));
            Aim[i] = -1;
            Note(EventKind.SetOff, i, (int)Crossing.Haul);
            return;
        }
    }

    private bool StillHolds(Hold hold)
    {
        int i = SlotOf(hold.Unit), by = SlotOf(hold.By);
        if (i >= 0 && by >= 0 && Team[i] != Team[by] && !_stunned[by] && Tick < _holdsUntil[by]) return true;
        EndHold(hold);
        return false;
    }

    private void EndHold(Hold hold)
    {
        for (int n = 0; n < Sufferings.Count; n++)
            if (Sufferings[n].Unit == hold.Unit && Sufferings[n].What == hold.What && Sufferings[n].Until > Tick) Sufferings[n] = Sufferings[n] with { Until = Tick };
        if (SlotOf(hold.By) is >= 0 and var by) _holdsUntil[by] = _busyUntil[by] = Tick;
        if (SlotOf(hold.Unit) is >= 0 and var i) Note(EventKind.LetGo, i, SlotOf(hold.By));
    }

    /// <summary>The one with the magnet has something else to do.</summary>
    private void LetDrop(int by)
    {
        for (int n = Holdings.Count - 1; n >= 0; n--)
            if (Holdings[n].By == IdOf(by)) { EndHold(Holdings[n]); Holdings.RemoveAt(n); }
        _holdsUntil[by] = 0;
    }

    // ---- Flames on all sides, and ground that burns ----

    private void SearAround(Shot shot, Weapon gun)
    {
        int reach = SlotOf(shot.Shooter) is >= 0 and var shooter ? BaseReach(shooter, gun) : gun.Range;
        for (int i = 0; i < Count; i++)
        {
            if (Team[i] == shot.Team || !Alive[i] || Types.Harm(gun, Body(i)) is not (> 0 and var harm) || IsUnder(i) || FarFrom(i, shot.FromX, shot.FromY, reach) >= reach || !CanBeHitBy(i, gun)) continue;
            _hits.Add((shot.Shooter, i, Taken(i, harm * shot.Power / 100, gun)));
            if (gun.Puts != null) Afflict(i, gun.Puts, OwnerOf(shot.Shooter));
        }
    }

    private void SetAlight(Shot shot, Weapon gun)
    {
        var fire = new Ember(shot.ToX, shot.ToY, Tick + gun.Embers, shot.Team, shot.Shooter, gun.Index);
        int same = Embers.FindIndex(e => e.Gun == gun.Index && e.Team == shot.Team && Math.Abs(e.X - shot.ToX) + Math.Abs(e.Y - shot.ToY) < EmberReach);
        if (same >= 0) Embers[same] = fire; else Embers.Add(fire);
    }

    private void Burn()
    {
        Embers.RemoveAll(e => Tick >= e.Until);
        foreach (Ember fire in Embers)
        {
            Weapon gun = Types.Weapons[fire.Gun];
            int bx = fire.X / BucketSize, by = fire.Y / BucketSize;
            for (int cy = Math.Max(0, by - 1); cy <= Math.Min(BucketsY - 1, by + 1); cy++)
                for (int cx = Math.Max(0, bx - 1); cx <= Math.Min(BucketsX - 1, bx + 1); cx++)
                    for (int other = _bucketHead[cy * BucketsX + cx]; other >= 0; other = _bucketNext[other])
                        if (Team[other] != fire.Team && Alive[other] && Kind[other] is not (Mover.Air or Mover.Fixed) && _landsAt[other] == 0 && !IsUnder(other) && FarFrom(other, fire.X, fire.Y, EmberReach) < EmberReach)
                            _hits.Add((fire.Shooter, other, Taken(other, Types.Harm(gun, Body(other)) * gun.Burns / 100 * WorkEvery / Tide.TicksPerSecond)));
        }
    }

    // ---- A road over the sea ----

    /// <summary>Ships break the ice that they sail through, and what nobody has renewed melts.</summary>
    private void RunRoads()
    {
        for (int i = 0; i < Count && Map.HasRoads; i++)
            if (Alive[i] && Kind[i] == Mover.Ship && _moved[i]) Map.Melt(X[i] + FaceX[i] * 6, Y[i] + FaceY[i] * 6, 4000);
        if (Tick % (2 * WorkEvery) == 0) Map.MeltOld(Tick);
    }

    // ---- Repairs, and a gun that it puts up ----

    private void Tend(int i)
    {
        int reach = TypeOf(i).Tends, bx = X[i] / BucketSize, by = Y[i] / BucketSize;
        for (int cy = Math.Max(0, by - 1); cy <= Math.Min(BucketsY - 1, by + 1); cy++)
            for (int cx = Math.Max(0, bx - 1); cx <= Math.Min(BucketsX - 1, bx + 1); cx++)
                for (int other = _bucketHead[cy * BucketsX + cx]; other >= 0; other = _bucketNext[other])
                    if (IsMendable(i, other) && FarFrom(other, X[i], Y[i], reach) < reach) Mend(other, TypeOf(i).Tending * WorkEvery / Tide.TicksPerSecond);
    }

    /// <summary>Puts up its building beside it, first on the side to which it looks. False: there is no ground for it.</summary>
    private bool RaiseBuilding(int i)
    {
        if (TypeOf(i).Raises is not (>= 0 and var type)) return false;
        UnitType building = Types[type];
        if (building.IsSnare) return LaySnare(i, building);
        int far = TypeOf(i).Reach + building.Reach + 1500, fx = FaceX[i], fy = FaceY[i];
        for (int side = 0; side < 8; side++, (fx, fy) = ((fx - fy) * 707 / 1000, (fx + fy) * 707 / 1000))
        {
            int cell = Map.CellAt(X[i] + (int)((long)fx * far / 1000), Y[i] + (int)((long)fy * far / 1000));
            if (Map.SiteFor(building, cell, false, Tick) != Site.Fine || Map.IsClosed(Mover.Land, cell, Tick)) continue;
            int up = Add(type, Player[i], cell, quietly: true);
            if (up < 0) return false;
            (FaceX[up], FaceY[up]) = (FaceX[i], FaceY[i]);
            Note(EventKind.Raised, i, up);
            return true;
        }
        return false;
    }
}
