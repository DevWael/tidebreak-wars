using System.Net;
using Godot;
using TidebreakWars.Rules;
using TidebreakWars.Together;
using Now = TidebreakWars.Together.Stage;

namespace TidebreakWars.Game;

/// <summary>
/// Development only: pictures of what friends do together, in one program. The friends are sessions without a screen, so it is much quicker than several windows.
///   --friends-show=signs --shots=FOLDER [--at=60]     the signs of three friends in a match against computers
///   --friends-show=race --shots=FOLDER                  a sharp battle for all: the table, the battle, the result, and the table after it
/// </summary>
public sealed partial class FriendsShow(Main main, string what) : Node
{
    private readonly List<Session> _friends = [];
    private readonly Dictionary<Session, int> _ticks = [];
    private Session _host = null!;
    private static string? Option(string name) => OS.GetCmdlineUserArgs().FirstOrDefault(a => a.StartsWith($"--{name}="))?[(name.Length + 3)..]; // no text

    public override async void _Ready()
    {
        try { await Play(); GD.Print("FRIENDS SHOW END"); Beside.Quit(GetTree()); }
        catch (Exception problem) { GD.PrintErr($"FRIENDS SHOW FAIL: {problem}"); Beside.Quit(GetTree(), 1); }
    }

    public override void _Process(double delta)
    {
        foreach (Session one in _friends)
        {
            one.Look();
            if (one.TakeArrival() is { } arrival) { _ticks[one] = arrival.Tick; one.Loaded(); }
            if (one.Stage == Now.Playing) while (one.Has(_ticks[one])) one.Took(_ticks[one]++);
        }
    }

    private async Task Play()
    {
        RenderingServer.RenderLoopEnabled = false; // without a graphics card drawing takes nearly all the time: only the frames of a picture are drawn
        MatchChoice.Load();
        MatchChoice.SetCountry("egypt"); // no text
        Identity.SetName("Nour"); // no text
        MatchChoice.SetBases(true);
        MatchChoice.SetMap("Storm Coast"); // no text
        Campaign.PretendStars();
        var patient = new Together.Settings(Hiccup: 60_000, Patience: 600_000, Gone: 600_000, HostGone: 600_000);
        Table table = TogetherScreen.FirstTable();
        bool signs = what == "signs"; // no text
        for (int n = 1; n < 3; n++) table.Chairs[n] = new Chair(ChairKind.Open, signs ? 0 : n);
        if (signs) for (int n = 3; n < 5; n++) table.Chairs[n] = new Chair(ChairKind.Computer, 1);
        _host = Session.Host(new UdpCarrier(onlyHere: true), Identity.Passport, table, patient, version: Main.Version); // no text
        _host.Count(Evenings.Now, null);
        main.ShowForPictures(_host);
        foreach ((string name, string country, int colour) in ((string, string, int)[])[("Sami", "germany", 2), ("Lena", "france", 6)]) // no text
        {
            Session one = Session.Join(new UdpCarrier(onlyHere: true), new IPEndPoint(IPAddress.Loopback, _host.Port), Passport.New(name, country), patient, version: Main.Version);
            one.Breathe();
            _friends.Add(one);
            await Until(() => one.Stage == Now.Table, "a friend sits"); // no text
            one.Wish(one.Table!.Chairs[one.Chair] with { Colour = colour, Ready = true });
        }
        await Until(() => _host.Table!.Missing == null, "all are ready"); // no text
        if (signs) await Signs(); else await RaceNow();
    }

    private async Task Signs()
    {
        Main.Robots = true;
        Press("Go"); // no text
        await Until(() => main.BattleTogether is { Now.Tick: > 0 }, "the match runs"); // no text
        Battle battle = main.BattleTogether!;
        int wanted = int.Parse(Option("at") ?? "60"); // no text
        await Until(() => battle.Now.Tick > wanted || battle.Now.Winner >= 0, "there is something to see"); // no text
        // The camera looks at the base of a friend.
        Snapshot now = battle.Now;
        Vector3 place = now.Place[Enumerable.Range(0, now.Count).First(i => now.Alive[i] && now.Player[i] == 1 && now.Kind[i] == Mover.Fixed)];
        battle.LookFrom(new Vector2(place.X, place.Z), 95, 0);
        await Wait(1.5);
        Show(_friends[0], SignKind.Help, place + new Vector3(-28, 0, -8));
        Show(_friends[1], SignKind.Attack, place + new Vector3(30, 0, -22));
        await Wait(0.5);
        battle.ShowSign(SignKind.Look, battle.OnLand(place.X + 6, place.Z + 20));
        await Wait(0.9);
        await Shoot("signs"); // no text
        await Wait(1.2);
        battle.ShowSign(SignKind.Thanks, null);
        await Wait(0.6);
        await Shoot("signs-thanks"); // no text
        // The wheel, as long as the key is held.
        Vector2 middle = GetViewport().GetVisibleRect().Size * new Vector2(0.42f, 0.55f);
        Point(middle);
        await Wait(0.3);
        Input.ParseInputEvent(new InputEventKey { PhysicalKeycode = Key.Quoteleft, Pressed = true });
        await Wait(0.4);
        Point(middle + new Vector2(-70, 10));
        await Wait(0.3);
        await Shoot("signs-wheel"); // no text
        Input.ParseInputEvent(new InputEventKey { PhysicalKeycode = Key.Quoteleft });

        void Point(Vector2 to) { to = GetViewport().GetScreenTransform() * to; Input.WarpMouse(to); Input.ParseInputEvent(new InputEventMouseMotion { Position = to, GlobalPosition = to }); }

        static void Show(Session one, SignKind kind, Vector3 at) => one.Show(kind, (int)(at.X * 1000), (int)(at.Z * 1000));
    }

