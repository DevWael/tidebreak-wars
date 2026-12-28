using System.Net;
using Godot;
using TidebreakWars.Rules;
using TidebreakWars.Together;
using Now = TidebreakWars.Together.Stage;

namespace TidebreakWars.Game;

/// <summary>
/// Development only: several programs of the game spend an evening together without a hand on the mouse. The matches are real ones, short races
/// for vents that computers play for the persons, and each program saves pictures. tools/evening.sh
///   --evening-show=host:PORT --people=2 --rounds=2 --shots=FOLDER [--name=Nour] [--country=egypt] [--points=20]
///   --evening-show=join:127.0.0.1:PORT [...]
/// </summary>
public sealed partial class EveningShow(Main main, string how) : Node
{
    private TogetherScreen? Page => main.FindChildren("*", "", true, false).OfType<TogetherScreen>().LastOrDefault(p => !p.IsQueuedForDeletion()); // no text
    private static string? Option(string name) => OS.GetCmdlineUserArgs().FirstOrDefault(a => a.StartsWith($"--{name}="))?[(name.Length + 3)..];
    private static int Number(string name, int usual) => int.Parse(Option(name) ?? $"{usual}"); // no text
    private bool IsHost => how.StartsWith("host");
    private string Who => Option("name") ?? (IsHost ? "Nour" : "Sami"); // no text
    private ulong _told;

    public override async void _Ready()
    {
        try { await Play(); GD.Print($"EVENING SHOW END {Who}"); Beside.Quit(GetTree()); }
        catch (Exception problem) { GD.PrintErr($"EVENING SHOW FAIL {Who}: {problem}"); Beside.Quit(GetTree(), 1); }
    }

    private async Task Play()
    {
        RenderingServer.RenderLoopEnabled = false; // without a graphics card drawing takes nearly all the time: only the frames of a picture are drawn
        MatchChoice.Load();
        MatchChoice.SetCountry(Option("country") ?? "egypt"); // no text
        MatchChoice.SetBases(false);
        Main.Robots = true;
        Passport me = Passport.New(Who, MatchChoice.Country);
        string[] parts = how.Split(':');
        int people = Number("people", 2);
        Session session;
        if (IsHost)
        {
            Table table = TogetherScreen.FirstTable();
            table = table with { Frame = table.Frame with { PointsToWin = Number("points", 20) } };
            for (int n = 1; n < people; n++) table.Chairs[n] = new Chair(ChairKind.Open, n % 2);
            session = Session.Host(new UdpCarrier(int.Parse(parts[1])), me, table, new Together.Settings(Hiccup: 60_000, Patience: 600_000, Gone: 600_000), version: Main.Version);
            session.Count(Evenings.Now, null);
        }
        else session = Session.Join(new UdpCarrier(), new IPEndPoint(IPAddress.Parse(parts[1]), int.Parse(parts[2])), me, new Together.Settings(HostGone: 600_000), version: Main.Version);
        main.ShowForPictures(session);
        await Until(() => session.Stage == Now.Table && session.Table!.Chairs.Count(c => c.Kind == ChairKind.Person) == people && Page != null, "all are at the table"); // no text
        if (!IsHost) { await Wait(1); Press("Go"); } // no text
        for (int round = 1; round <= Number("rounds", 2); round++)
        {
            await Wait(2);
            await Shoot($"table{round}"); // no text
            if (IsHost)
            {
                await Until(() => session.Table!.Missing == null, "all are ready"); // no text
                Press(round == 1 ? "Go" : round == 2 ? "NextSides" : people > 2 && round % 2 == 1 ? "NextTeams" : "NextCoast"); // no text
            }
            await Until(() => main.BattleTogether is { Now.Tick: > 0 }, "the match runs"); // no text
            Battle battle = main.BattleTogether!;
            if (IsHost) session.SetPace(1600, false);
            await Until(() => battle.Now.Winner >= 0, "the match ends"); // no text
            await Until(() => main.FindChildren("*", "", true, false).OfType<ResultScreen>().Any(), "the result is there"); // no text
            await Wait(3);
            await Shoot($"result{round}"); // no text
            if (!IsHost) { await Until(() => session.Evening?.Games.LastOrDefault()?.Peak != null || !main.HasScreen, "the moment is known"); Again(); } // no text
            await Until(() => Page != null && session.Stage == Now.Table, "all are at the table again"); // no text
            await Wait(2.5);
        }
        await Shoot("last"); // no text
        GD.Print($"EVENING SHOW {Who} has {string.Join(" ", session.Evening!.Friends.Select(f => $"{f.Name}:{session.Evening.CupsOf(f.Key)}"))} in {session.Evening.Games.Length}");
        await Wait(3);
    }

    private void Again() => main.FindChildren("*", "", true, false).OfType<ResultScreen>().LastOrDefault()?.PressAgain(); // no text
    private void Press(string name) => main.FindChildren(name, "", true, false).OfType<Button>().Last(b => b.IsVisibleInTree() && !b.IsQueuedForDeletion()).EmitSignal(BaseButton.SignalName.Pressed); // no text
    private async Task Next() { OS.DelayMsec(4); await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame); }
    private async Task Wait(double seconds) { for (ulong until = Time.GetTicksMsec() + (ulong)(seconds * 1000); Time.GetTicksMsec() < until;) await Next(); }

    private async Task Until(Func<bool> done, string what)
    {
        for (ulong last = Time.GetTicksMsec() + 240_000; !done(); await Next())
        {
            if (Time.GetTicksMsec() > last) throw new TimeoutException(what);
            if (Time.GetTicksMsec() - _told > 8000) { _told = Time.GetTicksMsec(); GD.Print($"EVENING SHOW {Who} waits until {what}, {_told / 1000} s, tick {main.BattleTogether?.Now.Tick}"); }
        }
    }

    private async Task Shoot(string name)
    {
        RenderingServer.RenderLoopEnabled = true;
        for (int n = 0; n < 3; n++) await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw);
        if (Option("shots") is { } folder) GetViewport().GetTexture().GetImage().SavePng($"{folder}/{Who.ToLowerInvariant()}-{name}.png"); // no text
        RenderingServer.RenderLoopEnabled = false;
        GD.Print($"EVENING SHOW {Who} {name} at {Time.GetTicksMsec() / 1000} s");
    }
}
