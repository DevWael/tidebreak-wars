namespace TidebreakWars.Rules;

/// <summary>What keeps a job from going on.</summary>
/// <remarks>
/// Waiting: another job of the same building comes first, or the sea stops the building. NeedsBuilding: a building it
/// needs was lost since it was ordered. WaitsForEbb: a finished tank stays inside, because the water stands around the
/// factory. NoPad: an aircraft needs a free place on an airfield. Ready: a building that waits for its place on the map.
/// </remarks>
public enum JobState : byte { Waiting, Working, NoMoney, ArmyFull, Ready, NeedsBuilding, WaitsForEbb, NoPad }

/// <summary>One thing a player has ordered to be made.</summary>
/// <param name="Type">What it will be, in the catalogue.</param>
/// <param name="Maker">The id of the building that makes it.</param>
/// <param name="Paid">Brine-fire paid so far. A cancelled job gives it back.</param>
/// <param name="Work">How much of it is done, in 1/100 ticks: with too little power a tick does only 50.</param>
public readonly record struct Job(int Type, int Maker, int Paid = 0, int Work = 0, JobState State = JobState.Waiting)
{
    public bool Ready => State == JobState.Ready;
}

/// <summary>Why a player cannot order a type of unit or building now.</summary>
/// <remarks>Forbidden: the set-up of the match leaves it out, or it belongs to another country. OnlyOne: he has it already.</remarks>
public enum Lack : byte { None, Forbidden, NoMaker, NeedsBuilding, QueueFull, OnlyOne }

/// <summary>What a player has besides units.</summary>
public sealed class PlayerState(int money, Bonus? bonus = null)
{
    public readonly Bonus Bonus = bonus ?? Bonus.None;
    /// <summary>Brine-fire.</summary>
    public int Money = money;
    /// <summary>Power is a capacity, not a store: what all buildings make and use together. Counted anew each tick.</summary>
    public int PowerMade, PowerUsed;
    public bool LowPower => PowerUsed > PowerMade;
    /// <summary>What the army counts for, with the units that are being made. Counted anew each tick.</summary>
    public int Supply, SupplyLimit;
    /// <summary>Brine-fire earned in a minute, by the last half minute. Selling does not count.</summary>
    public int Income { get { int sum = 0; foreach (int part in _earned) sum += part; return sum * 60 / _earned.Length; } }
    /// <summary>Everything earned so far, and everything spent.</summary>
    public int Earned { get; private set; }
    public int Spent { get; internal set; }
    /// <summary>Nothing is left that makes buildings or units. What he had belongs to an ally now.</summary>
    public bool Out { get; internal set; }
    /// <summary>Ticks of work in the next strike, for all his weapons of mass destruction together, and how many he has launched.</summary>
    public int Charge { get; internal set; }
    public int Strikes { get; internal set; }
    /// <summary>On how many jobs each of his buildings works at the same time. One: the next waits until the first is done.</summary>
    public int AtOnce { get; internal set; } = 1;
    /// <summary>Everything that is ordered, the oldest first. Each maker works on the first jobs that have its id, as many as <see cref="AtOnce"/> says, and on as many defences beside them.</summary>
    public readonly List<Job> Queue = [];

    private readonly int[] _earned = new int[30]; // in each of the last seconds
    internal int Owed;                      // parts of a brine-fire that extractors and salvage have brought, in 1/120000
    internal bool WasShort, WasPoor;        // so that an alert comes once

    internal void Earn(int amount, int tick)
    {
        Money += amount;
        Earned += amount;
        _earned[tick / Tide.TicksPerSecond % _earned.Length] += amount;
    }

    /// <summary>Forgets what was earned half a minute ago.</summary>
    internal void NextSecond(int tick) => _earned[tick / Tide.TicksPerSecond % _earned.Length] = 0;
}

// Bases: what players own besides units, what they may build and where, and the orders for it. Match.Production has the
// money and the work, Map.Placement the ground.
public sealed partial class Match
{
    /// <summary>Jobs one building can have in its queue.</summary>
    public const int LongestQueue = 30;
    /// <summary>What sea legs cost, in percent of the price of the building.</summary>
    public const int LegsPercent = 25;

    private readonly List<Command> _baseOrders = [];
    /// <summary>One for each player of the set-up.</summary>
    public readonly PlayerState[] Players;
    public bool HasBases => Setup.Mode == MatchMode.Bases;
    /// <summary>What everybody has in a match with unlimited money. It is filled up in every tick, and nothing costs that much.</summary>
    public const int Plenty = 1_000_000;
    public bool UnlimitedMoney => HasBases && Setup.UnlimitedMoney;

