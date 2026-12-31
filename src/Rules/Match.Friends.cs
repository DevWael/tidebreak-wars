namespace TidebreakWars.Rules;

// Two or more persons side by side in a match with bases: what friends in survival have (Match.Survival.Shared.cs), they have here too.
// They give each other money and units, and whoever loses his base plays on with what he has left until a friend brings him a base
// vehicle. Without this the weaker one of two friends sat beside the match from the first lost base on: docs/fourth-stranger.md.
// Nothing of this runs for one person, alone or with computers as friends, and in replays and saves from before.
public sealed partial class Match
{
    /// <summary>Several persons play on one side, and it is no survival and no mission.</summary>
    public bool HasFriends => Setup.Shared && HasBases && Survival == null && Isle == null && Mission == null;

    private bool IsFriendDown(int player) => HasFriends && (uint)player < (uint)Players.Length && Setup.Players[player].Computer == null && !Players[player].Out && !HasCore(player);

    private bool AreFriends(int one, int two) => HasFriends && one != two && (uint)one < (uint)Players.Length && (uint)two < (uint)Players.Length && Setup.Players[one].Side == Setup.Players[two].Side && !Players[one].Out && !Players[two].Out;

    /// <summary>He has no base any more, but plays on as long as another person of his side stands. What waited to be built is paid back.</summary>
    private bool PlaysOn(int player)
    {
        if (!IsFriendDown(player)) return false;
        bool stands = false;
        for (int p = 0; p < Players.Length && !stands; p++) stands = AreFriends(player, p) && Setup.Players[p].Computer == null && HasCore(p);
        if (stands) while (Players[player].Queue.Count > 0) GiveBack(Players[player], Players[player].Queue.Count - 1);
        return stands;
    }
}
