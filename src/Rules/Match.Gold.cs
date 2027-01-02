namespace TidebreakWars.Rules;

/// <summary>What a gold truck does. Told: the player has sent it somewhere, and it goes on by itself a little later. Rests: it was told to stop.</summary>
public enum TruckJob : byte { Idle, ToGold, Digging, Home, Unloading, Told, Rests }

/// <summary>A gold truck.</summary>
/// <param name="Unit">Its id.</param>
/// <param name="Load">The gold in it, in brine-fire.</param>
/// <param name="Field">The field it goes to or stands in, or -1.</param>
/// <param name="Wanted">The field that the player has chosen for it, or -1.</param>
/// <param name="Since">The tick in which this job began.</param>
/// <param name="Asked">The tick in which it got its last order to drive.</param>
/// <param name="Shy">Until when it stays at home after it was shot at.</param>
public readonly record struct Truck(int Unit, TruckJob Job, int Load = 0, int Field = -1, int Wanted = -1, int Since = 0, int Asked = 0, int Shy = 0);

// Gold: the fields, the trucks that fetch it by themselves, and the refineries where they unload.
public sealed partial class Match
{
    private const int TruckEvery = 4;               // ticks between two looks at each truck
    private const int DigRate = 25;                 // brine-fire a second
    private const int UnloadTicks = 4 * Tide.TicksPerSecond;
    private const int DockReach = 11_000;           // mm from the walls of a refinery: there a truck unloads
    private const int GoldGrowsEvery = 12 * Tide.TicksPerSecond;
    private const int Obeys = 8 * Tide.TicksPerSecond; // how long a truck that has done what the player said stands before it goes on by itself
    private const int AskAgain = 4 * Tide.TicksPerSecond;
    private const int ShyFor = 15 * Tide.TicksPerSecond, FieldShunned = 60 * Tide.TicksPerSecond, HitNews = 45 * Tide.TicksPerSecond;
    private const int AtHome = 120_000;             // mm from a refinery: a field there is beside the base
    private const int WorthATrip = 60;              // brine-fire: for less no truck drives out

    /// <summary>The gold of this match. Empty on maps for two, in a race for vents and with unlimited money.</summary>
    public GoldField[] Gold { get; private set; } = [];
    /// <summary>All gold trucks, the oldest first.</summary>
    public readonly List<Truck> Trucks = [];
    private int[] _shunned = [];                    // for each player and field: until when his trucks stay away
    private int[] _hitTold = [];                    // for each player: when he last heard that a truck was shot at
    /// <summary>Whether anything of gold and oil is in this match.</summary>
    public bool HasGold => HasBases && !Setup.UnlimitedMoney && Map.Plan.Starts.Length > 2;

    /// <summary>Whether gold lies there at all, now or later. Where the start places are islands no truck gets from one to the other, and then no field was laid.</summary>
    public bool HasFields => Gold.Length > 0;

    private static int DigRateOf(GoldField field) => field.Fresh ? DigRate * 3 : DigRate;

    private static bool IsOfGold(UnitType type) => type.Role is Role.GoldRefinery or Role.GoldTruck or Role.OilRefinery;

    private void LayGold()
    {
        if (!HasGold) return;
        Gold = GoldPlan.Lay(Map, Landmarks, [.. Enumerable.Range(0, Players.Length).Where(p => !IsRaider((byte)p)).Select(World.StartOf)], Setup.Seed, World.Sides);
        (_shunned, _hitTold) = (new int[Gold.Length * Players.Length], [.. Players.Select(_ => -HitNews)]);
    }

    /// <summary>How much a truck carries.</summary>
    public static int CapacityOf(UnitType type) => type.Holds;

    /// <summary>The truck of a unit, or null.</summary>
    public Truck? TruckOf(int slot) => Trucks.FindIndex(t => t.Unit == World.IdOf(slot)) is >= 0 and var n ? Trucks[n] : null;

