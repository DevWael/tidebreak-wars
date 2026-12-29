using System.Globalization;
using Godot;
using TidebreakWars.Rules;
using TidebreakWars.Saves;

namespace TidebreakWars.Game;

/// <summary>
/// Development only: the shots of the trailer, picture by picture, out of tapes of real matches. --trailer=FOLDER --tape=FILE --plan=FILE [--only=NAME,NAME]
/// [--every=N] [--rate=24]. The plan is a list of shots; the camera, the hour, the weather and the speed of the time are chosen there, everything else is the match.
/// A shot begins with a line "shot NAME tape=.. tick=N seconds=N pace=N[,N at N..] hour= weather= look= soft= hand=" and has a line for each place of the camera:
///   key SECOND at=X,Z,HIGH to=X,Z,HIGH lens=DEGREES            places of the map, in m. HIGH is over the ground or the water
///   key SECOND of=TYPE@X,Z from=DEGREES far=M high=M up=M aside=M lens=    beside a unit: the one of that kind that is nearest to X,Z when the shot begins
/// Pictures are FOLDER/NAME/0000.jpg. With --list=TICK,X,Z,FAR it only says who is there. With --ears nothing is drawn: for the sound, with --write-movie. See docs/trailer.md.
/// </summary>
public sealed partial class Trailer(Main main, string folder) : Node
{
    private sealed record Key(double At, Dictionary<string, string> Words)
    {
        public float Number(string name, float other) => Words.TryGetValue(name, out string? text) ? float.Parse(text, CultureInfo.InvariantCulture) : other;
        public float[]? Three(string name) => Words.TryGetValue(name, out string? text) ? [.. text.Split(',').Select(t => float.Parse(t, CultureInfo.InvariantCulture))] : null;
    }

    private sealed record Shot(string Name, Dictionary<string, string> Words, List<Key> Keys)
    {
        public string? Of(string name) => Words.GetValueOrDefault(name);
        public float Number(string name, float other) => Of(name) is { } text ? float.Parse(text, CultureInfo.InvariantCulture) : other;
    }

    private static string? Option(string name) => OS.GetCmdlineUserArgs().FirstOrDefault(a => a.StartsWith($"--{name}="))?[(name.Length + 3)..];
    private static bool Has(string name) => OS.GetCmdlineUserArgs().Contains("--" + name);

    public override async void _Ready()
    {
        int code = 0;
        try { await Run(); }
        catch (Exception problem) { GD.PrintErr(problem); code = 1; }
        if (Has("ears")) { Beside.Quit(GetTree(), code); return; } // the file of the sound is closed by the engine
        System.Environment.Exit(code);
    }

    private static List<Shot> Read(string path)
    {
        var shots = new List<Shot>();
        foreach (string[] line in File.ReadAllLines(path).Select(l => l.Split('#')[0].Split(' ', StringSplitOptions.RemoveEmptyEntries)).Where(l => l.Length > 1))
        {
            Dictionary<string, string> words = line.Skip(2).Select(w => w.Split('=', 2)).ToDictionary(w => w[0], w => w.Length > 1 ? w[1] : "");
            if (line[0] == "shot") shots.Add(new(line[1], words, []));
            else shots[^1].Keys.Add(new(double.Parse(line[1], CultureInfo.InvariantCulture), words));
        }
        return shots;
    }

    private async Task Run()
    {
        string tape = Option("tape")!, id = Path.GetFileNameWithoutExtension(tape);
        (ReplayHead head, Tape match) = FilmStrip.Read(tape);
        GetViewport().Disable3D = true;
        if (Option("list") is { } list)
        {
            foreach (string one in list.Split(';'))
            {
                float[] at = [.. one.Split(',').Select(t => float.Parse(t, CultureInfo.InvariantCulture))];
                using Showing show = Near(head, match, (int)at[0] - 4);
                (MatchState state, Projector projector) = await show.Timeline.Reach((int)at[0] - 4);
                Battle battle = main.WatchForPhotos(state, show, projector);
                battle.RunTo(at[0]);
                List(battle, at);
                main.EndForPhotos();
                await Frame();
            }
            return;
        }
        string[]? only = Option("only")?.Split(',');
        foreach (Shot shot in Read(Option("plan")!).Where(s => s.Of("tape") == id && (only == null || only.Contains(s.Name))).OrderBy(s => s.Number("tick", 0)))
        {
            using Showing show = Near(head, match, (int)(shot.Number("tick", 0) - shot.Number("lead", 6) * Tide.TicksPerSecond));
            await Film(show, shot);
        }
    }

