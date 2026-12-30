namespace TidebreakWars.Rules;

// What the match needs to lead a unit out of a danger, or home to be repaired: see Match.Care.cs.
public sealed partial class World
{
    /// <summary>Whether a unit may drive home by itself when it is badly hurt. The player switches it, SetCare.</summary>
    public readonly bool[] Cares;
    private readonly int[] _away;                   // the tick until which it does not go back to the place that it had to leave
    private readonly int[] _mendFrom;               // where it left its post to be repaired, plus one; -1: it was on an attack and stays at home; 0: it is not gone for that

    /// <summary>What it had in mind to do by itself is over: there is a new order, or a new master.</summary>
    private void ForgetPlans(int i) => _host[i] = _calm[i] = _lane[i] = _laneAt[i] = _sally[i] = _away[i] = _aside[i] = _asksAgain[i] = _mendFrom[i] = 0;

    private bool StaysPut(int i) => Locked[i] && !_ownLock[i] || Stances[i] == Stance.HoldGround || _landsAt[i] != 0 || _stunned[i] || IsMasked(i);

    /// <summary>Nothing to do, no orders that wait, and free to move.</summary>
    internal bool MayStepOut(int i) => Tick >= _busyUntil[i] && Order[i] == OrderKind.None && _plan[i].Count == 0 && !HasStanding(i) && !StaysPut(i) && !TypeOf(i).Jet && !_queued[i] && !(_onSally[i] && _step[i] >= 0) && Has(i, Wit.StepsOut);

    /// <summary>Leaves its post for a place until a tick, and then goes back.</summary>
    internal void StepOut(int i, int place, int until)
    {
        if (_guard[i] < 0) _guard[i] = CellOf(i);
        Unlock(i);
        Step(i, Kind[i] == Mover.Air ? place : FreePlace(i, Player[i], Kind[i], place, Map.Region(Kind[i], CellOf(i))));
        _sally[i] = _away[i] = until;
        _onSally[i] = true;
    }

    internal bool IsGoneForRepairs(int i) => _mendFrom[i] != 0;

    internal bool MayGoForRepairs(int i) => Tick >= _asksAgain[i] && Tick >= _busyUntil[i] && !StaysPut(i) && !HasStanding(i) && _plan[i].Count == 0 && Order[i] is OrderKind.None or OrderKind.AttackMove && !IsCopy(i) && !IsCaught(i);

    /// <summary>A free place beside a building where a unit can be repaired, on the side where it comes from and not in front of the door; -1: it cannot go there.</summary>
    internal int RepairPlace(int i, int factory)
    {
        if (Kind[i] == Mover.Air) return CellOf(factory);
        int aside = (TypeOf(factory).Wide / 2 + 5) * (X[i] < X[factory] ? -1 : 1), cell = CellOf(factory), x = Math.Clamp(cell % Map.Width + aside, 0, Map.Width - 1);
        return FreePlace(i, Player[i], Kind[i], cell / Map.Width * Map.Width + x, Map.Region(Kind[i], CellOf(i)), most: 8);
    }

    internal void GoForRepairs(int i, int place)
    {
        int post = Order[i] == OrderKind.AttackMove ? -1 : (_guard[i] >= 0 ? _guard[i] : CellOf(i)) + 1;
        StartAfresh(i, true);
        Halt(i);
        Go(i, OrderKind.Move, place);
        if (Order[i] == OrderKind.Move) _mendFrom[i] = post;
        _asksAgain[i] = Tick + 20 * Tide.TicksPerSecond; // when that comes to nothing, it does not try again at once
    }

    /// <summary>It stands somewhere with nothing to do, and has not asked in vain a moment ago.</summary>
    internal bool IsIdle(int i) => Order[i] == OrderKind.None && !IsMoving(i) && !_queued[i] && Tick >= _asksAgain[i];

    internal void BackFromRepairs(int i)
    {
        int post = _mendFrom[i] - 1;
        _mendFrom[i] = 0;
        if (post >= 0 && Order[i] == OrderKind.None && _plan[i].Count == 0 && !HasStanding(i) && !StaysPut(i)) Go(i, OrderKind.Move, post);
    }
}
