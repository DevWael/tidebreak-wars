namespace TidebreakWars.Rules;

// Mines. Crews of engineers lay them on land, armed ships in the water. A mine goes off under the first enemy who touches
// it. The tide clears them: high water washes away what lies on the ground, and a sea mine that falls dry is gone too. What
// no tide reaches lasts a quarter of an hour. A side knows of a mine when it lays it, sees it laid, finds it or is hit by one of the
// field; then its units go round it. Engineers and drones clear what they come near.
public sealed partial class World
{
    public const int MineLasts = 15 * 60 * Tide.TicksPerSecond, MineArms = 3 * Tide.TicksPerSecond;
    private const int LayTicks = Tide.TicksPerSecond, NearEnough = 9_000;                   // mm from the place, when somebody stands on it
    private const int Touch = 1_500;                                                        // mm from the hull
    private const int CrewFinds = 26_000, DroneFinds = 30_000, SonarFinds = 40_000;         // mm
    private const int Clears = 11_000, ClearsAlone = 30_000;                                // mm: from where they work, and how far they go by themselves
    private const int FieldShown = 24_000;                                                  // mm: whoever is hit learns of the mines around
    private const int MineEvery = 3, FindEvery = 10, ClearEvery = Tide.TicksPerSecond;
    /// <summary>The number of a shot that nobody fired: this, less the player whose mine it was. So a mine never tells who laid it, and where he is.</summary>
    private const int FromMine = -2;

    /// <summary>All mines of the match, the oldest first.</summary>
    public readonly List<Mine> Mines = [];
    /// <summary>Who wants to put down a mine in this step, and where. The match takes the money and calls PutMine.</summary>
    internal readonly List<(int Unit, int Cell)> MineAsks = [];
    /// <summary>For each player: how many of his units have hit a mine, and the cell and tick of the last time.</summary>
    public readonly int[] MineHits = new int[MostPlayers], MineHitAt = new int[MostPlayers], MineHitWhen = new int[MostPlayers];
    private int _landMine = -1, _seaMine = -1;

    /// <summary>Whether a type lays mines, and for whom: ships that shoot lay them for ships, engineers for everybody on land.</summary>
    public static bool LaysMines(UnitType type) => type.Mover == Mover.Ship ? type.Damage > 0 : type.Repairs && !type.IsBuilding;
    public static bool LaysAtSea(UnitType type) => type.Mover == Mover.Ship;

    /// <summary>Whether a mine can lie on a cell now.</summary>
    public bool CanLieAt(bool sea, int cell) => MineField.CanLieAt(Map, sea, cell, Tick);

    public int MinesOf(int player)
    {
        int count = 0;
        foreach (Mine mine in Mines) if (mine.Player == player) count++;
        return count;
    }

    // ---- Laying ----

    /// <summary>Everybody gets a part of the field, one piece after the other, and walks it from the nearer end.</summary>
    private void ObeyMines(Command command, int[] units)
    {
        if (!Settings.Bases || command.Cell < 0 || !Map.Has(command.Cell)) return;
        foreach (bool sea in (ReadOnlySpan<bool>)[false, true])
        {
            List<int> left = [.. units.Where(i => LaysMines(TypeOf(i)) && LaysAtSea(TypeOf(i)) == sea && !IsCopy(i))];
            if (left.Count == 0) continue;
            List<int> places = MineField.Places(Map, sea, command.Cell, command.CellEnd >= 0 && Map.Has(command.CellEnd) ? command.CellEnd : command.Cell, command.Target == 1);
            places.RemoveAll(cell => !CanLieAt(sea, cell) || HasOwnMine(SideOf(command.Player), sea, cell));
            if (places.Count == 0) continue;
            int crews = Math.Min(left.Count, places.Count);
            for (int n = 0; n < crews; n++)
            {
                List<int> part = places.GetRange(places.Count * n / crews, places.Count * (n + 1) / crews - places.Count * n / crews);
                int crew = left[0];
                foreach (int i in left) if (Math.Min(Distance(i, part[0]), Distance(i, part[^1])) < Math.Min(Distance(crew, part[0]), Distance(crew, part[^1]))) crew = i;
                left.Remove(crew);
                if (Distance(crew, part[^1]) < Distance(crew, part[0])) part.Reverse();
                bool begins = !command.Queue || Order[crew] == OrderKind.None && !HasMore(crew) && !HasStanding(crew);
                if (!command.Queue) { _plan[crew].Clear(); Halt(crew); }
                foreach (int cell in part) _plan[crew].Add((OrderKind.LayMines, cell, -1, 0));
                if (!begins) continue;
                StartAfresh(crew, false);
                NextWaypoint(crew);
            }
        }
    }

