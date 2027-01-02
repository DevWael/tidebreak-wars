namespace TidebreakWars.Rules;

// Weapons, damage, repairs and what the water does to units.
public sealed partial class World
{
    private const int FieldRepairAfter = 10 * Tide.TicksPerSecond; // of peace
    private const int LookEvery = 8; // ticks between looks for a better target

    private readonly List<(int From, int Victim, int Harm)> _hits = []; // From: the id of who did it. Harm: in 1/100 of a hit point
    public readonly int[] LostInBattle;
    /// <summary>For each player: units of others that he has destroyed, and his own that were destroyed or drowned. Nothing depends on it.</summary>
    public readonly int[] Beaten = new int[MostPlayers], Losses = new int[MostPlayers];
    public readonly int[] LostToWater;
    /// <summary>For missions: how many volleys each player has fired, and how many units each side has lost to mines, and ships on dry ground.</summary>
    public readonly int[] Fired = new int[MostPlayers];

    /// <summary>How far the first weapon of a unit reaches now.</summary>
    public int RangeOf(int i) => IsActive(i) ? Reaching(i, RangeOf(Player[i], Type[i])) * TypeOf(i).Ability.Range / 100 : Reaching(i, RangeOf(Player[i], Type[i]));

    /// <summary>The range of the first weapon of a type that a player has, with what his country adds.</summary>
    public int RangeOf(int player, int type) => _edge[player].Range[type];

    /// <summary>The range of a weapon without an ability, with what the country of its owner adds.</summary>
    private int BaseReach(int i, Weapon gun) => Reaching(i, _edge[Player[i]].Reach(gun.Range));

    /// <summary>How far a unit reaches with the weapon that it uses against another. 0: it cannot hit it.</summary>
    public int ReachOf(int i, int enemy) => Types.GunFor(Type[i], Body(enemy)) is { } gun ? (IsActive(i) ? BaseReach(i, gun) * TypeOf(i).Ability.Range / 100 : BaseReach(i, gun)) + (gun.Edge ? TypeOf(i).Radius + TypeOf(enemy).Reach : 0) : 0;

    /// <summary>What a volley takes away when all of it hits, with everything that changes it now. In 1/100 of a hit point.</summary>
    private int Blow(int i, int enemy) => Taken(enemy, Types.Blow(Type[i], Body(enemy)) * PowerOf(i) / 100 * AimInDark(i, enemy) / 100, Types.GunFor(Type[i], Body(enemy)));

    /// <summary>The strength of a unit's fire, in percent: a squad that has lost men fires less.</summary>
    private int PowerOf(int i)
    {
        UnitType type = TypeOf(i);
        int power = _edge[Player[i]].Damage[Type[i]] * _skill[Rank[i]] / 100;
        if (_bondDamage[i] > 0) power = power * (100 + _bondDamage[i]) / 100;
        if (type.Figures > 1) power = power * FiguresOf(i) / type.Figures;
        if (type.OverWater != 100) power = power * OverWater(i) / 100;
        if (Toll.Aircraft != 100 && Kind[i] == Mover.Air) power = power * Toll.Aircraft / 100;
        if (Kind[i] == Mover.Air && IsInSand(i)) power = power * SandAircraft / 100;
        return IsActive(i) ? power * type.Ability.Damage / 100 : power;
    }

