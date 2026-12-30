namespace TidebreakWars.Rules;

// Who has to wait for the sea does so out of the fire. The shortest way leads to the water's edge at once, and there a whole army stands
// for minutes before guns that it cannot reach. The wait belongs further back, at the last dry place on the way that no known gun reaches,
// and they leave it so that they are at the water when it opens. Nobody steps back for this: they do not go there in the first place.
public sealed partial class World
{
    private const int MostReach = 200_000;          // mm: before what shoots further there is no shelter
    private const int BesideReach = 12_000;         // mm: so far outside of the reach they stop, because a whole group stands there
    private const int ForgetsGuns = 60 * Tide.TicksPerSecond; // what drives is not where it was seen a minute ago

    private const int OutWithin = 120_000;          // mm: so far it looks for a place out of the fire
    private const int WorthLeaving = 25 * Tide.TicksPerSecond; // for a shorter wait it stays where it is
    private readonly int[] _leftFire;               // when it may look for one again

    private readonly Dictionary<(int Team, int Type), List<(int X, int Y, long Reach)>> _knownGuns = []; // of those who look for a way in this tick

    /// <summary>The guns that a side knows of and that can hit a type, with their reach squared.</summary>
    private List<(int X, int Y, long Reach)> KnownGuns(int team, int type)
    {
        List<(int X, int Y, long Reach)> guns = [];
        if (team >= Views.Count) return guns; // nobody looks in a test of crowds
        TeamView view = Views[team];
        for (int o = 0; o < Count; o++)
        {
            if (Team[o] == team || TypeOf(o) is not { Damage: > 0, Jet: false, OneWay: false } kind || Kind[o] == Mover.Air || !view.HasMet(o) || view.SawFall(o) || Types.GunFor(Type[o], type) is not { } gun) continue;
            bool seen = view.CanSee(o);
            (int x, int y, _, int tick) = seen ? (X[o], Y[o], 0, Tick) : view.LastSeen(o);
            if (!seen && !kind.IsBuilding && Tick - tick > ForgetsGuns) continue;
            long reach = BaseReach(o, gun);
            if (reach <= MostReach) guns.Add((x, y, (reach + BesideReach) * (reach + BesideReach)));
        }
        return guns;
    }

    private List<(int X, int Y, long Reach)> GunsNow(int team, int type)
    {
        if (!_knownGuns.TryGetValue((team, type), out var guns)) _knownGuns[(team, type)] = guns = KnownGuns(team, type);
        return guns;
    }

    /// <summary>Whether it waits for the sea, or drives to where it will, a known gun reaches it, and there is time enough to look for a better place. Asked every two seconds.</summary>
    private bool WantsOut(int i)
    {
        if (_gate[i] < Tick + WorthLeaving || Tick < _leftFire[i] || !Has(i, Wit.LeavesFire) || _step[i] >= 0 || Kind[i] is Mover.Air || !IsMoving(i) || !Map.NeverCloses(Kind[i], CellOf(i)) || !IsUnderGuns(GunsNow(Team[i], Type[i]), CellOf(i))) return false;
        _leftFire[i] = Tick + 15 * Tide.TicksPerSecond;
        return true;
    }

    private bool IsUnderGuns(List<(int X, int Y, long Reach)> guns, int cell)
    {
        long x = Map.CentreX(cell), y = Map.CentreY(cell);
        foreach ((int gx, int gy, long reach) in guns) if ((x - gx) * (x - gx) + (y - gy) * (y - gy) < reach) return true;
        return false;
    }