    private async Task RaceNow()
    {
        await Wait(1);
        Press("Rules"); // no text
        await Wait(1);
        Press("RuleKindField"); // no text
        await Wait(1);
        Press("KindSharp"); // no text
        await Wait(1);
        Press("Done"); // no text
        await Until(() => _host.Table!.Race != null, "a sharp battle lies there"); // no text
        await Wait(1);
        Press("Coast"); // no text
        await Wait(1);
        Press("Sharp4"); // no text
        await Wait(1);
        foreach (Session one in _friends) one.Wish(one.Table!.Chairs[one.Chair] with { Ready = true });
        await Until(() => _host.Table!.Missing == null, "all are ready"); // no text
        await Wait(1);
        await Shoot("table"); // no text
        Press("Go"); // no text
        await Until(() => _friends.All(f => f.Races), "all race"); // no text
        foreach (Session one in _friends) one.BeInRace(RacerState.Plays);
        Battle? Here() => main.GetChildren().OfType<Battle>().LastOrDefault(b => !b.IsQueuedForDeletion());
        await Until(() => Here() is { Paused: false } && _host.Race is { Runs: true }, "the battle stands"); // no text
        Battle battle = Here()!;
        // The pilot of the tests plays it.
        var pilot = new SharpPilot(battle.Match, SharpWay.Trick);
        battle.Pilot = pilot.Think;
        await Until(() => battle.Frozen, "it waits for the first order"); // no text
        battle.Freeze();
        battle.SkipTo(int.Parse(Option("at") ?? "95") * Tide.TicksPerSecond); // no text
        // Between the own guns and the nearest enemy.
        Snapshot now = battle.Now;
        Vector3 Middle(int side) => Enumerable.Range(0, now.Count).Where(i => now.Alive[i] && battle.Match.World.Team[i] == side && now.Kind[i] == Mover.Land).Select(i => now.Place[i]).ToArray() is { Length: > 0 } all ? all.Aggregate(Vector3.Zero, (a, b) => a + b) / all.Length : battle.StartView;
        Vector3 between = Middle(0).Lerp(Middle(1), 0.35f);
        battle.LookFrom(new Vector2(between.X, between.Z), 85, 0);
        _friends[0].Try(3, 214);
        _friends[1].Try(1, 203);
        await Wait(2);
        await Shoot("battle"); // no text
        battle.SkipTo(int.MaxValue);
        await Until(() => main.FindChildren("*", "", true, false).OfType<ResultScreen>().Any(), "the result is there"); // no text
        await Wait(3);
        await Shoot("result"); // no text
        Press("Home"); // no text
        await Until(() => _host.Race is { Over: false } && !_host.Races, "he is back"); // no text
        await Wait(2);
        await Shoot("waits"); // no text
        foreach (Session one in _friends) one.BeInRace(RacerState.Sits);
        await Until(() => _host.Race is { Over: true }, "it is over"); // no text
        await Wait(3);
        await Shoot("over"); // no text
    }

    private void Press(string name) => main.FindChildren(name, "", true, false).OfType<Button>().Last(b => b.IsVisibleInTree() && !b.IsQueuedForDeletion()).EmitSignal(BaseButton.SignalName.Pressed); // no text
    private async Task Next() { OS.DelayMsec(4); await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame); }
    private async Task Wait(double seconds) { for (ulong until = Time.GetTicksMsec() + (ulong)(seconds * 1000); Time.GetTicksMsec() < until;) await Next(); }
    private async Task Until(Func<bool> done, string wanted)
    {
        for (ulong last = Time.GetTicksMsec() + 240_000; !done(); await Next()) if (Time.GetTicksMsec() > last) throw new TimeoutException($"{wanted}, tick {main.BattleTogether?.Now.Tick}"); // no text
    }

    private async Task Shoot(string name)
    {
        RenderingServer.RenderLoopEnabled = true;
        for (int n = 0; n < 3; n++) await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw);
        if (Option("shots") is { } folder) GetViewport().GetTexture().GetImage().SavePng($"{folder}/{name}.png"); // no text
        RenderingServer.RenderLoopEnabled = false;
        GD.Print($"FRIENDS SHOW {name} at {Time.GetTicksMsec() / 1000} s"); // no text
    }
}