    /// <summary>The match from the last minute before a tick on, when the states of TrailerCheck lie beside the tape.</summary>
    private static Showing Near(ReplayHead head, Tape tape, int tick)
    {
        string folder = Option("tape")! + ".states";
        int best = Directory.Exists(folder) ? Directory.GetFiles(folder).Select(f => Path.GetFileName(f).ToInt()).Where(t => t <= tick).DefaultIfEmpty(-1).Max() : -1;
        if (best < 0) return new Showing(head, tape);
        using var zip = new System.IO.Compression.DeflateStream(File.OpenRead($"{folder}/{best}"), System.IO.Compression.CompressionMode.Decompress);
        using var whole = new MemoryStream();
        zip.CopyTo(whole);
        return new Showing(head, tape, from: whole.ToArray());
    }

    private async Task Film(Showing show, Shot shot)
    {
        var clock = System.Diagnostics.Stopwatch.StartNew();
        double rate = Option("rate")?.ToFloat() ?? 24, tick = shot.Number("tick", 0), seconds = shot.Number("seconds", 4);
        int every = Math.Max(1, Option("every")?.ToInt() ?? 1), many = (int)Math.Round(seconds * rate), first = Option("first")?.ToInt() ?? 0;
        if (Option("stop")?.ToInt() is { } stop) many = Math.Min(many, stop); // only the first pictures, to see how long they take
        bool ears = Has("ears");
        float lead = shot.Number("lead", 6); // seconds of the match that are played before, for smoke and foam
        (MatchState state, Projector projector) = await show.Timeline.Reach(Math.Max(0, (int)(tick - lead * Tide.TicksPerSecond)));
        Battle battle = main.WatchForPhotos(state, show, projector);
        battle.HideHud();
        show.Timeline.Dispose(); // what comes later in the match is not needed
        var eye = new PhotoEye { Pace = 0 };
        battle.LookAt(new Vector2(500, 500));
        // The units that the camera follows, and the way of each: smoothed, or the camera would shake with every turn.
        battle.RunTo(Math.Max(0, tick - lead * Tide.TicksPerSecond) + 1);
        var held = new Dictionary<string, (int Unit, Vector3 Place)>();
        foreach (Key key in shot.Keys)
            foreach (string word in new[] { "of", "see" })
                if (key.Words.TryGetValue(word, out string? who) && !held.ContainsKey(who)) held[who] = Find(battle, who);
        battle.BeginPhoto(eye);
        if (shot.Of("hour") is { } hour) battle.PhotoHour(hour.ToFloat());
        if (shot.Of("weather") is { } sky) battle.PhotoWeather(Enum.Parse<WeatherKind>(sky));
        battle.PhotoLook(PhotoLooks.Cube((int)shot.Number("look", 0)));
        double start = tick;
        var places = new Dictionary<(Key, string), Vector3>();
        Aim(0, 0);
        await Frame();
        // What was before: a few steps a second would be enough for the rules, but smoke wants small ones.
        for (double t = battle.TickNow; t < start; t += 1) { battle.RunTo(t); Aim(0, 1f / 20); }
        battle.RunTo(start);
        Aim(0, 1);
        for (int n = 0; n < 4; n++) await Frame();
        string to = $"{folder}/{shot.Name}";
        if (!ears) DirAccess.MakeDirRecursiveAbsolute(to);
        System.Runtime.GCSettings.LargeObjectHeapCompactionMode = System.Runtime.GCLargeObjectHeapCompactionMode.CompactOnce;
        GC.Collect(2, GCCollectionMode.Aggressive, true, true); // two of these programs have to fit beside each other
        GD.Print($"{shot.Name}: ready after {clock.Elapsed.TotalSeconds:F0} s, {many} pictures from tick {start}, water {battle.WaterLevel:F2}, {GC.GetTotalMemory(false) / 1e6:F0} MB of {GC.GetGCMemoryInfo().TotalCommittedBytes / 1e6:F0} in use");
        // Only what the world itself sounds like: music, speech and signals belong to the player, and the trailer has its own.
        if (ears) for (int bus = 1; bus < AudioServer.BusCount; bus++) if (!(AudioServer.GetBusName(bus) is "Effects" or "Sea" or "World" or "Ambience")) AudioServer.SetBusMute(bus, true); // no text
        if (ears) GD.Print($"ears {shot.Name} {Engine.GetProcessFrames()} {many}"); // no text. The picture of the film with which its sound begins
        double plays = 0;
        for (int n = 0; n < many; n++)
        {
            double at = n / rate;
            long begun = System.Diagnostics.Stopwatch.GetTimestamp();
            battle.RunTo(TickAt(shot, at));
            plays += System.Diagnostics.Stopwatch.GetElapsedTime(begun).TotalSeconds;
            Aim(at, (float)(1 / rate));
            bool wanted = !ears && n >= first && (n - first) % every == 0;
            if (Has("times")) GD.Print($"  {n} {clock.Elapsed.TotalSeconds:F1}"); // no text
            if (wanted && File.Exists($"{to}/{n:D4}.jpg")) wanted = false; // a run that was stopped goes on where it was
            // What is not wanted is an empty picture. Without any picture the engine would gather all changes of the scene, and get slower and larger.
            GetViewport().Disable3D = !wanted;
            RenderingServer.RenderLoopEnabled = true;
            if (!wanted) { await Frame(); continue; }
            // The picture is drawn at the end of this frame, with what stands there now.
            await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw);
            using Image picture = GetViewport().GetTexture().GetImage();
            picture.SaveJpg($"{to}/{n:D4}.jpg", 0.97f);
        }
        GetViewport().Disable3D = true;
        GD.Print($"{shot.Name}: done after {clock.Elapsed.TotalSeconds:F0} s, of which the match took {plays:F0} s");
        battle.EndPhoto();
        main.EndForPhotos();
        await Frame();

