using Godot;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

// With the mouse over a base on the small map its card says who leads it. Nothing is written on the map itself.
public sealed partial class Minimap
{
    /// <summary>The bases that have a name in this picture, for the self-test.</summary>
    internal List<(int Player, Rect2 Box)> Named { get; } = [];

    private void NameBases(Snapshot now, Rect2 box)
    {
        Named.Clear();
        if (!Hovers(box)) return;
        const float reach = 15;
        Vector2 scale = box.Size / _size;
        for (int i = 0; i < now.Count; i++)
        {
            if (now.Kind[i] != Mover.Fixed || !now.Alive[i] && !now.Remembered[i] || !Flags.FliesOn(Battle.Match.World.Types[now.Type[i]])) continue;
            int player = now.Player[i];
            if (player >= Battle.Match.Setup.Players.Length || Persons.Of(player) is not { } called) continue;
            var around = new Rect2(box.Position + new Vector2(now.Place[i].X, now.Place[i].Z) * scale - Vector2.One * reach, Vector2.One * 2 * reach);
            Named.Add((player, around));
            Button(around, _ => { }, new Tip(called, Sides.NationOf(player) is { } nation ? T(nation.Name) : "")); // a click still moves the view: _Input
        }
    }
}
