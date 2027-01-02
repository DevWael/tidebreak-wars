using Godot;
using TidebreakWars.Conquest;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

/// <summary>
/// The coast of the conquest as a table with a living world on it: land, a sea that comes and goes, ships, weather, the light
/// of the hour and lamps at night, and on top of that whose region is whose. It only shows. CoastScreen tells it what.
/// </summary>
public sealed partial class CoastView : Node3D
{
    private static Region[] Regions => Coast.Regions;
    private static readonly Catalogue Types = Catalogue.Standard;
    private const float TankSize = 1.75f, ShipSize = 0.95f;

    private readonly CoastLand _land = CoastLand.Get();
    private readonly ShaderMaterial _ground = Paint3("coast_land"), _sea = Paint3("coast_sea");
    private readonly DirectionalLight3D _sun = new() { ShadowEnabled = true, DirectionalShadowMode = DirectionalLight3D.ShadowMode.Parallel2Splits, DirectionalShadowMaxDistance = 1400, DirectionalShadowSplit1 = 0.5f, ShadowBlur = 1.3f, ShadowNormalBias = 2.2f };
    private readonly Godot.Environment _air;
    private readonly MeshInstance3D _surface;
    private readonly UnitModels _units;
    private readonly BuildingModels _buildings;
    private readonly Flags _flags = new();
    public readonly Camera3D Camera = new() { Fov = 28, Near = 20, Far = 3000, Current = true };
    private readonly War _war;

    // What each region shows now. It can be behind the war, while the news are played.
    private readonly int[] _owner, _army;
    private readonly float[] _front = new float[Regions.Length], _lit = new float[Regions.Length], _wanted = new float[Regions.Length], _raised = new float[Regions.Length];
    private readonly Color[] _before = new Color[Regions.Length], _now = new Color[Regions.Length];
    private readonly Vector2[] _site = new Vector2[Regions.Length];
    private readonly float[] _turn = new float[Regions.Length];
    private readonly Vector2[][] _posts = new Vector2[Regions.Length][];
    private float _dim, _dimmed, _dark, _shake;
    private double _clock;
    private float Level => 0.05f + 0.85f * Mathf.Sin((float)_clock * 0.22f);

    /// <summary>How dark it shall be: 0 by day, 0.5 at dusk, 1 at night. It goes there slowly.</summary>
    public float Dark { get; set; }

    private static ShaderMaterial Paint3(string name) => new() { Shader = GD.Load<Shader>($"res://{name}.gdshader") };

    public CoastView(War war)
    {
        _war = war;
        Paint.Calm = true; // before the first colour is asked for
        (_owner, _army) = ([.. war.Posts.Select(p => p.Owner)], [.. war.Posts.Select(p => p.Army)]);
        Paint.Choose(new MatchSetup(1, [.. war.Powers.Select((p, n) => new PlayerSetup((byte)n, n == 0 ? null : BotLevel.Easy, Country: p.Country, Colour: p.Colour))], Mode: MatchMode.Bases));
        foreach (Region region in Regions) { _before[region.Number] = _now[region.Number] = Sides.Colour(_owner[region.Number]); _front[region.Number] = 0; }

        Texture2D clouds = GD.Load<Texture2D>("res://assets/terrain/clouds.webp"), foam = GD.Load<Texture2D>("res://assets/terrain/foam.webp");
        foreach (ShaderMaterial part in (ReadOnlySpan<ShaderMaterial>)[_ground, _sea])
        {
            part.SetShaderParameter("region_map", _land.Regions);
            part.SetShaderParameter("marks_map", _land.Marks);
            part.SetShaderParameter("grain", foam);
            part.SetShaderParameter("cloud_map2", clouds);
            part.SetShaderParameter("coast_size", new Vector2(Coast.Wide, Coast.High));
        }
        _ground.SetShaderParameter("height_map", _land.Heights);
        _ground.SetShaderParameter("colour_map", _land.Colours);
        _sea.SetShaderParameter("sea_map", _land.Sea);
        _sea.SetShaderParameter("foam_map", foam);
        _sea.SetShaderParameter("floes", GD.Load<Texture2D>("res://assets/terrain/floes.webp"));
        _sea.SetShaderParameter("waves", GD.Load<CompressedTexture2DArray>("res://assets/terrain/waves.webp"));

        AddChild(new MeshInstance3D { Mesh = _land.Ground, MaterialOverride = _ground });
        AddChild(_surface = new MeshInstance3D { Mesh = new PlaneMesh { Size = new Vector2(Coast.Wide, Coast.High) }, MaterialOverride = _sea, Position = new Vector3(Coast.Wide / 2f, 0, Coast.High / 2f), CastShadow = GeometryInstance3D.ShadowCastingSetting.Off });
        AddTable();
        AddChild(_sun);
        AddChild(new WorldEnvironment
        {
            Compositor = new Compositor { CompositorEffects = [_paper] },
            Environment = _air = new Godot.Environment
            {
                BackgroundMode = Godot.Environment.BGMode.Color, BackgroundColor = new Color("060a0e"), AmbientLightSource = Godot.Environment.AmbientSource.Color,
                AdjustmentEnabled = true, AdjustmentSaturation = 1.18f, AdjustmentContrast = 1.05f,
                GlowIntensity = 0.55f, GlowBloom = 0.03f, GlowHdrThreshold = 1.05f, SsaoRadius = 5, SsaoIntensity = 2, SsaoPower = 1.3f,
            },
        });
        AddThings();
        FindPlaces();
        FindSeaways();
        (string[] units, string[] buildings) = ModelsOf(war);
        (UnitModels? armies, BuildingModels? towns) = _made is { } made && made.War == war ? (made.Units, made.Buildings) : (null, null);
        if (armies != null || towns != null) _made = null; // they go with this map
        AddChild(_units = armies ?? new UnitModels(only: units, wide: true));
        AddChild(_buildings = towns ?? new BuildingModels(only: buildings, wide: true));
        AddChild(_flags);
        AddChild(Camera);
        AddStorms(clouds);
        _dark = Dark = DarkOf(war.Hour);
        Look(null, 0, true);
    }

