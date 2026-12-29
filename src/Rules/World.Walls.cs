namespace TidebreakWars.Rules;

// Walls in a match: how they grow, what breaks them, and how units get through those of an enemy. A way may lead through an
// enemy's wall (PathFinder.Walls.cs). Whoever comes to it in this way stops where his weapon reaches it and shoots it down.
// So guns with a long reach begin first, and whoever does much harm to buildings is quicker and takes this way more often.
public sealed partial class World
{
    private const int WallStray = 25;               // percent of its harm that a shot does to walls beside its target
    private const int LooksAhead = 60;              // stops of its way in which a unit looks for a wall
    private const int LeastBreak = 2 * Tide.TicksPerSecond, MostBreak = 60 * Tide.TicksPerSecond; // what breaking through counts for in the search
    private const int Helpers = 3;                  // so many are supposed to shoot at the same piece

    /// <summary>Every piece that was ever built. Those that are Gone stay in the list, so that numbers never move.</summary>
    public readonly List<Wall> Walls = [];
    private int _lines;                             // how many lines were built
    private int _wallsGrow;                         // pieces that grow or are repaired now
    private readonly int[] _breach;                 // the number of the piece that a unit shoots at now, plus one, or 0
    private readonly int[] _siege;                  // the cell of a wall that it was ordered to break, plus one, or 0

    /// <summary>The piece of a wall that a unit shoots at now, or -1.</summary>
    public int BreaksAt(int i) => _breach[i] - 1;
    /// <summary>Whether soldiers are on top of a wall, on their way over it.</summary>
    public bool IsOnWall(int i) => Map.HasWalls && Kind[i] == Mover.Foot && Map.IsWalled(Team[i], CellOf(i));
    /// <summary>The middle of a piece, in mm.</summary>
    public (int X, int Y) MiddleOf(Wall wall) => (Map.CentreX(wall.Cell) + Map.CellSize / 2, Map.CentreY(wall.Cell) + Map.CellSize / 2);
    /// <summary>A number for a new line of wall.</summary>
    internal int NextLine() => ++_lines;

    /// <summary>What a blow does to a wall, in 1/100 of a hit point: as much as to a building.</summary>
    private int HarmToWall(Weapon gun) => Types.Harm(gun, _wall) is var harm && gun.IsLaser && Toll.Lasers != 100 ? harm * Toll.Lasers / 100 : harm;

    // ---- Building and losing them ----

    /// <param name="turn">Its place in the line: the first ones come up first.</param>
    internal void RaiseWall(int cell, byte player, int line, bool gate, int turn)
    {
        int number = Walls.FindIndex(w => w.Gone && w.SeenBy == 0);
        Wall wall = number < 0 ? new Wall() : Walls[number];
        if (number < 0) { number = Walls.Count; Walls.Add(wall); }
        (wall.Cell, wall.Player, wall.Side, wall.Line, wall.Gate, wall.Gone, wall.SeenBy) = (cell, player, _sides[player], line, gate, false, 0);
        (wall.Health, wall.Due, wall.Rises, wall.HitAt) = (Wall.Full * 10, Wall.Full * 90, Wall.RisesFor + turn * 2, -10_000);
        _wallsGrow++;
        Map.SetWall(cell, number, wall.Side, gate);
        for (int i = 0; i < Count; i++)
        {
            if (!Alive[i] || Kind[i] is Mover.Fixed or Mover.Air or Mover.Foot || _landsAt[i] != 0) continue;
            if (Map.WallAt(CellOf(i)) == number && Map.IsWalled(Team[i], CellOf(i))) MakeRoom(i);
            else if (IsMoving(i) && Crosses(i, number)) Request(i);
        }
        NoteWall(EventKind.WallUp, number);
    }

    private bool Crosses(int i, int number)
    {
        List<PathFinder.Stop> path = _path[i];
        for (int n = _next[i]; n < path.Count; n++) if (Map.WallAt(path[n].Cell) == number) return true;
        return false;
    }

    /// <summary>All walls that still grow are whole now: those with which a match starts.</summary>
    internal void FinishWalls()
    {
        foreach (Wall wall in Walls) if (wall.Rises > 0) (wall.Health, wall.Due, wall.Rises) = (wall.Health + wall.Due, 0, 0);
        _wallsGrow = 0;
    }

    /// <summary>A wall becomes a gate, or a gate a wall.</summary>
    internal void SetGate(int number, bool gate)
    {
        Wall wall = Walls[number];
        wall.Gate = gate;
        Map.SetWall(wall.Cell, number, wall.Side, gate);
        NoteWall(EventKind.WallUp, number);
    }

