using Godot;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

/// <summary>What the screen shows of the fourth campaign besides units and goals: a copy, because the rules work beside the drawing.</summary>
/// <param name="Clothes">The model of who looks like something else than his type, by his slot, with his id.</param>
/// <param name="Host">The slot of who pours tea, or -1, and Reach how far nobody shoots around him, in m.</param>
/// <param name="Windows">So many of All windows are lit where somebody sleeps. All is 0 when nobody does.</param>
/// <param name="Glasses">The slot of who carries the glasses, or -1.</param>
/// <param name="Dive">A place under the sea that the camera wants to see, and since when, in seconds.</param>
public sealed record VillageView((int Slot, int Id, string Model)[] Clothes, int Host, float Reach, int Windows, int All, (Vector3 Place, float Since, float For)? Dive)
{
    public static VillageView? Of(Match match)
    {
        if (match.Mission is not { } mission || match.MissionPlan is not { } plan) return null;
        var clothes = match.DressedUnits().Select(u => (u.Slot, match.World.IdOf(u.Slot), u.Model)).ToArray();
        (Vector3, float, float)? dive = null;
        for (int n = 0; n < plan.Events.Length; n++)
            if (mission.Happened[n] >= 0 && Array.Find(plan.Events[n].Do, d => d.Dive != null) is { } deed)
                dive = (Snapshot.OnGround(match.World.Map, match.PlaceOf(deed.Dive!)), (match.World.Tick - mission.Happened[n]) / (float)Tide.TicksPerSecond, deed.Seconds);
        if (clothes.Length == 0 && dive == null && plan.Quiet == null && plan.Truce == null) return null;
        return new(clothes, match.TruceOf(), match.World.TruceReach / 1000f, mission.Windows, plan.Quiet?.Windows ?? 0, dive);
    }
}

// Station Twelve: carts, chairs, a door, a village that sleeps, and the way down at the end. What happens is decided in Match.Missions.Village.cs.
public partial class Battle
{
    private readonly Dictionary<int, MeshInstance3D> _dressed = [];
    private readonly Dictionary<int, ChairModel> _chairs = [];
    private readonly Dictionary<int, DoorModel> _doors = [];
    private readonly HashSet<int> _dressedNow = [];
    private Vector3[]? _sleepers;                           // the homes that are dark, in the order in which they wake up
    private int _awake = -1;
    private float _diveWatch;                               // from 0 to 1: how far the camera is on its way down
    private Transform3D _diveEye;

    /// <summary>Draws who looks like something else. False: he is as all of his type.</summary>
    private bool DrawDressed(int i, Vector3 place, Basis turn, float delta)
    {
        if (Now.Village is not { Clothes: { Length: > 0 } clothes } village) return false;
        int at = clothes.Length - 1; // by hand: a function that remembers the unit would be made anew for each one
        while (at >= 0 && clothes[at].Slot != i) at--;
        if (at < 0) return false;
        if (!_dressed.TryGetValue(clothes[at].Id, out MeshInstance3D? body))
            AddChild(_dressed[clothes[at].Id] = body = new MeshInstance3D { Mesh = UnitModels.LoadLevels($"res://assets/scenery/{clothes[at].Model}.glb")[1], MaterialOverride = Scenery.Paint(clothes[at].Model) });
        // The wheels are old, and so is the road.
        float shakes = Now.Moving[i] ? 0.05f * Mathf.Sin((float)_clock * 13 + i) : 0;
        body.Transform = new Transform3D(turn * new Basis(Vector3.Back, shakes * 0.5f) * Basis.FromScale(Vector3.One * 1.75f), place + Vector3.Up * Mathf.Abs(shakes));
        body.Visible = true;
        _dressedNow.Add(clothes[at].Id);
        if (i == village.Host)
        {
            float beat = 0.5f + 0.5f * Mathf.Sin((float)_clock * 1.7f);
            Ring(place + Vector3.Up * 1.2f, Vector3.Up, village.Reach, 0.9f, new Color(1f, 0.83f, 0.45f, 0.62f + 0.18f * beat));
            Ring(place + Vector3.Up * 1.2f, Vector3.Up, village.Reach * (0.25f + 0.72f * (float)(_clock * 0.22 % 1)), 0.3f, new Color(1f, 0.83f, 0.45f, 0.34f * (1 - (float)(_clock * 0.22 % 1))));
            if (!Now.Moving[i]) _effects.Vent(place + turn * new Vector3(0.6f, 5.0f, 0.9f), Vector3.Up * 1.6f, 0.5f, 3, delta);
        }
        if (Now.Health[i] < 0.6f) _effects.Burn(place + Vector3.Up * 2, 0.7f - Now.Health[i], delta);
        return true;
    }

