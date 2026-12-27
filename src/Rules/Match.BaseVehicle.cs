namespace TidebreakWars.Rules;

/// <summary>A base vehicle on its way to the place where it unfolds.</summary>
/// <param name="Unit">Its id.</param>
/// <param name="Cell">The middle of the base.</param>
/// <param name="Tries">How often it came to a stop too far away.</param>
/// <param name="Again">When it tries once more.</param>
/// <param name="Cautious">It does not go where the sea would catch it. The computers ask for that.</param>
public readonly record struct Settler(int Unit, int Cell, bool Legs, int Tries, int Again, bool Cautious);

// The base vehicle: a factory makes it, it drives anywhere, unfolds into a base building, and folds up again.
public sealed partial class Match
{
    private const int UnfoldWithin = 7_000, StopsWithin = 26_000; // mm from the middle of the place: there it unfolds at once, or when it can get no nearer
    private const int MostTries = 4, TryEvery = 3 * Tide.TicksPerSecond;

    /// <summary>The base vehicles that have an order to unfold.</summary>
    public readonly List<Settler> Settlers = [];

    /// <summary>What a base vehicle becomes, or -1: the base building of its union.</summary>
    public int BaseOf(int type) => World.Types[type].Role == Role.BaseVehicle ? World.Types.Find(World.Types[type].Army, Role.Command) : -1;

    /// <summary>What a base building folds up into, or -1.</summary>
    public int VehicleOf(int type) => World.Types[type].Role == Role.Command ? World.Types.Find(World.Types[type].Army, Role.BaseVehicle) : -1;

    /// <summary>Whoever has such a vehicle is not out, and needs no new base building from somebody else.</summary>
    private bool HasBaseVehicle(int player)
    {
        for (int i = 0; i < World.Count; i++) if (World.Alive[i] && World.Player[i] == player && World.TypeOf(i).Role == Role.BaseVehicle) return true;
        return false;
    }

    /// <summary>Whether a base vehicle can unfold with the middle of the base at a cell, and if not, why. It needs no base near it.</summary>
    public Site CheckUnfold(int player, int slot, int cell, bool legs, bool tidy = false)
    {
        if (!Map.InGrid(cell) || BaseOf(World.Type[slot]) is not (>= 0 and var type)) return Site.Uneven;
        UnitType building = World.Types[type];
        byte side = Setup.Players[player].Side;
        if (!SeesAll(side, building, cell, known: true)) return Site.Unseen;
        if (IsAtLandmark(building, cell)) return Site.NearPlace;
        if (IsOnGold(building, cell)) return Site.OnGold;
        Site site = World.Map.SiteFor(building, cell, legs, World.Tick, rough: !tidy);
        if (site is Site.NeedsLegs) return Site.NeedsLand; // it cannot drive there
        if (site != Site.Fine) return site;
        if (World.Map.Region(Mover.Land, cell) != World.Map.Region(Mover.Land, World.CellOf(slot)) || !World.Map.EverOpen(Mover.Land, cell)) return Site.NoWay;
        if (InTheWay(side, building, cell, known: true)) return Site.Taken;
        return legs && WantsLegs(type, cell) && Players[player].Money < LegsCost(player, type) ? Site.NoMoney : Site.Fine;
    }

    /// <summary>Whether a base can fold up now, and if not, why: the vehicle must not come out into the sea.</summary>
    public Site CheckFoldUp(int slot)
    {
        if (VehicleOf(World.Type[slot]) < 0) return Site.NeedsLand;
        int cell = World.CellOf(slot);
        if (!World.Map.EverOpen(Mover.Land, cell)) return Site.NeedsLand;
        return World.Map.IsClosed(Mover.Land, cell, World.Tick) || World.Map.UntilClosed(Mover.Land, cell, World.Tick) < 2 * World.FoldTicks ? Site.UnderWater : Site.Fine;
    }

    private void Unfold(Command order)
    {
        int slot = order.Units.Select(World.SlotOf).FirstOrDefault(i => i >= 0 && World.Player[i] == order.Player && World.TypeOf(i).Role == Role.BaseVehicle, -1);
        if (slot < 0 || !Map.InGrid(order.Cell)) return;
        int type = BaseOf(World.Type[slot]);
        bool legs = order.Legs && WantsLegs(type, order.Cell);
        Forget(World.IdOf(slot));
        if (CheckUnfold(order.Player, slot, order.Cell, legs) != Site.Fine) { Tell(EventKind.Refused, order.Player, type); return; }
        Settlers.Add(new Settler(World.IdOf(slot), order.Cell, legs, 0, World.Tick + TryEvery, order.Cautious));
        if (FarFrom(slot, type, order.Cell) > UnfoldWithin) Drive(slot, order.Cell, order.Cautious);
    }