    private static (string[] Units, string[] Buildings) ModelsOf(War war) => ([.. war.Powers.Select(p => Tank(p).Model), .. war.Powers.Select(p => Ship(p).Model)],
        [.. war.Powers.SelectMany(p => Enum.GetValues<Aid>().Select(aid => HouseOf(aid, p)?.Model).OfType<string>()), "mast-apron"]); // no text

    private static (War War, UnitModels? Units, BuildingModels? Buildings)? _made;

    /// <summary>What takes longest of this map besides the land, each by itself: the engine reads a shader when it is asked for it for the first time, and then the armies and the towns are put together. Nothing of it is seen before the map opens.</summary>
    internal static IEnumerable<Action> ShadersAhead()
    {
        foreach (string shader in (string[])["coast_land", "coast_sea", "unit", "building", "soldier", "beneath", "glass", "rotor", "night_dot", "legs", "wall", "scenery", "plant", "flag", "coast_cloud", "coast_fall", "coast_arrow"]) // no text
            yield return () => Ahead.Load<Shader>($"res://{shader}.gdshader").GetRid();
        yield return () => Beside.Run(() => Fog.Paper);
        foreach (string shader in (string[])["unit", "soldier"]) yield return () => UnitModels.SolidOf(Ahead.Load<Shader>($"res://{shader}.gdshader")).GetRid(); // no text
    }

    /// <summary>The armies and the towns themselves. Their files have to be there.</summary>
    internal static IEnumerable<Action> PartsAhead(War war)
    {
        foreach (string plant in CoastLand.Get().Things.Keys.Where(Flora.IsPlant)) yield return () => Beside.Run(() => PlantShapes.Of(plant));
        yield return () => { LetGo(); _made = (war, new UnitModels(only: ModelsOf(war).Units, wide: true), null); };
        yield return () => { if (_made is { } m && m.War == war) _made = m with { Buildings = new BuildingModels(only: ModelsOf(war).Buildings, wide: true) }; };
    }

    /// <summary>A match begins: nobody opens the map now.</summary>
    internal static void LetGo(bool now = false)
    {
        foreach (Node? one in (Node?[])[_made?.Units, _made?.Buildings]) if (one != null) { if (now) one.Free(); else one.QueueFree(); }
        _made = null;
    }

    private static readonly string[] Shared = ["res://assets/terrain/clouds.webp", "res://assets/terrain/foam.webp", "res://assets/terrain/floes.webp", "res://assets/terrain/waves.webp"];

    /// <summary>The files that the map of this war needs, without those of its plants.</summary>
    internal static string[] FilesAhead(War war)
    {
        (string[] units, string[] buildings) = ModelsOf(war);
        IEnumerable<(string, string)> marks = Regions.Select(Landmark).OfType<(string Folder, string File, float)>().Select(m => (m.Folder, m.File));
        IEnumerable<(string Folder, string File)> all = units.Select(u => ("units", u)).Concat(buildings.Select(b => ("buildings", b))).Concat(marks).Concat(Scenes.Select(s => ("scenery", s))).Distinct(); // no text
        return [.. Shared, .. all.SelectMany(a => (string[])[$"res://assets/{a.Folder}/{a.File}.glb", $"res://assets/{a.Folder}/{a.File}_colour.webp", $"res://assets/{a.Folder}/{a.File}_detail.webp"]).Where(f => ResourceLoader.Exists(f))];
    }
    // What tools/coast/land.py puts on the land, except plants.
    private static IEnumerable<string> Scenes => CoastLand.IsMade ? CoastLand.Get().Things.Keys.Where(n => !Flora.IsPlant(n)) : [];

    public static float DarkOf(DayChoice hour) => hour switch { DayChoice.Dusk => 0.42f, DayChoice.Night => 1, _ => 0 };

    public override void _EnterTree()
    {
        Video.Changed += SetQuality;
        Hdr.Changed += SetTone;
        SetTone();
        _shown = this;
        SetQuality();
        SetLight();
    }

    public override void _ExitTree()
    {
        Video.Changed -= SetQuality;
        Hdr.Changed -= SetTone;
        if (_shown != this) return; // a new map comes before the old one goes
        _shown = null;
        Paint.Calm = false;
        if (NightView.Any) return;
        PaperWhite.Dark = 0;
        foreach (string name in (ReadOnlySpan<string>)["night", "night_area"]) RenderingServer.GlobalShaderParameterSet(name, new Vector4());
        RenderingServer.GlobalShaderParameterSet("night_map", default);
    }

    private readonly PaperWhite _paper = new();
    private float _tint = 1;

    private void SetTone() => Hdr.Dress(_air, 1.05f, ref _tint, paper: _paper);

    private void SetQuality()
    {
        _air.GlowEnabled = Video.Has(Setting.Glow);
        _air.SsaoEnabled = Video.Has(Setting.Shade);
        _air.AdjustmentBrightness = Video.BrightnessScale;
        _sun.ShadowEnabled = Video.Has(Setting.Shadows);
    }

    // ---- What stands on it ----