    internal bool HasOwnMine(int side, bool sea, int cell)
    {
        long gap = (sea ? MineField.SeaGap : MineField.LandGap) * 6 / 10;
        foreach (Mine mine in Mines) if (mine.Side == side && mine.Sea == sea && Between(mine, Map.CentreX(cell), Map.CentreY(cell)) < gap * gap) return true;
        return false;
    }

    private static long Between(in Mine mine, int x, int y) => (long)(mine.X - x) * (mine.X - x) + (long)(mine.Y - y) * (mine.Y - y);

    /// <summary>Sets off to one place of a field. False: no mine can lie there any more.</summary>
    private bool BeginMine(int i, int cell)
    {
        if (!CanLieAt(LaysAtSea(TypeOf(i)), cell) || HasOwnMine(Team[i], LaysAtSea(TypeOf(i)), cell)) return false;
        _work[i] = 0;
        Go(i, OrderKind.LayMines, cell);
        if (Order[i] != OrderKind.LayMines) return false;
        _fireAt[i] = cell;
        return true;
    }

    /// <summary>Asked every tick while somebody has the order. On the way nothing happens; there it takes a second.</summary>
    private void LayMine(int i)
    {
        if (IsMoving(i) || _landsAt[i] != 0 || _queued[i] || _goal[i] >= 0 || _later[i] >= 0) return;
        int cell = _fireAt[i];
        bool sea = LaysAtSea(TypeOf(i));
        if (cell < 0 || !CanLieAt(sea, cell) || HasOwnMine(Team[i], sea, cell) || !Near(i, cell, NearEnough + TypeOf(i).Reach)) { LeaveMine(i); return; }
        if (IsSwimming(i)) { _work[i] = 0; return; }
        if (++_work[i] >= LayTicks && (_work[i] - LayTicks) % LayTicks == 0) MineAsks.Add((i, cell)); // without money it asks again a second later
    }

    /// <summary>A mission has mines on a line from the start of something: nobody saw who laid them.</summary>
    internal void LayLine(byte player, bool sea, int from, int to)
    {
        int side = SideOf(player);
        foreach (int cell in MineField.Places(Map, sea, from, to, area: false))
        {
            if (!CanLieAt(sea, cell)) continue;
            var mine = new Mine(Map.CentreX(cell), Map.CentreY(cell), player, (byte)side, sea, Tick, 1 << side);
            Mines.Add(mine);
            Mark(mine, side, 1);
        }
    }

    private void LeaveMine(int i)
    {
        _fireAt[i] = -1;
        _work[i] = 0;
        Halt(i);
        NextWaypoint(i);
    }

    /// <summary>The mine is paid: it lies there now.</summary>
    public void PutMine(int i, int cell)
    {
        bool sea = LaysAtSea(TypeOf(i));
        int known = 1 << Team[i];
        foreach (TeamView view in Views) if (view.Team != Team[i] && view.CanSee(i)) known |= 1 << view.Team; // whoever watches knows it
        var mine = new Mine(Map.CentreX(cell), Map.CentreY(cell), Player[i], Team[i], sea, Tick, known);
        Mines.Add(mine);
        for (int side = 0; side < Sides; side++) if (mine.IsKnownTo(side)) Mark(mine, side, 1);
        Note(EventKind.MineLaid, i, Player[i]);
        LeaveMine(i);
    }

    /// <summary>He may have no more of them: he stops here.</summary>
    internal void StopLaying(int i) { _plan[i].RemoveAll(p => p.Kind == OrderKind.LayMines); LeaveMine(i); }

    private void Mark(in Mine mine, int side, int sign) => Map.MarkMine(side, mine.Sea, mine.X, mine.Y, mine.Sea ? 10_000 : 6_000, sign * (mine.Side == side ? Map.OwnMine : Map.EnemyMine));

    // ---- What they do ----

    private readonly List<int> _seekers = [];       // who looks for mines, only during a step