    /// <summary>What is left of a blow against a unit. Sea legs are where a building breaks: a third more damage.</summary>
    /// <param name="gun">What hit it. A flame gets behind every cover.</param>
    private int Taken(int i, int harm, Weapon? gun = null)
    {
        if (_edge[Player[i]].Taken[Type[i]] is not 100 and var share) harm = harm * share / 100;
        if (Toll.Lasers != 100 && gun is { IsLaser: true }) harm = harm * Toll.Lasers / 100;
        bool flushed = gun is { Flushes: true };
        if (IsActive(i) && !(flushed && TypeOf(i).Ability.Holds)) harm = harm * TypeOf(i).Ability.Taken / 100;
        if (Rank[i] > 0) harm = harm * _guile[Rank[i]] / 100;
        if (!flushed && Kind[i] == Mover.Foot && (_within[i] != 0 ? InsideCover : Houses.Length > 0 && Map.HouseAt(CellOf(i)) is >= 0 and var ruin && IsRuin(ruin) ? RuinCover : Map.CoverAt(CellOf(i))) is > 0 and var cover) harm = harm * (100 - cover) / 100;
        if (GiantWrecks.Count > 0 && !flushed && Kind[i] == Mover.Foot && _within[i] == 0 && IsBehindWreck(i)) harm = harm * (100 - WreckCover) / 100;
        if (_brittle[i] > 0) harm = harm * (100 + _brittle[i]) / 100;
        if (_shelter[i] > 0 && gun is { IsDirect: true }) harm = harm * (100 - _shelter[i]) / 100;
        if (_hasVehicles) harm = Hulled(i, harm, gun);
        if (_gifted) harm = Softened(i, harm);
        if (TypeOf(i).Chain && gun is { Blast: > 0 } or { Arcs: > 0 }) harm *= 2; // several of them are hit at once
        if (IsDown(i)) harm = harm * TypeOf(i).Buried / 100;
        return Legs[i] ? harm * 4 / 3 : harm;
    }

    /// <summary>How many of a squad are still there.</summary>
    public int FiguresOf(int i) => TypeOf(i).Figures == 1 ? 1 : (int)Math.Clamp(((long)Health[i] * TypeOf(i).Figures + TypeOf(i).Health * 100 - 1) / (TypeOf(i).Health * 100), 1, TypeOf(i).Figures);

    private int ReloadOf(int i, Weapon gun)
    {
        int time = IsActive(i) ? Math.Max(1, gun.Reload * TypeOf(i).Ability.Reload / 100) : gun.Reload;
        if (TypeOf(i).Settles > 0 && IsSettled(i)) time = Math.Max(1, time * TypeOf(i).SettledReload / 100);
        if (_slack[i] > 0) time = time * (100 + _slack[i]) / 100;
        return _rapid[i] == 0 ? time : Math.Max(1, time * (100 - _rapid[i]) / 100);
    }

    private int HitChance(int i, int enemy)
    {
        if (Types.GunFor(Type[i], Body(enemy)) is not { } gun) return 100;
        int left = gun.Follows && SpoilsAim(enemy) ? JammedAim : 100;
        if (!_moved[enemy]) return left;
        return left * Math.Clamp(gun.HitChance + (IsActive(i) ? TypeOf(i).Ability.Hit : 0) - (_moved[i] ? gun.Moving : 0), 5, 100) * (100 - TypeOf(enemy).Dodges) / 100 * (100 - DustOf(enemy)) / 100 / _edge[Player[enemy]].Pace[Type[enemy]]; // whoever is faster than usual is harder to hit
    }

    /// <summary>Whether a unit can fire a weapon now. Swamped tanks and swimmers cannot. Beached ships can.</summary>
    private bool CanFire(int i, Weapon gun) => !(TypeOf(i).IsGiant && !MainFires(i)) && !(TypeOf(i).Ammo > 0 && Ammo[i] <= 0) && !(TypeOf(i).Jet && TypeOf(i).Circles == 0 && !IsAhead(i, gun)) && _sits[i] == 0 && !(Kind[i] == Mover.Land && IsCaught(i)) && !IsSwimming(i) && !(gun.Moving >= 100 && _moved[i]) && !IsJammed(i) && !(TypeOf(i).Ability.Effect == Effect.Dive && IsActive(i));

    /// <summary>Whether a unit may aim at another: its side must see it now.</summary>
    private bool Shows(int i, int other) => Views.Count == 0 ? Alive[other] : Views[Team[i]].CanSee(other);

    /// <summary>Whether a unit can go after another: its side has met it and has not seen it fall. It may not know yet that the other is lost.</summary>
    private bool Knows(int i, int other) => Shows(i, other) || Views.Count > 0 && Team[other] != Team[i] && Views[Team[i]].HasMet(other) && !Views[Team[i]].SawFall(other);

