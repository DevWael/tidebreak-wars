using TidebreakWars.Record;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

// The page RIVALS, and what the commanders bring to a match.
public partial class Main
{
    /// <summary>Every enemy knows what he has seen of the player. When that is switched off nobody knows anything, also not in a match that is started again.</summary>
    private static MatchSetup WithRivals(MatchSetup setup) => Rivalry.Bring(setup, Settings.RivalsRemember ? Records.Book.Matches : []);

    public void ShowRivals()
    {
        EndBattle();
        _music.Set(Music.Mood.Menu);
        var page = new RivalsScreen();
        page.Closed += ShowHome;
        page.Start += match => LoadMatch(MatchChoice.Rival(match, NewSeed()));
        Show(page, ShowHome);
    }

    private void PreviewRivals(string name)
    {
        SampleRecord.Use(name == "rivals-new" ? [] : SampleRecord.SomeRivals());
        if (name == "home-rivals") { ShowHome(); return; }
        if (name == "rivals-revenge") MatchChoice.SetCountry("usa"); // whom one points at is somebody else
        if (name.StartsWith("loading"))
        {
            string[] enemies = ["france", "egypt", "russia"];
            MatchSetup setup = name == "loading-rival" ? RivalMatch.Of("egypt")!.Setup(1, "usa", BotLevel.Medium) : new(1, [new(0, null, Country: "usa"), .. enemies.Select(e => new PlayerSetup(1, BotLevel.Medium, Country: e))], Map: "Storm Coast", Mode: MatchMode.Bases); // no text
            var loading = new LoadingScreen(WithRivals(setup), true);
            Show(loading);
            loading.Show(0.62f);
            return;
        }
        ShowRivals();
        if (name == "rivals-revenge") ((RivalsScreen)_screen!).Point("egypt"); // no text
    }
}
