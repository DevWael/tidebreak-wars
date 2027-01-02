using Godot;
using TidebreakWars.Rules;
using TidebreakWars.Saves;
using TidebreakWars.Together;
using Now = TidebreakWars.Together.Stage;

namespace TidebreakWars.Game;

// A match together, from the moment when the host presses START until everybody sits at the table again. docs/together.md
public partial class Main
{
    /// <summary>The match together that runs, or null.</summary>
    internal Session? Friends { get; private set; }
    private bool _atResult;         // the result of the last match is on the screen, or a page that was opened from there
    private bool _staysTogether;    // the battle goes, but the others are still there

    /// <summary>The table is ready and everybody builds the world of the match.</summary>
    private void RunTogether(Session session) { (Friends, _atResult) = (session, false); session.Breathe(); }

    /// <summary>For pictures and tests: the way that START goes, without the table.</summary>
    internal void RunForPictures(Session session) => RunTogether(session);
    /// <summary>For pictures and tests: the table of a session that stands already.</summary>
    internal void ShowForPictures(Session session) => ShowTable(session);
    internal Battle? BattleTogether => _loading ? null : _battle;

    private void LeaveTogether()
    {
        FarDoor.Write(Friends);
        Friends?.Dispose();
        (Friends, _atResult) = (null, false);
    }

    private void LookTogether()
    {
        if (Friends is not { } session) return;
        session.Look();
        if (Filming || _afterMoment != null || _battle is { InScene: true, Now.Winner: >= 0 }) return; // what has happened meanwhile he sees after his film, or after the last scene
        if (session.Stage == Now.Refused)
        {
            Refusal why = session.Refusal;
            if (_loading || _atResult) return; // when the world stands, or when he has seen enough
            ShowHome();
            ShowTogether(why);
            return;
        }
        if (_loading) return;
        if (session.TakeArrival() is { } arrival) { BuildTogether(session, arrival); return; }
        if (session.Stage == Now.Table) { if (!session.IsAway || !_atResult) SitDownAgain(session); return; } // somebody is at the table already. Who reads his result comes when he likes
        FollowWatching(session);
        while (session.NextNews() is { } news) if (_battle != null && Hud != null) Hud.Part<FriendsPanel>().Add(news);
    }

    private async void BuildTogether(Session session, Arrival arrival)
    {
        _loading = _staysTogether = true;
        Battle? before = _battle;
        if (session.War is { } war && arrival.Setup.War != 0) Wars.Keep(war, true);
        try
        {
            if (arrival.Repairs && before != null) WriteReport(session, arrival, before.Kept);
            Sides.Persons = session.Persons.ToDictionary(p => p.Player, p => p.Name);
            var names = Sides.Persons;
            await Build(arrival.Setup, () => arrival.State == null ? Fresh(arrival.Setup) : MatchState.Load(arrival.State), together: session, player: arrival.Player < 0 ? FirstEyes(session) : arrival.Player, chronicle: arrival.State == null ? null : arrival.Chronicle, persons: names, past: arrival.Past);
            if (!IsInstanceValid(this) || !IsInsideTree() || Friends != session) return;
            if (arrival.Player >= 0) _battle?.LeadsOn();
            if (before != null && arrival.Repairs && _battle != null) _battle.LookAs(before);
            session.Loaded();
        }
        catch (Exception problem)
        {
            GD.PushError($"The match together cannot be shown: {problem}");
            _loading = false;
            if (IsInstanceValid(this) && IsInsideTree()) { _staysTogether = false; ShowHome(); ShowTogether(Refusal.NoAnswer); }
        }
        finally { _staysTogether = false; }
    }

    /// <summary>For pictures and tests: computers lead the armies of the persons, on every machine alike.</summary>
    internal static bool Robots { get; set; }

    private static MatchState Fresh(MatchSetup setup)
    {
        MatchState state = MatchState.Begin(new Match(setup));
        for (int p = 0; Robots && p < setup.Players.Length; p++) state.Match.StandIn((byte)p, BotLevel.Hard);
        return state;
    }