    private void RunMines()
    {
        if (Mines.Count == 0) return;
        for (int n = Mines.Count - 1; n >= 0; n--)
        {
            Mine mine = Mines[n];
            if ((Tick + n) % MineEvery == 0 && Tick - mine.Born >= MineArms && TouchedBy(mine) is >= 0 and var victim) { GoOff(n, victim); continue; }
            if ((Tick + n) % Tide.TicksPerSecond != 0) continue;
            int cell = Map.CellAt(mine.X, mine.Y);
            if (Map.IsClosed(mine.Sea ? Mover.Ship : Mover.Land, cell, Tick) || Map.IsBlocked(cell)) EndMine(n, MineEnd.Washed);
            else if (Tick - mine.Born >= MineLasts) EndMine(n, MineEnd.Old);
        }
        if (Tick % FindEvery != 0) return;
        _seekers.Clear();
        for (int i = 0; i < Count; i++) if (Alive[i] && !IsAboard(i) && FindsMines(i, sea: true) + FindsMines(i, sea: false) > 0) _seekers.Add(i);
        if (_seekers.Count == 0) return;
        FindMines();
        if (Tick % ClearEvery == 0) ClearMines();
    }

    /// <summary>The enemy whose hull is on a mine, or -1.</summary>
    private int TouchedBy(in Mine mine)
    {
        int bx = mine.X / BucketSize, by = mine.Y / BucketSize;
        for (int cy = Math.Max(0, by - 1); cy <= Math.Min(BucketsY - 1, by + 1); cy++)
            for (int cx = Math.Max(0, bx - 1); cx <= Math.Min(BucketsX - 1, bx + 1); cx++)
                for (int i = _bucketHead[cy * BucketsX + cx]; i >= 0; i = _bucketNext[i])
                {
                    if (!Alive[i] || Team[i] == mine.Side || _landsAt[i] != 0) continue;
                    // A sea mine waits for a keel: who floats above the water or swims passes over it.
                    if (mine.Sea ? Kind[i] != Mover.Ship : Kind[i] is not (Mover.Land or Mover.Hover or Mover.Foot)) continue;
                    if (FarFrom(i, mine.X, mine.Y, Touch) < Touch) return i;
                }
        return -1;
    }

    /// <summary>It hurts whoever is on it, a little also those beside him, and his side knows the field from now on.</summary>
    private void GoOff(int n, int victim)
    {
        if (_landMine < 0) (_landMine, _seaMine) = (Array.FindIndex(Types.Weapons, w => w.Id == "land-mine"), Array.FindIndex(Types.Weapons, w => w.Id == "sea-mine"));
        Mine mine = Mines[n];
        TakeOut(n);
        // In the middle of the victim: a long ship would get less at its bow.
        Shots.Add(new Shot(mine.Sea ? _seaMine : _landMine, FromMine - mine.Player, mine.Side, 100, victim, IdOf(victim), X[victim], Y[victim], X[victim], Y[victim], Tick, Tick, true));
        if (KeepEvents) Events.Add(new Event(EventKind.MineHit, victim, mine.Player, mine.X, mine.Y));
        byte player = Player[victim];
        MineHits[player]++;
        (MineHitAt[player], MineHitWhen[player]) = (Map.CellAt(mine.X, mine.Y), Tick);
        for (int m = 0; m < Mines.Count; m++) if (Between(Mines[m], mine.X, mine.Y) < (long)FieldShown * FieldShown) Reveal(m, Team[victim]);
        GoRound(Team[victim]);
    }

    private void EndMine(int n, MineEnd how)
    {
        Mine mine = Mines[n];
        TakeOut(n);
        if (KeepEvents) Events.Add(new Event(EventKind.MineGone, (int)how, mine.Known, mine.X, mine.Y));
    }

    /// <summary>A side is out of the match: its mines go with it.</summary>
    internal void TakeUpMines(int side) { for (int n = Mines.Count - 1; n >= 0; n--) if (Mines[n].Side == side) EndMine(n, MineEnd.Old); }

    private void TakeOut(int n)
    {
        for (int side = 0; side < Sides; side++) if (Mines[n].IsKnownTo(side)) Mark(Mines[n], side, -1);
        Mines.RemoveAt(n);
    }

    /// <summary>A blast on the ground sets off the mines under it, whoever they belong to. So guns can clear a field too.</summary>
    private void SetOffMines(in Shot shot, Weapon gun)
    {
        if (shot.Shooter <= FromMine) return;
        long reach = gun.Blast > 0 ? gun.Blast : shot.Target < 0 ? Contact : 0;
        if (reach == 0) return;
        for (int n = Mines.Count - 1; n >= 0; n--) if (Between(Mines[n], shot.ToX, shot.ToY) < reach * reach) EndMine(n, MineEnd.Shot);
    }

    // ---- Finding and clearing ----