    private void DrawVillage(float level, float delta)
    {
        foreach ((int id, MeshInstance3D body) in _dressed) if (!_dressedNow.Contains(id)) body.Visible = false;
        _dressedNow.Clear();
        if (Now.Village is { All: > 0 } village) Wake(village);
    }

    private void DrawChair(int n, int owner, Vector3 foot, float delta)
    {
        if (!_chairs.TryGetValue(n, out ChairModel? chair)) AddChild(_chairs[n] = chair = new ChairModel(foot, n));
        bool swims = Mission!.Things![n].Then is { } then && Match.Mission!.Happened[Array.FindIndex(Mission.Events, e => e.Id == then)] >= 0;
        chair.Show(owner == 0 ? null : owner == 1 ? Sides.ColourOf(Player) : Sides.ColourOf(Match.Setup.Players.Length - 1), swims && WaterLevel > foot.Y + 0.4f ? WaterLevel : null, _clock, delta);
        if (owner != 0 && !swims) Ring(foot + Vector3.Up * 0.7f, Vector3.Up, 10, 0.7f, new Color(owner == 1 ? Sides.ColourOf(Player) : Sides.ColourOf(Match.Setup.Players.Length - 1), 0.9f));
        if (owner == 0) Ring(foot + Vector3.Up * 0.7f, Vector3.Up, 9 + 0.8f * Mathf.Sin((float)_clock * 2.4f), 0.5f, new Color(1f, 0.95f, 0.8f, 0.55f));
    }

    private void DrawDoor(int n, bool open, Vector3 foot, float delta)
    {
        DoorModel door = DoorAt(n, foot);
        door.Show(open, _clock, delta);
        if (open && _night is { } night) night.Glow(door.Position + new Vector3(0, 0, 9), 26, new Color(1f, 0.72f, 0.36f) * 0.9f);
    }

    /// <summary>Development only: the door stands open, for the pictures of the menu.</summary>
    internal void OpenDoor() => DoorAt(-1, Vector3.Zero).Show(true, 0, 60);

    private DoorModel DoorAt(int n, Vector3 foot)
    {
        if (!_doors.TryGetValue(n, out DoorModel? door))
        {
            Landscape.Thing? gate = _terrain.Land.Things.Where(t => t.Name == "sunk-door").Cast<Landscape.Thing?>().FirstOrDefault();
            (Vector3 at, float turn) = gate is { } g ? (new Vector3(g.X, _terrain.Land.HeightAt(g.X, g.Z), g.Z), g.Turn) : (foot, 0);
            AddChild(_doors[n] = door = new DoorModel { Position = at, Rotation = new Vector3(0, turn, 0) });
        }
        return door;
    }

    /// <summary>In this village everybody sleeps, and only the windows burn that somebody has woken up.</summary>
    private void Wake(VillageView village)
    {
        if (_terrain.Scenery == null) return;
        if (_sleepers == null)
        {
            int[] place = Mission!.Places[Mission.Quiet!.Place];
            var middle = new Vector3(place[0], 0, place[1]);
            _sleepers = [.. _homes.Where(h => !h.Beacon && (h.Place with { Y = 0 }).DistanceTo(middle) < place[2]).Select(h => h.Place).OrderBy(h => (h.X * 12.9898f + h.Z * 78.233f) % 17)];
        }
        if (_awake == village.Windows) return;
        if (_awake >= 0) _sounds.Play("ready");
        _awake = village.Windows;
        // One house for the first windows, then more and more, and with the last one all of them.
        int lit = _awake >= village.All ? _sleepers.Length : _awake * _awake;
        for (int n = 0; n < _sleepers.Length; n++) _terrain.Scenery.Dim(_sleepers[n], n >= lit);
    }

