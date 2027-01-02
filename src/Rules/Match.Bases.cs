namespace TidebreakWars.Rules;

/// <summary>What keeps a job from going on.</summary>
/// <remarks>
/// Waiting: another job of the same building comes first, or the sea stops the building. NeedsBuilding: a building it
/// needs was lost since it was ordered. WaitsForEbb: a finished tank stays inside, because the water stands around the
/// factory. NoPad: an aircraft needs a free place on an airfield. Ready: a building that waits for its place on the map.
/// </remarks>
public enum JobState : byte { Waiting, Working, NoMoney, MapFull, Ready, NeedsBuilding, WaitsForEbb, NoPad }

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

/// <summary>What money comes from.</summary>
public enum Source : byte { Base, Vents, Gold, Oil, Salvage, Places, Waves }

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
    public int Supply;
    /// <summary>Brine-fire earned in a minute, by the last half minute. Selling does not count.</summary>
    public int Income { get { int sum = 0; foreach (int part in _earned) sum += part; return sum * 60 / _earned.Length; } }
    /// <summary>Everything earned so far, and everything spent.</summary>
    public int Earned { get; private set; }
    public int Spent { get; internal set; }
    /// <summary>Nothing is left that makes buildings or units. What he had belongs to an ally now.</summary>
    public bool Out { get; internal set; }
    /// <summary>The person has given up, and nobody gives him his army back: Match.GiveUp.cs.</summary>
    public bool GaveUp { get; internal set; }
    /// <summary>Ticks of work in the next strike, for all his weapons of mass destruction together, and how many he has launched.</summary>
    public int Charge { get; internal set; }
    public int Strikes { get; internal set; }
    /// <summary>On how many jobs each of his buildings works at the same time. One: the next waits until the first is done.</summary>
    public int AtOnce { get; internal set; } = 1;
    /// <summary>Everything that is ordered, the oldest first, but see Match.Enqueue. Each maker works on the first jobs that have its id, as many as <see cref="AtOnce"/> says, and on as many defences beside them.</summary>
    public readonly List<Job> Queue = [];

    /// <summary>Who gets the money when it is short. Only the match tool changes it.</summary>
    internal Purse Purse;
    /// <summary>What gets the money while it is short: a type and the id of its maker. Null while there is enough for all.</summary>
    public (int Type, int Maker)? Turn { get; internal set; }
    internal readonly List<(int Line, int Money)> Had = []; // what each line of work has had since money got short: Match.Purse.cs

    private readonly int[] _earned = new int[30]; // in each of the last seconds
    internal int Owed;                      // parts of a brine-fire that extractors and salvage have brought, in 1/120000
    internal bool WasShort, WasPoor;        // so that an alert comes once
    internal int Stopped, Returned;         // buildings that were given up in this tick because their maker was sold or taken, and what came back
    internal bool HadCommand;               // whether a command structure of his own stood in the last tick

    private const long PartsInOne = 60 * Tide.TicksPerSecond * 100;
    private readonly long[] _from = new long[Enum.GetValues<Source>().Length]; // what each source has brought, in the same parts

    /// <summary>What a source has brought so far, in brine-fire.</summary>
    public int EarnedFrom(Source source) => (int)(_from[(int)source] / PartsInOne);

    /// <summary>Income that comes bit by bit, in 1/120000 of a brine-fire.</summary>
    internal void Owe(int parts, Source source) { Owed += parts; _from[(int)source] += parts; }

    /// <param name="source">Left out when it was counted before, with Owe.</param>
    internal void Earn(int amount, int tick, Source? source)
    {
        if (source is { } from) _from[(int)from] += amount * PartsInOne;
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
    /// <summary>How near to anything of his a player may build the command structure that he has lost, in mm from middle to middle: from the yard in the harbour the old high ground is in reach on every map.</summary>
    public const int RebuildReach = 130_000;
    /// <summary>What sea legs cost, in percent of the price of the building.</summary>
    public const int LegsPercent = 25;

    private readonly List<Command> _baseOrders = [];
    /// <summary>One for each player of the set-up.</summary>
    public readonly PlayerState[] Players;
    public bool HasBases => Setup.Mode == MatchMode.Bases;
    /// <summary>What everybody has in a match with unlimited money. It is filled up in every tick, and nothing costs that much.</summary>
    public const int Plenty = 1_000_000;
    public bool UnlimitedMoney => HasBases && Setup.UnlimitedMoney;

    private static bool IsForBase(OrderKind kind) => kind is OrderKind.Build or OrderKind.Cancel or OrderKind.Place or OrderKind.Sell or OrderKind.Repair or OrderKind.Strike or OrderKind.Steer or OrderKind.SetAtOnce or OrderKind.CallWave or OrderKind.EndSurvival or OrderKind.Unfold or OrderKind.FoldUp or OrderKind.Harvest or OrderKind.AskAllies or OrderKind.Wall or OrderKind.SellWall or OrderKind.MendWall or OrderKind.Gate or OrderKind.ChooseBoon or OrderKind.UseBoon or OrderKind.TakeSide or OrderKind.GiveMoney or OrderKind.GiveUnits;

    // ---- What the build menu asks. Only between two ticks, not while a step runs ----

    private UnitType TypeAt(int slot) => World.TypeOf(slot);

    private bool Owns(int player, int slot) => World.Alive[slot] && World.Player[slot] == player;

    private bool HasCommand(int player)
    {
        int command = Own(player, Role.Command);
        for (int i = 0; i < World.Count; i++) if (World.Type[i] == command && Owns(player, i)) return true;
        return false;
    }

    /// <summary>
    /// Whether a player has lost his last command structure and may order a new one from any building that makes something.
    /// One of the other union does not count: it cannot make his buildings.
    /// </summary>
    public bool LacksCommand(int player) => HasBases && !Players[player].Out && Own(player, Role.Command) is >= 0 and var command && IsFor(player, command) && !HasCommand(player) && !HasBaseVehicle(player);

    /// <summary>Whether a type is the command structure that a player has lost and may build anew: without what it needs otherwise, one at a time.</summary>
    public bool IsRebuilt(int player, int type) => type == Own(player, Role.Command) && LacksCommand(player);

    /// <summary>Whether a building of a player can make a type for him now.</summary>
    private bool CanMake(int player, int slot, int type) => World.Types[type].MadeBy.Contains(World.Type[slot]) || TypeAt(slot).IsCore && IsRebuilt(player, type);

    /// <summary>A building that somebody else than its usual maker looks after: a new command structure, or what was finished when the old one fell.</summary>
    private bool IsGuest(int type, int maker) => World.Types[type].IsBuilding && World.SlotOf(maker) is >= 0 and var slot && !World.Types[type].MadeBy.Contains(World.Type[slot]);

    /// <summary>A building the player needs for a type and does not have, as a number in the catalogue, or -1.</summary>
    public int Missing(int player, int type)
    {
        if (IsRebuild(player, World.Types[type])) return -1;
        foreach (int need in World.Types[type].Needs)
        {
            bool there = false;
            // The same kind of building of the other union does as well: whoever has taken one may use it.
            for (int i = 0; i < World.Count && !there; i++) there = World.TypeOf(i).Role == World.Types[need].Role && World.TypeOf(i).IsBuilding && Owns(player, i);
            if (!there) return Own(player, World.Types[need].Role) is >= 0 and var own ? own : need;
            if (LacksBehind(player, World.Types[need].Role) is >= 0 and var before) return before;
        }
        return LacksForMaker(player, type);
    }

    /// <summary>The id of the building that would make a type soonest, or -1. A building that the sea has stopped comes last.</summary>
    public int MakerFor(int player, int type)
    {
        int best = -1, least = int.MaxValue;
        for (int i = 0; i < World.Count; i++)
        {
            if (!Owns(player, i) || !CanMake(player, i, type)) continue;
            int left = QueueTicks(player, World.IdOf(i), type) + (World.Offline[i] ? World.Map.Clock.Cycle : 0) + World.HackLeft(i) + (World.FoldsUp(i) ? World.Map.Clock.Cycle : World.FoldLeft(i));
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
        if (World.Types[type].OfGiants && HasRaised(player)) return Lack.OnlyOne;
        if (Missing(player, type) >= 0) return Lack.NeedsBuilding;
        if (HasTheOne(player, type) || IsOnItsWay(player, type)) return Lack.OnlyOne;
        return Jobs(player, maker) >= LongestQueue && !IsRebuilt(player, type) ? Lack.QueueFull : Lack.None;
    }

    /// <summary>One new command structure at a time: two would only take each other's money.</summary>
    private bool IsOnItsWay(int player, int type) => World.Types[type].Role == Role.Command && Players[player].Queue.Exists(j => j.Type == type) && IsRebuilt(player, type);

    public bool IsForbidden(int type) => Setup.Forbidden?.Contains(World.Types[type].Id) == true || Power.Of(World.Types[type]) is { } power && !power.IsAllowed(Setup.Weapons) || World.Types[type].OfGiants && !HasGiants || World.Types[type].Robs && !HasSpies;

    /// <summary>Whether a player can ever make a type in this match: it is allowed, it is not the special thing of another country, and his own country has nothing instead of it.</summary>
    public bool IsFor(int player, int type) => !IsForbidden(type) && (HasGold || !IsOfGold(World.Types[type])) && (HasFields || World.Types[type].Role is not (Role.GoldRefinery or Role.GoldTruck)) && World.Types[type].Army != (Setup.Players[player].Union == Union.Nato ? "soviet" : "nato") && (Country.Find(World.Types[type].Army) is not { } owner || owner.Id == Setup.Players[player].Country) && OwnType(player, type) == type;

    /// <summary>What a player has for a type of the union: the special unit of his country, or the type itself.</summary>
    public int OwnType(int player, int type) => World.Types.InsteadOf(type, Setup.Players[player].Country);

    /// <summary>What a player has for a job: the building or the unit of his union, or the one of his country instead. -1: his union has none.</summary>
    public int Own(int player, Role role) => World.Types.Find(Setup.Players[player].Union == Union.Nato ? "nato" : "soviet", role) is >= 0 and var type ? OwnType(player, type) : -1;

    /// <summary>What a type of building makes for a player in this match, in the order to show.</summary>
    public IEnumerable<int> Offers(int player, int maker) => World.Types[maker].Makes.Where(type => IsFor(player, type));

    private int Jobs(int player, int maker) { int count = 0; foreach (Job job in Players[player].Queue) if (job.Maker == maker) count++; return count; }

    /// <summary>What a player pays for a type.</summary>
    public int PriceOf(int player, int type) => World.EdgeOf(player).Price[type];

    /// <summary>What a building earns a player in a minute. A further oil refinery in the same base earns only a part of that: see OilShareOf.</summary>
    public int IncomeOf(int player, int type) => World.Types[type].Income * Players[player].Bonus.Income / 100 * (World.Types[type].OnVent ? VentShare(player) : 100) / 100;

    private const int VentsBesideGold = 75;         // percent: where gold and oil earn too, a vent brings less, so that all together it is as much as before
    private int VentShare(int player) => Players[player].Bonus.Vents * (HasGold ? VentsBesideGold : 100) / 100;

    /// <summary>What sea legs under a building would cost a player.</summary>
    public int LegsCost(int player, int type) => World.Types[type].OnWater ? 0 : PriceOf(player, type) * LegsPercent * Players[player].Bonus.Legs / 10_000;

    /// <summary>
    /// Whether a player can pay for sea legs now. While tanks are being made every coin goes as it comes, and a finished building could never get its legs: so a person
    /// may take it back from what is being made. Computers wait for the money, as before.
    /// </summary>
    public bool CanPayLegs(int player, int type)
    {
        int missing = LegsCost(player, type) - Players[player].Money;
        if (missing > 0 && Setup.Players[player].Computer == null) foreach (Job job in Players[player].Queue) if (!job.Ready) missing -= job.Paid;
        return missing <= 0;
    }

    /// <summary>Pays for sea legs. What is missing comes from the newest jobs, and as much of their work goes with it.</summary>
    private void PayLegs(int player, int type)
    {
        PlayerState payer = Players[player];
        int cost = LegsCost(player, type);
        for (int n = payer.Queue.Count - 1; n >= 0 && payer.Money < cost; n--)
        {
            Job job = payer.Queue[n];
            if (job.Ready || job.Paid == 0) continue;
            int back = Math.Min(job.Paid, cost - payer.Money);
            payer.Queue[n] = job with { Paid = job.Paid - back, Work = (int)((long)job.Work * (job.Paid - back) / job.Paid) };
            Spend(payer, -back);
        }
        Spend(payer, cost);
    }

    /// <summary>Whether legs do anything at a place: not on high ground, and not for what floats anyway.</summary>
    public bool WantsLegs(int type, int cell) => !World.Types[type].OnWater && World.Map.FootingOf(World.Types[type], cell, rough: true) is Footing.Floods or Footing.Deep;

    /// <summary>What a building would stand on: green, amber or blue in the preview.</summary>
    public Footing GroundUnder(int type, int cell) => World.Map.FootingOf(World.Types[type], cell, rough: true);

    /// <summary>Whether a player may put a building with its middle at a cell, and if not, why.</summary>
    /// <param name="tidy">Asks for level ground, wide streets and free ramps as well. The computers build like that by themselves; the rules do not want it.</param>
    public Site CheckPlace(int player, int type, int cell, bool legs, bool tidy = false)
    {
        UnitType building = World.Types[type];
        byte side = Setup.Players[player].Side;
        if (!Map.InGrid(cell)) return Site.Uneven;
        if (!SeesAll(side, building, cell, IsRebuild(player, building))) return Site.Unseen;
        int vent = building.OnVent ? Array.FindIndex(World.Map.Vents, v => v.Cell == cell) : -1;
        if (building.OnVent && (vent < 0 || Owner[vent] != side)) return Site.NeedsVent;
        if (!building.OnVent && !InReach(player, building, cell)) return Site.TooFar;
        if (IsAtLandmark(building, cell) || IsAtHarbour(building, cell)) return Site.NearPlace;
        if (IsOnGold(building, cell)) return Site.OnGold;
        Site site = World.Map.SiteFor(building, cell, legs, World.Tick, rough: !tidy);
        if (site != Site.Fine) return site;
        if (InTheWay(side, building, cell, IsRebuild(player, building))) return Site.Taken;
        return legs && WantsLegs(type, cell) && !CanPayLegs(player, type) ? Site.NoMoney : Site.Fine;
    }

    /// <summary>Whether a place is for the command structure that is built anew. From the harbour nobody sees the old high ground, so there it is enough to know the ground.</summary>
    private bool IsRebuild(int player, UnitType building) => building.Role == Role.Command && IsRebuilt(player, building.Index);

    private bool SeesAll(byte side, UnitType building, int cell, bool known)
    {
        if (World.Views.Count > 0) foreach (int under in Map.Under(building, cell)) if (!(known ? World.Views[side].Knows(under) : World.Views[side].Sees(under))) return false;
        return true;
    }

    /// <summary>
    /// Buildings go into the circle around a base building of the player or of an ally, from middle to middle. Nothing else
    /// carries the base further. A new command structure may stand that near to whatever is left: from the yard in the harbour that is the old high ground.
    /// </summary>
    private bool InReach(int player, UnitType building, int cell)
    {
        int least = IsRebuild(player, building) ? RebuildReach : 0;
        for (int i = 0; i < World.Count; i++)
        {
            bool own = Owns(player, i);
            if (!own && (!World.Alive[i] || World.Team[i] != Setup.Players[player].Side) || !TypeAt(i).IsBuilding || TypeAt(i).IsOfPlace || World.IsFolding(i)) continue;
            long dx = World.X[i] - Map.MiddleX(building, cell), dy = World.Y[i] - Map.MiddleY(building, cell), reach = Math.Max(TypeAt(i).BuildRange, own ? least : 0);
            if (reach > 0 && IsBesideGold(building, cell)) reach += GoldBeyond;
            if (dx * dx + dy * dy <= reach * reach) return true;
        }
        return false;
    }

    // Own units drive away. An enemy does not, and a ship that lies on the sand cannot.
    // On ground that he only knows, the answer must not betray an enemy that he does not see.
    private bool InTheWay(byte side, UnitType building, int cell, bool known)
    {
        for (int i = 0; i < World.Count; i++)
        {
            if (!World.Alive[i] || World.Kind[i] is Mover.Fixed or Mover.Air || World.IsAboard(i) || World.Team[i] == side && !(World.Kind[i] == Mover.Ship && World.IsCaught(i)) || known && World.Views.Count > 0 && !World.Views[side].CanSee(i)) continue;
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
        if (HasBases) RunSettlers();
        CountPower();
        for (int p = 0; HasBases && p < Players.Length; p++) WatchCommand(p);
        // Nobody works for a building that is gone. Only a new command structure goes on in another building.
        for (int p = 0; p < Players.Length; p++) Players[p].Queue.RemoveAll(job => !job.Ready && World.SlotOf(job.Maker) < 0 && !IsRebuilt(p, job.Type));
        // A finished building goes over to another that could have made it or can look after it, or its price comes back.
        for (int p = 0; p < Players.Length; p++)
            for (int n = Players[p].Queue.Count - 1; n >= 0; n--)
            {
                Job job = Players[p].Queue[n];
                if (World.SlotOf(job.Maker) >= 0) continue;
                int maker = MakerFor(p, job.Type);
                if (maker < 0 && job.Ready && LacksCommand(p)) maker = MakerFor(p, Own(p, Role.Command));
                if (maker >= 0) Players[p].Queue[n] = job with { Maker = maker }; else GiveBack(Players[p], n);
            }
        if (HasBases) RunEconomy();
        if (UnlimitedMoney) foreach (PlayerState player in Players) player.Money = Plenty;
    }

    /// <summary>
    /// The last command structure of a player is gone. What it was working on stops, and the money that is in it comes back:
    /// he needs it for the new one. What was finished still waits for its place.
    /// </summary>
    private void WatchCommand(int p)
    {
        PlayerState player = Players[p];
        bool had = player.HadCommand;
        player.HadCommand = HasCommand(p) || HasBaseVehicle(p);
        (int stopped, int returned) = (player.Stopped, player.Returned);
        (player.Stopped, player.Returned) = (0, 0);
        int before = player.Money, command = Own(p, Role.Command);
        // His engineers have taken the old one back: the money for a new one is his again.
        if (!had && player.HadCommand) for (int n = player.Queue.Count - 1; n >= 0; n--) if (player.Queue[n] is { Ready: false } job && job.Type == command) GiveBack(player, n);
        if (!LacksCommand(p)) return;
        // The sea or a hacker has stopped the building that makes the new one: another goes on, if there is one.
        for (int n = 0; n < player.Queue.Count; n++)
            if (player.Queue[n] is { Ready: false } job && job.Type == command && World.SlotOf(job.Maker) is >= 0 and var at && World.IsStopped(at) && MakerFor(p, command) is >= 0 and var other && !World.IsStopped(World.SlotOf(other))) player.Queue[n] = job with { Maker = other };
        if (!had) return;
        for (int n = player.Queue.Count - 1; n >= 0; n--)
            if (player.Queue[n] is { Ready: false } job && World.SlotOf(job.Maker) < 0 && job.Type != command && World.Types[job.Type].IsBuilding) { GiveBack(player, n); stopped++; }
        // Two were in the queue: one is enough now.
        while (player.Queue.FindAll(j => j.Type == command).Count > 1) GiveBack(player, player.Queue.FindLastIndex(j => j.Type == command && !j.Ready) is >= 0 and var begun ? begun : player.Queue.FindLastIndex(j => j.Type == command));
        if (player.Queue.FindIndex(j => j.Type == command) is > 0 and var next) { Job job = player.Queue[next]; player.Queue.RemoveAt(next); player.Queue.Insert(0, job); }
        Tell(EventKind.CommandLost, p, command, stopped, returned + player.Money - before);
    }

    private void Obey(Command order)
    {
        if (order.Player >= Players.Length || Players[order.Player].Out) return;
        PlayerState player = Players[order.Player];
        int[] buildings = [.. order.Units.Select(World.SlotOf).Where(i => i >= 0 && World.Player[i] == order.Player && World.TypeOf(i).IsBuilding)];
        bool known = order.Type >= 0 && order.Type < World.Types.Kinds.Count;
        switch (order.Kind)
        {
            case OrderKind.Strike: Launch(order); break;
            case OrderKind.Steer: Steer(order); break;
            case OrderKind.Unfold: Unfold(order); break;
            case OrderKind.FoldUp: FoldUp(order); break;
            case OrderKind.Harvest: Harvest(order); break;
            case OrderKind.AskAllies: Ask(order); break;
            case OrderKind.Wall or OrderKind.SellWall or OrderKind.MendWall or OrderKind.Gate: ObeyWall(order); break;
            case OrderKind.ChooseBoon: ChooseBoon(order); break;
            case OrderKind.UseBoon: UseBoon(order); break;
            case OrderKind.CallWave: CallWave(order); break;
            case OrderKind.EndSurvival: EndSurvival(order); break;
            case OrderKind.TakeSide: TakeSide(order); break;
            case OrderKind.GiveMoney: GiveMoney(order); break;
            case OrderKind.GiveUnits: GiveUnits(order); break;
            case OrderKind.SetAtOnce: player.AtOnce = Math.Clamp(order.Cell, 1, LongestQueue); break;
            case OrderKind.Build when known && IsFor(order.Player, order.Type):
                foreach (int maker in buildings)
                    if (CanMake(order.Player, maker, order.Type) && Missing(order.Player, order.Type) < 0 && !HasTheOne(order.Player, order.Type) && !IsOnItsWay(order.Player, order.Type) && (Jobs(order.Player, World.IdOf(maker)) < LongestQueue || IsRebuilt(order.Player, order.Type)))
                        Enqueue(order.Player, new Job(order.Type, World.IdOf(maker)));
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
                bool legs = order.Legs && Map.InGrid(order.Cell) && WantsLegs(order.Type, order.Cell);
                if (CheckPlace(order.Player, order.Type, order.Cell, legs) != Site.Fine || World.Add(order.Type, order.Player, order.Cell, legs) < 0)
                {
                    Tell(EventKind.Refused, order.Player, order.Type);
                    break;
                }
                player.Queue.RemoveAt(ready);
                if (legs) PayLegs(order.Player, order.Type);
                if (World.Types[order.Type].Role == Role.GiantDock) BeginGiant(order.Player, order.Type);
                if (World.Types[order.Type].Role == Role.GoldRefinery) BringTruck(order.Player, order.Type, order.Cell);
                if (Power.Of(World.Types[order.Type]) != null) Tell(EventKind.PowerBuilt, order.Player, order.Type, Map.CentreX(order.Cell), Map.CentreY(order.Cell));
                break;
            case OrderKind.Sell:
                foreach (int i in buildings)
                {
                    if (!World.Alive[i] || TypeAt(i).IsOfPlace || TypeAt(i).IsForNow) continue; // named twice, a gun of a fort, which belongs to the fort, or one that cost nothing
                    for (int job = player.Queue.Count - 1; job >= 0; job--) if (player.Queue[job].Maker == World.IdOf(i) && !player.Queue[job].Ready && !IsRebuilt(order.Player, player.Queue[job].Type)) GiveUp(player, job);
                    player.Money += (int)((long)Worth(i) * World.Health[i] / (World.TypeOf(i).Health * 200L)); // half the price of what is left of it
                    World.Remove(i);
                }
                break;
            case OrderKind.Repair:
                foreach (int i in buildings) (World.Repairing[i], _debt[i]) = (order.Cell > 0 && World.Health[i] < World.TypeOf(i).Health * 100, 0);
                break;
        }
    }

    /// <summary>
    /// A new job goes behind the others. A new command structure goes to the front, and so does a power plant that is ordered while power is short:
    /// the first in the queue gets the money first. What was begun waits behind it and keeps its work and its money.
    /// </summary>
    private void Enqueue(int player, Job job)
    {
        List<Job> queue = Players[player].Queue;
        int at = queue.Count;
        if (IsRebuilt(player, job.Type)) at = 0;
        else if (IsPlant(job.Type) && Players[player].LowPower)
        {
            // Behind a new command structure and behind the plants that were ordered before it: those come along, in their order. One that is ready waits only for its place.
            at = 0;
            for (int n = 0; n < queue.Count; n++)
            {
                if (!IsRebuilt(player, queue[n].Type) && (!IsPlant(queue[n].Type) || queue[n].Ready)) continue;
                Job first = queue[n];
                queue.RemoveAt(n);
                queue.Insert(at++, first);
            }
        }
        queue.Insert(at, job);
    }

    private bool IsPlant(int type) => World.Types[type].Role == Role.Power;

    /// <summary>Engineers have taken a building: it stands there for its new owner, as it is. What it was making is paid back to the old one.</summary>
    private void HandOver(int building, byte player)
    {
        if (!World.Alive[building]) return;
        PlayerState old = Players[World.Player[building]];
        for (int job = old.Queue.Count - 1; job >= 0; job--) if (old.Queue[job].Maker == World.IdOf(building) && !old.Queue[job].Ready && !IsRebuilt(World.Player[building], old.Queue[job].Type)) GiveUp(old, job);
        (int type, int cell, int health, int born, bool legs) = (World.Type[building], World.CellOf(building), World.Health[building], World.Born[building], World.Legs[building]);
        int folds = World.FoldState(building);
        if (World.TypeOf(building).Role == Role.Command) SpareBase(World.Player[building]);
        World.Remove(building, EventKind.Captured, player);
        int now = World.Add(type, player, cell, legs, quietly: true);
        if (now < 0) return;
        (World.Health[now], World.Born[now]) = (health, born);
        World.BeginFold(now, folds);
        if (World.Types[type].OnVent && Array.FindIndex(World.Map.Vents, v => v.Cell == cell) is >= 0 and var vent) (Owner[vent], Taker[vent], Capture[vent]) = (World.Team[now], World.Team[now], CaptureTime);
    }

    /// <summary>What a building has cost, with its legs.</summary>
    private int Worth(int building) => PriceOf(World.Player[building], World.Type[building]) + (World.Legs[building] ? LegsCost(World.Player[building], World.Type[building]) : 0);

    /// <summary>The same for a job whose maker is sold or taken: the player is told when it was his last command structure.</summary>
    private void GiveUp(PlayerState player, int job)
    {
        if (World.Types[player.Queue[job].Type].IsBuilding) { player.Stopped++; player.Returned += player.Queue[job].Paid; }
        GiveBack(player, job);
    }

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
