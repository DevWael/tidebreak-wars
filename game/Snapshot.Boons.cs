using Godot;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

/// <summary>What the player has of powers.</summary>
/// <param name="NextAt">Points in all that open the next choice, or 0 when none is left.</param>
public sealed record BoonsView(int Points, int Earned, int NextAt, BoonKind[] Offers, (BoonKind Kind, BoonLack Lack, int Wait)[] Own);

/// <summary>A power at work that the player may see.</summary>
/// <param name="Ours">Used by his side.</param>
/// <param name="Age">Ticks since it was used. Works: ticks since it began to work, below 0 before.</param>
/// <param name="Left">Ticks until it is over.</param>
public readonly record struct UsedBoonView(int Number, BoonKind Kind, int Player, bool Ours, Vector3 Place, float Radius, int Age, int Works, int Left);

// The powers of commanders: see BoonBar.cs and Battle.Boons.cs.
public sealed partial class Snapshot
{
    /// <summary>What the player can choose and use, or null in a match without powers.</summary>
    public BoonsView? Boons { get; private set; }
    public readonly List<UsedBoonView> UsedBoons = [];

    private void ReadBoons(Match match, TeamView view, bool all, float water)
    {
        UsedBoons.Clear();
        Boons = null;
        if (match.BoonsOf(Battle.Player) is not { } own) return;
        Boons = new BoonsView(own.Points, own.Earned, own.Chosen.Count < Boon.Opens.Length ? Boon.Opens[own.Chosen.Count] : 0, [.. match.OffersFor(Battle.Player)],
            [.. own.Chosen.Select(k => (k, match.WhyNotBoon(Battle.Player, k), match.BoonRest(Battle.Player, k)))]);
        foreach (UsedBoon used in match.UsedBoons)
        {
            Boon boon = Boon.Of(used.Kind);
            bool ours = match.World.SideOf(used.Player) == _own;
            if (all || ours || boon.Radius == 0 || Touches(view, used.X, used.Y, boon.Radius))
                UsedBoons.Add(new UsedBoonView(used.Number, used.Kind, used.Player, ours, OnGroundAt(match.World.Map, used.X, used.Y, water), boon.Radius / 1000f, Tick - used.Since, Tick - used.Works, used.Until - Tick));
        }
    }

    // Nobody sees into smoke, so its rim counts too.
    private static bool Touches(TeamView view, int x, int y, int radius)
    {
        if (view.Vision.Sees(x, y)) return true;
        int rim = radius + 5000;
        foreach ((int dx, int dy) in (ReadOnlySpan<(int, int)>)[(rim, 0), (-rim, 0), (0, rim), (0, -rim), (rim * 7 / 10, rim * 7 / 10), (-rim * 7 / 10, rim * 7 / 10), (rim * 7 / 10, -rim * 7 / 10), (-rim * 7 / 10, -rim * 7 / 10)])
            if (view.Vision.Sees(x + dx, y + dy)) return true;
        return false;
    }
}