    /// <summary>Whoever has lost everything leaves his walls to an ally, as his other things.</summary>
    internal void GiveWalls(int from, byte to) { foreach (Wall wall in Walls) if (!wall.Gone && wall.Player == from) wall.Player = to; }

    /// <param name="broken">Somebody shot it down. Otherwise it was sold.</param>
    internal void RemoveWall(int number, bool broken)
    {
        Wall wall = Walls[number];
        if (wall.Gone) return;
        wall.Gone = true;
        if (wall.Rises > 0) { wall.Rises = 0; _wallsGrow--; }
        Map.SetWall(wall.Cell, -1, 0, false);
        NoteWall(broken ? EventKind.WallDown : EventKind.WallSold, number);
        // Whoever is at work beside it goes through the hole now.
        (int x, int y) = MiddleOf(wall);
        for (int i = 0; i < Count; i++)
        {
            if (!Alive[i] || _breach[i] == 0 && !(IsMoving(i) && Map.IsEnemyWall(Team[i], _path[i][_next[i]].Cell))) continue;
            _breach[i] = 0;
            if (IsMoving(i) && Math.Abs(X[i] - x) < 80_000 && Math.Abs(Y[i] - y) < 80_000) Request(i);
        }
    }

    /// <summary>Begins to repair a piece. Whoever orders it has paid.</summary>
    internal void MendWall(int number)
    {
        if (Walls[number].Rises == 0) _wallsGrow++;
        (Walls[number].Rises, Walls[number].Due) = (Wall.RisesFor, Wall.Full * 100 - Walls[number].Health);
    }

    /// <summary>Once in every tick: they grow, and the sides look at them.</summary>
    private void RunWalls()
    {
        if (_wallsGrow > 0)
            foreach (Wall wall in Walls)
            {
                if (wall.Rises == 0) continue;
                if (wall.Rises <= Wall.RisesFor)
                {
                    int more = wall.Rises == 1 ? wall.Due : Math.Min(wall.Due, wall.Due / wall.Rises);
                    (wall.Health, wall.Due) = (wall.Health + more, wall.Due - more);
                }
                if (--wall.Rises == 0) _wallsGrow--;
            }
        if (Tick % 8 != 0) return;
        foreach (Wall wall in Walls)
        {
            if (wall.Gone && wall.SeenBy == 0) continue;
            foreach (TeamView view in Views)
            {
                int bit = 1 << view.Team;
                if (!wall.Gone && view.Team != wall.Side && view.Sees(wall.Cell)) wall.ShowTo(view.Team);
                if (view.Team == wall.Side && !wall.Gone || (wall.SeenBy & bit) != 0 == !wall.Gone || !view.Sees(wall.Cell)) continue;
                wall.SeenBy ^= bit;
            }
        }
    }

    // ---- Harm ----

    /// <summary>Takes health from a piece, in 1/100 of a hit point.</summary>
    internal void HurtWall(int number, long harm)
    {
        Wall wall = Walls[number];
        if (wall.Gone || harm <= 0) return;
        (wall.Health, wall.HitAt) = ((int)Math.Max(0, wall.Health - harm), Tick);
        if (wall.Health == 0) RemoveWall(number, broken: true);
    }

    /// <summary>Does harm to every piece near a place.</summary>
    /// <param name="harm">What it does at a distance in mm, in 1/100 of a hit point.</param>
    internal void HurtWalls(int x, int y, int reach, Func<int, long> harm)
    {
        if (!Map.HasWalls) return;
        for (int n = 0; n < Walls.Count; n++)
        {
            if (Walls[n].Gone) continue;
            int far = FarFromWall(Walls[n], x, y);
            if (far <= reach) HurtWall(n, harm(far));
        }
    }

    /// <summary>Every piece whose middle lies there is broken.</summary>
    internal void LoseWalls(Func<int, int, bool> under)
    {
        if (Map.HasWalls) for (int n = 0; n < Walls.Count; n++) if (!Walls[n].Gone && MiddleOf(Walls[n]) is var (x, y) && under(x, y)) HurtWall(n, int.MaxValue / 4);
    }

    /// <summary>Lava runs over walls.</summary>
    internal void HurtWallsOn(HashSet<int> cells)
    {
        if (Map.HasWalls) for (int n = 0; n < Walls.Count; n++) if (!Walls[n].Gone && cells.Contains(Walls[n].Cell)) HurtWall(n, int.MaxValue / 4);
    }

