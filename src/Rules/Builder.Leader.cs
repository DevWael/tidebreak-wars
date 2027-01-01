namespace TidebreakWars.Rules;

// Whoever leads the others in the last battle of a war, at sea. He plays one level better than the war has come to, and his whole fleet came at the
// first high water: a person had lost the battle before he had seen a ship (docs/third-stranger.md). So a few ships come first and show where the
// danger is. The great fleet comes at the second high water at the earliest. In a war on Admiral nothing holds him back, and between computers neither.
public sealed partial class Builder
{
    private const int Visit = 3, VisitWorth = 4000;                     // ships that come first, and what they may cost together
    private const int Stoppable = 6, StoppableWorth = 8000;             // what three or four turrets or six ships stop
    private const int OneShipMoreEach = 3 * Minute;                     // so his fleet grows after that: who only waits has to lose in the end
    private const int ArmyAtFirst = 34;                                   // strength of all he has until then, and two more every minute after it
    private const int EarliestFleet = 12 * Minute, LatestFleet = 24 * Minute;

    /// <summary>For the match tool only: his fleet comes as before.</summary>
    internal static Func<Match, byte, bool>? Unled;

    /// <summary>What the war has come to, for whoever leads in its last battle against a person, or null. The others at his side play one level below it.</summary>
    private BotLevel? LastOf()
    {
        if (Unled?.Invoke(_match, _player) == true) return null;
        PlayerSetup[] all = _match.Setup.Players;
        if (_match.Setup.Leader != _player || !all.Any(p => p.Side != _side && p.Computer == null)) return null;
        BotLevel others = all.Where((p, n) => n != _player && p.Side == _side && p.Computer != null).Select(p => p.Computer!.Value).DefaultIfEmpty(BotLevel.Admiral).Min();
        return _level < BotLevel.Admiral ? BotLevel.Medium : others < BotLevel.Hard ? BotLevel.Hard : null;
    }

    /// <summary>When the sea is high for the second time. A sea that stands still or takes very long does not decide it.</summary>
    private int SecondHighWater => Map.Clock.Still ? EarliestFleet : Math.Clamp(Map.Clock.TicksUntil(TidePhase.Flood, 0) + Map.Clock.Cycle, EarliestFleet, LatestFleet);

    /// <summary>How many ships with guns for the land he may have, and what they may cost together.</summary>
    internal (int Ships, int Worth) FleetAllowed
    {
        get
        {
            if (LastOf() is not { } war) return (int.MaxValue, int.MaxValue);
            int after = _world.Tick - (SecondHighWater - Minute);       // they set out a little before
            if (after < 0) return war == BotLevel.Hard ? (Stoppable, StoppableWorth) : (Visit, VisitWorth);
            if (war == BotLevel.Hard) return (int.MaxValue, int.MaxValue);
            int more = after / OneShipMoreEach;
            return (Stoppable + more, StoppableWorth + more * StoppableWorth / Stoppable);
        }
    }

    /// <summary>The strength of his whole army at most. What he does not spend on ships would come over land instead, and the person falls all the same.</summary>
    private int MostOfLeader
    {
        get
        {
            if (LastOf() is not { } war || war == BotLevel.Hard) return int.MaxValue;
            return ArmyAtFirst + Math.Max(0, _world.Tick - (SecondHighWater - Minute)) / Minute * 2;
        }
    }

    /// <summary>Whether one more ship is more than he may have now.</summary>
    private bool IsFleetFull(UnitType unit)
    {
        (int ships, int worth) = FleetAllowed;
        if (ships == int.MaxValue || !HitsGround(unit)) return false;
        int[] own = [.. _mine.Where(i => IsOfFleet(i) && HitsGround(_world.TypeOf(i)))];
        UnitType[] coming = [.. Me.Queue.Select(j => _world.Types[j.Type]).Where(t => t is { Mover: Mover.Ship, Dives: 0, Seats: 0 } && HitsGround(t))];
        // What he has ordered in this moment is not in the queue yet: a rich one orders several at once.
        (int just, int costs) = (0, 0);
        for (int t = 0; t < _ordered.Length; t++)
            if (_ordered[t] > 0 && _world.Types[t] is { Mover: Mover.Ship, Dives: 0, Seats: 0 } ship && HitsGround(ship)) (just, costs) = (just + _ordered[t], costs + _ordered[t] * ship.Cost);
        return own.Length + coming.Length + just >= ships || own.Sum(i => _world.TypeOf(i).Cost) + coming.Sum(t => t.Cost) + costs + unit.Cost > worth;
    }

    /// <summary>Whether two or three ships go for a visit: nobody waits for more of them, for more are not allowed.</summary>
    private bool IsVisit(int ready, int size, int danger) => FleetAllowed.Ships == Visit && ready >= 2 && size * 10 >= danger * 6;

    // ---- His ally on the other side ----

    /// <summary>The buildings that he guards against ships: his own, and in the last battle those of the person at whose side he stands too.</summary>
    private List<int> Guarded()
    {
        if (!IsComrade) return _buildings;
        List<int> all = [.. _buildings];
        for (int i = 0; i < _world.Count; i++)
            if (_world.Alive[i] && _world.Team[i] == _side && _world.Player[i] < _match.Setup.Players.Length && _match.Setup.Players[_world.Player[i]].Computer == null && _world.TypeOf(i).IsBuilding) all.Add(i);
        return all;
    }

    private bool IsComrade => _match.Setup.Leader >= 0 && _match.Setup.Players[_match.Setup.Leader].Side != _side && _match.Setup.Players[_player].Computer != null;
}
