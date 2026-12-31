namespace TidebreakWars.Rules;

/// <summary>Where a jet is on its way. Drones and helicopters can stand in the air and are always Flying.</summary>
public enum AirState : byte { Flying, Returning, Landed }

// Jets: they never stand still, carry a few shots, and go home to load again. Drones move like everybody else, only
// straight over everything: see the places that ask for Mover.Air.
public sealed partial class World
{
    private const int Circle = 45_000;              // mm: how wide a jet turns around a place
    private const int Seek = 110_000;               // mm: how far away it notices something to attack
    private const int Overshoot = 75_000;           // mm: it flies on this far before it turns for the next run
    private const int Loiter = 25 * Tide.TicksPerSecond; // with nothing to do it goes home after this time

    /// <summary>The place of a pad on an airfield, from its middle, in mm. Turned round for the second side.</summary>
    /// <param name="pads">How many there are: two lie to the left and right of a building, three in a row in front.</param>
    public static (int X, int Y) PadAt(int pad, int pads = 3) => pads == 2 ? (pad * 26_000 - 13_000, 0) : (pad % 3 * 13_000 - 13_000, 5_000 - pad / 3 * 12_000);

    /// <summary>Where a unit that flies goes home to.</summary>
    private int HomeOf(int i)
    {
        if (SlotOf(_field[i]) is >= 0 and var field) return CellOf(field);
        int best = -1;
        for (int b = 0; b < Count; b++)
            if (Alive[b] && Team[b] == Team[i] && Kind[b] == Mover.Fixed && (best < 0 || DistanceBetween(i, b) < DistanceBetween(i, best))) best = b;
        return best >= 0 ? CellOf(best) : Map.Home(StartOf(Player[i]), Mover.Land);
    }

    /// <summary>Free places on the airfields of a player. Aircraft in the air keep theirs.</summary>
    public int FreePads(int player)
    {
        int free = 0;
        for (int i = 0; i < Count; i++)
        {
            if (!Alive[i] || Player[i] != player || IsYoung(i)) continue;
            free += TypeOf(i).Pads;
            if (TypeOf(i).NeedsPad) free--;
        }
        return free;
    }

    private void FindField(int i)
    {
        for (int field = 0; field < Count; field++)
        {
            if (!Alive[field] || TypeOf(field).Pads == 0 || Player[field] != Player[i]) continue;
            for (byte pad = 0; pad < TypeOf(field).Pads; pad++)
            {
                bool taken = false;
                for (int other = 0; other < Count && !taken; other++) taken = other != i && Alive[other] && TypeOf(other).NeedsPad && _field[other] == IdOf(field) && _pad[other] == pad;
                if (taken) continue;
                (_field[i], _pad[i]) = (IdOf(field), pad);
                return;
            }
        }
        _field[i] = -1;
    }

    /// <summary>An aircraft with which a match starts stands on its pad, instead of circling first.</summary>
    internal void ParkAtHome(int i)
    {
        if (!TypeOf(i).NeedsPad) return;
        FindField(i);
        if (SlotOf(_field[i]) is not (>= 0 and var field)) return;
        (X[i], Y[i]) = PadOf(i, field);
        (_checkX[i], _checkY[i]) = (X[i], Y[i]);
        Become(i, AirState.Landed);
    }

    private (int X, int Y) PadOf(int i, int field)
    {
        if (_mother[i] != 0) return DeckPlace(i, field);
        (int x, int y) = PadAt(_pad[i], TypeOf(field).Pads);
        return (!IsTurned(i) ? X[field] + x : X[field] - x, Y[field] + y * Map.South(StartOf(Player[i])));
    }

    /// <summary>The place on the ground that belongs to an aircraft, or nothing when it has no field.</summary>
    public (int X, int Y)? PadPlace(int i) => SlotOf(_field[i]) is >= 0 and var field ? PadOf(i, field) : null;

    /// <summary>The slot of the field that an aircraft belongs to, or -1.</summary>
    public int FieldOf(int i) => SlotOf(_field[i]);

    private void Become(int i, AirState state) => (Air[i], AirSince[i]) = (state, Tick);