    private static string ArmyOf(Force power) => Country.Find(power.Country)!.Union == Union.Nato ? "nato" : "soviet"; // no text
    private static UnitType Own(Force power, Role role) => Types[Types.InsteadOf(Types.Find(ArmyOf(power), role), power.Country)];
    private static UnitType Tank(Force power) => Own(power, Role.Tank);
    private static UnitType Ship(Force power) => Own(power, Role.Warship);
    private static UnitType? HouseOf(Aid aid, Force power) => aid switch { Aid.Ship => Own(power, Role.Yard), Aid.Money => Own(power, Role.OilRefinery), Aid.Aircraft => Own(power, Role.Airfield), Aid.Tanks => Own(power, Role.Factory), _ => null };

    /// <summary>What stands in a region whoever holds it: a fort, or something that looks far.</summary>
    private static (string Folder, string File, float Size)? Landmark(Region region) => region.Aid switch
    {
        Aid.Walls => region.Land switch { "snow" => ("scenery", "north-citadel", 1.0f), "delta" => ("scenery", "delta-citadel", 1.0f), _ => ("scenery", "keep", 0.8f) }, // no text
        Aid.Sight => region.Land == "isles" ? ("scenery", "lighthouse", 1.05f) : ("buildings", "radio-mast", 1.05f), // no text
        _ => null,
    };

    private void AddThings()
    {
        foreach ((string name, float[][] places) in _land.Things) Group("scenery", name, [.. places.Select(p => new Transform3D(new Basis(Vector3.Up, p[2]).Scaled(Vector3.One * p[3] * (name is "pine" or "palm" or "jungle" or "shrub" ? 1.45f : 1.15f)), new Vector3(p[0], _land.At(p[0], p[1]) - 0.15f, p[1])))]);
        foreach (Region region in Regions)
        {
            if (Landmark(region) is not { } mark) continue;
            Vector2 at = _land.Near(new Vector2(region.X, region.Y), 0, 16, p => _land.IsLevel(p, 5)) ?? new(region.X, region.Y);
            Group(mark.Folder, mark.File, [new Transform3D(new Basis(Vector3.Up, 0.5f).Scaled(Vector3.One * mark.Size), new Vector3(at.X, _land.At(at.X, at.Y) - 0.3f, at.Y))], true);
        }
    }

    private void Group(string folder, string name, Transform3D[] places, bool fine = false)
    {
        if (folder == "scenery" && Flora.IsPlant(name)) { AddChild(Scenery.Small(name, places)); return; } // no text
        Mesh[] levels = UnitModels.LoadLevels($"res://assets/{folder}/{name}.glb");
        var group = new MultiMesh { TransformFormat = MultiMesh.TransformFormatEnum.Transform3D, UseColors = true, Mesh = levels[fine ? 1 : name == "fishing-hut" ? 4 : 2], InstanceCount = places.Length };
        for (int n = 0; n < places.Length; n++) { group.SetInstanceTransform(n, places[n]); group.SetInstanceColor(n, new Color(0.9f + 0.2f * (n * 0.618f % 1), 0, 0)); }
        ShaderMaterial paint;
        if (folder == "scenery") paint = Scenery.Paint(name); // no text
        else
        {
            paint = Paint3("scenery");
            paint.SetShaderParameter("colour_map", GD.Load<Texture2D>($"res://assets/{folder}/{name}_colour.webp"));
            paint.SetShaderParameter("detail_map", GD.Load<Texture2D>($"res://assets/{folder}/{name}_detail.webp"));
        }
        AddChild(new MultiMeshInstance3D { Multimesh = group, MaterialOverride = paint });
    }

    /// <summary>The frame of the table: dark steel with an edge of brass, and what is below it.</summary>
    private void AddTable()
    {
        var steel = new StandardMaterial3D { AlbedoColor = new Color("1a2229"), Metallic = 0.6f, Roughness = 0.42f };
        var brass = new StandardMaterial3D { AlbedoColor = new Color("a07c3c"), Metallic = 0.8f, Roughness = 0.35f };
        void Box(Vector3 size, Vector3 at, Material paint) => AddChild(new MeshInstance3D { Mesh = new BoxMesh { Size = size, Material = paint }, Position = at });
        const float w = 800, h = 500, rim = 13;
        foreach (int side in (ReadOnlySpan<int>)[-1, 1])
        {
            Box(new Vector3(w + 2 * rim + 4, 16, rim), new Vector3(w / 2, -9.5f, h / 2 + side * (h / 2 + rim / 2 + 2)), steel);
            Box(new Vector3(rim, 16, h + 4), new Vector3(w / 2 + side * (w / 2 + rim / 2 + 2), -9.5f, h / 2), steel);
            Box(new Vector3(w + 5, 1.2f, 2.2f), new Vector3(w / 2, -1.4f, h / 2 + side * (h / 2 + 2.4f)), brass);
            Box(new Vector3(2.2f, 1.2f, h + 5), new Vector3(w / 2 + side * (w / 2 + 2.4f), -1.4f, h / 2), brass);
        }
        AddChild(new MeshInstance3D { Mesh = new PlaneMesh { Size = new Vector2(4000, 3000), Material = new StandardMaterial3D { AlbedoColor = new Color("0b1116"), Roughness = 0.8f } }, Position = new Vector3(w / 2, -18, h / 2) });
    }

