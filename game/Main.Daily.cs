namespace TidebreakWars.Game;

// The daily challenge: from the first screen, and from its calendar.
public partial class Main
{
    private void PlayDaily(Daily day)
    {
        MatchChoice.Load();
        LoadMatch(day.InColours(MatchChoice.Colour));
    }

    internal void ShowDays(DateOnly day)
    {
        EndBattle(); // it can be the page after a match
        _music.Set(Music.Mood.Menu);
        var days = new DailyScreen(day);
        days.Closed += ShowHome;
        days.Play += PlayDaily;
        Show(days, ShowHome);
    }
}
