using Godot;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

/// <summary>
/// Development only: pictures of the sea, always the same places at the same moments, so that two versions can be laid side by side.
/// --sea-look=FOLDER --map=NAME --at="SECOND,X,Z,ZOOM,NAME[,TURN[,storm|held|eye8]];..." in order of time, --night or --dusk, and --ships="TYPE,X,Z,TO X,TO Z;..." lets ships go
/// 18 seconds before the first picture. Nobody plays. See tools/sea.sh.
/// </summary>
public sealed partial class SeaLook(Main main, string folder) : Node
{
    private static string Option(string name, string normal = "") => OS.GetCmdlineUserArgs().FirstOrDefault(a => a.StartsWith($"--{name}="))?[(name.Length + 3)..] ?? normal; // no text

    public override async void _Ready()
    {
        try { await Run(); }
        catch (Exception problem) { GD.PrintErr(problem); }
        System.Environment.Exit(0); // it only takes pictures, so nothing has to be put away
    }

    private async Task Run()
    {
        string[] all = OS.GetCmdlineUserArgs();
        MatchSetup setup = MatchSetup.Bases(3, null, null).With("usa", "russia") with { Map = Main.WantedMap ?? "Storm Coast", Sea = MatchChoice.SeaOption ?? SeaSpeed.Normal }; // no text
        if (all.Contains("--night")) setup = setup with { Hour = DayChoice.Night };
        if (all.Contains("--dusk")) setup = setup with { Hour = DayChoice.Dusk };
        (GetViewport().Disable3D, RenderingServer.RenderLoopEnabled) = (true, false); // nothing is drawn while the time goes by. This needs --fixed-fps
        Battle battle = main.StartMatch(setup, open: true);
        World world = battle.Match.World;
        battle.HideHud();
        bool sailed = false;
        foreach (string[] view in Option("at").Split(';', StringSplitOptions.RemoveEmptyEntries).Select(v => v.Split(',')))
        {
            int tick = (int)(view[0].ToFloat() * Tide.TicksPerSecond);
            WeatherView.Forced = view.Contains("storm") ? (WeatherKind.Rain, 90, false) : null; // no text
            Look(battle, view);
            string[] ships = sailed ? [] : Option("ships").Split(';', StringSplitOptions.RemoveEmptyEntries);
            int early = ships.Length > 0 ? 18 * Tide.TicksPerSecond : 30;
            if (tick - battle.TickNow > early) battle.SkipTo(tick - early);
            foreach (string[] one in ships.Select(s => s.Split(',')))
            {
                int Cell(int first) => world.Map.CellAt((int)(one[first].ToFloat() * 1000), (int)(one[first + 1].ToFloat() * 1000));
                int unit = world.Add(world.Types.Find(one[0]), 0, Cell(1), quietly: true);
                if (unit < 0) { GD.Print($"no room for {one[0]}"); continue; }
                var way = new Vector2(one[3].ToFloat() - one[1].ToFloat(), one[4].ToFloat() - one[2].ToFloat()).Normalized() * 1000;
                (world.FaceX[unit], world.FaceY[unit]) = ((int)way.X, (int)way.Y);
                battle.Match.Give(new Command(0, OrderKind.Move, Cell(3), -1, [world.IdOf(unit)]));
                sailed = true;
            }
            if (view.Contains("held")) typeof(World).GetMethod("HoldSea", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)! // no text
                .Invoke(world, [Boon.Of(BoonKind.Hold).Lasts]);
            while (battle.TickNow < tick - 0.01)
            {
                await Frame();
                battle.RunTo(Math.Min(tick, battle.TickNow + 1));
            }
            await Take(battle, view[4]);
        }
        // --serve: it stays, and takes pictures again whenever FOLDER/go appears: first line a folder, second line views. The shaders are read anew, so a change is seen within seconds.
        while (all.Contains("--serve")) // no text
        {
            System.Threading.Thread.Sleep(150);
            await Frame();
            if (!System.IO.File.Exists($"{folder}/go")) continue;
            string[] lines = System.IO.File.ReadAllLines($"{folder}/go");
            System.IO.File.Delete($"{folder}/go");
            if (lines.Length < 2) return;
            foreach (string name in (ReadOnlySpan<string>)["sea.gdshaderinc", "water.gdshader", "surf.gdshader", "hull_wave.gdshader"])
            {
                string code = System.IO.File.ReadAllText(ProjectSettings.GlobalizePath("res://" + name));
                if (name.EndsWith("inc")) GD.Load<ShaderInclude>("res://" + name).Code = code; else GD.Load<Shader>("res://" + name).Code = code;
            }
            string to = folder;
            folder = lines[0];
            System.IO.Directory.CreateDirectory(folder);
            foreach (string[] view in lines[1].Split(';', StringSplitOptions.RemoveEmptyEntries).Select(v => v.Split(',')))
            {
                WeatherView.Forced = view.Contains("storm") ? (WeatherKind.Rain, 90, false) : null; // no text
                Look(battle, view);
                battle.Ground.HeldLevel = view.FirstOrDefault(v => v.StartsWith('l')) is { } level && view[4] != level ? level[1..].ToFloat() : null;
                for (int f = 0; f < (view.Contains("storm") ? 40 : 3); f++) await Frame(); // the weather comes
                await Take(battle, view[4]);
            }
            System.IO.File.WriteAllText($"{folder}/done", "");
            folder = to;
        }
    }

