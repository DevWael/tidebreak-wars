using Godot;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

/// <summary>
/// Draws all buildings in a few calls, as UnitModels does it for units: one MultiMesh for each model and level of detail.
/// It adds what the sea asks for: sea legs under a building on ground that floods, and floats under one on deep water.
/// </summary>
public partial class BuildingModels : Node3D
{
    private const int Levels = 4;

    /// <param name="Moves">What its moving part does: 0 turns, 1 goes up, 2 slides along, 3 two halves slide apart, 4 rises out of the ground and turns.</param>
    private sealed record Model(string File, float Long, int Moves = 0, Vector3 Ring = default, Vector3 Axle = default, Vector3 Muzzle = default, float Recoil = 0)
    {
        public bool Light; // made with tools/shapes.py: its coarsest level keeps the outline, so it is enough from the normal height and for the shadow
        public Vector3 Shift; // moves a model whose middle is not the middle of its ground
        public bool Mill; // what spins (part 3) turns like the sails of a windmill, and not like a dish
        public bool Swings; // what spins (part 3) is a crane: it goes to and fro while something is built, and else it stands aside
        public Vector3[] Chimneys = []; // the tops of its chimneys, which smoke while it works; a power plant always does
        public float Slides = 3.6f; // how far each half slides apart, in m
        public bool Surge; // a great weapon: its light is low while it charges, bright when it is ready, and beats while it strikes
        public (float Y, float Z, float Angle, int Part) Sags; // how it hangs without power: the axle, how far in radians, and what: 2 the barrel, 1 the whole head
        public string? Beside; // another model that always stands around this one
        private BuildingLife.Pace? _own;
        public BuildingLife.Pace Own => _own ??= BuildingLife.PaceOf(File); // what moves on it by itself
    }

