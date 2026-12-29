using System.Numerics;
using System.Runtime.Intrinsics;

namespace TidebreakWars.Rules;

/// <summary>
/// How far every place is from each vent along the ground or by sea, and which way that goes. The commander measures its
/// trips with it. Slow ground and fords count as a longer way.
/// </summary>
public sealed class Roads
{
    private readonly Map _map;
    private readonly int[][] _hover, _tank, _sea; // mm, for each vent
    private readonly byte[]?[] _turn;             // for each side, kind and vent: the way on from each cell that somebody has asked about, 0 if nobody has

    public Roads(Map map)
    {
        _map = map;
        // A vent between four cells has one for each side, and it is as far for the one as for the other.
        int[][] For(Mover kind)
        {
            var steps = new Lazy<Steps>(() => StepsOf(map, kind));
            var all = new int[map.Vents.Length][];
            Parallel.For(0, all.Length, v => all[v] = map.Once(("the roads to a vent", kind, map.VentCell(0, v), map.VentCell(1, v)), () => Measure(map, steps.Value, map.VentCell(0, v), map.VentCell(1, v)), atEverySpeed: kind != Mover.Land));
            return all;
        }
        // Hovercraft cross a river, and tanks go round by the ford or the bridge.
        (_hover, _tank, _sea) = (For(Mover.Hover), For(Mover.Land), For(Mover.Ship));
        _turn = new byte[map.Vents.Length * 6][];
    }

    private int[] To(Mover kind, int vent) => (kind switch { Mover.Ship => _sea, Mover.Land => _tank, _ => _hover })[vent];

    /// <summary>Metres from a place to a vent, or -1 when there is no way.</summary>
    public int ToVent(Mover kind, int vent, int cell) => To(kind, vent)[cell] is >= 0 and var far ? far / 1000 : -1;

    /// <summary>Moves a group along its way to a vent, round everything that lies in between.</summary>
    /// <param name="step">How far, in mm of good ground.</param>
    /// <returns>False when no way begins where the group is.</returns>
    public bool Follow(ref Group group, int vent, long step)
    {
        int[] far = To(group.Kind, vent);
        int cell = _map.CellAt(group.X, group.Y);
        if (far[cell] < 0) return false;
        byte[] turns = _turn[(vent * 3 + (group.Kind == Mover.Ship ? 2 : group.Kind == Mover.Land ? 1 : 0)) * 2 + (_map.IsTurned(group.Start) ? 1 : 0)] ??= new byte[_map.Cells];
        while (far[cell] > 0)
        {
            if (turns[cell] == 0) turns[cell] = Turn(far, group.Kind, group.Start, cell);
            int next = cell + (turns[cell] - 1) / 3 * _map.Width - _map.Width + (turns[cell] - 1) % 3 - 1, part = far[cell] - far[next];
            if (part > step)
            {
                // Somewhere between the two. The next beat goes on from there.
                group.X = _map.CentreX(cell) + (int)((_map.CentreX(next) - _map.CentreX(cell)) * step / part);
                group.Y = _map.CentreY(cell) + (int)((_map.CentreY(next) - _map.CentreY(cell)) * step / part);
                return true;
            }
            if (next == cell) { turns[cell] = 0; break; } // the bridge on the way has fallen, and somebody may repair it
            step -= part;
            cell = next;
        }
        (group.X, group.Y) = (_map.CentreX(cell), _map.CentreY(cell));
        return true;
    }

    /// <summary>Where the shortest way goes on from a cell: 1 to 9 for the neighbours from the north-west on, 5 for nowhere. Each side looks around in its own order, so that both go mirrored ways.</summary>
    private byte Turn(int[] far, Mover kind, int start, int cell)
    {
        int best = 5, least = int.MaxValue, x = cell % _map.Width, y = cell / _map.Width, right = _map.IsTurned(start) ? -1 : 1, down = _map.South(start);
        for (int dy = -down; dy != 2 * down; dy += down)
            for (int dx = -right; dx != 2 * right; dx += right)
            {
                int nx = x + dx, ny = y + dy, next = ny * _map.Width + nx;
                if ((dx | dy) == 0 || (uint)nx >= _map.Width || (uint)ny >= _map.Height || far[next] < 0 || far[next] >= far[cell]) continue;
                int all = far[next] + (dx != 0 && dy != 0 ? 2828 : 2000);
                if (all < least && _map.CanStep(kind, cell, next)) (best, least) = (dy * 3 + dx + 5, all);
            }
        return (byte)best;
    }