    /// <summary>Where the building of each region stands, and its armies: in front of the town, where nothing else is.</summary>
    private void FindPlaces()
    {
        Vector2[] houses = [.. _land.Things.SelectMany(t => t.Value).Select(p => new Vector2(p[0], p[1]))];
        foreach (Region region in Regions)
        {
            var town = new Vector2(region.X, region.Y);
            (int n, Vector2 site) = (region.Number, town);
            _turn[n] = 0.45f;
            if (region.Aid == Aid.Ship)
            {
                // A yard stands in the water at the nearest shore and looks out to sea.
                site = _land.Near(town, 6, 60, p => _land.At(p.X, p.Y) is > -2.2f and < -0.5f && _land.At(p.X, p.Y + 14) < -1) ?? town;
                _turn[n] = 0;
            }
            else if (region.Aid is not (Aid.Walls or Aid.Sight)) site = _land.Near(town, 0, 14, p => _land.IsLevel(p, 7, 2.4f)) ?? town;
            _site[n] = site;
            var taken = new List<Vector2>();
            for (int army = 0; army < War.MostArmies; army++)
                taken.Add(_land.Near(town + new Vector2(0, 4), 15, 48, p => _land.IsLevel(p, 4, 2.2f) && _land.RegionAt(p.X, p.Y) == n && p.DistanceTo(site) > 17 && taken.All(t => t.DistanceTo(p) > 11.5f) && houses.All(h => h.DistanceTo(p) > 5)) ?? town + new Vector2(-14 + 14 * army, 17));
            _posts[n] = [.. taken];
        }
    }

    public Vector3 PlaceOf(int region) => new(Regions[region].X, _land.At(Regions[region].X, Regions[region].Y), Regions[region].Y);

    // ---- Ships ----

    private sealed class Sailor { public Vector2[] Way = []; public int From, To; public float At, Speed; public bool Back; }
    private readonly List<Sailor> _sailors = [];
    private readonly Dictionary<(int, int), Vector2[]> _seaways = [];

    private void FindSeaways()
    {
        var random = new Random(35);
        foreach (Region region in Regions)
            foreach (int other in region.Beside)
            {
                if (other < region.Number || _land.Seaway(new(region.X, region.Y), new(Regions[other].X, Regions[other].Y)) is not { Length: > 6 } way) continue;
                _seaways[(region.Number, other)] = way;
                _sailors.Add(new Sailor { Way = way, From = region.Number, To = other, At = random.NextSingle(), Speed = 0.8f + 0.4f * random.NextSingle(), Back = random.Next(2) == 0 });
            }
        var foam = new StandardMaterial3D { ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded, Transparency = BaseMaterial3D.TransparencyEnum.Alpha, AlbedoTexture = WakePicture(), AlbedoColor = new Color(1, 1, 1, 0.5f), CullMode = BaseMaterial3D.CullModeEnum.Disabled };
        _wakes = new MultiMesh { TransformFormat = MultiMesh.TransformFormatEnum.Transform3D, Mesh = new PlaneMesh { Size = Vector2.One, Material = foam }, InstanceCount = Math.Max(1, _sailors.Count) };
        AddChild(new MultiMeshInstance3D { Multimesh = _wakes, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off });
    }

    private MultiMesh _wakes = null!;

    /// <summary>What a ship leaves behind: two white lines that open and fade.</summary>
    private static ImageTexture WakePicture()
    {
        var picture = Image.CreateEmpty(64, 128, false, Image.Format.Rgba8);
        for (int y = 0; y < 128; y++)
            for (int x = 0; x < 64; x++)
            {
                float along = y / 127f, off = Math.Abs(x - 31.5f) / 31.5f, open = 0.12f + 0.75f * along;
                float line = Mathf.Exp(-Mathf.Pow((off - open) / 0.10f, 2)) + 0.5f * Mathf.Exp(-Mathf.Pow(off / (0.10f + 0.16f * along), 2));
                picture.SetPixel(x, y, new Color(0.9f, 0.96f, 0.97f, Math.Min(1, line) * Mathf.Pow(1 - along, 1.4f)));
            }
        return Handed.Texture(picture);
    }

    private void DrawShips(float delta)
    {
        for (int n = 0; n < _sailors.Count; n++)
        {
            Sailor ship = _sailors[n];
            ship.At += delta * ship.Speed * 5 / (ship.Way.Length * 4.6f);
            if (ship.At >= 1) (ship.At, ship.Back) = (0, !ship.Back);
            float along = (ship.Back ? 1 - ship.At : ship.At) * (ship.Way.Length - 1.01f);
            int step = (int)along;
            Vector2 at = ship.Way[step].Lerp(ship.Way[step + 1], along - step), way = (ship.Way[Math.Min(step + 2, ship.Way.Length - 1)] - ship.Way[Math.Max(step - 1, 0)]).Normalized() * (ship.Back ? -1 : 1);
            int owner = _owner[ship.Back ? ship.To : ship.From];
            float heading = Mathf.Atan2(way.X, way.Y), shown = Mathf.SmoothStep(0, 0.04f, ship.At) * Mathf.SmoothStep(1, 0.96f, ship.At), roll = 0.05f * Mathf.Sin((float)_clock * 1.1f + n);
            var turn = new Basis(Vector3.Up, heading) * new Basis(Vector3.Forward, roll);
            _units.Draw(200 + n, Ship(_war.Powers[owner]), owner, owner, new Vector3(at.X, Level - 1.1f * ShipSize - 3 * (1 - shown), at.Y), turn * Basis.FromScale(Vector3.One * ShipSize * Math.Max(0.01f, shown)), heading, null, 1, 0);
            _wakes.SetInstanceTransform(n, new Transform3D(new Basis(Vector3.Up, heading + Mathf.Pi) * Basis.FromScale(new Vector3(15 * shown + 0.01f, 1, 40 * shown + 0.01f)), new Vector3(at.X - way.X * 12, Level + 0.12f, at.Y - way.Y * 12)));
        }
    }

    // ---- Bad weather ----

    private sealed class Storm { public Node3D Root = null!; public ShaderMaterial[] Sheets = []; public ShaderMaterial Fall = null!; public int Region; public float Flash; public double Next; }
    private readonly List<Storm> _storms = [];

