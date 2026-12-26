using Godot;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

// Patrol and escort: orders that go on until something else is ordered. Here a click becomes the right one of them.
public partial class Battle
{
    private const float NearSign = 26; // units of the screen: so near to the first point a click means that point

    private bool Friend(int unit) => unit >= 0 && Now.Alive[unit] && Now.Team[unit] == Now.Team[Selected.First()];

    /// <summary>A plain right-click on this unit means: go with him. Not for buildings, and not inside the selection, where it is a move.</summary>
    private bool Followed(int unit) => Friend(unit) && Now.Kind[unit] != Mover.Fixed && !Selected.Contains(unit) && Selected.Any(i => Now.Kind[i] != Mover.Fixed);

    /// <summary>A click on this unit with the order Escort would work.</summary>
    public bool CanEscort(int unit) => Selected.Count > 0 && Friend(unit) && Selected.Any(i => i != unit && Now.Kind[i] != Mover.Fixed);

    private void EscortAt(int friend, bool queue)
    {
        string? wrong = !Friend(friend) ? "Click a friend: a unit or a building" : !CanEscort(friend) ? "Nobody escorts himself. Click another friend" : null;
        if (wrong != null) { _sounds.Play("deny"); Say(wrong); return; } // the order still waits for a click
        EndPending(queue);
        Give(OrderKind.Escort, CellAt(Now.Place[friend]), friend, queue);
        Mark(Now.Place[friend], Look.Of(OrderKind.Escort));
    }

    private void PatrolTo(Vector3 place, bool queue)
    {
        (int[] units, int start, bool closed) = CircleAt(place);
        if (units.Length == 0) Give(OrderKind.Patrol, CellAt(place), -1, queue);
        else if (closed) { _sounds.Play("deny"); Say("This patrol is a circle already"); return; }
        else Submit(new Command(Player, OrderKind.Patrol, start, -1, units, CellEnd: start, Queue: true));
        Mark(units.Length == 0 ? place : GroundOf(start), Look.Of(OrderKind.Patrol));
    }

    /// <summary>A click at the mouse would close a patrol into a circle.</summary>
    public bool ClosesHere => Pending == OrderKind.Patrol && !PointerOnScreen && Pointer is { } place && CircleAt(place) is { Units.Length: > 0, Closed: false };

    /// <summary>The selected units whose patrol has three points and begins at a place, with its first point, and whether it is a circle already.</summary>
    private (int[] Units, int Start, bool Closed) CircleAt(Vector3 place)
    {
        foreach (IGrouping<long, int> group in Selected.Where(i => Book.Of(i) is [.., { Order.Kind: OrderKind.Patrol }]).GroupBy(Book.KeyOf))
        {
            IReadOnlyList<Step> steps = Book.Of(group.First());
            int from = steps.Count;
            while (from > 0 && steps[from - 1].Order.Kind == OrderKind.Patrol) from--;
            if (steps.Skip(from).Count(s => !s.Closes) < 2) continue; // with the first one that makes three
            int start = StartOf([.. group], steps, from);
            if ((GroundOf(start) with { Y = 0 }).DistanceTo(place with { Y = 0 }) < 6 || SignAt(GroundOf(start)) is { } sign && SignAt(place) is { } at && sign.DistanceTo(at) < NearSign) return ([.. group.Order()], start, steps.Skip(from).Any(s => s.Closes));
        }
        return ([], -1, false);
    }

    /// <summary>Where a sign for a place on the ground is on the screen, or nothing when it is behind the camera.</summary>
    public Vector2? SignAt(Vector3 place)
    {
        place.Y = Math.Max(place.Y, WaterLevel) + 0.5f;
        return Camera.IsPositionBehind(place) ? null : Camera.UnprojectPosition(place);
    }

    /// <summary>The patrol that a unit is on now, for the forecast of its way. Nothing when its patrol has not begun.</summary>
    public Round? RoundOf(int unit) => Now.Patrols[unit] is { Count: > 0 } patrol && Book.Of(unit) is [{ Order.Kind: OrderKind.Patrol } first, ..] && first.SentAt < Now.Tick ? new Round(patrol.Start, patrol.Next, patrol.Back) : null;

    /// <summary>Where units are when they begin a step of their list: the first point of a patrol, for example.</summary>
    public int StartOf(int[] units, IReadOnlyList<Step> steps, int n)
    {
        if (n == 0 && units.Where(i => RoundOf(i) != null).ToArray() is { Length: > 0 } going)
        {
            Vector3 mean = going.Aggregate(Vector3.Zero, (sum, i) => sum + GroundOf(Now.Patrols[i].Start)) / going.Length;
            return going.Select(i => Now.Patrols[i].Start).MinBy(c => GroundOf(c).DistanceSquaredTo(mean));
        }
        return PlaceBefore(units, steps, n) is >= 0 and var place ? place : CellAt(units.Aggregate(Vector3.Zero, (sum, i) => sum + Now.Place[i]) / units.Length);
    }

    /// <summary>Where the steps before a step end, or -1 when none of them has a place. A patrol ends where it began.</summary>
    public int PlaceBefore(int[] units, IReadOnlyList<Step> steps, int n)
    {
        while (--n >= 0)
        {
            Step step = steps[n];
            if (step.Order.Kind == OrderKind.Patrol)
            {
                while (n > 0 && steps[n - 1].Order.Kind == OrderKind.Patrol) n--;
                return StartOf(units, steps, n);
            }
            if (step.OnTheSpot) continue;
            if (step.Order.Kind == OrderKind.Retreat && Routes.Groups.FirstOrDefault(r => r.Steps.Contains(step) && units.Contains(r.Units[0])) is { } route && route.Legs[Array.IndexOf(route.Steps, step)] is { Found: true, Blind: false } leg) return leg.Goal;
            if (step.Cell >= 0) return step.Cell;
        }
        return -1;
    }
}
