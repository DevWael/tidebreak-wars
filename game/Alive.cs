using Godot;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

/// <summary>What a unit is seen doing now, for <see cref="Alive.One"/>.</summary>
/// <param name="Id">Who it is: places in the lists are used again.</param>
/// <param name="Aims">It has a target.</param>
/// <param name="Digs">A gold truck that loads.</param>
/// <param name="Afloat">It swims or glides over water.</param>
public readonly record struct Doing(int Id, bool Moving, bool Aims, bool Digs, bool Afloat, float Health, bool Soviet, Color Coat);

/// <summary>
/// Vehicles that live: somebody looks out of the hatch, the turret looks around, the engine trembles and breathes, and the hull remembers mud, dust, snow and
/// water. All of it is for the eye: no rule, save or fingerprint knows of it. What moves is told to the shader (UnitModels.Alive.cs). docs/alive.md
/// </summary>
public sealed partial class Alive : Node3D
{
    /// <summary>What the ground does to a machine.</summary>
    public enum Soil : byte { Sand, Earth, Stone, Mud, Snow }

    private const float NearMen = 105, NearLife = 130; // m from the eye: farther away nobody sees somebody in a hatch, or an engine that trembles
    /// <summary>Off for pictures of how it was before.</summary>
    public static bool On { get; } = !OS.GetCmdlineUserArgs().Contains("--lifeless");

    private struct Habit
    {
        public int Id;                   // 1 more, so that 0 is nobody
        public Dirt Dirt;
        public Vector3 Place;
        public float Ground, Stood, Health, Load, Pace;
        public float Look, Tool, Spins, Runs, Nods;
        public float Hatch, Man, Sees, Turns; // how far the lid is open and he is up; where he looks, and where he will
        public double NextLook, Opens, Shuts, NextTurn, Alarm, Digs, Tries;
        public bool Glasses;
    }

    /// <summary>What does not change of a type. It is looked up once: by name for each vehicle in every picture it cost a third of a millisecond in a battle of 300.</summary>
    private sealed record Kind(float Half, float Middle, float HalfLong, float Wide, float Size, float Long, float Speed, float BeltLong, float BeltMiddle, Wheel[] Wheels, bool Looks, bool Lid, bool Turning, bool Tool, bool Raises, bool Gun, Pipe[] Pipes, bool Head, bool Smokes, bool Welds);

    private static readonly Dictionary<string, Vector3> Drivers = new() { ["wagon-fort"] = new(0.5f, 2.55f, 3.45f) }; // no text
    private readonly Kind?[] _kinds;
    private Kind Of(UnitType type)
    {
        if (_kinds[type.Index] is { } known) return known;
        Mount mount = UnitModels.MountOf(type);
        Rolls? rolls = UnitModels.RollsOf(type);
        float size = UnitModels.SizeOf(type);
        bool belts = rolls is { Belts: true };
        (float first, float last) = belts ? (rolls!.Wheels.Min(w => w.Z - w.Radius), rolls.Wheels.Max(w => w.Z + w.Radius)) : (0, 0);
        return _kinds[type.Index] = new Kind(mount.Half * 0.94f, (mount.Front + mount.Rear) / 2, (mount.Front - mount.Rear) / 2, belts ? rolls!.Wide * size : -1, size, UnitModels.LengthOf(type), type.Speed * Tide.TicksPerSecond / 1000f, (last - first) / 2 * size, ((last + first) / 2 * size) - (mount.Front + mount.Rear) / 2, belts || rolls == null ? [] : rolls.Wheels,
            UnitModels.LooksOf(type) != null, UnitModels.NeedsLid(type), UnitModels.Turning(type), UnitModels.HasTool(type), UnitModels.Raises(type), UnitModels.TurnsItsGun(type), UnitModels.PipesOf(type), UnitModels.HasHead(type), type.Model == "colossus", type.Tends > 0); // no text
    }

    private readonly Habit[] _all = new Habit[Snapshot.Capacity];
    private readonly UnitModels _units;
    private readonly Effects _effects;
    private readonly Map _map;
    private readonly Crew _crew;
    private readonly Throng _under;
    private readonly Random _luck = new(7);
    private Vector3 _eye;
    private double _clock;
    public Vector3 Eye => _eye;
    private float _delta, _level, _snows, _wets;
    private int _picture;
    private readonly bool _winter;