    private void AddStorms(Texture2D clouds)
    {
        foreach (int region in _war.Storms.Distinct())
        {
            var storm = new Storm { Root = new Node3D(), Region = region, Next = 2 };
            storm.Sheets = [.. Enumerable.Range(0, 3).Select(n => { ShaderMaterial paint = Paint3("coast_cloud"); paint.SetShaderParameter("cloud_map2", clouds); paint.SetShaderParameter("sheet", (float)n); paint.RenderPriority = 2 + n; return paint; })];
            for (int n = 0; n < 3; n++) storm.Root.AddChild(new MeshInstance3D { Mesh = new PlaneMesh { Size = new Vector2(118 - 10 * n, 92 - 10 * n) }, MaterialOverride = storm.Sheets[n], Position = new Vector3(2 * n, 34 + 4 * n, -2 * n), CastShadow = GeometryInstance3D.ShadowCastingSetting.Off });
            storm.Fall = Paint3("coast_fall");
            var drops = new MultiMesh { TransformFormat = MultiMesh.TransformFormatEnum.Transform3D, UseCustomData = true, Mesh = new QuadMesh { Size = new Vector2(0.35f, 5) }, InstanceCount = 420 };
            var random = new Random(region);
            for (int n = 0; n < drops.InstanceCount; n++)
            {
                Vector2 at = Vector2.FromAngle(random.NextSingle() * Mathf.Tau) * Mathf.Sqrt(random.NextSingle()) * new Vector2(44, 33);
                drops.SetInstanceTransform(n, new Transform3D(Basis.Identity, new Vector3(at.X, 0, at.Y)));
                drops.SetInstanceCustomData(n, new Color(random.NextSingle(), 0, 0));
            }
            storm.Root.AddChild(new MultiMeshInstance3D { Multimesh = drops, MaterialOverride = storm.Fall, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off });
            storm.Root.Position = Over(region);
            Dress(storm);
            AddChild(storm.Root);
            _storms.Add(storm);
        }
    }

    private static Vector3 Over(int region) => new(Regions[region].X + 4, 0, Regions[region].Y - 14);

    private static void Dress(Storm storm)
    {
        (Color fall, float speed, float wide, Vector3 shade) = Regions[storm.Region].Land switch
        {
            "snow" => (new Color(0.95f, 0.98f, 1, 0.75f), 14f, 0.7f, new Vector3(0.50f, 0.54f, 0.60f)), "desert" => (new Color(0.80f, 0.60f, 0.36f, 0.45f), 26f, 0.8f, new Vector3(0.52f, 0.38f, 0.22f)),
            _ => (new Color(0.75f, 0.86f, 0.96f, 0.42f), 62f, 0.35f, new Vector3(0.30f, 0.34f, 0.39f)),
        };
        storm.Fall.SetShaderParameter("colour", fall);
        storm.Fall.SetShaderParameter("speed", speed);
        foreach (ShaderMaterial sheet in storm.Sheets) sheet.SetShaderParameter("shade", shade);
        if (storm.Root.GetChild(3) is MultiMeshInstance3D { Multimesh.Mesh: QuadMesh drop }) drop.Size = new Vector2(wide, speed > 40 ? 5 : 1.0f);
    }

    /// <summary>The weather moves on to where the war says it is now.</summary>
    public void FollowStorms() { for (int n = 0; n < _storms.Count && n < _war.Storms.Length; n++) if (_storms[n].Region != _war.Storms[n]) { _storms[n].Region = _war.Storms[n]; Dress(_storms[n]); } }

    private void MoveStorms(float delta)
    {
        foreach (Storm storm in _storms)
        {
            storm.Root.Position = storm.Root.Position.Lerp(Over(storm.Region), 1 - Mathf.Exp(-0.8f * delta));
            if (Regions[storm.Region].Land is not ("snow" or "desert") && _clock > storm.Next) (storm.Flash, storm.Next) = (1, _clock + 2.5 + 5 * (0.5 + 0.5 * Math.Sin(_clock * 7.3)));
            storm.Flash = Mathf.MoveToward(storm.Flash, 0, delta * 3.2f);
            float flash = storm.Flash * (0.6f + 0.4f * Mathf.Sin(storm.Flash * 21));
            foreach (ShaderMaterial sheet in storm.Sheets) sheet.SetShaderParameter("flash", Math.Max(0, flash));
        }
    }

    // ---- What happens ----

    public int OwnerOf(int region) => _owner[region];
    public int ArmyOf(int region) => _army[region];
    public void SetArmy(int region, int army) => _army[region] = army;

    /// <summary>A region gets a new owner: his colour runs over it from the town outwards.</summary>
    public void Flip(int region, int owner, int army, bool slowly = true)
    {
        (_before[region], _now[region]) = (_now[region], Sides.Colour(owner));
        (_owner[region], _army[region]) = (owner, army);
        _front[region] = slowly ? 1 : 0;
        _raised[region] = slowly ? 0 : 1;
        if (!slowly) _before[region] = _now[region];
    }

    /// <summary>How a region is lit: 1 it can be attacked, 2 it is chosen or under the mouse.</summary>
    public void Light(int region, float strength) => _wanted[region] = strength;
    public void Dim(bool on) => _dimmed = on ? 1 : 0;
    public void Shake(float strength) => _shake = Math.Max(_shake, strength);

    /// <summary>The way of an attack in the air.</summary>
    public sealed partial class Arrow : MeshInstance3D
    {
        private ShaderMaterial _paint = null!;
        public float Grown { set => _paint.SetShaderParameter("grown", value); }
        public float Strength { set => _paint.SetShaderParameter("strength", value); }

