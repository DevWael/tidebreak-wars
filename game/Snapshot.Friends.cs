using TidebreakWars.Rules;

namespace TidebreakWars.Game;

/// <summary>How somebody of the own side is doing in a match that several persons play side by side: Match.Friends.cs.</summary>
/// <param name="Bare">He has lost his main building and has not put up another one.</param>
/// <param name="Down">He has no base any more, and plays on with what he has left.</param>
public sealed record FriendView(int Player, int Money, bool Bare, bool Down);

public sealed partial class Snapshot
{
    /// <summary>All of the own side, or nobody when no other person is there.</summary>
    public FriendView[] Friends = [];
    public FriendView? FriendOf(int player) => Array.Find(Friends, f => f.Player == player);

    private void ReadFriends(Match match)
    {
        if (!match.HasFriends) { Friends = []; return; }
        int side = match.Setup.Players[Battle.Player].Side;
        Friends = [.. Enumerable.Range(0, match.Players.Length).Where(p => match.Setup.Players[p].Side == side && !match.Players[p].Out)
            .Select(p => match.IsDown(p) is var down ? new FriendView(p, match.Players[p].Money, !down && match.LacksCommand(p), down) : null!)];
    }
}