    private static bool IsForBase(OrderKind kind) => kind is OrderKind.Build or OrderKind.Cancel or OrderKind.Place or OrderKind.Sell or OrderKind.Repair or OrderKind.Strike or OrderKind.Steer or OrderKind.SetAtOnce;

    // ---- What the build menu asks. Only between two ticks, not while a step runs ----

    private UnitType TypeAt(int slot) => World.TypeOf(slot);

    private bool Owns(int player, int slot) => World.Alive[slot] && World.Player[slot] == player;

    /// <summary>A building the player needs for a type and does not have, as a number in the catalogue, or -1.</summary>
    public int Missing(int player, int type)
    {
        foreach (int need in World.Types[type].Needs)
        {
            bool there = false;
            // The same kind of building of the other union does as well: whoever has taken one may use it.
            for (int i = 0; i < World.Count && !there; i++) there = World.TypeOf(i).Role == World.Types[need].Role && World.TypeOf(i).IsBuilding && Owns(player, i);
            if (!there) return Own(player, World.Types[need].Role) is >= 0 and var own ? own : need;
        }
        return -1;
    }

    /// <summary>The id of the building that would make a type soonest, or -1. A building that the sea has stopped comes last.</summary>
    public int MakerFor(int player, int type)
    {
        int best = -1, least = int.MaxValue;
        for (int i = 0; i < World.Count; i++)
        {
            if (!Owns(player, i) || !World.Types[type].MadeBy.Contains(World.Type[i])) continue;
            int left = QueueTicks(player, World.IdOf(i), type) + (World.Offline[i] ? Tide.Cycle : 0) + World.HackLeft(i);
            // Of two that are as soon, the one that was built first: that does not depend on slots.
            if (left > least || left == least && World.Born[i] >= World.Born[World.SlotOf(best)]) continue;
            (best, least) = (World.IdOf(i), left);
        }
        return best;
    }

    /// <summary>Why the player cannot order a type now. Too little money is no reason: the job waits for it.</summary>
    public Lack WhyNot(int player, int type)
    {
        if (!IsFor(player, type)) return Lack.Forbidden;
        int maker = MakerFor(player, type);
        if (maker < 0) return Lack.NoMaker;
        if (Missing(player, type) >= 0) return Lack.NeedsBuilding;
        if (HasTheOne(player, type)) return Lack.OnlyOne;
        return Jobs(player, maker) >= LongestQueue ? Lack.QueueFull : Lack.None;
    }

    public bool IsForbidden(int type) => Setup.Forbidden?.Contains(World.Types[type].Id) == true || Power.Of(World.Types[type]) is { } power && !power.IsAllowed(Setup.Weapons);

    /// <summary>Whether a player can ever make a type in this match: it is allowed, it is not the special thing of another country, and his own country has nothing instead of it.</summary>
    public bool IsFor(int player, int type) => !IsForbidden(type) && World.Types[type].Army != (Setup.Players[player].Union == Union.Nato ? "soviet" : "nato") && (Country.Find(World.Types[type].Army) is not { } owner || owner.Id == Setup.Players[player].Country) && OwnType(player, type) == type;

    /// <summary>What a player has for a type of the union: the special unit of his country, or the type itself.</summary>
    public int OwnType(int player, int type) => World.Types.InsteadOf(type, Setup.Players[player].Country);

    /// <summary>What a player has for a job: the building or the unit of his union, or the one of his country instead. -1: his union has none.</summary>
    public int Own(int player, Role role) => World.Types.Find(Setup.Players[player].Union == Union.Nato ? "nato" : "soviet", role) is >= 0 and var type ? OwnType(player, type) : -1;

    /// <summary>What a type of building makes for a player in this match, in the order to show.</summary>
    public IEnumerable<int> Offers(int player, int maker) => World.Types[maker].Makes.Where(type => IsFor(player, type));

    private int Jobs(int player, int maker) { int count = 0; foreach (Job job in Players[player].Queue) if (job.Maker == maker) count++; return count; }

    /// <summary>What a player pays for a type.</summary>
    public int PriceOf(int player, int type) => World.EdgeOf(player).Price[type];

    /// <summary>What a building earns a player in a minute.</summary>
    public int IncomeOf(int player, int type) => World.Types[type].Income * Players[player].Bonus.Income / 100 * (World.Types[type].OnVent ? Players[player].Bonus.Vents : 100) / 100;

    /// <summary>What sea legs under a building would cost a player.</summary>
    public int LegsCost(int player, int type) => World.Types[type].OnWater ? 0 : PriceOf(player, type) * LegsPercent * Players[player].Bonus.Legs / 10_000;

