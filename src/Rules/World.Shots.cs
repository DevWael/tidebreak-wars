namespace TidebreakWars.Rules;

/// <summary>A shot on its way.</summary>
/// <param name="Gun">The number of the weapon.</param>
/// <param name="Shooter">The id of the unit that fired it.</param>
/// <param name="Power">The strength of the fire when it left, in percent.</param>
/// <param name="Target">The slot of the unit it was aimed at, or -1 for a place.</param>
/// <param name="TargetId">Its id, because somebody else may have the slot when the shot lands.</param>
/// <param name="ToX">Where it lands, in mm. A shot that follows its target corrects this on its way.</param>
/// <param name="Start">The tick in which it leaves, and the tick in which it lands.</param>
/// <param name="Hits">Decided when it is fired, so that a match can be played again.</param>
public readonly record struct Shot(int Gun, int Shooter, byte Team, int Power, int Target, int TargetId, int FromX, int FromY, int ToX, int ToY, int Start, int Land, bool Hits)
{
    /// <summary>Where it is at a tick.</summary>
    public (int X, int Y) At(int tick)
    {
        int all = Math.Max(1, Land - Start), gone = Math.Clamp(tick - Start, 0, all);
        return (FromX + (int)((long)(ToX - FromX) * gone / all), FromY + (int)((long)(ToY - FromY) * gone / all));
    }
}

// Shots that take time to fly, and what they do where they land.
public sealed partial class World
{
    /// <summary>Everything that is in the air now.</summary>
    public readonly List<Shot> Shots = [];
    /// <summary>What a blast does to friends, in percent. A shot that was ordered at a place spares nobody.</summary>
    public const int FriendlyHarm = 25;
    private const int Contact = 5000;               // mm: a shot without a blast hurts whoever stands this near to the place it was ordered at

    private void Fire(int i, int enemy)
    {
        Weapon gun = Types.GunFor(Type[i], Body(enemy))!;
        Note(EventKind.Shot, i, enemy);
        Launch(i, gun, enemy, X[enemy], Y[enemy]);
    }

    /// <summary>A volley leaves for a unit, or for a place.</summary>
    private void Launch(int i, Weapon gun, int enemy, int x, int y)
    {
        Fired[Player[i]]++;
        _reload[i] = ReloadOf(i, gun);
        if (TypeOf(i).Ammo > 0) Ammo[i]--;
        int ambush = AmbushOf(i);
        bool waited = ambush > 0 && IsLying(i);
        int id = IdOf(i), power = IsCopy(i) ? 0 : (TypeOf(i).OneWay ? Kind[i] == Mover.Air ? Toll.Aircraft : 100 : PowerOf(i)) * (100 + Heat(i, gun, enemy) + (waited ? ambush : 0)) / 100; // one drone does as much as the one before
        if (Day.Choice != DayChoice.Day) { power = power * (enemy >= 0 ? AimInDark(i, enemy) : AimInDark(i, x, y)) / 100; _flashAt[i] = Tick; }
        if (ambush > 0) _movedAt[i] = Tick;       // whoever shoots is no tree any more
        if (waited && enemy >= 0) Note(EventKind.FromAmbush, i, enemy);
        long dx = x - X[i], dy = y - Y[i];
        int time = gun.FlightTicks(Numbers.Sqrt(dx * dx + dy * dy));
        if (enemy >= 0 && !gun.Follows)
        {
            // Aim at where it will be.
            x += _wayX[enemy] * time;
            y += _wayY[enemy] * time;
        }
        for (int n = 0; n < gun.Volley; n++)
        {
            bool hits = enemy < 0 || !_moved[enemy] && gun.Scatter == 0 && !(gun.Follows && SpoilsAim(enemy)) || _random.Next(100) < (gun.Scatter > 0 ? gun.HitChance * (100 - (enemy >= 0 && _moved[enemy] ? DustOf(enemy) : 0)) / 100 : HitChance(i, enemy));
            int toX = x, toY = y;
            if (!hits)
            {
                // It lands beside the target, artillery further away than guns.
                int way = Turned(i, _random.Next(16)), far = gun.Scatter > 0 ? 2000 + _random.Next(gun.Scatter) : 2500 + _random.Next(2000);
                toX += WayX[way] * far / 1000;
                toY += WayY[way] * far / 1000;
            }
            int start = Tick + n * gun.Spacing;
            Shots.Add(new Shot(gun.Index, id, Team[i], power, enemy, enemy < 0 ? -1 : IdOf(enemy), X[i], Y[i], Math.Clamp(toX, 0, Map.Width * Map.CellSize - 1), Math.Clamp(toY, 0, Map.Height * Map.CellSize - 1), start, start + time, hits));
            if (hits && enemy >= 0 && power > 0) _landing[enemy] += Blow(i, enemy) / gun.Volley;
        }
        if (TypeOf(i).OneWay) _spent.Add(i);
    }