    /// <summary>What a jet does next.</summary>
    private void Pilot(int i)
    {
        UnitType type = TypeOf(i);
        int field = SlotOf(_field[i]);
        if (field < 0 || Player[field] != Player[i])
        {
            if ((Tick + _beat[i]) % 10 == 0 && !IsYoung(i)) FindField(i);
            field = SlotOf(_field[i]);
            if (field < 0 && Air[i] == AirState.Landed) Become(i, AirState.Flying);
        }
        if (Order[i] == OrderKind.Attack && (_target[i] < 0 || !Knows(i, _target[i]) || Blow(i, _target[i]) == 0)) { _target[i] = -1; Halt(i); NextWaypoint(i); }
        if (Order[i] == OrderKind.None && HasMore(i)) NextWaypoint(i);
        if ((Tick + _beat[i]) % 10 == 0) _work[i] = 1 + (IsYoung(i) ? PreyForMother(i) : Prey(i));
        bool busy = Order[i] is OrderKind.Attack or OrderKind.AttackMove or OrderKind.ForceFire or OrderKind.Move or OrderKind.Scatter or OrderKind.Reverse || IsAloft(i);
        // A crew whose ability helps in a fight uses it by itself when one more hit is not enough.
        if (Auto[i] && Air[i] == AirState.Flying && type.Ability is { Use: AbilityUse.Burst, Reload: < 100 } && Aim[i] >= 0 && Health[Aim[i]] > Blow(i, Aim[i])) UseAbility(i);
        else if (Auto[i] && Air[i] == AirState.Flying && Tick >= AbilityReady[i] && Has(i, Wit.Obeys)) ConsiderHurry(i);
        switch (Air[i])
        {
            case AirState.Landed:
                if (Ammo[i] < type.Ammo && Tick - AirSince[i] >= RearmOf(i) && !IsStopped(field)) Ammo[i] = type.Ammo;
                if (Ammo[i] == type.Ammo && !NeedsRest(i) && (busy || _work[i] > 0)) { Become(i, AirState.Flying); _guard[i] = -1; }
                break;
            case AirState.Returning:
                if (field < 0) Become(i, AirState.Flying);
                // A new order turns it round when there is still something to drop.
                else if (busy && Ammo[i] > 0 && Tick - AirSince[i] > 5 && !NeedsRest(i) && Order[i] is not (OrderKind.Attack or OrderKind.AttackMove)) Become(i, AirState.Flying);
                break;
            default:
                if (field >= 0 && (type.Ammo > 0 && Ammo[i] == 0 || Order[i] == OrderKind.Retreat || NeedsRest(i) || !busy && _work[i] == 0 && Aim[i] < 0 && Tick - AirSince[i] > (IsYoung(i) ? 2 * Tide.TicksPerSecond : Loiter) || Health[i] < type.Health * 25 && Order[i] == OrderKind.None))
                {
                    if (Order[i] == OrderKind.Retreat) Halt(i);
                    Become(i, AirState.Returning);
                    break;
                }
                if (Order[i] is OrderKind.Move or OrderKind.AttackMove or OrderKind.Scatter or OrderKind.Reverse && _goal[i] >= 0 && Near(i, _goal[i], 30_000) && _work[i] == 0)
                {
                    int there = _goal[i];
                    Arrive(i);
                    if (Order[i] == OrderKind.None) (_guard[i], AirSince[i]) = (there, Tick);
                }
                break;
        }
    }

    /// <summary>What helps a jet on its way: more speed after another aircraft that is still far, or out of the fire when it is hurt; and a low pass just before its bombs fall.</summary>
    private void ConsiderHurry(int i)
    {
        Ability ability = TypeOf(i).Ability;
        if (ability is not { Use: AbilityUse.Burst, Effect: Effect.None, Reload: 100, Taken: >= 100 }) return;
        int prey = Order[i] == OrderKind.Attack ? _target[i] : _work[i] - 1;
        long far = prey >= 0 && Shows(i, prey) ? Numbers.Sqrt(DistanceBetween(i, prey)) : -1;
        if (ability.Speed > 100 && (far >= 0 && Ammo[i] > 0 && Kind[prey] == Mover.Air && far > ReachOf(i, prey) + 20_000 || Tick - _lastHit[i] < 20 && Health[i] < TypeOf(i).Health * 50)) UseAbility(i);
        else if (ability.Damage > 100 && far >= 0 && Ammo[i] > 0 && far < ReachOf(i, prey) + 2L * Tide.TicksPerSecond * SpeedOf(i) && Health[prey] > Blow(i, prey) / 2) UseAbility(i);
    }

