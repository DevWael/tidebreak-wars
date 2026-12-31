using System.Globalization;
using Godot;
using TidebreakWars.Rules;
using TidebreakWars.Saves;

namespace TidebreakWars.Game;

/// <summary>
/// Development only: photos out of a replay with the photo mode itself. --photos=FOLDER --replay=FILE --shots=FILE. Each line of the shots is a picture:
/// name tick=N of=TYPE:2 (the second one of its kind) or at=X,Z, from=DEGREES (where the camera stands, seen from there), far=M, high=M over the ground, up=M (how high above the
/// thing it looks), lens=DEGREES, hour, weather=Rain, look=0-5, soft, edges, bars, tilt=DEGREES, signs (the screen with its row, open=Look one of its panels), pose. "list tick=N" says who is where. See tools/photo.sh.
/// </summary>
public sealed partial class PhotoStrip(Main main) : Node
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
        string folder = Option("photos")!;
        (ReplayHead head, Tape tape) = FilmStrip.Read(Option("replay")!);
        string[][] shots = [.. File.ReadAllLines(Option("shots")!).Where(l => l.Trim() != "" && !l.StartsWith('#')).Select(l => l.Split(' ', StringSplitOptions.RemoveEmptyEntries))];
        RenderingServer.RenderLoopEnabled = false;
        var show = new Showing(head, tape);
        foreach (string[] shot in shots)
        {
            string? Of(string name) => shot.FirstOrDefault(w => w.StartsWith(name + "="))?[(name.Length + 1)..];
            float Number(string name, float other) => Of(name) is { } text ? float.Parse(text, CultureInfo.InvariantCulture) : other;
            var clock = System.Diagnostics.Stopwatch.StartNew();
            int tick = (int)Number("tick", 0);
            (MatchState state, Projector projector) = await show.Timeline.Reach(Math.Max(0, tick - 80));
            Battle battle = main.WatchForPhotos(state, show, projector);
            double found = clock.Elapsed.TotalSeconds;
            GD.Print($"  moment {found:F1}");
            battle.RunTo(tick);
            Snapshot now = battle.Now;
            if (shot[0] == "list") { List(battle); main.EndForPhotos(); continue; }
            Vector3 middle;
            if (Of("of") is { } who)
            {
                string[] kind = who.Split(':');
                int[] all = [.. Enumerable.Range(0, now.Count).Where(i => now.Alive[i] && battle.Match.World.Types[now.Type[i]].Id == kind[0])];
                if (all.Length == 0) { GD.Print($"{shot[0]}: there is no {kind[0]}"); main.EndForPhotos(); continue; }
                middle = battle.PlaceOf(all[Math.Min(all.Length - 1, kind.Length > 1 ? kind[1].ToInt() : 0)]);
            }
            else
            {
                string[] at = Of("at")!.Split(',');
                middle = new Vector3(at[0].ToFloat(), 0, at[1].ToFloat());
                middle.Y = battle.GroundBelow(middle);
            }
            battle.LookAt(new Vector2(middle.X, middle.Z));
            main.BeginPhoto();
            PhotoMode photo = main.Photo!;
            float from = Mathf.DegToRad(Number("from", 180)), far = Number("far", 20);
            var stand = new Vector3(middle.X + Mathf.Sin(from) * far, 0, middle.Z + Mathf.Cos(from) * far);
            stand.Y = battle.GroundBelow(stand) + Number("high", 2.5f);
            stand = battle.PhotoStep(stand + Vector3.Up * 0.01f, stand);
            Vector3 aim = middle + Vector3.Up * Number("up", 1.5f) + new Vector3(Mathf.Cos(from), 0, -Mathf.Sin(from)) * Number("aside", 0), way = (aim - stand).Normalized();
            photo.Pose(stand, Mathf.Atan2(-way.X, -way.Z), Mathf.Asin(way.Y), Number("lens", 40), Mathf.DegToRad(Number("tilt", 0)));
            photo.Set(Of("hour") is { } hour ? hour.ToFloat() : null, Of("weather") is { } sky ? Enum.Parse<WeatherKind>(sky) : null, (int)Number("look", 0), Number("soft", 0), Number("edges", 0), shot.Contains("bars"),
                middle + Vector3.Up * 1.5f, shot.Contains("large"));
            if (shot.Contains("pose") && Of("of") != null) for (int n = 0; n < Number("poses", 1); n++) battle.Pose(Enumerable.Range(0, now.Count).Where(i => now.Alive[i] && now.Kind[i] == Mover.Foot).MinBy(i => battle.PlaceOf(i).DistanceTo(middle)));
            battle.PlayALittle(12);
            if (!shot.Contains("signs")) GetViewport().Disable3D = true; // only the photo itself is drawn
            for (int n = 0; n < 6; n++) await Frame();
            double ready = clock.Elapsed.TotalSeconds;
            GD.Print($"  ready {ready:F1}");
            RenderingServer.RenderLoopEnabled = true;
            if (shot.Contains("signs"))
            {
                if (Of("open") is { } open) photo.Do(Enum.Parse<PhotoMode.Sign>(open));
                for (int n = 0; n < 8; n++) { photo.Stir(); await Frame(); }
                await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw);
                Hdr.Plain(GetViewport().GetTexture().GetImage()).SavePng($"{folder}/{shot[0]}.png");
            }
            else
            {
                for (int n = 0; n < 2; n++) await Frame();
                Image? image = null;
                for (int n = 0; image == null && n < 20; n++) { image = await photo.Develop(); GD.Print($"  developed {clock.Elapsed.TotalSeconds:F1} {image != null}"); if (image == null) await Frame(); } // the small one for the looks can be under way
                image?.SavePng($"{folder}/{shot[0]}.png");
            }
            RenderingServer.RenderLoopEnabled = false;
            GetViewport().Disable3D = false;
            main.EndPhoto();
            main.EndForPhotos();
            GD.Print($"{shot[0]}: {clock.Elapsed.TotalSeconds:F1} s (moment there after {found:F1}, drawn from {ready:F1} on), camera at {stand}");
            await Frame();
        }
    }

    // Where the most happens, and every giant and ship, to find something worth a picture.
    private static void List(Battle battle)
    {
        Snapshot now = battle.Now;
        GD.Print($"-- tick {now.Tick}, water {battle.WaterLevel:F1} m, {battle.Match.Setup.Map}");
        var busy = Enumerable.Range(0, now.Count).Where(i => now.Alive[i] && now.Aim[i] >= 0 && now.Kind[i] != Mover.Fixed).GroupBy(i => (X: (int)now.Place[i].X / 60, Z: (int)now.Place[i].Z / 60)).OrderByDescending(g => g.Count()).Take(6);
        foreach (var group in busy) GD.Print($"fight at {group.Average(i => now.Place[i].X):F0},{group.Average(i => now.Place[i].Z):F0}: {string.Join(", ", group.GroupBy(i => battle.Match.World.Types[now.Type[i]].Id).Select(t => $"{t.Count()} {t.Key}"))}");
        foreach (var group in Enumerable.Range(0, now.Count).Where(i => now.Alive[i] && now.Kind[i] != Mover.Fixed).GroupBy(i => battle.Match.World.Types[now.Type[i]].Id))
            GD.Print($"{group.Key}: {string.Join(" ", group.Take(5).Select(i => $"{now.Place[i].X:F0},{now.Place[i].Z:F0}^{Mathf.RadToDeg(now.Heading[i]):F0}{(now.Aim[i] >= 0 ? "!" : "")}"))}");
        GD.Print("buildings: " + string.Join(" ", Enumerable.Range(0, now.Count).Where(i => now.Alive[i] && now.Kind[i] == Mover.Fixed).Take(40).Select(i => $"{battle.Match.World.Types[now.Type[i]].Id}@{now.Place[i].X:F0},{now.Place[i].Z:F0}")));
    }

    private async Task Frame() => await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
}