    /// <summary>One of the 16 directions as the second side sees it, so that the same dice mean the same for both.</summary>
    internal int Turned(int i, int way) => !IsTurned(i) ? way : Map.Plan.Facing ? 8 - way & 15 : way + 8 & 15;

    private readonly List<int> _spent = [];         // groups of one-way drones that have sent one off in this tick

    /// <summary>Whoever has dived at something is gone. The group goes on with those that are left.</summary>
    private void SpendDrones()
    {
        foreach (int i in _spent)
        {
            if (!Alive[i]) continue;
            Health[i] -= Math.Max(1, Math.Min(Health[i], (TypeOf(i).Health * 100 + TypeOf(i).Figures - 1) / TypeOf(i).Figures));
            if (Health[i] <= 0) Destroy(i, EventKind.Used);
        }
        _spent.Clear();
    }

    /// <summary>What is on its way to each unit, so that nobody wastes a shot on something that is lost already.</summary>
    private void CountLanding()
    {
        Array.Clear(_landing, 0, Count);
        foreach (Shot shot in Shots) if (shot.Hits && shot.Target >= 0 && SlotOf(shot.TargetId) >= 0) _landing[shot.Target] += Taken(shot.Target, Types.Harm(Types.Weapons[shot.Gun], Body(shot.Target)) * shot.Power / 100);
    }

    /// <summary>Shots that are there now do their harm, and those that follow somebody turn towards him.</summary>
    private void Land()
    {
        int left = 0;
        _guardians.Clear();
        if (Shots.Count > 0) for (int i = 0; i < Count; i++) if (Alive[i] && TypeOf(i).Guards > 0) _guardians.Add(i);
        for (int n = 0; n < Shots.Count; n++)
        {
            Shot shot = Shots[n];
            Weapon gun = Types.Weapons[shot.Gun];
            if (_guardians.Count > 0 && gun.CanBeStopped && Tick > shot.Start && IsShotDown(shot)) continue;
            if (_hasDomes && _domes.Count > 0 && gun.CanBeSwallowed && Tick > shot.Start && IsSwallowed(shot, gun)) continue;
            int target = shot.Target >= 0 ? SlotOf(shot.TargetId) : -1;
            if (target >= 0 && shot.Hits && (gun.Follows || gun.Blast == 0 && gun.Speed > 0)) shot = shot with { ToX = X[target], ToY = Y[target] };
            if (shot.Land > Tick) { Shots[left++] = shot; continue; }
            Strike(shot, gun, target);
        }
        Shots.RemoveRange(left, Shots.Count - left);
    }

