using System.Reflection;
using Godot;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

/// <summary>
/// Development only: the same pictures of every unit and building, from the same places, with the same light. tools/inspect.sh puts them on sheets.
/// --inspect=FOLDER --who=ID,ID,... --ground=grass|sand|snow. On grass each piece is taken from the front, from behind, from 205 m, at rest and 4 seconds
/// later, on its way, while it fires, half broken and at night; on sand and on snow once. What does not fire is seen falling in place of the shot,
/// and what does not move while it is put up. --still=yes: only how it stands there, and two looks from very near. See docs/long-run/inspection.md.
/// </summary>
public partial class Inspect(Main main, string folder) : Node
{
    public const float Near = 15, High = 205;
    private const int Fps = 30;
    private static readonly Dictionary<string, string> Coasts = new() { ["grass"] = "Storm Coast", ["sand"] = "Salt Coast", ["snow"] = "White Sea" }; // no text
    private static string Option(string name, string normal) => OS.GetCmdlineUserArgs().FirstOrDefault(a => a.StartsWith($"--{name}="))?[(name.Length + 3)..] ?? normal;

    private Battle _battle = null!;
    /// <summary>What the camera looks at, from how far, from where (0 is south) and how steep, in radians, and the angle of the lens in degrees. Far 0: as in a match.</summary>
    private (Func<Vector3> At, float Far, float Yaw, float Steep, float Fov)? _eye;
    private World World => _battle.Match.World;

    public override async void _Ready()
    {
        try { await Run(); }
        catch (Exception problem) { GD.PrintErr(problem); }
        Beside.Quit(GetTree());
    }

    /// <summary>The battle asks for this before it draws, so that it chooses its shapes for this camera.</summary>
    private void Hold()
    {
        if (_eye is not { } eye) return;
        _battle.HideRings();
        Vector3 at = eye.At(), from = at + new Vector3(0, eye.Far * Mathf.Sin(eye.Steep), eye.Far * Mathf.Cos(eye.Steep)).Rotated(Vector3.Up, eye.Yaw);
        from.Y = Math.Max(from.Y, Math.Max(_battle.Ground.Land.HeightAt(from.X, from.Z), _battle.Match.World.Map.Clock.Level(World.Tick) / 1000f) + 1.2f);
        _battle.LookFrom(new Vector2(at.X, at.Z), 40, 0);
        _battle.Camera.LookAtFromPosition(from, at);
        if (_bareFar > 0) _battle.Camera.Far = _bareFar;
    }

    /// <summary>From 205 m: what flies stands in the middle too, and not above it.</summary>
    public override void _Process(double delta)
    {
        if (_eye is not { Far: 0 } eye) return;
        Vector3 at = eye.At(), way = -_battle.Camera.GlobalBasis.Z;
        if (way.Y < -0.2f) at += way * (at.Y / -way.Y);
        _battle.LookFrom(new Vector2(at.X, at.Z), _height, 0);
    }

    private float _height = High;
    private async Task Frame() => await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
    private async Task Wait(float seconds) { for (int n = 0; n < seconds * Fps; n++) await Frame(); }

    /// <summary>Only these pictures are drawn, and the clock stands still for them.</summary>
    private async Task Take(string name)
    {
        if (_wanted is { } only && !only.Contains(name.EndsWith("-bare") ? name[..^5] : name)) return;
        GetViewport().Disable3D = false;
        _battle.Paused = true;
        // What is drawn for the first time stays away until the engine has made its shader, beside the game. So this waits until nothing new comes.
        long made = Shaders();
        await Frame();
        for (bool more = _fresh; more || made != Shaders(); more = false) { made = Shaders(); OS.DelayMsec(300); await Frame(); }
        _fresh = false;
        GetViewport().GetTexture().GetImage().SavePng($"{folder}/{name}.png");
        _battle.Paused = false;
        GetViewport().Disable3D = true;
    }

