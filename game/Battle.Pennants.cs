using Godot;

namespace TidebreakWars.Game;

// The flag of a base, and below it the pennant of the person who leads it: Flags.Pennant.cs.
public partial class Battle
{
    private void FlyFlag(int player, Vector3 pole, float hoist)
    {
        _flags.Draw(Nation.Find(Match.Setup.Players[player].Country), pole, 1, hoist);
        if (Persons.Of(player) is { } called) _flags.Pennant(called, Sides.CoatOf(Match.Setup.Players[player].Side, player), pole, 1, hoist);
    }

    /// <summary>How many pennants fly in the picture, for the self-test.</summary>
    internal int Pennants => _flags.Flown;
}
