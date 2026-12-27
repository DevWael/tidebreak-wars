using Godot;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

/// <summary>What the player has asked for and not taken back.</summary>
/// <param name="Target">The slot of the enemy, or -1 for a place.</param>
/// <param name="To">The ally who was asked.</param>
public readonly record struct WishView(Vector3 Place, int Cell, int Target, int To);

// The marks of allies who help each other: see AllyMarks.cs.
public sealed partial class Snapshot
{
    public readonly List<AllyMark> Marks = [];
    public readonly List<WishView> Wishes = [];
    /// <summary>For each player: he can be asked for help.</summary>
    public readonly bool[] Helpers = new bool[World.MostPlayers];

    private void ReadAllies(Match match)
    {
        match.ReadMarks(Battle.Player, Marks);
        Wishes.Clear();
        foreach (Call call in match.Calls)
            if (call.From == Battle.Player && call.Kind != CallKind.Defend) Wishes.Add(new WishView(OnGround(match.World.Map, call.Cell), call.Cell, match.World.SlotOf(call.Target), call.To));
        for (int p = 0; p < Helpers.Length; p++) Helpers[p] = match.HasBases && match.IsHelper(Battle.Player, p);
    }
}
