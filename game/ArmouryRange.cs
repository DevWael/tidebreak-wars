using Godot;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

/// <summary>Whom a word of the cards means, as a picture and as an opponent: "Tanks" is a tank of the other union.</summary>
/// <param name="Word">The English word on the card.</param>
public sealed record ArmouryFoe(string Word, UnitType Type, int Count);

// The range: a shore beside the hall. What is tried there are real units in a real match: they aim, hit, drown and die as in every other one.
public sealed partial class ArmouryView
{
    private const float PostX = 872;                       // m: where one stands who tries something
    private const double Rests = 5.5;                      // s until somebody who was lost comes again

    private sealed class Tried(UnitType type, byte player, Vector2 off, bool fights)
    {
        public readonly UnitType Type = type;
        public readonly byte Player = player;
        public readonly Vector2 Off = off;                  // from the post of its side
        public readonly bool Fights = fights;
        public int Unit = -1, Id = -1;
        public double Lost = -1;
    }

    private readonly List<Tried> _tried = [];
    private UnitType? _type;
    private ArmouryFoe? _foe;
    private double _began;
    private bool _led;                                      // the player has given an order himself
    private double _again = -1;

    public bool OnRange => _type != null;
    public UnitType? TriedType => _type;
    public ArmouryFoe? Foe => _foe;
    public int Count { get; private set; } = 1;
    /// <summary>The units of the player that stand there now.</summary>
    public IEnumerable<int> Own => _tried.Where(t => t.Player == 0 && Stands(t)).Select(t => t.Unit);
    public IEnumerable<int> Everybody => _tried.Where(Stands).Select(t => t.Unit);

    private World World => Battle.Match.World;
    private bool Stands(Tried one) => one.Unit >= 0 && World.Alive[one.Unit] && World.IdOf(one.Unit) == one.Id;

    // ---- Whom it meets ----

    /// <summary>What both unions build belongs to the half of the hall from which it was taken.</summary>
    private bool IsSoviet(UnitType type) => Chosen is { } one && one.Type == type ? !one.IsNato : type.Army == "soviet" || Country.Find(type.Army)?.Union == Union.Soviet;

    private static readonly Dictionary<string, (string Nato, string Soviet)> _faces = new()
    {
        ["soldiers"] = ("riflemen", "conscripts"), ["missile soldiers"] = ("missile-team", "grenadiers"), ["engineers"] = ("engineers", "sappers"), ["snipers"] = ("longshot", "longshot"), // no text
        ["tanks"] = ("halberd", "bulwark"), ["vehicles"] = ("skiff-lancer", "mule"), ["artillery"] = ("gun-truck", "thunderhead"), ["jammers"] = ("hush", "static"),
        ["ships"] = ("lamplighter", "groundswell"), ["submarines"] = ("moray", "pike"), ["boats"] = ("coxswain", "splinter"),
        ["aircraft"] = ("hammerhead", "boar"), ["fighters"] = ("kestrel", "comet"), ["bombers"] = ("nightjar", "zeppelin"), ["drones"] = ("shrike", "hornets"), ["scouts"] = ("gull", "sparrow"),
        ["buildings"] = ("barracks", "drill-hall"), ["turrets"] = ("sentinel-turret", "pillbox"), ["anti-air"] = ("skyguard", "flak-tower"), ["power plants"] = ("fusion-plant", "heat-plant"), ["extractors"] = ("brine-extractor", "bunker-extractor"), // no text
        ["lasers"] = ("lightkeeper", "lightkeeper"), ["lightning"] = ("storm-coil", "storm-coil"), ["fire"] = ("stoker", "stoker"), ["missiles"] = ("missile-team", "grenadiers"), ["radar"] = ("radar-uplink", "tech-works"),
    };
    // What else the cards call them.
    private static readonly (string Part, string Face)[] _words =
    [
        ("missile soldiers", "missile soldiers"), ("anti-air", "anti-air"), ("against aircraft", "anti-air"), ("flak", "anti-air"), ("snipers", "snipers"), ("soldiers", "soldiers"), ("engineers", "engineers"), ("submarines", "submarines"), ("small boats", "boats"), // no text
        ("hovercraft", "vehicles"), ("guns of ships", "ships"), ("warships", "ships"), ("ships", "ships"), ("tanks", "tanks"), ("slow units", "tanks"), ("artillery", "artillery"), ("long guns", "artillery"), ("vehicles", "vehicles"), ("fighters", "fighters"), // no text
        ("bombers", "bombers"), ("scout", "scouts"), ("drones", "drones"), ("aircraft", "aircraft"), ("jammers", "jammers"), ("turrets", "turrets"), ("power plants", "power plants"), ("extractors", "extractors"), ("bases", "buildings"), ("buildings", "buildings"), // no text
        ("lasers", "lasers"), ("lightning", "lightning"), ("fire", "fire"), ("missiles", "missiles"), ("rockets", "missiles"), ("radar", "radar"), ("groups", "soldiers"), ("many", "soldiers"), ("everybody", "tanks"), ("everything", "tanks"), ("all enemies", "tanks"), ("units", "vehicles"), ("enemies", "vehicles"), // no text
    ];

