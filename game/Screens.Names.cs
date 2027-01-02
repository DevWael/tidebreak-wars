using Godot;
using TidebreakWars.Rules;
using TidebreakWars.Together;

namespace TidebreakWars.Game;

// Names and crests wherever they are met: PARTS=names tools/screens.sh FOLDER. Each of names-pages, names-battle and names-victory makes its part alone. docs/own-name.md
public partial class Screens
{
    private async Task OwnNames()
    {
        bool all = Wants("names");
        if (!all && !Wants("names-pages") && !Wants("names-battle") && !Wants("names-victory")) return;
        string own = Language.Rtl ? "نور" : "Nour", his = Language.Rtl ? "سامي" : "Sami"; // no text
        if (all || Wants("names-pages"))
        {
            main.Preview("home"); // nobody has a name yet
            await Save("names-home-new", 6);
            Give();
            main.Preview("home");
            await Save("names-home", 6);
            NameWindow.Open(main.ScreenNow!, () => { });
            await Save("names-window", 6);
            main.Preview("gameplay");
            await Save("names-settings", 6);
            main.Preview("together");
            await Save("names-door", 10);
            main.Preview("together-host");
            await Save("names-table", 10);
            main.Preview("medals");
            await Save("names-medals", 6);
        }
        Give();
        if (all || Wants("names-battle"))
        {
            var persons = new Dictionary<int, string> { [0] = Called.Of(own, 0), [1] = Called.Of(his, 7) };
            Sides.Persons = persons;
            MatchSetup setup = MatchSetup.SurviveTogether(8, "Storm Coast", BotLevel.Medium, null, null).With("egypt", "egypt", "russia") with { MapKnown = true }; // no text
            int[] colours = [0, 6, 1];
            GetViewport().Disable3D = true; // the world is only drawn for the picture itself
            _battle = main.StartMatch(setup with { Players = [.. setup.Players.Select((p, n) => p with { Colour = colours[n], Start = n < 2 ? n + 3 : null })] });
            Sides.Persons = persons;
            RenderingServer.RenderLoopEnabled = false; // nothing is drawn while the match runs: needs --fixed-fps
            await Settle();
            for (byte p = 0; p < 2; p++) _battle.Match.StandIn(p, BotLevel.Hard);
            _battle.SkipTo(45 * Tide.TicksPerSecond);
            for (byte p = 0; p < 2; p++) _battle.Match.StandAside(p);
            int[] bases = [.. Enumerable.Range(0, _battle.Now.Count).Where(i => _battle.Now.Alive[i] && Flags.FliesOn(_battle.Match.World.Types[_battle.Now.Type[i]])).OrderBy(i => _battle.Now.Player[i]).Take(2)];
            Vector2 At(int n) => new(_battle.Now.Place[bases[n]].X, _battle.Now.Place[bases[n]].Z);
            _battle.LookFrom((At(0) + At(1)) / 2, Math.Clamp(At(0).DistanceTo(At(1)) * 0.9f, 110, 420), 0);
            await Pass(1);
            RenderingServer.RenderLoopEnabled = true;
            await Save("names-battle");
            for (int n = 0; n < 2; n++) { _battle.LookFrom(At(n) - new Vector2(0, 26), 105, 0); await Frames(2); await Save($"names-base-{n}"); } // no text
            Minimap map = main.Hud!.Part<Minimap>();
            await Mouse(map.Frame.GetCenter().X, map.Frame.GetCenter().Y);
            await Frames(3);
            if (map.Named.Count > 1) { Vector2 on = map.Named[1].Box.GetCenter(); await Mouse(on.X + 1, on.Y + 1); await Frames(14); }
            await Save("names-map");
        }
        if (all || Wants("names-victory"))
        {
            Open(MatchSetup.Duel(4, BotLevel.Medium, BotLevel.Easy));
            RenderingServer.RenderLoopEnabled = false; // as above
            await Settle();
            _battle.SkipTo(int.MaxValue);
            (TidebreakWars.Saves.ReplayHead head, TidebreakWars.Saves.Tape tape) = _battle.PhotoTape();
            System.IO.File.WriteAllBytes($"{folder}/names.tape", TidebreakWars.Saves.ReplayFile.Pack(head with { Played = DateTime.UtcNow, Build = TidebreakWars.Saves.ReplayFile.Build }, tape)); // for tools/film.sh
            for (int n = 0; n < 200 && !main.HasScreen; n++) await Frames(1);
            await Frames(40); // the table comes up
            RenderingServer.RenderLoopEnabled = true;
            await Mouse(1900, 1060);
            await Save("names-victory", 6);
        }

        void Give() { Identity.SetName(own); Identity.SetCrest(0); }
    }
}