    public Alive(Landscape land, Map map, UnitModels units, Effects effects, int types)
    {
        _kinds = new Kind?[types];
        (_units, _effects, _map) = (units, effects, map);
        Aabb field = Landscape.Field(land, new Vector3(-50, -20, -50), new Vector3(600, 120, 600));
        _under = Throng.Under(this, new PlaneMesh { Size = new Vector2(2, 2) }, new ShaderMaterial { Shader = Ahead.Load<Shader>("res://under.gdshader"), RenderPriority = -3 }, field, GeometryInstance3D.ShadowCastingSetting.Off);
        AddChild(_crew = new Crew(field));
        // Most of the ground says what the dust of this coast looks like.
        int sand = 0, snow = 0, all = 0;
        for (int cell = 0; cell < map.Kind.Length; cell += 97)
        {
            Soil soil = SoilOf(cell);
            all++;
            if (soil == Soil.Sand) sand++;
            if (soil == Soil.Snow) snow++;
        }
        _winter = snow * 4 > all;
        units.Grounds(sand * 2 > all ? new Vector3(0.36f, 0.265f, 0.155f) : new Vector3(0.27f, 0.225f, 0.160f), sand * 2 > all ? new Vector3(0.130f, 0.092f, 0.055f) : new Vector3(0.072f, 0.056f, 0.038f));
    }

    private Soil SoilOf(int cell) => GroundKind.All[_map.Kind[cell]].Id switch
    {
        "snow" or "packed" or "ice" => Soil.Snow, "mud" or "mangrove" => Soil.Mud, "grass" or "meadow" or "field" or "farm" or "forest" or "jungle" => Soil.Earth, "rock" or "gravel" or "road" or "reef" => Soil.Stone, _ => Soil.Sand,
    };

    /// <summary>Starts a new picture.</summary>
    /// <param name="level">Of the sea, in m.</param>
    /// <param name="falls">Rain and snow that fall now, from 0 to 1.</param>
    public void Begin(Vector3 eye, double clock, float level, float delta, float rains, float snows)
    {
        (_eye, _clock, _level, _delta, _wets, _snows) = (eye, clock, level, delta, rains, snows);
        _picture++;
        _under.Begin();
        _crew.Begin(eye, _units.Points, clock);
    }

    public void End()
    {
        _under.End();
        _crew.End();
    }

    /// <summary>It is hit, or something goes up beside it: whoever looks out goes in.</summary>
    public void Alarm(int unit) => _all[unit].Alarm = _clock + 6 + 4 * _luck.NextDouble();

    /// <summary>A few times in a second for who is near enough to be seen with an open hatch.</summary>
    public bool Asks(int unit, Vector3 place) => (unit + _picture) % 8 == 0 && place.DistanceSquaredTo(_eye) < NearMen * NearMen;

    /// <summary>For pictures: what it fires from is up at once.</summary>
    public void Raise(int unit) => (_all[unit].Tool, _all[unit].Digs) = (1, _clock + 2.5);

    private float Any(float from, float to) => from + (to - from) * _luck.NextSingle();

    /// <summary>Call it for each vehicle in every picture, once it is drawn.</summary>
    /// <param name="land">For the height of the ground under it. Without one it stands on it.</param>
    /// <param name="turn">How the ground lets it stand.</param>
    public void One(int unit, UnitType type, Vector3 place, Landscape? land, Basis turn, in Doing now)
    {
        if (!On) return;
        ref Habit it = ref _all[unit];
        float away = place.DistanceTo(_eye);
        bool same = it.Id == now.Id + 1 && it.Place == place; // most of an army stands
        float ground = same ? it.Ground : land?.HeightAt(place.X, place.Z) ?? place.Y;
        if (it.Id != now.Id + 1) Born(ref it, unit, now, place, ground);
        float way = new Vector2(place.X - it.Place.X, place.Z - it.Place.Z).Length();
        if (way > 12) way = 0; // it was carried
        (it.Place, it.Ground) = (place, ground);
        it.Stood = way > 0.002f || now.Moving ? 0 : it.Stood + _delta;
        if (now.Health < it.Health - 0.001f) Alarm(unit);
        it.Health = now.Health;
        // What it remembers changes slowly, so each has its turn once in 12 pictures.
        it.Load += way;
        if ((unit + _picture) % 12 == 0) { Soils(ref it, place, ground, it.Load, _delta * 12, now); it.Load = 0; _units.Soil(unit, it.Dirt); }

        Kind kind = Of(type);
        bool seen = _units.Sees(place, kind.Long);
        if (seen) Under(kind, place, ground, turn, away);
        if (seen && away < NearLife || (unit + _picture) % 4 == 0) Turns(ref it, unit, type, kind, now, seen ? away : 999, way);
        if (seen && away < NearMen && kind.Looks) Hatch(ref it, unit, type, kind, now);
        else if (it.Hatch > 0) (it.Hatch, it.Man) = (0, 0);
        // Who drives in the open is always there, and looks where it goes.
        if (seen && away < NearMen && now.Health > 0 && Drivers.TryGetValue(type.Model, out Vector3 seat))
            _crew.Stand(unit + Snapshot.Capacity, new Transform3D(_units.TurnOf(unit), _units.PlaceOn(unit, seat)), now.Soviet, false, 1, 0.45f * Mathf.Sin((float)(_clock % 3600) * 0.6f + unit) * Mathf.Sin((float)(_clock % 3600) * 0.23f), now.Coat);
        if ((away < NearLife || kind.Raises) && (kind.Looks || kind.Turning || kind.Tool || kind.Head)) _units.Moves(unit, it.Hatch, it.Spins, it.Tool);
    }