        void Aim(double at, float delta)
        {
            Follow(delta);
            int k = Math.Max(0, shot.Keys.FindLastIndex(key => key.At <= at));
            Key a = shot.Keys[k], b = shot.Keys[Math.Min(k + 1, shot.Keys.Count - 1)];
            float part = b.At > a.At ? (float)Math.Clamp((at - a.At) / (b.At - a.At), 0, 1) : 0;
            part = shot.Of("ease") switch { "in" => part * part, "out" => 1 - (1 - part) * (1 - part), "both" => part * part * (3 - 2 * part), _ => part };
            (Vector3 place, Vector3 target, float lens, float tilt) from = Stand(a), next = Stand(b);
            Vector3 stand = from.place.Lerp(next.place, part), aim = from.target.Lerp(next.target, part);
            float hand = shot.Number("hand", 0.10f), far = stand.DistanceTo(aim), t = (float)at;
            // The hand of the one who holds the camera: slow and small.
            aim += new Vector3(Mathf.Sin(t * 1.3f) + 0.5f * Mathf.Sin(t * 2.9f + 1), 0.8f * Mathf.Sin(t * 1.7f + 2) + 0.4f * Mathf.Sin(t * 3.7f), Mathf.Cos(t * 1.1f)) * far * Mathf.DegToRad(hand);
            Vector3 way = (aim - stand).Normalized();
            eye.Place = stand + battle.Blow * shot.Number("shake", 0.6f);
            (eye.Yaw, eye.Pitch, eye.Tilt) = (Mathf.Atan2(-way.X, -way.Z), Mathf.Asin(Mathf.Clamp(way.Y, -1, 1)), Mathf.DegToRad(Mathf.Lerp(from.tilt, next.tilt, part)));
            // The bars of the cinema are cut off, so the lens is meant for the picture that is left.
            eye.Lens = Mathf.Lerp(from.lens, next.lens, part);
            (eye.Sharp, eye.Soft) = (aim, shot.Number("soft", 0));
            eye.Clock = at;
        }