    private static int[] Measure(Map map, Steps steps, params ReadOnlySpan<int> goals)
    {
        int[] length = new int[map.Cells];
        Array.Fill(length, int.MaxValue);
        int[] around = Around(map);
        // One list for all lengths between two multiples of the shortest step. No step ends in the list where it begins, so whatever
        // stands in a list is final when its turn comes, in any order, and the shortest way is the same as with a sorted queue. No
        // step is longer than all lists together, so they can be used in turn.
        var lists = new List<(int Cell, int Far)>[Longest / Shortest + 2];
        for (int n = 0; n < lists.Length; n++) lists[n] = [];
        foreach (int goal in goals) if (length[goal] != 0) { length[goal] = 0; lists[0].Add((goal, 0)); }
        for (int turn = 0, empty = 0; empty < lists.Length; turn = turn + 1 == lists.Length ? 0 : turn + 1)
        {
            List<(int Cell, int Far)> list = lists[turn];
            empty = list.Count == 0 ? empty + 1 : 0;
            foreach ((int cell, int now) in list)
            {
                if (length[cell] != now) continue; // a shorter way was found
                for (int ways = steps.From[cell]; ways != 0; ways &= ways - 1)
                {
                    int way = BitOperations.TrailingZeroCount(ways), next = cell + around[way], known = length[next];
                    if (known <= now + Shortest) continue; // half of all neighbours are nearer to the goal already
                    int far = now + (way < 4 ? steps.Straight : steps.Slant)[next];
                    if (far >= known) continue;
                    length[next] = far;
                    lists[far / Shortest % lists.Length].Add((next, far));
                }
            }
            list.Clear();
        }
        for (int cell = 0; cell < length.Length; cell++) if (length[cell] == int.MaxValue) length[cell] = -1;
        return length;
    }

    private const int Shortest = 2000, Longest = 2828 * 90; // mm of good ground that one step on the best and on the slowest ground counts as

    /// <summary>The ways of one kind, for all vents together: from which neighbours one can step on each cell, a bit for each of <see cref="Around"/>, and how many mm a step from each cell counts as.</summary>
    private readonly record struct Steps(byte[] From, int[] Straight, int[] Slant);

    private static int[] Around(Map map) => [-1, 1, -map.Width, map.Width, -map.Width - 1, -map.Width + 1, map.Width - 1, map.Width + 1];

    private static Steps StepsOf(Map map, Mover kind)
    {
        Tread tread = kind switch { Mover.Ship => Tread.Keel, Mover.Hover => Tread.Hover, _ => Tread.Tracks };
        var steps = new Steps(new byte[map.Cells], new int[map.Cells], new int[map.Cells]);
        Parallel.For(0, map.Height, y =>
        {
            for (int cell = y * map.Width; cell < (y + 1) * map.Width; cell++)
            {
                if (!map.EverOpen(kind, cell)) continue; // nobody of this kind ever comes here: 0
                int cost = Math.Min(90, PathFinder.SpeedOn(map, tread, 100, cell, 0)); // in percent
                if (cost > 0) (steps.Straight[cell], steps.Slant[cell]) = (2000 * 90 / cost, 2828 * 90 / cost);
            }
        });
        int[] around = Around(map);
        Parallel.For(0, map.Height, y =>
        {
            for (int x = 0; x < map.Width; x++)
            {
                int cell = y * map.Width + x;
                for (int way = 0; way < 8; way++)
                {
                    int next = cell + around[way], nx = x + (way is 0 or 4 or 6 ? -1 : way is 1 or 5 or 7 ? 1 : 0);
                    if ((uint)nx < map.Width && (uint)next < map.Cells && steps.Straight[next] > 0 && map.CanStep(kind, next, cell)) steps.From[cell] |= (byte)(1 << way);
                }
            }
        });
        return steps;
    }
}

