namespace TidebreakWars.Rules;

// Money, power and work: what the extractors pump, what the queues do with it, and who still has a base.
public sealed partial class Match
{
    private const int MendEvery = 10;           // ticks between two repairs
    private const int MendRange = 28_000;       // mm around the walls of a factory where units are repaired for nothing
    private const int MendCost = 50;            // percent of the price, for a repair from nothing to whole
    private const int MendUnits = 200, MendBuildings = 200; // share of the full health in a second, in 1/10000

    private const int VentSight = 24_000;       // mm around a vent that the side that holds it sees

    private readonly int[] _debt; // for each building: what its repair has not charged yet, in parts of a brine-fire
    private readonly List<(int Maker, bool Defence)> _busy = [];
    /// <summary>The slot of the extractor on each vent, or -1. Nobody can take a vent with an extractor on it.</summary>
    public int[] Extractors { get; private set; } = [];

    private const int HomeVentReach = 75_000; // mm, from the middle of the command structure

    private void StartBases()
    {
        int players = Setup.Players.Length;
        for (int n = 0; n < players; n++)
        {
            byte player = (byte)((_first + n) % players);
            if (IsRaider(player)) continue;
            int start = World.StartOf(player), home = World.Map.Home(start, Mover.Land), ally = Enumerable.Range(0, player).Count(p => World.StartOf(p) == start);
            bool turned = World.Map.IsTurned(start);
            // On a map with two start places allies stand beside each other on the same plateau.
            int step = ally == 0 ? 0 : ally == 1 ? 18 * Map.Width : -18 * Map.Width;
            int At(int cell) => !turned ? home + step + cell : home - step - cell;
            int Shift(Role role) => World.Map.ShiftFor(World.Types[Own(player, role)], start);
            World.Add(Own(player, Role.Command), player, At(0) + Shift(Role.Command));
            Players[player].HadCommand = true;
            World.Add(Own(player, Role.Turret), player, (!turned ? step : -step) + World.Map.Front(start) + Shift(Role.Turret)); // between the two ramps
            World.Add(Own(player, Role.Tank), player, At(14));
            for (int raiders = 0; raiders < 2; raiders++) World.Add(Own(player, Role.Raider), player, At(14));
            if (Setup.Players[player].Computer == null) HoldHomeVent(player); // in a mission too: who has no base there is left out above
        }
        CountPower();
    }

    /// <summary>
    /// The vent beside his command structure is a person's from the first second. On some starts his units stand on its other side, and his first extractor was
    /// refused in the middle of his own base. Computers send somebody, as before.
    /// </summary>
    private void HoldHomeVent(int player)
    {
        int command = World.Count - 1;
        while (command >= 0 && !(World.Player[command] == player && World.TypeOf(command).Role == Role.Command)) command--;
        int near = -1;
        long least = (long)HomeVentReach * HomeVentReach;
        for (int v = 0; command >= 0 && v < Owner.Length; v++)
        {
            long dx = World.Map.Vents[v].X - World.X[command], dy = World.Map.Vents[v].Y - World.Y[command];
            if (Owner[v] < 0 && dx * dx + dy * dy <= least) (near, least) = (v, dx * dx + dy * dy);
        }
        if (near >= 0) (Owner[near], Taker[near], Capture[near]) = (World.SideOf(player), World.SideOf(player), CaptureTime);
    }

    /// <summary>Sums up the power and the army of each player. A building that the sea has stopped makes nothing and uses nothing.</summary>
    private void CountPower()
    {
        foreach (PlayerState player in Players) player.PowerMade = player.PowerUsed = player.Supply = 0;
        for (int i = 0; i < World.Count; i++)
        {
            if (!World.Alive[i]) continue;
            PlayerState player = Players[World.Player[i]];
            if (!World.IsCopy(i)) player.Supply += World.TypeOf(i).Supply;
            if (World.IsStopped(i) || IsSupplied(i) && !IsOnTheGrid(i)) continue;
            int power = World.TypeOf(i).Power;
            if (World.TypeOf(i).Plugs > 0 && !World.IsPluggedIn(i)) continue;
            if (power > 0) player.PowerMade += power; else player.PowerUsed -= power;
        }
        if (!HasBases) return;
        for (int p = 0; p < Players.Length; p++)
        {
            PlayerState player = Players[p];
            if (Trial) player.PowerMade += player.PowerUsed;
            if (IsDark(p)) player.PowerMade = 0;
            foreach (Job job in player.Queue) if (job.Work > 0) player.Supply += World.Types[job.Type].Supply;
            if (player.LowPower != player.WasShort) Tell(player.LowPower ? EventKind.LowPower : EventKind.PowerBack, p, -1);
            player.WasShort = player.LowPower;
            World.SetPower(p, !player.LowPower);
        }
        for (int i = 0; i < World.Count; i++)
            if (World.Alive[i] && World.Kind[i] == Mover.Fixed) World.NoPower[i] = (World.TypeOf(i).Damage > 0 || World.TypeOf(i).Dome > 0) && World.TypeOf(i).Power < 0 && Players[World.Player[i]].LowPower && !World.IsFed(i) && !IsSupplied(i);
    }