    /// <summary>The words of a card as pictures: each of another kind, and no more than fit.</summary>
    public List<ArmouryFoe> FoesOf(UnitType type, bool strong, int most = 4)
    {
        Catalogue types = World.Types;
        string english = strong ? type.Strong : type.Weak;
        bool nato = IsSoviet(type); // the others
        var found = new List<ArmouryFoe>();
        foreach (string word in english.Split(", ", StringSplitOptions.RemoveEmptyEntries))
        {
            string low = word.ToLowerInvariant();
            UnitType? foe = types.All.FirstOrDefault(t => t.Name.Equals(word, StringComparison.OrdinalIgnoreCase));
            if (foe == null && _words.FirstOrDefault(w => low.Contains(w.Part)).Face is { } face) foe = types[types.Find(nato ? _faces[face].Nato : _faces[face].Soviet)];
            int count = low.StartsWith("groups") || low.StartsWith("many") || low.StartsWith("large groups") ? 4 : low.StartsWith("two") ? 2 : 1;
            if (foe != null && !found.Any(f => f.Type == foe)) found.Add(new ArmouryFoe(word, foe, count));
        }
        return found[..Math.Min(most, found.Count)];
    }

    // Three doors for a spy: the lights, the small map and the next unit.
    private static readonly string[] _robbedOfNato = ["fusion-plant", "radar-uplink", "barracks"], _robbedOfSoviet = ["heat-plant", "tech-works", "drill-hall"];

    /// <summary>What somebody finds on the range at first: up to three that his weapon is made for, and that do not shoot back.</summary>
    private List<UnitType> Targets(UnitType type)
    {
        Catalogue types = World.Types;
        bool nato = IsSoviet(type);
        string[] all = ["tanks", "vehicles", "soldiers", "ships", "aircraft", "buildings"];
        UnitType[] those = [.. all.Select(f => types[types.Find(nato ? _faces[f].Nato : _faces[f].Soviet)])];
        if (type.Robs) return [.. (nato ? _robbedOfNato : _robbedOfSoviet).Select(id => types[types.Find(id)])];
        if (type.Damage == 0 && type.Brood < 0) return type.Hacks > 0 ? [types[types.Find(nato ? "fusion-plant" : "heat-plant")]] : [];
        return [.. those.Where(t => types.Against(type.Index, t.Index) > 0).OrderByDescending(t => types.Against(type.Index, t.Index) * type.Prefers[(int)t.Armour]).Take(3)];
    }

    // ---- To begin ----