    // The joints of the models, in m. They come from the scripts in tools/models or the files of the asset pack.
    private static readonly Model[] Models =
    [
        new("concord-hq", 26, 1, default, new(8.35f, 0, -8.35f)), new("concord-power", 12, 0, default, new(0, 0, 2.4f)), new("concord-extractor", 10), new("concord-hangar", 24, 1, default, new(7, 0, 4.55f)), new("concord-navalyard", 30, 2),
        new("concord-barracks", 16, 1), new("concord-airfield", 40, 0, default, new(9.3f, 0, -12.25f)) { Shift = new(0, 0, 4.6f) }, new("concord-skyguard", 6, 0, new(0, 2.8f, 0), new(0, 4.5f, 0), new(1.5f, 0.9f, 1.9f), 0.15f) { Sags = (2.6f, 0.6f, 0.30f, 1) },
        new("concord-radar", 13, 0, default, new(0, 9.4f, 0)), new("concord-sentinel", 8, 0, new(0, 2.6f, 0), default, new(0.5f, 0.8f, 5.1f), 0.5f) { Sags = (3.4f, 1.4f, 0.40f, 2) },
        new("ironward-bastion", 27) { Chimneys = [new(-8.5f, 18.8f, -8.5f), new(8.5f, 18.8f, -8.5f)] }, new("ironward-furnace", 16, 0, default, new(0, 0, -0.55f)) { Chimneys = [new(-4.7f, 15, -3.45f), new(0, 15, -3.45f), new(4.7f, 15, -3.45f)] }, new("ironward-extractor", 12) { Light = true, Chimneys = [new(2.05f, 9.6f, -4.75f)] }, new("ironward-hall", 20, 1) { Chimneys = [new(-7.85f, 10.4f, -4), new(7.85f, 10.4f, -4)] }, new("ironward-foundry", 28, 0, default, new(12.75f, 0, -8.2f)) { Chimneys = [new(-12.1f, 17, -8.1f), new(-7.3f, 17, -8.1f), new(-9.6f, 13.6f, -1.6f)] }, new("ironward-drydock", 30, 2, default, new(-11.2f, 0, -7.4f)) { Chimneys = [new(-2.1f, 14.5f, -9.9f), new(0.6f, 14.5f, -9.9f)] },
        new("ironward-techworks", 18, 0, default, new(0, 0, -0.9f)) { Chimneys = [new(6, 15.8f, -4.6f)] }, new("ironward-mast", 18) { Beside = "mast-apron" }, new("ironward-pillbox", 10, 0, new(0, 2.8f, 0), default, new(0, 0.6f, 4.6f), 0.4f), new("ironward-flak", 9, 0, new(0, 8, 0), default, new(0.5f, 1.1f, 4.9f), 0.3f) { Sags = (9.1f, 0.9f, 0.40f, 2) },
        new("missile-silo", 16, 3) { Light = true },
        new("high-dam", 24, 1) { Surge = true }, new("orbital-uplink", 18, 1) { Light = true, Surge = true }, new("thunder-gun", 30) { Light = true, Recoil = 1.4f, Surge = true }, new("bomber-base", 28, 1, default, new(9.9f, 0, 9.6f)) { Surge = true },
        new("submarine-pen", 30, 3) { Light = true, Slides = 2.5f, Surge = true }, new("concord-halo", 26), new("monsoon-tower", 22) { Light = true, Surge = true }, new("dragon-battery", 18, 1) { Surge = true }, new("ash-mast", 18, 1) { Surge = true, Chimneys = [new(0, 16.2f, 4), new(3.5f, 16.2f, -2), new(-3.5f, 16.2f, -2), new(-6.05f, 13.3f, -6.05f), new(6.05f, 11.1f, -6.05f)] }, new("drone-hive", 18, 1) { Surge = true },
        // The big arsenal: tools/blender/models/nato_defences.py and soviet_defences.py.
        new("lens-tower", 14, 0, new(0, 6.9f, 0), default, new(0, 2.8f, 0.85f)) { Sags = (7.2f, 0, 0.32f, 1) }, new("shield-dome", 10, 0, default, new(0, 5.35f, 0)), new("harpoon-pier", 14, 0, new(0, 2.4f, 0), default, new(0, 2.3f, 5.9f), 10) { Sags = (3.5f, 0.5f, 0.24f, 2) },
        new("pulse-array", 11, 0, new(0, 2.5f, 0), default, new(0, 3.1f, 2.3f)) { Sags = (2.8f, 0, 0.26f, 1) }, new("vanishing-gun", 11, 4, new(0, 1.6f, 0), default, new(0, 1.4f, 6.2f), 0.6f), new("iron-watch", 11, 0, new(0, 2.6f, 0), default, new(2.6f, 1.1f, 5.6f), 0.4f) { Sags = (3.7f, 1.6f, 0.36f, 2) },
        new("crystal-spire", 11), new("windmill-coil", 15, 0, new(0, 8.6f, 0), new(0, 6.75f, 2.15f), new(0, 4.5f, 0)) { Mill = true },
        new("storm-coil", 13, 0, default, default, new(0, 11.7f, 0)) { Light = true }, new("siege-mortar", 12, 0, new(0, 0.7f, 0), default, new(0, 5.6f, 1.8f), 0.45f) { Light = true }, new("fire-gate", 9, 0, new(0, 3.5f, -0.1f), default, new(0, 0.74f, 2.6f)) { Light = true },
        new("winter-tower", 12, 0, new(0, 6.86f, 0), default, new(0, 2.5f, 2.65f)) { Sags = (7.2f, 0.4f, 0.26f, 1), Light = true }, new("firework-battery", 10, 0, new(0, 0.85f, 0.45f), default, new(0.5f, 2.3f, -1.5f), 0.2f) { Sags = (1.1f, 1.4f, 0.12f, 1), Light = true }, new("pharos", 19, 0, new(0, 13.5f, 0), default, new(0, 3.5f, 1.1f)) { Sags = (13.8f, 0, 0.32f, 1), Light = true },
        new("tunnel-gun", 14, 0, new(0, 4.9f, 1.55f), default, new(0, 0.82f, 6.2f), 0.6f) { Light = true }, new("falcon-loft", 13, 0, default, default, new(0, 12.2f, 0)) { Light = true },
        new("field-turret", 5, 0, default, default, new(0, 1.68f, 2.8f), 0.3f), // what a Workshop Walker puts up
        new("oil-rig", 18, 0, default, new(-0.85f, 0, -0.75f)) { Light = true }, new("lighthouse", 20) { Light = true }, new("field-hospital", 18) { Light = true },
        new("radio-mast", 18) { Light = true },
        new("fort-gun", 8, 0, new(0, 1, 0), default, new(0, 1.95f, 4.8f), 0.45f) { Light = true },
        // Gold and oil: tools/blender/models/nato.py and soviet.py. The drum and the wheels turn like the sails of a mill, the fan of the cooler lies level.
        new("concord-goldworks", 22, 0, default, new(-6.4f, 2.75f, 0)) { Mill = true, Chimneys = [new(-9.7f, 13.8f, -7.7f)] }, new("ironward-goldworks", 24, 0, default, new(-7.6f, 4.7f, 0)) { Light = true, Mill = true, Chimneys = [new(10, 17.6f, -6.9f)] },
        new("concord-oilworks", 18, 0, default, new(-5.9f, 0, 3.8f)), new("ironward-oilworks", 20, 0, default, new(-0.7f, 2.55f, 0)) { Light = true, Mill = true, Chimneys = [new(-8.55f, 14.1f, -5.5f)] },
        // The docks of the giants: tools/blender/models/giants.py. The crane swings over the work and stands aside when there is none.
        new("deep-cradle", 32, 0, default, new(-13.6f, 0, 0)) { Swings = true }, new("casting-pit", 32, 0, default, new(-11.2f, 0, -13.2f)) { Swings = true },
        new("mast-apron", 34), // the places for jets beside the Airship Mast
    ];
    private static readonly string[] RedPaint = ["storm-coil", "siege-mortar", "fire-gate", "casting-pit"]; // brick with the red paint of the Soviet Union, that takes the colour of the side
    /// <summary>All model files, for the budget.</summary>
    public static IEnumerable<string> Files => Models.Select(m => $"res://assets/buildings/{m.File}.glb");
    private static readonly float[] FinerAbove = [520, 230, 70]; // points on the screen

