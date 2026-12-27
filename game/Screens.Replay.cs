using TidebreakWars.Rules;
using TidebreakWars.Saves;

namespace TidebreakWars.Game;

// A match of six with a person who leaves the fighting to his allies, and its replay: the line with its marks, all and one team.
public partial class Screens
{
    private async Task Replay()
    {
        if (!Wants("replay")) return;
        string[] countries = ["egypt", "germany", "usa", "france", "russia", "iran"];
        SampleReplays.Empty();
        SampleSaves.Use(0);
        GetViewport().Disable3D = true;
        _battle = main.StartMatch(new MatchSetup(9, [.. countries.Select((c, n) => new PlayerSetup((byte)(n / 2), n == 0 ? null : BotLevel.Hard, Country: c))], Map: "Great Delta", Mode: MatchMode.Bases, StartMoney: 20000));
        await Settle();
        _battle.Paused = true;
        _battle.SkipTo(14 * Chronicle.Minute);
        main.ShowHome();
        await Replays.Written;
        main.WatchForPictures(Replays.Shelf.List()[0].File);
        await Until(() => main.Hud is { } hud && IsInstanceValid(hud) && hud.Battle.Replay != null && !hud.Battle.Paused && !main.HasScreen);
        Showing show = main.Hud!.Battle.Replay!;
        await Until(() => show.Timeline.Reached >= show.Ticks);
        Highlight best = show.Tape.Chronicle.Highlights.Where(h => h.Kind != HighlightKind.FirstFight).DefaultIfEmpty(show.Tape.Chronicle.Highlights[0]).Last();
        show.JumpTo(best.Tick + 40);
        await Until(() => show.Target < 0);
        _battle = main.Hud!.Battle;
        _battle.LookFrom(new Godot.Vector2(best.X, best.Y) / 1000, 190, 0);
        await Mouse(960, 520);
        await Save("replay");
        Godot.Rect2 mark = main.Hud.Part<ReplayBar>().Shown[^1].Box;
        await Mouse(mark.GetCenter().X, mark.GetCenter().Y);
        for (int n = 0; n < 8; n++) await Frames(1);
        await Save("replay-mark");
        _battle.SeeAs(1);
        await Mouse(960, 520);
        await Save("replay-team");

        async Task Until(Func<bool> ready) { for (int n = 0; n < 4000 && !ready(); n++) await Frames(1); }
    }
}