    /// <summary>Puts it on the shore. Without a foe there are targets that hold still, else both sides fight.</summary>
    public void Try(UnitType type, string coat, ArmouryFoe? foe, int count)
    {
        (_type, _foe, Count, _led, _again) = (type, foe, count, false, -1);
        _coat = coat;
        Battle.SkipTo(World.Tick); // the rules rest
        Clear();
        Need(type);
        string other = IsSoviet(type) ? "usa" : "russia";
        Paint.Wear(coat, foe is { } named && Country.Find(named.Type.Army) is { } own ? own.Id : other);
        // The Soviet Union stays red also when it is ours.
        PlayerSetup[] both = Battle.Match.Setup.Players;
        Sides.Choose(Battle.Match.Setup with { Players = [both[0] with { Colour = other == "usa" ? 1 : 0 }, both[1] with { Colour = other == "usa" ? 0 : 1 }] });
        for (int n = 0; n < count; n++) _tried.Add(new Tried(type, 0, Beside(n, count, type), true));
        if (foe != null)
        {
            Need(foe.Type);
            int many = foe.Count;
            for (int n = 0; n < many; n++) _tried.Add(new Tried(foe.Type, 1, Beside(n, many, foe.Type), true));
        }
        else
        {
            List<UnitType> targets = Targets(type);
            for (int n = 0; n < targets.Count; n++) { Need(targets[n]); _tried.Add(new Tried(targets[n], 1, new Vector2(0, (n % 2 == 0 ? 1 : -1) * ((n + 1) / 2) * (type.Robs ? 46 : 24)), false)); }
        }
        foreach (Tried one in _tried) Put(one);
        if (foe == null && type.Damage > 0 && World.Types.Against(type.Index, World.Types.Find("barracks")) > 0) Fence(type);
        _began = Eye.Clock;
        Battle.ReadForShow();
        Battle.ShowRings(true);
        ShowWays();
        LookAtRange();
        BeginBelow();
        _middle = null;

        static Vector2 Beside(int n, int of, UnitType type) => new(0, (n - (of - 1) / 2f) * (type.IsBuilding ? type.Deep * 2 + 6 : 7 + UnitModels.LengthOf(type) * 0.75f));
    }
    private string _coat = "usa";

    // ---- The wall ----

    private (int From, int To)? _fence;
    private double _broken = -1;

    /// <summary>For whoever can break one: a wall beside the targets, towards the land. A click on it is an order to shoot at it.</summary>
    private void Fence(UnitType type)
    {
        float along = Math.Clamp(ReachOf(type) * 0.6f, 16, 80);
        int z = type.IsBuilding ? 212 : 204;
        _fence = (World.Map.CellAt((int)((PostX + along) * 1000), z * 1000), World.Map.CellAt((int)((PostX + along) * 1000), (z + 18) * 1000));
        _broken = -1;
        Battle.Match.Fence(1, _fence.Value.From, _fence.Value.To);
    }

    /// <summary>A wall with a hole is whole again after a while.</summary>
    private void MendFence()
    {
        if (_fence is not { } fence) return;
        if (World.Walls.Any(w => w.Gone)) { if (_broken < 0) _broken = Eye.Clock; } else _broken = -1;
        if (_broken < 0 || Eye.Clock - _broken < Rests * 2 || World.Shots.Count > 0) return;
        _broken = -1;
        Battle.Match.TakeWalls();
        Battle.Match.Fence(1, fence.From, fence.To);
    }

    public void SetCount(int count) { if (_type != null) Try(_type, _coat, _foe, count); }

    public void LeaveRange()
    {
        Battle.SkipTo(World.Tick);
        Clear();
        (_type, _foe, _part, Eye.Pace) = (null, null, Part.None, 1);
        GiveSeaBack();
        Battle.ReadForShow();
        Battle.ShowRings(false);
        if (_ways != null) _ways.Visible = false;
        if (_ring != null) _ring.Visible = false;
    }

    private void Clear()
    {
        for (int i = 0; i < World.Count; i++) Battle.Match.Take(i);
        Battle.Match.Sweep();
        _fence = null;
        _tried.Clear();
        Battle.Selected.Clear();
    }

    /// <summary>How far it shoots, in m, or how far it does what it does.</summary>
    private float ReachOf(UnitType type)
    {
        int far = type.Damage > 0 ? World.RangeOf(0, type.Index) : Math.Max(type.Hacks, Math.Max(type.Tends, type.Jams));
        return far / 1000f;
    }