    /// <summary>It is seen for the first time. It comes from somewhere: a new machine has a little of the ground on it already.</summary>
    private void Born(ref Habit it, int unit, in Doing now, Vector3 place, float ground)
    {
        it = new Habit { Id = now.Id + 1, Place = place, Health = now.Health, NextLook = _clock + Any(1, 5), Opens = _clock + Any(1, 4), NextTurn = _clock + 2, Glasses = _luck.Next(2) == 0 };
        float luck = _luck.NextSingle();
        it.Dirt = _winter ? new Dirt { Snow = 0.30f + 0.25f * luck, Mud = 0.22f } : SoilOf(CellAt(place)) switch
        {
            Soil.Sand => new Dirt { Dust = 0.42f + 0.25f * luck, Mud = 0.10f },
            Soil.Snow => new Dirt { Snow = 0.30f + 0.25f * luck, Mud = 0.2f },
            Soil.Mud => new Dirt { Mud = 0.5f + 0.2f * luck, Dust = 0.1f },
            _ => new Dirt { Mud = 0.24f + 0.2f * luck, Dust = 0.22f + 0.12f * luck },
        };
        _units.Soil(unit, it.Dirt);
        _units.Idles(unit, 0, 0);
    }

    private int CellAt(Vector3 place) => _map.CellAt((int)(place.X * 1000), (int)(place.Z * 1000));

    private void Soils(ref Habit it, Vector3 place, float ground, float way, float time, in Doing now)
    {
        ref Dirt dirt = ref it.Dirt;
        static void To(ref float value, float goal, float part) => value += (goal - value) * (1 - MathF.Exp(-Math.Max(0, part)));
        float deep = Math.Min(_level - ground, now.Afloat ? 0.9f : 3.9f);
        if (deep > 0.08f)
        {
            // Water takes off what it reaches, and stands as high on the hull as it was deep.
            dirt.High = Math.Max(dirt.High, deep + 0.12f);
            dirt.Wet = 1;
            float washes = way / 22 * Math.Clamp(deep, 0.2f, 1.2f) + time / 60;
            To(ref dirt.Mud, 0.10f, washes);
            To(ref dirt.Dust, 0.12f, washes * 0.6f);
            To(ref dirt.Snow, 0, washes);
            return;
        }
        dirt.Wet = Math.Max(0, dirt.Wet - time / 42);
        if (dirt.Wet <= 0 && dirt.Mud + dirt.Dust > 0.75f) dirt.High = 0; // the line that the water left is covered again
        Soil soil = SoilOf(CellAt(place));
        bool shore = soil != Soil.Stone && soil != Soil.Snow && ground < _level + 0.45f;
        if (shore || soil == Soil.Mud) To(ref dirt.Mud, 1, way / (soil == Soil.Mud ? 45 : 75));
        else if (soil == Soil.Snow) { To(ref dirt.Snow, 0.85f, way / 90); To(ref dirt.Dust, 0.05f, way / 120); }
        else if (soil == Soil.Sand) { To(ref dirt.Dust, 1, way / 160); To(ref dirt.Mud, 0.25f, way / 260); }
        else if (soil == Soil.Earth) { To(ref dirt.Mud, 0.42f + 0.5f * _wets, way / 170); To(ref dirt.Dust, 0.38f * (1 - _wets), way / 240); }
        else { To(ref dirt.Dust, 0.42f, way / 260); To(ref dirt.Mud, 0.18f, way / 200); }
        if (_wets > 0) { To(ref dirt.Dust, 0.08f, _wets * time / 40); To(ref dirt.Snow, 0, _wets * time / 40); }
        if (_snows > 0) To(ref dirt.Snow, 0.95f, _snows * (1 + it.Stood * 0.02f) * time / 70);
        else if (!_winter && soil != Soil.Snow) To(ref dirt.Snow, 0, time / 50);
    }

