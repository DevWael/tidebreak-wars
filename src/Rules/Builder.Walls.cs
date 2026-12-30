namespace TidebreakWars.Rules;

// Where it builds walls. A wall is worth its money where the ground helps: a ramp or a pass near the base that a short line
// closes from one cliff to the other. There an enemy has to break through under fire or drive a long way round. It always asks for a
// gate, so its own army gets out. In open country a short line before its guns has to do. It looks at a few places each time
// it thinks, because nobody needs the answer at once.
public sealed partial class Builder
{
    private const int LongestGap = 16, ShortestGap = 3; // pieces
    private const int GapsApart = 30_000;           // mm between two of its walls
    private const int WallLooks = 20, WallRings = 15, WallStep = 6; // places looked at each time, how far out, and cells from one to the next
    private const int Window = 18;                  // cells around a line in which nobody may find a way round it
    private const int WallQuiet = 25 * Second;      // of peace before it repairs

    /// <param name="Score">How much good a wall does there for its price.</param>
    private readonly record struct Gap(int From, int To, long Score);

    private readonly List<Gap> _gaps = [];          // the best places for walls, the best one first
    private int _gapsBase = -1, _gapsLooked;        // the base that they belong to, and how many places it has looked at
    private int _wallRest, _visitors = -1;          // _visitors: the cell where it last saw an attack come
    private readonly HashSet<int> _around = [];     // only asked, never gone through
    private readonly Queue<int> _look = new();

    /// <summary>For the match tool: who builds none. In the game nobody sets it.</summary>
    internal static Func<Match, byte, bool>? WithoutWalls;

    private int MostWalls => _level switch { BotLevel.Easy => 1, BotLevel.Medium => 2, _ => 3 };

    /// <summary>For the match tool: the narrow places near a base that starts at a cell, each with the length of the line in pieces.</summary>
    internal IEnumerable<(int From, int To, int Pieces, long Score)> Gaps(int home)
    {
        _gaps.Clear();
        for (int n = 0; n < (2 * WallRings + 1) * (2 * WallRings + 1); n++) LookForGap(home, n);
        return [.. _gaps.Select(g => (g.From, g.To, Wall.Between(Map.Width, g.From, g.To).Count, g.Score))];
    }

    /// <summary>For tests: whether a line is one that stands before a gun, and not one that closes a narrow place.</summary>
    internal bool IsShield(int from, int to) => _gaps.Any(g => g.Score == 0 && g.From == from && g.To == to);

    private void BuildWalls()
    {
        int home = Base;
        NoteVisitors(home);
        if (_gapsBase < 0 || Far(_gapsBase, home) > 20_000L * 20_000) { (_gapsBase, _gapsLooked) = (home, 0); _gaps.Clear(); }
        const int all = (2 * WallRings + 1) * (2 * WallRings + 1);
        if (_gapsLooked < all)
        {
            for (int n = 0; n < WallLooks && _gapsLooked < all; n++) LookForGap(home, _gapsLooked++);
            return;
        }
        if (_world.Tick < _wallRest) return;
        _wallRest = _world.Tick + 5 * Second;
        int guns = 0;
        foreach (int i in _buildings) if (IsDefence(i) && _world.TypeOf(i).Damage > 0 && !_world.TypeOf(i).OnWater) guns++;
        if (guns == 0 || Count(_hangar) == 0 || !Guarding) return;
        // With money without end batteries fill the ground before the guns within minutes: then a line stands as soon as its gun does, or never.
        if (_gaps.Count < MostWalls && (HasManyHands || _visitors >= 0 || _world.Tick > 5 * Minute || Counts(Habit.Rush))) ShieldGuns(home);
        int spare = _level == BotLevel.Easy ? 800 : 0;         // Easy only builds from what lies idle
        for (int n = 0; n < Math.Min(MostWalls, _gaps.Count); n++)
        {
            Gap gap = _gaps[n];
            if (Me.Money < spare || _armed.Any(e => Far(e.Cell, gap.From) < 70_000L * 70_000 || Far(e.Cell, gap.To) < 70_000L * 70_000)) continue;
            bool gate = false, hurt = false;
            int first = -1;
            foreach (int cell in Wall.Between(Map.Width, gap.From, gap.To))
                if (_world.Map.WallAt(cell) is >= 0 and var number && _world.Walls[number] is var wall && wall.Player == _player) { gate |= wall.Gate; hurt |= wall.Rises == 0 && wall.Health < Wall.Full * 70; first = cell; }
            // The gun behind it fell, or the base has moved: alone it guards nothing, and is neither built nor repaired.
            if (gap.Score == 0 && !_buildings.Any(i => IsDefence(i) && _world.TypeOf(i).Damage > 0 && Guards(Midway(gap.From, gap.To), i, home))) { _gaps.RemoveAt(n); return; }
            WallPlan plan = _match.PlanWall(_player, gap.From, gap.To, gate: !gate, Me.Money - spare);
            if (plan.Problem == Site.Fine && plan.Pieces.All(p => p.Site == Site.Fine))
            {
                _match.Give(new Command(_player, OrderKind.Wall, gap.From, -1, [], CellEnd: gap.To, Legs: !gate));
                _wallRest = _world.Tick + (first >= 0 ? WallQuiet : 40 * Second);
                return;
            }
            if (hurt) { _match.Give(new Command(_player, OrderKind.MendWall, first, -1, [])); _wallRest = _world.Tick + WallQuiet; return; }
            // Something else stands there now. A place that it only does not see, or cannot pay, stays.
            if (first < 0 && plan.Pieces.Any(p => p.Site is not (Site.Fine or Site.Unseen or Site.NoMoney or Site.TooFar))) { _gaps.RemoveAt(n); return; }
        }
    }

