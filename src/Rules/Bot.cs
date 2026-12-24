namespace TidebreakWars.Rules;

public enum BotLevel { Easy, Medium }

/// <summary>
/// A simple commander. It gives the same orders a player can give and sees nothing extra. It picks a vent for each
/// group by asking who holds it, who is near it, and whether the tide lets the group get there and back.
/// </summary>
public sealed class Bot(Match match, byte team, BotLevel level)
{
    private readonly World _world = match.World;
    private readonly int[] _vent = Enumerable.Repeat(-1, 500).ToArray();
    private int _next = 40 + team * 7;

    public void Think()
    {
        if (_world.Tick < _next) return;
        _next = _world.Tick + (level == BotLevel.Easy ? 200 : 50);
        for (int kind = 0; kind < 3; kind++)
        {
            var ready = new List<int>();
            for (int i = 0; i < _world.Count; i++)
            {
                if (!_world.Alive[i] || _world.Team[i] != team || (int)_world.Kind[i] != kind) continue;
                int full = MoverData.Health[kind] * 100;
                bool home = Map.InBase(team, _world.CellOf(i));
                if (level == BotLevel.Medium && (_world.Health[i] < full * 35 / 100 || home && _world.Health[i] < full * 85 / 100))
                {
                    // Badly hurt units go home and stay there until they are repaired.
                    if (!home && _world.Order[i] != OrderKind.Retreat) Send(OrderKind.Move, Map.Home(team, (Mover)kind), [i]);
                    _vent[i] = -1;
                    continue;
                }
                ready.Add(i);
            }
            int groups = level == BotLevel.Medium && ready.Count >= 8 ? 2 : 1, taken = -1;
            for (int g = 0; g < groups; g++)
            {
                List<int> group = groups == 1 ? ready : [.. ready.Where((_, n) => g == 0 ? n < ready.Count * 3 / 5 : n >= ready.Count * 3 / 5)];
                if (group.Count == 0) continue;
                int vent = ChooseVent((Mover)kind, group, taken);
                taken = vent;
                if (vent < 0) continue;
                int[] movers = [.. group.Where(i => _vent[i] != vent || _world.Order[i] == OrderKind.None && FarFrom(i, vent))];
                foreach (int i in movers) _vent[i] = vent;
                if (movers.Length > 0) Send(OrderKind.AttackMove, Match.VentCell[vent], movers);
            }
        }
    }

    private void Send(OrderKind kind, int cell, int[] units) => match.Give(new Command(team, kind, cell, -1, units, Cautious: level == BotLevel.Medium));

    private bool FarFrom(int i, int vent) => Square(i, vent) > (long)Match.VentRadius * Match.VentRadius;

    private long Square(int i, int vent)
    {
        long dx = Map.CentreX(Match.VentCell[vent]) - _world.X[i], dy = Map.CentreY(Match.VentCell[vent]) - _world.Y[i];
        return dx * dx + dy * dy;
    }

    private int ChooseVent(Mover kind, List<int> group, int taken)
    {
        int best = -1;
        long bestValue = long.MinValue;
        int leader = group[group.Count / 2];
        for (int v = 0; v < 3; v++)
        {
            int distance = Numbers.Sqrt(Square(leader, v)), arrive = _world.Tick + distance * 5 / 4 / MoverData.Speed[(int)kind];
            if (level == BotLevel.Medium)
            {
                int cell = Match.VentCell[v];
                bool shut = _world.Map.IsClosed(kind, cell, arrive) && _world.Map.UntilOpen(kind, cell, arrive) > 160;
                if (shut || !_world.Map.IsClosed(kind, cell, arrive) && _world.IsTrap(team, kind, cell, arrive)) continue;
            }
            int friends = 0, enemies = 0;
            for (int i = 0; i < _world.Count; i++)
            {
                if (!_world.Alive[i] || Square(i, v) > 75_000L * 75_000) continue;
                if (_world.Team[i] == team) friends++; else enemies++;
            }
            long value = (match.Owner[v] == team ? enemies > 0 ? 60 : 10 : 100) - distance / 4000 - Math.Max(0, enemies - friends - group.Count) * 6;
            if (v == taken) value -= 50;
            if (_vent[leader] == v) value += 15; // do not change your mind for nothing
            if (value > bestValue) { bestValue = value; best = v; }
        }
        return best;
    }
}
