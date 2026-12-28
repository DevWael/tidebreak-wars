using Godot;
using TidebreakWars.Rules;
using TidebreakWars.Saves;

namespace TidebreakWars.Game;

/// <summary>
/// Development only: a strip of pictures of one great weapon or of a falling bridge, played without a break, so that smoke
/// and pieces are where they belong. --film=FOLDER --weapon=ID or --bridge=N or --blast=SIZE or --houses=N (those nearest to the target), --ages=SECONDS,... after the first hit,
/// --replay instead of a weapon: a lost match, its replay at its last great moment, and what jumps and the eyes of one team make of the ruins.
/// --target=X,Z and --look=X,Z,ZOOM[,TURN] in m, --map=NAME, --tick=N when it begins, --lead=X,Z where a steered one goes. Use it with --fixed-fps 15.
/// </summary>
public partial class Film(Main main, string folder) : Node
{
    private static string? Option(string name) => OS.GetCmdlineUserArgs().FirstOrDefault(a => a.StartsWith($"--{name}="))?[(name.Length + 3)..];

    public override async void _Ready()
    {
        try { await Run(); }
        catch (Exception problem) { GD.PrintErr(problem); }
        Beside.Quit(GetTree());
    }

    private async Task Jumps()
    {
        SampleReplays.Empty();
        SampleSaves.Use(0);
        GetViewport().Disable3D = true;
        Battle played = main.StartMatch(MatchSetup.Bases(9, null, BotLevel.Hard).With("france", "russia"));
        await Until(() => !main.HasScreen);
        played.Paused = true;
        (int Tick, int X, int Y)? lost = null;
        World world = played.Match.World;
        while (world.Tick < 25 * Chronicle.Minute && played.Match.Winner < 0)
        {
            int[] stand = [.. Enumerable.Range(0, world.Count).Where(i => world.Alive[i] && world.TypeOf(i).IsBuilding)];
            played.SkipTo(world.Tick + 4);
            if (lost == null && stand.FirstOrDefault(i => !world.Alive[i], -1) is >= 0 and var gone) lost = (world.Tick, world.X[gone], world.Y[gone]);
        }
        GD.Print($"lost {lost}, winner {played.Match.Winner}"); // no text
        main.ShowHome();
        await Replays.Written;
        main.WatchForPictures(Replays.Shelf.List()[0].File);
        await Until(() => main.Hud is { } hud && IsInstanceValid(hud) && hud.Battle.Replay != null && !hud.Battle.Paused && !main.HasScreen);
        Showing show = main.Hud!.Battle.Replay!;
        await Until(() => show.Timeline.Reached >= show.Ticks);
        Highlight[] all = [.. show.Tape.Chronicle.Highlights];
        GD.Print(string.Join(' ', all.Select(h => $"{h.Kind}@{h.Tick / 20}"))); // no text
        // The place and the moment at which a building of the loser is lost, or the best that there is.
        Highlight best = all.Where(h => h.Tick < show.Ticks - 900).DefaultIfEmpty(all[0]).Last();
        if (lost is var (tick, x, y)) best = best with { Tick = tick, X = x, Y = y };
        int picture = 0;
        await Jump(best.Tick - 60);
        await Play(best.Tick + 60);
        await Take();
        await Play(best.Tick + 240);
        await Take();
        await Jump(best.Tick - 60);
        await Take();
        await Jump(Math.Min(best.Tick + 600, show.Ticks - 200));
        await Take();
        await Play(int.MaxValue);
        double end = main.Hud!.Battle.MatchClock;
        await Until(() => main.Hud.Battle.MatchClock > end + 1.2);
        await Take();
        await Until(() => main.Hud.Battle.MatchClock > end + 7);
        await Take();
        main.Hud.Battle.SeeAs(0);
        await Take();

        async Task Until(Func<bool> ready) { for (int n = 0; n < 6000 && !ready(); n++) await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame); }
        async Task Play(int tick) => await Until(() => main.Hud!.Battle.Match.World.Tick >= tick || main.Hud.Battle.AtEnd);
        async Task Jump(int tick)
        {
            show.JumpTo(tick);
            await Until(() => show.Target < 0);
            main.Hud!.Battle.LookFrom(new Vector2(best.X, best.Y) / 1000, 150, 0);
        }
        async Task Take()
        {
            GetViewport().Disable3D = false;
            for (int n = 0; n < 3; n++) await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
            GetViewport().GetTexture().GetImage().SavePng($"{folder}/{picture++:00}.png");
            GetViewport().Disable3D = true;
        }
    }

    private async Task Run()
    {
        if (OS.GetCmdlineUserArgs().Contains("--replay")) { await Jumps(); return; }
        Power? power = Option("weapon") is { } id ? Power.All.First(p => p.Id == id) : null;
        string country = power?.Country is { Length: > 0 } of ? of : "egypt";
        MatchSetup setup = MatchSetup.Bases(2, red: null);
        if (Main.WantedMap is { } wanted) setup = setup with { Map = wanted };
        Battle battle = main.StartMatch(setup.With(country, country == "germany" ? "egypt" : "germany"), open: true);
        battle.HideHud();
        World world = battle.Match.World;
        Map map = world.Map;
        int Type(string name) => world.Types.Find(name);
        int home = map.Home(1, Mover.Land);
        foreach ((byte player, string name) in new (byte, string)[] { (1, "war-hangar"), (1, "fusion-plant"), (1, "radar-uplink"), (1, "fusion-plant"), (0, "fusion-plant"), (0, "fusion-plant"), (0, power?.Id ?? "war-hangar") })
            for (int ring = 10, placed = -1; ring < 60 && placed < 0; ring++)
                for (int turn = 0; turn < 24 && placed < 0; turn++)
                {
                    int cell = map.Home(player, Mover.Land) + (int)(ring * Mathf.Cos(turn * Mathf.Tau / 24)) + (int)(ring * Mathf.Sin(turn * Mathf.Tau / 24)) * map.Width;
                    if (world.CanPlace(Type(name), cell)) placed = world.Add(Type(name), player, cell);
                }
        int start = Option("tick")?.ToInt() ?? (power?.Works == Works.Wave ? Tide.Cycle + Tide.FloodAt + 200 : Power.FirstCharge + 100);
        battle.SkipTo(start);
        int to = home, bridge = Option("bridge")?.ToInt() ?? -1;
        if (bridge >= 0) to = map.CellAt((map.Bridges[bridge].Plan.From[0] + map.Bridges[bridge].Plan.To[0]) / 2, (map.Bridges[bridge].Plan.From[1] + map.Bridges[bridge].Plan.To[1]) / 2);
        if (Option("target")?.Split(',') is { Length: 2 } target) to = map.CellAt((int)(target[0].ToFloat() * 1000), (int)(target[1].ToFloat() * 1000));
        var place = new Vector3(map.CentreX(to) / 1000f, 0, map.CentreY(to) / 1000f);
        string[] look = Option("look")?.Split(',') ?? [];
        float zoom = look.Length > 2 ? look[2].ToFloat() : 205, yaw = look.Length > 3 ? look[3].ToFloat() : 0;
        Vector2 middle = look.Length > 1 ? new Vector2(look[0].ToFloat(), look[1].ToFloat()) : new Vector2(place.X, place.Z);
        float warning = power == null ? 2 : power.Warning / (float)Tide.TicksPerSecond;
        if (power != null)
        {
            int side = map.CellAt(map.CentreX(to) - 60_000, map.CentreY(to) + 25_000);
            battle.Match.Give(new Command(0, OrderKind.Strike, power.Aim == Aim.Way ? side : to, -1, power.Aim == Aim.Places ? [to, to - 24, side] : [], CellEnd: power.Aim == Aim.Way ? to : side, Type: Type(power.Id)));
        }
        GetViewport().Disable3D = true;
        battle.LookFrom(middle, zoom, yaw);
        House[] houses = [.. map.Houses.Where(h => !h.IsWall).OrderBy(h => new Vector2(h.X / 1000f - place.X, h.Y / 1000f - place.Z).Length()).Take(Option("houses")?.ToInt() ?? 0)];
        foreach (House house in houses) battle.PrepareHouse(house.Index);
        bool done = power != null;
        int picture = 0;
        foreach (float age in (Option("ages") ?? "0.3,0.8,1.5,3,6,12").Split(',').Select(a => a.ToFloat()))
        {
            float until = start + (warning + age) * Tide.TicksPerSecond;
            if (until - world.Tick > 160 && picture == 0 && age < 0) battle.SkipTo((int)until - 120);
            while (world.Tick < until && battle.Match.Winner < 0)
            {
                await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
                if (power?.Aim == Aim.Steered && world.Tick > start + (warning + 1) * Tide.TicksPerSecond && Option("lead")?.Split(',') is { Length: 2 } lead) battle.Match.Give(new Command(0, OrderKind.Steer, map.CellAt((int)(lead[0].ToFloat() * 1000), (int)(lead[1].ToFloat() * 1000)), -1, []));
                if (done || world.Tick < start + warning * Tide.TicksPerSecond) continue;
                done = true;
                if (bridge >= 0) world.HurtBridge(bridge, long.MaxValue / 4);
                foreach (House house in houses) world.HurtHouse(house.Index, int.MaxValue);
                if (Option("blast")?.ToFloat() is { } size)
                {
                    Vector3 at = place with { Y = Snapshot.GroundAt(map, (int)(place.X * 1000), (int)(place.Z * 1000)) };
                    Shock.Send(at, size);
                    foreach (Terrain terrain in battle.GetChildren().OfType<Terrain>()) terrain.Scenery?.Fell(at, 90 * size, true);
                }
            }
            GetViewport().Disable3D = false;
            for (int n = 0; n < 2; n++) await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
            GetViewport().GetTexture().GetImage().SavePng($"{folder}/{picture++:00}.png");
            GetViewport().Disable3D = true;
        }
    }
}