    /// <summary>The cell where another unit is, or where it was when its side last saw it.</summary>
    private int KnownPlace(int i, int other)
    {
        // Where it stands and not where it is going to come down: nobody can see that.
        if (Shows(i, other) || Views.Count == 0) return CellUnder(other);
        (int x, int y, _, _) = Views[Team[i]].LastSeen(other);
        return Map.CellAt(x, y);
    }

    /// <summary>No enemy that is farther away can be in range, whatever weapon it takes: see InRange.</summary>
    private long Farthest(int i)
    {
        long most = 0;
        foreach (Weapon gun in TypeOf(i).Guns) most = Math.Max(most, BaseReach(i, gun));
        if (IsActive(i)) most = Math.Max(most, most * TypeOf(i).Ability.Range / 100);
        return most + TypeOf(i).Radius + (Giants.Count == 0 && Isle == null ? Types.WidestUsual : Types.Widest);
    }

    private bool InRange(int i, int enemy)
    {
        if (Types.GunFor(Type[i], Body(enemy)) is not { } gun || !CanBeHitBy(enemy, gun)) return false;
        if (TypeOf(enemy).IsGiant && IsFalling(enemy) || IsShut(enemy) || TruceReach > 0 && (InTruce(i) || InTruce(enemy))) return false;
        long range = ReachOf(i, enemy) + (TypeOf(enemy).IsGiant || TypeOf(enemy).IsOfIsle ? TypeOf(enemy).Radius : 0), least = gun.Least, square = DistanceBetween(i, enemy);
        if (gun.Pulls && !CanPull(enemy, gun)) return false;
        return square <= range * range && square >= least * least;
    }

    /// <summary>A unit on attack-move, or with its attack target in range, stands still while it shoots.</summary>
    private bool StopsToFight(int i) => TypeOf(i).IsGiant ? StandsToFight(i, GiantOf(i)) : Aim[i] >= 0 && !IsCaught(i) && !OnQuicksand(i) &&
        !TypeOf(i).Jet && !TypeOf(i).Rides && (Order[i] == OrderKind.AttackMove && _step[i] < 0 || Order[i] == OrderKind.Attack && Aim[i] == _target[i]);

    private void Fight(int i)
    {
        if (_reload[i] > 0) _reload[i]--;
        if (TypeOf(i).Repairs) { Serve(i); return; }
        if (TypeOf(i).Robs) { Rob(i); return; }
        if (TypeOf(i).Hacks > 0) { Hack(i); return; }
        if (TypeOf(i).Charms > 0 && TypeOf(i).Guns.Length == 0) { Entrance(i); return; }
        if (Map.HasWalls && WorksAtWall(i)) return;
        // The last order could not be finished. Behind a lock that the player ordered the plan has to wait.
        if (Order[i] == OrderKind.None && HasMore(i) && (!Locked[i] || _ownLock[i])) NextWaypoint(i);
        if (Order[i] == OrderKind.Attack && (_target[i] < 0 || !Knows(i, _target[i]) || IsFalling(_target[i]))) { _target[i] = -1; Halt(i); NextWaypoint(i); }
        if (Order[i] == OrderKind.ForceFire) { if (TypeOf(i).Jet) BombPlace(i); else ShootPlace(i); return; }
        // Pursue the target, also when it has left the place this unit is driving to.
        if (Order[i] == OrderKind.Attack && !TypeOf(i).Jet && (Tick + _beat[i]) % 20 == 0 && !_queued[i] && !(Shows(i, _target[i]) && InRange(i, _target[i])))
        {
            int there = KnownPlace(i, _target[i]);
            if (!IsMoving(i) || _goal[i] >= 0 && Beyond(_goal[i], Map.CentreX(there), Map.CentreY(there), ReachOf(i, _target[i]))) Follow(i);
        }
        if (Aim[i] >= 0 && (!Shows(i, Aim[i]) || !InRange(i, Aim[i]))) Aim[i] = -1;
        if ((Tick + _beat[i]) % LookEvery == 0 && !KeepsAim(i)) Aim[i] = Stances[i] == Stance.HoldFire && (Order[i] is not (OrderKind.Attack or OrderKind.AttackMove) || IsOnPatrol(i)) ? -1 : ChooseTarget(i);
        if (_gifted) FlyWing(i);
        if (Aim[i] < 0 || !IsLoaded(i, Types.GunFor(Type[i], Body(Aim[i]))!, Aim[i]) || !CanFire(i, Types.GunFor(Type[i], Body(Aim[i]))!)) return;
        if (Types.GunFor(Type[i], Body(Aim[i]))!.Charge > 0 && _landing[Aim[i]] >= Health[Aim[i]]) { Aim[i] = ChooseTarget(i); return; } // the next one has to see the line first
        // Never waste a shot on something that falls to a friend's shell this very moment.
        if (_landing[Aim[i]] >= Health[Aim[i]] && !(Order[i] == OrderKind.Attack && Aim[i] == _target[i])) Aim[i] = ChooseTarget(i);
        if (Aim[i] >= 0 && _landing[Aim[i]] < Health[Aim[i]] && !RisesToFire(i, Types.GunFor(Type[i], Body(Aim[i]))!) && !PopsUp(i)) Fire(i, Aim[i]);
    }