    /// <summary>How the ground answers in the preview of a new building.</summary>
    public static readonly Color Dry = new("6fe08a"), Floods = new("f5b041"), Deep = new("4fb3ff"), Refused = new("ff4a3a");

    private readonly Dictionary<string, int> _models = Models.Select((m, n) => (m.File, n)).ToDictionary(m => m.File, m => m.n);
    private readonly Mesh[][] _meshes = new Mesh[Models.Length][];
    private readonly Throng?[] _groups = new Throng?[Models.Length * Levels], _shadows = new Throng?[Models.Length];
    private readonly Throng _legs, _decks, _floats;
    private readonly MeshInstance3D _ghost, _ghostBeside, _ghostDeck;
    private readonly ShaderMaterial _ghostPaint = new() { Shader = GD.Load<Shader>("res://ghost.gdshader"), RenderPriority = 2 };
    private readonly Transform3D[] _pose = new Transform3D[Snapshot.Capacity];
    private readonly Color[] _moves = new Color[Snapshot.Capacity]; // what the shader was told last
    private readonly ShaderMaterial[] _paints = new ShaderMaterial[Models.Length];
    /// <summary>Buildings that Breakage draws in pieces while they still stand, by slot. Here they only get their legs and decks.</summary>
    public HashSet<int> InPieces { get; } = [];
    /// <summary>What each building does to the light around it. Null in the armoury.</summary>
    public GroundLight? Around { get; set; }
    private readonly float[] _turret = new float[Snapshot.Capacity], _door = new float[Snapshot.Capacity], _shotWay = new float[Snapshot.Capacity];
    private readonly double[] _fired = [.. Enumerable.Repeat(-10.0, Snapshot.Capacity)];
    /// <summary>What shots have left on them.</summary>
    public HitMarks Marks { get; } = new();
    private Vector3 _eye, _sunWay = new Vector3(0.4f, 0.8f, 0.45f).Normalized();

    /// <summary>The way to the sun, for the flower that follows it.</summary>
    public Vector3 Sun
    {
        set
        {
            if (_sunWay.DistanceSquaredTo(value) < 1e-6f) return;
            _sunWay = value;
            for (int m = 0; m < Models.Length; m++) if (Models[m].Own.Lives == 5) _paints[m]?.SetShaderParameter("sun_way", value);
        }
    }
    /// <summary>What lies beside the guns, and who works there.</summary>
    public GunStores Stores { get; }
    private readonly Edges _edges = new();
    private float _points, _delta;
    private double _clock;

    private readonly Landscape? _land;
    private readonly bool _wide;