    private bool _fresh;
    /// <summary>--take=FILE: only these pictures, a line for each piece with its name and what is wanted: halberd front shot-2. Of 22 pictures one or two are enough to look at one mistake again.</summary>
    private readonly HashSet<string>? _wanted = Option("take", "") is { Length: > 0 } list ? [.. File.ReadAllLines(list).Select(l => l.Split(' ', StringSplitOptions.RemoveEmptyEntries)).SelectMany(w => w.Skip(1).Select(k => $"{w[0]}-{k}"))] : null;
    private static long Shaders() => new[] { RenderingServer.RenderingInfo.PipelineCompilationsMesh, RenderingServer.RenderingInfo.PipelineCompilationsSurface, RenderingServer.RenderingInfo.PipelineCompilationsDraw, RenderingServer.RenderingInfo.PipelineCompilationsSpecialization }.Sum(i => (long)RenderingServer.GetRenderingInfo(i));

    /// <summary>An open place in the light, far from trees, houses and what glows, as even as possible, and as green, white or yellow as the ground is asked for.</summary>
    private Vector2 Open(string ground)
    {
        foreach (int around in new[] { 30, 22, 14, 10, 7 }) for (int reach = 6; reach > 0; reach--) if (Open(ground, reach, around) is { } place) { GD.Print($"inspect: free for {reach * 8} m, even for {around} m"); return place; }
        throw new InvalidOperationException("no open place");
    }

    /// <param name="reach">How many squares of 8 m stay free.</param>
    /// <param name="around">How many m have to be dry and passable.</param>
    private Vector2? Open(string ground, int reach, int around)
    {
        Map map = World.Map;
        Landscape land = _battle.Ground.Land;
        Image colours = land.ColourPicture().GetImage();
        if (colours.IsCompressed()) colours.Decompress();
        const int step = 8; // m
        int wide = map.Wide * 2 / step, high = map.High * 2 / step;
        var full = new bool[wide * high];
        void Fill(float x, float z, int far)
        {
            for (int dz = -far; dz <= far; dz++)
                for (int dx = -far; dx <= far; dx++)
                    if ((int)(x / step) + dx is >= 0 and var a && a < wide && (int)(z / step) + dz is >= 0 and var b && b < high) full[a + b * wide] = true;
        }
        foreach (Landscape.Thing thing in land.Things) Fill(thing.X, thing.Z, Planting.IsSmall(thing) ? 1 : reach);
        foreach (Planting.Group group in Planting.Of(land).Groups.Where(g => !g.Small)) foreach (Planting.Plant plant in group.Plants) Fill(plant.Where.Origin.X, plant.Where.Origin.Z, reach - 1);
        // Fields, hedges, walls and fruit trees, of which the rules know nothing.
        foreach (LandPlan.Field field in land.Worked.Fields) Fill(field.Middle.X, field.Middle.Y, (int)(MathF.Sqrt(field.Area) * 0.7f / step) + 1);
        foreach (LandPlan.Put put in land.Worked.Things) Fill(put.X, put.Z, Math.Min(reach, 3));
        foreach (Landscape.Thing tree in land.Worked.Trees) Fill(tree.X, tree.Z, reach);
        foreach (GoldField gold in _battle.Match.Gold) Fill(map.CentreX(gold.Cell) / 1000f, map.CentreY(gold.Cell) / 1000f, 9);
        foreach (Vent vent in map.Vents) Fill(map.CentreX(vent.Cell) / 1000f, map.CentreY(vent.Cell) / 1000f, 9);
        foreach (Landmark mark in _battle.Match.Landmarks) Fill(map.CentreX(mark.Cell) / 1000f, map.CentreY(mark.Cell) / 1000f, 9);
        foreach (int side in (int[])[0, 1]) Fill(map.CentreX(map.Home(side, Mover.Land)) / 1000f, map.CentreY(map.Home(side, Mover.Land)) / 1000f, 14);
        (float best, Vector2 place) = (float.MaxValue, Vector2.Zero);
        for (int b = 9; b < high - 9; b++)
            for (int a = 9; a < wide - 9; a++)
            {
                if (full[a + b * wide]) continue;
                (float x, float z) = ((a + 0.5f) * step, (b + 0.5f) * step);
                int count = 0;
                (float low, float top, float fits) = (float.MaxValue, float.MinValue, 0);
                for (int dz = -around; dz <= around; dz += 6)
                    for (int dx = -around; dx <= around; dx += 6)
                    {
                        float ground_ = land.HeightAt(x + dx, z + dz);
                        (low, top) = (Math.Min(low, ground_), Math.Max(top, ground_));
                        if (!map.CanPark(Mover.Land, map.CellAt((int)((x + dx) * 1000), (int)((z + dz) * 1000)))) low = -99;
                        Color c = colours.GetPixel(Math.Clamp((int)((x + dx + Landscape.Beyond) * colours.GetWidth() / land.Wide), 0, colours.GetWidth() - 1), Math.Clamp((int)((z + dz + Landscape.Beyond) * colours.GetHeight() / land.High), 0, colours.GetHeight() - 1));
                        count++;
                        fits += ground == "grass" ? c.G - (c.R + c.B) / 2 : ground == "snow" ? Math.Min(c.R, c.B) : c.R - c.B;
                    }
                if (low < Landscape.FloodLine + 0.3f) continue; // dry at high water
                float bad = top - low - fits / count * 25;
                if (bad < best) (best, place) = (bad, new Vector2(x, z));
            }
        return best < float.MaxValue ? place : null;
    }