/// <summary>What a group of units is told to do.</summary>
public enum Goal : byte { Stand, Vent, Home, Hunt }

/// <param name="Index">Which vent, or which enemy group.</param>
/// <param name="Delay">Ticks to wait first, so that groups arrive together.</param>
public readonly record struct Duty(Goal Goal, int Index = 0, int Delay = 0);

/// <summary>Units of one side and one type that are close together.</summary>
public struct Group
{
    public int Team, Start, X, Y, Count, Health; // Start: where its home is; mm, units, whole hit points
    public UnitType Type;
    public readonly Mover Kind => Type.Mover;
}

/// <summary>
/// Plays a rough version of the match forward in the commander's head: groups drive, meet, shoot, take vents, run
/// from the sea and repair. It knows two parties: the commander's own side and everybody else. It is a guess, not the real match, and it is cheap enough to try many plans.
/// </summary>
public sealed class Forecast(Match match, Roads roads)
{
    public const int Most = 24;                 // groups for each side
    private const int Beat = 60;                // ticks for each step
    private readonly Map _map = match.World.Map;
    private readonly Group[] _now = new Group[Most * 2];
    private readonly int[] _x = new int[Most * 2 + 8], _y = new int[Most * 2 + 8], _loss = new int[Most * 2], _left = new int[Most * 2], _capture = new int[match.Owner.Length], _taker = new int[match.Owner.Length], _owner = new int[match.Owner.Length];
    private readonly bool[] _busy = new bool[Most * 2]; // has an enemy in range

    /// <summary>How dangerous each side turned out to be, in percent of what was expected.</summary>
    public readonly int[] Punch = [.. Enumerable.Repeat(100, match.World.Sides)];
    /// <summary>Ticks that each side keeps in hand when it leaves the flats, because a crowd needs time to get up a ramp.</summary>
    public readonly int[] InHand = new int[match.World.Sides];
    public readonly int[] Points = new int[match.World.Sides];  // earned during the forecast, in ticks
    public readonly int[] Worth = new int[match.World.Sides];   // what is left of each army at the end, in brine-fire
    /// <summary>Who holds each vent now and how far it is taken, as far as the commander knows.</summary>
    public readonly int[] KnownOwner = new int[match.Owner.Length], KnownTaker = new int[match.Owner.Length], KnownCapture = new int[match.Owner.Length];
    public int OwnerAtEnd(int vent) => _owner[vent];

    public static int WorthOf(in Group g) => (int)((long)g.Type.Cost * g.Health / g.Type.Health);

    /// <summary>Plays the groups and their duties forward. The groups of one side come first in the list, then the other side's.</summary>
    /// <param name="tide">Without it the commander forgets that the sea moves.</param>
    public void Play(List<Group> groups, List<Duty> duties, int length, bool tide)
    {
        int split = 0;
        while (split < groups.Count && groups[split].Team == groups[0].Team) split++;
        int count = groups.Count, start = match.World.Tick;
        for (int g = 0; g < count; g++) { _now[g] = groups[g]; _left[g] = duties[g].Delay; _busy[g] = false; }
        for (int v = 0; v < _owner.Length; v++) { _capture[v] = KnownCapture[v]; _taker[v] = KnownTaker[v]; _owner[v] = KnownOwner[v]; }
        Array.Clear(Points);
        for (int t = 0; t < length; t += Beat)
        {
            for (int g = 0; g < count; g++) if (_now[g].Health > 0) Drive(g, duties[g], start + t, tide);
            Shoot(count, split);
            Hold(count);
        }
        Array.Clear(Worth);
        for (int g = 0; g < count; g++) if (_now[g].Health > 0) Worth[_now[g].Team] += WorthOf(_now[g]);
    }