    /// <param name="only">The models that are needed at once: see UnitModels.</param>
    public BuildingModels(Landscape? land = null, ICollection<string>? only = null, bool wide = false)
    {
        (_land, _wide) = (land, wide);
        AddChild(_dress = new Dressing(land, wide));
        AddChild(Stores = new GunStores(land, Landscape.Field(land, new Vector3(-50, -20, -50), wide ? new Vector3(900, 200, 700) : new Vector3(600, 120, 600))));
        var steel = new ShaderMaterial { Shader = GD.Load<Shader>("res://legs.gdshader") };
        _legs = Add(new CylinderMesh { TopRadius = 0.45f, BottomRadius = 0.55f, Height = 1, RadialSegments = 8, Rings = 0 }, steel, GeometryInstance3D.ShadowCastingSetting.On);
        _decks = Add(new BoxMesh { Size = Vector3.One }, steel, GeometryInstance3D.ShadowCastingSetting.On);
        _floats = Add(new CylinderMesh { TopRadius = 1, BottomRadius = 1, Height = 1, RadialSegments = 12, Rings = 0 }, steel, GeometryInstance3D.ShadowCastingSetting.On);
        AddChild(_ghost = new MeshInstance3D { MaterialOverride = _ghostPaint, Visible = false, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off });
        AddChild(_ghostBeside = new MeshInstance3D { MaterialOverride = _ghostPaint, Visible = false, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off });
        AddChild(_ghostDeck = new MeshInstance3D { MaterialOverride = _ghostPaint, Mesh = new BoxMesh { Size = Vector3.One }, Visible = false, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off });
        _ = new ShaderMaterial { Shader = RisingShader }; // it is read now, for who was too quick for the menu, and not when the first building goes up
        if (only != null) for (int m = 0; m < Models.Length; m++) if (only.Contains(Models[m].File) || Models.Any(o => o.Beside == Models[m].File && only.Contains(o.File))) Load(m);
    }

    private bool _close; // see UnitModels.Close

    /// <summary>The shapes and the paint of a model, and its place in the drawing.</summary>
    private void Load(int m)
    {
        if (_paints[m] != null) return;
        Model model = Models[m];
        _meshes[m] = Standins.Levels($"res://assets/buildings/{model.File}.glb");
        var paint = new ShaderMaterial { Shader = GD.Load<Shader>("res://building.gdshader") };
        paint.SetShaderParameter("colour_map", Standins.Paint($"res://assets/buildings/{model.File}_colour.webp"));
        paint.SetShaderParameter("detail_map", Standins.Paint($"res://assets/buildings/{model.File}_detail.webp"));
        paint.SetShaderParameter("moves", model.Moves);
        paint.SetShaderParameter("lives", model.Own.Lives);
        paint.SetShaderParameter("sun_way", _sunWay);
        paint.SetShaderParameter("house", model.File.StartsWith("ironward") || model.File == "mast-apron" || RedPaint.Contains(model.File) ? 1 : 0);
        paint.SetShaderParameter("fine", UnitModels.Fine(model.File) ? 1f : 0f);
        paint.SetShaderParameter("ring", model.Ring);
        paint.SetShaderParameter("axle", model.Axle);
        paint.SetShaderParameter("mill", model.Mill ? 1 : 0);
        paint.SetShaderParameter("recoil", model.Recoil);
        paint.SetShaderParameter("hit_marks", Marks.Picture);
        paint.SetShaderParameter("signs_map", Ahead.Load<Texture2D>(UnitModels.Shared[1]));
        paint.SetShaderParameter("walls_map", Ahead.Load<Texture2D>(WallsFile));
        if (MannerOf(model) is { } manner) paint.SetShaderParameter("lifts", new Vector4(manner.Y, manner.Z, manner.Part, 1));
        paint.SetShaderParameter("sags", new Vector4(model.Sags.Y, model.Sags.Z, model.Sags.Angle, model.Sags.Part));
        _paints[m] = paint;
        for (int level = 0; level < Levels; level++) _groups[m * Levels + level] = Add(_meshes[m][level], paint, _close && level < 2 ? GeometryInstance3D.ShadowCastingSetting.On : GeometryInstance3D.ShadowCastingSetting.Off);
        _shadows[m] = Add(_meshes[m][model.Light ? 3 : 2], paint, GeometryInstance3D.ShadowCastingSetting.ShadowsOnly);
    }

    /// <summary>What walls and roofs are made of from near, for all of them: docs/building-skins.md. Read before the first battle, see Ahead.cs.</summary>
    internal const string WallsFile = "res://assets/buildings/walls.webp";