    /// <summary>The number of the field at a cell, or -1.</summary>
    public int GoldAt(int cell)
    {
        for (int f = 0; f < Gold.Length; f++) if (!Gold[f].Asleep && Map.Between(Gold[f].Cell, cell) <= (long)Gold[f].Radius * Gold[f].Radius) return f;
        return -1;
    }

    /// <summary>Whether a building would stand in the gold.</summary>
    private bool IsOnGold(UnitType building, int cell)
    {
        foreach (GoldField field in Gold)
        {
            if (field.Asleep) continue;
            long dx = Math.Max(0, Math.Abs(field.X - Map.MiddleX(building, cell)) - building.Wide * Map.CellSize / 2), dy = Math.Max(0, Math.Abs(field.Y - Map.MiddleY(building, cell)) - building.Deep * Map.CellSize / 2);
            if (dx * dx + dy * dy < (long)field.Radius * field.Radius) return true;
        }
        return false;
    }

    /// <summary>A gold refinery may stand a little outside of the circle when it is near gold there.</summary>
    private bool IsBesideGold(UnitType building, int cell)
    {
        if (building.Role != Role.GoldRefinery) return false;
        foreach (GoldField field in Gold) if (!field.Asleep && Map.Between(field.Cell, cell) < (long)(field.Radius + GoldReach) * (field.Radius + GoldReach)) return true;
        return false;
    }

    private const int GoldReach = 32_000, GoldBeyond = 60_000; // mm: this near to the edge of a field, and this much further than the circle

    private void RunGold()
    {
        if (Gold.Length == 0) return;
        int tick = World.Tick;
        if (tick > 0 && tick % GoldGrowsEvery == 0) foreach (GoldField field in Gold)
        {
            if (field.Asleep) continue;
            int more = field.Grows * GoldGrowsEvery / (60 * Tide.TicksPerSecond);
            field.Left = Math.Min(field.Full, field.Left + more);
            // Everybody knows that it grows, so nobody takes a field that he once saw empty for empty for ever.
            for (int side = 0; side < field.Seen.Length; side++) field.Seen[side] = Math.Min(field.Full, field.Seen[side] + more);
        }
        if (tick % Tide.TicksPerSecond == 0)
        {
            foreach (GoldField field in Gold) for (int side = 0; side < World.Views.Count; side++) if (World.Views[side].Sees(field.Cell)) field.Seen[side] = field.Left;
            for (int i = 0; i < World.Count; i++)
                if (World.Alive[i] && World.TypeOf(i).Role == Role.GoldTruck && !IsBaseless(World.Player[i]) && World.IdOf(i) is var id && Mission?.Units.Exists(u => u.Id == id) != true && !Trucks.Exists(t => t.Unit == id)) Trucks.Add(new Truck(id, TruckJob.Idle, Since: tick));
        }
        if (tick % TruckEvery != 0) return;
        for (int n = 0; n < Trucks.Count; n++) if (World.SlotOf(Trucks[n].Unit) is >= 0 and var slot) { Trucks[n] = Lead(Trucks[n], slot); TendGate(Trucks[n], slot); }
    }

    /// <summary>Lost trucks are forgotten only after their wrecks lie there: see GoldIn.</summary>
    private void ForgetTrucks()
    {
        for (int n = Trucks.Count - 1; n >= 0; n--) if (World.SlotOf(Trucks[n].Unit) < 0) Trucks.RemoveAt(n);
    }

