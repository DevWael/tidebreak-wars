using Godot;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

/// <summary>
/// Development only: the great moments of a match as one row (docs/great-moments.md, tools/great.sh). Each one happens in a match between two computers
/// that has gone on for some minutes, and is seen from the usual height. --great=FOLDER --moment=KIND[:ID] with KIND strike, giant, felled, main, airship, wild, sea or
/// victory, or walk, wade, fires or loses with a giant (GreatRow.Giants.cs), --ages=SECONDS,... around the blow, --minute=N when it begins, --map=NAME, --seed=N, --countries=ID,ID, --zoom=M, --aside=X,Z how far the view looks beside it, --aside=weapon at the building that fires, and the ages are counted from the order.
/// --hurt=25: a giant has only 25 % of its health before it falls. Use it with --fixed-fps 15. --preset=0 is Low. --teams=1v1v1v1v1v1v1v1 fills the field with other computers. --cost=1 says how long our own work for one picture took at most, --hear=1 (headless, without --fixed-fps) how loud it is.
/// </summary>
public sealed partial class GreatRow(Main main, string folder) : Node
{
    private static string? Option(string name) => OS.GetCmdlineUserArgs().FirstOrDefault(a => a.StartsWith($"--{name}="))?[(name.Length + 3)..];
    private Battle _battle = null!;
    private World World => _battle.Match.World;
    private Map Map => World.Map;

    public override async void _Ready()
    {
        try { await Run(); }
        catch (Exception problem) { GD.PrintErr(problem); }
        System.Environment.Exit(0); // it only takes pictures, so nothing has to be put away
    }

    private Vector2 _weapon; // where the building stands that fires

    private int Type(string name) => World.Types.Find(name);
    private Vector2 Of(int unit) => new(World.X[unit] / 1000f, World.Y[unit] / 1000f);
    private int CellAt(Vector2 at) => Map.CellAt((int)(at.X * 1000), (int)(at.Y * 1000));

    private int MainOf(int player) => Enumerable.Range(0, World.Count).Where(i => World.Alive[i] && World.Player[i] == player && World.TypeOf(i).IsBuilding).OrderBy(i => World.TypeOf(i).Role == Role.Command ? 0 : 1).First();

    /// <summary>A building or unit of a player as near to a place as it can stand.</summary>
    private int Put(string type, int player, Vector2 near, int from = 0)
    {
        int middle = CellAt(near);
        for (int ring = from; ring < 90; ring++)
            for (int turn = 0; turn < 24; turn++)
            {
                int cell = middle + (int)(ring * Mathf.Cos(turn * Mathf.Tau / 24)) + (int)(ring * Mathf.Sin(turn * Mathf.Tau / 24)) * Map.Width;
                if (cell > 0 && cell < Map.Cells && Map.Has(cell) && World.CanPlace(Type(type), cell)) return World.Add(Type(type), (byte)player, cell);
            }
        throw new InvalidOperationException($"no place for {type}"); // no text
    }

