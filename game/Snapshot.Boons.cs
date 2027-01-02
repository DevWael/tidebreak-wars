using Godot;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

/// <summary>What the player has of powers.</summary>
/// <param name="NextAt">Points in all that open the next choice, or 0 when none is left.</param>
public sealed record BoonsView(int Points, int Earned, int NextAt, BoonKind[] Offers, (BoonKind Kind, BoonLack Lack, int Wait)[] Own)
{
    /// <summary>From the top of the column: his own in the order in which he chose them, then what can be chosen. None ever moves: a power that
    /// became ready once took the place of another under his mouse, and he held the sea instead of calling for repairs.</summary>
    public BoonKind[] InOrder => [.. Own.Select(o => o.Kind), .. Offers];
}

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
            if (all || ours || boon.Radius == 0 || view.SeesRim(used.X, used.Y, boon.Radius))
                UsedBoons.Add(new UsedBoonView(used.Number, used.Kind, used.Player, ours, OnGroundAt(match.World.Map, used.X, used.Y, water), boon.Radius / 1000f, Tick - used.Since, Tick - used.Works, used.Until - Tick));
        }
    }
}
