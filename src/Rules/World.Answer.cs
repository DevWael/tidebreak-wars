namespace TidebreakWars.Rules;

// Fire from where nobody can shoot back, and shots at a building near by. A unit that has nothing else to do goes to
// where it can hit the one who does it, when that is not far and its friends are strong enough for it. Otherwise it goes out of his
// reach, when that is near. It comes back to its post when it is quiet again. Hold Ground stays, as always.
public sealed partial class World
{
    private const int Sally = 15 * Tide.TicksPerSecond; // how long it may stay away after the last shot
    private const int Recent = 3 * Tide.TicksPerSecond; // a hit that somebody still has to answer
    private const int NearHome = 60_000, AroundHome = 100_000; // mm: from the walls of a building to those who help it
    private const int StepsAside = 45_000;              // mm: the most it goes to get out of a reach

    private readonly int[] _aside;                      // the tick in which it last stepped out of a reach, or 0
    private readonly int[] _asksAgain;                  // it does not look for a place before this tick
    private readonly int[] _sally;                      // the tick until which it may be further from its post than its stance allows
    private readonly List<int>[] _alarms;               // of each side: the buildings that were hit a moment ago, found anew twice a second

    private void FindAlarms()
    {
        if (Tick % MindEvery != 0) return;
        foreach (List<int> alarms in _alarms) alarms.Clear();
        for (int i = 0; i < Count; i++)
            if (Alive[i] && Kind[i] == Mover.Fixed && Tick - _lastHit[i] < Recent && _attacker[i] >= 0 && !IsCopy(i)) _alarms[Team[i]].Add(i);
    }

    /// <summary>How far a unit goes from its post, or from the walls of the building that it helps, to answer.</summary>
    private int SallyLeash(int i) => Stances[i] == Stance.Aggressive ? 110_000 : 60_000;

    /// <summary>Answers a shot that nothing else has answered. Returns true while the unit is busy with that.</summary>
    private bool Answer(int i)
    {
        if (Order[i] != OrderKind.None || Stances[i] is not (Stance.Guard or Stance.Aggressive) || HasStanding(i) || Locked[i] && !_ownLock[i] || Tick < _busyUntil[i]) return false;
        if (_step[i] >= 0 && Tick < _sally[i] && _onSally[i]) return true;
        if (Aim[i] >= 0) return false;
        if ((Tick + _beat[i]) % 20 >= MindEvery || _queued[i] || Tick < _asksAgain[i] || Tick < _away[i]) return false; // once a second is enough
        int enemy = -1, friend = -1;
        if (Has(i, Wit.Answers) && Tick - _lastHit[i] < Recent && _attacker[i] is >= 0 and var who && Shows(i, who)) enemy = who;
        else if (Has(i, Wit.Helps) && TypeOf(i).Damage > 0) (friend, enemy) = Calls(i);
        if (enemy < 0 || InRange(i, enemy)) return false;
        int post = _guard[i] >= 0 ? _guard[i] : CellOf(i);
        if (ReachOf(i, enemy) > 0 && !IsUnder(enemy))
        {
            int place = FiringPlace(i, KnownPlace(i, enemy), reach: ReachAt(i, enemy), free: true);
            if (place >= 0 && Within(place) && Dares(i, place) && CanStand(i, place, Numbers.Sqrt(Distance(i, place)) / SpeedOf(i))) return Go(place, Sally);
            _asksAgain[i] = Tick + 3 * Tide.TicksPerSecond; // that look is a long one
        }
        if (friend >= 0) return false;
        int reach = ReachOf(enemy, i), far = Numbers.Sqrt(DistanceBetween(i, enemy)), past = reach + 6000 - far;
        if (reach == 0 || past > StepsAside) return false;
        // The same again and again: it stays away longer.
        int aside = Aside(i, enemy, Math.Max(8000, past));
        if (aside < 0 || !Within(aside)) return false;
        bool again = _aside[i] > 0 && Tick - _aside[i] < 90 * Tide.TicksPerSecond;
        _aside[i] = Tick;
        return Go(aside, again ? 4 * Sally : Sally);

        bool Within(int place) => !Beyond(post, Map.CentreX(place), Map.CentreY(place), SallyLeash(i)) || friend >= 0 && DistanceTo(friend, Map.CentreX(place), Map.CentreY(place)) < SallyLeash(i);

        bool Go(int place, int time)
        {
            if (place == CellOf(i)) return false;
            _guard[i] = post;
            _sally[i] = Tick + time;
            Unlock(i);
            Step(i, place);
            _onSally[i] = true;
            return true;
        }
    }

    private readonly bool[] _onSally;                   // the step that it takes is an answer

    /// <summary>The nearest building that is shot at, and by whom. A unit that is shot at close by counts already in LookAround.</summary>
    private (int Friend, int Enemy) Calls(int i)
    {
        int post = _guard[i] >= 0 ? _guard[i] : CellOf(i), px = Map.CentreX(post), py = Map.CentreY(post), best = -1, near = Has(i, Wit.HelpsFar) ? AroundHome : NearHome;
        long nearest = long.MaxValue;
        foreach (int friend in _alarms[Team[i]])
        {
            if (friend == i || !Alive[friend] || _attacker[friend] is not (>= 0 and var enemy) || !Shows(i, enemy) || Types.GunFor(Type[i], Body(enemy)) is not { } gun || TypeOf(i).Dives > 0 && KeepsHidden(i, gun)) continue;
            long far = DistanceTo(friend, px, py);
            if (far <= near && far < nearest) (nearest, best) = (far, friend);
        }
        return best < 0 ? (-1, -1) : (best, _attacker[best]);
    }

    /// <summary>Whether those who stand around a unit are strong enough for those who stand around an enemy.</summary>
    private bool Dares(int i, int place)
    {
        long friends = 0, foes = 0;
        int x = Map.CentreX(place), y = Map.CentreY(place);
        for (int other = 0; other < Count; other++) if (Alive[other] && Team[other] == Team[i] && Kind[other] != Mover.Fixed && DistanceBetween(i, other) < 60_000L * 60_000) friends += Strength(other);
        foreach (int other in InSight(Team[i]))
        {
            if (Alive[other] && Team[other] != Team[i])
            {
                long dx = X[other] - x, dy = Y[other] - y, reach = ReachOf(other, i) + 10_000;
                if (reach > 10_000 && dx * dx + dy * dy < reach * reach) foes += Strength(other);
            }
        }
        return friends * (Stances[i] == Stance.Aggressive ? 130 : 100) >= foes * 100;
    }

    /// <summary>The place nearest to straight away from an enemy that is out of his reach, or -1.</summary>
    private int Aside(int i, int enemy, int far)
    {
        long dx = X[i] - X[enemy], dy = Y[i] - Y[enemy], best = 0;
        int place = -1;
        for (int n = 0; n < 16; n++)
        {
            int way = IsTurned(i) ? (Map.Plan.Facing ? 8 - n & 15 : n + 8 & 15) : n;
            long along = dx * WayX[way] + dy * WayY[way];
            if (along <= best) continue;
            int x = X[i] + WayX[way] * (far / 1000), y = Y[i] + WayY[way] * (far / 1000);
            if (x < 2000 || y < 2000 || x >= (Map.Wide - 1) * Map.CellSize || y >= (Map.High - 1) * Map.CellSize) continue;
            int cell = Map.CellAt(x, y);
            if (Kind[i] != Mover.Air && Map.Region(Kind[i], cell) != Map.Region(Kind[i], CellOf(i)) || !CanStand(i, cell, far / SpeedOf(i))) continue;
            (best, place) = (along, cell);
        }
        return place;
    }
}