    private int FarFromWall(Wall wall, int x, int y)
    {
        (int mx, int my) = MiddleOf(wall);
        long dx = Math.Max(0, Math.Abs((long)mx - x) - Map.CellSize), dy = Math.Max(0, Math.Abs((long)my - y) - Map.CellSize);
        return dx > 1_000_000 || dy > 1_000_000 ? int.MaxValue : Numbers.Sqrt(dx * dx + dy * dy);
    }

    // The target of a shot at a wall is a number below -1: see LaunchAtWall.
    private static bool IsAtWall(Shot shot) => shot.TargetId <= -2;

    /// <summary>What a shot does to walls: all of it to the piece it was aimed at, and a part to those beside its target.</summary>
    private void StrikeWalls(Shot shot, Weapon gun)
    {
        if (!Map.HasWalls) return;
        long full = (long)HarmToWall(gun) * shot.Power / 100;
        int aimed = IsAtWall(shot) ? -2 - shot.TargetId : shot.Target < 0 && Map.WallAt(Map.CellAt(shot.ToX, shot.ToY)) is >= 0 and var there ? there : -1;
        // Its number may belong to another piece by now, somewhere else.
        if (aimed >= 0 && FarFromWall(Walls[aimed], shot.ToX, shot.ToY) > 0) aimed = -1;
        if (aimed >= 0) HurtWall(aimed, full);
        if (gun.Blast == 0) return;
        // Only the cells that the blast can reach. A piece counts at its north-west cell.
        int reach = gun.Blast, cells = reach / Map.CellSize + 2, x = shot.ToX / Map.CellSize, y = shot.ToY / Map.CellSize;
        for (int cy = Math.Max(0, y - cells); cy <= Math.Min(Map.Height - 1, y + cells); cy++)
            for (int cx = Math.Max(0, x - cells); cx <= Math.Min(Map.Width - 1, x + cells); cx++)
            {
                if ((cx & 1) != 0 || (cy & 1) != 0 || Map.WallAt(cy * Map.Width + cx) is not (>= 0 and var piece) || piece == aimed) continue;
                int far = FarFromWall(Walls[piece], shot.ToX, shot.ToY);
                if (far < reach) HurtWall(piece, full * WallStray / 100 * (1000 - 750L * far / reach) / 1000);
            }
    }

    // ---- Breaking through ----

    /// <summary>For the search: how long a unit needs for a piece, together with others of its group. Who has no weapon for it counts a minute.</summary>
    private int BreakTime(int i)
    {
        if (!Map.HasWalls || Kind[i] == Mover.Foot || TypeOf(i).Guns.Length == 0) return MostBreak;
        Weapon gun = TypeOf(i).Guns[0];
        long blow = (long)HarmToWall(gun) * gun.Volley * PowerOf(i) / 100;
        return blow <= 0 ? MostBreak : (int)Math.Clamp(Wall.Full * 100L * Math.Max(1, gun.Reload) / blow / Helpers, LeastBreak, MostBreak);
    }

    private bool CanBreak(int i) => TypeOf(i).Guns.Length > 0 && !TypeOf(i).Jet && Kind[i] is not (Mover.Air or Mover.Fixed or Mover.Foot) && !TypeOf(i).OnlySinks && HarmToWall(TypeOf(i).Guns[0]) > 0;

    /// <summary>
    /// Whether a unit is busy with a wall in this tick. Asked before it looks for other targets. An enemy in its reach comes
    /// first for whoever attacks. Whoever only wants to get through shoots at the wall.
    /// </summary>
    private bool WorksAtWall(int i)
    {
        if (_siege[i] != 0 && Order[i] != OrderKind.ForceFire) _siege[i] = 0;
        if (Order[i] == OrderKind.ForceFire)
        {
            // The order to break a wall ends when it is broken.
            int cell = _fireAt[i];
            if (cell >= 0 && Map.IsEnemyWall(Team[i], cell)) _siege[i] = cell + 1;
            else if (_siege[i] != 0 && _siege[i] == cell + 1) { _siege[i] = 0; Halt(i); NextWaypoint(i); }
            // On its way there it breaks through like everybody else.
            if (Order[i] == OrderKind.ForceFire && (!IsMoving(i) || Near(i, cell, RangeOf(i)))) { _breach[i] = 0; return false; }
        }
        if ((Tick + _beat[i]) % 4 == 0 || _breach[i] != 0 && Walls[_breach[i] - 1].Gone) _breach[i] = WallAhead(i) + 1;
        if (_breach[i] == 0) return false;
        bool fights = Order[i] is OrderKind.None or OrderKind.AttackMove or OrderKind.Attack;
        if (Aim[i] >= 0 && fights && (Tick + _beat[i]) % LookEvery != 0 && Shows(i, Aim[i]) && InRange(i, Aim[i])) { _breach[i] = 0; return false; }
        if (fights && (Tick + _beat[i]) % LookEvery == 0 && Stances[i] != Stance.HoldFire && ChooseTarget(i) is >= 0 and var enemy) { Aim[i] = enemy; _breach[i] = 0; return false; }
        Aim[i] = -1;
        int number = _breach[i] - 1;
        Weapon gun = TypeOf(i).Guns[0];
        (int x, int y) = MiddleOf(Walls[number]);
        FaceTowards(i, x - X[i], y - Y[i]);
        if (!IsLoaded(i, gun, -1) || !CanFire(i, gun)) return true;
        if (KeepEvents) Events.Add(new Event(EventKind.GroundShot, i, gun.Index, x, y));
        LaunchAtWall(i, gun, number);
        return true;
    }