    /// <summary>Whether a short line through one place near the base would close the ground there.</summary>
    private void LookForGap(int home, int n)
    {
        Map map = _world.Map;
        (int x, int y) = Around(n);
        int middle = Turn(home);
        (x, y) = (middle % Map.Width + x * WallStep, middle / Map.Width + y * WallStep);
        if (!OnMap(x, y)) return;
        int place = Wall.Corner(Map.Width, Turn(y * Map.Width + x)), reach = _world.Types[_command].BuildRange - 6000;
        long far = Far(place, home);
        if (far > (long)reach * reach || far < 24_000L * 24_000 || !Stands(place)) return;
        foreach (int way in (ReadOnlySpan<int>)[Wall.Wide, Wall.Wide * Map.Width])
        {
            int from = place, to = place, pieces = 1;
            while (pieces <= LongestGap && Stands(from - way) && Touches(from, -way)) { from -= way; pieces++; }
            while (pieces <= LongestGap && Stands(to + way) && Touches(to, way)) { to += way; pieces++; }
            if (pieces is < ShortestGap or > LongestGap || Far(from, home) > (long)reach * reach || Far(to, home) > (long)reach * reach) continue;
            if (_gaps.Any(g => g.From == from && g.To == to) || !Closes(from, to, way)) continue;
            // Short ones first, and those on the side where the enemy comes from.
            int front = map.Front(_start);
            long score = 100_000 / (pieces + 3) * 40_000 / (40_000 + Numbers.Sqrt(Far(place, front)));
            int at = _gaps.FindIndex(g => Far(g.From, from) < (long)GapsApart * GapsApart || Far(g.To, to) < (long)GapsApart * GapsApart);
            if (at >= 0) { if (_gaps[at].Score >= score) continue; _gaps.RemoveAt(at); }
            at = _gaps.FindIndex(g => g.Score < score);
            _gaps.Insert(at < 0 ? _gaps.Count : at, new Gap(from, to, score));
        }

        // A cliff between two pieces is as good an end as one under them.
        bool Touches(int corner, int way)
        {
            int step = way / Wall.Wide, beside = Math.Abs(step) == 1 ? Map.Width : 1;
            for (int side = 0; side < 2; side++)
            {
                int cell = corner + side * beside + (step > 0 ? step : 0);
                if (map.CanStep(Mover.Hover, cell, cell + step) && map.CanStep(Mover.Hover, cell + step, cell)) return true;
            }
            return false;
        }

        // Only the ground counts: buildings and woods come and go, or let soldiers through.
        bool Stands(int corner)
        {
            for (int c = 0; c < 4; c++) if (corner + c / 2 * Map.Width + c % 2 is var cell && (!map.InGrid(cell) || map.WallGround(cell) is Site.Uneven or Site.OnIce)) return false;
            return true;
        }
    }

    /// <summary>Whether a line parts the ground on its two sides, as far as one sees from there. Both sides have to be more than a corner.</summary>
    private bool Closes(int from, int to, int way)
    {
        Map map = _world.Map;
        int width = Map.Width, across = way == Wall.Wide ? Wall.Wide * width : Wall.Wide, middle = Wall.Corner(width, (from / width + to / width) / 2 * width + (from % width + to % width) / 2);
        int left = Math.Min(from % width, to % width), right = Math.Max(from % width, to % width) + 1, top = Math.Min(from / width, to / width), bottom = Math.Max(from / width, to / width) + 1;
        int one = middle - across, other = middle + across;
        return IsOpen(one) && IsOpen(other) && Fills(one, other) && Fills(other, one);

        bool Fills(int start, int goal)
        {
            _around.Clear();
            _look.Clear();
            _around.Add(start);
            _look.Enqueue(start);
            int count = 0;
            while (_look.TryDequeue(out int at))
            {
                if (at == goal) return false;
                count++;
                foreach (int next in (ReadOnlySpan<int>)[at - 1, at + 1, at - width, at + width])
                {
                    if (!map.InGrid(next)) continue;
                    int x = next % width, y = next / width;
                    if (x >= left && x <= right && y >= top && y <= bottom || x < left - Window || x > right + Window || y < top - Window || y > bottom + Window) continue;
                    if (IsOpen(next) && map.CanStep(Mover.Hover, at, next) && _around.Add(next)) _look.Enqueue(next);
                }
            }
            return count > 100;
        }

        bool IsOpen(int cell) => map.InGrid(cell) && map.Has(cell) && map.EverOpen(Mover.Land, cell) && !map.IsBarred(Mover.Land, cell);
    }

