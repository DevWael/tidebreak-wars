using Godot;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

// The match against the walking island, with everything the player has on his screen: it walks, it kneels, its heart is open. Computers lead his army.
public partial class Screens
{
    private async Task WalkingIsland()
    {
        if (!Wants("isle")) return;
        bool two = OS.GetCmdlineUserArgs().Contains("--two");
        if (two) Sides.Persons = new Dictionary<int, string> { [0] = "Nour", [1] = "Sami" }; // no text
        _battle = main.StartMatch(MatchSetup.AgainstIsle(8, NewCoast.SkerryBay.Title, BotLevel.Medium, [.. Enumerable.Repeat((BotLevel?)null, two ? 2 : 1)]).With("egypt", two ? "france" : "russia", "russia"));
        if (two) Sides.Persons = new Dictionary<int, string> { [0] = "Nour", [1] = "Sami" }; // no text
        RenderingServer.RenderLoopEnabled = false; // needs --fixed-fps
        await Settle();
        Match match = _battle.Match;
        for (byte p = 0; p < (two ? 2 : 1); p++) match.StandIn(p, BotLevel.Hard);
        foreach ((string name, int second, float away) in new[] { ("isle-wakes", 172, 330f), ("isle-walks", 330, 360f), ("isle-kneels", 515, 250f) })
        {
            _battle.SkipTo(second * Tide.TicksPerSecond);
            Look(away);
            await Shown();
            await Picture(name);
        }
        for (int n = 0; n < IslePlan.Heart && match.World.Isle is { Act: < 3 }; n++) if (n % 3 != 1) match.LosePart(n);
        _battle.SkipTo(match.World.Tick + 60);
        Look(260);
        await Shown();
        Vector2 heart = main.Hud!.Part<IslePanel>().Keys_[IslePlan.Heart].GetCenter();
        await Mouse(heart.X, heart.Y);
        await Frames(40);
        await Picture("isle-heart");
        RenderingServer.RenderLoopEnabled = true;

        async Task Picture(string name)
        {
            RenderingServer.RenderLoopEnabled = true;
            await Save(name);
            RenderingServer.RenderLoopEnabled = false;
        }
        void Look(float away) { IsleView isle = _battle!.Now.Isle!; _battle.LookFrom(_battle.Raised(isle.Place, _battle.DeckOfIsle), away, 0); } // as after a press on a part of it
        async Task Shown() { _battle!.SkipTo(match.World.Tick + 2); _battle.Paused = false; await Frames(6); _battle.Paused = true; }
    }
}