        public Arrow() { }
        public Arrow(Vector3 from, Vector3 to, Color colour)
        {
            _paint = Paint3("coast_arrow");
            _paint.RenderPriority = 6;
            _paint.SetShaderParameter("colour", colour);
            Vector3 way = (to - from) with { Y = 0 };
            float length = way.Length();
            way /= length;
            (from, to, length) = (from + way * 9, to - way * 8, length - 17);
            _paint.SetShaderParameter("wide", length / 11);
            var across = new Vector3(-way.Z, 0, way.X) * 5.5f;
            const int steps = 28;
            var points = new Vector3[(steps + 1) * 2];
            var uvs = new Vector2[points.Length];
            var corners = new List<int>();
            for (int n = 0; n <= steps; n++)
            {
                float t = n / (float)steps;
                Vector3 middle = from.Lerp(to, t) + Vector3.Up * (6 + Math.Min(38, length * 0.34f) * 4 * t * (1 - t));
                (points[n * 2], points[n * 2 + 1], uvs[n * 2], uvs[n * 2 + 1]) = (middle - across, middle + across, new(t, 0), new(t, 1));
                if (n < steps) corners.AddRange([n * 2, n * 2 + 2, n * 2 + 1, n * 2 + 1, n * 2 + 2, n * 2 + 3]);
            }
            var arrays = new Godot.Collections.Array();
            arrays.Resize((int)Mesh.ArrayType.Max);
            (arrays[(int)Mesh.ArrayType.Vertex], arrays[(int)Mesh.ArrayType.TexUV], arrays[(int)Mesh.ArrayType.Index]) = (points, uvs, corners.ToArray());
            var mesh = new ArrayMesh();
            Handed.Surface(mesh, arrays);
            (Mesh, MaterialOverride, CastShadow) = (mesh, _paint, ShadowCastingSetting.Off);
        }
    }

    public Arrow Point(int from, int to, Color colour)
    {
        var arrow = new Arrow(PlaceOf(from), PlaceOf(to), colour);
        AddChild(arrow);
        return arrow;
    }

    /// <summary>Hits around a town: flashes, fire and smoke.</summary>
    /// <param name="hard">How many.</param>
    public void Strike(int region, int hard)
    {
        var random = new Random(region + (int)(_clock * 10));
        for (int n = 0; n < hard; n++)
        {
            Vector2 at = new Vector2(Regions[region].X, Regions[region].Y) + Vector2.FromAngle(random.NextSingle() * Mathf.Tau) * (4 + 20 * random.NextSingle());
            AddChild(new CoastBlast(new Vector3(at.X, _land.At(at.X, at.Y), at.Y), 0.11f * n + 0.05f * random.NextSingle(), 0.7f + 0.7f * random.NextSingle()));
        }
    }

    /// <summary>Coloured stars over a town, for a victory.</summary>
    public void Celebrate(int region, Color colour, int rockets)
    {
        var random = new Random(region * 3 + 1);
        for (int n = 0; n < rockets; n++) AddChild(new CoastRocket(PlaceOf(region) + new Vector3(random.Next(-16, 17), 0, random.Next(-12, 13)), 0.34f * n + 0.2f * random.NextSingle(), n % 3 == 2 ? new Color("ffc24a") : colour.Lightened(0.08f)));
    }

    // ---- The camera ----

    private Vector3 _target, _aim, _place;

    /// <summary>Looks at the whole coast, or nearer at a region.</summary>
    /// <param name="side">Room that a panel takes at the right, as a share of the screen; below 0 it is at the left.</param>
    public void Look(int? region, float side, bool atOnce = false, float near = 0.62f)
    {
        float far = region == null ? 1 : near;
        Vector2 size = IsInsideTree() ? GetViewport().GetVisibleRect().Size : new(16, 9);
        // Wide windows are filled by the height of the table, narrow ones by its width.
        float whole = Math.Max(1055, 1105 * 1.60f / (size.X / size.Y)) * far * (region == null && side != 0 ? 1.42f : 1);
        Vector3 middle = new(400, 0, 256);
        if (region is { } r) middle = middle.Lerp(PlaceOf(r) with { Y = 0 }, 0.92f);
        // The picture stays on the table: nobody wants to see the room around it.
        float half = whole * 0.249f * size.X / size.Y, deep = whole * 0.285f;
        if (region != null) middle = new Vector3(half < 400 ? Mathf.Clamp(middle.X, half - 30, 830 - half) : 400, 0, deep < 240 ? Mathf.Clamp(middle.Z, 0.78f * deep, 490 - 0.5f * deep) : 250); // the bars above and below cover the edge
        middle.X += side * whole * 0.42f;
        (_aim, _target) = (middle, middle + new Vector3(0, 0.875f, 0.485f) * whole);
        if (atOnce) (_place, _eye) = (_aim, _target);
    }

    private Vector3 _eye;

    /// <summary>The region under a point of the screen, or -1.</summary>
    public int RegionUnder(Vector2 point)
    {
        Vector3 from = Camera.ProjectRayOrigin(point), way = Camera.ProjectRayNormal(point);
        if (way.Y > -0.05f) return -1;
        for (float far = (from.Y - 50) / -way.Y; far < (from.Y + 4) / -way.Y; far += 1.5f)
        {
            Vector3 at = from + way * far;
            if (at.X >= 0 && at.Z >= 0 && at.X < Coast.Wide && at.Z < Coast.High && at.Y <= Math.Max(Level, _land.At(at.X, at.Z))) return _land.RegionAt(at.X, at.Z);
        }
        return -1;
    }

    // ---- Every picture ----

    private static CoastView? _shown;