    /// <summary>A volley for a wall. It spares friends beside it, as a shot at a unit does.</summary>
    private void LaunchAtWall(int i, Weapon gun, int number)
    {
        (int x, int y) = MiddleOf(Walls[number]);
        int first = Shots.Count;
        Launch(i, gun, -1, x, y);
        for (int n = first; n < Shots.Count; n++) Shots[n] = Shots[n] with { TargetId = -2 - number };
    }

    /// <summary>Whoever has no weapon for it, such as a truck, does not wait before the wall of an enemy for ever.</summary>
    private bool GivesUpAtWall(int i)
    {
        if (!Map.HasWalls || _idle[i] < 2 || Kind[i] == Mover.Foot || WallAhead(i) >= 0 || !Map.IsEnemyWall(Team[i], _path[i][_next[i]].Cell)) return false;
        Halt(i);
        NextWaypoint(i);
        return true;
    }

    /// <summary>The first wall on the way of a unit, when it stands near enough to shoot at it, or -1. Beside it a weaker piece will do as well, so that all shoot at the same one.</summary>
    private int WallAhead(int i)
    {
        if (!IsMoving(i) || !CanBreak(i) || Locked[i] || IsSwimming(i)) return -1;
        List<PathFinder.Stop> path = _path[i];
        int reach = Math.Max(Map.CellSize * 3, RangeOf(i) - 2000), last = Math.Min(path.Count, _next[i] + LooksAhead);
        for (int n = _next[i]; n < last; n++)
        {
            int cell = path[n].Cell;
            // Mostly there is none, so how near a cell is gets asked for each eighth only, and for all of them when there is a wall.
            bool wall = Map.IsEnemyWall(Team[i], cell);
            if ((wall || (n - _next[i]) % 8 == 7) && !Near(i, cell, reach)) return -1;
            if (!wall) continue;
            for (int before = _next[i]; before < n; before++) if (!Near(i, path[before].Cell, reach)) return -1;
            int best = Map.WallAt(cell), corner = Walls[best].Cell;
            foreach (int beside in (ReadOnlySpan<int>)[corner - Wall.Wide, corner + Wall.Wide, corner - Wall.Wide * Map.Width, corner + Wall.Wide * Map.Width])
                if (Map.InGrid(beside) && Map.IsEnemyWall(Team[i], beside) && Map.WallAt(beside) is var other && Walls[other].Health < Walls[best].Health && Near(i, beside, reach)) best = other;
            return best; // also from nearer than its weapon likes: else it could be walled in
        }
        return -1;
    }

    private void NoteWall(EventKind kind, int number)
    {
        if (!KeepEvents) return;
        (int x, int y) = MiddleOf(Walls[number]);
        Events.Add(new Event(kind, number, Walls[number].Player, x, y));
    }

    private void AddWalls(ref Hash hash)
    {
        foreach (Wall wall in Walls)
        {
            hash.Add((long)wall.Cell << 32 | (uint)wall.Health);
            hash.Add((long)wall.Line << 32 | (uint)(wall.Rises << 16 | wall.Player << 8 | wall.Side << 4 | (wall.Gate ? 2 : 0) | (wall.Gone ? 1 : 0)));
            hash.Add((long)wall.SeenBy << 32 | (uint)wall.Due);
            hash.Add(wall.HitAt);
            for (int side = 0; side < MostPlayers; side++) if (wall.SeenAs(side) is (> 0, _) and var look) hash.Add((long)side << 32 | (uint)(look.Health << 1 | (look.Gate ? 1 : 0)));
        }
    }
}
