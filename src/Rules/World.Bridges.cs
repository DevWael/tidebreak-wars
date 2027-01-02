namespace TidebreakWars.Rules;

// Bridges have health: shells break them, and engineers build them up again.
public sealed partial class World
{
    /// <summary>Hit points of a bridge.</summary>
    public const int BridgeHealth = 6000;
    /// <summary>A broken bridge carries again when this much of it is repaired, in percent.</summary>
    public const int BridgeCarries = 50;
    private const int StrayFire = 15;               // percent of its harm that a shot does to a bridge when it was aimed at somebody on it or near it

    /// <summary>What is left of each bridge of the map, in 1/100 of a hit point.</summary>
    public readonly int[] Bridges;
    private readonly int _wall;                     // a building: what harms it harms a bridge, and a wall

    /// <summary>The bridge that a crew works at when it stands at a place with nothing else to do, or -1.</summary>
    public int BridgeNear(int x, int y, int reach)
    {
        int best = -1;
        for (int n = 0; n < Bridges.Length; n++)
            if (Bridges[n] < BridgeHealth * 100 && Map.Bridges[n].FarFrom(x, y) is var far && far < reach) (best, reach) = (n, far);
        return best;
    }

    /// <summary>Takes health from a bridge, in 1/100 of a hit point. All that can break a bridge comes through here.</summary>
    public void HurtBridge(int bridge, long harm)
    {
        if (Bridges[bridge] <= 0 || harm <= 0) return;
        Bridges[bridge] = (int)Math.Max(0, Bridges[bridge] - harm);
        if (Bridges[bridge] == 0 && Map.Bridges[bridge].Stands) Break(bridge);
    }

    /// <summary>Does harm to every bridge that the blast of a shot reaches.</summary>
    /// <param name="reach">Of the blast, in mm. Its harm falls to a quarter at the edge.</param>
    /// <param name="harm">In 1/100 of a hit point.</param>
    public void HurtBridges(int x, int y, int reach, long harm)
    {
        for (int n = 0; n < Bridges.Length; n++)
        {
            int far = Map.Bridges[n].FarFrom(x, y);
            if (far <= reach) HurtBridge(n, harm * (1000 - 750L * far / Math.Max(1, reach)) / 1000);
        }
    }

    private void StrikeBridges(Shot shot, Weapon gun)
    {
        if (Bridges.Length == 0) return;
        long harm = (long)Types.Harm(gun, _wall) * shot.Power / 100;
        HurtBridges(shot.ToX, shot.ToY, Math.Max(gun.Blast, 1), shot.Target >= 0 ? harm * StrayFire / 100 : harm);
    }

    /// <summary>The bridge falls, and whoever is on it goes down with it.</summary>
    private void Break(int bridge)
    {
        for (int i = 0; i < Count; i++)
        {
            if (!Alive[i] || Kind[i] is Mover.Air or Mover.Fixed or Mover.Ship || IsAboard(i) || Map.BridgeAt(CellOf(i)) != bridge) continue;
            CountLoss(LostToWater, i);
            Destroy(i, EventKind.Drowned);
        }
        Map.SetBridge(bridge, false);
        Reroute(bridge);
        NoteBridge(EventKind.BridgeDown, bridge);
    }

    /// <summary>Everybody who wanted to go over the bridge, or through the gap, looks for a new way.</summary>
    private void Reroute(int bridge)
    {
        for (int i = 0; i < Count; i++)
            if (Alive[i] && IsMoving(i) && Kind[i] != Mover.Air && _path[i].Exists(stop => Map.BridgeAt(stop.Cell) == bridge)) Request(i);
    }

    /// <summary>Everybody whose way leads over some cells looks for a new one: the ground there has changed.</summary>
    internal void LookForWays(HashSet<int> cells)
    {
        for (int i = 0; i < Count; i++)
            if (Alive[i] && IsMoving(i) && Kind[i] != Mover.Air && _path[i].Exists(stop => cells.Contains(stop.Cell))) Request(i);
    }

    private void RepairBridge(int i, int bridge)
    {
        _lastSeen[i] = Tick;
        if (Tick % WorkEvery != 0) return;
        Bridges[bridge] = Math.Min(BridgeHealth * 100, Bridges[bridge] + 2 * CrewRepairs * 100 * WorkEvery / Tide.TicksPerSecond * FiguresOf(i) / TypeOf(i).Figures);
        if (Map.Bridges[bridge].Stands || Bridges[bridge] < BridgeHealth * BridgeCarries) return;
        // Not over the head of a ship that sails through.
        for (int other = 0; other < Count; other++) if (Alive[other] && Kind[other] == Mover.Ship && Map.Bridges[bridge].FarFrom(X[other], Y[other]) < TypeOf(other).Reach + 2000) return;
        Map.SetBridge(bridge, true);
        Reroute(bridge);
        NoteBridge(EventKind.BridgeUp, bridge);
    }

    /// <summary>A crew with nothing else to do goes to a bridge near by and builds it up.</summary>
    private bool ServesBridge(int i)
    {
        int post = _guard[i] >= 0 ? _guard[i] : CellOf(i), bridge = BridgeNear(Map.CentreX(post), Map.CentreY(post), CrewLooks);
        if (bridge < 0) return false;
        Bridge at = Map.Bridges[bridge];
        if (at.FarFrom(X[i], Y[i]) < 7000) { if (!IsMoving(i)) RepairBridge(i, bridge); return true; }
        if ((Tick + i) % 20 != 0 || _queued[i] || _step[i] >= 0) return true;
        // To the end that is nearer.
        int from = Map.CellAt(at.Plan.From[0], at.Plan.From[1]), to = Map.CellAt(at.Plan.To[0], at.Plan.To[1]), end = Distance(i, from) <= Distance(i, to) ? from : to;
        int place = FiringPlace(i, end, reach: 6000);
        if (place < 0 || !CanStand(i, place, Numbers.Sqrt(Distance(i, place)) / SpeedOf(i))) return false;
        if (_guard[i] < 0) _guard[i] = CellOf(i);
        _lastSeen[i] = Tick;
        Step(i, place);
        return true;
    }

    private void NoteBridge(EventKind kind, int bridge)
    {
        BridgePlan plan = Map.Bridges[bridge].Plan;
        if (KeepEvents) Events.Add(new Event(kind, -1, bridge, (plan.From[0] + plan.To[0]) / 2, (plan.From[1] + plan.To[1]) / 2));
    }
}