    private void SetLight()
    {
        // In every picture: a match or another map that leaves now takes its lamps and its paint with it.
        if (_shown != this) return;
        Paint.Calm = true;
        RenderingServer.GlobalShaderParameterSet("night_map", _land.Lamps);
        RenderingServer.GlobalShaderParameterSet("night_area", new Vector4(0, 0, 1f / Coast.Wide, 0));
        float evening = Mathf.SmoothStep(0.05f, 0.45f, _dark) * Mathf.SmoothStep(0.80f, 0.55f, _dark), night = Mathf.SmoothStep(0.35f, 0.95f, _dark), lamps = Mathf.SmoothStep(0.15f, 0.60f, _dark);
        bool simple = RenderingServer.GetCurrentRenderingMethod() == "gl_compatibility";
        // The sun goes down in the west, behind the snow. At night the moon stands high in the north-east.
        _sun.RotationDegrees = night > 0.55f ? new Vector3(-52, 142, 0) : new Vector3(Mathf.Lerp(-47, -17, evening), Mathf.Lerp(-128, -112, evening), 0);
        _sun.LightColor = new Color("fff1d8").Lerp(new Color("ff9a55"), evening).Lerp(new Color("a9c2ee"), night);
        _sun.LightEnergy = Mathf.Lerp(Mathf.Lerp(1.12f, 1.15f, evening), 0.34f, night) * (night is > 0.4f and < 0.7f ? 0.7f : 1);
        _air.AmbientLightColor = new Color("c4d4de").Lerp(new Color("a88fae"), evening).Lerp(new Color("6d86ad"), night);
        _air.AmbientLightEnergy = Mathf.Lerp(Mathf.Lerp(0.30f, 0.36f, evening), 0.30f, night) * (simple ? 1.35f : 1);
        _sea.SetShaderParameter("to_sun", Basis.FromEuler(_sun.Rotation).Z);
        Vector3 back = Camera.Basis.Z, moon = new Vector3(-back.X, back.Y * 0.9f, -back.Z).Normalized();
        PaperWhite.Dark = night;
        RenderingServer.GlobalShaderParameterSet("night", new Vector4(night, evening, Math.Max(evening, night), lamps * 2.4f));
        RenderingServer.GlobalShaderParameterSet("night_moon", new Vector4(moon.X, moon.Y, moon.Z, 0));
    }

    public override void _Process(double passed)
    {
        float delta = (float)Math.Min(passed, 0.1);
        _clock += delta;
        _dark = Mathf.MoveToward(_dark, Dark, delta * 0.45f);
        SetLight();
        _dim = Mathf.MoveToward(_dim, _dimmed, delta * 3);
        _shake = Mathf.MoveToward(_shake, 0, delta * (1.2f + _shake));

        // The camera glides, and breathes a little.
        float ease = 1 - Mathf.Exp(-3.4f * delta);
        (_place, _eye) = (_place.Lerp(_aim, ease), _eye.Lerp(_target, ease));
        var breath = new Vector3(Mathf.Sin((float)_clock * 0.13f) * 5, 0, Mathf.Sin((float)_clock * 0.09f) * 3);
        var jolt = new Vector3(Mathf.Sin((float)_clock * 71), Mathf.Sin((float)_clock * 83), Mathf.Sin((float)_clock * 64)) * _shake * 5;
        Camera.LookAtFromPosition(_eye + breath + jolt, _place + jolt * 0.4f);

        for (int n = 0; n < Regions.Length; n++)
        {
            _lit[n] = Mathf.MoveToward(_lit[n], _wanted[n], delta * 5);
            if (_front[n] > 0) { _front[n] += (float)Math.Min(passed, 0.5) * (34 + _front[n] * 0.7f); if (_front[n] > 160) (_front[n], _before[n]) = (0, _now[n]); }
            _raised[n] = Mathf.MoveToward(_raised[n], 1, _front[n] is > 0 and < 25 ? 0 : delta * 1.1f);
        }
        Vector3[] towns = [.. Regions.Select((r, n) => new Vector3(r.X, r.Y, _front[n]))];
        foreach (ShaderMaterial part in (ReadOnlySpan<ShaderMaterial>)[_ground, _sea])
        {
            part.SetShaderParameter("before", _before);
            part.SetShaderParameter("now", _now);
            part.SetShaderParameter("town", towns);
            part.SetShaderParameter("lit", _lit);
            part.SetShaderParameter("dim", _dim);
            part.SetShaderParameter("level", Level);
        }
        _surface.Position = _surface.Position with { Y = Level };

        _units.Begin(Camera, delta, 1.6f);
        _buildings.Begin(Camera, delta, 1.4f);
        _flags.Begin(Camera, delta);
        foreach (Region region in Regions)
        {
            (int n, int owner) = (region.Number, _owner[region.Number]);
            Force power = _war.Powers[owner];
            Vector2 site = _site[n];
            if (HouseOf(region.Aid, power) is { } house) _buildings.Draw(n, house, owner, owner, new Vector3(site.X, region.Aid == Aid.Ship ? Level : _land.At(site.X, site.Y), site.Y), _turn[n], 0, false, false, works: true);
            for (int army = 0; army < _army[n]; army++)
            {
                Vector2 at = _posts[n][army];
                float heading = 0.55f + 0.25f * army;
                _units.Draw(n * War.MostArmies + army, Tank(power), owner, owner, new Vector3(at.X, _land.At(at.X, at.Y), at.Y), new Basis(Vector3.Up, heading) * Basis.FromScale(Vector3.One * TankSize), heading, null, 0, 0);
            }
            Vector3 pole = PlaceOf(n) + new Vector3(-9, 0, -4);
            pole.Y = Math.Max(0.5f, _land.At(pole.X, pole.Z)) - 12 * (1 - Mathf.SmoothStep(0, 1, _raised[n]));
            _flags.Draw(Nation.Find(power.Country), pole, 1.9f);
        }
        DrawShips(delta);
        _units.End();
        _buildings.End();
        _flags.End();
        MoveStorms(delta);
    }
}