    /// <summary>All files that it needs.</summary>
    public static IEnumerable<string> AllFiles => Models.SelectMany(m => (string[])[$"res://assets/buildings/{m.File}.glb", $"res://assets/buildings/{m.File}_colour.webp", $"res://assets/buildings/{m.File}_detail.webp"]);

    private Throng Add(Mesh mesh, Material paint, GeometryInstance3D.ShadowCastingSetting shadow) =>
        Throng.Under(this, mesh, paint, Landscape.Field(_land, new Vector3(-50, -20, -50), _wide ? new Vector3(900, 200, 700) : new Vector3(600, 120, 600)), shadow);

    /// <summary>Whether a type of building has a model here.</summary>
    public bool Has(UnitType type) => _models.ContainsKey(type.Model);

    /// <summary>Where smoke comes out of it, in m from the middle of its floor.</summary>
    public Vector3[] ChimneysOf(UnitType type) => Models[_models[type.Model]].Chimneys;

    /// <summary>
    /// How high a building stands. Without legs on the ground, under water at Flood. On legs above the highest water. On
    /// deep water it floats and goes up and down with the sea.
    /// </summary>
    public static float HeightOf(float ground, float level, bool legs, bool floats) => floats ? level + 0.2f : legs ? Math.Max(ground, Tide.FloodLevel / 1000f + 0.6f) : ground;

    /// <summary>Starts a new picture.</summary>
    /// <param name="seen">Below 1 the models are as coarse as if they were so much smaller on the screen.</param>
    public void Begin(Camera3D camera, float delta, float seen = 1)
    {
        foreach (Throng? group in _groups) group?.Begin();
        foreach (Throng? group in _shadows) group?.Begin();
        foreach (Throng list in _raised.Values) list.Begin();
        _legs?.Begin(); _decks?.Begin(); _floats?.Begin();
        if (_close != UnitModels.Close) { _close = UnitModels.Close; for (int n = 0; n < _groups.Length; n++) if (n % Levels < 2) _groups[n]?.Casts(_close); }
        _edges.Look(camera);
        _eye = camera.GlobalPosition;
        _points = (Weigh.Lines > 0 ? Weigh.Lines : camera.GetWindow().Size.Y * camera.GetViewport().Scaling3DScale) / (2 * Mathf.Tan(Mathf.DegToRad(camera.Fov) / 2)) * seen;
        _delta = delta;
        _clock += delta;
        _dress.Begin(_eye, _points, _clock);
        Stores.Begin();
    }