    /// <summary>How long an aircraft needs on the ground until it has loaded everything again.</summary>
    private int RearmOf(int i) => TypeOf(i).RearmTicks;

    /// <summary>What a jet flies at by itself: on an attack-move whatever is worth most near it, and fighters also defend their home.</summary>
    private int Prey(int i)
    {
        if (Stances[i] is Stance.HoldFire || Order[i] is not (OrderKind.None or OrderKind.AttackMove) || Ammo[i] == 0) return -1;
        bool hunts = TypeOf(i).Prefers[(int)Armour.Air] > 0;
        int friend = WardOf(i);
        if (Order[i] == OrderKind.None && !hunts && friend < 0) return -1;
        int best = -1;
        long most = 0;
        for (int enemy = 0; enemy < Count; enemy++)
        {
            if (Team[enemy] == Team[i] || !Shows(i, enemy) || Blow(i, enemy) == 0) continue;
            long square = DistanceBetween(i, enemy), reach = Order[i] == OrderKind.None && Kind[enemy] == Mover.Air ? Seek * 3 / 2 : Seek;
            if (square > reach * reach || friend >= 0 && DistanceBetween(friend, enemy) > (long)JetGuards * JetGuards) continue;
            long worth = Prize(i, enemy) * TypeOf(i).Prefers[(int)Types[Body(enemy)].Armour] / (30 + Numbers.Sqrt(square) / 1000);
            if (_work[i] == enemy + 1) worth = worth * 5 / 4;
            if (worth > most) (most, best) = (worth, enemy);
        }
        return best;
    }

    /// <summary>Whether a jet points at its target well enough to fire.</summary>
    private bool IsAhead(int i, Weapon gun)
    {
        if (Air[i] != AirState.Flying) return false;
        long x, y;
        if (Order[i] == OrderKind.ForceFire && _fireAt[i] >= 0) (x, y) = (Map.CentreX(_fireAt[i]), Map.CentreY(_fireAt[i]));
        else if (Aim[i] >= 0) (x, y) = (X[Aim[i]], Y[Aim[i]]);
        else return false;
        long dx = x - X[i], dy = y - Y[i];
        return (dx * FaceX[i] + dy * FaceY[i]) > (gun.Flight == Flight.Bomb ? 940L : 860L) * Numbers.Sqrt(dx * dx + dy * dy);
    }

