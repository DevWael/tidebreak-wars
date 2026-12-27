using Godot;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

/// <summary>One order in the queue of a unit. All units that got the order share the same step, so it is drawn once.</summary>
/// <param name="between">Where an order leads that has two places.</param>
public sealed class Step(Command order, int between)
{
    private static int _made;

    public readonly int Id = ++_made;
    public readonly Command Order = order;
    /// <summary>The tick at which the match got the order. Until then it waits: in the plan, or because the match is paused.</summary>
    public int SentAt { get; set; } = int.MaxValue;
    /// <summary>Where it leads. For an attack this is the last place at which the target was seen, never more.</summary>
    public int Cell { get; set; } = between;

    /// <summary>The id of the target. Another unit can have its slot later.</summary>
    public int TargetId { get; set; } = -1;
    /// <summary>It is done on the spot: use the ability, or wait for the sea.</summary>
    public bool OnTheSpot => Order.Kind is OrderKind.Ability or OrderKind.AwaitTide;
    /// <summary>The friend to escort is lost. The step waits in the list until its turn, and is left out then.</summary>
    public bool Gone { get; set; }
    /// <summary>It adds no point to a patrol, but closes its way into a circle.</summary>
    public bool Closes => Order.Kind == OrderKind.Patrol && Order.CellEnd >= 0;

    /// <summary>Steps of a save came in with their own numbers. New ones get others.</summary>
    public static void GoOnAfter(int id) => _made = Math.Max(_made, id);
}

/// <summary>
/// Remembers what the player told each unit to do, in order. The rules know this too, but there every unit has its own
/// parking place; here the order stays the one that the player gave, so a whole group shows one clear line. It also
/// holds orders that the match has not got yet.
/// </summary>
public sealed class OrderBook(Map map)
{
    private int Middle(int a, int b) => (a / map.Width + b / map.Width) / 2 * map.Width + (a % map.Width + b % map.Width) / 2;

    private readonly List<Step>[] _steps = [.. Enumerable.Range(0, Snapshot.Capacity).Select(_ => new List<Step>())];

    public IReadOnlyList<Step> Of(int unit) => _steps[unit];

    /// <summary>For a save: the units that have something to do. Units with the same order hold the same step.</summary>
    public (int Unit, List<Step> Steps)[] Kept
    {
        get => [.. Enumerable.Range(0, _steps.Length).Where(unit => _steps[unit].Count > 0).Select(unit => (unit, _steps[unit]))];
        init { foreach ((int unit, List<Step> steps) in value) { _steps[unit].AddRange(steps); foreach (Step step in steps) Step.GoOnAfter(step.Id); } }
    }

    /// <summary>The player gave an order.</summary>
    public Step? Note(Command order)
    {
        if (order.Kind is OrderKind.SetStance or OrderKind.SetAuto or OrderKind.SetCare) return null;
        // A field is many steps at once, and rings on the ground show them: see Battle.Mines.cs.
        if (order.Kind == OrderKind.LayMines) { if (!order.Queue) foreach (int unit in order.Units) _steps[unit].Clear(); return null; }
        // A transport comes to those who get in, so no line shows a way. Who is let out on the way changes no way either.
        if (order.Kind == OrderKind.Leave) return null;
        if (order.Kind == OrderKind.Enter && order.Target >= 0) { if (!order.Queue) foreach (int unit in order.Units) _steps[unit].Clear(); return null; }
        var step = new Step(order, order.CellEnd < 0 ? order.Cell : Middle(order.Cell, order.CellEnd));
        foreach (int unit in order.Units)
        {
            if (order.Kind == OrderKind.Escort && unit == order.Target) continue; // nobody goes with himself: he goes on with what he does
            // An ability used at once ends no order by itself. When the rules drop the plan for it, Follow sees that.
            if (!order.Queue && order.Kind != OrderKind.Ability) _steps[unit].Clear();
            if (order.Kind != OrderKind.None && (order.Kind != OrderKind.Ability || order.Queue)) _steps[unit].Add(step);
        }
        return step;
    }

    /// <summary>An order that never reaches the match.</summary>
    public void Drop(Step step) { foreach (List<Step> steps in _steps) steps.Remove(step); }

    /// <summary>Tells apart what units still have to do: the same number means the same steps.</summary>
    public long KeyOf(int unit)
    {
        long key = 0;
        foreach (Step step in _steps[unit]) key = key * 1_000_003 + step.Id;
        return key;
    }

    /// <summary>How many steps a unit works on now. The rules make one patrol out of all its points, and an escort is not over when it stands still.</summary>
    private static int Going(Snapshot now, int unit) => now.Told[unit] switch
    {
        OrderKind.None or OrderKind.LayMines => 0,
        OrderKind.Patrol => now.Patrols[unit].Count - 1 + (now.Patrols[unit].Circle ? 1 : 0),
        _ => 1,
    };

    /// <summary>Drops the steps that are done. Called between two ticks, when the rules stand still.</summary>
    public void Follow(Snapshot now)
    {
        for (int unit = 0; unit < now.Count; unit++)
        {
            List<Step> steps = _steps[unit];
            if (steps.Count == 0) continue;
            if (!now.Alive[unit]) { steps.Clear(); continue; }
            int known = steps.Count(s => s.SentAt < now.Tick), left = now.Plan[unit].Count(p => p.Kind != OrderKind.LayMines) + Going(now, unit);
            if (known > left) steps.RemoveRange(0, known - left);
            foreach (Step step in steps)
            {
                step.Gone |= step.Order.Kind == OrderKind.Escort && (!now.Alive[step.Order.Target] || now.Id[step.Order.Target] != step.TargetId);
                // Out of sight, the sign stays where he was seen last.
                if (step.Order.Kind is not (OrderKind.Attack or OrderKind.Escort) || step.Order.Target is not (>= 0 and var target) || !now.Alive[target]) continue;
                if (step.TargetId < 0) step.TargetId = now.Id[target];
                if (step.TargetId == now.Id[target]) step.Cell = map.CellAt((int)(now.Place[target].X * 1000), (int)(now.Place[target].Z * 1000));
            }
        }
    }
}