    private async Task Run()
    {
        if (Option("town", "") is { Length: > 0 } town) { await Town(town.ToInt()); return; }
        string ground = Option("ground", "grass");
        _battle = main.StartMatch(MatchSetup.Bases(3).With("usa", "russia") with { Map = Coasts[ground] }, open: true);
        _battle.HideHud();
        _battle.SkipTo(20); // what is placed in the very first tick has always been there
        foreach (VentModel vent in _battle.GetChildren().OfType<VentModel>()) vent.Visible = false; // their rings are for players
        GetViewport().Disable3D = true;
        // Enough power for whatever is shown, or its lamps would be out. Behind the base, where nobody sees them.
        foreach (byte player in (byte[])[0, 1])
            for (int n = 0; n < 4; n++) World.Add(World.Types.Find(player == 0 ? "fusion-plant" : "heat-plant"), player, World.Map.Home(player, Mover.Land) + (n % 2 * 20 - 10) + (n / 2 * 20 - 10) * World.Map.Width);
        Vector2 land = Open(ground), sea = Range.Place(World.Map, true, 90, 60);
        GD.Print($"inspect: {ground}, land {land}, sea {sea}, the sun {Mathf.RadToDeg(_battle.Ground.Sun.GlobalRotation.Y):F0} round and {-Mathf.RadToDeg(_battle.Ground.Sun.GlobalRotation.X):F0} up, {Time.GetTicksMsec() / 1000} s");
        foreach (string id in Option("who", "").Split(',', StringSplitOptions.RemoveEmptyEntries))
        {
            ulong began = Time.GetTicksMsec();
            try { await (Option("sail", "") != "" ? Sail(World.Types.All[World.Types.Find(id)], sea) : One(World.Types.All[World.Types.Find(id)], ground, land, sea)); }
            catch (Exception problem) { GD.PrintErr($"inspect: {id}: {problem}"); }
            GD.Print($"inspect: {id} on {ground} in {(Time.GetTicksMsec() - began) / 1000f:F1} s");
        }
    }

