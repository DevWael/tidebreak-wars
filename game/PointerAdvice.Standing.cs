using Godot;
using static TidebreakWars.Game.Look;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

// What a click does for a patrol or an escort.
public sealed partial class PointerAdvice
{
    /// <summary>One line for all types, because here the sea is no danger: it only leaves out points.</summary>
    private (string Text, Color Colour)? StandingAdvice(Snapshot now)
    {
        (OrderKind kind, int cell, bool later) = Battle.Intent();
        if (kind == OrderKind.Escort)
        {
            int friend = Battle.HoverUnit;
            if (!Battle.CanEscort(friend)) return (T("click a friendly unit or building"), Quiet);
            if (Battle.Pending == null && !Hud.Points) return ("", Quiet);
            string name = Battle.Match.World.Types[now.Type[friend]].Name;
            return (later && Battle.Selected.Any(i => Battle.Book.Of(i).Count > 0) ? T($"then stays with {name}") : T($"stays with {name}"), Good);
        }
        if (kind != OrderKind.Patrol) return Battle.Selected.Any(i => later && Battle.Book.Of(i).Any(s => s.Order.Kind == OrderKind.Escort)) ? (T("not while they protect somebody"), Quiet) : null;
        if (Battle.ClosesHere) return (T("closes the circle"), Of(OrderKind.Patrol));
        bool more = later && Battle.Selected.Any(i => Battle.Book.Of(i) is [.., { Order.Kind: OrderKind.Patrol }]);
        RouteLeg[] legs = [.. Battle.Routes.Pointers.Where(r => r.Cell == cell && r.Leg.Kind == OrderKind.Patrol).Select(r => r.Leg)];
        if (legs.Length == 0) return (more ? T("one more point") : T("patrol there and back"), Ink);
        if (legs.Any(l => l.Blind)) return (more ? T("one more point, not explored yet") : T("patrol there and back, not explored yet"), Quiet);
        if (legs.All(l => !l.Found)) return (T("no way there"), Quiet);
        if (legs.Any(l => l.LeftOut)) return (more ? T("one more point, not in high water") : T("patrol there and back, not in high water"), Sea);
        string time = Minutes(Math.Max(0, legs.Max(l => l.Arrive) - now.Tick));
        return (more ? T($"one more point, there in {time}") : T($"patrol there and back, there in {time}"), Ink);
    }
}