    // The word eye8 holds the camera as low as 8 degrees over the water, so far away as ZOOM says.
    private static void Look(Battle battle, string[] view)
    {
        var place = new Vector2(view[1].ToFloat(), view[2].ToFloat());
        float zoom = view[3].ToFloat(), turn = view.Length > 5 ? view[5].ToFloat() : 0;
        battle.LookFrom(place, zoom, turn);
        battle.Cameraman = view.Skip(5).FirstOrDefault(v => v.StartsWith("eye")) is not { } low ? null : () => // no text
        {
            float steep = Mathf.DegToRad(low[3..].ToFloat());
            Vector3 at = new(place.X, battle.WaterLevel + 2, place.Y);
            battle.Camera.Position = at + new Vector3(0, zoom * Mathf.Sin(steep), zoom * Mathf.Cos(steep)).Rotated(Vector3.Up, turn);
            battle.Camera.LookAt(at);
        };
    }

    // NAME*8 takes eight pictures, one for each half second. NAME*8@ takes them one directly after the other: so one can measure what flickers.
    private async Task Take(Battle battle, string wanted)
    {
        string[] name = wanted.TrimEnd('@').Split('*');
        bool close = wanted.EndsWith('@');
        int count = name.Length > 1 ? name[1].ToInt() : 1;
        for (int p = 0; p < count; p++)
        {
            if (p > 0 && !close) for (int t = 0; t < 5; t++) { await Frame(); battle.RunTo(battle.TickNow + 1); }
            (GetViewport().Disable3D, RenderingServer.RenderLoopEnabled) = (false, true);
            ulong from = Time.GetTicksMsec();
            int frames = close && p > 0 ? 1 : 5;
            for (int f = 0; f < frames || !close && battle.Ground.Pages is { Works: true, Missing: > 0 } && f < 25; f++) await Frame(); // the ground is painted piece by piece
            GetViewport().GetTexture().GetImage().SavePng($"{folder}/{name[0]}{(count > 1 ? $"-{p:00}" : "")}.png");
            if (!close || p == count - 1) (GetViewport().Disable3D, RenderingServer.RenderLoopEnabled) = (true, false);
            GD.Print($"{name[0]}: level {battle.WaterLevel:F2}, {(Time.GetTicksMsec() - from) / (ulong)frames} ms for a picture");
        }
    }

    private async Task Frame() => await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
}