    private int FindsMines(int i, bool sea)
    {
        UnitType type = TypeOf(i);
        if (IsCopy(i) || _stunned[i]) return 0;
        if (type.IsDrone && !type.OneWay) return DroneFinds;
        if (type.Repairs && !type.IsBuilding) return CrewFinds;
        return sea && !type.IsBuilding ? Math.Min(SonarFinds, type.Sonar) : 0;
    }

    /// <summary>Who takes mines away: a drone every kind, a crew those on land.</summary>
    private bool ClearsMines(int i, bool sea) => TypeOf(i) is { IsDrone: true, OneWay: false } ? !IsJammed(i) : TypeOf(i) is { Repairs: true, IsBuilding: false } && !sea && !IsSwimming(i) && _landsAt[i] == 0;

    /// <summary>Whether a unit is of a kind that clears mines.</summary>
    public bool CanClear(int i) => TypeOf(i) is { IsDrone: true, OneWay: false } or { Repairs: true, IsBuilding: false };

    private void Reveal(int n, int side)
    {
        Mine mine = Mines[n];
        if (mine.IsKnownTo(side)) return;
        Mines[n] = mine with { Known = mine.Known | 1 << side };
        Mark(mine, side, 1);
    }

    private void FindMines()
    {
        int news = 0;
        foreach (int i in _seekers)
            for (int n = 0; n < Mines.Count; n++)
            {
                if (Mines[n].IsKnownTo(Team[i])) continue;
                long reach = FindsMines(i, Mines[n].Sea);
                if (Between(Mines[n], X[i], Y[i]) >= reach * reach) continue;
                Reveal(n, Team[i]);
                news |= 1 << Team[i];
            }
        for (int side = 0; news >> side != 0; side++) if ((news >> side & 1) != 0) GoRound(side);
    }

    /// <summary>A side has learnt of mines: whoever has a way over them looks for another one, once.</summary>
    private void GoRound(int side)
    {
        for (int i = 0; i < Count; i++)
        {
            if (!Alive[i] || Team[i] != side || !IsMoving(i) || Kind[i] is Mover.Air or Mover.Fixed || Map.MineCost(side, Kind[i]) is not { } costs) continue;
            List<PathFinder.Stop> path = _path[i];
            for (int n = _next[i]; n < path.Count; n++) if (costs[path[n].Cell] >= Map.EnemyMine) { Request(i); break; }
        }
    }

    /// <summary>One mine a second for each of them, the nearest. Who has nothing to do goes to those near his post.</summary>
    private void ClearMines()
    {
        foreach (int i in _seekers)
        {
            // A drone has to hover for that: one that flies past only finds them.
            int best = Kind[i] == Mover.Air && _moved[i] ? -1 : NearestMine(i, X[i], Y[i], Clears);
            if (best >= 0) { EndMine(best, MineEnd.Cleared); _lastSeen[i] = Tick; continue; }
            if (Order[i] != OrderKind.None || _queued[i] || _step[i] >= 0 || Stances[i] is Stance.HoldFire or Stance.HoldGround || HasStanding(i) || Kind[i] == Mover.Foot && IsSwimming(i)) continue;
            int post = _guard[i] >= 0 ? _guard[i] : CellOf(i);
            best = NearestMine(i, Map.CentreX(post), Map.CentreY(post), ClearsAlone);
            if (best < 0) continue;
            int cell = Map.CellAt(Mines[best].X, Mines[best].Y), place = FiringPlace(i, cell, reach: Clears - 2000);
            if (place < 0 || !CanStand(i, place, Numbers.Sqrt(Distance(i, place)) / SpeedOf(i))) continue;
            if (_guard[i] < 0) _guard[i] = CellOf(i);
            _lastSeen[i] = Tick;
            Step(i, place);
        }
    }

    private int NearestMine(int i, int x, int y, long reach)
    {
        int best = -1;
        long nearest = reach * reach;
        for (int n = 0; n < Mines.Count; n++)
            if (Mines[n] is var mine && mine.Side != Team[i] && mine.IsKnownTo(Team[i]) && Between(mine, x, y) is var far && far < nearest && ClearsMines(i, mine.Sea)) (nearest, best) = (far, n);
        return best;
    }

    private void AddMines(ref Hash hash)
    {
        foreach (Mine mine in Mines) { hash.Add((long)mine.X << 32 | (uint)mine.Y); hash.Add((long)mine.Born << 32 | (uint)(mine.Known << 8 | mine.Player << 1 | (mine.Sea ? 1 : 0))); }
        foreach (int hits in MineHits) if (hits > 0) hash.Add(hits);
    }
}
