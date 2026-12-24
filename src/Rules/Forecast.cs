namespace TidebreakWars.Rules;

/// <summary>
/// How far every place is from each vent along the ground or by sea. The commander measures its trips with it. Slow ground
/// counts as a longer way.
/// </summary>
public sealed class Roads
{
    private readonly int[][] _land, _tank, _sea; // metres, for each vent

    public Roads(Map map)
    {
        // A vent between four cells has one for each side, and it is as far for the one as for the other.
        _land = [.. map.Vents.Select((_, v) => Measure(map, Mover.Hover, map.VentCell(0, v), map.VentCell(1, v)))];
        // Hovercraft cross a river, and tanks go round by the ford or the bridge.
        _tank = [.. map.Vents.Select((_, v) => Measure(map, Mover.Land, map.VentCell(0, v), map.VentCell(1, v)))];
        _sea = [.. map.Vents.Select((_, v) => Measure(map, Mover.Ship, map.VentCell(0, v), map.VentCell(1, v)))];
    }

    /// <summary>Metres from a place to a vent, or -1 when there is no way.</summary>
    public int ToVent(Mover kind, int vent, int cell) => (kind switch { Mover.Ship => _sea, Mover.Land => _tank, _ => _land })[vent][cell];

    private static int[] Measure(Map map, Mover kind, params int[] goals)
    {
        Tread tread = kind == Mover.Ship ? Tread.Keel : Tread.Tracks;
        var length = new int[Map.Cells];
        Array.Fill(length, -1);
        var queue = new PriorityQueue<int, (int, int)>();
        foreach (int goal in goals) queue.Enqueue(goal, (0, goal));
        while (queue.TryDequeue(out int cell, out (int So, int) far))
        {
            if (length[cell] >= 0) continue;
            length[cell] = far.So / 1000;
            int x = cell % Map.Width, y = cell / Map.Width;
            for (int dy = -1; dy <= 1; dy++)
                for (int dx = -1; dx <= 1; dx++)
                {
                    int nx = x + dx, ny = y + dy;
                    if ((dx | dy) == 0 || (uint)nx >= Map.Width || (uint)ny >= Map.Height) continue;
                    int next = ny * Map.Width + nx;
                    if (length[next] < 0 && map.EverOpen(kind, next) && map.CanStep(kind, next, cell)) queue.Enqueue(next, (far.So + (dx != 0 && dy != 0 ? 2828 : 2000) * 90 / Math.Min(90, map.SpeedAt(tread, next)), next));
                }
        }
        return length;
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
    public int Team, X, Y, Count, Health; // mm, units, whole hit points
    public UnitType Type;
    public readonly Mover Kind => Type.Mover;
}

/// <summary>
/// Plays a rough version of the match forward in the commander's head: groups drive, meet, shoot, take vents, run
/// from the sea and repair. It is a guess, not the real match, and it is cheap enough to try many plans.
/// </summary>
public sealed class Forecast(Match match, Roads roads)
{
    public const int Most = 24;                 // groups for each side
    private const int Beat = 60;                // ticks for each step
    private readonly Map _map = match.World.Map;
    private readonly Group[] _now = new Group[Most * 2];
    private readonly int[] _loss = new int[Most * 2], _left = new int[Most * 2], _capture = new int[match.Owner.Length], _owner = new int[match.Owner.Length];
    private readonly bool[] _busy = new bool[Most * 2]; // has an enemy in range

    /// <summary>How dangerous each side turned out to be, in percent of what was expected.</summary>
    public readonly int[] Punch = [100, 100];
    /// <summary>Ticks that each side keeps in hand when it leaves the flats, because a crowd needs time to get up a ramp.</summary>
    public readonly int[] InHand = new int[2];
    public readonly int[] Points = new int[2];  // earned during the forecast, in ticks
    public readonly int[] Worth = new int[2];   // what is left of each army at the end, in brine-fire
    /// <summary>Who holds each vent now and how far it is taken, as far as the commander knows.</summary>
    public readonly int[] KnownOwner = new int[match.Owner.Length], KnownCapture = new int[match.Owner.Length];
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
        for (int v = 0; v < _owner.Length; v++) { _capture[v] = KnownCapture[v]; _owner[v] = KnownOwner[v]; }
        Points[0] = Points[1] = 0;
        for (int t = 0; t < length; t += Beat)
        {
            for (int g = 0; g < count; g++) if (_now[g].Health > 0) Drive(g, duties[g], start + t, tide);
            Shoot(count, split);
            Hold(count);
        }
        Worth[0] = Worth[1] = 0;
        for (int g = 0; g < count; g++) if (_now[g].Health > 0) Worth[_now[g].Team] += WorthOf(_now[g]);
    }

