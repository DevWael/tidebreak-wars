using System.Net;
using Godot;
using TidebreakWars.Rules;
using TidebreakWars.Together;
using Phase = TidebreakWars.Together.Stage; // the game has a stage of its own

namespace TidebreakWars.Game;

// The door from the first screen into a match with others. The match itself is in Main.Together.cs.
public partial class Main
{
    /// <summary>The matches of the house, an address to type, and the key to open a match.</summary>
    /// <param name="why">Why the last match came to nothing.</param>
    public void ShowTogether(Refusal why = Refusal.None) => ShowTogether(new TogetherScreen(TogetherScreen.Say(why)));

    private void ShowTogether(TogetherScreen page)
    {
        EndBattle();
        _music.Set(Music.Mood.Menu);
        page.Back += ShowHome;
        page.Parts += evening => ShowGoodbye(evening);
        page.Triumph += () => _music.Set(Music.Mood.Won);
        page.Races += RunRace;
        page.GoesOn += file => LoadSaved(file, sentence => ShowTogether(new TogetherScreen(sentence)), true);
        page.Begins += session =>
        {
            _keeper?.QueueFree();
            AddChild(_keeper = new HouseKeeper(session));
            RunTogether(session);
        };
        Show(page, page.Leave);
    }

    /// <summary>For pictures and tests: a page that shows what it is told.</summary>
    internal void ShowForPictures(TogetherScreen page) => ShowTogether(page);

    private HouseKeeper? _keeper;

    /// <summary>One more match: the same people sit at the table again.</summary>
    private void ShowTable(Session session)
    {
        _keeper?.Free(); // the table answers itself
        _keeper = null;
        ShowTogether(new TogetherScreen(session: session));
    }

    /// <summary>As long as a match lives on this computer, who was in it and looks for it in the house gets an answer. It goes by itself when the match is over.</summary>
    private sealed partial class HouseKeeper(Session session) : Node
    {
        private readonly HouseDoor _door = new(session);
        public override void _Process(double delta) { _door.Look(); if (session.Stage is Phase.Ended or Phase.Refused) { if (GetParent<Main>()._keeper == this) GetParent<Main>()._keeper = null; QueueFree(); } }
        public override void _ExitTree() => _door.Dispose();
    }

    /// <summary>For development pictures.</summary>
    private void PreviewTogether(string name)
    {
        MatchChoice.SetBases(true);
        MatchChoice.SetMap("Great Delta"); // no text
        if (name.EndsWith("coast")) MatchChoice.SetCoast(33); // no text
        MatchChoice.SetCountry("egypt");
        if (name == "together-empty") { var alone = new TogetherScreen(); alone.Pretend(); ShowTogether(alone); return; } // no text
        if (name == "together")
        {
            var page = new TogetherScreen();
            var at = new IPEndPoint(IPAddress.Loopback, 9);
            page.Pretend(new Invitation(at, 1, Called.Of("Nour", 0), "Storm Coast", 1, 2, Pack.Rules, Version, false, false), new Invitation(at, 2, Called.Of("Sami", 7), "Great Delta", 3, 4, Pack.Rules, Version, true, true), new Invitation(at, 3, Called.Of("Lena", 21), "Coral Isles", 2, 2, Pack.Rules, Version, true, false)); // no text
            ShowTogether(page);
            return;
        }
        if (name.EndsWith("survival")) { MatchChoice.SetSurvival(true); MatchChoice.SetLevel(BotLevel.Hard); MatchChoice.SetMap("Storm Coast"); } // no text
        if (name.EndsWith("isle")) MatchChoice.SetIsle(); // no text
        if (name.EndsWith("mission")) Campaign.Pretend(("nine1", BotLevel.Medium, 900), ("nine2", BotLevel.Medium, 900), ("nine3", BotLevel.Medium, 900), ("nine3two", BotLevel.Medium, 900)); // no text
        if (name == "together-goodbye") { Show(new GoodbyeScreen(SampleTable.Tonight(), SampleTable.Tonight().Friends[0].Key, true), ShowHome); return; } // no text
        bool evening = name.Contains("evening") || name.EndsWith("plan"); // no text
        if (evening) MatchChoice.SetBases(!name.EndsWith("plan")); // no text
        SampleTable table = SampleTable.Set(name.EndsWith("mission") ? "nine4two" : null, evening, name.EndsWith("eight")); // no text
        AddChild(table);
        if (name.EndsWith("plan")) table.BeginTourney(); // no text
        if (name.EndsWith("sharp")) table.Host.SetRace(Campaign.NextSharp.Id); // no text
        var screen = new TogetherScreen(session: name.StartsWith("together-guest") ? table.Guest : table.Host); // no text
        screen.PretendCode("772 234"); // no text
        ShowTogether(screen);
        if (name == "together-list") screen.PressField("Country4"); // no text
    }
}
