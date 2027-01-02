using TidebreakWars.Together;

namespace TidebreakWars.Game;

// What is different in a match in which anybody may sit. docs/open-matches.md
public partial class Battle
{
    /// <summary>Pause and speed are not mine: they belong to the host.</summary>
    internal bool IsGuestOfAll => Together is { Open: true, IsHost: false };

    private bool OnlyTheHost()
    {
        if (!IsGuestOfAll) return false;
        Say(T("Only the host can do this"));
        _sounds.Play("deny"); // no text
        return true;
    }
}