    private Truck Lead(Truck truck, int slot)
    {
        int tick = World.Tick, player = World.Player[slot], cell = World.CellOf(slot);
        bool stands = World.Order[slot] == OrderKind.None && !World.IsMoving(slot);
        if (World.IsLifted(slot)) return truck with { Job = TruckJob.Idle, Field = -1, Since = tick, Asked = 0 }; // it hangs under an aircraft, and starts anew where it comes down
        if (World.IsStunned(slot)) return truck;
        // Shot at: home, whatever it was doing. There it waits until it is quiet.
        if (World.Quiet(slot) <= TruckEvery && truck.Job is TruckJob.ToGold or TruckJob.Digging or TruckJob.Idle)
        {
            if (truck.Field >= 0) _shunned[player * Gold.Length + truck.Field] = tick + FieldShunned;
            if (tick - _hitTold[player] >= HitNews) { _hitTold[player] = tick; Tell(EventKind.TruckHit, player, slot, World.X[slot], World.Y[slot]); }
            truck = truck with { Job = TruckJob.Home, Since = tick, Asked = 0, Field = -1, Shy = tick + ShyFor };
        }
        switch (truck.Job)
        {
            case TruckJob.Told:
                return !stands || World.Stances[slot] == Stance.HoldGround ? truck with { Since = tick } : tick - truck.Since < Obeys ? truck : truck with { Job = TruckJob.Idle, Since = tick };
            case TruckJob.Rests: return truck;
            case TruckJob.Idle:
                if (truck.Asked != JustSent && (tick < truck.Shy || World.HousedIn(slot) >= 0)) return truck;
                if (truck.Load >= CapacityOf(World.TypeOf(slot)) * 3 / 4) return truck with { Job = TruckJob.Home, Since = tick, Asked = 0 };
                if (tick < truck.Asked) return truck;
                if (ChooseField(truck, slot) is >= 0 and var field) return Send(truck with { Job = TruckJob.ToGold, Field = field, Since = tick }, slot, Gold[field].Cell);
                if (truck.Load >= WorthATrip) return truck with { Job = TruckJob.Home, Since = tick, Asked = 0 };
                return truck with { Asked = tick + AskAgain }; // here Asked is when it thinks again
            case TruckJob.ToGold:
                if (truck.Field < 0) return truck with { Job = TruckJob.Idle, Asked = 0 };
                GoldField goal = Gold[truck.Field];
                if (IsInDanger(goal.X, goal.Y)) return truck with { Job = TruckJob.Home, Field = -1, Since = tick, Asked = 0 };
                if (Within(slot, goal.X, goal.Y, goal.Radius)) { World.Give(new Command((byte)player, OrderKind.None, -1, -1, [truck.Unit])); return truck with { Job = TruckJob.Digging, Since = tick }; }
                if (goal.Seen[World.Team[slot]] < WorthATrip && World.Views[World.Team[slot]].Sees(goal.Cell) || !IsOpenFor(slot, goal, tick)) return truck with { Job = TruckJob.Idle, Field = -1, Asked = 0 };
                if (stands && tick - truck.Since > 60 * Tide.TicksPerSecond) { _shunned[player * Gold.Length + truck.Field] = tick + FieldShunned; return truck with { Job = TruckJob.Idle, Field = -1, Asked = 0 }; }
                return stands && tick - truck.Asked > AskAgain ? Send(truck, slot, goal.Cell) : truck;
            case TruckJob.Digging:
                GoldField here = Gold[truck.Field];
                if (IsInDanger(here.X, here.Y)) return truck with { Job = TruckJob.Home, Field = -1, Since = tick, Asked = 0 };
                int room = CapacityOf(World.TypeOf(slot)) - truck.Load, part = Math.Min(Math.Min(room, here.Left), DigRateOf(here) * TruckEvery / Tide.TicksPerSecond);
                if (!Within(slot, here.X, here.Y, here.Radius + 4000)) return truck with { Job = TruckJob.ToGold, Asked = 0 }; // somebody has pushed it away
                if (World.IsTrap(World.Team[slot], World.Type[slot], cell, tick + 5 * Tide.TicksPerSecond)) return truck with { Job = TruckJob.Home, Since = tick, Asked = 0 }; // the sea comes
                here.Left -= part;
                truck = truck with { Load = truck.Load + part };
                if (part >= room) return truck with { Job = TruckJob.Home, Since = tick, Asked = 0 };
                return here.Left > 0 ? truck : truck with { Job = TruckJob.Idle, Field = -1, Asked = 0 };
            case TruckJob.Home:
                int dock = NearestRefinery(slot);
                if (dock < 0)
                {
                    // Nowhere to unload. Under fire it drives to the base all the same.
                    if (stands && tick < truck.Shy && NearestBase(slot) is >= 0 and var hall && World.DistanceBetween(slot, hall) > 40_000) Send(truck, slot, DockOf(hall));
                    return truck with { Job = TruckJob.Idle, Asked = tick + AskAgain };
                }
                // Not on a slope: from there it would be sent aside before it has unloaded, again and again.
                if (IsAtWalls(slot, dock) && (Map.CanPark(World.Kind[slot], cell) || !Map.CanPark(World.Kind[slot], DockOf(dock))))
                {
                    if (truck.Load == 0) return truck with { Job = TruckJob.Idle, Since = tick, Asked = 0 };
                    World.Give(new Command((byte)player, OrderKind.None, -1, -1, [truck.Unit]));
                    return truck with { Job = TruckJob.Unloading, Since = tick };
                }
                return truck.Asked == 0 || stands && tick - truck.Asked > AskAgain ? Send(truck, slot, DockOf(dock)) : truck;
            case TruckJob.Unloading:
                if (NearestRefinery(slot) is var at && (at < 0 || !IsAtWalls(slot, at))) return truck with { Job = TruckJob.Home, Since = tick, Asked = 0 };
                if (tick - truck.Since < UnloadTicks) return truck;
                int amount = truck.Load * Players[player].Bonus.Income / 100;
                Players[player].Earn(amount, tick, Source.Gold);
                Tell(EventKind.GoldBrought, player, amount, World.X[slot], World.Y[slot]);
                return truck with { Job = TruckJob.Idle, Load = 0, Since = tick, Asked = 0 };
        }
        return truck;
    }