    private async Task One(UnitType type, string ground, Vector2 land, Vector2 sea)
    {
        Map map = World.Map;
        bool flies = type.Mover == Mover.Air, wet = type.Mover == Mover.Ship || type.OnWater, still = type.IsBuilding;
        string coat = type.Army is "nato" or "all" or "none" ? "usa" : type.Army == "soviet" ? "russia" : type.Army;
        bool red = Country.Find(coat)!.Union == Union.Soviet;
        Paint.Wear(red ? "usa" : coat, red ? coat : "russia");
        byte player = red ? (byte)1 : (byte)0;
        Vector2 place = wet ? sea : land;
        int cell = map.CellAt((int)(place.X * 1000), (int)(place.Y * 1000));
        if (type.OnVent) cell = map.Vents.MinBy(v => map.Between(v.Cell, cell))!.Cell;
        if (flies && Option("flights", "") != "" && type.NeedsPad) World.Add(World.Types.Find("airfield"), player, cell);
        int one = Put(type, player, cell);
        while (one >= _battle.Now.Count || !_battle.Now.Alive[one]) await Frame(); // before, it has no place
        Vector3 At() => _battle.PlaceOf(one);
        float size = type.IsGiant ? GiantModels.HeightOf(type.Model) * 0.8f : still ? Math.Max(type.Wide, type.Deep) * 2 : Math.Max(UnitModels.LengthOf(type), type.Figures > 1 ? 7 : 0);
        float tall = type.IsGiant ? GiantModels.HeightOf(type.Model) : still ? Portraits.TallOf(type) : UnitModels.HeightOf(type);
        float sun = Mathf.RadToDeg(_battle.Ground.Sun.GlobalRotation.Y), front = sun + 30, heads = front + 38, side = heads - 82, behind = heads - 142;
        Vector3 ahead_ = new Vector3(0, 0, 1).Rotated(Vector3.Up, Mathf.DegToRad(heads)), aside = new Vector3(0, 0, 1).Rotated(Vector3.Up, Mathf.DegToRad(heads - 90));
        (World.FaceX[one], World.FaceY[one]) = ((int)(ahead_.X * 1000), (int)(ahead_.Z * 1000));
        void See(float yaw, float steep, float wider = 1, float more = 0, float ahead = 0)
        {
            float far = size / 2 + Near + more, fov = Mathf.RadToDeg(2 * Mathf.Atan(Math.Max(size * 0.62f * 9 / 16, tall * 0.72f) * wider * (type.IsGiant ? 1.5f : still && size > 14 ? 1.25f : 1) / far));
            if (flies)
            {
                // It goes its own way, so the camera goes with it.
                float heading = Mathf.RadToDeg(_battle.Now.Heading[one]);
                (yaw, ahead_) = (yaw - heads + heading, new Vector3(0, 0, 1).Rotated(Vector3.Up, _battle.Now.Heading[one]));
            }
            Look(() => At() + ahead_ * ahead + Vector3.Up * tall * (flies ? 0 : still ? 0.4f : 0.45f), far, yaw, steep, Math.Clamp(fov, 7, 75));
        }
        int CellBy(Vector3 way) => map.CellAt((int)((At().X + way.X) * 1000), (int)((At().Z + way.Z) * 1000));
        void Look(Func<Vector3> at, float far, float yaw, float steep, float fov)
        {
            UnitModels.Close = far is > 0 and < 60; // as the photo mode has it
            _eye = (at, far, Mathf.DegToRad(yaw), Mathf.DegToRad(steep), fov);
            _battle.Camera.Fov = fov;
            _battle.Cameraman = far == 0 ? null : Hold;
            if (far == 0) _battle.LookFrom(new Vector2(at().X, at().Z), High, 0);
        }
        // So old it is in the time of the rules: on a slow computer they lag behind the pictures.
        async Task Old(float seconds) { while (World.Tick - World.Born[one] < seconds * Tide.TicksPerSecond) await Frame(); }
        async Task Shot(string name) => await Take($"{type.Id}-{name}");

        // The camera stands beside the sun, and its front points past the camera. So the light falls on what one sees, and behind it lies in the shade of the evening.
        _fresh = true;
        See(front, 12);
        await Frame();
        if (still && Option("lives", "") is { Length: > 0 } lives)
        {
            await Lives(type, one, (yaw, steep, wider) => See(yaw, steep, wider), high => { Look(At, 0, 0, 0, 40); _height = high; }, side, lives.ToInt());
            _height = High;
            await Remove(one);
            return;
        }
        if (flies && (Option("flights", "") + Option("falls", "")) != "") { await Flights(type, one, player, size, sun); await Remove(one); return; } // Inspect.Flights.cs
        if (Option("rows", "") != "") { await Rows(type, one, player, At, (yaw, steep, wider) => See(yaw, steep, wider), size, front, side, ahead_, aside, BuildingModels.SpanOf(type)); await Remove(one); return; }
        if (Option("parts", "") != "") { await Parts(type, one, player, At, See, Above, () => ahead_, size, front, heads, prey => Put(World.Types.All[World.Types.Find(prey)], (byte)(1 - player), CellBy(ahead_ * Math.Clamp(type.Guns[0].Range / 1000f * 0.9f, 3 + size / 2, 34 + size / 2)))); await Remove(one); return; }
        if (Option("eyes", "") != "") { if (still) await Old(BuildingModels.SpanOf(type) + 2); else await Wait(1.2f); await Eyes(type, one, At); await Remove(one); return; } // Inspect.Crews.cs
        if (still && ground == "grass")
        {
            await Old(BuildingModels.SpanOf(type) * 0.36f); await Shot("go-1");
            await Old(BuildingModels.SpanOf(type) * 0.66f); await Shot("go-2");
        }
        if (still) await Old(7.5f); // it stands and its dust is gone
        else await Wait(type.Dives > 0 ? 5 : 1.2f); // a submarine first goes down to where it lies
        if (ground != "grass") { await Shot(ground); await Remove(one); return; }
        await Shot("front");
        See(behind, 24); await Frame(); await Shot("behind");
        // As many points for each metre as on a screen with 1440 lines: the middle of it.
        void Above() => Look(At, 0, 0, 0, Mathf.RadToDeg(2 * Mathf.Atan(Mathf.Tan(Mathf.DegToRad(20)) * GetWindow().Size.Y / 1440f)));
        Above();
        for (int n = 0; n < 3; n++) await Frame();
        await Shot("high");
        if (Option("still", "") != "")
        {
            // Only how it stands there, with two looks from so near as nobody plays: for whoever builds it.
            Look(() => At() + Vector3.Up * tall * 0.16f + ahead_ * size * 0.16f, size * 0.24f + 9, front + 12, 14, 42); await Frame(); await Shot("close-1");
            Look(() => At() + Vector3.Up * tall * 0.16f - ahead_ * size * 0.16f, size * 0.24f + 9, behind - 10, 18, 42); await Frame(); await Shot("close-2");
            await Remove(one);
            return;
        }
        if (OS.GetCmdlineUserArgs().Contains("--few")) { await Remove(one); return; } // near and from above, for a comparison: tools/skins_sheet.py
        See(side, 14); await Frame(); await Shot("rest-1");
        await Wait(4); await Shot("rest-2");

        if (type.Guns.Length > 0)
        {
            Weapon gun = type.Guns[0];
            string prey = type.Mover == Mover.Ship || wet ? "pike" : gun.Prefers[(int)Armour.Air] > 0 && gun.Prefers[(int)Armour.Heavy] == 0 ? "boar" : gun.Prefers[(int)Armour.Infantry] > gun.Prefers[(int)Armour.Heavy] + 30 ? "conscripts" : "bulwark";
            float away = Math.Clamp(gun.Range / 1000f * 0.9f, 3 + size / 2, 34 + size / 2);
            int foe = flies ? -1 : Put(World.Types.All[World.Types.Find(prey)], (byte)(1 - player), CellBy(ahead_ * away));
            See(heads - 148, 16, flies ? Math.Max(2, 30 / size) : 1.7f, 8, flies ? away * 0.3f : Math.Min(away / 3, size * 0.45f));
            await Wait(0.6f);
            if (flies)
            {
                // A jet flies on while one waits, so its target comes last, before its nose: otherwise the missile leaves the picture backwards.
                See(heads - 148, 16, Math.Max(2, 30 / size), 8, away * 0.3f);
                foe = Put(World.Types.All[World.Types.Find(prey)], (byte)(1 - player), CellBy(ahead_ * away));
                while (foe >= _battle.Now.Count || !_battle.Now.Alive[foe]) await Frame();
                if (type.Ammo > 0) { World.Ammo[one] = type.Ammo - 1; while (_battle.Now.Ammo[one] != type.Ammo - 1) await Frame(); } // as the rules do with a shot
            }
            World.Health[foe] = World.TypeOf(foe).Health * 100;
            _battle.FireForShow(gun, one, foe);
            float age = 0;
            int part = 0;
            foreach (float moment in new[] { 0.05f, 0.13f, 0.27f, 0.5f, 1f })
            {
                for (; age < moment - 0.01f; age += 1f / Fps) await Frame();
                _fresh = part == 0;
                await Shot($"shot-{++part}");
            }
            await Remove(foe);
        }
        Above();
        World.Health[one] = type.Health * 100;
        Clean(); // the men who fell do not lie beside those who are whole again
        _battle.ForceNight(true);
        await Wait(1.5f); await Shot("night-high");
        See(front, 12); await Wait(0.5f); await Shot("night");
        _battle.ForceNight(false);
        World.Health[one] = type.Health * 42;
        See(front, 12); await Wait(2.5f); await Shot("broken");
        World.Health[one] = type.Health * 100;
        await Wait(1.5f); Clean(); // or it would still burn when it starts
        if (!still)
        {
            World.Give(new Command(player, OrderKind.Move, CellBy(ahead_ * 26 + aside * 14), -1, [World.IdOf(one)]));
            See(front, 14, 1.5f);
            for (int n = 0; n < 4 * Fps && !_battle.Now.Moving[one]; n++) await Frame();
            await Wait(0.35f); await Shot("go-1");
            await Wait(1.3f); await Shot("go-2");
        }
        if (type.Guns.Length == 0)
        {
            Vector3 last = At();
            See(front, 14, 1.4f);
            (Func<Vector3> _, float far, float yaw, float steep, float fov) = _eye!.Value;
            _eye = (() => last + Vector3.Up * tall * 0.45f, far, yaw, steep, fov);
            _battle.Wreck(one);
            float age = 0;
            int part = 0;
            foreach (float moment in new[] { 0.1f, 0.4f, 0.9f, 1.8f, 3.5f })
            {
                for (; age < moment - 0.01f; age += 1f / Fps) await Frame();
                _fresh = part == 0;
                await Shot($"fall-{++part}");
            }
        }
        await Remove(one);
    }