    private void RunEconomy()
    {
        int tick = World.Tick;
        if (tick % Tide.TicksPerSecond == 0)
        {
            foreach (PlayerState player in Players) player.NextSecond(tick);
            // Who holds a vent sees what happens there, so an extractor can be put on it when the units have gone on.
            for (int v = 0; v < Owner.Length; v++)
                if (Owner[v] >= 0) World.Views[Owner[v]].Light(World.X.Length + v, World.Map.Vents[v].X, World.Map.Vents[v].Y, TeamView.Tower, VentSight, tick + Tide.TicksPerSecond + 1);
        }
        Pump();
        CollectSalvage();
        PayForParts();
        for (int p = 0; p < Players.Length; p++) Work((_first + p) % Players.Length);
        if (tick % MendEvery == 0) { MendBase(); MendArmy(); }
    }

    private void Pump()
    {
        Array.Fill(Extractors, -1);
        for (int i = 0; i < World.Count; i++)
        {
            if (!World.Alive[i] || World.TypeOf(i).Income == 0) continue;
            int vent = World.TypeOf(i).OnVent ? Array.FindIndex(World.Map.Vents, v => v.Cell == World.CellOf(i)) : -1;
            if (vent >= 0) Extractors[vent] = i;
            // What a hacked extractor pumps goes to whoever has hacked it.
            int owner = World.HackerOf(i) is >= 0 and var hacker ? World.Player[hacker] : World.Player[i];
            bool oil = World.TypeOf(i).Role == Role.OilRefinery;
            if (!World.Offline[i] && !World.IsFolding(i)) Players[owner].Owe(World.TypeOf(i).Income * Players[owner].Bonus.Income / 100 * (vent >= 0 ? VentShare(owner) : oil ? OilShareOf(i) : 100), vent >= 0 ? Source.Vents : oil ? Source.Oil : Source.Base);
        }
        // The staff of a lost command structure gets away and goes on earning the little it did, so nobody is stuck for good.
        for (int p = 0; p < Players.Length; p++) if (LacksCommand(p)) Players[p].Owe(World.Types[Own(p, Role.Command)].Income * Players[p].Bonus.Income / 100 * 100, Source.Base);
        PumpLandmarks();
        const int minute = 60 * Tide.TicksPerSecond * 100;
        foreach (PlayerState player in Players)
        {
            if (player.Owed < minute) continue;
            player.Earn(player.Owed / minute, World.Tick, null);
            player.Owed %= minute;
        }
    }

    // ---- Work ----

    /// <summary>The work in a type, in 1/100 ticks.</summary>
    private int WorkIn(int type) => World.Types[type].BuildTicks * 100;

    /// <summary>How far a job is, from 0 to 1000.</summary>
    public int Progress(Job job) => job.Ready ? 1000 : (int)(job.Work * 1000L / Math.Max(1, WorkIn(job.Type)));

    /// <summary>Ticks until a job of the queue is done, with those before it and the power of now. Money is not counted: nobody knows what will come.</summary>
    /// <param name="index">The place of the job in the queue of the player.</param>
    public int TicksLeft(int player, int index)
    {
        Job job = Players[player].Queue[index];
        int work = WorkBefore(player, job.Maker, IsBeside(job.Type, job.Maker), index + 1).Last;
        return (work + Pace(player, job.Type) - 1) / Pace(player, job.Type);
    }

