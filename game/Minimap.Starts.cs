using Godot;
using static TidebreakWars.Game.Look;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

// Where an enemy can have begun: every start place of the coast that the player has not seen yet, as the page before the match shows them. Whoever has his first
// army ready knows where to look (docs/player.md). It betrays nothing: a place goes as soon as its ground was seen, whether somebody is there or not.
public sealed partial class Minimap
{
    /// <summary>The places that are shown, for the self-test.</summary>
    public int StartsShown { get; private set; }

    private void PaintStarts(Snapshot now, Vector2 corner, Vector2 scale)
    {
        StartsShown = 0;
        if (!Battle.Match.HasBases || Battle.Mission != null || Battle.Watching || now.Winner >= 0) return;
        World world = Battle.Match.World;
        for (int start = 0; start < Map.Plan.Starts.Length; start++)
        {
            int cell = Map.Home(start, Mover.Land);
            if (now.Knows(cell) || Leads is >= 0 and var leader && world.StartOf(leader) == start) continue;
            StartsShown++;
            Vector2 at = corner + new Vector2(Map.CentreX(cell), Map.CentreY(cell)) / 1000 * scale;
            Disc(this, at, 8.5f, new Color(Kit.Ground, 0.85f));
            DrawArc(at, 8, 0, Mathf.Tau, 28, Kit.Quiet, 1.4f, true);
            Plain(this, at + new Vector2(0, 5), "?", Kit.Small, Kit.Quiet, HorizontalAlignment.Center, Strong); // no text
        }
    }

    /// <summary>Whoever leads the enemies of the player, or -1.</summary>
    private int Leads => Battle.Match.Setup.Leader is >= 0 and var leader && Battle.Match.World.SideOf(leader) != Sides.Own ? leader : -1;

    /// <summary>A golden star over the base with which it all ends: MatchSetup.Leader.</summary>
    private void PaintLeader(Snapshot now, Vector2 corner, Vector2 scale)
    {
        if (Leads is not (>= 0 and var leader) || now.Winner >= 0) return;
        int cell = Map.Home(Battle.Match.World.StartOf(leader), Mover.Land);
        Vector2 at = corner + new Vector2(Map.CentreX(cell), Map.CentreY(cell)) / 1000 * scale;
        Disc(this, at, 13, new Color(Kit.Ground, 0.85f));
        DrawArc(at, 12.5f, 0, Mathf.Tau, 32, Sides.ColourOf(leader), 2, true);
        Icon(this, "best", at, 21, Gold); // no text
    }
}
