using Godot;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

/// <summary>
/// Development only: pictures from under water with the photo mode. --under=FOLDER --map=NAME --at="TICK,X,Y,Z,YAW,PITCH,LENS,NAME;..." (Y: m over the level
/// of the rules, below 0 under water; angles in degrees), --units="TYPE,PLAYER,X,Z,FACE[,ORDER X,ORDER Z];..." puts units there, --wreck="TICK,NUMBER;..." destroys
/// them by their number, --hour=H. See tools/under.sh.
/// </summary>
public sealed partial class UnderLook(Main main, string folder) : Node
{
    private static string Option(string name, string normal = "") => OS.GetCmdlineUserArgs().FirstOrDefault(a => a.StartsWith($"--{name}="))?[(name.Length + 3)..] ?? normal; // no text
    private static float[] Numbers(IEnumerable<string> words) => [.. words.Select(w => w.TrimStart('f').ToFloat())];

    public override async void _Ready()
    {
        try { await Run(); }
        catch (Exception problem) { GD.PrintErr(problem); }
        System.Environment.Exit(0);
    }

    private async Task Run()
    {
        MatchSetup setup = MatchSetup.Bases(3, BotLevel.Easy, BotLevel.Easy).With("usa", "russia") with { Map = Main.WantedMap ?? "Coral Isles", Sea = MatchChoice.SeaOption ?? SeaSpeed.Normal }; // no text
        RenderingServer.RenderLoopEnabled = false;
        Battle battle = main.StartMatch(setup, open: !OS.GetCmdlineUserArgs().Contains("--fog"));
        World world = battle.Match.World;
        string[][] views = [.. Option("at").Split(';', StringSplitOptions.RemoveEmptyEntries).Select(v => v.Split(','))];
        GD.Print($"{Time.GetTicksMsec()} ms: the match stands");
        List<int> units = [];
        int first = views[0][0].ToInt();
        battle.SkipTo(Math.Max(0, first - Option("before", "20").ToInt()));
        foreach (string[] one in Option("units").Split(';', StringSplitOptions.RemoveEmptyEntries).Select(u => u.Split(',')))
        {
            float[] n = Numbers(one.Skip(1));
            int unit = world.Add(world.Types.Find(one[0]), (byte)n[0], world.Map.CellAt((int)(n[1] * 1000), (int)(n[2] * 1000)), quietly: true);
            if (unit < 0) { GD.Print($"no room for {one[0]}"); units.Add(-1); continue; }
            (world.FaceX[unit], world.FaceY[unit]) = ((int)(1000 * Mathf.Cos(Mathf.DegToRad(n[3]))), (int)(1000 * Mathf.Sin(Mathf.DegToRad(n[3]))));
            world.Charge(unit);
            battle.Match.Give(new Command((byte)n[0], OrderKind.SetStance, (int)(OS.GetCmdlineUserArgs().Contains("--calm") ? Stance.HoldFire : Stance.Aggressive), -1, [world.IdOf(unit)])); // no text
            if (n.Length > 5) battle.Match.Give(new Command((byte)n[0], OrderKind.Move, world.Map.CellAt((int)(n[4] * 1000), (int)(n[5] * 1000)), -1, [world.IdOf(unit)]));
            units.Add(unit);
        }
        var lost = new Queue<string[]>(Option("wreck").Split(';', StringSplitOptions.RemoveEmptyEntries).Select(w => w.Split(',')).OrderBy(w => w[0].ToInt()));
        if (OS.GetCmdlineUserArgs().Contains("--where")) Where(battle);
        foreach (string[] view in views)
        {
            int tick = view[0].ToInt();
            float[] n = Numbers(view.Skip(1).Take(6));
            battle.LookAt(new Vector2(n[0], n[2]));
            // Its last seconds in the time of the pictures, so that wakes, smoke and bubbles are there.
            if (tick - battle.TickNow > 400) { battle.SkipTo(tick - Option("last", "40").ToInt()); battle.Breaking.LetSink(); foreach (Plumes one in battle.FindChildren("*", owned: false).OfType<Plumes>()) one.Forget(); }
            while (battle.TickNow < tick - 0.01)
            {
                while (lost.Count > 0 && battle.TickNow >= lost.Peek()[0].ToInt()) { int unit = units[lost.Dequeue()[1].ToInt()]; if (unit >= 0 && world.Alive[unit]) battle.Wreck(unit); }
                await Frame();
                battle.RunTo(Math.Min(tick, battle.TickNow + 1));
                if (OS.GetCmdlineUserArgs().Contains("--tell")) GD.Print($"{Time.GetTicksMsec()} ms: {battle.TickNow:F3}, {battle.Now.Tick}, {world.Tick}, paused {battle.Paused}");
            }
            GD.Print($"{Time.GetTicksMsec()} ms: tick {battle.TickNow:F1} of {tick}");
            main.BeginPhoto();
            if (main.Photo == null) { GD.Print("no photo mode"); return; }
            PhotoMode photo = main.Photo!;
            photo.Set(Option("hour") is { Length: > 0 } hour ? hour.ToFloat() : null);
            // Over 0 with an f before it: metres over the floor.
            var place = new Vector3(n[0], view[2].StartsWith('f') ? battle.FloorBelow(new Vector3(n[0], 0, n[2])) + view[2][1..].ToFloat() : battle.WaterLevel + n[1], n[2]);
            photo.Pose(place, Mathf.DegToRad(n[3]), Mathf.DegToRad(n[4]), n[5]);
            photo.Hides = !OS.GetCmdlineUserArgs().Contains("--keys"); // no keys on the picture
            battle.PlayALittle(6);
            for (int f = 0; f < 4; f++) await Frame();
            GD.Print($"{view[7]}: eye {photo.Eye.Place}, ground {battle.FloorBelow(photo.Eye.Place):F1}, water {battle.WaterLevel:F1}, floor {battle.SeaFloor?.Drawn} things, {battle.SeaFloor?.Triangles} triangles, {battle.SeaFloor?.Cost:F2} ms");
            foreach (int unit in units.Where(u => u >= 0 && world.Alive[u])) GD.Print($"  {world.TypeOf(unit).Id} at {battle.PlaceOf(unit)} {battle.Now.Depths[unit]}");
            if (OS.GetCmdlineUserArgs().Contains("--list")) foreach (GeometryInstance3D one in battle.FindChildren("*", "GeometryInstance3D", true, false).OfType<GeometryInstance3D>().Where(g => g.IsVisibleInTree() && g is not MultiMeshInstance3D { Multimesh.VisibleInstanceCount: 0 } and not MultiMeshInstance3D { Multimesh.InstanceCount: 0 })) GD.Print($"LIST {one.GetPath()} {(one as MultiMeshInstance3D)?.Multimesh.Mesh?.GetClass() ?? (one as MeshInstance3D)?.Mesh?.GetClass()} {((one.MaterialOverride ?? (one as MultiMeshInstance3D)?.Multimesh.Mesh?.SurfaceGetMaterial(0)) as ShaderMaterial)?.Shader.ResourcePath}");
            GD.Print($"{Time.GetTicksMsec()} ms: draws");
            RenderingServer.RenderLoopEnabled = true;
            for (int f = 0; f < 4; f++) await Frame();
            Hdr.Plain(GetViewport().GetTexture().GetImage()).SavePng($"{folder}/{view[7]}.png");
            RenderingServer.RenderLoopEnabled = false;
            main.EndPhoto();
        }
    }