        (Vector3, Vector3, float, float) Stand(Key key)
        {
            float lens = key.Number("lens", 30), tilt = key.Number("tilt", 0);
            Vector3 target = Vector3.Zero, place;
            if (key.Words.TryGetValue("of", out string? who))
            {
                Vector3 middle = held[who].Place;
                float round = Mathf.DegToRad(key.Number("from", 180)), far = key.Number("far", 30);
                var side = new Vector3(Mathf.Sin(round), 0, Mathf.Cos(round));
                place = middle + side * far + Vector3.Up * key.Number("high", 3);
                target = middle + Vector3.Up * key.Number("up", 1.5f) + new Vector3(side.Z, 0, -side.X) * key.Number("aside", 0);
                place.Y = Math.Max(place.Y, battle.GroundBelow(place) + 0.8f);
            }
            else place = Fixed(key, "at");
            if (key.Words.TryGetValue("see", out string? seen)) target = held[seen].Place + Vector3.Up * key.Number("up", 1.5f);
            else if (key.Words.ContainsKey("to")) target = Fixed(key, "to");
            return (place, target, lens, tilt);
        }

        // A place of the map keeps the height that it has when the shot begins, also when the sea falls.
        Vector3 Fixed(Key key, string word)
        {
            if (places.TryGetValue((key, word), out Vector3 known)) return known;
            float[] three = key.Three(word)!;
            var place = new Vector3(three[0], 0, three[1]);
            place.Y = battle.GroundBelow(place) + three[2];
            return places[(key, word)] = place;
        }

        void Follow(float delta)
        {
            foreach ((string who, (int unit, Vector3 last)) in held.ToArray())
            {
                Vector3 now = battle.PlaceOf(unit);
                if (!battle.Now.Alive[unit]) continue; // where it was last
                float near = delta <= 0 || last.DistanceTo(now) > 60 ? 1 : 1 - Mathf.Exp(-delta * shot.Number("firm", 2.5f));
                held[who] = (unit, last.Lerp(now, near));
            }
        }
    }

    /// <summary>pace=1 or pace=1,0.2@2.5,1@4: how fast the time goes, and from which second on.</summary>
    private static double TickAt(Shot shot, double at)
    {
        double tick = shot.Number("tick", 0), from = 0, pace = 1;
        foreach (string[] part in (shot.Of("pace") ?? "1").Split(',').Select(p => p.Split('@')))
        {
            double next = part.Length > 1 ? double.Parse(part[1], CultureInfo.InvariantCulture) : 0;
            if (next > at) break;
            tick += (next - from) * pace * Tide.TicksPerSecond;
            (from, pace) = (next, double.Parse(part[0], CultureInfo.InvariantCulture));
        }
        return tick + (at - from) * pace * Tide.TicksPerSecond;
    }

    private static (int, Vector3) Find(Battle battle, string who)
    {
        string[] parts = who.Split('@');
        float[] at = [.. parts[1].Split(',').Select(t => float.Parse(t, CultureInfo.InvariantCulture))];
        Snapshot now = battle.Now;
        int unit = Enumerable.Range(0, now.Count).Where(i => now.Alive[i] && (parts[0] == "any" || battle.Match.World.Types[now.Type[i]].Id == parts[0])).DefaultIfEmpty(-1)
            .MinBy(i => i < 0 ? 0 : new Vector2(now.Place[i].X - at[0], now.Place[i].Z - at[1]).Length());
        if (unit < 0) throw new InvalidOperationException($"There is no {parts[0]}");
        GD.Print($"  {who} is number {unit} at {battle.PlaceOf(unit)}");
        return (unit, battle.PlaceOf(unit));
    }

    private static void List(Battle battle, float[] at)
    {
        Snapshot now = battle.Now;
        GD.Print($"-- tick {now.Tick}, water {battle.WaterLevel:F1} m, ground {battle.GroundBelow(new Vector3(at[1], 0, at[2])):F1}");
        foreach (int i in Enumerable.Range(0, now.Count).Where(i => now.Alive[i] && now.Within[i] < 0 && new Vector2(now.Place[i].X - at[1], now.Place[i].Z - at[2]).Length() < at[3]).OrderBy(i => now.Player[i]).ThenBy(i => now.Kind[i]).ThenBy(i => now.Type[i]))
            GD.Print($"  {battle.Match.World.Types[now.Type[i]].Id}/{now.Player[i]} {now.Place[i].X:F0},{now.Place[i].Z:F0} y{now.Place[i].Y:F0} faces {Mathf.RadToDeg(now.Heading[i]):F0}{(now.Moving[i] ? " moves" : "")}{(now.Aim[i] >= 0 ? " fires" : "")}");
    }

    private async Task Frame() => await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
}

public partial class Battle
{
    /// <summary>How far a great blow moves the camera now, for the trailer.</summary>
    internal Vector3 Blow => Shaking;
}