    /// <summary>Ticks until something would be done that is ordered now, or -1 when nobody makes it.</summary>
    public int TicksFor(int player, int type)
    {
        int maker = MakerFor(player, type);
        return maker < 0 ? -1 : QueueTicks(player, maker, type) + WorkIn(type) / Pace(player, type);
    }

    private int QueueTicks(int player, int maker, int type)
    {
        int work = WorkBefore(player, maker, IsBeside(type, maker), Players[player].Queue.Count).Free;
        return (work + Pace(player, type) - 1) / Pace(player, type);
    }

    /// <summary>Goes through the first jobs of a queue as the building will: whatever is next starts where something is done first.</summary>
    /// <returns>The work until the building can start one more, and until the last of these jobs is done.</returns>
    private (int Free, int Last) WorkBefore(int player, int maker, bool beside, int jobs)
    {
        Span<int> places = stackalloc int[Players[player].AtOnce];
        places.Clear();
        int last = 0;
        for (int n = 0; n < jobs; n++)
        {
            Job job = Players[player].Queue[n];
            if (job.Maker != maker || IsBeside(job.Type, maker) != beside) continue;
            int next = 0;
            for (int p = 1; p < places.Length; p++) if (places[p] < places[next]) next = p;
            if (!job.Ready) places[next] += WorkIn(job.Type) - job.Work;
            last = places[next];
        }
        int free = int.MaxValue;
        foreach (int place in places) free = Math.Min(free, place);
        return (free, last);
    }

    /// <summary>Work done in a tick on something of a type. Too little power halves it.</summary>
    private int Pace(int player, int type) => Players[player].Bonus.Speed * (World.Types[type].IsBuilding ? 100 : Players[player].Bonus.Factories) / 100 / (Players[player].LowPower ? 2 : 1);

    private bool IsDefence(int type) => World.Types[type].Tab == Tab.Defences;

    /// <summary>What a building works on beside its first job: defences, and a new command structure, which must not wait for ten squads.</summary>
    private bool IsBeside(int type, int maker) => IsDefence(type) || IsGuest(type, maker);

    /// <summary>Whether an extractor can be put down anywhere. While it cannot, it holds up nobody.</summary>
    private bool HasFreeVent(int player)
    {
        for (int v = 0; v < Owner.Length; v++) if (Owner[v] == World.SideOf(player) && !World.Map.IsBlocked(World.Map.Vents[v].Cell)) return true;
        return false;
    }

    /// <summary>Every building works on its first job, or on the first few (PlayerState.AtOnce), and the one that makes buildings also on its first defences. The price is taken bit by bit.</summary>
    private void Work(int p)
    {
        PlayerState player = Players[p];
        int next = NextToPay(p); // the only one that gets money, or -1
        if (next >= 0) player.Turn = (player.Queue[next].Type, player.Queue[next].Maker);
        _busy.Clear();
        bool poor = false, saves = false; // saves: a new command structure waits for money, and nothing else may take it
        for (int n = 0; n < player.Queue.Count; n++)
        {
            Job job = player.Queue[n];
            if (!TakesItsTurn(p, job))
            {
                if (!job.Ready && job.State != JobState.Waiting) player.Queue[n] = job with { State = JobState.Waiting }; // the player has just asked for fewer at once, or something went before it
                continue;
            }
            if (job.Ready) continue;
            int maker = World.SlotOf(job.Maker), all = WorkIn(job.Type), cost = PriceOf(p, job.Type);
            JobState state = StopOf(p, job);
            if (state == JobState.Working)
            {
                int work = Math.Min(all, job.Work + Pace(p, job.Type)), due = (int)(((long)cost * work + all - 1) / all) - job.Paid;
                if (due > player.Money || (saves || next >= 0 && next != n) && due > 0) { state = JobState.NoMoney; poor = true; saves |= IsRebuilt(p, job.Type); }
                else
                {
                    Spend(player, due);
                    if (job.Work == 0) player.Supply += World.Types[job.Type].Supply;
                    job = job with { Work = work, Paid = job.Paid + due };
                    if (due > 0 && player.Had.Count > 0) NoteTurn(player, job, due);
                }
            }
            if (job.Work < all) { player.Queue[n] = job with { State = state }; continue; }
            if (World.Types[job.Type].Upgrade is { } upgrade)
            {
                World.Grant(p, upgrade);
                player.Queue.RemoveAt(n--);
                Tell(EventKind.Upgraded, p, job.Type);
                continue;
            }
            if (World.Types[job.Type].IsBuilding)
            {
                player.Queue[n] = job with { State = JobState.Ready };
                Tell(EventKind.Ready, p, job.Type);
            }
            else if (World.Types[job.Type].Mover == Mover.Land && World.Map.IsClosed(Mover.Land, World.CellOf(maker), World.Tick)) player.Queue[n] = job with { State = JobState.WaitsForEbb };
            else if (Deliver(job.Type, maker)) player.Queue.RemoveAt(n--);
            else player.Queue[n] = job with { State = JobState.MapFull };
        }
        if (!poor) player.Turn = null;
        if (player.Had.Count > 0 && player.Money > 10 * Short) player.Had.Clear(); // there is enough again
        if (poor && !player.WasPoor) Tell(EventKind.NoMoney, p, -1);
        player.WasPoor = poor;
    }