    private void Drive(int g, Duty duty, int tick, bool tide)
    {
        ref Group me = ref _now[g];
        if (me.Kind == Mover.Fixed) return;
        int cell = _map.CellAt(me.X, me.Y), speed = me.Type.Speed * 9 / 10, full = me.Count * me.Type.Health;
        if (me.Health < full && _map.InBase(me.Team, cell)) me.Health = Math.Min(full, me.Health + full * 2 * Beat / (100 * Tide.TicksPerSecond));
        if (tide && me.Kind != Mover.Hover && !(_map.NeverCloses(me.Kind, cell) && _map.NeverCloses(Map.Shore(me.Kind), cell))) // most stand where no sea ever comes
        {
            // Home and to an enemy a group moves in a straight line, and the real one goes round what lies in between. So only
            // water that comes and goes counts. Otherwise tanks drowned in every river, and the side with the river stayed at home.
            if (_map.IsClosed(me.Kind, cell, tick) && _map.EverOpen(me.Kind, cell))
            {
                if (me.Kind == Mover.Ship) return; // beached
                me.Health -= full * 3 * Beat / (100 * Tide.TicksPerSecond);
                speed /= 4;
                duty = new Duty(Goal.Home);
            }
            else if (_map.EverOpen(me.Kind, cell) && match.World.IsTrap(me.Team, me.Type.Index, cell, tick + InHand[me.Team])) duty = new Duty(Goal.Home);
        }
        if (_left[g] > 0 && duty.Goal != Goal.Home) { _left[g] -= Beat; return; }
        if (duty.Goal != Goal.Home && _busy[g]) return;
        switch (duty.Goal)
        {
            case Goal.Vent:
                int length = roads.ToVent(me.Kind, duty.Index, cell);
                if (length is >= 0 and < 4) return; // there already
                if (tide && !MayArrive(me.Team, me.Start, me.Type, duty.Index, tick + Math.Max(0, length) * 1000 / speed)) return;
                // Its middle can lie where nobody stands, on a cliff or in a river. From there it goes straight on until it finds the way.
                if (!roads.Follow(ref me, duty.Index, speed * (long)Beat)) Towards(ref me, _map.Vents[duty.Index].X, _map.Vents[duty.Index].Y, speed);
                break;
            case Goal.Home:
                int home = _map.Home(me.Start, me.Kind);
                Towards(ref me, _map.CentreX(home), _map.CentreY(home), speed);
                break;
            case Goal.Hunt:
                if (_now[duty.Index].Health > 0) Towards(ref me, _now[duty.Index].X, _now[duty.Index].Y, speed);
                break;
        }
    }

    /// <summary>Whether a vent is open for a unit when it gets there, with time left to leave again.</summary>
    public bool MayArrive(int team, int start, UnitType type, int vent, int arrive) =>
        type.Mover == Mover.Hover || !_map.IsClosed(type.Mover, _map.VentCell(start, vent), arrive) && !match.World.IsTrap(team, type.Index, _map.VentCell(start, vent), arrive + InHand[team]);

    private static void Towards(ref Group me, int x, int y, int speed)
    {
        long dx = x - me.X, dy = y - me.Y;
        int straight = Numbers.Sqrt(dx * dx + dy * dy);
        if (straight < 3000) return;
        long step = Math.Min(straight, speed * (long)Beat * 10 / 11); // the real way is a little longer than the straight line
        me.X += (int)(dx * step / straight);
        me.Y += (int)(dy * step / straight);
    }

