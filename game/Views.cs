using Godot;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

/// <summary>
/// Development only: saves chosen views of a match between two bots, without panels.
/// --views=FOLDER --at=TICK,X,Z,ZOOM,NAME[,TURN[,DARK]];... in order of time. DARK, with --day=Night: 0 is day, 0.5 the evening, 1 the night. --times prints how long each
/// frame took and how much was drawn. --bases plays a match with bases, --map="White Sea" or --map=practice-eight on another map, --countries=ID,ID between two countries. --teams=2v2v2 plays one of several teams, with --seed=NUMBER another match: see Main.WantedTeams. With --harbour the X can be "harbour" and the Z 0 or 1: the first or the second one. --warm=N first plays N frames of each view without the 3D picture, so that
/// wakes, smoke and fights are there to see. --war-on=0 breaks bridge 0, and puts soldiers into houses and tanks onto the other bridges. --meet puts units of both sides into the middle of each view. Graphics.ReadOptions has more options.
/// </summary>
public partial class Views(Main main, string folder, string wanted) : Node
{
    private Map Map => _battle.Map;
    private readonly string[][] _views = [.. wanted.Split(';').Select(v => v.Split(','))];
    private readonly bool _showTimes = OS.GetCmdlineUserArgs().Contains("--times");
    private Battle _battle = null!;
    private int _next = -1, _wait, _warm;

    private static MatchSetup Setup()
    {
        if (Main.WantedMission(BotLevel.Medium, BotLevel.Medium) is { } mission) return mission;
        if (Main.WantedTeams(OS.GetCmdlineUserArgs().FirstOrDefault(a => a.StartsWith("--seed=")) is { } seed ? ulong.Parse(seed[7..]) : 3, false) is { } teams) return teams;
        string[]? countries = OS.GetCmdlineUserArgs().FirstOrDefault(a => a.StartsWith("--countries="))?[12..].Split(',');
        MatchSetup match = OS.GetCmdlineUserArgs().Contains("--bases") ? MatchSetup.Bases(3, BotLevel.Medium, BotLevel.Medium) : MatchSetup.Duel(3, BotLevel.Medium, BotLevel.Medium);
        if (Main.WantedMap is { } map) match = match with { Map = map };
        if (MatchChoice.SeaOption is { } sea) match = match with { Sea = sea };
        if (OS.GetCmdlineUserArgs().Contains("--night")) match = match with { Hour = DayChoice.Night };
        if (OS.GetCmdlineUserArgs().Contains("--dusk")) match = match with { Hour = DayChoice.Dusk };
        return countries == null ? match : match.With(countries);
    }

    public override void _Process(double delta)
    {
        if (_showTimes) GD.Print($"{Time.GetTicksMsec()} ms, frame {Engine.GetProcessFrames()}, triangles {RenderingServer.GetRenderingInfo(RenderingServer.RenderingInfo.TotalPrimitivesInFrame)}, calls {RenderingServer.GetRenderingInfo(RenderingServer.RenderingInfo.TotalDrawCallsInFrame)}{(_battle?.Life is { } life ? $", life: {life.Crowd.Drawn} in {life.Crowd.Calls} calls with {life.Crowd.Triangles} triangles, {life.Cost:F2} ms{life.Told}" : "")}");
        if (_showTimes && _battle?.GetChildren().OfType<Terrain>().FirstOrDefault()?.Pages is { } pages) GD.Print($"pages of the ground: {(pages.Works ? "read" : "not used")}, {pages.Wanted} wanted, {pages.Missing} missing, {pages.Painted} painted so far, {GroundPages.Memory:F0} MB, {pages.Cost:F2} ms of the processor");
        if (_warm > 0 && --_warm == 0) GetViewport().Disable3D = false;
        if (_wait-- > 0) return;
        if (_next < 0)
        {
            _battle = main.StartMatch(Setup(), open: !OS.GetCmdlineUserArgs().Contains("--fog"));
            // --wake=PLACE,SECOND: the land wakes at one of its places, from 0 on, at this moment of the match. Use it with --teams=...
            if (OS.GetCmdlineUserArgs().FirstOrDefault(a => a.StartsWith("--wake=")) is { } wake) _battle.WakeLand(wake[7..].Split(',')[0].ToInt(), wake[7..].Split(',')[1].ToInt() * Tide.TicksPerSecond);
            if (_battle.Mission != null) _battle.Pilot = _battle.Mission.IsSharp ? new SharpPilot(_battle.Match, SharpWay.Trick).Think : new MissionPilot(_battle.Match).Think;
        }
        else
        {
            GetViewport().GetTexture().GetImage().SavePng($"{folder}/{_views[_next][4]}{(WeatherView.Wanted.Length > 1 ? $"-{WeatherView.Wanted[WeatherView.Shows].Kind}{WeatherView.Wanted[WeatherView.Shows].Seconds}" : "")}.png");
            if (WeatherView.Shows + 1 < WeatherView.Wanted.Length) { (WeatherView.Shows, _wait) = (WeatherView.Shows + 1, 2); return; }
            WeatherView.Shows = 0;
        }
        if (++_next == _views.Length)
        {
            // --serve: it stays. When FOLDER/again appears, the ground is painted anew with the shaders as they are then, and all views are taken again. All of them need the same moment.
            if (!OS.GetCmdlineUserArgs().Contains("--serve")) { Beside.Quit(GetTree()); return; }
            GD.Print("served");
            while (!System.IO.File.Exists($"{folder}/again")) System.Threading.Thread.Sleep(200);
            System.IO.File.Delete($"{folder}/again");
            GroundPages.Again();
            _next = 0;
        }
        string[] view = _views[_next];
        if (!OS.GetCmdlineUserArgs().Contains("--hud")) _battle.HideHud();
        _battle.SkipTo(int.Parse(view[0]));
        if (OS.GetCmdlineUserArgs().FirstOrDefault(a => a.StartsWith("--war-on=")) is { } wars && _next == 0) Occupy(int.Parse(wars[9..]));
        if (OS.GetCmdlineUserArgs().Contains("--meet")) Meet((int)(view[1].ToFloat() * 1000), (int)(view[2].ToFloat() * 1000));
        if (OS.GetCmdlineUserArgs().Contains("--drive")) Drive((int)(view[1].ToFloat() * 1000), (int)(view[2].ToFloat() * 1000));
        // --burn: a fire begins in the middle of each view, if corn or hay is there. Give it time with --warm=.
        if (OS.GetCmdlineUserArgs().Contains("--burn")) _battle.LightField(new Vector3(view[1].ToFloat(), 0, view[2].ToFloat()));
        Vector2 at = view[1] == "harbour" && _battle.Match.Harbour?.Places[view[2].ToInt()] is { } cell ? new Vector2(Map.CentreX(cell), Map.CentreY(cell)) / 1000 : new Vector2(view[1].ToFloat(), view[2].ToFloat()); // no text
        if (view.Length > 6) NightView.Held = view[6].ToFloat();
        _battle.LookFrom(at, view[3].ToFloat(), view.Length > 5 ? view[5].ToFloat() : 0);
        _warm = OS.GetCmdlineUserArgs().FirstOrDefault(a => a.StartsWith("--warm=")) is { } frames ? int.Parse(frames[7..]) : 0;
        if (_warm > 0) GetViewport().Disable3D = true;
        _wait = 3 + _warm;
    }