    private void Strike(Shot shot, Weapon gun, int target)
    {
        int harmed = -1;
        if (shot.Power == 0)
        {
            // The shot of a copy looks like every other one and hurts nobody.
            if (KeepEvents) Events.Add(new Event(EventKind.Impact, gun.Index, shot.Hits ? target : -1, shot.ToX, shot.ToY));
            return;
        }
        if (target >= 0 && shot.Hits && BehindGates(target) is var gate && gate != target) (target, shot) = (gate, shot with { ToX = X[gate], ToY = Y[gate] }); // with the harm that the gun does to walls
        StrikeBridges(shot, gun);
        if (Mines.Count > 0) SetOffMines(shot, gun);
        if (Houses.Length > 0) StrikeHouse(shot, gun, target);
        StrikeWalls(shot, gun);
        if (SlotOf(shot.Shooter) is >= 0 and var shooter && shot.Target >= 0 && target >= 0) ShowsHimself(shooter, target);
        if (gun.DamageType == DamageType.Fire && Map.HasRoads) Map.Melt(shot.ToX, shot.ToY, Math.Max(gun.Blast, 3000));
        if (gun.Around) { SearAround(shot, gun); return; }
        if (gun.Leaves != null) LeaveField(shot, gun);
        if (gun.Flight == Flight.Flame || gun.Pierces) { Sear(shot, gun); return; }
        if (_gifted && target >= 0 && shot.Hits && Dodges(target, gun)) return;
        if (gun.Blast == 0 && shot.Target >= 0)
        {
            if (target >= 0 && shot.Hits && gun.CanBeStopped && Intercepts(target))
            {
                if (KeepEvents) Events.Add(new Event(EventKind.Intercepted, target, gun.Index, X[target], Y[target]));
                return;
            }
            if (target >= 0 && shot.Hits && CanBeHitBy(target, gun))
            {
                harmed = target;
                _hits.Add((shot.Shooter, target, Screened(target, shot, gun, Taken(target, Types.Harm(gun, Body(target)) * shot.Power / 100, gun))));
                if (gun.Puts != null && Afflict(target, gun.Puts, OwnerOf(shot.Shooter)) && gun.Pulls) Haul(target, SlotOf(shot.Shooter), gun.Puts);
                if (gun.Embers > 0) SetAlight(shot, gun);
                if (_gifted) GiveMore(shot, gun, target, direct: true);
                if (TypeOf(target).Mirrors > 0 && gun.IsLight && !IsCopy(target)) ThrowBack(shot, gun, target);
                else if (gun.Arcs > 0) Spread(shot, gun, target);
            }
        }
        else if (gun.Blast > 0 || !IsAtWall(shot))
        {
            int reach = gun.Blast > 0 ? gun.Blast : Contact;
            for (int i = 0; i < Count; i++)
            {
                if (!Alive[i] || IdOf(i) == shot.Shooter || gun.Spares && Team[i] == shot.Team) continue;
                int harm = Types.Harm(gun, Body(i));
                if (harm == 0) continue;
                int far = FarFrom(i, shot.ToX, shot.ToY, reach);
                if (far >= reach || !CanBeHitBy(i, gun)) continue;
                // Full in the middle, a quarter at the edge.
                if (gun.Blast > 0 && far > reach * 3 / 10) harm = (int)((long)harm * (1000 - 750L * (far - reach * 3 / 10) / (reach * 7 / 10)) / 1000);
                // A shot at a place tells where it came from too, when somebody is hurt by it.
                if (shot.Target < 0 && SlotOf(shot.Shooter) is >= 0 and var gunner) ShowsHimself(gunner, i);
                if (Team[i] == shot.Team && (shot.Target >= 0 || IsAtWall(shot))) harm = harm * FriendlyHarm / 100; else if (i == target || harmed < 0) harmed = i;
                _hits.Add((shot.Shooter, i, Screened(i, shot, gun, Taken(i, harm * shot.Power / 100, gun))));
                if (gun.Puts != null && !gun.Pulls && Team[i] != shot.Team) Afflict(i, gun.Puts, OwnerOf(shot.Shooter));
                if (_gifted && Team[i] != shot.Team) GiveMore(shot, gun, i, direct: false);
            }
        }
        if (gun.Embers > 0 && gun.Blast > 0) SetAlight(shot, gun);
        if (_gifted) SetGiftAlight(shot, gun);
        if (KeepEvents) Events.Add(new Event(EventKind.Impact, gun.Index, harmed, shot.ToX, shot.ToY));
    }

    private readonly int[] _shieldFrom;     // the tick from which its protection works again

    /// <summary>Whether its active protection can shoot down the next missile now.</summary>
    public bool IsShielded(int i) => TypeOf(i).Shield > 0 && Tick >= _shieldFrom[i];

    private readonly List<int> _guardians = [];