    /// <summary>
    /// The enemy worth most to shoot at now: what each second of fire destroys, raised for the kind this unit
    /// prefers, for enemies that can hurt it or are shooting at friends, and for the one it already aims at.
    /// </summary>
    private int ChooseTarget(int i)
    {
        int best = -1, reachable = 0;
        int[] prefers = TypeOf(i).Prefers;
        long bestScore = 0, reach = Farthest(i), square = 0;
        reach *= reach;
        int x = X[i], y = Y[i];
        foreach (int enemy in InSight(Team[i]))
        {
            // Most are far out of the reach of all its weapons.
            long dx = X[enemy] - x, dy = Y[enemy] - y;
            square = dx * dx + dy * dy;
            if (square > reach || Team[enemy] == Team[i] || !Alive[enemy]) continue;
            if (!InRange(i, enemy) || TypeOf(i).Dives > 0 && KeepsHidden(i, Types.GunFor(Type[i], Body(enemy))!)) continue;
            reachable++;
            long range = ReachOf(i, enemy), theirs = ReachOf(enemy, i);
            int threat = 100 + (square <= theirs * theirs ? 50 : 0) + (Aim[enemy] >= 0 && DistanceBetween(i, Aim[enemy]) < 30_000L * 30_000 ? 50 : 0);
            long score = Prize(i, enemy) * prefers[(int)Types[Body(enemy)].Armour] * threat * (enemy == Aim[i] ? 5 : 4);
            // Already lost to shots on their way.
            if (_landing[enemy] >= Health[enemy] || _pending[enemy] - (enemy == Aim[i] ? Blow(i, enemy) : 0) >= Health[enemy]) score = score * 3 / 10;
            score = score * 1000 / (1000 + 1000 * Numbers.Sqrt(square) / range);
            if (score > bestScore) { bestScore = score; best = enemy; }
        }
        _inReach[i] = reachable;
        return Order[i] == OrderKind.Attack && _target[i] >= 0 && Shows(i, _target[i]) && InRange(i, _target[i]) ? _target[i] : best;
    }

    private readonly List<int>[] _inSight;  // of each side: the enemies that it sees, in the order of their slots
    private readonly int[] _inSightAt;      // the tick after the one for which that was worked out

    /// <summary>All enemies that a side sees in this tick. Some of them may have fallen since it began.</summary>
    private List<int> InSight(int side)
    {
        List<int> list = _inSight[side];
        if (_inSightAt[side] == Tick + 1) return list;
        _inSightAt[side] = Tick + 1;
        list.Clear();
        for (int other = 0; other < Count; other++) if (Alive[other] && Team[other] != side && (Views.Count == 0 || Views[side].CanSee(other))) list.Add(other);
        return list;
    }