    // With --meet: men and tanks of both sides stand in the middle of each view, to judge how well they are seen there.
    private void Meet(int x, int y)
    {
        World world = _battle.Match.World;
        for (int n = 0; n < 36; n++)
        {
            byte player = (byte)(n % 12 / 6);
            int type = world.Types.Find(n / 12 == 1 ? "riflemen" : "halberd"), cell = Map.CellAt(x + (n % 12 - 6) * 9000 + (player * 2 - 1) * 4000, y + (n / 12 - 1) * 12000);
            if (world.CanPlace(type, cell)) world.Stances[world.Add(type, player, cell)] = Stance.HoldGround;
        }
    }

    // With --drive: tanks cross the middle of each view, and a barracks stands beside it, to see what becomes of the land under them. Give them time with --warm=.
    private void Drive(int x, int y)
    {
        World world = _battle.Match.World;
        for (int n = 0; n < 5; n++)
        {
            int type = world.Types.Find("halberd"), cell = Map.CellAt(x - 48000, y + (n - 2) * 9000);
            if (world.CanPlace(type, cell)) _battle.Match.Give(new Command(0, OrderKind.Move, Map.CellAt(x + 30000, y + (n - 2) * 9000), -1, [world.Add(type, 0, cell)]));
        }
        int house = world.Types.Find("barracks"), corner = Map.CellAt(x + 12000, y - 34000);
        if (world.CanPlace(house, corner)) world.Add(house, 0, corner); else GD.Print("no room for the barracks"); // no text
    }

    private void Occupy(int bridge)
    {
        World world = _battle.Match.World;
        Map map = world.Map;
        void Put(string type, byte player, int cell)
        {
            int unit = world.Add(world.Types.Find(type), player, cell);
            (world.X[unit], world.Y[unit], world.Stances[unit]) = (Map.CentreX(cell), Map.CentreY(cell), Stance.HoldGround);
        }
        int[] roofs = [.. Enumerable.Range(0, Map.Cells).Where(c => map.KindAt(c).Id == "house" && c % 9 == 0 && c / Map.Width % 5 == 0)];
        foreach (int cell in roofs) Put("riflemen", (byte)(cell % Map.Width * 2 > map.Wide ? 1 : 0), cell);
        for (int n = 0; n < map.Bridges.Length; n++)
            for (int t = 1; t < 5; t++) if (n != bridge) Put("halberd", 1, map.Bridges[n].Cells[map.Bridges[n].Cells.Length * t / 5]);
        BridgePlan plan = map.Bridges[bridge].Plan;
        world.HurtBridges((plan.From[0] + plan.To[0]) / 2, (plan.From[1] + plan.To[1]) / 2, 1, World.BridgeHealth * 100);
    }
}