    /// <summary>Remembers from where tanks and soldiers came to the base last.</summary>
    private void NoteVisitors(int home)
    {
        long x = 0, y = 0;
        int count = 0;
        foreach ((int unit, int cell) in _known)
        {
            if (_world.Kind[unit] is not (Mover.Land or Mover.Foot or Mover.Hover) || _world.TypeOf(unit).Damage == 0 || !View.CanSee(unit) || Far(cell, home) > 130_000L * 130_000) continue;
            (x, y, count) = (x + cell % Map.Width, y + cell / Map.Width, count + 1);
        }
        if (count >= 3) _visitors = (int)(y / count) * Map.Width + (int)(x / count);
    }

    /// <summary>
    /// In open country: a line some way before a gun, on the side from which enemies have come, or that looks away from the base. Whoever comes from there has to
    /// break it or go round it under fire, and soldiers are slow on it. Guns that have no line yet come first.
    /// </summary>
    private void ShieldGuns(int home)
    {
        int gun = -1, width = Map.Width;
        foreach (int i in _buildings)
        {
            if (!IsDefence(i) || _world.TypeOf(i).Damage == 0 || _world.TypeOf(i).OnWater || _world.TypeOf(i).Range >= LongShot || _gaps.Any(g => Far(g.From, _world.CellOf(i)) < 45_000L * 45_000 || Far(g.To, _world.CellOf(i)) < 45_000L * 45_000)) continue;
            if (gun >= 0 && Far(_world.CellOf(i), home) <= Far(_world.CellOf(gun), home)) continue;
            // They come from the other side of the base: the line would stand between this gun and the base, in the way of its own army and of no enemy.
            (bool wide, int right, int down) = Facing(_world.CellOf(i), home);
            int ahead = _world.TypeOf(i).Wide / 2 + 9, before = _world.CellOf(i) + (wide ? Math.Sign(down) * ahead * width : Math.Sign(right) * ahead);
            if (Guards(before, i, home)) gun = i;
        }
        if (gun < 0) return;
        int at = _world.CellOf(gun);
        (bool across, int dx, int dy) = Facing(at, home);
        // A few places further out and to both sides, until one is free.
        foreach (int further in (ReadOnlySpan<int>)[9, 12, 7, 15])
            foreach (int side in (ReadOnlySpan<int>)[0, 4, -4, 8, -8])
            {
                int aside = _turned ? -side : side; // the same for both sides of a mirrored map
                int before = _world.TypeOf(gun).Wide / 2 + further, x = at % width + (across ? aside : Math.Sign(dx) * before), y = at / width + (across ? Math.Sign(dy) * before : aside);
                (int fx, int fy, int tx, int ty) = across ? (x - ShieldHalf, y, x + ShieldHalf, y) : (x, y - ShieldHalf, x, y + ShieldHalf);
                if (!OnMap(fx, fy) || !OnMap(tx, ty)) continue;
                (int from, int to) = (Wall.Corner(width, fy * width + fx), Wall.Corner(width, ty * width + tx));
                if (!Guards(Midway(from, to), gun, home)) continue;
                if (_match.PlanWall(_player, from, to, gate: true, int.MaxValue / 2) is not { Problem: Site.Fine } plan || plan.Pieces.Any(p => p.Site != Site.Fine)) continue;
                _gaps.Add(new Gap(from, to, 0));
                return;
            }
        _wallRest = _world.Tick + Minute;
    }

    /// <summary>Where a gun expects enemies: from where they came last, or else away from the base. Across: from the north or the south, so a line goes from west to east.</summary>
    private (bool Across, int X, int Y) Facing(int gun, int home)
    {
        int width = Map.Width, from = _visitors >= 0 ? gun : home, to = _visitors >= 0 ? _visitors : gun;
        (int x, int y) = (to % width - from % width, to / width - from / width);
        return (Math.Abs(y) >= Math.Abs(x), x, y);
    }

    /// <summary>Whether a line stands before a gun: near it, and not between it and the base.</summary>
    private bool Guards(int line, int gun, int home) => Far(line, _world.CellOf(gun)) < 50_000L * 50_000 && Far(line, home) >= Far(_world.CellOf(gun), home);
    private int Midway(int from, int to) => (from / Map.Width + to / Map.Width) / 2 * Map.Width + (from % Map.Width + to % Map.Width) / 2;

    private const int ShieldHalf = 8;               // cells to each side of the middle of such a line
}
