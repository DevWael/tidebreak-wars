namespace TidebreakWars.Rules;

// What the match needs to lead a unit out of a danger, or home to be repaired: see Match.Care.cs.
public sealed partial class World
{
    /// <summary>Whether a unit may drive home by itself when it is badly hurt. The player switches it, SetCare.</summary>
    public readonly bool[] Cares;
    private readonly int[] _mendFrom;               // where it left its post to be repaired, plus one; -1: it was on an attack and stays at home; 0: it is not gone for that

    private bool StaysPut(int i) => Locked[i] && !_ownLock[i] || Stances[i] == Stance.HoldGround || _landsAt[i] != 0 || _stunned[i];

    /// <summary>Nothing to do, no orders that wait, and free to move.</summary>
    internal bool MayStepOut(int i) => Order[i] == OrderKind.None && _plan[i].Count == 0 && !HasStanding(i) && !StaysPut(i) && !TypeOf(i).Jet && !_queued[i] && !(_onSally[i] && _step[i] >= 0) && Has(i, Wit.StepsOut);

    /// <summary>Leaves its post for a place until a tick, and then goes back.</summary>
    internal void StepOut(int i, int place, int until)
    {
        if (_guard[i] < 0) _guard[i] = CellOf(i);
        Unlock(i);
        Step(i, Kind[i] == Mover.Air ? place : FreePlace(i, Player[i], Kind[i], place, Map.Region(Kind[i], CellOf(i))));
        _sally[i] = until;
        _onSally[i] = true;
    }

    internal bool IsGoneForRepairs(int i) => _mendFrom[i] != 0;

    internal bool MayGoForRepairs(int i) => !StaysPut(i) && !HasStanding(i) && _plan[i].Count == 0 && Order[i] is OrderKind.None or OrderKind.AttackMove && !IsCopy(i) && !IsCaught(i);

    internal void GoForRepairs(int i, int place)
    {
        int post = Order[i] == OrderKind.AttackMove ? -1 : (_guard[i] >= 0 ? _guard[i] : CellOf(i)) + 1;
        StartAfresh(i, true);
        Halt(i);
        Go(i, OrderKind.Move, place);
        if (Order[i] == OrderKind.Move) _mendFrom[i] = post;
    }

    internal void BackFromRepairs(int i)
    {
        int post = _mendFrom[i] - 1;
        _mendFrom[i] = 0;
        if (post >= 0 && Order[i] == OrderKind.None) Go(i, OrderKind.Move, post);
    }
}