    /// <summary>Where somebody stands: who swims in the deep, buildings on the high shore, and everybody else on the flats, or on the beach while the sea is over them.</summary>
    private Vector2 PostOf(Tried one)
    {
        UnitType type = one.Type;
        bool own = one.Player == 0;
        float far = Math.Clamp(ReachOf(_type!) * 0.78f, _type!.Mover == Mover.Foot ? 12 : 20, 170);
        // Who shoots further than it sees has nobody here who looks for it.
        if (_type.Damage > 0) far = Math.Max(Math.Min(far, _type.Sight / 1000f * 0.88f), _type.Guns[0].Least / 1000f + 6);
        if (_foe != null) far = Math.Clamp(Math.Max(ReachOf(_type), ReachOf(_foe.Type)) * 1.06f, 26, 190);
        float shore = LaneOf(_type), z = type.Mover == Mover.Ship || type.OnWater ? Math.Max(296, shore) : type.Mover == Mover.Air ? shore : type.IsBuilding ? 160 : Math.Min(shore, 246);
        if (type.Mover is Mover.Land or Mover.Foot or Mover.Hover && !own && type.IsBuilding == false) z = Math.Min(z, 240);
        // With another way to go down to the sea there is less left along it.
        float down = own ? 0 : z - shore, along = own ? 0 : Math.Max(8, MathF.Sqrt(Math.Max(64, far * far - down * down)));
        if (_type.Robs && !own) along = Math.Max(along, 42); // a building is wide, and he must not stand in its wall
        return new Vector2(PostX + along, z) + one.Off * (type.Mover == Mover.Ship ? 1 : 1);

        float LaneOf(UnitType who) => who.Dives > 0 ? 350 : who.Mover == Mover.Ship || who.OnWater ? 308 : who.IsBuilding ? 190 : who.Robs ? 206 : who.IsGiant ? 236 : who.Mover == Mover.Air ? 236 : IsWet(who) ? 158 : 250;
        bool IsWet(UnitType who) => World.Map.IsClosed(who.Mover, World.Map.CellAt((int)(PostX * 1000), 250_000), World.Tick) || World.Map.IsClosed(who.Mover, World.Map.CellAt((int)(PostX * 1000) + 40_000, 240_000), World.Tick);
    }

    private void Put(Tried one)
    {
        Vector2 at = PostOf(one);
        at = new Vector2(Mathf.Clamp(at.X, 800, 1170), Mathf.Clamp(at.Y, 60, 392));
        int cell = World.Map.CellAt((int)(at.X * 1000), (int)(at.Y * 1000));
        if (!one.Type.IsBuilding && one.Type.Mover != Mover.Air && World.Map.IsClosed(one.Type.Mover, cell, World.Tick)) cell = World.Map.CellAt((int)(at.X * 1000), one.Type.Mover == Mover.Ship ? 330_000 : 150_000);
        one.Unit = World.Add(one.Type.Index, one.Player, cell, quietly: true);
        if (one.Unit < 0) return;
        one.Id = World.IdOf(one.Unit);
        one.Lost = -1;
        (World.FaceX[one.Unit], World.FaceY[one.Unit]) = (one.Player == 0 ? 1000 : -1000, 0);
        World.Charge(one.Unit);
        if (!one.Fights) Give(one.Player, OrderKind.SetStance, (int)Stance.HoldFire, -1, one.Unit);
        if (_foe != null) Give(one.Player, OrderKind.SetStance, (int)Stance.Aggressive, -1, one.Unit);
    }

    private void Give(byte player, OrderKind kind, int cell, int target, params int[] units)
    {
        if (units.Length > 0) Battle.Match.Give(new Command(player, kind, cell, target < 0 ? -1 : World.IdOf(target), [.. units.Select(World.IdOf)]));
    }

    // ---- While it goes on ----