    /// <summary>A new unit starts inside its factory and drives to the rally point, or out to the front.</summary>
    private bool Deliver(int type, int maker)
    {
        int unit = World.AddInside(type, maker);
        if (unit < 0) return false;
        if (World.Types[type].IsGiant) _raised[World.Player[maker]] = true;
        if (GoesToThief(maker, unit)) return true;
        int goal = World.Rally[maker];
        if (goal < 0) goal = World.FrontOf(maker, unit);
        World.ComesOutOf(unit, maker);
        World.Give(new Command(World.Player[maker], OrderKind.Move, Math.Clamp(goal, 0, Map.Cells - 1), -1, [World.IdOf(unit)]));
        return true;
    }

    // ---- Repairs ----

    private void MendBase()
    {
        for (int i = 0; i < World.Count; i++)
        {
            if (!World.Alive[i] || !World.Repairing[i] || World.IsStopped(i)) continue;
            PlayerState player = Players[World.Player[i]];
            int share = MendBuildings * MendEvery / Tide.TicksPerSecond * player.Bonus.Repair / 100;
            // What is less than one brine-fire waits for the next time.
            long due = _debt[i] + (long)Worth(i) * MendCost * share;
            int cost = (int)(due / 1_000_000);
            if (player.Money < cost) continue;
            _debt[i] = (int)(due % 1_000_000);
            Spend(player, cost);
            World.Mend(i, share);
            if (World.Health[i] == World.TypeOf(i).Health * 100) World.Repairing[i] = false;
        }
    }

    /// <summary>A factory repairs the kind of units it makes when they stand near it and are left in peace.</summary>
    private void MendArmy()
    {
        for (int i = 0; i < World.Count; i++)
        {
            if (!World.Alive[i] || World.Kind[i] == Mover.Fixed || World.IsAboard(i) || World.Health[i] == World.TypeOf(i).Health * 100 || World.Quiet(i) < 5 * Tide.TicksPerSecond) continue;
            if (IsAtFactory(i)) World.Mend(i, MendUnits * MendEvery / Tide.TicksPerSecond * Players[World.Player[i]].Bonus.Repair / 100);
        }
    }

    /// <summary>Whether a unit stands where its side repairs it.</summary>
    public bool IsAtFactory(int unit)
    {
        // A jet is repaired where it lands, also on a field that was taken from the other union.
        UnitType type = World.TypeOf(unit);
        int team = World.Team[unit], x = World.X[unit], field = World.Air[unit] == AirState.Landed && type.NeedsPad ? World.FieldOf(unit) : -1;
        for (int f = 0; f < World.Count; f++)
        {
            if (!World.Types.Makes(World.Type[f]) && f != field || World.Team[f] != team || !World.Alive[f]) continue; // nearly all make nothing
            if (f == field && !World.IsStopped(f)) return true;
            UnitType factory = World.TypeOf(f);
            if (Math.Abs(World.X[f] - x) < MendRange + factory.Wide * Map.CellSize / 2 && Math.Abs(World.Y[f] - World.Y[unit]) < MendRange + factory.Deep * Map.CellSize / 2
                && type.MadeBy.Contains(World.Type[f]) && !World.IsStopped(f)) return true;
        }
        return false;
    }

    // ---- The end ----