    private void Shoot(int count, int split)
    {
        Array.Clear(_loss, 0, count);
        for (int g = 0; g < count; g++) (_x[g], _y[g]) = (_now[g].X, _now[g].Y);
        for (int g = 0; g < count; g++)
        {
            _busy[g] = false;
            ref Group me = ref _now[g];
            if (me.Health <= 0) continue;
            // Fire goes to the group that loses the most by it. Nearly all are out of range, so that is asked first.
            UnitType type = me.Type;
            int target = -1, best = 0, others = g < split ? split : 0;
            long range = type.Range + 6000, x = me.X, y = me.Y;
            int theirs = g < split ? count - split : split; // never more than Most
            // Eight at a time: who is in the square around it. Only those are asked for the circle.
            uint near = 0;
            Vector256<int> myX = Vector256.Create(me.X), myY = Vector256.Create(me.Y), wide = Vector256.Create((int)range);
            for (int n = 0; n < theirs; n += 8)
                near |= Vector256.LessThan(Vector256.Max(Vector256.Abs(myX - Vector256.Create<int>(_x.AsSpan(others + n, 8))), Vector256.Abs(myY - Vector256.Create<int>(_y.AsSpan(others + n, 8)))), wide).ExtractMostSignificantBits() << n;
            for (near &= (1u << theirs) - 1; near != 0; near &= near - 1)
            {
                int n = BitOperations.TrailingZeroCount(near);
                long dx = x - _x[others + n], dy = y - _y[others + n];
                if (dx * dx + dy * dy >= range * range) continue;
                ref Group you = ref _now[others + n];
                if (you.Health - _loss[others + n] <= 0) continue;
                int harm = _harm[type.Index, you.Type.Index];
                if (harm > best) { best = harm; target = others + n; }
            }
            if (target < 0) continue;
            _busy[g] = true;
            int guns = (me.Health + type.Health - 1) / type.Health;
            _loss[target] += guns * type.Damage * match.World.Types.Against(type.Index, _now[target].Type.Index) / 100 * Beat / type.Reload * 85 / 100 * Punch[me.Team] / 100;
        }
        for (int g = 0; g < count; g++) _now[g].Health -= _loss[g];
    }

    // The worth each type takes from another with every hit.
    private readonly int[,] _harm = MakeHarm(match.World.Types);
    private static int[,] MakeHarm(Catalogue types)
    {
        var harm = new int[types.Count, types.Count];
        for (int a = 0; a < types.Count; a++) for (int b = 0; b < types.Count; b++) harm[a, b] = types.Against(a, b) * types[b].Cost / types[b].Health;
        return harm;
    }

    private readonly int[] _stands = new int[match.Owner.Length]; // for each vent: which side stands there, -1 for nobody and -2 for more than one
    private void Hold(int count)
    {
        Vent[] vents = _map.Vents;
        Span<int> stands = _stands;
        stands.Fill(-1);
        // Where they are stands in the two lists since they shot. Eight at a time, as there.
        Vector256<int> wide = Vector256.Create(Match.VentRadius);
        for (int v = 0; v < stands.Length; v++)
        {
            Vector256<int> ventX = Vector256.Create(vents[v].X), ventY = Vector256.Create(vents[v].Y);
            ulong near = 0;
            for (int n = 0; n < count; n += 8)
                near |= (ulong)Vector256.LessThanOrEqual(Vector256.Max(Vector256.Abs(ventX - Vector256.Create<int>(_x.AsSpan(n, 8))), Vector256.Abs(ventY - Vector256.Create<int>(_y.AsSpan(n, 8)))), wide).ExtractMostSignificantBits() << n;
            for (near &= (1UL << count) - 1; near != 0; near &= near - 1)
            {
                int g = BitOperations.TrailingZeroCount(near);
                ref readonly Group group = ref _now[g];
                if (group.Health <= 0 || group.Kind == Mover.Fixed) continue;
                long dx = _x[g] - vents[v].X, dy = _y[g] - vents[v].Y;
                if (dx * dx + dy * dy > (long)Match.VentRadius * Match.VentRadius) continue;
                stands[v] = stands[v] == -1 || stands[v] == group.Team ? group.Team : -2;
            }
        }
        for (int v = 0; v < stands.Length; v++)
        {
            int side = stands[v];
            bool several = side == -2;
            if (side >= 0 && !several)
            {
                _capture[v] += _taker[v] == side ? Beat : -Beat;
                if (_capture[v] < 0) (_taker[v], _capture[v]) = (side, -_capture[v]);
                _capture[v] = Math.Min(_capture[v], Match.CaptureTime);
                if (_capture[v] == Match.CaptureTime) _owner[v] = _taker[v];
            }
            if (_owner[v] >= 0) Points[_owner[v]] += Beat;
        }
    }
}