    /// <summary>Whether legs do anything at a place: not on high ground, and not for what floats anyway.</summary>
    public bool WantsLegs(int type, int cell) => !World.Types[type].OnWater && World.Map.FootingOf(World.Types[type], cell) is Footing.Floods or Footing.Deep;

    /// <summary>What a building would stand on: green, amber or blue in the preview.</summary>
    public Footing GroundUnder(int type, int cell) => World.Map.FootingOf(World.Types[type], cell);

    /// <summary>Whether a player may put a building with its middle at a cell, and if not, why.</summary>
    public Site CheckPlace(int player, int type, int cell, bool legs)
    {
        UnitType building = World.Types[type];
        byte side = Setup.Players[player].Side;
        if (cell is < 0 or >= Map.Cells) return Site.Uneven;
        if (!SeesAll(side, building, cell)) return Site.Unseen;
        int vent = building.OnVent ? Array.FindIndex(World.Map.Vents, v => v.Cell == cell) : -1;
        if (building.OnVent && (vent < 0 || Owner[vent] != side)) return Site.NeedsVent;
        if (!building.OnVent && !InReach(player, building, cell)) return Site.TooFar;
        Site site = World.Map.SiteFor(building, cell, legs, World.Tick);
        if (site != Site.Fine) return site;
        if (InTheWay(side, building, cell)) return Site.Taken;
        return legs && WantsLegs(type, cell) && Players[player].Money < LegsCost(player, type) ? Site.NoMoney : Site.Fine;
    }

    private bool SeesAll(byte side, UnitType building, int cell)
    {
        if (World.Views.Count > 0) foreach (int under in Map.Under(building, cell)) if (!World.Views[side].Sees(under)) return false;
        return true;
    }

    /// <summary>Buildings go near the others of the player. The distance counts from wall to wall.</summary>
    private bool InReach(int player, UnitType building, int cell)
    {
        for (int i = 0; i < World.Count; i++)
        {
            if (!Owns(player, i) || !TypeAt(i).IsBuilding) continue;
            UnitType from = TypeAt(i);
            long dx = Math.Max(0, Math.Abs(World.X[i] - Map.MiddleX(building, cell)) - (from.Wide + building.Wide) * Map.CellSize / 2);
            long dy = Math.Max(0, Math.Abs(World.Y[i] - Map.MiddleY(building, cell)) - (from.Deep + building.Deep) * Map.CellSize / 2);
            if (dx * dx + dy * dy <= (long)from.BuildRange * from.BuildRange) return true;
        }
        return false;
    }

    // Own units drive away. An enemy does not, and a ship that lies on the sand cannot.
    private bool InTheWay(byte side, UnitType building, int cell)
    {
        for (int i = 0; i < World.Count; i++)
        {
            if (!World.Alive[i] || World.Kind[i] is Mover.Fixed or Mover.Air || World.Team[i] == side && !(World.Kind[i] == Mover.Ship && World.IsCaught(i))) continue;
            if (Math.Abs(World.X[i] - Map.MiddleX(building, cell)) < building.Wide * Map.CellSize / 2 && Math.Abs(World.Y[i] - Map.MiddleY(building, cell)) < building.Deep * Map.CellSize / 2) return true;
        }
        return false;
    }

    // ---- Orders ----

    /// <summary>Carries out the orders for bases. Those for units go to the world.</summary>
    private void RunBases()
    {
        foreach (Command order in _baseOrders) Obey(order);
        _baseOrders.Clear();
        CountPower();
        // Nobody works for a building that is gone.
        foreach (PlayerState player in Players) player.Queue.RemoveAll(job => !job.Ready && World.SlotOf(job.Maker) < 0);
        // A finished building goes over to another that could have made it, or its price comes back.
        for (int p = 0; p < Players.Length; p++)
            for (int n = Players[p].Queue.Count - 1; n >= 0; n--)
            {
                Job job = Players[p].Queue[n];
                if (World.SlotOf(job.Maker) >= 0) continue;
                int maker = MakerFor(p, job.Type);
                if (maker >= 0) Players[p].Queue[n] = job with { Maker = maker }; else GiveBack(Players[p], n);
            }
        if (HasBases) RunEconomy();
        if (UnlimitedMoney) foreach (PlayerState player in Players) player.Money = Plenty;
    }

