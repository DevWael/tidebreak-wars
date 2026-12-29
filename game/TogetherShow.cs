using System.Net;
using Godot;
using TidebreakWars.Rules;
using TidebreakWars.Together;
using Now = TidebreakWars.Together.Stage;

namespace TidebreakWars.Game;

/// <summary>
/// Development only: two or more programs of the game play a match together without a hand on the mouse.
///   --together=host:PORT --teams=2v2 --people=2 [--map=...] [--shots=FOLDER --at=TICK,TICK,...] [--pace=400] [--name=Lina] [--robots]
///   --waves=Medium instead of --teams: survival together. --plan: everybody takes the sides that come for him, and the guest is ready
///   --mission=nine4two --level=Hard instead of --teams: a mission for two
///   --follow: each picture shows the goal of this person, and at the end comes the page of the result
///   --looks=990/820/110,...: where each picture is taken, x and y in m, and how far it sees
///   --isle=Medium [--defenders=2]: the walking island. --draw: everybody draws a plan now and then. --wreck: each picture shows the last ship that sank
///   --same: the person of this computer and no new one, so whoever starts again comes back
///   --together=join:127.0.0.1:PORT [...]
/// The persons are the first players of the two sides in turn. With --robots computers lead their armies on every machine, so that something happens.
/// </summary>
public sealed partial class TogetherShow(Main main, string how) : Node
{
    private Session _session = null!;
    private int[] _ticks = [];
    private bool _wished, _paced, _stands;
    private int _done;
    private double _told;

    private static string? Option(string name) => OS.GetCmdlineUserArgs().FirstOrDefault(a => a.StartsWith($"--{name}="))?[(name.Length + 3)..];

    public override void _Ready()
    {
        MatchChoice.Load();
        Main.Robots = OS.GetCmdlineUserArgs().Contains("--robots");
        _ticks = [.. (Option("at") ?? "200").Split(',').Select(int.Parse)];
        string[] parts = how.Split(':');
        // A picture takes long to draw. Whoever is cut off comes back as a person, and then nobody leads his army.
        Together.Settings? patient = Main.Robots ? new Together.Settings(Hiccup: 600_000, Patience: 600_000, HostGone: 900_000) : null;
        Passport me = OS.GetCmdlineUserArgs().Contains("--same") ? Identity.Passport : Passport.New(Option("name") ?? (parts[0] == "host" ? "Host" : "Guest")); // no text
        if (parts[0] == "host")
        {
            if (Option("mission") is { } mission)
            {
                _session = Session.Host(new UdpCarrier(int.Parse(parts[1])), me, new StorySide(mission, Enum.Parse<BotLevel>(Option("level") ?? "Medium", true)).Table(), settings: patient, version: Main.Version); // no text
                Watch();
                return;
            }
            MatchSetup setup = Main.WantedTeams(7, true) ?? MatchChoice.Setup(7, together: true);
            // The walking island: --isle=Medium [--defenders=2]
            if (Option("isle") != null) setup = setup with { Survival = false, Isle = true, Map = NewCoast.SkerryBay.Title, Sea = SeaSpeed.Normal, MapKnown = true };
            int people = int.Parse(Option("people") ?? "2");
            // The persons sit on different sides as long as there are any.
            int[] order = [.. setup.Players.Select((p, n) => (p.Side, n)).GroupBy(p => p.Side).SelectMany(s => s.Select((p, at) => (at, p.Side, p.n))).OrderBy(p => p.at).ThenBy(p => p.Side).Select(p => p.n)];
            Chair[] chairs = [.. order.Select((n, at) => new Chair(at < people ? ChairKind.Open : ChairKind.Computer, setup.Players[n].Side, setup.Players[n].Country!, setup.Players[n].Colour ?? -1, Level: setup.Players[n].Computer ?? BotLevel.Hard))];
            if ((Option("isle") ?? Option("waves")) != null) chairs = [.. chairs.Take(int.Parse(Option("defenders") ?? "2")).Select(c => c with { Team = 0 })];
            WaveSide? wavesOf = (Option("isle") ?? Option("waves")) is { } wanted ? new WaveSide(Enum.Parse<BotLevel>(wanted, true)) : null;
            int room = wavesOf != null ? Table.MostDefenders : MapFile.PlacesOf(setup.Map) is var starts && starts == 2 ? 4 : starts;
            chairs = [.. chairs, .. Enumerable.Range(chairs.Length, room - chairs.Length).Select(n => new Chair(ChairKind.Closed, n))];
            _session = Session.Host(new UdpCarrier(int.Parse(parts[1])), me, new Table(setup with { Players = [], Survival = wavesOf != null && !setup.Isle }, chairs, wavesOf), settings: patient, version: Main.Version);
        }
        else _session = Session.Join(new UdpCarrier(), new IPEndPoint(IPAddress.Parse(parts[1]), int.Parse(parts[2])), me, settings: patient, version: Main.Version);
        Watch();
    }

