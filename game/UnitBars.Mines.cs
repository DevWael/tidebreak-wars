using Godot;
using static TidebreakWars.Game.Look;

namespace TidebreakWars.Game;

// The word over a mine that went off, so that nobody wonders where the shot came from.
public partial class UnitBars
{
    /// <summary>The last word over a mine, for the self-test.</summary>
    public string SaidOfMine { get; private set; } = "";

    private void PaintMines()
    {
        Battle.MineBlasts.RemoveAll(b => Battle.MatchClock - b.Since > Battle.MineWords);
        foreach ((Vector3 place, bool sea, bool ours, bool mine, double since) in Battle.MineBlasts)
        {
            SaidOfMine = ours ? sea ? T("Mine! Send a drone") : T("Mine! Send engineers") : mine ? T("Your mine hit") : T("Mine!");
            float age = (float)(Battle.MatchClock - since);
            Banner(place + Vector3.Up * (9 + age), "o-mine", SaidOfMine, ours ? Danger : mine ? Good : Ink, age > 0.8f, 1 - age / (float)Battle.MineWords);
        }
    }
}