    private bool Sleeps(Vector3 home) => _sleepers != null && Now.Village is { All: > 0 } village && Array.IndexOf(_sleepers, home) is >= 0 and var n && n >= (village.Windows >= village.All ? _sleepers.Length : village.Windows * village.Windows);

    /// <summary>The camera is in the hand of the story: it goes under the sea, to the door with the light.</summary>
    internal bool InDive => _diveWatch > 0;

    /// <summary>At the very end the view goes down to a place on the floor of the sea. Whoever moves it himself has it back.</summary>
    private bool WatchesDive(float delta)
    {
        if (Now.Village?.Dive is not { } dive || _finale != null || !CanDive || Watching && Replay != null) { _diveWatch = 0; return false; }
        if (_diveWatch == 0) { _diveEye = Camera.GlobalTransform; Dress(false); HudHidden = true; Selected.Clear(); }
        _diveWatch = Math.Min(1, _diveWatch + delta / 5.5f);
        float along = Mathf.SmoothStep(0, 1, _diveWatch), since = dive.Since + (float)_sinceTick;
        Vector3 door = _doors.Values.FirstOrDefault()?.Position ?? dive.Place, look = door + new Vector3(0, 4.2f, 0);
        Vector3 end = door + new Vector3(5 - 0.35f * since, 3.4f, 34 - 1.5f * Math.Max(0, since - 3)), high = door + new Vector3(12, 46, 96);
        // First over the water, and then in one line through it.
        Transform3D over = new Transform3D(Basis.Identity, high).LookingAt(look, Vector3.Up), under = new Transform3D(Basis.Identity, end).LookingAt(look, Vector3.Up);
        Camera.GlobalTransform = along < 0.5f ? _diveEye.InterpolateWith(over, Mathf.SmoothStep(0, 1, along * 2)) : over.InterpolateWith(under, Mathf.SmoothStep(0, 1, along * 2 - 1));
        return true;
    }
}

/// <summary>A café table with chairs under a parasol in the colour of whoever sits there. When the sea has it, it swims away.</summary>
public partial class ChairModel : Node3D
{
    private readonly Node3D _set = new(), _shade = new();
    private readonly StandardMaterial3D _cloth = new() { Roughness = 0.9f, CullMode = BaseMaterial3D.CullModeEnum.Disabled }, _white = new() { AlbedoColor = new Color(0.93f, 0.90f, 0.82f), Roughness = 0.9f, CullMode = BaseMaterial3D.CullModeEnum.Disabled };
    private readonly Vector3 _foot;
    private readonly int _number;
    private float _open, _drift;

    public ChairModel(Vector3 foot, int number)
    {
        (_foot, _number, Position) = (foot, number, foot);
        AddChild(_set);
        Scale = Vector3.One * 1.3f;
        Piece("tea-table", new(0, 0, 0), 0, 1.15f);
        for (int n = 0; n < 3; n++) { float way = n * Mathf.Tau / 3 + 0.5f; Piece("cafe-chair", new Vector3(Mathf.Sin(way), 0, Mathf.Cos(way)) * 3.7f, way + Mathf.Pi, 1.25f); }
        _set.AddChild(_shade);
        _shade.AddChild(new MeshInstance3D { Mesh = new CylinderMesh { TopRadius = 0.10f, BottomRadius = 0.12f, Height = 7.4f, RadialSegments = 8 }, MaterialOverride = new StandardMaterial3D { AlbedoColor = new Color(0.36f, 0.24f, 0.13f), Roughness = 0.8f }, Position = new(0, 3.7f, 0) });
        // Twelve pieces of cloth, every third one white.
        for (int part = 0; part < 2; part++)
        {
            var tool = new SurfaceTool();
            tool.Begin(Mesh.PrimitiveType.Triangles);
            for (int n = 0; n < 12; n++)
            {
                if (n % 3 == 2 != (part == 1)) continue;
                Vector3 top = new(0, 8.0f, 0), a = Rim(n), b = Rim(n + 1), low = Vector3.Down * 0.55f;
                foreach (Vector3 corner in (ReadOnlySpan<Vector3>)[top, a, b, a, a + low, b, b, a + low, b + low]) tool.AddVertex(corner);
            }
            tool.GenerateNormals();
            _shade.AddChild(new MeshInstance3D { Mesh = tool.Commit(), MaterialOverride = part == 0 ? _cloth : _white });
        }
        Rotation = new Vector3(0, number * 1.7f, 0);
        Visible = false;
    }