    private void RunRange()
    {
        if (_type == null) return;
        double since = Eye.Clock - _began;
        Battle.SkipTo(World.Tick);
        foreach (Tried one in _tried) if (one.Lost < 0 && !Stands(one)) one.Lost = Eye.Clock;
        if (_foe == null)
        {
            // Targets come again, and so does whoever was lost.
            foreach (Tried one in _tried) if (one.Lost >= 0 && Eye.Clock - one.Lost > Rests) { Put(one); if (one.Player == 0) _led = false; }
            if (_type.Robs) NewLocks();
            foreach (Tried one in _tried.Where(t => t.Player == 0 && Stands(t)))
            {
                if (one.Type.Ammo > 0 && World.Ammo[one.Unit] == 0) World.Ammo[one.Unit] = one.Type.Ammo; // no airfield is needed here
                if (!_led && since > 0.8 && !HoldsFire && (_type.Robs ? World.TargetOf(one.Unit) : World.Aim[one.Unit]) < 0 && World.Tick % 20 == 0 && _tried.FirstOrDefault(t => t.Player == 1 && Stands(t) && World.LocksLeft(t.Unit) == 0) is { } prey) Give(0, OrderKind.Attack, -1, prey.Unit, one.Unit);
            }
        }
        else
        {
            bool over = !_tried.Any(t => t.Player == 0 && Stands(t)) || !_tried.Any(t => t.Player == 1 && Stands(t));
            if (over && _again < 0) _again = Eye.Clock + Rests + 1;
            if (over && Eye.Clock > _again) { Try(_type, _coat, _foe, Count); return; }
            foreach (Tried one in _tried.Where(Stands)) if (one.Type.Ammo > 0 && World.Ammo[one.Unit] == 0) World.Ammo[one.Unit] = one.Type.Ammo;
            if (!over && since > 0.9 && World.Tick % 30 == 0)
                foreach (byte side in (ReadOnlySpan<byte>)[0, 1])
                {
                    if (side == 0 && _led) continue;
                    int[] ready = [.. _tried.Where(t => t.Player == side && Stands(t) && !t.Type.IsBuilding && World.Aim[t.Unit] < 0).Select(t => t.Unit)];
                    int foe = _tried.First(t => t.Player != side && Stands(t)).Unit;
                    if (ready.Length > 0) Give(side, OrderKind.AttackMove, World.CellOf(foe), -1, ready);
                }
        }
        MendFence();
        DrawRing();
        // The view goes along with them, and whoever moves it himself keeps what he has.
        int[] all = [.. Everybody];
        if (all.Length == 0) { _middle = null; return; }
        Vector3 now = all.Aggregate(Vector3.Zero, (sum, u) => sum + Battle.PlaceOf(u)) / all.Length;
        if (_middle is { } was && all.Length == _many && !Directed) WantedAt += new Vector3(now.X - was.X, 0, now.Z - was.Z) * 0.8f;
        (_middle, _many) = (now, all.Length);
    }
    private Vector3? _middle;                               // of all who are there, and how many they are
    private int _many;

    /// <summary>A robbed building is as new after a while, so that it can be robbed again.</summary>
    private void NewLocks()
    {
        foreach (Tried one in _tried.Where(t => t.Player == 1 && Stands(t) && World.LocksLeft(t.Unit) > 0))
        {
            if (World.LocksLeft(one.Unit) > World.LockTicks - (int)(Rests * 2) * Tide.TicksPerSecond) continue;
            Battle.Match.Take(one.Unit);
            Put(one);
        }
    }

    /// <summary>A click on the range: whoever is there is attacked, and else it goes there.</summary>
    public void Order(Vector2 screen)
    {
        if (_type == null || _type.IsBuilding && Battle.FoeAt(screen) < 0 && Battle.WallUnder(screen) < 0) return;
        Battle.SkipTo(World.Tick);
        int[] own = [.. Own];
        if (own.Length == 0) return;
        _led = true;
        if (Battle.FoeAt(screen) is >= 0 and var foe) { Give(0, OrderKind.Attack, -1, foe, own); Battle.MarkForShow(Battle.PlaceOf(foe), true); return; }
        if (_fence != null && Battle.WallUnder(screen) is >= 0 and var wall) { Give(0, OrderKind.ForceFire, wall, -1, own); Battle.MarkForShow(Battle.GroundUnder(screen) ?? Battle.PlaceOf(own[0]), true); return; }
        if (Battle.GroundUnder(screen) is not { } place) return;
        Give(0, OrderKind.Move, Battle.CellOf(place), -1, own);
        Battle.MarkForShow(place, false);
    }

    public bool HasAbility => _type is { } type && type.Ability != Ability.None;
    public void UseAbility()
    {
        Battle.SkipTo(World.Tick);
        foreach (int unit in Own.ToArray()) { World.AbilityReady[unit] = 0; Give(0, OrderKind.Ability, World.CellOf(unit), -1, unit); }
    }