    /// <summary>All hits of a tick land together, so nobody wins by being first in the list.</summary>
    private void Resolve()
    {
        foreach ((int from, int victim, int harm) in _hits) Hit(from, victim, harm);
        _hits.Clear();
    }

    /// <summary>For the match tool: told of each hit on an enemy, with who shot, who was hit and what it took, in 1/100 hit points.</summary>
    internal static Action<World, int, int, int>? Harmed;

    private void Hit(int from, int victim, int harm)
    {
        if (!Alive[victim] || TruceReach > 0 && InTruce(victim)) return;
        if (BehindGates(victim) != victim) return; // what falls on both hits the building by itself, and a shot at him alone has turned to the building: Strike
        if (IsCopy(victim))
        {
            // It stands the first scratches like the one it looks like, so that it is worth a shot. Then everybody sees that nobody was there.
            Health[victim] -= Math.Max(100, harm);
            if (Health[victim] < _copyLeast[victim]) Fade(victim);
            return;
        }
        int i = SlotOf(from); // it may have fallen while its shot was in the air
        if (IsGiant(victim) && (harm = Batter(victim, i, Math.Max(100, harm))) <= 0) { if (i >= 0 && Team[i] != Team[victim]) _attacker[victim] = i; return; }
        if (OfIsle(victim) && (harm = OnIsle(victim, Math.Max(100, harm))) <= 0) return;
        if (i >= 0 && Team[i] != Team[victim]) Learn(i, victim, Math.Min(Health[victim], Math.Max(100, harm)));
        if (Harmed != null && i >= 0 && Team[i] != Team[victim]) Harmed(this, i, victim, Math.Min(Health[victim], Math.Max(100, harm)));
        Health[victim] -= OfIsle(victim) ? harm : Math.Max(100, harm);
        if (_gifted) Wear(victim, harm);
        _lastHit[victim] = Tick;
        if (i >= 0 && TypeOf(victim).Returns > 0 && Team[i] != Team[victim]) PayBack(victim, i, harm);
        if (i >= 0 && Team[i] != Team[victim]) _attacker[victim] = i;
        Nerve[victim] = Math.Max(100, Nerve[victim] - harm * 6 / (TypeOf(victim).Health * 10));
        if (Health[victim] > 0) return;
        if (IsGiant(victim)) { Fell(victim, i, OwnerOf(from)); return; }
        if (Kind[victim] != Mover.Fixed) CountLoss(LostInBattle, victim);
        Shake(victim);
        if (TypeOf(victim).Breaks >= 0) BreakUp(victim);
        Destroy(victim, EventKind.Destroyed, OwnerOf(from));
    }

    /// <summary>Force attack: shells land on a place and hurt anyone there, friends too.</summary>
    private void ShootPlace(int i)
    {
        int cell = _fireAt[i];
        bool stands = cell >= 0 && _firing[i] == 0 && !IsMoving(i) && _goal[i] < 0 && _later[i] < 0 && !_queued[i] && !Near(i, cell, RangeOf(i));
        // The sea lies on every place from which it could shoot. When it leaves one, the unit goes there.
        if (stands && (Tick + _beat[i]) % 20 == 0 && OwnFiringPlace(i, cell) is >= 0 and var place) { _goal[i] = place; Request(i); return; }
        // With more to do it goes on after a while, or at once when it can never get there.
        if (_plan[i].Count > 0 && (_firing[i] > 0 ? Tick - _firing[i] >= RouteForecast.ForceFireTicks : cell < 0 || stands && (Tick + _beat[i]) % 20 == 0 && FiringPlace(i, cell, ever: true) < 0))
        {
            Halt(i);
            NextWaypoint(i);
            return;
        }
        if (cell < 0 || !Near(i, cell, RangeOf(i))) return;
        // Right at the edge the next friend would push it out again before it can fire: so it goes a little further in.
        if (IsMoving(i) && _firing[i] == 0 && Has(i, Wit.Obeys) && !Near(i, cell, RangeOf(i) - 2000)) return;
        if (IsMoving(i)) { _path[i].Clear(); _next[i] = 0; _goal[i] = -1; }
        Aim[i] = -1;
        FaceTowards(i, Map.CentreX(cell) - X[i], Map.CentreY(cell) - Y[i]);
        if (TypeOf(i).OnlySinks && Map.IsClosed(Mover.Ship, cell, Tick)) return; // a torpedo waits for the water
        Weapon gun = GunForPlace(i, cell);
        if (!IsLoaded(i, gun, -1) || !CanFire(i, gun) || RisesToFire(i, gun) || PopsUp(i)) return;
        if (_firing[i] == 0) _firing[i] = Tick;
        if (KeepEvents) Events.Add(new Event(EventKind.GroundShot, i, gun.Index, Map.CentreX(cell), Map.CentreY(cell)));
        if (Map.HasWalls && Map.IsEnemyWall(Team[i], cell)) LaunchAtWall(i, gun, Map.WallAt(cell));
        else Launch(i, gun, -1, Map.CentreX(cell), Map.CentreY(cell));
    }