    /// <summary>A player with allies who has lost everything that makes something hands over what is left, so that no vent stays blocked.</summary>
    private void HandOver()
    {
        for (byte p = 0; p < Players.Length; p++)
        {
            if (Players[p].Out || HasCore(p) || IsBaseless(p) || IsShared && (IsPerson(p) || p == Raider) || Isle != null && (IsPerson(p) || p == Raider) || IsForTwo && MissionPlan!.IsPerson(p) || PlaysOn(p)) continue;
            int ally = -1;
            for (int a = 0; a < Players.Length && ally < 0; a++) if (Setup.Players[a].Side == Setup.Players[p].Side && !Players[a].Out && HasCore(a)) ally = a;
            if (ally < 0) continue; // then the side has lost
            Players[p].Out = true;
            while (Players[p].Queue.Count > 0) GiveBack(Players[p], Players[p].Queue.Count - 1);
            Players[ally].Money += Players[p].Money;
            Players[p].Money = 0;
            World.EndCharms(p, ally);
            for (int i = 0; i < World.Count; i++) if (World.Alive[i] && World.Player[i] == p) World.Player[i] = (byte)ally;
            for (int n = 0; n < World.Breakups.Count; n++) if (World.Breakups[n].Player == p) World.Breakups[n] = World.Breakups[n] with { Player = (byte)ally };
            World.GiveWalls(p, (byte)ally);
            Tell(EventKind.PlayerOut, p, ally);
        }
    }

    /// <summary>Something that makes buildings or units, or a vehicle that can become a base.</summary>
    private bool HasCore(int player)
    {
        for (int i = 0; i < World.Count; i++) if (World.Alive[i] && World.Player[i] == player && World.TypeOf(i).KeepsAlive) return true;
        return false;
    }

    /// <summary>Whether a side has lost while others go on. With two sides the match ends instead.</summary>
    public bool IsOut(int side)
    {
        for (int p = 0; p < Players.Length; p++) if (Setup.Players[p].Side == side && !Players[p].Out) return false;
        return true;
    }

    /// <summary>
    /// A player is out when nothing is left that makes buildings or units, and no base vehicle, and a side when all its players are. The last side
    /// wins. When more than two were left, what the lost one still has goes with it, so that no turret or ship without a
    /// master stands in the way of the others.
    /// </summary>
    private void FindWinner()
    {
        Span<bool> stands = stackalloc bool[World.Sides];
        for (int i = 0; i < World.Count; i++) if (World.Alive[i] && World.TypeOf(i).KeepsAlive) stands[World.Team[i]] = true;
        int left = 0, winner = -1;
        for (int side = 0; side < stands.Length; side++) if (stands[side]) { left++; winner = side; }
        if (left == 1) { Winner = winner; return; }
        if (Setup.Leader is >= 0 and var leader && left == 2 && World.Sides == 2 && (Players[leader].Out || !HasCore(leader)) && !IsBaseless(leader)) { Winner = 1 - Setup.Players[leader].Side; return; }
        if (left == 0)
        {
            // Everybody who was still there has lost his last building in the same moment.
            int[] last = World.Sides == 2 ? [0, 1] : [.. Enumerable.Range(0, World.Sides).Where(side => !IsOut(side))];
            Winner = last[World.Random(last.Length)];
            return;
        }
        for (int side = 0; side < stands.Length; side++) if (!stands[side] && !IsOut(side)) Leave(side);
    }

    private void Leave(int side)
    {
        for (int p = 0; p < Players.Length; p++)
        {
            if (Setup.Players[p].Side != side) continue;
            while (Players[p].Queue.Count > 0) GiveBack(Players[p], Players[p].Queue.Count - 1);
            (Players[p].Out, Players[p].Money) = (true, 0);
            World.EndCharms(p);
        }
        for (int i = 0; i < World.Count; i++) if (World.Alive[i] && World.Team[i] == side) World.Remove(i, EventKind.Destroyed);
        World.Breakups.RemoveAll(ship => Setup.Players[ship.Player].Side == side);
        World.TakeUpMines(side);
        for (int n = 0; n < World.Walls.Count; n++) if (World.Walls[n].Side == side) World.RemoveWall(n, broken: true);
        for (int v = 0; v < Owner.Length; v++) if (Owner[v] == side) (Owner[v], Taker[v], Capture[v]) = (-1, -1, 0);
        if (World.Views.Count > 0) World.Views[side].Leave();
        Tell(EventKind.SideOut, side, -1);
    }
}
