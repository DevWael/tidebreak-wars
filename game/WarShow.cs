using System.Net;
using Godot;
using TidebreakWars.Conquest;
using TidebreakWars.Rules;
using TidebreakWars.Together;
using Now = TidebreakWars.Together.Stage;

namespace TidebreakWars.Game;

/// <summary>
/// Development only: several programs of the game play a war for the coast together without a hand on the mouse, and each saves
/// pictures: the map with the flags, the panel, a match, the news, the map of the next round. tools/war-together.sh
///   --war-show=host:PORT --people=2 --rounds=2 --shots=FOLDER [--name=Lina] [--country=egypt] [--after=5] [--ticks=300]
///   --war-show=join:127.0.0.1:PORT [...]
/// </summary>
public sealed partial class WarShow(Main main, string how) : Node
{
    private TogetherScreen? Page => main.FindChildren("*", "", true, false).OfType<TogetherScreen>().LastOrDefault(p => !p.IsQueuedForDeletion()); // no text
    private static string? Option(string name) => OS.GetCmdlineUserArgs().FirstOrDefault(a => a.StartsWith($"--{name}="))?[(name.Length + 3)..];
    private static int Number(string name, int usual) => int.Parse(Option(name) ?? $"{usual}"); // no text
    private bool IsHost => how.StartsWith("host");
    private string Who => Option("name") ?? (IsHost ? "Nour" : "Sami"); // no text

    public override async void _Ready()
    {
        try { await Play(); GD.Print($"WAR SHOW END {Who}"); Beside.Quit(GetTree()); }
        catch (Exception problem) { GD.PrintErr($"WAR SHOW FAIL {Who}: {problem}"); Beside.Quit(GetTree(), 1); }
    }

    private async Task Play()
    {
        RenderingServer.RenderLoopEnabled = false; // without a graphics card drawing takes nearly all the time: only the frames of a picture are drawn
        GD.Print($"WAR SHOW {Who} begins at {Time.GetTicksMsec() / 1000} s");
        MatchChoice.Load();
        MatchChoice.SetCountry(Option("country") ?? "egypt"); // no text
        Main.Robots = true;
        var me = new Passport(Who, Who switch { "Nour" => 1UL, "Sami" => 2, "Lena" => 3, _ => 4 }, MatchChoice.Country); // no text, those of CoastSample
        string[] parts = how.Split(':');
        Session session;
        if (IsHost)
        {
            var war = Alliance.Begin(7, MatchChoice.Country, BotLevel.Medium);
            for (int n = 0; n < Number("after", 0) && !war.War.Over; n++) CoastSample.Round(war, n, Number("people", 2));
            session = Session.Host(new UdpCarrier(int.Parse(parts[1])), me, TogetherScreen.WarTable(war), new Together.Settings(Hiccup: 60_000, Patience: 600_000, Gone: 600_000), version: Main.Version);
        }
        else session = Session.Join(new UdpCarrier(), new IPEndPoint(IPAddress.Parse(parts[1]), int.Parse(parts[2])), me, new Together.Settings(HostGone: 600_000), version: Main.Version);
        TogetherScreen.Ready(session);
        main.ShowForPictures(session);
        await Until(() => session.Stage == Now.Table && session.Table!.Chairs.Count(c => c.Kind == ChairKind.Person) == Number("people", 2) && Page?.OnCoast != null, "all are at the table"); // no text
        if (session.War!.War.Over)
        {
            CoastScreen end = Page!.OnCoast!;
            end.Hurry();                                        // the news of the last round
            await Until(() => end.Recalls > 3, "the war is played once more"); // no text
            await Shoot("replay"); // no text
            await Until(() => !end.Plays, "the end"); // no text
            await Wait(12);                                     // the map moves aside and morning comes
            await Shoot("end"); // no text
            await Wait(3);
            return;
        }
        if (IsHost && Number("after", 0) == 0) { await Wait(1.5); await Shoot("start"); Press("Begin"); } // no text
        for (int round = 1; round <= Number("rounds", 1); round++)
        {
            await Until(() => Page?.OnCoast is { Plays: false }, "the news are over"); // no text
            CoastScreen coast = Page!.OnCoast!;
            War war = session.War!.War;
            int[] open = [.. Coast.Regions.Select(r => r.Number).Where(r => war.FightFor(r) != null)];
            await Wait(1.6);
            await Shoot($"map{round}"); // no text
            // At first everybody wants something else.
            coast.Choose(open[(session.Chair + round) % open.Length]);
            await Wait(2.5);
            await Shoot($"apart{round}"); // no text
            int best = CoastSample.Best(war);
            coast.Choose(best);
            await Until(() => session.Marks.Count == Number("people", 2) && session.Marks.All(m => m.Region == best), "all want the same"); // no text
            await Wait(1.5);
            await Shoot($"panel{round}"); // no text
            await Wait(2);
            if (IsHost) Press("Fight"); // no text
            await Until(() => main.BattleTogether is { Now.Tick: > 0 }, "the match runs"); // no text
            Battle battle = main.BattleTogether!;
            if (IsHost) session.SetPace(400, false);
            while (battle.Now.Tick < Number("ticks", 300)) await Next();
            await Shoot($"match{round}"); // no text
            if (IsHost) { session.FinishRound(battle.Match, round % 3 != 0); session.IsOver(); await Wait(1); session.Again(); }
            await Until(() => Page?.OnCoast != null && session.Stage == Now.Table, "all are at the map again"); // no text
            await Wait(2.4);
            await Shoot($"news{round}"); // no text
        }
        await Until(() => Page?.OnCoast is { Plays: false }, "the last news are over"); // no text
        await Wait(1.5);
        await Shoot("last"); // no text
        GD.Print($"WAR SHOW {Who} round {session.War!.War.Round} war {session.War.Print():x16} apart {session.WarsApart}");
        await Wait(3);
    }

    private void Press(string name) => main.FindChildren(name, "", true, false).OfType<Button>().Last(b => b.IsVisibleInTree() && !b.IsQueuedForDeletion()).EmitSignal(BaseButton.SignalName.Pressed); // no text
    private async Task Next() { OS.DelayMsec(4); await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame); }
    private async Task Wait(double seconds) { for (ulong until = Time.GetTicksMsec() + (ulong)(seconds * 1000); Time.GetTicksMsec() < until;) await Next(); }

    private async Task Until(Func<bool> done, string what)
    {
        for (ulong last = Time.GetTicksMsec() + 1_200_000; !done(); await Next())
        {
            if (Time.GetTicksMsec() > last) throw new TimeoutException(what);
            if (Time.GetTicksMsec() - _told > 8000) { _told = Time.GetTicksMsec(); GD.Print($"WAR SHOW {Who} waits until {what}, {_told / 1000} s, {Engine.GetProcessFrames()} frames, page {Page?.GetInstanceId()} coast {Page?.OnCoast?.GetInstanceId()}"); }
        }
    }

    private ulong _told;

    private async Task Shoot(string name)
    {
        RenderingServer.RenderLoopEnabled = true;
        for (int n = 0; n < 3; n++) await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw);
        if (Option("shots") is { } folder) GetViewport().GetTexture().GetImage().SavePng($"{folder}/{(IsHost ? "host" : Who.ToLowerInvariant())}-{name}.png"); // no text
        RenderingServer.RenderLoopEnabled = false;
        GD.Print($"WAR SHOW {Who} {name} at {Time.GetTicksMsec() / 1000} s");
    }
}