    /// <summary>A guard of the other side reaches a shot on its way with its laser.</summary>
    private bool IsShotDown(Shot shot)
    {
        (int x, int y) = shot.At(Tick);
        foreach (int i in _guardians)
        {
            long dx = X[i] - x, dy = Y[i] - y, reach = TypeOf(i).Guards;
            if (TypeOf(i).IsGiant && (IsHelpless(i) || !GiantOf(i).Has(GiantPart.Side))) continue;
            if (Team[i] == shot.Team || dx * dx + dy * dy > reach * reach || Tick < _blindUntil[i] || IsStopped(i) || IsLifted(i) || NoPower[i] || IsCaught(i) || !Intercepts(i)) continue;
            if (KeepEvents) Events.Add(new Event(EventKind.Intercepted, i, shot.Gun, x, y));
            return true;
        }
        return false;
    }

    private bool Intercepts(int i)
    {
        if (!IsShielded(i) || _stunned[i] || IsCopy(i)) return false;
        _shieldFrom[i] = Tick + (IsActive(i) ? TypeOf(i).Shield * TypeOf(i).Ability.Reload / 100 : TypeOf(i).Shield);
        return true;
    }

    /// <summary>The distance from a place to the hull of a unit or to the walls of a building, in mm. Only right when it is below a limit.</summary>
    private int FarFrom(int i, int x, int y, int limit)
    {
        long dx = Math.Abs((long)X[i] - x), dy = Math.Abs((long)Y[i] - y);
        UnitType type = TypeOf(i);
        if (dx > limit + type.Reach + 2000 || dy > limit + type.Reach + 2000) return int.MaxValue;
        if (type.IsBuilding)
        {
            dx = Math.Max(0, dx - type.Wide * Map.CellSize / 2);
            dy = Math.Max(0, dy - type.Deep * Map.CellSize / 2);
            return Numbers.Sqrt(dx * dx + dy * dy);
        }
        int best = int.MaxValue;
        foreach (int part in type.Hull)
        {
            long hx = X[i] + FaceX[i] * part / 1000 - x, hy = Y[i] + FaceY[i] * part / 1000 - y;
            best = Math.Min(best, Math.Max(0, Numbers.Sqrt(hx * hx + hy * hy) - type.Radius));
        }
        return best;
    }

    /// <summary>Nobody can shoot at a side without showing it where he stands.</summary>
    private void ShowsHimself(int i, int enemy) { if (Views.Count > 0 && Team[enemy] != Team[i]) Views[Team[enemy]].ShotBy(i); }

    private const int CrushTicks = 14;              // how long a whole squad lasts under the tracks

    /// <summary>Tanks drive over enemy infantry, ships over swimmers.</summary>
    private void Crush()
    {
        for (int i = 0; i < Count; i++)
        {
            if (!Alive[i] || !_moved[i] || !TypeOf(i).Crushes || IsCopy(i)) continue;
            UnitType me = TypeOf(i);
            int bx = X[i] / BucketSize, by = Y[i] / BucketSize;
            for (int cy = Math.Max(0, by - 1); cy <= Math.Min(BucketsY - 1, by + 1); cy++)
                for (int cx = Math.Max(0, bx - 1); cx <= Math.Min(BucketsX - 1, bx + 1); cx++)
                    for (int other = _bucketHead[cy * BucketsX + cx]; other >= 0; other = _bucketNext[other])
                    {
                        if (Kind[other] != Mover.Foot || Team[other] == Team[i] || !Alive[other] || TypeOf(other).Stout || IsMasked(other) || _landsAt[other] != 0 || _within[other] != 0) continue;
                        long dx = X[other] - X[i], dy = Y[other] - Y[i];
                        long along = (dx * FaceX[i] + dy * FaceY[i]) / 1000, across = (dx * FaceY[i] - dy * FaceX[i]) / 1000;
                        if (Math.Abs(along) < me.Reach && Math.Abs(across) < me.Radius) _hits.Add((IdOf(i), other, TypeOf(other).Health * 100 / CrushTicks));
                    }
        }
        Resolve();
    }
}