    /// <summary>The network was away for long and the friends have played on without him: he saves what he played alone and goes back to them.</summary>
    internal async void GoBack()
    {
        if (_loading || Friends is not { Reunion: { } there } alone || _battle is not { } battle) return;
        _loading = true;
        bool goes = await SaveBeforeTheEnd();
        _loading = false;
        if (!IsInstanceValid(this) || !IsInsideTree() || Friends != alone) return;
        if (!goes) { if (_battle == battle) battle.Paused = false; return; }
        var page = new TogetherScreen();
        ShowTogether(page);
        page.GoTo(() => alone.GoTo(there, Version));
    }

    private void SitDownAgain(Session session)
    {
        Replays.Keep(_battle);
        _staysTogether = true;
        EndBattle();
        _staysTogether = _atResult = false;
        session.SitsDown();
        Friends = null; // it belongs to the table again
        ShowTable(session);
    }

    // It counts in no record and wins no medal: only the replay and the film stay.
    private void ShowResultTogether(Battle battle, string facts)
    {
        _atResult = true;
        // Everybody counts the round for himself, before the host can go on.
        if (battle.Together!.FinishRound(battle.Match, battle.Now.Winner == battle.Side)) Wars.Keep(battle.Together.War!);
        battle.Together.IsOver();
        if (battle.Mission is { } mission && !battle.Together.Watches)
        {
            Campaign.Keep(battle);
            TogetherScreen.GoOn(battle.Now.Winner == battle.Side ? mission.Next ?? mission : mission, battle.Match.MissionLevel, Battle.Player != 0);
        }
        Later(() => CountTonight(battle)); // it needs the film that begins
        PlayEnd(battle, ShowIt);

        void ShowIt()
        {
            var result = new ResultScreen(battle, [], []) { Still = _still, Story = _story, Told = StoryTold, Saga = SagaNow, Awaited = () => WhoWaits(Friends) };
            result.Replayed += moment => WatchMoment(moment, ShowIt);
            if (_matchFilm != null) result.Film += () => FilmMatch(ShowIt);
            if (_matchFilm != null) result.Opened += seconds => ShowStory(ShowIt, seconds);
            result.Again += ToTheTable;
            result.Onward += ToTheTable; // back to the map of the war
            result.Home += () => { Evening? evening = Friends?.Evening; if (evening is { IsEmpty: false }) ShowGoodbye(evening); else ShowHome(); };
            result.Notes += () =>
            {
                var notes = new NotesScreen(facts, _matches);
                notes.Closed += ShowIt;
                Show(notes, ShowIt);
            };
            Show(result);
        }
    }

    // All others may have gone home while he read.
    private void ToTheTable() { if (Friends is { Stage: Now.Refused }) _atResult = false; else Friends?.Again(); }

    /// <summary>Who is at the table already while I am still at the result, or nothing.</summary>
    private static string WhoWaits(Session? session) => session is { IsAway: true, Table: { } table } && table.Chairs.Where(c => c is { Kind: ChairKind.Person, Away: false }).Select(c => c.Name).ToArray() is { Length: > 0 } names
        ? T($"Waiting: {Menu.Facts(names)}") : "";

    /// <summary>For us: what was not the same on two computers. No names and no addresses.</summary>
    private static void WriteReport(Session session, Arrival arrival, (int Tick, byte[] State)? own)
    {
        string way = "unknown"; // no text
        try
        {
            if (own is { } mine && mine.Tick == arrival.Tick) way = MatchState.Difference(MatchState.Load(mine.State).Match, MatchState.Load(arrival.State!).Match) ?? "nothing";
        }
        catch (BrokenSaveException problem) { way = problem.Message; }
        using var file = Godot.FileAccess.Open("user://together-report.txt", Godot.FileAccess.ModeFlags.Write);
        if (file == null) return;
        MatchSetup setup = arrival.Setup;
        file.StoreLine($"version {Version}, rules {Pack.Rules:x16}, {OS.GetName()} {System.Runtime.InteropServices.RuntimeInformation.ProcessArchitecture}"); // no text
        file.StoreLine($"map {setup.Map}, seed {setup.Seed}, players {string.Join(" ", setup.Players.Select(p => $"{p.Side}:{p.Country}:{p.Computer?.ToString() ?? "person"}"))}"); // no text
        file.StoreLine($"tick {arrival.Tick}, player {arrival.Player}, not the same (mine and that of the host): {way}"); // no text
        GD.PushWarning($"Two computers did not agree at tick {arrival.Tick}: {way}");
    }
}