    /// <summary>The close shade under it. A hull that glides has a softer one.</summary>
    private void Under(Kind kind, Vector3 place, float ground, Basis turn, float away)
    {
        if (ground < _level - 0.25f || away > 420) return;
        float size = kind.Size, off = place.Y - ground, dark = Math.Clamp(1 - off * 0.35f, 0, 1) * Mathf.SmoothStep(420, 330, away), soft = 0.55f + 0.4f * Math.Max(0, off);
        if (dark <= 0) return;
        Vector3 middle = place + turn * new Vector3(0, 0.02f - off, kind.Middle);
        _under.Put(new Transform3D(turn, middle), new Color(kind.Half, kind.HalfLong, kind.Wide, 0.42f * size), new Color(dark, soft, kind.BeltLong, kind.BeltMiddle));
        if (away > 150) return;
        foreach (Wheel wheel in kind.Wheels)
            for (int side = -1; side <= 1; side += 2)
                _under.Put(new Transform3D(turn, place + turn * new Vector3(side * wheel.X * size, 0.03f - off, wheel.Z * size)), new Color(0.20f * size, wheel.Radius * size * 0.52f, -1, 0), new Color(1.5f * dark, 0.30f, 0, 0));
    }

    /// <summary>The turret looks around, drums turn, tools go down, and the engine trembles.</summary>
    private void Turns(ref Habit it, int unit, UnitType type, Kind kind, in Doing now, float away, float way)
    {
        if (now.Aims || now.Moving || it.Stood < 1.2f || _clock < it.Alarm) { it.Look = 0; it.NextLook = Math.Max(it.NextLook, _clock + Any(0.5f, 2.5f)); }
        else if (_clock > it.NextLook && (kind.Gun || kind.Head))
        {
            // From one side to the other, and back ahead every now and then. So slowly that nobody may think that it has found somebody: what aims is there in half a second.
            float from = it.Look;
            it.Look = _luck.Next(4) == 0 ? 0.001f : Any(0.40f, 0.95f) * (it.Look > 0.01f ? -1 : it.Look < -0.01f ? 1 : _luck.Next(2) * 2 - 1);
            it.NextLook = _clock + Math.Abs(it.Look - from) / 0.34 + Any(0.6f, 2.2f);
        }
        if (away < NearLife && now.Health > 0) Breathes(ref it, unit, kind, now, way);
        float shakes = away > 60 ? 0 : (it.Stood > 0.4f ? 0.0042f : 0.0025f) * Mathf.SmoothStep(60, 35, away) * Math.Clamp(9 / kind.Long, 0.6f, 1.3f);
        _units.Idles(unit, it.Look, shakes);
        if (kind.Head)
        {
            // It looks where the crew would turn a turret, and at once at whoever it has found.
            float to = now.Aims || now.Moving ? 0 : Math.Clamp(it.Look / 0.74f, -1, 1);
            it.Nods = Mathf.Lerp(it.Nods, to, 1 - Mathf.Exp(-(now.Aims ? 7 : 1.4f) * _delta));
            it.Tool = Mathf.PosMod(0.49f * it.Nods, 1);
            return;
        }
        if (kind.Raises)
        {
            // It rises before the first shot and stays up for a moment after the last one.
            if (now.Aims) it.Digs = _clock + 2.5;
            it.Tool = Mathf.MoveToward(it.Tool, _clock < it.Digs ? 1 : 0, (_clock < it.Digs ? 1.8f : 0.6f) * _delta);
            return;
        }
        if (away > NearLife) return;
        if (now.Digs) it.Digs = _clock + 1.2;
        bool digs = _clock < it.Digs;
        // Now and then the driver tries out what he works with.
        if (it.Stood < 1.5f) it.Tries = _clock + Any(1.5f, 6);
        else if (_clock > it.Tries + 3) it.Tries = _clock + Any(7, 16);
        bool tries = _clock > it.Tries;
        if (kind.Turning)
        {
            it.Runs = Mathf.MoveToward(it.Runs, digs ? 0.6f : tries ? 0.22f : 0, 0.35f * _delta);
            it.Spins = Mathf.PosMod(it.Spins + it.Runs * _delta + way * 0.055f, 1);
        }
        if (kind.Welds)
        {
            // The arm of a workshop never waits: down to the work, a seam, up again.
            float at = Mathf.PosMod((float)_clock * 0.19f + unit * 0.37f, 1), down = it.Stood < 1.5f ? 0 : Mathf.SmoothStep(0.05f, 0.3f, at) * Mathf.SmoothStep(0.95f, 0.75f, at);
            it.Tool = Mathf.Lerp(it.Tool, down * (0.93f + 0.07f * Mathf.Sin((float)_clock * 5)), 1 - Mathf.Exp(-4 * _delta));
            if (down > 0.98f && away < NearLife && Mathf.Sin((float)_clock * 6.3f) > -0.3f) _effects.Spark(_units.TipDown(unit, type, it.Tool), _delta * 3);
            return;
        }
        if (kind.Tool) it.Tool = Mathf.Lerp(it.Tool, digs ? 0.5f + 0.5f * Mathf.Sin((float)_clock * 1.9f + unit) : tries ? 0.85f : it.Stood > 1.5f || type.Role != Role.GoldTruck ? 0 : 0.32f, 1 - Mathf.Exp(-3.2f * _delta));
    }