    private static Vector3 Rim(int n) => new(4.9f * Mathf.Sin(n * Mathf.Tau / 12), 6.3f, 4.9f * Mathf.Cos(n * Mathf.Tau / 12));

    private void Piece(string name, Vector3 place, float turn, float size) => _set.AddChild(new MeshInstance3D { Mesh = UnitModels.LoadLevels($"res://assets/scenery/{name}.glb")[1], MaterialOverride = Scenery.Paint(name), Position = place, Rotation = new Vector3(0, turn, 0), Scale = Vector3.One * size });

    /// <summary>Every frame.</summary>
    /// <param name="colour">Of whoever has the place, or null.</param>
    /// <param name="water">The height of the sea when it carries everything away.</param>
    public void Show(Color? colour, float? water, double clock, float delta)
    {
        _open = Mathf.MoveToward(_open, colour == null ? 0 : 1, delta * 1.6f);
        Visible = _open > 0;
        if (colour is { } paint) _cloth.AlbedoColor = _cloth.AlbedoColor.Lerp(paint, 1 - Mathf.Exp(-6 * delta));
        // It pops open like an umbrella.
        float pop = _open * (1 + 0.35f * Mathf.Sin(_open * Mathf.Pi));
        _shade.Scale = new Vector3(Math.Max(0.05f, pop), Math.Max(0.05f, 0.4f + 0.6f * _open), Math.Max(0.05f, pop));
        if (water is not { } level) { _set.Transform = Transform3D.Identity; return; }
        _drift += delta;
        float far = 1.1f * _drift, wave = (float)clock * 1.3f + _number;
        Position = _foot + new Vector3(Mathf.Sin(_number * 2.1f) * far, level - _foot.Y - 0.9f + 0.18f * Mathf.Sin(wave), far);
        _set.Basis = Basis.FromEuler(new Vector3(0.16f * Mathf.Sin(wave * 0.8f), _drift * 0.12f, 0.20f * Mathf.Cos(wave * 0.7f)));
    }
}

/// <summary>The two leaves of the door in the rock. They open slowly, and warm light falls out.</summary>
public partial class DoorModel : Node3D
{
    private readonly Node3D _left, _right;
    private readonly OmniLight3D _lamp = new() { LightColor = new Color(1f, 0.70f, 0.36f), OmniRange = 34, LightEnergy = 0, Position = new(0, 6, 1), ShadowEnabled = false };
    private readonly StandardMaterial3D _inside = new() { ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded, AlbedoColor = new Color(0.05f, 0.03f, 0.02f),
        AlbedoTexture = new GradientTexture2D { Fill = GradientTexture2D.FillEnum.Radial, FillFrom = new(0.36f, 0.34f), FillTo = new(1.0f, 0.95f), Width = 128, Height = 128, Gradient = new Gradient { Offsets = [0, 0.35f, 1], Colors = [new Color(1, 0.95f, 0.82f), new Color(0.86f, 0.55f, 0.27f), new Color(0.26f, 0.11f, 0.05f)] } } };
    private readonly MeshInstance3D _glass;
    private readonly Node3D _room = new();
    private float _open;

    private void Put(string name, Vector3 place, float turn, float size) => _room.AddChild(new MeshInstance3D { Mesh = UnitModels.LoadLevels($"res://assets/scenery/{name}.glb")[1], MaterialOverride = Scenery.Paint(name), Position = place, Rotation = new Vector3(0, turn, 0), Scale = Vector3.One * size });