    public void LookAtRange()
    {
        Tried[] own = [.. _tried.Where(t => t.Player == 0 && Stands(t))], other = [.. _tried.Where(t => t.Player == 1 && Stands(t))];
        Vector3 Mean(Tried[] of) => of.Length == 0 ? new Vector3(PostX + 30, 0, 240) : of.Aggregate(Vector3.Zero, (sum, t) => sum + new Vector3(World.X[t.Unit], 0, World.Y[t.Unit]) / 1000f) / of.Length;
        Vector3 me = Mean(own), them = Mean(other);
        float apart = me.DistanceTo(them), size = _type!.IsGiant ? 60 : SizeOf(_type);
        WantedAt = me.Lerp(them, 0.42f) with { Y = 4 + (_type.Mover == Mover.Air ? 7 : 0) + (_type.IsGiant ? 14 : 0) };
        (WantedYaw, WantedPitch, WantedFar) = (High ? -1.72f : -1.95f, -0.26f, Math.Clamp(apart * 0.80f + 7 + size * 0.7f, 24, 190));
        static float SizeOf(UnitType type) => type.IsBuilding ? type.Wide * 2 : UnitModels.LengthOf(type);
    }

    // ---- The sea ----

    /// <summary>Whether the player wants high water.</summary>
    public bool High { get; private set; }
    public bool SeaMoves { get; private set; }

    public void SetSea(bool high)
    {
        High = high;
        ShowWays();
    }

    private const int Low = Tide.RisingAt / 2, Full = (Tide.FloodAt + Tide.FallingAt) / 2;
    private float _seaStep;

    /// <summary>The sea comes in three seconds and not in ninety, and then it stays.</summary>
    private void RunSea(float delta)
    {
        SeaClock sea = World.Map.Clock;
        int now = sea.At(World.Tick), wanted = High ? Full : Low, left = (wanted - now + Tide.Cycle) % Tide.Cycle;
        if (left == 0) { SeaMoves = false; return; }
        // The phase that is wanted already: it only has to stay.
        if (sea.Phase(World.Tick) == (High ? TidePhase.Flood : TidePhase.Ebb)) { Battle.TurnSea(wanted - now); SeaMoves = false; return; }
        SeaMoves = true;
        _seaStep += delta * 620;
        // What lies before the sea begins to move, and after it has stopped, is passed at once.
        int turns = High ? Tide.RisingAt : Tide.FallingAt;
        if (sea.Phase(World.Tick) is TidePhase.Ebb or TidePhase.Flood) { Battle.TurnSea((turns - now + Tide.Cycle) % Tide.Cycle); return; }
        int step = Math.Min((int)_seaStep, left);
        _seaStep -= step;
        if (step > 0) Battle.TurnSea(step);
    }

    // ---- How far it shoots, and where it can go ----

    private MeshInstance3D? _ring;
    private ImmediateMesh? _line;
    private Decal? _ways;
    private double _waysUntil;
    private int _waysAt = -1;
    private const int WaysX = 800, WaysZ = 90, WaysWide = 370, WaysHigh = 300; // m

    private void DrawRing()
    {
        if (_ring == null) AddChild(_ring = new MeshInstance3D { Mesh = _line = new ImmediateMesh(), CastShadow = GeometryInstance3D.ShadowCastingSetting.Off, MaterialOverride = new StandardMaterial3D { ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded, VertexColorUseAsAlbedo = true, Transparency = BaseMaterial3D.TransparencyEnum.Alpha, CullMode = BaseMaterial3D.CullModeEnum.Disabled } });
        float far = ReachOf(_type!);
        int unit = Own.FirstOrDefault(-1);
        _ring.Visible = far > 0 && unit >= 0 && !Below;
        if (!_ring.Visible) return;
        Vector3 middle = Battle.PlaceOf(unit);
        _line!.ClearSurfaces();
        _line.SurfaceBegin(Mesh.PrimitiveType.TriangleStrip);
        const int parts = 220;
        for (int n = 0; n <= parts; n++)
        {
            float angle = n * Mathf.Tau / parts, sin = Mathf.Sin(angle), cos = Mathf.Cos(angle);
            foreach (float off in (ReadOnlySpan<float>)[-0.55f, 0.55f])
            {
                float x = middle.X + (far + off) * sin, z = middle.Z + (far + off) * cos;
                _line.SurfaceSetColor(new Color(1.0f, 0.80f, 0.36f, 0.85f));
                _line.SurfaceAddVertex(new Vector3(x, Battle.GroundBelow(new Vector3(x, 0, z)) + 0.45f, z));
            }
        }
        _line.SurfaceEnd();
    }

