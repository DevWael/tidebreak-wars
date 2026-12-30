using Godot;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

/// <summary>The way that a group of units of one type will go, for all steps they still have to do.</summary>
public sealed record GroupRoute(UnitType Type, int[] Units, Step[] Steps, int Start, int Tick, List<RouteLeg> Legs, Vector3[][] Lines);

/// <summary>What an order at the mouse would mean for one type of unit.</summary>
public sealed record PointerRoute(UnitType Type, int Cell, int Tick, RouteLeg Leg);

/// <summary>
/// Asks the rules how the selected units will travel, and when. A search over the whole map takes some thousandths of a
/// second, so it runs beside the drawing and the screen shows the newest answer.
/// </summary>
public sealed class Routes(Battle battle)
{
    private const int MostGroups = 6;
    private Map Map => battle.Map;

    public IReadOnlyList<GroupRoute> Groups { get; private set; } = [];
    public IReadOnlyList<PointerRoute> Pointers { get; private set; } = [];
    /// <summary>How many answers came back so far, for the self-test.</summary>
    public int Answers { get; private set; }

    private readonly RouteForecast _forecast = new(battle.Match.World, Battle.Player);
    private Task<(List<GroupRoute>, List<PointerRoute>)>? _work;
    private string _asked = "";
    private double _clock, _next, _started, _took;

    public void Wait() => _work?.Wait();

    public void Update(double delta)
    {
        _clock += delta;
        if (_work is { } work)
        {
            if (!work.IsCompleted) return;
            _work = null;
            (Groups, Pointers) = work.Result;
            _took = _clock - _started;
            Answers++;
        }
        Snapshot now = battle.Now;
        var groups = battle.Selected.Where(i => battle.Book.Of(i).Count > 0)
            .GroupBy(i => (now.Type[i], battle.Book.KeyOf(i)))
            .OrderByDescending(g => g.Count()).Take(MostGroups).Select(g => (Units: g.ToArray(), Steps: battle.Book.Of(g.First()).ToArray(), Key: $"{g.Key} {battle.RoundOf(g.First())}")).ToList();
        (OrderKind kind, int cell, bool later) = battle.Intent();
        bool closes = kind == OrderKind.Patrol && battle.ClosesHere;
        int[] kinds = cell < 0 || kind is OrderKind.Escort or OrderKind.LayMines || kind == OrderKind.Enter && battle.BoardAdvice() != null ? [] : [.. battle.Selected.Select(i => now.Type[i]).Distinct().Order().Take(3)];
        string asked = $"{string.Join(";", groups.Select(g => g.Key))}|{(kinds.Length == 0 ? "" : $"{kind} {(closes ? -1 : cell)} {later} {string.Join(",", kinds)}")}|{string.Join(",", groups.SelectMany(g => g.Steps).Select(s => $"{s.Cell / Map.Width / 5} {s.Cell % Map.Width / 5}"))}";
        if (asked == "||") { Groups = []; Pointers = []; _asked = asked; return; }
        // A new question is answered soon; an old one again after a while, because time goes on. A slow computer gets more rest.
        if (_clock < (asked == _asked ? _next : _started + Math.Max(0.08, _took * 2))) return;
        _asked = asked;
        _started = _clock;
        _next = _clock + Math.Max(1, _took * 6);
        int tick = now.Tick;
        var ways = groups.Select(g => (Type: battle.Match.World.Types[now.Type[g.Units[0]]], g.Units, g.Steps, Cells: g.Steps.Select(What).ToArray(), Start: StartOf(Leader(g.Units)), Round: battle.RoundOf(Leader(g.Units)))).ToList();
        var looks = kinds.Select(type =>
        {
            int[] units = [.. battle.Selected.Where(i => now.Type[i] == type)];
            int leader = Leader(units);
            return (Type: battle.Match.World.Types[type], Start: CellOf(leader), Before: later ? battle.Book.Of(leader).Select(What).ToArray() : [], Round: later ? battle.RoundOf(leader) : null);
        }).ToList();
        _work = Beside.Run(() =>
        {
            var routes = new List<GroupRoute>();
            foreach (var way in ways)
            {
                List<RouteLeg> legs = _forecast.Plan(Sides.Own, way.Type, way.Start, tick, way.Cells, way.Round, now.Knows);
                int from = way.Start;
                var lines = new Vector3[legs.Count][];
                for (int n = 0; n < legs.Count; n++)
                {
                    legs[n] = _forecast.Veil(legs[n], now.Knows, blind: n > 0 && legs[n - 1].Blind);
                    if (legs[n].Kind == OrderKind.Patrol || n > 0 && legs[n - 1].Kind is OrderKind.Patrol or OrderKind.Escort) from = legs[n].From >= 0 ? legs[n].From : from;
                    lines[n] = Smooth(from, legs[n]);
                    if (legs[n].Points.Count > 0) from = legs[n].Points[^1].Cell;
                }
                routes.Add(new GroupRoute(way.Type, way.Units, way.Steps, way.Start, tick, legs, lines));
            }
            var pointers = looks.Select(look =>
            {
                List<RouteLeg> legs = _forecast.Plan(Sides.Own, look.Type, look.Start, tick, [.. look.Before, (kind, closes ? -1 : cell)], look.Round, now.Knows);
                return new PointerRoute(look.Type, cell, tick, _forecast.Veil(legs[^1], now.Knows, blind: legs.SkipLast(1).Any(l => _forecast.Veil(l, now.Knows).Blind)));
            }).ToList();
            return (routes, pointers);
        });

        static (OrderKind, int) What(Step step) => (step.Order.Kind, step.Closes ? -1 : step.Cell);
        int CellOf(int i) => Map.CellAt((int)(now.Place[i].X * 1000), (int)(now.Place[i].Z * 1000));
        // A jet without bombs flies home first, and from there to its target.
        int StartOf(int i) => now.FliesTo[i] >= 0 ? now.FliesTo[i] : CellOf(i);
        // The unit nearest to the middle of the group speaks for all.
        int Leader(int[] units)
        {
            Vector3 middle = units.Aggregate(Vector3.Zero, (sum, i) => sum + now.Place[i]) / units.Length;
            return units.MinBy(i => now.Place[i].DistanceSquaredTo(middle));
        }
    }

    /// <summary>The places of a leg as a soft line on the ground, one for the start and one for each point.</summary>
    private Vector3[] Smooth(int start, RouteLeg leg)
    {
        int[] cells = [start, .. leg.Points.Select(p => p.Cell)];
        var line = new Vector3[cells.Length];
        for (int n = 0; n < cells.Length; n++)
        {
            // The mean of the neighbours takes the steps of the grid out. The ends stay where they are.
            int reach = Math.Min(4, Math.Min(n, cells.Length - 1 - n));
            float x = 0, z = 0;
            for (int k = n - reach; k <= n + reach; k++) { x += Map.CentreX(cells[k]) / 1000f; z += Map.CentreY(cells[k]) / 1000f; }
            x /= reach * 2 + 1;
            z /= reach * 2 + 1;
            line[n] = new Vector3(x, Snapshot.GroundAt(Map, (int)(x * 1000), (int)(z * 1000)), z);
        }
        return line;
    }
}
