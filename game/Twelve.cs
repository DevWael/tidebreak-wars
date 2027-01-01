using System.Globalization;
using Godot;
using TidebreakWars.Rules;
using TidebreakWars.Saves;

namespace TidebreakWars.Game;

/// <summary>
/// Development only: the same moments of the same matches again and again, as a player sees them, to judge the look of the battle: tools/twelve.sh.
/// --twelve=FOLDER --moments=FILE --tapes=FOLDER [--which=NAME,NAME]. A line of the file is "NAME of=MATCH tick=N at=X,Z [zoom=M] [turn=DEGREES] [eyes=TEAM]": -1 are the eyes of all.
/// With "army=MAP" there is no match: a hundred units of two countries are on the way from at= in the direction of face=. With clash=TICKS both countries have up to 120 each and meet at at=,
/// so many ticks before the picture, each=250 for more or fewer of them, rows=TYPE,TYPE for others; colours=0,2 paints them. The panels are not shown, but everything over the units is.
/// </summary>
public sealed partial class Twelve(Main main, string folder) : Node
{
    private static string? Option(string name) => OS.GetCmdlineUserArgs().FirstOrDefault(a => a.StartsWith($"--{name}="))?[(name.Length + 3)..];

    public override async void _Ready()
    {
        int code = 0;
        try { await Run(); }
        catch (Exception problem) { GD.PrintErr(problem); code = 1; }
        System.Environment.Exit(code);
    }

    private async Task Run()
    {
        string[]? which = Option("which")?.Split(',');
        string[][] all = [.. File.ReadAllLines(Option("moments")!).Where(l => l.Trim() != "" && l[0] != '#' && !l.StartsWith("match ")).Select(l => l.Split(' ', StringSplitOptions.RemoveEmptyEntries)).Where(l => which == null || which.Contains(l[0]))];
        RenderingServer.RenderLoopEnabled = false;
        foreach (var match in all.GroupBy(l => l.FirstOrDefault(w => w.StartsWith("of="))?[3..]))
        {
            foreach (string[] shot in match)
            {
                if (match.Key == null) { await Take(shot, null); continue; }
                // Playing a match up to the moment takes a minute. What comes out of it is kept beside the tape.
                (ReplayHead head, Tape tape) = FilmStrip.Read($"{Option("tapes")}/{match.Key}.tape");
                int before = Before(shot);
                string kept = $"{Option("tapes")}/{match.Key}-{before}.state";
                if (!File.Exists(kept))
                {
                    using var whole = new Showing(head, tape);
                    File.WriteAllBytes(kept, (await whole.Timeline.Reach(before)).State.Save(orders: true));
                }
                using var show = new Showing(head, tape);
                show.Dispose(); // the whole match need not be played beside the drawing
                MatchState state = MatchState.Load(File.ReadAllBytes(kept), watch: true); // the orders come from the tape alone: computers that think too would give them twice
                await Take(shot, show, state, new Projector(tape, tape.Orders.TakeWhile(o => o.Tick < state.Match.World.Tick).Count())) /* a state out of the timeline has no orders of its own to count */;
            }
        }
    }

    // Eight seconds before the picture, so that smoke hangs in the air and foam lies behind the ships.
    private static int Before(string[] shot) => Math.Max(0, shot.First(w => w.StartsWith("tick="))[5..].ToInt() - 160);