    private void Drive(int g, Duty duty, int tick, bool tide)
    {
        ref Group me = ref _now[g];
        if (me.Kind == Mover.Fixed) return;
        int cell = Map.CellAt(me.X, me.Y), speed = me.Type.Speed * 9 / 10, full = me.Count * me.Type.Health;
        if (me.Health < full && _map.InBase(me.Team, cell)) me.Health = Math.Min(full, me.Health + full * 2 * Beat / (100 * Tide.TicksPerSecond));
        if (tide && me.Kind != Mover.Hover)
        {
            // A group moves in a straight line here, and the real one goes round what lies in between. So only water that comes
            // and goes counts. Otherwise tanks drowned in every river on the line, and the side with the river stayed at home.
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
                if (length < 4) return; // there already, or no way
                if (tide && !MayArrive(me.Team, me.Type, duty.Index, tick + length * 1000 / speed)) return;
                Towards(ref me, _map.Vents[duty.Index].X, _map.Vents[duty.Index].Y, speed, length * 1000L);
                break;
            case Goal.Home:
                int home = _map.Home(me.Team, me.Kind);
                Towards(ref me, Map.CentreX(home), Map.CentreY(home), speed, 0);
                break;
            case Goal.Hunt:
                if (_now[duty.Index].Health > 0) Towards(ref me, _now[duty.Index].X, _now[duty.Index].Y, speed, 0);
                break;
        }
    }

    /// <summary>Whether a vent is open for a unit when it gets there, with time left to leave again.</summary>
    public bool MayArrive(int team, UnitType type, int vent, int arrive) =>
        type.Mover == Mover.Hover || !_map.IsClosed(type.Mover, _map.VentCell(team, vent), arrive) && !match.World.IsTrap(team, type.Index, _map.VentCell(team, vent), arrive + InHand[team]);

    private static void Towards(ref Group me, int x, int y, int speed, long length)
    {
        long dx = x - me.X, dy = y - me.Y;
        int straight = Numbers.Sqrt(dx * dx + dy * dy);
        if (straight < 3000) return;
        // The real way is longer than the straight line, so the group makes less headway along it.
        long step = Math.Min(straight, speed * (long)Beat * straight / Math.Max(length, straight * 11L / 10));
        me.X += (int)(dx * step / straight);
        me.Y += (int)(dy * step / straight);
    }

    private void Shoot(int count, int split)
    {
        Array.Clear(_loss, 0, count);
        for (int g = 0; g < count; g++)
        {
            _busy[g] = false;
            ref Group me = ref _now[g];
            if (me.Health <= 0) continue;
            // Fire goes to the group that loses the most by it.
            UnitType type = me.Type;
            int target = -1, best = 0;
            long range = type.Range + 6000;
            for (int e = g < split ? split : 0, end = g < split ? count : split; e < end; e++)
            {
                ref Group you = ref _now[e];
                if (you.Health - _loss[e] <= 0) continue;
                long dx = me.X - you.X, dy = me.Y - you.Y;
                if (dx > range || dx < -range || dx * dx + dy * dy >= range * range) continue;
                int harm = _harm[type.Index, you.Type.Index];
                if (harm > best) { best = harm; target = e; }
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

    private void Hold(int count)
    {
        for (int v = 0; v < _owner.Length; v++)
        {
            bool blue = false, red = false;
            int x = _map.Vents[v].X, y = _map.Vents[v].Y;
            for (int g = 0; g < count; g++)
            {
                if (_now[g].Health <= 0 || _now[g].Kind == Mover.Fixed) continue;
                long dx = _now[g].X - x, dy = _now[g].Y - y;
                if (dx * dx + dy * dy > (long)Match.VentRadius * Match.VentRadius) continue;
                if (_now[g].Team == 0) blue = true; else red = true;
            }
            if (blue != red)
            {
                _capture[v] = Math.Clamp(_capture[v] + (blue ? -Beat : Beat), -Match.CaptureTime, Match.CaptureTime);
                if (Math.Abs(_capture[v]) == Match.CaptureTime) _owner[v] = blue ? 0 : 1;
            }
            if (_owner[v] >= 0) Points[_owner[v]] += Beat;
        }
    }
}