    /// <summary>The engine breathes: thin and slow at rest, a dark cloud when it pulls away. In the cold it is white.</summary>
    private void Breathes(ref Habit it, int unit, Kind kind, in Doing now, float way)
    {
        if (now.Afloat || _delta <= 0) return;
        float speed = way / _delta, pulls = Math.Clamp((speed - it.Pace) / Math.Max(2, kind.Speed), kind.Smokes ? 0.34f : 0, 1); // two funnels never rest
        it.Pace = Mathf.Lerp(it.Pace, speed, 1 - Mathf.Exp(-1.7f * _delta));
        Pipe[] pipes = kind.Pipes;
        // It breathes in strokes, each engine in its own time.
        float stroke = 0.55f + 0.45f * Mathf.Sin((float)_clock * 2.1f + unit * 1.9f), rate = (speed > 0.5f ? 3.5f : 6.5f * stroke) + 26 * pulls;
        if (_luck.NextSingle() > rate * _delta) return;
        Pipe pipe = pipes[_luck.Next(pipes.Length)];
        _effects.Breath(_units.PlaceOn(unit, pipe.Place), _units.TurnOf(unit) * pipe.Way.Normalized(), Math.Clamp(kind.Long / 9.5f, 0.6f, 1.5f), pulls, _winter || _snows > 0);
    }

    /// <summary>Somebody comes up, looks around and goes down again. With an enemy or a hit he is inside at once.</summary>
    private void Hatch(ref Habit it, int unit, UnitType type, Kind kind, in Doing now)
    {
        bool danger = now.Aims || _clock < it.Alarm || now.Health < 0.45f || now.Afloat;
        if (danger) (it.Opens, it.Shuts) = (Math.Max(it.Opens, _clock + Any(5, 12)), 0);
        else if (_clock > it.Opens && it.Shuts < _clock)
        {
            if (it.Man > 0) it.Opens = _clock + Any(5, 14); // he has seen enough
            else { it.Shuts = _clock + Any(12, 30); (it.Glasses, it.Turns, it.NextTurn) = (_luck.Next(5) < 2, Any(-0.5f, 0.5f), _clock + 1.5); }
        }
        bool out_ = !danger && _clock < it.Shuts;
        // The lid first, then the man; inside again the other way round.
        it.Hatch = Mathf.MoveToward(it.Hatch, out_ || it.Man > 0.25f ? 1 : 0, _delta * (danger ? 5 : 1.7f));
        it.Man = Mathf.MoveToward(it.Man, out_ && it.Hatch > 0.75f ? 1 : 0, _delta * (danger ? 5 : 1.15f));
        if (kind.Lid) _crew.Lid(_units.RimOf(unit, type), Mathf.SmoothStep(0, 1, it.Hatch));
        if (it.Man <= 0) return;
        if (_clock > it.NextTurn) (it.Turns, it.NextTurn) = (Any(-1.25f, 1.25f), _clock + Any(1.6f, 4.5f));
        it.Sees = Mathf.Lerp(it.Sees, it.Turns, 1 - Mathf.Exp(-2.6f * _delta));
        _crew.Stand(unit, _units.RimOf(unit, type), now.Soviet, it.Glasses, Mathf.SmoothStep(0, 1, it.Man), it.Sees, now.Coat);
    }

    /// <summary>For the self-test: how dirty it is, and how far somebody looks out.</summary>
    internal (Dirt Dirt, float Man, float Look) Of(int unit) => (_all[unit].Dirt, _all[unit].Man, _all[unit].Look);
}