    /// <param name="slot">Its number in the match, for the parts that move.</param>
    /// <param name="place">The middle of its floor: see HeightOf.</param>
    /// <param name="ground">Height of the ground or sea bed under it.</param>
    /// <param name="aim">Direction its turret should point, in the world.</param>
    /// <param name="asleep">The sea or a lack of power has stopped it: the lights go out.</param>
    /// <param name="works">It is making something.</param>
    /// <param name="ready">A great weapon that can strike now.</param>
    /// <param name="unpowered">A defence without power: it is dark and its gun hangs.</param>
    /// <param name="burnt">0 for a whole building, 1 for a ruin.</param>
    /// <param name="age">Seconds since it was placed.</param>
    public void Draw(int slot, UnitType type, int team, int player, Vector3 place, float heading, float ground, bool legs, bool floats, float? aim = null, bool asleep = false, bool works = false, float burnt = 0, float age = 100, float footing = 0, float unfolded = 1, bool dark = false, bool ready = false, bool unpowered = false, int marks = 0)
    {
        int m = _models[type.Model];
        Model model = Models[m];
        float since = (float)(_clock - _fired[slot]);
        if (since < 1) aim = _shotWay[slot];
        Manner? manner = MannerOf(model);
        float rest = aim is { } world ? Mathf.Wrap(world - heading, -Mathf.Pi, Mathf.Pi) : LooksFor(slot, type, model, asleep || unpowered), most = aim != null ? 3 : 0.6f, push = aim != null ? 9 : 1.5f;
        if (aim is { } shown && _gunners[slot].Sees == null) _gunners[slot].Sees = new Sight(shown, 0.06f, 0.5f, true); // in the armoury nobody says more
        if (manner != null) (rest, most, push) = Mind(slot, manner, heading, since < 1 ? rest : LooksFor(slot, type, model, asleep || unpowered), asleep || unpowered);
        Basis? leans = Heave(slot, model, rest, most, push, asleep, works, unpowered, out float spins); // BuildingModels.Weight.cs
        float load = _bulk[slot].Load;
        bool wakes = Wakes(slot, type, manner, asleep || unpowered, since, out float awake);
        if (wakes) load = awake;
        spins = BuildingLife.Told(spins, load);
        bool dim = IsDim(slot, asleep);
        float sag = Sag(slot, unpowered);
        int light = dim ? unpowered ? 6 : 1 : dark ? 2 : works ? 7 : 0; // see building.gdshader
        if (model.Moves != 4) _door[slot] = Mathf.MoveToward(_door[slot], LetsOut(slot, works) && !asleep ? 1 : 0, _delta * 0.7f);
        float part = model.Moves switch { 1 => Mathf.SmoothStep(0, 1, _door[slot]) * 3.4f, 3 => Mathf.SmoothStep(0, 1, _door[slot]) * model.Slides, 2 => _door[slot] * 5.5f * Mathf.Sin((float)_clock * 0.35f + slot), _ => _turret[slot] };
        if (BuildingLife.Shows && part == 0 && !asleep)
        {
            // The lid of a silo that is nearly loaded stands open a little, and the needle of the uplink rises with its load.
            if (model.Own.Lives == 18) part = 0.45f * Mathf.SmoothStep(0.80f, 1, load) * (1 + 0.15f * Mathf.Sin((float)_clock * 0.8f));
            else if (model.Own.Lives == 12) part = 1.5f * load + 0.12f * Mathf.Sin(_bulk[slot].Turns);
        }
        // It is put together where it stands. A base that unfolds from its vehicle does the same, as long as the rules say.
        float risen = unfolded < 1 ? unfolded : Math.Clamp(age / SpanOf(type), 0, 1);
        _risen[slot] = risen;
        var turn = new Basis(Vector3.Up, heading);
        Basis shape = turn;
        if (leans is { } lean) shape *= lean;
        if (manner != null) shape = Crooked(slot, burnt, risen) * shape;
        (float kicked, int hand) = manner != null && model.Moves == 0 && model.Recoil < 9 && since < 4 ? Recoils(slot, manner, since) : (0, 0);
        if (manner != null) shape = Telling3(shape, _gunners[slot].Heat, _gunners[slot].Lift - manner.Built + (model.Recoil == 0 ? 0 : 0.02f * kicked), hand);
        var where = new Transform3D(shape, place + turn * model.Shift);
        _pose[slot] = where;
        if (risen >= 1 && burnt < 0.98f) Around?.Stands(slot, model.File, new Vector3(place.X, 0, place.Z) + turn * model.Shift, heading);
        _moves[slot] = new Color(part, model.Moves == 4 ? _door[slot] : -sag, 0, light + Math.Clamp(burnt, 0, 0.99f));
        if (!_edges.See(place, model.Long + 6)) return;
        float size = model.Long * _points / (place - _eye).Length() * (_close ? UnitModels.Closer : 1);
        int level = 0;
        while (level < Levels - 1 && size < (level == 2 && model.Light ? 220 : FinerAbove[level])) level++;
        // One that lies under the ground comes up when it has somebody to shoot at, and goes down again a little later.
        if (model.Moves == 4) _door[slot] = Mathf.MoveToward(_door[slot], (aim != null || works || since < 3) && !asleep ? 1 : 0, _delta * (since < 0.4f ? 8 : 1.6f)); // who fires is up
        float kick = model.Moves == 4 ? Mathf.SmoothStep(0, 1, _door[slot]) : sag > 0 ? -sag : model.Recoil > 9 ? since < 2.6f ? 1 : 0.97f * Mathf.SmoothStep(3.9f, 2.6f, since) : manner != null ? kicked : since < 0.5f ? Mathf.Sin(Mathf.Pi * Mathf.Pow(since / 0.5f, 0.35f)) : 0;
        if (manner != null && model.Moves == 0 && model.Recoil < 9) kick = Math.Max(0, kick) is var k && sag > 0.002f ? -sag : k;
        var pose = new Color(part, kick, spins, (wakes && light is 0 or 7 ? awake > 0.98f ? 5 : 3 : light is > 0 and < 7 || !model.Surge ? light : works ? 5 : ready ? 4 : 3) + Math.Clamp(burnt, 0, 0.99f));
        _moves[slot] = pose;
        Color colour = Paint.Of(team, player), marked = colour with { A = colour.A + marks };
        if (risen < 1)
        {
            PutRising(m, IsBrick(type), where, marked, pose, risen);
            if (model.Beside is { } ground_) PutRising(_models[ground_], IsBrick(type), where, colour, pose, risen);
        }
        else if (!InPieces.Contains(slot))
        {
            Load(m);
            Dress(slot, type, model, where, colour, pose, burnt, light is 0 or 7);
            _groups[m * Levels + level]!.Put(where, marked, pose);
            if (!_close || level > 1) _shadows[m]!.Put(where, colour, pose);
        }
        if (risen >= 1 && model.Beside is { } beside && _models[beside] is var b)
        {
            Load(b);
            _groups[b * Levels + level]!.Put(where, colour, pose);
            if (!_close || level > 1) _shadows[b]!.Put(where, colour, pose);
        }
        if (risen >= 1 && burnt < 0.55f && !legs && !floats && !type.OnWater && footing < 1.2f && _land != null && Dressing.Shows && (type.Guns.Length > 0 || type.Role is Role.Turret or Role.AntiAir or Role.Defence) && size > 34)
            Stores.Draw(slot, type, place, heading, colour, asleep || unpowered ? 0 : _gunners[slot].Mans, _gunners[slot].Shots, _clock, _points / (place - _eye).Length(), _dress);
        if (!(legs || floats || footing > 0) || type.OnWater) return;
        float wide = type.Wide * Map.CellSize / 1000f, deep = type.Deep * Map.CellSize / 1000f;
        // On a slope it stands on a foundation that goes down into the ground.
        float thick = legs || floats ? 0.5f : footing + 0.6f;
        _decks.Put(new Transform3D(turn * Basis.FromScale(new Vector3(wide, thick, deep)), place + Vector3.Down * (thick / 2 - (legs || floats ? 0 : 0.05f))), colour, default);
        if (!legs && !floats) return;
        if (floats)
        {
            for (int n = -1; n <= 1; n++)
                _floats.Put(new Transform3D(turn * new Basis(Vector3.Right, Mathf.Pi / 2) * Basis.FromScale(new Vector3(1.1f, deep * 0.96f, 1.1f)), place + turn * new Vector3(n * wide * 0.36f, -1.1f, 0)), colour, default);
            return;
        }
        float down = ground - 1, height = place.Y - 0.4f - down;
        int across = Math.Max(2, (int)(wide / 7) + 1), along = Math.Max(2, (int)(deep / 7) + 1);
        for (int x = 0; x < across; x++)
            for (int z = 0; z < along; z++)
            {
                if (x > 0 && x < across - 1 && z > 0 && z < along - 1) continue; // nobody sees those in the middle
                Vector3 foot = new((x / (across - 1f) - 0.5f) * (wide - 1.4f), 0, (z / (along - 1f) - 0.5f) * (deep - 1.4f));
                _legs.Put(new Transform3D(Basis.FromScale(new Vector3(1, height, 1)), new Vector3(place.X, down + height / 2, place.Z) + turn * foot), colour, default);
            }
    }