    private void Obey(Command order)
    {
        if (order.Player >= Players.Length || Players[order.Player].Out) return;
        PlayerState player = Players[order.Player];
        int[] buildings = [.. order.Units.Select(World.SlotOf).Where(i => i >= 0 && World.Player[i] == order.Player && World.TypeOf(i).IsBuilding)];
        bool known = order.Type >= 0 && order.Type < World.Types.Count;
        switch (order.Kind)
        {
            case OrderKind.Strike: Launch(order); break;
            case OrderKind.Steer: Steer(order); break;
            case OrderKind.SetAtOnce: player.AtOnce = Math.Clamp(order.Cell, 1, LongestQueue); break;
            case OrderKind.Build when known && IsFor(order.Player, order.Type):
                foreach (int maker in buildings)
                    if (World.Types[order.Type].MadeBy.Contains(World.Type[maker]) && Missing(order.Player, order.Type) < 0 && !HasTheOne(order.Player, order.Type) && Jobs(order.Player, World.IdOf(maker)) < LongestQueue)
                        player.Queue.Add(new Job(order.Type, World.IdOf(maker)));
                break;
            case OrderKind.Cancel:
                // The newest one of this type goes first.
                foreach (int maker in buildings)
                {
                    int job = player.Queue.FindLastIndex(j => j.Type == order.Type && j.Maker == World.IdOf(maker));
                    if (job >= 0) GiveBack(player, job);
                }
                break;
            case OrderKind.Place when known:
                int ready = player.Queue.FindIndex(j => j.Type == order.Type && j.Ready);
                if (ready < 0) break;
                bool legs = order.Legs && order.Cell is >= 0 and < Map.Cells && WantsLegs(order.Type, order.Cell);
                if (CheckPlace(order.Player, order.Type, order.Cell, legs) != Site.Fine || World.Add(order.Type, order.Player, order.Cell, legs) < 0)
                {
                    Tell(EventKind.Refused, order.Player, order.Type);
                    break;
                }
                if (legs) Spend(player, LegsCost(order.Player, order.Type));
                player.Queue.RemoveAt(ready);
                if (Power.Of(World.Types[order.Type]) != null) Tell(EventKind.PowerBuilt, order.Player, order.Type, Map.CentreX(order.Cell), Map.CentreY(order.Cell));
                break;
            case OrderKind.Sell:
                foreach (int i in buildings)
                {
                    if (!World.Alive[i]) continue; // named twice
                    for (int job = player.Queue.Count - 1; job >= 0; job--) if (player.Queue[job].Maker == World.IdOf(i) && !player.Queue[job].Ready) GiveBack(player, job);
                    player.Money += (int)((long)Worth(i) * World.Health[i] / (World.TypeOf(i).Health * 200L)); // half the price of what is left of it
                    World.Remove(i);
                }
                break;
            case OrderKind.Repair:
                foreach (int i in buildings) (World.Repairing[i], _debt[i]) = (order.Cell > 0 && World.Health[i] < World.TypeOf(i).Health * 100, 0);
                break;
        }
    }

    /// <summary>Engineers have taken a building: it stands there for its new owner, as it is. What it was making is paid back to the old one.</summary>
    private void HandOver(int building, byte player)
    {
        if (!World.Alive[building]) return;
        PlayerState old = Players[World.Player[building]];
        for (int job = old.Queue.Count - 1; job >= 0; job--) if (old.Queue[job].Maker == World.IdOf(building) && !old.Queue[job].Ready) GiveBack(old, job);
        (int type, int cell, int health, int born, bool legs) = (World.Type[building], World.CellOf(building), World.Health[building], World.Born[building], World.Legs[building]);
        World.Remove(building, EventKind.Captured, player);
        int now = World.Add(type, player, cell, legs, quietly: true);
        if (now < 0) return;
        (World.Health[now], World.Born[now]) = (health, born);
        if (World.Types[type].OnVent && Array.FindIndex(World.Map.Vents, v => v.Cell == cell) is >= 0 and var vent) (Owner[vent], Capture[vent]) = (World.Team[now], World.Team[now] == 0 ? -CaptureTime : CaptureTime);
    }

    /// <summary>What a building has cost, with its legs.</summary>
    private int Worth(int building) => PriceOf(World.Player[building], World.Type[building]) + (World.Legs[building] ? LegsCost(World.Player[building], World.Type[building]) : 0);

    private static void GiveBack(PlayerState player, int job)
    {
        player.Money += player.Queue[job].Paid;
        player.Spent -= player.Queue[job].Paid;
        player.Queue.RemoveAt(job);
    }

    private static void Spend(PlayerState player, int amount)
    {
        player.Money -= amount;
        player.Spent += amount;
    }

    private void Tell(EventKind kind, int player, int other, int x = 0, int y = 0) { if (World.KeepEvents) World.Events.Add(new Event(kind, player, other, x, y)); }
}