    private void FoldUp(Command order)
    {
        foreach (int id in order.Units)
        {
            if (World.SlotOf(id) is not (>= 0 and var slot) || World.Player[slot] != order.Player || VehicleOf(World.Type[slot]) < 0) continue;
            bool up = order.Cell > 0;
            if (up && !World.FoldsUp(slot) && (World.IsHacked(slot) || CheckFoldUp(slot) != Site.Fine)) Tell(EventKind.Refused, order.Player, World.Type[slot]);
            else if (up || World.IsFolding(slot)) World.Fold(slot, up);
        }
    }

    /// <summary>A new order for a base vehicle takes the place of the old one, also of one that comes in the same tick.</summary>
    private void ForgetSettlers(Command order)
    {
        if (order.Kind is OrderKind.SetStance or OrderKind.SetAuto or OrderKind.SetCare or OrderKind.SetRally or OrderKind.Ability || order.Queue) return;
        foreach (int id in order.Units) if (Settlers.Count > 0 && World.SlotOf(id) is >= 0 and var slot && World.Player[slot] == order.Player) Forget(id);
        if (_baseOrders.Count > 0) _baseOrders.RemoveAll(o => o.Kind == OrderKind.Unfold && o.Player == order.Player && o.Units.Any(order.Units.Contains));
    }

    private void Forget(int id) => Settlers.RemoveAll(s => s.Unit == id);

    private void Drive(int slot, int cell, bool cautious) => World.Give(new Command(World.Player[slot], OrderKind.Move, cell, -1, [World.IdOf(slot)], cautious));

    private long FarFrom(int slot, int type, int cell)
    {
        long dx = World.X[slot] - Map.MiddleX(World.Types[type], cell), dy = World.Y[slot] - Map.MiddleY(World.Types[type], cell);
        return Numbers.Sqrt(dx * dx + dy * dy);
    }

    private void RunSettlers()
    {
        for (int n = Settlers.Count - 1; n >= 0; n--)
        {
            Settler one = Settlers[n];
            int slot = World.SlotOf(one.Unit);
            if (slot < 0) { Settlers.RemoveAt(n); continue; }
            int type = BaseOf(World.Type[slot]), player = World.Player[slot];
            long far = FarFrom(slot, type, one.Cell);
            bool stands = World.Order[slot] == OrderKind.None && !World.IsMoving(slot);
            if (far > UnfoldWithin && !stands || World.IsStunned(slot) || World.HolderOf(slot) >= 0) continue; // what a magnet holds does not unfold
            if (far > (stands && one.Tries > 0 ? StopsWithin : UnfoldWithin))
            {
                if (World.Tick < one.Again) continue;
                if (one.Tries < MostTries) { Settlers[n] = one with { Tries = one.Tries + 1, Again = World.Tick + TryEvery }; Drive(slot, one.Cell, one.Cautious); continue; }
                Settlers.RemoveAt(n);
                Tell(EventKind.Refused, player, type);
                continue;
            }
            Settlers.RemoveAt(n);
            if (CheckUnfold(player, slot, one.Cell, one.Legs) != Site.Fine) { Tell(EventKind.Refused, player, type); continue; }
            Change(slot, type, one.Cell, one.Legs);
        }
        for (int i = 0; i < World.Count; i++)
        {
            if (!World.Alive[i] || !World.IsFolding(i) || World.FoldLeft(i) > 0) continue;
            if (!World.FoldsUp(i)) { World.BeginFold(i, 0); Tell(EventKind.Unfolded, i, World.Player[i], World.X[i], World.Y[i]); continue; }
            // Somebody has hacked it, or the sea has come: it waits.
            if (World.IsHacked(i) || World.Map.IsClosed(Mover.Land, World.CellOf(i), World.Tick)) continue;
            PlayerState owner = Players[World.Player[i]];
            for (int job = owner.Queue.Count - 1; job >= 0; job--) if (owner.Queue[job].Maker == World.IdOf(i) && !owner.Queue[job].Ready) GiveBack(owner, job);
            Change(i, VehicleOf(World.Type[i]), World.CellOf(i), false);
        }
    }

    /// <summary>The vehicle becomes the building, or the other way round, with the same share of its health.</summary>
    private void Change(int slot, int type, int cell, bool legs)
    {
        byte player = World.Player[slot];
        long health = World.Health[slot], full = World.TypeOf(slot).Health;
        World.TakeAway(slot);
        int now = World.Add(type, player, cell, legs, quietly: true);
        if (now < 0) return; // never: there is always room for buildings
        World.Health[now] = (int)Math.Max(1, health * World.Types[type].Health / full);
        if (World.Types[type].IsBuilding)
        {
            if (legs) Spend(Players[player], LegsCost(player, type));
            World.BeginFold(now, World.Tick + World.FoldTicks);
            Tell(EventKind.Unfolds, now, player, World.X[now], World.Y[now]);
        }
        else Tell(EventKind.FoldedUp, now, player, World.X[now], World.Y[now]);
    }

    private void AddSettlers(ref Hash hash)
    {
        foreach (Settler one in Settlers) { hash.Add((long)one.Unit << 32 | (uint)one.Cell); hash.Add((long)one.Again << 32 | (uint)(one.Tries << 2 | (one.Legs ? 2 : 0) | (one.Cautious ? 1 : 0))); }
    }
}