    public void End()
    {
        foreach (Throng? group in _groups) group?.End(); // some may be left out: see the constructor
        foreach (Throng? shadow in _shadows) shadow?.End();
        foreach (Throng list in _raised.Values) list.End();
        _dress.End();
        Stores.End();
        _legs.End();
        _decks.End();
        _floats.End();
    }

    // ---- For Breakage ----

    /// <summary>The model of a type, for whoever cuts it into pieces.</summary>
    public (Mesh[] Levels, ShaderMaterial Paint) SkinOf(UnitType type)
    {
        int m = _models[type.Model];
        Load(m);
        return (_meshes[m], _paints[m]);
    }

    /// <summary>Where a building stood when it was drawn last, and what its moving parts did.</summary>
    public (Transform3D Where, Color Moves) LastOf(int slot) => (_pose[slot], _moves[slot]);

    /// <summary>Where a point of a moving part is, as building.gdshader puts it.</summary>
    public static Vector3 Moved(UnitType type, Color moves, int part, Vector3 at, float lift = 0)
    {
        if (part == 0 || Models.FirstOrDefault(m => m.File == type.Model) is not { } model) return at;
        if (part == 3) return model.Axle + new Basis(model.Mill ? Vector3.Forward : Vector3.Up, moves.B) * (at - model.Axle);
        if (lift != 0 && moves.G >= 0 && MannerOf(model) is { } manner && part >= manner.Part) at = Lifted(manner, lift + manner.Built, at);
        return model.Moves switch
        {
            1 => at + Vector3.Up * moves.R, 2 => at + Vector3.Right * moves.R, 3 => at + Vector3.Right * Math.Sign(at.X) * moves.R,
            4 => model.Ring + new Basis(Vector3.Up, moves.R) * (at - Vector3.Up * 3.4f * (1 - moves.G) - model.Ring),
            _ => model.Ring + new Basis(Vector3.Up, moves.R) * (Hanging(model, moves.G, part, at) - model.Ring),
        };
    }