    private async Task Take(string[] shot, Showing? show, MatchState? state = null, Projector? projector = null)
    {
        string? Of(string name) => shot.FirstOrDefault(w => w.StartsWith(name + "="))?[(name.Length + 1)..];
        float Number(string name, float other) => Of(name) is { } text ? float.Parse(text, CultureInfo.InvariantCulture) : other;
        var clock = System.Diagnostics.Stopwatch.StartNew();
        void Tell(string what) { if (OS.GetCmdlineUserArgs().Contains("--times")) GD.Print($"{shot[0]}, {clock.Elapsed.TotalSeconds:F2} s: {what} (triangles)"); }
        int tick = (int)Number("tick", 0);
        string[] at = Of("at")!.Split(',');
        var middle = new Vector2(at[0].ToFloat(), at[1].ToFloat());
        Battle battle;
        if (show != null)
        {
            show.Eyes = (int)Number("eyes", 0);
            battle = main.WatchForPhotos(state!, show, projector!);
        }
        else battle = March(Of("army")!, Of("countries")?.Split(',') ?? ["france", "germany"], middle, Mathf.DegToRad(Number("face", 0)), tick, (int)Number("clash", 0), Of("colours")?.Split(','), (int)Number("each", 120), Of("rows")?.Split(','));
        if (!OS.GetCmdlineUserArgs().Contains("--panels")) // with them: the game as a player has it
            foreach (Node part in main.Hud!.GetChildren()) if (part is Control panel and not (UnitBars or VentLabels or PlaceLabels or HouseLabels or TransportLabels or SideMarks or GunEdges)) (panel.Visible, panel.ProcessMode) = (false, ProcessModeEnum.Disabled);
        Tell("the world stands");
        battle.LookFrom(middle, Number("zoom", 205), Mathf.DegToRad(Number("turn", 0)));
        battle.RunTo(show == null ? tick + (int)Number("clash", 160) : tick, Math.Max(400, 2 * (int)Number("clash", 0)));
        battle.LookFrom(middle, Number("zoom", 205), Mathf.DegToRad(Number("turn", 0)));
        battle.PlayALittle(1);
        Tell("the moment is there");
        RenderingServer.RenderLoopEnabled = true;
        for (int n = 0; n < (OS.GetCmdlineUserArgs().Contains("--times") ? 9 : 3); n++) { await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame); Tell($"picture {n}"); }
        if (Option("frames") is { } many) await Move(battle, shot[0], middle, Number("zoom", 205), many.ToInt());
        await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw);
        Image image = GetViewport().GetTexture().GetImage();
        if (Hdr.HasLight(image)) File.WriteAllBytes($"{folder}/{shot[0]}.half", image.GetData()); // the light itself, for tools/light.py
        using (image = Hdr.Plain(image)) image.SavePng($"{folder}/{shot[0]}.png");
        if (OS.GetCmdlineUserArgs().Contains("--panels")) // and the picture that is shown while such a match loads
        {
            var loads = new LoadingScreen(battle.Match.Setup);
            main.Hud!.AddChild(loads);
            for (int n = 0; n < 3; n++) await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
            await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw);
            using (Image loading = Hdr.Plain(GetViewport().GetTexture().GetImage())) loading.SavePng($"{folder}/{shot[0]}-loading.png");
            loads.QueueFree();
        }
        if (OS.GetCmdlineUserArgs().Contains("--bare")) await Bare(battle, $"{folder}/{shot[0]}");
        if (OS.GetCmdlineUserArgs().Contains("--stamp")) // the small picture of a save at this moment
        {
            var stamp = new SavePicture();
            AddChild(stamp);
            ulong shaders = Ahead.Shaders;
            File.WriteAllBytes($"{folder}/{shot[0]}-save.webp", await stamp.Take(battle.Camera));
            GD.Print($"{shot[0]}: the small picture needed {Ahead.Shaders - shaders} more shaders");
            stamp.QueueFree();
        }
        ulong Info(RenderingServer.RenderingInfo one) => RenderingServer.GetRenderingInfo(one);
        string line = $"{shot[0]}: {Info(RenderingServer.RenderingInfo.TotalPrimitivesInFrame)} triangles, {Info(RenderingServer.RenderingInfo.TotalDrawCallsInFrame)} calls, water {battle.WaterLevel:F1} m";
        // What a judge should have counted: who lives and is in the middle of the picture, 800 x 560 points of 1600 x 900.
        Snapshot now = battle.Now;
        int Counted(int player, bool foot) => Enumerable.Range(0, now.Count).Count(i => now.Alive[i] && now.Player[i] == player && now.Kind[i] != Mover.Fixed && now.Kind[i] == Mover.Foot == foot && battle.Camera.UnprojectPosition(now.Place[i]) is var at && Math.Abs(at.X - 800) < 400 && Math.Abs(at.Y - 450) < 280);
        line += $"; in the middle: machines {Counted(0, false)} and {Counted(1, false)}, squads {Counted(0, true)} and {Counted(1, true)}";
        File.WriteAllText($"{folder}/{shot[0]}.txt", line + "\n");
        // Development only: what this way of drawing holds, to compare two of them. The rest of the memory of the program belongs to the driver.
        GD.Print($"memory: {OS.GetStaticMemoryUsage() >> 20} MB of the engine, {GC.GetTotalMemory(false) >> 20} MB of C#, {Info(RenderingServer.RenderingInfo.TextureMemUsed) >> 20} MB of pictures, {Info(RenderingServer.RenderingInfo.BufferMemUsed) >> 20} MB of shapes, {System.Environment.WorkingSet >> 20} MB in all; "
            + $"shaders: mesh {Info(RenderingServer.RenderingInfo.PipelineCompilationsMesh)}, surface {Info(RenderingServer.RenderingInfo.PipelineCompilationsSurface)}, draw {Info(RenderingServer.RenderingInfo.PipelineCompilationsDraw)}, faster {Info(RenderingServer.RenderingInfo.PipelineCompilationsSpecialization)}, canvas {Info(RenderingServer.RenderingInfo.PipelineCompilationsCanvas)}");
        GD.Print($"{line}, {clock.Elapsed.TotalSeconds:F0} s");
        RenderingServer.RenderLoopEnabled = false;
        main.EndForPhotos();
        await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
    }

    /// <summary>--bare: the same moment without the bars, and then the units alone, which tells where they are: tools/clear.py measures how well they stand out.</summary>
    private async Task Bare(Battle battle, string name)
    {
        foreach (Node part in main.Hud!.GetChildren()) if (part is Control panel) panel.Visible = false;
        for (int n = 0; n < 2; n++)
        {
            if (n == 1) foreach (Node part in battle.GetChildren()) if (part is Node3D seen and not (UnitModels or Camera3D)) seen.Visible = false;
            for (int k = 0; k < 2; k++) await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw);
            using Image image = Hdr.Plain(GetViewport().GetTexture().GetImage());
            image.SavePng($"{name}-{(n == 0 ? "bare" : "alone")}.png");
        }
    }

    /// <summary>--frames=40 lets the match go on for so many pictures at 60 in a second, --pan=150 moves the camera by so many metres in a second, --vectors shows how the engine believes that each point moved. The last four pictures are kept: docs/light.md</summary>
    private async Task Move(Battle battle, string name, Vector2 middle, float zoom, int frames)
    {
        float pan = Option("pan")?.ToFloat() ?? 0;
        if (OS.GetCmdlineUserArgs().Contains("--vectors")) GetViewport().DebugDraw = Viewport.DebugDrawEnum.MotionVectors;
        for (int n = 1; n <= frames; n++)
        {
            battle.RunTo(battle.TickNow + Tide.TicksPerSecond / 60.0, 1);
            battle.LookFrom(middle + new Vector2(pan * (n - frames) / 60, 0), zoom, 0); // the last one always stands at the same place
            await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw);
            if (n > frames - 4) using (Image image = Hdr.Plain(GetViewport().GetTexture().GetImage())) image.SavePng($"{Option("twelve")}/{name}-{n - frames + 4}.png");
        }
        GetViewport().DebugDraw = Viewport.DebugDrawEnum.Disabled;
    }

    // A hundred units of one side in a column, a few tanks wide, soldiers behind them.
    private Battle March(string map, string[] countries, Vector2 from, float face, int tick, int clash, string[]? colours, int each, string[]? rows)
    {
        MatchSetup setup = (MatchSetup.Bases(3, null, null) with { Map = map.Replace('_', ' ') }).With(countries[0], countries[1]);
        for (int n = 0; colours != null && n < 2; n++) setup.Players[n] = setup.Players[n] with { Colour = colours[n].ToInt() };
        Battle battle = main.StartMatch(setup, open: true);
        World world = battle.Match.World;
        var way = new Vector2(Mathf.Cos(face), Mathf.Sin(face));
        var side = new Vector2(-way.Y, way.X);
        var units = new List<int>();
        if (clash > 0)
        {
            battle.SkipTo(tick);
            Meet(battle, from, way, each, rows);
            return battle;
        }
        rows ??= ["halberd", "halberd", "lightkeeper", "halberd", "riflemen", "riflemen", "riflemen", "riflemen"];
        battle.SkipTo(tick);
        for (int n = 0; units.Count < 100 && n < 400; n++)
        {
            Vector2 spot = from - way * (n / 7 * 11 - 60) + side * (n % 7 - 3) * 10;
            int type = world.Types.Find(rows[n / 7 % rows.Length]), cell = world.Map.CellAt((int)(spot.X * 1000), (int)(spot.Y * 1000));
            if (cell < 0 || !world.Map.Has(cell) || !world.CanPlace(type, cell)) continue;
            int unit = world.Add(type, 0, cell);
            (world.FaceX[unit], world.FaceY[unit]) = ((int)(way.X * 1000), (int)(way.Y * 1000));
            units.Add(unit);
        }
        Vector2 to = from + way * 400;
        battle.Match.Give(new Command(0, OrderKind.Move, world.Map.CellAt((int)(to.X * 1000), (int)(to.Y * 1000)), -1, [.. units]));
        return battle;
    }

    // Two armies in ten rows, 40 m from each other, and both attack.
    private static void Meet(Battle battle, Vector2 middle, Vector2 way, int each, string[]? rows)
    {
        World world = battle.Match.World;
        int wide = each > 120 ? 20 : each > 40 ? 12 : 7;
        rows ??= ["halberd", "missile-team", "halberd", "thunderhead", "halberd", "missile-team", "bulwark", "gun-truck", "bulwark", "thunderhead"];
        for (int player = 0; player < 2; player++)
        {
            Vector2 to = player == 0 ? way : -way, side = new(-to.Y, to.X);
            var units = new List<int>();
            for (int n = 0; n < each; n++)
            {
                Vector2 spot = middle - to * (20 + n / wide * 8) + side * ((n % wide - (wide - 1) / 2f) * 9);
                int type = world.Types.Find(rows[n / wide % rows.Length]), cell = world.Map.CellAt((int)(spot.X * 1000), (int)(spot.Y * 1000));
                if (cell < 0 || !world.Map.Has(cell) || !world.CanPlace(type, cell)) continue;
                int unit = world.Add(type, (byte)player, cell);
                (world.FaceX[unit], world.FaceY[unit]) = ((int)(to.X * 1000), (int)(to.Y * 1000));
                units.Add(unit);
            }
            Vector2 goal = middle + to * 60;
            battle.Match.Give(new Command((byte)player, OrderKind.AttackMove, world.Map.CellAt((int)(goal.X * 1000), (int)(goal.Y * 1000)), -1, [.. units]));
        }
    }
}
