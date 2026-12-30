using Godot;
using TidebreakWars.Rules;
using TidebreakWars.Saves;

namespace TidebreakWars.Game;

// --only=photo: the photo mode in a match, from its menu and in a replay, with mouse, keys and controller. Above all: afterwards everything is as it was.
public partial class SelfTest
{
    private async Task CheckPhoto()
    {
        SampleRecord.Use();
        SampleSaves.Use(0);
        SampleReplays.Use(0);
        string folder = ProjectSettings.GlobalizePath("user://photos-test");
        if (Directory.Exists(folder)) Directory.Delete(folder, true);
        PhotoFilm.Elsewhere = folder;
        await CheckPosing();
        // Before the first tick there is no earlier moment, and a key that asks for one must not break anything.
        Battle young = main.StartMatch(MatchSetup.Duel(Seed, null, BotLevel.Medium).With("egypt", "germany"));
        young.Paused = true;
        main.BeginPhoto();
        await Frames(4);
        bool stands = main.Photo != null;
        await Tap(Key.P);
        await Tap(Key.Comma);
        await Frames(10);
        Check("the photo mode before the first tick bears every key", stands && young.Now.Tick <= 1 && main.Photo is { } early && early.Moments.First <= early.Moments.Last, $"{stands}, tick {young.Now.Tick}, {main.Photo?.Moments}");
        await Tap(Key.Escape);
        await Frames(10);
        Battle battle = main.StartMatch(MatchSetup.Duel(Seed, null, BotLevel.Medium).With("egypt", "germany"));
        await Frames(4);
        HideWorld(battle);
        await Tap(Key.Q);
        battle.LookAt(Flat(battle.VentPlace(0)));
        await Frames(4);
        await Click(battle.Camera.UnprojectPosition(battle.VentPlace(0)), MouseButton.Right);
        for (int n = 0; n < 4; n++) await Tap(Key.Period);
        var places = new Dictionary<int, Vector3[]>();
        while (battle.Now.Tick < 900) await Note();
        for (int n = 0; n < 4; n++) await Tap(Key.Comma);
        battle.LookAt(Flat(battle.Now.Place[0]));
        battle.Zoom(0.8f);
        for (int n = 0; n < 60; n++) await Note();

        // ---- In ----

        await Tap(Key.P, ctrl: true);
        PhotoMode photo = main.Photo!;
        Check("a key opens the photo mode", photo != null);
        if (photo == null) return;
        (Transform3D Camera, Vector3 Focus, float Zoom, float Yaw, float Lens) before = Look();
        await battle.Rest();
        (int tick, ulong print, int orders) = (battle.Match.World.Tick, battle.Match.Fingerprint(), battle.Match.Log.Count);
        await Frames(20);
        Check("the panels are away and the match stands still", main.Hud!.Modulate.A < 0.01f && battle.Match.World.Tick == tick && battle.Paused);
        Check("the camera stands where the player looked", photo.Eye.Place.DistanceTo(before.Camera.Origin) < 0.01f && photo.RowShown);
        await ShootPhoto("photo-row");

        // ---- The camera ----

        Vector3 from = photo.Eye.Place;
        Hold(Key.W, true); await Frames(20); Hold(Key.W, false); await Frames(8);
        Check("W flies ahead", (photo.Eye.Place - from).Dot(new Basis(Vector3.Up, photo.Eye.Yaw) * Vector3.Forward) > 5, $"{photo.Eye.Place - from}");
        Check("a selected army did not hear the key", battle.Match.Log.Count == orders && battle.OrdersGiven == battle.OrdersGiven);
        Hold(Key.Q, true); await Frames(160); Hold(Key.Q, false); await Frames(4);
        float high = photo.Eye.Place.Y - battle.GroundBelow(photo.Eye.Place);
        Check("down it goes to the height of the eyes of a soldier, and no further", high is > 1 and < 6, $"{high:F2} m");
        int low = 0, dived = 0;
        var luck = new Random(4);
        for (int n = 0; n < 400; n++)
        {
            Vector3 to = photo.Eye.Place + new Vector3(luck.NextSingle() - 0.5f, (luck.NextSingle() - 0.75f) * 0.3f, luck.NextSingle() - 0.5f) * 160, at = battle.PhotoStep(photo.Eye.Place, to);
            // Where the sea is deep enough the camera may go down to just over its floor: docs/under-sea.md. Everywhere else it stays above both.
            float bed = battle.FloorBelow(at with { Y = -99 });
            bool deep = battle.WaterLevel - bed > 1.8f;
            if (at.Y < (deep ? bed + 0.7f : battle.GroundBelow(at) + 1)) low++;
            if (at.Y < battle.WaterLevel) dived++;
            photo.Pose(at, photo.Eye.Yaw, photo.Eye.Pitch);
        }
        Check("400 wild flights never end in the ground or in shallow water, and some go under the sea", low == 0 && dived > 0, $"{low}, {dived}");
        int inside = 0, tried = 0;
        for (int i = 0; i < battle.Now.Count; i++)
        {
            if (!battle.Now.Alive[i]) continue;
            (Vector3 middle, Vector3 half, float turn) = battle.PhotoBox(i);
            foreach (Vector3 side in (ReadOnlySpan<Vector3>)[new(30, 4, 0), new(-30, 9, 3), new(2, 6, 30)])
            {
                tried++;
                Vector3 at = battle.PhotoStep(battle.PhotoStep(middle + side, middle + side + Vector3.Up * 0.1f), middle), off = new Basis(Vector3.Up, -turn) * (at - middle);
                if (Math.Abs(off.X) < half.X && Math.Abs(off.Y) < half.Y && Math.Abs(off.Z) < half.Z) inside++;
            }
        }
        Check("it never comes into a unit", inside == 0 && tried > 20, $"{inside} of {tried}");
        // Away from the edge of the map: there the way around ends, as at a wall.
        Vector3 stand = before.Camera.Origin with { X = Math.Max(before.Camera.Origin.X, 100), Z = Math.Max(before.Camera.Origin.Z, 100) };
        photo.Pose(stand, before.Yaw, -0.8f);
        await Frames(3);
        float yaw = photo.Eye.Yaw;
        await Drag(new Vector2(900, 400), new Vector2(1100, 420), MouseButton.Right);
        Check("the right button turns the head", Math.Abs(photo.Eye.Yaw - yaw) > 0.1f && photo.Eye.Place.DistanceTo(stand) < 0.01f, $"{photo.Eye.Yaw - yaw:F2}");
        from = photo.Eye.Place;
        await Drag(new Vector2(960, 540), new Vector2(1100, 540), MouseButton.Left);
        Check("the left one goes around", photo.Eye.Place.DistanceTo(from) > 3, $"{photo.Eye.Place.DistanceTo(from):F1} m");
        from = photo.Eye.Place;
        await Click(new Vector2(960, 540), MouseButton.WheelUp);
        await Frames(10);
        Check("the wheel goes nearer", photo.Eye.Place.DistanceTo(from) > 2, $"{photo.Eye.Place.DistanceTo(from):F1} m");

        photo.Pose(before.Camera.Origin, before.Yaw, -0.8f);

        // ---- The signs ----

        await Turned(PhotoMode.Sign.Lens, 0.8f);
        Check("the lens gets longer", photo.Eye.Lens < 25, $"{photo.Eye.Lens}");
        await Turned(PhotoMode.Sign.Hour, 0.97f);
        await Frames(3);
        Check("the hour turns the light", photo.Hour > 21 && battle.Night is { Dark: > 0.9f }, $"{photo.Hour} {battle.Night?.Dark}");
        await ShootPhoto("photo-night");
        await Sign(PhotoMode.Sign.Weather);
        await Click(photo.Choices[3].GetCenter(), MouseButton.Left);
        await Frames(3);
        Check("it rains", photo.Weather == WeatherKind.Rain && battle.Weather.Now is { Kind: WeatherKind.Rain, Strength: > 0.9f }, $"{battle.Weather.Now}");
        await Sign(PhotoMode.Sign.Look);
        await Frames(12);
        await ShootPhoto("photo-looks");
        await Click(photo.Choices[5].GetCenter(), MouseButton.Left);
        Check("a look is chosen", photo.LookNow == 5);
        await Turned(PhotoMode.Sign.Edges, 0.7f);
        await Sign(PhotoMode.Sign.Bars);
        Check("edges and bars", photo.Edges > 0.6f && photo.Bars);
        await Turned(PhotoMode.Sign.Tilt, 0.7f);
        Check("the horizon tips", photo.Eye.Tilt > 0.1f);
        await Click(photo.Signs[PhotoMode.Sign.Tilt].GetCenter(), MouseButton.Right);
        Check("a right-click puts it back", photo.Eye.Tilt == 0);

        // ---- The picture ----

        await Tap(Key.Space);
        await Done(() => photo.LastFile != null);
        using (Image one = Image.LoadFromFile(photo.LastFile!)) Check("the picture is as large as the screen", one != null && one.GetSize() == GetWindow().Size && Path.GetDirectoryName(photo.LastFile) == folder, photo.LastFile ?? "none");
        string first = photo.LastFile!;
        await Sign(PhotoMode.Sign.Large);
        await Until(() => !PhotoFilm.AtWork, 60);
        await Sign(PhotoMode.Sign.Shoot);
        await Done(() => photo.LastFile != null && photo.LastFile != first);
        using (Image two = Image.LoadFromFile(photo.LastFile!)) Check("or twice as large", two != null && two.GetSize() == GetWindow().Size * 2);
        Check("no picture takes the place of another, and nothing half is left", Directory.GetFiles(folder).Length == 2 && Directory.GetFiles(folder, "*.png").Length == 2);
        string? opened = null;
        PhotoMode.InsteadOfFolder = file => opened = file;
        await Until(() => photo.Copy.HasArea(), 60);
        await ShootPhoto("photo-copy");
        await Click(photo.Copy.GetCenter(), MouseButton.Left);
        Check("a click on the small copy opens the folder", opened == photo.LastFile, $"{opened}");
        PhotoFilm.Elsewhere = Path.Combine(first, "nowhere"); // a file is no folder
        string? last = photo.LastFile;
        await Tap(Key.Space);
        await Done(() => photo.LastFile != last);
        Check("when it cannot be saved the game goes on and says so", photo.LastFile == null && main.Photo == photo);
        PhotoFilm.Elsewhere = folder;

        // ---- Time ----

        await Done(() => photo.Moments.Reached >= photo.Moments.Last - 1);
        await Tap(Key.Comma);
        await Done(() => !photo.Busy && photo.Battle != battle);
        Battle past = photo.Battle;
        HideWorld(past);
        Check("a second earlier is another battle, and the match waits outside", past != battle && !battle.IsInsideTree() && Math.Abs(past.TickNow - (tick - 1 - 20)) < 3, $"{past.TickNow} {tick}");
        Check("nothing is seen that the player did not see", past.Now.Open == battle.Now.Open && Enumerable.Range(0, past.Now.Count).Where(i => past.Now.Alive[i] && past.Now.Team[i] != battle.Side).All(i => places.TryGetValue(past.Now.Tick, out Vector3[]? then) ? i < then.Length && then[i] != Vector3.Zero : true));
        Check("everybody is where he was", places.TryGetValue(past.Now.Tick, out Vector3[]? was) && Enumerable.Range(0, Math.Min(was.Length, past.Now.Count)).All(i => PlaceIn(past, i).DistanceTo(was[i]) < 0.01f), was == null ? $"tick {past.Now.Tick} was not noted: {string.Join(" ", places.Keys.Where(t => Math.Abs(t - past.Now.Tick) < 6))}" : $"tick {past.Now.Tick}: {string.Join(" ", Enumerable.Range(0, Math.Min(was.Length, past.Now.Count)).Where(i => PlaceIn(past, i).DistanceTo(was[i]) >= 0.01f).Select(i => $"{i} {PlaceIn(past, i)} {was[i]}"))}");
        Check("hour, weather and look are the same there", past.Night is { Dark: > 0.9f } && WeatherView.Forced?.Kind == WeatherKind.Rain && past.Camera.Current && past.Photo == photo.Eye);
        double since = past.TickNow;
        await Tap(Key.Period);
        Check("a little on", photo.Battle == past && past.TickNow - since is > 1.5 and < 3, $"{past.TickNow - since}");
        await ShootPhoto("photo-before");
        since = past.TickNow;
        await Tap(Key.P);
        await Frames(20);
        Check("slowly on", past.TickNow > since + 1 && past.TickNow < since + 8, $"{past.TickNow - since}");
        await Until(() => photo.Eye.Pace == 0, 2000);
        Check("it stands still at the moment of the match, and never sees what comes", past.TickNow <= tick && past.TickNow > tick - 3, $"{past.TickNow} {tick}");
        await Tap(Key.Comma);
        await Done(() => !photo.Busy);

        await Tap(Key.Comma);
        await Done(() => !photo.Busy);
        Check("another step takes the ground of the one before", photo.Battle != past && photo.Battle.GetChildren().OfType<Terrain>().Count() == 1);
        photo.Eye.Lens = 14;
        await Frames(2);
        Check("a long lens has fine trees and fine units", Scenery.Told > 2 && UnitModels.Close);

        // ---- Out ----

        await Tap(Key.Escape);
        await Frames(1);
        Check("trees and units are as in the match again, though the lens was turned in an earlier moment", Scenery.Told == 1 && !UnitModels.Close);
        Check("Esc leads back", main.Photo == null && main.GetChildren().OfType<Battle>().Count(b => !b.IsQueuedForDeletion()) == 1 && battle.IsInsideTree());
        HideWorld(battle);
        var after = Look();
        Check("the view is exactly as before", after == before, $"{after} {before}");
        Check("the match has not moved", battle.Match.World.Tick <= tick + 3 && battle.Match.Log.Count == orders, $"{battle.Match.World.Tick} {tick}");
        Check("hour and weather are those of the match", NightView.Held == null && WeatherView.Forced == null && battle.Night == null && battle.Photo == null && !battle.Paused);
        await Frames(20);
        Check("the panels are back", main.Hud!.Modulate.A > 0.99f && main.Hud.Visible && !battle.HudHidden);
        await ShootPhoto("photo-after");
        await Until(() => battle.Match.World.Tick > tick + 300, 1200);
        await battle.Rest();
        Tape tape = battle.PhotoTape().Tape;
        (MatchState twin, Projector plays) = Projector.Begin(tape);
        while (twin.Match.World.Tick < tape.Ticks) plays.Step(twin.Match);
        Check("the match has the fingerprint of one without a photo mode", twin.Match.Fingerprint() == tape.Last && print != tape.Last);
        Check("the sounds are as loud as before", !AudioServer.IsBusMute(AudioServer.GetBusIndex("Effects")) && !AudioServer.IsBusMute(AudioServer.GetBusIndex("Voices")) && Input.MouseMode == Input.MouseModeEnum.Visible);

        // ---- From the menu ----

        await Tap(Key.Escape);
        await Frames(3);
        Shoot("photo-pause");
        await Click(Find<Button>(main).Single(b => b.Name == "Photo").GetGlobalRect().GetCenter(), MouseButton.Left);
        await Frames(3);
        Check("the sign in the pause menu opens it", main.Photo != null && !main.HasScreen);
        await Tap(Key.Escape);
        await Frames(3);
        Check("and Esc leads back to the menu", main.Photo == null && main.HasScreen && battle.Paused);
        await Tap(Key.Escape);
        await Frames(3);

        // ---- A controller, and Arabic ----

        await Tap(Key.F10);
        photo = main.Photo!;
        from = photo.Eye.Place;
        yaw = photo.Eye.Yaw;
        await PadTap(JoyButton.A); // the first press only takes it into the hands
        PadStick(false, new Vector2(0, -1)); await Frames(20); PadStick(false, Vector2.Zero);
        PadStick(true, new Vector2(1, 0)); await Frames(10); PadStick(true, Vector2.Zero);
        await Frames(4);
        Check("the sticks fly and look", photo.Eye.Place.DistanceTo(from) > 3 && Math.Abs(photo.Eye.Yaw - yaw) > 0.05f, $"{photo.Eye.Place.DistanceTo(from):F1} {photo.Eye.Yaw - yaw:F2}");
        await PadTap(JoyButton.DpadRight);
        await PadTap(JoyButton.DpadRight);
        await PadTap(JoyButton.DpadRight);
        await PadTap(JoyButton.DpadUp);
        Check("the cross goes along the signs and turns them", photo.Open != null && (photo.Eye.Soft > 0.01f || photo.Eye.Tilt != 0 || Math.Abs(photo.Eye.Lens - 40) > 0.5f), $"{photo.Open}");
        await ShootPhoto("photo-controller");
        await PadTap(JoyButton.B);
        await PadTap(JoyButton.B);
        await Frames(3);
        Check("B leads back", main.Photo == null && !battle.Paused);
        await MouseTo(new Vector2(960, 500));
        Settings.SetLanguage(Language.Find("ar")!);
        await Tap(Key.F10);
        photo = main.Photo!;
        await Sign(PhotoMode.Sign.Hour);
        await Frames(10);
        await ShootPhoto("photo-ar");
        await Tap(Key.Escape);
        Settings.SetLanguage(Language.Find("en")!);

        // ---- In a replay ----

        await Frames(3);
        await Tap(Key.Escape);
        await Leave();
        await Replays.Written;
        await Press("REPLAYS");
        await Frames(3);
        await Press("Watch");
        battle = await Begun();
        HideWorld(battle);
        for (int n = 0; n < 3; n++) await Tap(Key.Period);
        await Until(() => battle.Now.Tick > 500, 2000);
        await Click(main.Hud!.Part<ReplayBar>().PhotoBox.GetCenter(), MouseButton.Left);
        photo = main.Photo!;
        Check("the sign in the bar of a replay opens it", photo != null);
        if (photo == null) return;
        double moment = battle.TickNow;
        await Done(() => photo.Moments.Reached > moment);
        await Tap(Key.P);
        await Done(() => !photo.Busy && photo.Battle != battle);
        await Until(() => photo.Battle.TickNow > moment + 1, 60); // beside other work the first pictures of the new battle take long
        Check("slow motion runs at once in a replay", photo.Eye.Pace > 0 && photo.Battle.TickNow > moment + 1 && battle.TickNow == moment, $"{photo.Battle.TickNow} {moment}");
        // The last photo is not lost when he leaves at once.
        int files = Directory.GetFiles(folder, "*.png").Length;
        await Tap(Key.Space);
        await Tap(Key.Escape);
        await Done(() => main.Photo == null && PhotoFilm.Kept.IsCompleted);
        Check("a photo is kept when one leaves right after it", Directory.GetFiles(folder, "*.png").Length == files + 1 && Directory.GetFiles(folder, "*.part").Length == 0, $"{files}");
        await Frames(2);
        await Click(main.Hud!.Part<ReplayBar>().PhotoBox.GetCenter(), MouseButton.Left);
        photo = main.Photo!;
        moment = battle.TickNow;
        await Tap(Key.Comma);
        await Done(() => !photo.Busy && photo.Battle != battle);
        Check("back in a replay", photo.Battle != battle && photo.Battle.TickNow < moment - 15);
        await Tap(Key.Escape);
        await Frames(2);
        Check("it goes on where it was", main.Photo == null && battle.IsInsideTree() && battle.TickNow - moment is >= 0 and < 60, $"{battle.TickNow} {moment}");
        await Until(() => battle.Now.Tick > moment + 100, 900);
        Check("the replay is still the match", battle.Replay!.Timeline.Wrong == null && battle.Now.Tick > moment + 100);
        (PhotoFilm.Elsewhere, PhotoMode.InsteadOfFolder) = (null, null);

        (Transform3D, Vector3, float, float, float) Look() => battle.Photo == null ? (battle.Camera.GlobalTransform, battle.Focus, battle.WantedZoom, battle.Yaw, battle.Camera.Fov) : battle.BeforePhoto;
        static Vector3 PlaceIn(Battle battle, int i) => battle.Now.Alive[i] ? battle.Now.Place[i] : Vector3.Zero; // who is out of sight keeps his last place in the lists
        async Task Note() { await Frames(1); places[battle.Now.Tick] = [.. Enumerable.Range(0, battle.Now.Count).Select(i => PlaceIn(battle, i))]; }
        async Task Sign(PhotoMode.Sign sign)
        {
            await MouseTo(new Vector2(700, 500));
            await Frames(8);
            await Click(photo.Signs[sign].GetCenter(), MouseButton.Left);
            await Frames(2);
        }
        async Task Turned(PhotoMode.Sign sign, float part)
        {
            await Sign(sign);
            Rect2 bar = photo.SliderBar;
            await Drag(new Vector2(bar.GetCenter().X, bar.GetCenter().Y), new Vector2(bar.Position.X + bar.Size.X * part, bar.GetCenter().Y), MouseButton.Left);
        }
        async Task<Battle> Begun()
        {
            await Done(() => main.GetChildren().OfType<Battle>().Any(b => b is { Paused: false } && !b.IsQueuedForDeletion()));
            await Frames(3);
            return main.GetChildren().OfType<Battle>().Single(b => !b.IsQueuedForDeletion());
        }
        async Task ShootPhoto(string name)
        {
            if (!OS.GetCmdlineUserArgs().Any(a => a.StartsWith("--shots="))) return;
            foreach (Terrain terrain in (main.Photo?.Battle ?? battle).GetChildren().OfType<Terrain>()) terrain.Visible = true;
            (bool rests, _rests) = (_rests, false);
            RenderingServer.RenderLoopEnabled = true;
            if (main.Photo != null) photo.Stir();
            await Frames(3);
            Shoot(name);
            _rests = rests;
            HideWorld(main.Photo?.Battle ?? battle);
        }
    }