    /// <summary>The player of a unit that shot, also when it has fallen since; -1 when nobody knows any more.</summary>
    private int OwnerOf(int id) => id <= FromMine ? FromMine - id : id >= 0 && (id & 0xFFFF) is var slot && slot < Count && Generation[slot] == id >> 16 ? Player[slot] : -1;

    /// <param name="other">Of what is destroyed: the player who did it, or -1.</param>
    private void Destroy(int i, EventKind how, int other = -1)
    {
        if (IsCopy(i)) (how, other) = (EventKind.CopyGone, -1); // nothing is lost and nothing is left
        else if (how == EventKind.Destroyed && FallsHard(TypeOf(i)) && IsUp(i)) Crash(i);
        if (Fallen != null) CountFallen(i, how, other);
        if (how is EventKind.Destroyed or EventKind.Drowned && Kind[i] != Mover.Fixed && !IsYoung(i) && !TypeOf(i).IsFree)
        {
            Losses[NativeOf(i)]++;
            if ((uint)other < MostPlayers && SideOf(other) != SideOf(NativeOf(i))) Beaten[other]++;
        }
        Vanish(i, how, other);
        Note(how, i, other);
    }

    /// <summary>Counts a loss for whose unit it is, whoever leads it. A copy is none, and neither is what cost nothing.</summary>
    private void CountLoss(int[] losses, int i) { if (!IsCopy(i) && !IsYoung(i) && !TypeOf(i).IsFree) losses[SideOf(NativeOf(i))]++; }

    /// <summary>Takes it off the map without telling anybody.</summary>
    private void Vanish(int i, EventKind how, int other)
    {
        Alive[i] = false;
        Aim[i] = -1;
        StopWaiting(i);
        NextInside(i);
        if (_load[i] != 0) LoseLoad(i);
        if (_hasTransports && TypeOf(i).Seats > 0) LosePassengers(i, other);
        if (_gifted && how is EventKind.Destroyed or EventKind.Drowned) KeepParts(i);
        if (IsCopy(i)) _copies--;
        if (TypeOf(i).Brood >= 0) LoseBrood(i, how, other);
        if (Kind[i] == Mover.Fixed) { Map.Block(TypeOf(i), CellOf(i), false); if (TypeOf(i).Pads > 0 && how == EventKind.Destroyed) BurnPads(i, other); if (TypeOf(i).Role == Role.OilRefinery && how == EventKind.Destroyed) Burst.Add((Type[i], X[i], Y[i], other)); }
        else if (Settings.Bases && (how is EventKind.Destroyed or EventKind.Drowned) && Kind[i] is not (Mover.Foot or Mover.Air) && !TypeOf(i).IsFree && !TypeOf(i).IsGiant) Lost.Add((Type[i], X[i], Y[i]));
        Release(i);
        Halt(i);
        _plan[i].Clear();
        EndStanding(i);
        _free.Enqueue((i, Tick + SlotFree));
    }

    /// <summary>Whether the sea stops a building at a tick: more than wading depth around it, and no sea legs.</summary>
    public bool IsFlooded(int building, int tick) => !Legs[building] && !TypeOf(building).OnWater && Map.IsClosed(Mover.Land, CellOf(building), tick);