    private async Task Run()
    {
        string[] moment = Option("moment")!.Split(':');
        (string kind, string id) = (moment[0], moment.Length > 1 ? moment[1] : "");
        Power? power = kind == "strike" ? Power.All.First(p => p.Id == id) : null;
        string own = power?.Country is { Length: > 0 } of ? of : id is "domna" ? "russia" : "france";
        string[] countries = Option("countries")?.Split(',') ?? [own, own is "russia" or "china" or "egypt" ? "germany" : "russia"];
        MatchSetup setup = (MatchSetup.Bases(Option("seed")?.ToInt() is { } seed ? (ulong)seed : 7, BotLevel.Hard, BotLevel.Hard) with { Map = Main.WantedMap ?? "Storm Coast" }).With(countries); // no text
        if (Option("teams") is { } teams) setup = (MatchSetup.Teams(setup.Seed, setup.Map, teams, BotLevel.Hard)).With([.. countries, .. Country.All.Select(c => c.Id).Except(countries).Concat(countries).Take(teams.Split('v').Sum(n => n.ToInt()) - 2)]); // the field is full of others, and the second player is still hit by the first
        if (MatchChoice.SeaOption is { } sea) setup = setup with { Sea = sea };
        _battle = main.StartMatch(setup, open: true);
        float[] ages = [.. (Option("ages") ?? "-8,-3,-0.7,0.15,0.5,1.2,3,6,14,35").Split(',').Select(a => a.ToFloat())];
        int start = (int)((Option("minute")?.ToFloat() ?? 11) * 60 * Tide.TicksPerSecond), blow;
        RenderingServer.RenderLoopEnabled = false; // nothing here counts drawn pictures, and undrawn ones cost next to nothing
        var watch = System.Diagnostics.Stopwatch.StartNew();
        Vector2 middle;
        Action? act = null;
        if (kind == "wild")
        {
            _battle.WakeLand(id.ToInt(), start);
            Upheaval one = _battle.Match.Wild.All[0];
            blow = start + (int)((Option("blow")?.ToFloat() ?? 0) * Tide.TicksPerSecond);
            (int x, int y) = one.Way.Length > 1 ? one.At(blow) : (one.X, one.Y);
            middle = new Vector2(x, y) / 1000;
        }
        else
        {
            _battle.SkipTo(start);
            middle = Of(MainOf(1));
            blow = start + 200;
            switch (kind)
            {
                case "strike":
                    int weapon = Put(id, 0, Of(MainOf(0)), 14);
                    _weapon = Of(weapon);
                    World.Charge(weapon);
                    foreach (int _ in new int[3]) Put(own is "russia" or "china" or "iran" or "north-korea" or "egypt" ? "heat-plant" : "fusion-plant", 0, Of(MainOf(0)), 14);
                    _battle.SkipTo(World.Tick + 2);
                    typeof(PlayerState).GetProperty("Charge")!.SetValue(_battle.Match.Players[0], _battle.Match.ChargeNeeded(0)); // no text
                    int to = CellAt(middle), side = CellAt(middle + new Vector2(-60, 25)), steered = CellAt(middle + new Vector2(45, 20));
                    int before = _battle.Match.Strikes.Count;
                    blow = World.Tick + power!.Warning + 1;
                    _battle.Match.Give(new Command(0, OrderKind.Strike, power.Aim == Aim.Way ? side : to, -1, power.Aim == Aim.Places ? [to, to - 24, side] : [], CellEnd: power.Aim == Aim.Way ? to : side, Type: Type(id)));
                    _battle.SkipTo(World.Tick + 2);
                    if (_battle.Match.Strikes.Count == before) GD.Print("it did not start"); // no text
                    if (power.Aim == Aim.Steered) act = () => { while (!_battle.CanHandOn) System.Threading.Thread.Yield(); if (World.Tick > blow + 40 && World.Tick % 10 == 0) _battle.Match.Give(new Command(0, OrderKind.Steer, steered, -1, [])); };
                    break;
                case "giant": // it gets up out of its dock
                    int dock = Put(id == "domna" ? "casting-pit" : "deep-cradle", 0, Of(MainOf(0)), 16);
                    World.Charge(dock);
                    UnitType giant = World.Types.All.First(t => t.Id == id);
                    _battle.Match.Players[0].Money += 9000;
                    _battle.Match.Players[0].Queue.Insert(0, new Job(giant.Index, World.IdOf(dock)) { Work = giant.BuildTicks * 97L is var work ? (int)work : 0, Paid = giant.Cost });
                    middle = Of(dock);
                    blow = -1;
                    act = () => { if (blow < 0 && Enumerable.Range(0, World.Count).Any(i => World.Alive[i] && World.Type[i] == giant.Index)) blow = World.Tick; };
                    break;
                case "felled": // it falls among those who fight it
                case "airship":
                    Vector2 open = middle + (Option("beside") is { } off ? new Vector2(off.Split(',')[0].ToFloat(), off.Split(',')[1].ToFloat()) : new Vector2(-10, 6)); // where it comes down
                    int unit = kind == "airship" ? World.Add(Type("zeppelin"), 1 - 1, CellAt(middle + new Vector2(-10, 6))) : Put(id, 0, middle + new Vector2(-45, 25), 6);
                    if (kind == "felled") typeof(Giant).GetProperty("WakesAt")!.SetValue(World.GiantOf(unit), 0); // no text
                    if (kind == "airship") World.Give(new Command(0, OrderKind.AttackMove, CellAt(middle), -1, [World.IdOf(unit)]));
                    act = () => { if (kind == "airship" && World.Tick < blow) (World.X[unit], World.Y[unit]) = ((int)(open.X * 1000), (int)(open.Y * 1000)); if (World.Tick < blow) World.Health[unit] = Option("hurt") is { } share ? World.TypeOf(unit).Health * share.ToInt() : World.TypeOf(unit).Health * 40; else if (World.Alive[unit] && World.Tick == blow) _battle.Wreck(unit); };
                    if (kind == "felled") middle = Of(unit);
                    break;
                case "main":
                    int home = MainOf(1);
                    act = () => { if (World.Tick < blow) World.Health[home] = (int)(World.TypeOf(home).Health * (100L - 80 * Math.Clamp(200 - (blow - World.Tick), 0, 200) / 200)); else if (World.Alive[home] && World.Tick == blow) _battle.Wreck(home); };
                    break;
                case "sea":
                    Rises(ref middle, ref blow);
                    break;
                case "walk" or "wade" or "fires" or "loses":
                    act = Strides(kind, id, ref middle, ref blow);
                    break;
                case "victory":
                    // The army of the winner stands in what is left of the base.
                    string[] army = ["halberd", "halberd", "riflemen", "thunderhead", "riflemen", "halberd", "riflemen", "bulwark"];
                    for (int n = 0; n < 26; n++) Put(army[n % army.Length], 0, middle + new Vector2(-34 + n % 7 * 9, 34 + n / 7 * 9));
                    int last = MainOf(1);
                    act = () => { if (World.Tick != blow) return; foreach (int i in Enumerable.Range(0, World.Count).Where(i => World.Alive[i] && World.Player[i] == 1 && i != last).ToArray()) _battle.Wreck(i); _battle.Wreck(last); };
                    break;
            }
        }
        if (Option("aside") == "weapon") (middle, blow) = (_weapon, _battle.Match.Strikes[^1].Start); // the side that fires
        else if (Option("aside")?.Split(',') is { Length: 2 } aside) middle += new Vector2(aside[0].ToFloat(), aside[1].ToFloat());
        GD.Print($"{Option("moment")}: at {middle}, {watch.Elapsed.TotalSeconds:F0} s to get there"); // no text
        if (blow >= 0) _battle.SkipTo(Math.Max(World.Tick, blow + (int)(ages[0] * 20) - 100));
        _battle.ReadForShow();
        _battle.HideHud();
        await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
        float zoom = Option("zoom")?.ToFloat() ?? Battle.NormalZoom;
        _battle.LookFrom(middle, zoom, 0);
        bool ends = kind == "victory";
        if (ends) Main.Curtains = true;
        if (Option("preset") is { } level) Video.SetPreset(level.ToInt(), save: false); // 0 is Low
        // --cost: how long our own work for one picture takes at most, the engine and the rules not counted.
        bool counts = Option("cost") != null;
        var parts = new double[Spent.Names.Length];
        List<(double Took, float At, string Of)> costs = [];
        if (counts) Spent.Switch(true);
        if (Option("hear") != null) { await Hear(middle, zoom, blow, act); return; }
        if (kind == "giant") for (int n = 0; n < 24; n++) _battle.RunTo(_battle.TickNow + 1); // what its dock does before it
        for (int n = 0; n < ages.Length; n++)
        {
            act?.Invoke();
            int frames = 0;
            while (blow < 0 || (ends && World.Tick >= blow ? blow / 20.0 + _battle.EndedFor : World.Tick / 20.0) < blow / 20.0 + ages[n])
            {
                if (ends && World.Tick >= blow - 2) await _battle.PlayForTest(1 / 30.0);
                else
                {
                    double translated = counts ? System.Runtime.JitInfo.GetCompilationTime(true).TotalMilliseconds : 0; // .NET makes each piece of the program when it is needed first
                    double paused = System.GC.GetTotalPauseDuration().TotalMilliseconds; if (counts) Spent.Take(parts);
                    _battle.RunTo(_battle.TickNow + (counts ? 0.5 : 1)); // many times quicker than whole frames of the engine
                    if (counts) { Spent.Rest(); Spent.Take(parts); costs.Add((parts[(int)Spent.Part.Effects] + parts[(int)Spent.Part.Buildings] + parts[(int)Spent.Part.Land], (World.Tick - blow) / 20f, $"{System.Runtime.JitInfo.GetCompilationTime(true).TotalMilliseconds - translated:F1} of it translating, {System.GC.GetTotalPauseDuration().TotalMilliseconds - paused:F1} of it tidying memory; " + string.Join(", ", parts.Select((ms, k) => (ms, k)).Where(p => p.ms > 1).Select(p => $"{Spent.Names[p.k]} {p.ms:F1}")))); } // no text
                }
                act?.Invoke();
                if (_follows >= 0) _battle.LookFrom(Seen(middle), zoom, 0);
                if (blow < 0 && _fired > 0) blow = _fired;
                if (++frames % 40 == 0 && Option("tell") != null) GD.Print($"{n}: tick {World.Tick} of {blow}, winner {_battle.Match.Winner}, ended {_battle.EndedFor:F1}, {watch.Elapsed.TotalSeconds:F1} s"); // no text
                if (watch.Elapsed.TotalSeconds > 900) { GD.Print("too long"); return; } // no text
            }
            if (DisplayServer.GetName() == "headless") continue; // only for --cost
            RenderingServer.RenderLoopEnabled = true;
            await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw);
            if (OS.GetEnvironment("LOOKS_FOLDER") is { Length: > 0 } looks) // tools/great_costs.py: the next picture is counted
            {
                System.IO.File.WriteAllText($"{looks}/ask.new", $"{n:00}"); // no text
                System.IO.File.Move($"{looks}/ask.new", $"{looks}/ask", true); // no text
                for (int k = 0; k < 20 && !System.IO.File.Exists($"{looks}/{n:00}.txt"); k++) await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw); // no text
            }
            if (Option("tell") != null) GD.Print($"picture {n}, {watch.Elapsed.TotalSeconds:F1} s"); // no text
            GetViewport().GetTexture().GetImage().SavePng($"{folder}/{n:00}.png");
            RenderingServer.RenderLoopEnabled = false;
        }
        foreach ((double took, float when, string what) in costs.OrderByDescending(c => c.Took).Take(6)) GD.Print($"COST {took:F1} ms at {when:F1} s: {what}"); // no text
        if (counts) GD.Print($"COST {costs.Count(c => c.Took > 10)} of {costs.Count} pictures over 10 ms, {costs.Count(c => c.Took > 5)} over 5, {costs.Average(c => c.Took):F2} on average"); // no text
        GD.Print($"{Option("moment")}: done in {watch.Elapsed.TotalSeconds:F0} s"); // no text
    }

    /// <summary>--hear=1, headless and without --fixed-fps: plays the moment in real time and says how loud it is before, in the breath, in the blow and around it, in LUFS.</summary>
    private async Task Hear(Vector2 middle, float zoom, int blow, Action? act)
    {
        for (int bus = 0; bus < 5; bus++) { AudioServer.SetBusVolumeDb(bus, 0); AudioServer.SetBusMute(bus, false); }
        SoundTest.Ear raw = new(), heard = new();
        AudioServer.AddBusEffect(0, raw.Capture, 1); // before the limiter of the whole game
        AudioServer.AddBusEffect(0, heard.Capture);
        if (blow >= 0 && World.Tick < blow - 400) _battle.SkipTo(blow - 400);
        _battle.LookFrom(middle, zoom, 0);
        for (int n = 0; n < 3; n++) await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
        raw.Clear();
        heard.Clear();
        int from = World.Tick, end = 0;
        double slack = 0;
        var clock = System.Diagnostics.Stopwatch.StartNew();
        while (clock.Elapsed.TotalSeconds < 75 && (blow < 0 || World.Tick < blow + 600))
        {
            await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
            while (!_battle.CanHandOn && _battle.Match.Winner < 0) System.Threading.Thread.Yield();
            _battle.LookFrom(middle, zoom, 0); // else the mouse, which is in a corner, moves it
            act?.Invoke();
            if (blow >= 0 && end == 0 && World.Tick >= blow) { end = heard.Heard.Count; slack = clock.Elapsed.TotalSeconds - (blow - from) / 20.0; }
            raw.Listen();
            heard.Listen();
        }
        double rate = AudioServer.GetMixRate(), at = end / rate;
        List<double> all = heard.Moments(); // each is 0.4 s long, and one begins every 0.1 s
        double Loudest(double a, double b) => all.Where((_, n) => n / 10.0 >= at + a && n / 10.0 <= at + b).DefaultIfEmpty(-99).Max();
        double Mean(double a, double b) => 10 * Math.Log10(all.Where((_, n) => n / 10.0 >= at + a && n / 10.0 <= at + b).DefaultIfEmpty(-99).Average(m => Math.Pow(10, m / 10)));
        int top = all.IndexOf(all.Max());
        GD.Print($"HEAR before {Mean(-14, -3):F1}, breath {Mean(-1.3, -0.5):F1}, blow {Loudest(-0.4, 3):F1}, loudest of all {all[top]:F1} at {top / 10.0 - at:F1} s; before the limiter peak {Mathf.LinearToDb(raw.Peak):F1} dB, {raw.Heard.Count(s => Math.Max(Math.Abs(s.X), Math.Abs(s.Y)) >= 1)} samples over 0; heard peak {Mathf.LinearToDb(heard.Peak):F1} dB; late {slack:F1} s, lost {heard.Lost}"); // no text
        GD.Print("HEAR each second: " + string.Join(" ", Enumerable.Range(-12, 24).Select(s => $"{s}:{Mean(s, s + 0.9):F0}"))); // no text
    }

    /// <summary>Where most ground of the first player's coast goes under when the sea rises, and the moment in which it is as high as it gets.</summary>
    private void Rises(ref Vector2 middle, ref int blow)
    {
        int tick = World.Tick;
        while (_battle.Tides.Phase(tick) != TidePhase.Flood) tick += 10;
        blow = tick;
        Vector2 home = Of(MainOf(0));
        (float best, Vector2 found) = (0, home);
        int low = _battle.Tides.Level(blow - 90 * 20), high = _battle.Tides.Level(blow);
        for (float x = home.X - 260; x <= home.X + 260; x += 20)
            for (float z = home.Y - 260; z <= home.Y + 260; z += 20)
            {
                if (x < 80 || z < 80 || x > Map.Wide * 2 - 80 || z > Map.High * 2 - 80) continue;
                int wet = 0;
                for (int dx = -90; dx <= 90; dx += 10) for (int dz = -60; dz <= 60; dz += 10) if (Snapshot.GroundAt(Map, (int)((x + dx) * 1000), (int)((z + dz) * 1000)) * 1000 is var top && top > low && top < high) wet++;
                float score = wet - 0.12f * new Vector2(x, z).DistanceTo(home);
                if (score > best) (best, found) = (score, new Vector2(x, z));
            }
        middle = found;
    }
}
