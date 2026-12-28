namespace TidebreakWars.Rules;

// Aircraft that carry small ones on their back. The small ones are jets whose field is the big one: they rise when somebody comes
// near it, make their runs, come back to load, and stand on its deck while it flies on. They take no orders, count for nothing
// in an army, and fall when their mother is lost. A lost one is made anew after a while.
public sealed partial class World
{
    private const int HatchTicks = 11 * Tide.TicksPerSecond, OrphanFlies = 5 * Tide.TicksPerSecond;
    private readonly int[] _mother;                         // of a small one: the id of who carries it, plus 1, or 0
    private readonly int[] _hatch;                          // of a mother: the tick of the next one. Of a small one without a mother: when it falls
    private bool _hasBroods;

    /// <summary>One of those that a larger one carries: it takes no orders.</summary>
    public bool IsYoung(int i) => _mother[i] != 0;
    /// <summary>Who carries it, or -1.</summary>
    public int MotherOf(int i) => _mother[i] == 0 ? -1 : SlotOf(_mother[i] - 1);
    /// <summary>How many of its small ones there are now.</summary>
    public int YoungOf(int mother)
    {
        int young = 0, id = IdOf(mother) + 1;
        for (int i = 0; i < Count; i++) if (_mother[i] == id && Alive[i]) young++;
        return young;
    }

    /// <summary>It has somebody to shoot at, or its small ones have.</summary>
    internal bool IsFighting(int i)
    {
        if (Aim[i] >= 0) return true;
        if (TypeOf(i).Brood < 0) return false;
        for (int young = 0; young < Count; young++) if (Alive[young] && MotherOf(young) == i && (Aim[young] >= 0 || Air[young] == AirState.Flying)) return true;
        return false;
    }

    /// <summary>The place of a small one on its mother: one behind the other on a long deck, and beside each other on broad wings.</summary>
    private (int X, int Y) DeckPlace(int i, int mother)
    {
        int side = _pad[i] % 2 == 0 ? -1 : 1, pair = _pad[i] / 2;
        (int right, int ahead) = TypeOf(mother).Hull.Length > 1 ? (side * 2900, 3600 - pair * 6400) : (side * (4300 + pair * 3300), -400 - pair * 900);
        // Her wings can reach over the edge of the map.
        return (Math.Clamp(X[mother] + (FaceX[mother] * ahead + FaceY[mother] * right) / 1000, 0, Map.Wide * Map.CellSize - 1), Math.Clamp(Y[mother] + (FaceY[mother] * ahead - FaceX[mother] * right) / 1000, 0, Map.High * Map.CellSize - 1));
    }

    private void RunBroods()
    {
        if (!_hasBroods || Tick % WorkEvery != 0) return;
        for (int i = 0; i < Count; i++)
        {
            if (!Alive[i]) continue;
            if (TypeOf(i).Brood >= 0)
            {
                bool first = _hatch[i] == 0;                // it comes with all of them
                int missing = TypeOf(i).BroodSize - YoungOf(i);
                if (missing == 0) { _hatch[i] = Tick + HatchTicks; continue; }
                if (!first && Tick < _hatch[i]) continue;
                for (int n = 0; n < (first ? missing : 1); n++) if (!Hatch(i)) break;
                _hatch[i] = Tick + HatchTicks;
            }
            else if (_mother[i] != 0 && MotherOf(i) < 0)
            {
                if (_hatch[i] == 0) _hatch[i] = Tick + OrphanFlies + _beat[i] % 50;
                else if (Tick >= _hatch[i]) Destroy(i, EventKind.Destroyed);
            }
        }
    }

    private bool Hatch(int mother)
    {
        int id = IdOf(mother), taken = 0;
        for (int other = 0; other < Count; other++) if (_mother[other] == id + 1 && Alive[other]) taken |= 1 << _pad[other];
        int young = Add(TypeOf(mother).Brood, Player[mother], CellOf(mother), quietly: true);
        if (young < 0) return false;
        byte pad = 0;
        while ((taken & 1 << pad) != 0) pad++;
        (_mother[young], _field[young], _pad[young], Stances[young]) = (id + 1, id, pad, Stance.Guard);
        Become(young, AirState.Landed);
        (X[young], Y[young]) = DeckPlace(young, mother);
        (FaceX[young], FaceY[young]) = (FaceX[mother], FaceY[mother]);
        return true;
    }

