using TidebreakWars.Rules;
using TidebreakWars.Together;

namespace TidebreakWars.Game;

// Somebody only watches a match of others. He sees what one side sees, and never the whole coast: in the same room one word is enough
// to give a base away. docs/evening.md
public partial class Battle
{
    /// <summary>He wants to look through the eyes of this player. Main builds the battle anew for him.</summary>
    public event Action<int>? EyesWanted;
    /// <summary>He watches others who are still at the table: he has no army here, or has lost it.</summary>
    public bool LooksOn => Watching && Together != null;

    /// <summary>The players through whose eyes he may look. Whoever could have the army of a computer sees only what that army sees.</summary>
    internal static int[] EyesOf(Session session, Match? match = null)
    {
        MatchSetup setup = session.Setup!;
        // Whoever is out sees with his friends as long as they fight, and not with their enemies.
        int own = !session.Watches && session.Player >= 0 ? setup.Players[session.Player].Side : -1;
        bool Stands(int p) => match == null || !match.Players[p].Out && !match.IsOut(setup.Players[p].Side);
        int[] free = session.Watches ? [.. session.FreeArmies.Where(p => setup.Players[p].Computer != null && Stands(p))] : [];
        if (free.Length > 0) return free[..1];
        int[] all = [.. Enumerable.Range(0, setup.Players.Length - (setup.AgainstOne ? 1 : 0)).Where(Stands)];
        if (all.Any(p => setup.Players[p].Side == own)) all = [.. all.Where(p => setup.Players[p].Side == own)];
        // One of each side is enough: they see the same.
        return [.. all.OrderBy(p => session.PersonOf(p) == null ? 1 : 0).GroupBy(p => setup.Players[p].Side).Select(g => g.First()).Order()];
    }

    internal int[] Eyes => Together == null ? [] : EyesOf(Together, Match);

    /// <summary>From now on he only looks, with the fog of the player whose battle this is.</summary>
    internal void LookOn()
    {
        Watching = _fell = _sideFell = true;
        StopPlacing();
        StopAiming();
        Selected.Clear();
        _orders.Clear();
        _planned.Clear();
        (Pending, Planning, Tool) = (null, false, Tool.None);
    }

    internal void LookThrough(int player) { if (player != Player && Eyes.Contains(player)) EyesWanted?.Invoke(player); }

    /// <summary>All have said yes: the army through whose eyes he has looked is his.</summary>
    internal void TakeArmy()
    {
        Watching = _fell = _sideFell = _demo = false;
        _sounds.Voices.Announce("welcome");
        _greeted = false; // the view goes to the base
    }

    /// <summary>The world was built anew while he leads what was the army of a computer: it is his all the same.</summary>
    internal void LeadsOn() => _demo = false;

    /// <summary>The match is won for who sits here. Whoever was out and has looked through the eyes of others has lost all the same, and for who only watched it is a victory of others.</summary>
    internal bool Won => LooksOn && !Together!.Watches && Together.Player >= 0 ? Match.Setup.Players[Together.Player].Side == Now.Winner : LooksOn || Now.Winner == Side;

    /// <summary>The word at the end for who only watches: the name of who has won. Null for all others.</summary>
    internal string? Verdict => Together is { Watches: true } && Now.Winner >= 0 ? T($"{Sides.FullName(Now.Winner)} wins", "victory").Caps()
        : Together is { War: { } all } && Now.Winner >= 0 && Match.Setup.Players[Player].Side == Now.Winner && Match.Setup is { War: not 0, Giants: true } && all.War.Over ? T("The coast is ours").Caps()
        : Together == null && Replay == null && Won && Conquests.IsLast(Match.Setup.War) ? T("The coast is yours").Caps() : null;
}