    /// <summary>Tells where most grows, in deep and in shallow water.</summary>
    private static void Where(Battle battle)
    {
        SeaFloor floor = battle.FloorOfSea!;
        foreach ((string name, float from, float to) in (ReadOnlySpan<(string, float, float)>)[("deep", -20, -4), ("shallow", -4, -1.4f), ("dry", -1.3f, 1.7f)]) // no text
            foreach (var spot in Enumerable.Range(0, floor.Across * floor.Down).Select(c => floor.At(c % floor.Across, c / floor.Across).ToArray()).Where(i => i.Length > 0 && i[0].Place.Y > from && i[0].Place.Y < to).OrderByDescending(i => i.Sum(o => o.Size * SeaShapes.HeightOf(o.Kind))).Take(6))
                GD.Print($"{name}: {spot.Average(i => i.Place.X):F0}, {spot.Average(i => i.Place.Y):F1}, {spot.Average(i => i.Place.Z):F0}: {spot.Length} {string.Join(' ', spot.GroupBy(i => i.Kind).OrderByDescending(k => k.Count()).Take(4).Select(k => $"{k.Key} {k.Count()}"))}");
        for (int n = 0; n < Math.Min(8, floor.Homes.Count); n++) GD.Print($"fish: {floor.Homes[n * floor.Homes.Count / 8]}");
        GD.Print($"{floor.Count} things, sun {battle.SunWay}, yaw to it {Mathf.RadToDeg(Mathf.Atan2(-battle.SunWay.X, -battle.SunWay.Z)):F0}");
    }

    private async Task Frame() => await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
}