    /// <summary>Whether a truck is on its round. It stands still while it digs and unloads, but it is not idle.</summary>
    private bool IsHauling(int slot) => World.TypeOf(slot).Role == Role.GoldTruck && World.IdOf(slot) is var id && Trucks.Exists(t => t.Unit == id && t.Job is (TruckJob.ToGold or TruckJob.Digging or TruckJob.Home or TruckJob.Unloading));

    private Truck Send(Truck truck, int slot, int cell)
    {
        World.Give(new Command(World.Player[slot], OrderKind.Move, cell, -1, [truck.Unit], Cautious: true));
        return truck with { Asked = World.Tick };
    }

    private bool Within(int slot, int x, int y, long reach)
    {
        long dx = World.X[slot] - x, dy = World.Y[slot] - y;
        return dx * dx + dy * dy <= reach * reach;
    }

    /// <summary>In front of the gate of a refinery, or at another side of it when nobody can stand there: on a slope, at a cliff or before another building.</summary>
    private int DockOf(int refinery)
    {
        int middle = World.CellOf(refinery), south = Map.South(World.StartOf(World.Player[refinery])), region = Map.Region(Mover.Land, middle), x = middle % Map.Width, y = middle / Map.Width;
        int deep = World.TypeOf(refinery).Deep / 2 + 4, wide = World.TypeOf(refinery).Wide / 2 + 4;
        int gate = Math.Clamp(middle + south * deep * Map.Width, 0, Map.Cells - 1);
        if (Map.CanPark(Mover.Land, gate)) return gate;
        foreach ((int dx, int dy) in ((int, int)[])[(south * wide, 0), (-south * wide, 0), (0, -south * deep)])
            if (x + dx >= 0 && x + dx < Map.Width && y + dy >= 0 && y + dy < Map.Height && middle + dy * Map.Width + dx is var side && Map.CanPark(Mover.Land, side) && Map.Region(Mover.Land, side) == region) return side;
        return gate;
    }

    private bool IsAtWalls(int slot, int building)
    {
        long dx = Math.Max(0, Math.Abs(World.X[slot] - World.X[building]) - World.TypeOf(building).Wide * Map.CellSize / 2), dy = Math.Max(0, Math.Abs(World.Y[slot] - World.Y[building]) - World.TypeOf(building).Deep * Map.CellSize / 2);
        return dx * dx + dy * dy <= (long)DockReach * DockReach;
    }