    /// <summary>One tick in the air. Speed and turning belong together: slower means tighter.</summary>
    private void Fly(int i)
    {
        UnitTicks++;
        int oldX = X[i], oldY = Y[i], field = SlotOf(_field[i]);
        (_wayX[i], _wayY[i], _moved[i]) = (0, 0, false);
        if (Air[i] == AirState.Landed && field >= 0)
        {
            (X[i], Y[i]) = PadOf(i, field);
            FaceTowards(i, FaceX[field], FaceY[field]);
            return;
        }
        int speed = SpeedOf(i), turn = 1000;
        if (IsActive(i)) speed = speed * TypeOf(i).Ability.Speed / 100;
        long goalX, goalY;
        bool straight = false;
        int prey = Order[i] == OrderKind.Attack ? _target[i] : _work[i] - 1;
        if (Air[i] == AirState.Returning && field >= 0)
        {
            (int x, int y) = PadOf(i, field);
            (goalX, goalY) = (x, y);
            int far = Numbers.Sqrt((goalX - X[i]) * (goalX - X[i]) + (goalY - Y[i]) * (goalY - Y[i]));
            if (far < 70_000) (speed, turn) = (Math.Max(speed / 5, speed * far / 70_000), 1600);
            if (far <= speed + 800) { (X[i], Y[i]) = (x, y); Become(i, AirState.Landed); return; }
        }
        else if (Order[i] == OrderKind.ForceFire && _fireAt[i] >= 0) (goalX, goalY, straight) = (Map.CentreX(_fireAt[i]), Map.CentreY(_fireAt[i]), true);
        else if (prey >= 0 && Alive[prey] && Ammo[i] > 0)
        {
            int there = KnownPlace(i, prey);
            (goalX, goalY, straight) = Shows(i, prey) ? (X[prey], Y[prey], true) : (Map.CentreX(there), Map.CentreY(there), true);
        }
        else if (Order[i] != OrderKind.None && _goal[i] >= 0) (goalX, goalY) = (Map.CentreX(_goal[i]), Map.CentreY(_goal[i]));
        else
        {
            // Round and round the place it watches.
            if (_guard[i] < 0) _guard[i] = field >= 0 ? CellOf(field) : CellOf(i);
            long cx = X[i] - Map.CentreX(_guard[i]), cy = Y[i] - Map.CentreY(_guard[i]), far = Math.Max(1, Numbers.Sqrt(cx * cx + cy * cy));
            (goalX, goalY) = (Map.CentreX(_guard[i]) + (cx * 800 - cy * 600) * Circle / (far * 1000), Map.CentreY(_guard[i]) + (cy * 800 + cx * 600) * Circle / (far * 1000));
        }
        long dx = goalX - X[i], dy = goalY - Y[i], square = dx * dx + dy * dy;
        // After an attack it flies on before it turns, or it would circle around its target for ever.
        bool passed = straight && dx * FaceX[i] + dy * FaceY[i] < 0 && square < (long)Overshoot * Overshoot;
        if (!passed) Bank(i, (int)dx, (int)dy, TypeOf(i).Turn * turn / 1000);
        int aside = Air[i] == AirState.Flying && _jets.Count > 1 ? SlipsAside(i, speed) : 0;
        X[i] = Math.Clamp(X[i] + (FaceX[i] * speed - FaceY[i] * aside) / 1000, 0, Map.Wide * Map.CellSize - 1);
        Y[i] = Math.Clamp(Y[i] + (FaceY[i] * speed + FaceX[i] * aside) / 1000, 0, Map.High * Map.CellSize - 1);
        // At the edge of the map it has to turn.
        if (passed && (X[i] == 0 || Y[i] == 0 || X[i] == Map.Wide * Map.CellSize - 1 || Y[i] == Map.High * Map.CellSize - 1)) Bank(i, (int)dx, (int)dy, TypeOf(i).Turn * 2);
        (_wayX[i], _wayY[i], _moved[i]) = (X[i] - oldX, Y[i] - oldY, true);
    }

    private void Bank(int i, int dx, int dy, int turn)
    {
        int distance = Numbers.Sqrt((long)dx * dx + (long)dy * dy);
        if (distance == 0) return;
        long wayX = dx * 1000L / distance, wayY = dy * 1000L / distance;
        long side = FaceX[i] * wayY - FaceY[i] * wayX, front = FaceX[i] * wayX + FaceY[i] * wayY;
        if (front > 0 && Math.Abs(side) <= turn * 1000L) { (FaceX[i], FaceY[i]) = ((int)wayX, (int)wayY); return; }
        int direction = side >= 0 ? 1 : -1, x = FaceX[i] - direction * FaceY[i] * turn / 1000, y = FaceY[i] + direction * FaceX[i] * turn / 1000, length = Math.Max(1, Numbers.Sqrt((long)x * x + (long)y * y));
        (FaceX[i], FaceY[i]) = (x * 1000 / length, y * 1000 / length);
    }

    /// <summary>A jet drops what it has on a place.</summary>
    private void BombPlace(int i)
    {
        int cell = _fireAt[i];
        Weapon gun = TypeOf(i).Guns[0];
        if (cell < 0) return;
        if (_reload[i] > 0 || !Near(i, cell, RangeOf(i)) || !CanFire(i, gun)) return;
        if (_firing[i] == 0) _firing[i] = Tick;
        if (KeepEvents) Events.Add(new Event(EventKind.GroundShot, i, gun.Index, Map.CentreX(cell), Map.CentreY(cell)));
        Launch(i, gun, -1, Map.CentreX(cell), Map.CentreY(cell));
        if (TypeOf(i).Ammo > 0 && Ammo[i] == 0) { Halt(i); NextWaypoint(i); } // one sortie for one order
    }

    /// <summary>Aircraft that stand on a field burn with it, by the hand of the same player.</summary>
    private void BurnPads(int field, int by)
    {
        int id = IdOf(field);
        for (int i = 0; i < Count; i++)
            if (Alive[i] && _field[i] == id && Air[i] == AirState.Landed && TypeOf(i).NeedsPad) { CountLoss(LostInBattle, i); Destroy(i, EventKind.Destroyed, by); }
    }
}