    private void ShowWays() => (_waysUntil, _waysAt) = (Eye.Clock + 5.5, -1);

    /// <summary>For some seconds the ground is green where it can go now, and one sees how the sea takes it or gives it.</summary>
    private void DrawWays()
    {
        if (_type == null || _type.IsBuilding || _type.Mover == Mover.Air) { if (_ways != null) _ways.Visible = false; return; }
        if (SeaMoves) _waysUntil = Eye.Clock + 4;
        float shown = Mathf.Clamp((float)(_waysUntil - Eye.Clock) / 1.2f, 0, 1);
        if (_ways == null) AddChild(_ways = new Decal { Size = new Vector3(WaysWide, 60, WaysHigh), Position = new Vector3(WaysX + WaysWide / 2f, 5, WaysZ + WaysHigh / 2f), UpperFade = 0.001f, LowerFade = 0.001f, CullMask = Battle.OnlyGround });
        _ways.Visible = shown > 0;
        if (shown <= 0) return;
        _ways.AlbedoMix = 0.75f * shown;
        _ways.EmissionEnergy = 0.9f * shown;
        int level = World.Map.Clock.Level(World.Tick) / 60;
        if (level == _waysAt) return;
        _waysAt = level;
        // A line of light where it ends, that fades inwards. A carpet of colour would hide what stands on it.
        const int wide = WaysWide / 2, high = WaysHigh / 2, deep = 7;
        var far = new int[wide * high]; // how many steps to where it cannot go
        for (int y = 0, at = 0; y < high; y++)
            for (int x = 0; x < wide; x++, at++)
            {
                int cell = World.Map.CellAt((WaysX + x * 2 + 1) * 1000, (WaysZ + y * 2 + 1) * 1000);
                far[at] = World.Map.IsClosed(_type.Mover, cell, World.Tick) || World.Map.IsBarred(_type.Mover, cell) ? 0 : deep;
            }
        for (int pass = 0; pass < 2; pass++)
            for (int n = 0; n < far.Length; n++)
            {
                int at = pass == 0 ? n : far.Length - 1 - n, back = pass == 0 ? -1 : 1, x = at % wide, y = at / wide;
                if (x + back is >= 0 and < wide) far[at] = Math.Min(far[at], far[at + back] + 1);
                if (y + back is >= 0 and < high) far[at] = Math.Min(far[at], far[at + back * wide] + 1);
            }
        var points = new byte[far.Length * 4];
        for (int at = 0; at < far.Length; at++)
            (points[at * 4], points[at * 4 + 1], points[at * 4 + 2], points[at * 4 + 3]) = (70, 235, 120, far[at] == 0 ? (byte)0 : (byte)(far[at] <= 1 ? 255 : 26 + 130 * (deep - far[at]) / deep));
        ImageTexture picture = ImageTexture.CreateFromImage(Image.CreateFromData(wide, high, false, Image.Format.Rgba8, points));
        var shine = new byte[points.Length]; // the light of a decal does not know how clear its picture is
        for (int at = 0; at < points.Length; at += 4)
            (shine[at], shine[at + 1], shine[at + 2], shine[at + 3]) = ((byte)(points[at] * points[at + 3] / 255), (byte)(points[at + 1] * points[at + 3] / 255), (byte)(points[at + 2] * points[at + 3] / 255), 255);
        (_ways.TextureAlbedo, _ways.TextureEmission) = (picture, ImageTexture.CreateFromImage(Image.CreateFromData(wide, high, false, Image.Format.Rgba8, shine)));
    }
}