    private static Vector3 Hanging(Model model, float told, int part, Vector3 at)
    {
        if (told >= 0 || model.Sags.Part == 0 || part < model.Sags.Part) return at;
        var axle = new Vector3(0, model.Sags.Y, model.Sags.Z);
        return axle + new Basis(Vector3.Right, -told * model.Sags.Angle) * (at - axle);
    }

    /// <summary>The gun kicks back. Returns the muzzle, where the shot starts.</summary>
    public Vector3 Fire(int slot, UnitType type, Vector3 target, bool other)
    {
        Model model = Models[_models[type.Model]];
        Transform3D pose = _pose[slot];
        Vector3 ring = pose * model.Ring, end = model.Muzzle;
        if (other) end.X = -end.X;
        float heading = pose.Basis.GetEuler().Y;
        if (type.Guns.FirstOrDefault() is { } gun && gun.Flight is Flight.Shell or Flight.Lob or Flight.Bolt or Flight.Rocket or Flight.Missile) Push(slot, type, pose.Origin - target, Math.Clamp(gun.Damage * Math.Min(4, gun.Volley) / 160f, 0.1f, 1.6f));
        _fired[slot] = _clock;
        _shotWay[slot] = Mathf.Atan2(target.X - ring.X, target.Z - ring.Z);
        _turret[slot] = Mathf.RotateToward(_turret[slot], _turret[slot] + Mathf.AngleDifference(_turret[slot], _shotWay[slot] - heading), 1.2f);
        Fires(slot, model, type, pose * (model.Ring + Vector3.Up * 1.2f), target);
        if (MannerOf(model) is { } manner) end = Lifted(manner, _gunners[slot].Lift, model.Ring + end) - model.Ring;
        return pose * (model.Ring + new Basis(Vector3.Up, _turret[slot]) * end);
    }

    /// <summary>Its gun kicks back, without a shot that somebody else has to draw.</summary>
    public void Kick(int slot, float way) => (_fired[slot], _shotWay[slot]) = (_clock, way);

    /// <summary>Shows where a building would stand.</summary>
    /// <param name="place">The middle of its floor: see HeightOf.</param>
    /// <param name="colour">Dry, Floods, Deep or Refused.</param>
    public void Ghost(UnitType type, Vector3 place, bool turned, bool legs, Color colour)
    {
        _ghost.Mesh = SkinOf(type).Levels[1];
        var turn = new Basis(Vector3.Up, HeadingOf(turned));
        _ghost.Transform = new Transform3D(turn, place + turn * Models[_models[type.Model]].Shift);
        _ghostPaint.SetShaderParameter("tint", colour with { A = 0.75f });
        _ghost.Visible = true;
        string? beside = Models[_models[type.Model]].Beside;
        _ghostBeside.Visible = beside != null;
        if (beside != null) (_ghostBeside.Mesh, _ghostBeside.Transform) = (UnitModels.LoadLevels($"res://assets/buildings/{beside}.glb")[1], _ghost.Transform);
        _ghostDeck.Visible = legs && !type.OnWater;
        float wide = type.Wide * Map.CellSize / 1000f, deep = type.Deep * Map.CellSize / 1000f;
        _ghostDeck.Transform = new Transform3D(Basis.FromScale(new Vector3(wide, 0.5f, deep)), place + Vector3.Down * 0.25f);
    }

    public bool ShowsGhost => _ghost.Visible;
    public void HideGhost() => _ghost.Visible = _ghostBeside.Visible = _ghostDeck.Visible = false;

    /// <summary>Buildings of a side look towards the enemy.</summary>
    public static float HeadingOf(bool turned) => turned ? Mathf.Pi : 0;
}