    // A match of its own, because a squad is put into it by hand and no tape knows of that.
    private async Task CheckPosing()
    {
        Battle battle = main.StartMatch(MatchSetup.Duel(Seed, null, BotLevel.Easy).With("egypt", "germany"));
        await Frames(4);
        HideWorld(battle);
        World world = battle.Match.World;
        battle.Paused = true;
        await Frames(3);
        int squad = world.Add(world.Types.Find("conscripts"), Battle.Player, world.Map.Front(0));
        battle.Paused = false;
        await Until(() => battle.Now.Count > squad && battle.Now.Alive[squad], 60);
        await Tap(Key.F10);
        PhotoMode photo = main.Photo!;
        await Frames(4);
        Vector3 who = battle.PhotoBox(squad).Middle;
        Vector3? found = battle.PhotoStand(squad, who, photo.Eye);
        Check("there is a place to stand before a squad", found != null);
        if (found is not { } stand) return;
        Vector3 way = (who - stand).Normalized();
        photo.Pose(stand, Mathf.Atan2(-way.X, -way.Z), Mathf.Asin(way.Y));
        await Frames(4);
        await Click(battle.Camera.UnprojectPosition(who), MouseButton.Left);
        await Frames(20);
        Check("a click makes it sharp", photo.Eye.Sharp.DistanceTo(who) < 6 && photo.Eye.Pace == 0, $"{photo.Eye.Sharp} {who}");
        Check("it does not pose yet", battle.Posing == 0);
        await Click(battle.Camera.UnprojectPosition(who), MouseButton.Left);
        await Frames(20);
        Check("a second click lets soldiers look at the camera", battle.Posing == 1);
        await Click(battle.Camera.UnprojectPosition(who), MouseButton.Left);
        await Frames(20);
        if (OS.GetCmdlineUserArgs().Any(a => a.StartsWith("--shots=")))
        {
            foreach (Terrain terrain in battle.GetChildren().OfType<Terrain>()) terrain.Visible = true;
            RenderingServer.RenderLoopEnabled = true;
            await Frames(3);
            Shoot("photo-soldiers");
            HideWorld(battle);
        }
        // They salute, cheer, and go on.
        await Click(battle.Camera.UnprojectPosition(who), MouseButton.Left);
        await Frames(20);
        await Click(battle.Camera.UnprojectPosition(who), MouseButton.Left);
        await Frames(20);
        Check("after a salute and a cheer they go on", battle.Posing == 0 && main.Photo == photo, $"{battle.Posing}");
        await Tap(Key.Escape);
        await Frames(3);
        await Tap(Key.Escape);
        await Leave();
    }
}