    public DoorModel()
    {
        (_left, _right) = (Leaf(-4, 1), Leaf(4, -1));
        AddChild(_lamp);
        // The room behind it is a picture of light with a table before it: nobody goes further in than the eye.
        AddChild(new MeshInstance3D { Mesh = new QuadMesh { Size = new(8.6f, 10.4f) }, MaterialOverride = _inside, Position = new(0, 5.7f, -0.9f) });
        AddChild(_room);
        Put("tea-table", new(-1.5f, 0.6f, 1.6f), 0.4f, 0.62f);
        Put("cafe-chair", new(-3.1f, 0.6f, 1.5f), 1.4f, 0.8f);
        Put("cafe-chair", new(0.3f, 0.6f, 1.5f), -1.3f, 0.8f);
        // A lamp on a chain.
        var brass = new StandardMaterial3D { AlbedoColor = new Color(0.62f, 0.42f, 0.16f), Metallic = 0.6f, Roughness = 0.35f };
        _room.AddChild(new MeshInstance3D { Mesh = new CylinderMesh { TopRadius = 0.04f, BottomRadius = 0.04f, Height = 3 }, MaterialOverride = brass, Position = new(-1.2f, 9.2f, 0.3f) });
        _room.AddChild(new MeshInstance3D { Mesh = new CylinderMesh { TopRadius = 0.15f, BottomRadius = 0.8f, Height = 0.7f, RadialSegments = 20 }, MaterialOverride = brass, Position = new(-1.2f, 7.5f, 0.3f) });
        _room.AddChild(new MeshInstance3D { Mesh = new SphereMesh { Radius = 0.42f, Height = 0.84f }, MaterialOverride = new StandardMaterial3D { ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded, AlbedoColor = new Color(2.6f, 2.0f, 1.2f) }, Position = new(-1.2f, 7.1f, 0.3f) });
        // The counter stands before the rock that comes through the floor there: seven boards, and a top of brass.
        for (int n = 0; n < 7; n++) _room.AddChild(new MeshInstance3D { Mesh = new BoxMesh { Size = new(0.855f, 2.3f, 0.3f) }, MaterialOverride = new StandardMaterial3D { AlbedoColor = n % 2 == 0 ? new Color(0.10f, 0.42f, 0.44f) : new Color(0.08f, 0.34f, 0.37f), Roughness = 0.7f }, Position = new(-1.3f + n * 0.85f, 1.75f, 0.35f) });
        _room.AddChild(new MeshInstance3D { Mesh = new BoxMesh { Size = new(6.2f, 0.16f, 0.6f) }, MaterialOverride = brass, Position = new(1.25f, 2.95f, 0.4f) });
        // One glass of tea on the threshold: it is there when everybody has gone.
        AddChild(_glass = new MeshInstance3D { Mesh = new CylinderMesh { TopRadius = 0.42f, BottomRadius = 0.30f, Height = 1.1f, RadialSegments = 20 }, Position = new(1.9f, 1.2f, 2.3f), Visible = false,
            MaterialOverride = new StandardMaterial3D { AlbedoColor = new Color(0.72f, 0.22f, 0.05f, 0.92f), Transparency = BaseMaterial3D.TransparencyEnum.Alpha, Roughness = 0.08f, EmissionEnabled = true, Emission = new Color(0.9f, 0.32f, 0.08f), EmissionEnergyMultiplier = 0.7f } });
    }

    private Node3D Leaf(float x, float way)
    {
        var hinge = new Node3D { Position = new(x, 0.6f, 3.2f) };
        hinge.AddChild(new MeshInstance3D { Mesh = UnitModels.LoadLevels("res://assets/scenery/sunk-leaf.glb")[1], MaterialOverride = Scenery.Paint("sunk-leaf"), Scale = new(way, 1, 1) });
        AddChild(hinge);
        return hinge;
    }

    /// <summary>Every frame.</summary>
    public void Show(bool open, double clock, float delta)
    {
        _open = Mathf.MoveToward(_open, open ? 1 : 0, delta * 0.16f);
        float far = Mathf.SmoothStep(0, 1, _open), breath = 0.92f + 0.08f * Mathf.Sin((float)clock * 2.2f);
        (_left.Rotation, _right.Rotation) = (new Vector3(0, -far * 1.75f, 0), new Vector3(0, far * 1.75f, 0));
        _lamp.LightEnergy = 5.5f * far * breath;
        _inside.AlbedoColor = new Color(0.05f, 0.03f, 0.02f).Lerp(new Color(1.7f, 1.5f, 1.25f), far * breath);
        _room.Visible = _open > 0.02f;
        _glass.Visible = _open > 0.5f;
    }
}
