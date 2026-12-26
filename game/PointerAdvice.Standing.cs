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
            if (!Battle.CanEscort(friend)) return ("click a friend: a unit or a building", Quiet);
            return ($"{(later && Battle.Selected.Any(i => Battle.Book.Of(i).Count > 0) ? "then " : "")}stays with {Battle.Match.World.Types[now.Type[friend]].Name}", Good);
        }
        if (kind != OrderKind.Patrol) return Battle.Selected.Any(i => later && Battle.Book.Of(i).Any(s => s.Order.Kind == OrderKind.Escort)) ? ("only when the friend is gone", Quiet) : null;
        if (Battle.ClosesHere) return ("closes the circle", Of(OrderKind.Patrol));
        bool more = later && Battle.Selected.Any(i => Battle.Book.Of(i) is [.., { Order.Kind: OrderKind.Patrol }]);
        string text = more ? "one more point" : "patrol there and back";
        RouteLeg[] legs = [.. Battle.Routes.Pointers.Where(r => r.Cell == cell && r.Leg.Kind == OrderKind.Patrol).Select(r => r.Leg)];
        if (legs.Length == 0) return (text, Ink);
        if (legs.Any(l => l.Blind)) return ($"{text}, not explored yet", Quiet);
        if (legs.All(l => !l.Found)) return ("no way there", Quiet);
        return legs.Any(l => l.LeftOut) ? ($"{text}, left out while the sea is in the way", Sea) : ($"{text}, there in {Minutes(Math.Max(0, legs.Max(l => l.Arrive) - now.Tick))}", Ink);
    }
}