    /// <summary>Repairs a unit by a share of its full health, in 1/10000.</summary>
    internal void Mend(int i, int share)
    {
        if (IsGiant(i)) { if (IsFalling(i)) return; share /= 4; }
        Health[i] = (int)Math.Min(TypeOf(i).Health * 100L, Health[i] + TypeOf(i).Health * (long)share / 100);
    }

    /// <summary>Ticks since the last hit.</summary>
    internal int Quiet(int i) => Tick - _lastHit[i];

    /// <summary>Who stands still on quicksand for this long begins to sink.</summary>
    public const int QuicksandHolds = 3 * Tide.TicksPerSecond;
    private const int QuicksandHarm = 8;            // percent of the full health in a second

    // Under deep water it holds nobody: soldiers swim over it.
    private bool OnQuicksand(int i) => Kind[i] is Mover.Land or Mover.Foot && Map.IsQuicksand(CellOf(i)) && !Map.IsClosed(Mover.Land, CellOf(i), Tick);

    /// <summary>How far a unit has sunk into quicksand, from 0 to 1000.</summary>
    public int SinkingOf(int i) => Math.Clamp((_stood[i] - QuicksandHolds) * 1000 / (100 / QuicksandHarm * Tide.TicksPerSecond), 0, 1000);

    /// <summary>Whoever keeps moving stays on top. Who stands still goes down, and comes up again when he gets going.</summary>
    private void Sink(int i)
    {
        bool moves = Math.Abs(_wayX[i]) + Math.Abs(_wayY[i]) > 30; // also who is slow
        _stood[i] = !OnQuicksand(i) ? 0 : moves ? Math.Max(0, _stood[i] - 4) : _stood[i] + 1;
        if (_stood[i] <= QuicksandHolds || moves) return;
        Health[i] -= TypeOf(i).Health * QuicksandHarm / Tide.TicksPerSecond;
        if (Health[i] > 0) return;
        CountLoss(LostToWater, i);
        Destroy(i, EventKind.Drowned);
    }

    /// <summary>Water damage for swamped tanks and repairs at home.</summary>
    private void Weather()
    {
        if (_gifted && Tick % Tide.TicksPerSecond == 0) CareForGifts();
        for (int i = 0; i < Count; i++)
        {
            if (!Alive[i] || _landsAt[i] != 0 || IsCopy(i)) continue;
            if (Map.HasQuicksand) { Sink(i); if (!Alive[i]) continue; }
            int full = TypeOf(i).Health * 100;
            // Some countries repair their vehicles in the field.
            if (Tick % Tide.TicksPerSecond == 0 && Health[i] < full && _edge[Player[i]].Mends[Type[i]] is > 0 and var share && Quiet(i) > FieldRepairAfter && !IsCaught(i)) Mend(i, share);
            if (Rank[i] == Ranks && Tick % Tide.TicksPerSecond == 0 && Health[i] < full && Quiet(i) > FieldRepairAfter && !IsCaught(i)) Mend(i, EliteMends);
            if (Kind[i] == Mover.Fixed)
            {
                bool wet = IsFlooded(i, Tick);
                if (wet != Offline[i]) Note((Offline[i] = wet) ? EventKind.Offline : EventKind.Online, i, Player[i]);
            }
            else if (Kind[i] == Mover.Land && IsCaught(i))
            {
                Health[i] -= full * (Map.IsIce(CellOf(i)) ? 12 : 3) / 100 / Tide.TicksPerSecond; // 3% a second, and who breaks through the ice sinks in eight seconds
                if (Health[i] <= 0) { CountLoss(LostToWater, i); Destroy(i, EventKind.Drowned); }
            }
            else if (Health[i] < full && Kind[i] != Mover.Fixed && !Settings.Bases && Tick - _lastHit[i] > 5 * Tide.TicksPerSecond && Map.InBase(Team[i], CellOf(i)))
                Health[i] = Math.Min(full, Health[i] + full * 2 / 100 / Tide.TicksPerSecond); // 2% a second
        }
    }
}