    private int NearestRefinery(int slot) => NearestOf(Role.GoldRefinery, slot);
    private int NearestBase(int slot) => NearestOf(Role.Command, slot);

    private int NearestOf(Role role, int slot)
    {
        int best = -1;
        for (int i = 0; i < World.Count; i++)
            if (World.Alive[i] && World.Player[i] == World.Player[slot] && World.TypeOf(i).Role == role && !World.IsStopped(i) && (best < 0 || World.DistanceBetween(slot, i) < World.DistanceBetween(slot, best))) best = i;
        return best;
    }

    /// <summary>
    /// The field that brings most gold for the time that it takes, there and back, as far as the side knows. Where enemies with
    /// weapons were seen, or a truck was shot at a moment ago, none goes.
    /// </summary>
    private int ChooseField(Truck truck, int slot)
    {
        int refinery = NearestRefinery(slot), side = World.Team[slot], player = World.Player[slot], speed = World.SpeedOf(slot), room = CapacityOf(World.TypeOf(slot)) - truck.Load, best = -1;
        if (refinery < 0) return -1;
        // A person looks at his gold: for a field beside his base that is only unsafe for the moment his truck waits at home, instead of crossing the map alone.
        bool person = Setup.Players[player].Computer == null, waits = false;
        long most = 0, far = 0;
        for (int f = 0; f < Gold.Length; f++)
        {
            GoldField field = Gold[f];
            int claimed = 0;
            foreach (Truck other in Trucks) if (other.Field == f && other.Unit != truck.Unit && other.Job is TruckJob.ToGold or TruckJob.Digging && World.SlotOf(other.Unit) is >= 0 and var o && World.Team[o] == side) claimed += CapacityOf(World.TypeOf(o)) - other.Load;
            int amount = Math.Min(room, field.Seen[side] - claimed);
            if (amount < WorthATrip || !World.Views[side].Knows(field.Cell)) continue;
            if (Map.Region(Mover.Land, field.Cell) != Map.Region(Mover.Land, World.CellOf(slot))) continue;
            long there = Numbers.Sqrt(Square(World.X[slot] - field.X, World.Y[slot] - field.Y)), back = Numbers.Sqrt(Square(World.X[refinery] - field.X, World.Y[refinery] - field.Y));
            bool home = person && back < AtHome;
            int shunned = _shunned[player * Gold.Length + f] - (home ? FieldShunned - ShyFor : 0);
            if (World.Tick < shunned && f != truck.Wanted) { waits |= home; continue; }
            // The real way is about a third longer than the straight line.
            long time = (there + back) * 4 / 3 / speed + amount * Tide.TicksPerSecond / DigRateOf(field) + UnloadTicks;
            if (IsInDanger(field.X, field.Y) || !IsOpenFor(slot, field, World.Tick + (int)(there * 4 / 3 / speed)) || !IsOpenFor(slot, field, World.Tick) || IsHeldByEnemy(side, field)) { waits |= home && World.Tick < _shunned[player * Gold.Length + f]; continue; }
            long worth = amount * 100_000L / time * (f == truck.Wanted ? 20 : 1);
            if (field.Fresh && Setup.Players[player].Computer != null) worth = worth * 3 / 2; // it is for whoever comes first
            if (worth > most) (most, best, far) = (worth, f, back);
        }
        return waits && best != truck.Wanted && far >= AtHome ? -1 : best;

        static long Square(long dx, long dy) => dx * dx + dy * dy;
    }

    /// <summary>Whether a field lies dry at a tick, and long enough to fill a truck and get away.</summary>
    private bool IsOpenFor(int slot, GoldField field, int tick) => Map.NeverCloses(Mover.Land, field.Cell) || !Map.IsClosed(Mover.Land, field.Cell, tick) && !World.IsTrap(World.Team[slot], World.Type[slot], field.Cell, tick + 15 * Tide.TicksPerSecond);

