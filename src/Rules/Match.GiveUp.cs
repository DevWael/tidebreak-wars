namespace TidebreakWars.Rules;

// Persons who play against each other may give up. The side of the last one who does has lost, also when computers help it:
// nobody wants to hunt down the helpers of somebody who has gone. Until then a computer leads his army on, see Turn.Into.
// docs/together.md
public sealed partial class Match
{
    private readonly List<byte> _giving = [];

    /// <summary>Whether this person may give up: only where persons stand against each other. In survival, in a mission and in a war all persons are on one side.</summary>
    public bool CanGiveUp(int player)
    {
        if (Winner >= 0 || (uint)player >= (uint)Players.Length || Setup.Players[player].Computer != null || Players[player].Out || Players[player].GaveUp) return false;
        foreach (PlayerSetup other in Setup.Players) if (other.Computer == null && other.Side != Setup.Players[player].Side) return true;
        return false;
    }

    private void TakeGivenUp()
    {
        foreach (byte player in _giving)
        {
            if (!CanGiveUp(player)) continue; // the match was over in the same tick, or he has pressed twice
            Players[player].GaveUp = true;
            int side = Setup.Players[player].Side;
            bool fell = HasGivenUp(side);
            Tell(EventKind.GaveUp, player, fell ? 0 : 1);
            if (!fell) continue;
            int left = 0, last = -1;
            for (int other = 0; other < World.Sides; other++) if (other != side && !IsOut(other)) { left++; last = other; }
            if (left == 1) Winner = last; else Leave(side);
        }
        _giving.Clear();
    }

    /// <summary>Whether all persons of a side have given up.</summary>
    public bool HasGivenUp(int side)
    {
        bool any = false;
        for (int p = 0; p < Players.Length; p++)
        {
            if (Setup.Players[p].Side != side || Setup.Players[p].Computer != null) continue;
            if (!Players[p].GaveUp) return false;
            any = true;
        }
        return any;
    }
}
