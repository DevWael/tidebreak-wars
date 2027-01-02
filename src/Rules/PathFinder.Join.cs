namespace TidebreakWars.Rules;

// Who follows another one of its group looks for a way only until it stands on the way of that one. Then it takes that way over, and
// looks on by itself near its own goal. Each step is asked for anew: with its own time, the tide of that time, walls and mines.
public sealed partial class PathFinder
{
    private bool _mayJoin;                          // the way beside which it looks is still the last one that others may follow
    private bool _joined;                           // it is past that way, and only its own goal counts
    private int _detour;                            // when it would come there later than this, something is in between, and it looks along the whole way
    private readonly List<(int State, int Time, int Waited)> _taken = [];

    // Finds the place of a cell in that way: its number plus one, at about where the cell says. 0: nothing is there.
    private int[] _wayAt = [];
    private bool _wayIsKnown;

    /// <summary>The place of a cell in the way that others may follow, or -1.</summary>
    private int OnLead(int cell)
    {
        if (!_wayIsKnown) FindLead();
        for (int at = Mixed(cell); ; at = at + 1 & _wayAt.Length - 1)
        {
            int n = _wayAt[at] - 1;
            if (n < 0 || _leadWay[n].Cell == cell) return n;
        }
    }

    private void FindLead()
    {
        _wayIsKnown = true;
        int size = 64;
        while (size < _leadWay.Count * 2) size *= 2;
        if (_wayAt.Length == size) Array.Clear(_wayAt); else _wayAt = new int[size];
        for (int n = 0; n < _leadWay.Count; n++)
        {
            int at = Mixed(_leadWay[n].Cell);
            while (_wayAt[at] != 0) at = at + 1 & size - 1;
            _wayAt[at] = n + 1;
        }
    }

    private int Mixed(int cell) => (int)((uint)cell * 2654435769u >> 8) & _wayAt.Length - 1;

    /// <summary>Goes along the way of the other one, from a state on it to the goal or to where the own goal is near. False: that is not worth it, or not possible.</summary>
    private bool Join(int state, int time, in Map.Shores shore, in Map.Paces paces, ushort[]? mines, int begins, int straight)
    {
        int cell = CellOf(state, map.Cells), from = OnLead(cell);
        if (from < 0) return false;
        _mayJoin = false; // only the first time: nobody has been on that way before, so it leads nowhere where this search has been
        (int team, _, Mover mover, _, _, int goal, int tick, int margin, _) = _task;
        int width = map.Width, until = from, aside = int.MaxValue;
        for (int n = _leadWay.Count - 1; n > from && aside > 0; n--)
        {
            int at = _leadWay[n].Cell, far = Math.Max(Math.Abs(goal % width - at % width), Math.Abs(goal / width - at / width));
            if (far < aside) (aside, until) = (far, n);
        }
        if (aside > 0) until -= Math.Max(8, aside); // where it comes nearest to the goal, and a little before that
        if (until < from + 8) return false;
        _taken.Clear();
        for (int n = from + 1; n <= until; n++)
        {
            int next = _leadWay[n].Cell, now = tick + time / Sub, dx = next % width - cell % width, dy = next / width - cell / width;
            int way = (dy + 1) * 3 + dx + 1;
            if (way > 4) way--;
            if ((map.StepsFrom(mover, cell) >> way & 1) == 0) return false; // somebody has built there
            int arrive = time + paces.Step(next, IsAcross(way), now, map.Clock.Level(now)), waited = 0, reached = next;
            if (map.HasWalls || map.HasCranes) { int wall = WallTime(team, mover, cell, next, arrive - time); if (wall < 0) return false; arrive += wall; }
            if (mines != null) { if (mines[next] >= Map.EnemyMine) return false; arrive += mines[next] * Sub; }
            if (!shore.NeverCloses(next))
            {
                int at = tick + arrive / Sub, then = shore.Moment(at), opens = shore.UntilOpen(next, tick, begins);
                if (shore.IsClosed(next, at, then) || shore.UntilClosed(next, at, then) < margin)
                {
                    int wait = shore.UntilOpen(next, at, then) + 1, moment = shore.Moment(now);
                    if (shore.IsClosed(cell, now, moment) || shore.UntilClosed(cell, now, moment) is < int.MaxValue and var left && left < wait + margin) return false;
                    (arrive, waited) = (arrive + wait * Sub, Waited);
                }
                reached = WindowOf(arrive, opens == 0 ? _cycle : opens) * map.Cells + next;
            }
            if (arrive / Sub > _farthest) return false;
            _taken.Add((reached, arrive, waited));
            (cell, time) = (next, arrive);
        }
        foreach ((int reached, int arrive, int waited) in _taken)
        {
            ref Node note = ref _notes[reached];
            // A way can come over the same place before the flood and after it. For who is there at another time these can be one, and his way would go round for ever.
            if ((note.Parent & Done) != 0) { _taken.Clear(); Open(Look.Follow); return true; }
            (note.Time, note.Parent) = (arrive, state | waited | Done);
            state = reached;
        }
        _notes[state].Parent &= ~Done;
        _heapSize = 0;
        Push(0, state);
        _joined = true;
        int rest = (int)(Way(cell % width - goal % width, cell / width - goal / width) * (long)straight >> 20);
        _detour = time + rest * 2 + 8 * 2000 * Sub / _task.Speed;
        Opened += _taken.Count / 4;
        _taken.Clear();
        return true;
    }
}