    private void Watch()
    {
        _session.Lands = CoastWork.PrintOf;
        main.RunForPictures(_session);
        SetProcess(true);
    }

    /// <summary>The place where most units of the first two persons stand near each other, or nothing when fewer than so many of each do.</summary>
    private static Vector2? Fight(Battle battle, int most)
    {
        World world = battle.Match.World;
        Snapshot now = battle.Now;
        Vector2? best = null;
        for (int i = 0; i < now.Count; i++)
        {
            if (!now.Alive[i] || now.Player[i] != 0) continue;
            var sums = new int[2];
            for (int n = 0; n < now.Count; n++) if (now.Alive[n] && now.Player[n] < 2 && now.Kind[n] != Mover.Fixed && now.Place[n].DistanceTo(now.Place[i]) < 55) sums[now.Player[n]]++;
            if (sums.Min() > most) (most, best) = (sums.Min(), new Vector2(now.Place[i].X, now.Place[i].Z));
        }
        return best;
    }

    private bool _ends;
    // The page of the result.
    private async Task ShowEnd()
    {
        if (_ends) return;
        _ends = true;
        RenderingServer.RenderLoopEnabled = true;
        await ToSignal(GetTree().CreateTimer(0.2f), SceneTreeTimer.SignalName.Timeout);
        for (int n = 0; n < 5; n++) await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw);
        if (Option("shots") is { } folder) GetViewport().GetTexture().GetImage().SavePng($"{folder}/{how.Split(':')[0]}-end.png"); // no text
        GD.Print($"TOGETHER END {how.Split(':')[0]} won by {main.BattleTogether?.Match.Winner}"); // no text
        Beside.Quit(GetTree());
    }

    private int _drawnAt;
    // An arrow from the own base to a vent, a ring at home, or a cross, each as the hand would draw it.
    private void Draw(Battle battle)
    {
        int round = battle.Now.Tick / 600;
        if (round <= _drawnAt || !battle.CanDraw) return;
        _drawnAt = round;
        Map map = battle.Match.World.Map;
        Vector2 At(int cell) => new Vector2(map.CentreX(cell), map.CentreY(cell)) / 1000;
        Vector2 home = At(map.Front(battle.Match.World.StartOf(Battle.Player))), vent = At(map.Vents[(round + Battle.Player) % map.Vents.Length].Cell);
        if (round % 3 == 0) battle.LayPlan(PlanKind.Hold, [.. Enumerable.Range(0, 10).Select(n => battle.CellUnder(home + Vector2.FromAngle(n * Mathf.Tau / 10) * 60))]);
        else if (round % 3 == 1) battle.LayPlan(PlanKind.Go, [battle.CellUnder(home), battle.CellUnder(home.Lerp(vent, 0.5f) + new Vector2(40, 0)), battle.CellUnder(vent)]);
        else battle.LayPlan(PlanKind.Avoid, [battle.CellUnder(vent + new Vector2(-40, -40)), battle.CellUnder(vent + new Vector2(40, 40)), battle.CellUnder(vent + new Vector2(40, -40)), battle.CellUnder(vent + new Vector2(-40, 40))]);
    }

    private int _planned;
    private void Plan(Battle battle)
    {
        if (battle.Now.Wave is not { Fights: false, Groups.Length: > 0 } wave || wave.Wave == _planned) return;
        _planned = wave.Wave;
        for (int g = 0; g < wave.Groups.Length; g++) if (wave.Groups[g].Against == Battle.Player) battle.TakeSide(g);
        if (!_session.IsHost) battle.CallWave();
    }

    public override async void _Process(double delta)
    {
        if (_session.Stage == Now.Refused) { GD.Print($"TOGETHER FAIL {_session.Refusal}"); Beside.Quit(GetTree(), 1); return; }
        if ((_told += delta) > 10) { _told = 0; GD.Print($"TOGETHER {how.Split(':')[0]} {Time.GetTicksMsec() / 1000} s: {_session.Stage}, tick {main.BattleTogether?.Now.Tick}, {Engine.GetFramesPerSecond()} frames a second"); }
        if (_session.Stage == Now.Knocking) _session.Look();
        if (_session.Stage == Now.Table)
        {
            if (_session.IsHost) { if (_session.Table!.Chairs.All(c => c.Kind != ChairKind.Open)) _session.Start(7); }
            else if (!_wished) { _session.Wish(_session.Table!.Chairs[_session.Chair] with { Ready = true }); _wished = true; }
            _session.Look();
        }
        if (main.BattleTogether is not { } battle || battle.Together == null) return;
        // Without a graphics card drawing takes nearly all the time, so only the frames before a picture are drawn. The waits here go by ticks of the match, never by frames.
        if (!_stands) { _stands = true; RenderingServer.RenderLoopEnabled = false; }
        if (RenderingServer.RenderLoopEnabled == false) OS.DelayMsec(8);
        if (_session.IsHost && !_paced && _session.Stage == Now.Playing) { _paced = true; _session.SetPace(int.Parse(Option("pace") ?? "100"), false); }
        if (OS.GetCmdlineUserArgs().Contains("--plan")) Plan(battle);
        if (OS.GetCmdlineUserArgs().Contains("--draw")) Draw(battle);
        bool follows = OS.GetCmdlineUserArgs().Contains("--follow");
        if (follows && battle.Match.Winner >= 0) { await ShowEnd(); return; }
        if (_done >= _ticks.Length || battle.Now.Tick < _ticks[_done]) return;
        // A mission: where the goal of this person is, or else where most of his units are.
        if (follows)
        {
            Vector3 place = GoalView.Of(battle.Match, Battle.Player)?.Place ?? battle.StartView;
            battle.LookFrom(new Vector2(place.X, place.Z), 125, 0);
        }
        if (Option("fight") is { } most)
        {
            // Both see the same fight between the two of them, each from his own side.
            if (battle.Match.Winner >= 0) { GD.Print("TOGETHER FAIL the match is over, and nowhere so many fought"); Beside.Quit(GetTree(), 1); return; }
            if (Fight(battle, int.Parse(most)) is not { } place) return;
            if (_session.IsHost) _session.SetPace(100, false);
            battle.LookFrom(place, Option("zoom")?.ToFloat() ?? 90, 0);
        }
        // What each picture shows: --looks=990/820/110,... with x and y in m, and how far it sees.
        if (Option("looks")?.Split(',') is { } looks && _done < looks.Length && looks[_done].Split('/') is { Length: 3 } look) battle.LookFrom(new Vector2(look[0].ToFloat(), look[1].ToFloat()), look[2].ToFloat(), 0);
        if (OS.GetCmdlineUserArgs().Contains("--wreck") && battle.SunkShips.LastOrDefault() is { } wreck) battle.LookFrom(new Vector2(wreck.X, wreck.Y) / 1000, 70, 0);
        int at = _ticks[_done++];
        if (Option("shots") is { } folder)
        {
            RenderingServer.RenderLoopEnabled = true;
            for (int n = 0; n < 5; n++) await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw);
            GetViewport().GetTexture().GetImage().SavePng($"{folder}/{how.Split(':')[0]}-{at}.png");
            RenderingServer.RenderLoopEnabled = false;
        }
        GD.Print($"TOGETHER {how.Split(':')[0]} tick {battle.Now.Tick} player {Battle.Player} delay {_session.Delay:F0} ms loaded, {_session.Persons.Count} persons, orders {battle.Match.Log.Count}, {battle.SunkShips.Count} wrecks, {battle.Course.Moments.Count} moments, plans {string.Join(" ", battle.Match.Plans.Select(p => $"{p.Player}:{p.Number}"))}, on the screen {string.Join(" ", battle.Sketches.Select(k => $"{k.Player}:{k.Number}"))}, isle {battle.Now.Isle?.State} {battle.Now.Isle?.Place}");
        if (_done < _ticks.Length || follows) return;
        await ToSignal(GetTree().CreateTimer(3), SceneTreeTimer.SignalName.Timeout);
        GD.Print($"TOGETHER END {string.Join(" | ", _session.Log.TakeLast(6))}");
        Beside.Quit(GetTree());
    }
}