/// <summary>One hit on the map: a flash, a ball of fire that rises, and smoke that drifts away.</summary>
public sealed partial class CoastBlast(Vector3 place, float after, float size) : Node3D
{
    private float _age = -after;
    private readonly StandardMaterial3D _fire = Glowing(new Color("ffb347")), _smoke = new() { ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded, Transparency = BaseMaterial3D.TransparencyEnum.Alpha, AlbedoTexture = Puff(), BillboardMode = BaseMaterial3D.BillboardModeEnum.Enabled, AlbedoColor = new Color(0.10f, 0.09f, 0.09f, 0) };
    private MeshInstance3D _ball = null!, _cloud = null!;
    private OmniLight3D _light = null!;

    private static ImageTexture? _puff;
    internal static ImageTexture Puff()
    {
        if (_puff != null) return _puff;
        var picture = Image.CreateEmpty(64, 64, false, Image.Format.Rgba8);
        for (int y = 0; y < 64; y++) for (int x = 0; x < 64; x++) picture.SetPixel(x, y, new Color(1, 1, 1, Mathf.SmoothStep(1, 0.15f, new Vector2(x - 31.5f, y - 31.5f).Length() / 31.5f)));
        return _puff = Handed.Texture(picture);
    }

    internal static StandardMaterial3D Glowing(Color colour) => new() { ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded, Transparency = BaseMaterial3D.TransparencyEnum.Alpha, BlendMode = BaseMaterial3D.BlendModeEnum.Add, AlbedoTexture = Puff(), BillboardMode = BaseMaterial3D.BillboardModeEnum.Enabled, AlbedoColor = colour with { A = 0 } };

    public override void _Ready()
    {
        Position = place;
        AddChild(_ball = new MeshInstance3D { Mesh = new QuadMesh { Size = Vector2.One, Material = _fire }, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off });
        AddChild(_cloud = new MeshInstance3D { Mesh = new QuadMesh { Size = Vector2.One, Material = _smoke }, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off });
        AddChild(_light = new OmniLight3D { LightColor = new Color("ffae5a"), OmniRange = 46, LightEnergy = 0, Position = Vector3.Up * 7 });
    }

    public override void _Process(double delta)
    {
        _age += (float)delta;
        if (_age < 0) return;
        if (_age > 2.6f) { QueueFree(); return; }
        float flash = Mathf.Exp(-_age * 5), grow = 1 - Mathf.Exp(-_age * 6), gone = _age / 2.6f;
        _ball.Scale = Vector3.One * size * (6 + 15 * grow);
        _ball.Position = Vector3.Up * size * (2 + 7 * grow);
        _fire.AlbedoColor = (new Color(1, 0.86f, 0.62f).Lerp(new Color(1, 0.34f, 0.08f), Math.Min(1, _age * 2.4f)) * (1 + 2.2f * flash)) with { A = Mathf.Exp(-_age * 2.8f) };
        _cloud.Scale = Vector3.One * size * (7 + 19 * Mathf.Sqrt(gone));
        _cloud.Position = new Vector3(6 * gone, size * (5 + 20 * gone), 0);
        _smoke.AlbedoColor = new Color(0.13f, 0.12f, 0.12f, 0.55f * Mathf.SmoothStep(0, 0.2f, gone) * (1 - gone));
        _light.LightEnergy = 16 * flash * size;
    }
}

/// <summary>A rocket that climbs and bursts into falling stars.</summary>
public sealed partial class CoastRocket(Vector3 from, float after, Color colour) : Node3D
{
    private const float Climb = 0.9f, Stays = 1.5f;
    private const int Stars = 34;
    private float _age = -after;
    private readonly StandardMaterial3D _paint = CoastBlast.Glowing(colour);
    private readonly MultiMesh _stars = new() { TransformFormat = MultiMesh.TransformFormatEnum.Transform3D, InstanceCount = Stars, VisibleInstanceCount = 0 };

    public override void _Ready()
    {
        _stars.Mesh = new QuadMesh { Size = Vector2.One, Material = _paint };
        _paint.BillboardKeepScale = true;
        AddChild(new MultiMeshInstance3D { Multimesh = _stars, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off, CustomAabb = new Aabb(new Vector3(-60, -20, -60), new Vector3(120, 140, 120)) });
        Position = from;
    }

    public override void _Process(double delta)
    {
        _age += (float)delta;
        if (_age < 0) return;
        if (_age > Climb + Stays) { QueueFree(); return; }
        float high = 46 * (1 - Mathf.Pow(1 - Math.Min(1, _age / Climb), 2)), burst = _age - Climb;
        _stars.VisibleInstanceCount = burst < 0 ? 6 : Stars;
        for (int n = 0; n < _stars.VisibleInstanceCount; n++)
        {
            Vector3 at;
            float size;
            if (burst < 0) (at, size) = (Vector3.Up * (high - n * 1.5f), 2.4f - n * 0.3f);
            else
            {
                float up = 1 - 2 * (n + 0.5f) / Stars, around = n * 2.39996f, wide = Mathf.Sqrt(1 - up * up), far = 21 * (1 - Mathf.Exp(-burst * 3.4f));
                at = new Vector3(Mathf.Cos(around) * wide * far, 46 + up * far - 9 * burst * burst, Mathf.Sin(around) * wide * far);
                size = 4.6f * (1 - burst / Stays) + 0.6f;
            }
            _stars.SetInstanceTransform(n, new Transform3D(Basis.FromScale(Vector3.One * size), at));
        }
        _paint.AlbedoColor = (colour * (burst is > 0 and < 0.12f ? 2.4f : 1.15f)) with { A = burst < 0 ? 0.9f : Mathf.SmoothStep(Stays, 0.4f, burst) };
    }
}