    /// <summary>Those that stand on it go down with it.</summary>
    private void LoseBrood(int mother, EventKind how, int by)
    {
        int id = IdOf(mother) + 1;
        for (int i = 0; i < Count; i++) if (_mother[i] == id && Alive[i] && Air[i] == AirState.Landed) Destroy(i, how, by);
    }

    /// <summary>Whether its small ones can do something about somebody.</summary>
    private bool SendsAt(int i, int enemy) => TypeOf(i).Brood is >= 0 and var young && Team[i] != Team[enemy] && Types.Blow(young, Body(enemy)) > 0;

    /// <summary>What a small one flies at: what its mother was sent for, or the best near her. They spread over several.</summary>
    private int PreyForMother(int i)
    {
        int mother = MotherOf(i);
        if (mother < 0 || Ammo[i] == 0 || Stances[mother] == Stance.HoldFire && Order[mother] != OrderKind.Attack || _stunned[mother]) return -1;
        long reach = Square(TypeOf(mother).BroodReach), most = 0;
        if (Order[mother] == OrderKind.Attack && _target[mother] is >= 0 and var wanted && Shows(i, wanted) && Blow(i, wanted) > 0 && DistanceBetween(mother, wanted) < reach * 3 / 2) return wanted;
        int best = -1;
        for (int enemy = 0; enemy < Count; enemy++)
        {
            if (!Alive[enemy] || Team[enemy] == Team[i] || DistanceBetween(mother, enemy) >= reach || !Shows(i, enemy) || Blow(i, enemy) == 0) continue;
            int others = 0;
            for (int n = 0; n < Count; n++) if (_mother[n] == _mother[i] && n != i && Alive[n] && _work[n] == enemy + 1) others++;
            long worth = Prize(i, enemy) * TypeOf(i).Prefers[(int)Types[Body(enemy)].Armour] * (ReachOf(enemy, mother) > 0 ? 3 : 2) / (30 + Numbers.Sqrt(DistanceBetween(i, enemy)) / 1000) / (2 + others);
            if (_work[i] == enemy + 1) worth = worth * 3 / 2;
            if (worth > most) (most, best) = (worth, enemy);
        }
        return best;
    }

    /// <summary>A mother stays as far from the enemy as her small ones can fly, and goes back from what reaches her.</summary>
    private void KeepOff(int i)
    {
        long nearest = Square(TypeOf(i).BroodReach * 85L / 100);
        int foe = -1, danger = -1;
        for (int n = 0; n < _seenCount; n++)
        {
            long far = DistanceBetween(i, _seen[n]);
            if (_threat[n] > 0 && far < Square(_theirReach[n] + 8000)) danger = _seen[n];
        }
        for (int enemy = 0; enemy < Count; enemy++)
            if (Alive[enemy] && Team[enemy] != Team[i] && DistanceBetween(i, enemy) is var far && far < nearest && SendsAt(i, enemy) && Shows(i, enemy)) (nearest, foe) = (far, enemy);
        if (danger >= 0 && Stances[i] is not (Stance.HoldGround or Stance.HoldFire) && Order[i] is OrderKind.None or OrderKind.AttackMove)
        {
            if (_step[i] >= 0 && IsMoving(i)) return;
            long dx = X[i] - X[danger], dy = Y[i] - Y[danger], far = Math.Max(1, Numbers.Sqrt(dx * dx + dy * dy));
            int x = (int)Math.Clamp(X[i] + dx * 24_000 / far, 2000, (Map.Wide - 1) * Map.CellSize), y = (int)Math.Clamp(Y[i] + dy * 24_000 / far, 2000, (Map.High - 1) * Map.CellSize);
            if (Order[i] == OrderKind.None && _guard[i] < 0) _guard[i] = CellOf(i);
            Step(i, Map.CellAt(x, y));
            return;
        }
        if (foe < 0) { CarryOn(i); return; }
        (_lastSeen[i], _fought[i]) = (Tick, Tick);
        if (Order[i] == OrderKind.AttackMove) { if (_step[i] >= 0) StopStep(i); else Wait(i); }
    }
}