    private int Put(UnitType type, byte player, int cell)
    {
        int unit = World.Add(type.Index, player, cell);
        if (unit < 0) throw new InvalidOperationException($"no room for {type.Id}");
        World.Charge(unit);
        World.Give(new Command(player, OrderKind.SetStance, (int)Stance.HoldFire, -1, [World.IdOf(unit)]));
        return unit;
    }

    /// <summary>It is destroyed, so that its place is free again for the rules, and nothing of it stays to be seen.</summary>
    private async Task Remove(int unit)
    {
        _eye = null;
        _battle.Cameraman = null;
        if (World.Alive[unit]) _battle.Wreck(unit);
        for (int n = 0; n < 6; n++) { await Wait(0.4f); Clean(); } // an aircraft needs its time to come down
    }

    /// <summary>The next one finds the place as this one did: no wrecks, no fire, no craters, no tracks.</summary>
    private void Clean()
    {
        const BindingFlags inside = BindingFlags.Instance | BindingFlags.NonPublic; // no text
        static object Part(object of, string name) => of.GetType().GetField(name, inside)?.GetValue(of) ?? throw new MissingFieldException(of.GetType().Name, name);
        World.Shots.Clear();
        _battle.Ground.Trails.Clear();
        foreach (string list in new[] { "_wrecks", "_ruins", "_homing", "_lowered" }) ((System.Collections.IList)Part(_battle, list)).Clear();
        ((System.Collections.IList)Part(Part(_battle, "_units"), "_dead")).Clear();
        foreach (Breakage.Broken broken in _battle.Breaking.All.ToArray()) _battle.Breaking.Free(broken);
        // A main building burns on for a minute, and big blows leave the ground burnt.
        object great = Part(_battle, "_great");
        foreach (string list in new[] { "Next", "Fires", "Dusks" }) ((System.Collections.IList)great.GetType().GetField(list)!.GetValue(great)!).Clear();
        _battle.Strikes.Marks.Know([]);
        ((MultiMesh)Part(_battle.Strikes.Marks, "_wide")).VisibleInstanceCount = 0; // it is only told when there is something new
        object plumes = Part(_battle, "_plumes");
        ((Plumes)plumes).Forget();
        // The small chips too, which lie longer than smoke.
        foreach (FieldInfo list in typeof(Plumes).GetFields(inside).Where(f => f.FieldType == typeof(MultiMesh)))
            if (list.GetValue(plumes) is MultiMesh all) for (int n = 0; n < all.InstanceCount; n++) all.SetInstanceTransform(n, new Transform3D(Basis.FromScale(Vector3.One * 0.001f), Vector3.Down * 999));
        foreach (string ring in new[] { "_haze", "_glow" })
        {
            object puffs = Part(_battle.Smoke, ring);
            puffs.GetType().GetField("_lastEnds", inside)!.SetValue(puffs, -1.0); // it empties itself then
        }
        foreach (string list in new[] { "_craters", "_burns" }) ((System.Collections.IList)Part(_battle.Scars, list)).Clear();
    }
}