    private bool IsHeldByEnemy(int side, GoldField field)
    {
        for (int i = 0; i < World.Count; i++)
            if (World.Alive[i] && World.Team[i] != side && World.TypeOf(i).Damage > 0 && World.TypeOf(i).Role != Role.GoldTruck && World.Kind[i] != Mover.Ship && World.Views[side].CanSee(i) && Within(i, field.X, field.Y, field.Radius + 55_000)) return true;
        return false;
    }

    /// <summary>What the player tells his trucks: to work in a field, or to unload.</summary>
    private void Harvest(Command order)
    {
        int field = Map.InGrid(order.Cell) ? GoldAt(order.Cell) : -1;
        foreach (int id in order.Units)
        {
            int n = Trucks.FindIndex(t => t.Unit == id);
            if (n < 0 || World.SlotOf(id) is not (>= 0 and var slot) || World.Player[slot] != order.Player) continue;
            Trucks[n] = field >= 0 ? Trucks[n] with { Job = TruckJob.Idle, Wanted = field, Field = -1, Asked = JustSent, Shy = 0 } : Trucks[n] with { Job = TruckJob.Home, Since = World.Tick, Asked = 0, Shy = 0 };
        }
    }

    /// <summary>The player has given a truck another order: that comes first.</summary>
    private void TellTrucks(Command order)
    {
        if (Trucks.Count == 0 || order.Kind is OrderKind.SetStance or OrderKind.SetAuto or OrderKind.SetCare or OrderKind.SetRally) return;
        // In the pause an earlier click on gold may still wait for the next tick.
        for (int n = _baseOrders.Count - 1; n >= 0; n--)
            if (_baseOrders[n] is { Kind: OrderKind.Harvest } waits && waits.Player == order.Player && waits.Units.Any(order.Units.Contains)) _baseOrders[n] = waits with { Units = [.. waits.Units.Except(order.Units)] };
        for (int n = 0; n < Trucks.Count; n++)
            if (order.Units.Contains(Trucks[n].Unit) && World.SlotOf(Trucks[n].Unit) is >= 0 and var slot && World.Player[slot] == order.Player) Trucks[n] = Trucks[n] with { Job = order.Kind == OrderKind.None ? TruckJob.Rests : TruckJob.Told, Field = -1, Since = World.Tick };
    }

    /// <summary>What a lost truck had on it: half of that lies in its wreck.</summary>
    private int GoldIn(int type, int x, int y)
    {
        if (World.Types[type].Role != Role.GoldTruck) return 0;
        foreach (Truck truck in Trucks) if ((truck.Unit & 0xFFFF) is var slot && !World.Alive[slot] && World.X[slot] == x && World.Y[slot] == y) return truck.Load / 2;
        return 0;
    }

    /// <summary>A gold refinery comes with a truck, which drives out of it.</summary>
    private void BringTruck(int player, int refinery, int cell)
    {
        int truck = Own(player, Role.GoldTruck);
        if (truck < 0) return;
        for (int i = World.Count - 1; i >= 0; i--)
            if (Owns(player, i) && World.Type[i] == refinery && World.Born[i] == World.Tick && World.X[i] == Map.MiddleX(World.Types[refinery], cell) && World.Y[i] == Map.MiddleY(World.Types[refinery], cell)) { Deliver(truck, i); return; }
    }

    private void AddGold(ref Hash hash)
    {
        foreach (GoldField field in Gold) { hash.Add(field.Left); foreach (int seen in field.Seen) hash.Add(seen); }
        foreach (Truck t in Trucks) { hash.Add((long)t.Unit << 32 | (uint)t.Load); hash.Add((long)t.Since << 32 | (uint)t.Asked); hash.Add((long)t.Shy << 32 | (uint)((int)t.Job << 16 | (t.Field + 1) << 8 | (t.Wanted + 1))); }
        foreach (int until in _shunned) hash.Add(until);
        foreach (int told in _hitTold) hash.Add(told);
    }
}
