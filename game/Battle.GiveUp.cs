using TidebreakWars.Rules;

namespace TidebreakWars.Game;

// Giving up against friends: Match.GiveUp.cs. The one who did it looks on while his team plays on.
public partial class Battle
{
    /// <summary>Only against other persons, and only who leads an army himself.</summary>
    internal bool CanGiveUp => Together is { } together && (!together.Open || together.IsHost) && !Watching && !_demo && Match.CanGiveUp(Player);

    /// <summary>Another person of his team still plays. A computer leads the army on for them.</summary>
    internal bool TeamGoesOn => Enumerable.Range(0, Match.Players.Length).Any(p => p != Player && Match.World.SideOf(p) == Side && Match.Setup.Players[p].Computer == null && !Match.Players[p].GaveUp);

    internal void GiveUp()
    {
        if (!CanGiveUp) return;
        Tell(new Command(Player, OrderKind.GiveUp, -1, -1, []));
        // Nothing happens while the match stands still, and nobody would know why.
        if (Together!.PausedBy >= 0 && !TeamGoesOn) Together.SetPace(Together.Percent, false);
    }

    /// <summary>A person has given up, and a computer leads his army. When his side is beaten by it the others hear that instead.</summary>
    private void TellGaveUp(int player)
    {
        if (player == Player) return;
        int side = Match.World.SideOf(player);
        Alerts.Add(side == Side ? AlertKind.AllyOut : AlertKind.SideOut, GroundOf(Map.Home(Match.World.StartOf(player), Mover.Land)), side: side).Text = T($"{Sides.PlayerName(player)} gave up");
        _sounds.Play(side == Side ? "lost" : "taken"); // no text
    }
}