    /// <summary>Moves each wait of a way back to where no gun reaches, when there is such a place on the same dry land.</summary>
    /// <param name="asks">Somebody only asks what would happen. That leaves nothing behind.</param>
    internal void WaitInShelter(int team, int type, int speed, int start, int tick, List<PathFinder.Stop> path, bool asks = false)
    {
        Mover kind = Types[type].Mover;
        if (kind == Mover.Air || path.Count == 0) return;
        List<(int X, int Y, long Reach)>? guns = null;
        for (int gate = path.Count - 1; gate >= 0; gate--)
        {
            if (path[gate].NotBefore <= tick + 10 * Tide.TicksPerSecond) continue;
            guns ??= asks ? KnownGuns(team, type) : GunsNow(team, type);
            if (guns.Count == 0) return;
            int leave = gate, travel = 0, at = gate > 0 ? path[gate - 1].Cell : start;
            if (!IsUnderGuns(guns, at)) continue;
            while (leave > 0 && path[leave - 1].NotBefore == 0 && Map.NeverCloses(kind, path[leave - 1].Cell))
            {
                int next = path[leave - 1].Cell, before = leave > 1 ? path[leave - 2].Cell : start;
                leave--;
                travel += Numbers.Sqrt(Map.Between(next, before)) * 4 / 3 / Math.Max(1, speed);
                if (!IsUnderGuns(guns, before) && Map.IsSafe(team, kind, before)) break;
            }
            int shelter = leave > 0 ? path[leave - 1].Cell : start;
            if (leave == gate || IsUnderGuns(guns, shelter) || !Map.IsSafe(team, kind, shelter) || path[gate].NotBefore - travel <= tick) continue;
            path[leave] = path[leave] with { NotBefore = path[gate].NotBefore - travel };
        }
    }

    /// <summary>
    /// Somebody who waits at the water is shot at from there. When the sea takes its time, his way begins with one to the nearest dry place that no
    /// known gun reaches, and back again when it is time.
    /// </summary>
    private void LeaveFire(int i, List<PathFinder.Stop> path)
    {
        Mover kind = Kind[i];
        int gate = path.FindIndex(s => s.NotBefore > Tick), start = CellOf(i), team = Team[i];
        if (gate < 0 || path[gate].NotBefore < Tick + WorthLeaving || !Map.NeverCloses(kind, start)) return;
        List<(int X, int Y, long Reach)> guns = GunsNow(team, Type[i]);
        if (guns.Count == 0 || !IsUnderGuns(guns, start) || !IsUnderGuns(guns, gate > 0 ? path[gate - 1].Cell : start)) return;
        var from = new Dictionary<int, int> { [start] = -1 };
        var next = new Queue<int>();
        next.Enqueue(start);
        int shelter = -1;
        ReadOnlySpan<int> offsets = [-Map.Width - 1, -Map.Width, -Map.Width + 1, -1, 1, Map.Width - 1, Map.Width, Map.Width + 1];
        while (shelter < 0 && next.TryDequeue(out int cell))
        {
            CellsSearched++;
            int steps = Map.StepsFrom(kind, cell);
            for (int way = 0; way < 8; way++)
            {
                if ((steps >> way & 1) == 0) continue;
                int to = cell + offsets[way];
                if (from.ContainsKey(to) || !Map.NeverCloses(kind, to) || Map.IsBlocked(to) || Map.HasWalls && Map.IsWalled(team, to) || Map.Between(to, start) > (long)OutWithin * OutWithin) continue;
                from[to] = cell;
                next.Enqueue(to);
                if (IsUnderGuns(guns, to) || !Map.IsSafe(team, kind, to) || _finder.ReservedUntil[team][to] > Tick && _reservedBy[team][to] != i) continue;
                shelter = to;
                break;
            }
        }
        if (shelter < 0) return;
        List<PathFinder.Stop> way1 = [];
        int long1 = 0;
        for (int cell = shelter; cell != start; cell = from[cell]) { way1.Add(new PathFinder.Stop(cell, 0)); long1 += Numbers.Sqrt(Map.Between(cell, from[cell])); }
        int travel = long1 * 4 / 3 / Math.Max(1, SpeedOf(i));
        for (int n = 0; n < gate; n++) travel += Numbers.Sqrt(Map.Between(path[n].Cell, n > 0 ? path[n - 1].Cell : start)) * 4 / 3 / Math.Max(1, SpeedOf(i));
        // There and back has to leave some time out of the fire.
        if (path[gate].NotBefore - 2 * travel < Tick + WorthLeaving / 2) return;
        Reserve(i, shelter, path[gate].NotBefore - Tick);
        List<PathFinder.Stop> back = [.. way1.Skip(1), new PathFinder.Stop(start, 0)];
        back[0] = back[0] with { NotBefore = path[gate].NotBefore - travel };
        way1.Reverse();
        path.InsertRange(0, [.. way1, .. back]);
    }
}
