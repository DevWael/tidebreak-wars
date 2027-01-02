using Godot;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

// Draws the units, wrecks, rings and vents of the battle.
public partial class Battle
{
    private VentModel[] _vents = [];
    private readonly List<(int Unit, UnitType Type, int Team, int Player, Vector3 Place, float Heading, double Born, bool Drowned)> _wrecks = [];
    private readonly UnitModels _units;
    private readonly Effects _effects;
    private readonly MissileModels _missiles;
    private MultiMeshInstance3D _ringDraw = null!;
    private readonly Vector3[] _up = new Vector3[Snapshot.Capacity];
    private Throng _rings = null!;
    private Vector3 _mark;
    private Color _markColour;
    private Terrain _terrain = null!;
    private WeatherView _weather = null!;
    public WeatherView Weather => _weather;
    private BridgeView? _bridges;

    public float WaterLevel
    {
        get
        {
            // Each man asks for it in each picture, and between two ticks the answer is the same.
            if (_seaOf != (Now, Now.Tick)) (_seaOf, _seaNow) = ((Now, Now.Tick), SeaAt(Tides, Now.Tick));
            return _seaNow + _lift;
        }
    }
    private (Snapshot? Of, int Tick) _seaOf;
    private float _seaNow;

    private void LeaveTrails()
    {
        for (int i = 0; i < Now.Count; i++)
        {
            if (!Now.Alive[i] || Now.Kind[i] is Mover.Fixed or Mover.Foot or Mover.Air) continue;
            UnitType type = Match.World.Types[Now.Type[i]];
            if (UnitModels.Walks(type) && Now.Place[i].Y > WaterLevel - 0.3f) continue; // feet leave prints and no tracks: Treads
            (float wide, float broad, bool rolls) = UnitModels.TracksOf(type);
            _terrain.Trails.Follow(i, Now.Kind[i], type.Speed, Now.Place[i], Now.Heading[i], WaterLevel, type.Reach / 1000f, Now.Depths[i] == Depth.Under, Now.Kind[i] == Mover.Ship ? _sailing.HullOf(type) : default, wide, broad, rolls);
        }
        for (int i = 0; i < Now.Count; i++)
            if (Now.Alive[i] && Now.Kind[i] == Mover.Fixed && Match.World.Types[Now.Type[i]] is { Wide: > 3 } built && Now.Place[i].Y > WaterLevel && _terrain.Trails.Wear(i, Now.Place[i], built.Wide * 2, built.Deep * 2)) _terrain.Scenery?.MakeRoom(Now.Place[i], built.Wide, built.Deep);
        // The water boils over what just sank.
        foreach ((_, UnitType type, _, _, Vector3 place, _, double born, bool drowned) in _wrecks)
            if (drowned || place.Y < WaterLevel - 0.3f) _terrain.Trails.Stain(place, (type.Mover == Mover.Ship ? 11 : 6) * (1 - 0.6f * (float)(_clock - born) / Stays(type.Mover, drowned)), true, 210);
        _terrain.Trails.Fade(WaterLevel);
    }

    /// <summary>How a unit stands: tanks and hovercraft follow the ground, ships and floating hovercraft rock on the waves.</summary>
    private Basis Stand(int i, Vector3 place, float heading, float level, float delta)
    {
        if (Now.Kind[i] == Mover.Foot) { _up[i] = Vector3.Up; return new Basis(Vector3.Up, heading); }
        bool ship = Now.Kind[i] == Mover.Ship, floats = ship ? place.Y - Rides(i, Match.World.Types[Now.Type[i]]) < level - 0.8f : Now.Kind[i] == Mover.Hover && place.Y < level + 0.4f || Now.Carried[i] && _terrain.Land.HeightAt(place.X, place.Z) < level - 0.2f; // a stranded ship lies still, one that rose on its wings does not
        Vector3 ahead = new(Mathf.Sin(heading), 0, Mathf.Cos(heading)), side = new(ahead.Z, 0, -ahead.X), up = Vector3.Up, goes = ahead;
        ref (Vector3 Place, float Heading, Vector3 Up) lies = ref _lies[i];
        // Who stands still stands on the same slope as in the last picture. Now and then it is asked again, for a bridge may have fallen.
        if (!floats && !ship && lies.Place == place && lies.Heading == heading && (i + (long)Engine.GetProcessFrames()) % 16 != 0) up = lies.Up;
        else if (!floats && !ship)
        {
            float here = HeightAt(place.X, place.Z);
            ahead.Y = Lean(place, ahead, 3.4f, here);
            side.Y = Lean(place, side, 2.2f, here);
            up = ahead.Cross(side).Normalized();
            lies = (place, heading, up);
        }
        // A heavy machine tips over an edge, it does not jump.
        up = _up[i] == Vector3.Zero ? up : _up[i].Lerp(up, 1 - Mathf.Exp(-4 * delta)).Normalized();
        _up[i] = up;
        Basis turn = Upright(up, goes);
        bool same = i < _before.Count && _before.Alive[i] && _before.Id[i] == Now.Id[i];
        if (ship) turn *= _soaring.Lists(i, Match.World.Types[Now.Type[i]], !floats && UnitModels.Weighs, !same, delta);
        if (!ship || !floats) { float swell = (float)_clock * 1.1f + i * 1.7f; return floats ? turn * Basis.FromEuler(new Vector3(0.018f * Mathf.Sin(swell), 0, 0.03f * Mathf.Sin(swell * 0.8f))) : turn; }
        return turn * _sailing.Rock(i, Match.World.Types[Now.Type[i]], same ? new Vector2(Now.Place[i].X - _before.Place[i].X, Now.Place[i].Z - _before.Place[i].Z).Length() : 0, same ? Mathf.AngleDifference(_before.Heading[i], Now.Heading[i]) : 0, !same, Now.Place[i], heading, new Sailing.Sea(_terrain.Swell, _terrain.Flow, WaterLevel, Weather.Now.Kind == WeatherKind.Rain ? Weather.Now.Strength : 0));
    }

    private readonly (Vector3 Place, float Heading, Vector3 Up)[] _lies = new (Vector3, float, Vector3)[Snapshot.Capacity];

    private static Basis Upright(Vector3 up, float heading) => Upright(up, new Vector3(Mathf.Sin(heading), 0, Mathf.Cos(heading)));
    private static Basis Upright(Vector3 up, Vector3 ahead)
    {
        Vector3 across = up.Cross(ahead).Normalized();
        return new Basis(across, up, across.Cross(up));
    }

    /// <summary>The slope of the ground under a unit in one direction. Beside a cliff it goes by the side that a unit
    /// can stand on, and it is never more than 18 degrees.</summary>
    private float Lean(Vector3 place, Vector3 way, float reach) => Lean(place, way, reach, HeightAt(place.X, place.Z));
    private float Lean(Vector3 place, Vector3 way, float reach, float here)
    {
        float front = (HeightAt(place.X + way.X * reach, place.Z + way.Z * reach) - here) / reach, back = (here - HeightAt(place.X - way.X * reach, place.Z - way.Z * reach)) / reach;
        const float cliff = 0.42f;
        float slope = Math.Max(Math.Abs(front), Math.Abs(back)) < cliff ? (front + back) / 2 : Math.Abs(front) < Math.Abs(back) ? front : back;
        return Mathf.Clamp(slope, -0.26f, 0.26f);
    }

    private readonly List<(UnitType Type, Vector3 Place, double Born)> _ruins = [];

    private void DrawWrecks(float level, float delta)
    {
        // Where a building stood it burns and smokes for a while.
        _ruins.RemoveAll(r => _clock - r.Born > 18);
        foreach ((UnitType type, Vector3 place, double born) in _ruins)
            for (int n = 0; n < 1 + type.Wide / 4; n++)
                _effects.Burn(new Vector3(place.X + type.Wide * 0.8f * Mathf.Sin(n * 2.4f), Math.Max(place.Y, level) + 0.6f, place.Z + type.Deep * 0.8f * Mathf.Cos(n * 1.9f)), 1 - (float)(_clock - born) / 18, delta);
        // A lost unit burns for a while and then sinks into the sand or the sea. A drowned tank stays on the seabed
        // under foam and bubbles for longer, so that the player sees what the tide did.
        _wrecks.RemoveAll(w => _clock - w.Born > Stays(w.Type.Mover, w.Drowned));
        foreach ((int unit, UnitType type, int team, int player, Vector3 place, float heading, double born, bool drowned) in _wrecks)
        {
            if (type.Mover == Mover.Air) { DrawFalling(unit, type, team, player, place, heading, (float)(_clock - born), level, delta); continue; }
            bool ship = type.Mover == Mover.Ship, wet = drowned || place.Y < level - 0.3f;
            float stays = Stays(type.Mover, drowned), age = (float)(_clock - born), gone = Mathf.SmoothStep(ship ? 0.5f : stays - 4, stays, age);
            float tilt = Mathf.SmoothStep(0, ship ? 6 : 1.5f, age);
            Basis turn = Upright(_up[unit] == Vector3.Zero ? Vector3.Up : _up[unit], heading) * (ship ? Basis.FromEuler(new Vector3(-0.22f * tilt, 0, 0.45f * tilt)) : drowned ? Basis.FromEuler(new Vector3(0.10f * tilt, 0, 0.22f * tilt)) : Basis.Identity);
            _units.Draw(unit, type, team, player, place + Vector3.Down * gone * (ship ? 11 : 5), turn, heading, null, 0, drowned ? Math.Min(0.75f, age * 0.4f) : Math.Min(1, age * 4));
            var above = new Vector3(place.X, level, place.Z);
            if (wet && gone < 0.9f)
                _effects.Bubble(above, ship ? 5 : 2.5f, delta);
            if (!drowned && gone < 0.6f) _effects.Burn((ship || !wet ? place : above) + Vector3.Up * (ship ? 4 : 1.8f), wet && !ship ? 0.35f : 1 - 0.6f * age / stays, delta);
        }
    }

    /// <summary>A lost aircraft falls, burning, and goes up where it hits the ground.</summary>
    private void DrawFalling(int unit, UnitType type, int team, int player, Vector3 place, float heading, float age, float level, float delta)
    {
        float ground = Math.Max(_terrain.Land.HeightAt(place.X, place.Z), level), fall = 9 * age * age;
        var way = new Vector3(Mathf.Sin(heading), 0, Mathf.Cos(heading)) * (type.Jet && !World.FallsHard(type) ? 26 : 5) * age;
        Vector3 here = place + way + Vector3.Down * fall;
        ground = Math.Max(_terrain.Land.HeightAt(here.X, here.Z) + (Soaring.Flies ? Snapshot.RoofOf(Match.World.Map, CellOf(here)) : 0), level);
        if (here.Y <= ground)
        {
            if (!_crashed.Add((unit, place))) return;
            _effects.Explode(new Vector3(here.X, ground, here.Z), World.FallsHard(type) ? 2 : type.Jet || type.Role == Role.Flyer ? 1.3f : 0.5f);
            if (ground <= level) _effects.Splash(new Vector3(here.X, level, here.Z), 2); else _terrain.Trails.Stain(here, type.Jet ? 6 : 2.5f, false, 255);
            return;
        }
        _units.Draw(unit, type, team, player, here, Tumble(type, heading, age), heading, null, 0, 0.6f);
        _effects.Burn(here, 0.9f, delta * 2.5f);
    }
    private readonly HashSet<(int, Vector3)> _crashed = [];

    private SalvageModels? _salvage;
    private float[] _fieldSeen = []; // what was left in each salvage field when the player last saw it
    private readonly BuildingModels _buildings;
    private readonly Pontoons _pontoons;
    private readonly Flags _flags = new();
    /// <summary>The models of buildings, with the preview of a new one: see BuildingModels.Ghost.</summary>
    public BuildingModels Buildings => _buildings;

    // Whether a power of this building waits for its owner. By hand: a function that remembers the building would be made anew for each one.
    private bool HasStrike(int i)
    {
        foreach (var power in Now.Powers) if (power.Player == Now.Player[i] && power.Left == 0 && !power.Held && power.Types.Contains(Now.Type[i])) return true;
        return false;
    }

    private readonly Beds _beds = new(); // of the buildings as they are drawn
    private Func<float, float, float>? _footAt, _footBeside; // made once, not for each soldier in each picture

    private void DrawBuilding(int i, Vector3 place, float level, float delta)
    {
        using Spent.Block _ = Spent.Of(Spent.Part.Buildings);
        UnitType type = Match.World.Types[Now.Type[i]];
        if (!_buildings.Has(type)) return;
        float ground = Snapshot.GroundAt(Match.World.Map, (int)(place.X * 1000), (int)(place.Z * 1000)), age = Now.Born[i] == 0 || Now.Unfolded[i] < 1 ? 100 : (Now.Tick - Now.Born[i]) / (float)Tide.TicksPerSecond;
        if (AgeAtStart(i) is { } coming) age = coming;
        float footing = 0;
        if (!Now.Legs[i] && !Now.Floats[i]) { (ground, float low) = _beds.Of(Match.World.Map, type, i, (int)(place.X * 1000), (int)(place.Z * 1000)); footing = ground - low; }
        place.Y = BuildingModels.HeightOf(ground, level, Now.Legs[i], Now.Floats[i]) + (Now.Floats[i] ? 0.05f * Mathf.Sin((float)_clock * 0.9f + i) : 0);
        int target = Now.Aim[i];
        float? aim = target >= 0 && target < Now.Count && Now.Alive[target] ? Mathf.Atan2(Now.Place[target].X - place.X, Now.Place[target].Z - place.Z) : null;
        if (Strikes.Turned.TryGetValue(i, out (Vector3 Target, bool Fired) turned))
        {
            aim = Mathf.Atan2(turned.Target.X - place.X, turned.Target.Z - place.Z);
            if (turned.Fired) _buildings.Kick(i, aim.Value);
        }
        long wounded = System.Diagnostics.Stopwatch.GetTimestamp();
        Wound(i, type, delta);
        _costs += System.Diagnostics.Stopwatch.GetElapsedTime(wounded).TotalMilliseconds;
        if (WorksForShow == i) Now.Works[i] = true;
        _buildings.Load(i, LoadOf(i, type, Now.Works[i])); // Battle.BaseLife.cs
        BuildingModels.Sight? sight = aim is { } way && target < 0 ? new(way, 0, 0.5f, true) : SightOf(i, type, place); // Battle.Gunnery.cs
        _buildings.Look(i, sight);
        bool charges = sight is { Reaches: true } && !_buildings.Aims(type); // a mill or a coil has nothing to turn: it runs faster for who is near enough
        _buildings.Draw(i, type, Now.Team[i], Now.Player[i], place, Now.Heading[i], ground, Now.Legs[i], Now.Floats[i], aim, Now.Asleep[i] || Now.Robbed[i], Now.Works[i] || charges || Strikes.Open.Contains(i), Math.Max(0, 0.75f - Now.Health[i]), age, footing, Now.Unfolded[i], dark: _night != null && !Now.Lamps[i], ready: HasStrike(i), unpowered: Now.Unpowered[i], marks: _buildings.Marks.CodeOf(i, Now.Id[i]));
        if (type.Guns.Length > 0) Cools(i, type, delta);
        if (Flags.FliesOn(type) && !_buildings.IsRising(i))
        {
            if (Now.Health[i] > 0.25f) { _flagged.Add(i); FlyFlag(Now.Player[i], place + new Basis(Vector3.Up, Now.Heading[i]) * Flags.PlaceOn(type), HoistOf(i)); }
            else if (_flagged.Remove(i)) LowerFlag(i, type, place);
        }
        bool busy = Now.Works[i] || Strikes.Open.Contains(i);
        if (!Now.Asleep[i] && Now.Alive[i] && !_buildings.IsRising(i))
            foreach (Vector3 chimney in _buildings.ChimneysOf(type)) _effects.Chimney(place + new Basis(Vector3.Up, Now.Heading[i]) * chimney, busy, delta, BuildingModels.IsBrick(type));
        if (Now.Health[i] < 0.5f && Now.Alive[i] && !_buildings.InPieces.Contains(i))
        {
            // The worse it is, the more places burn.
            float wide = type.Wide * 0.55f, deep = type.Deep * 0.55f;
            Pyre? seat = LookOf(type) is { Cut.Hull: { } hull } ? new Pyre(hull, _buildings.LastOf(i).Where) : null;
            for (int n = 0; n < (Now.Health[i] < 0.25f ? 3 : 1); n++)
                _effects.Burn(place + new Vector3(wide * Mathf.Sin(i + n * 2.4f), 3.5f, deep * Mathf.Cos(i * 1.7f + n * 2.1f)), 0.75f - Now.Health[i], delta, seat: seat);
        }
        Raises(i, type, place, age, delta); // Battle.Rising.cs
        if (_zoom < 520 && Now.Alive[i] && !Now.Remembered[i] && Now.Health[i] > 0.5f && !_buildings.IsRising(i) && _buildings.Sees(place, type.Reach / 1000f + 6))
        {
            _work.Draw(i, type.Model, _buildings.LastOf(i).Where, Paint.Of(Now.Team[i], Now.Player[i]), busy, Now.Asleep[i], delta, _buildings.LoadOf(i), _zoom, _buildings.ClockOf(i).Now);
            BreatheBase(i, type, busy, delta);
        }
        if (Now.Alive[i]) { DrawAilments(i, type, place, Now.Heading[i], delta); DrawReach(i, type, place, level); }
        if (Selected.Contains(i)) Ring(new Vector3(place.X, Math.Max(place.Y, level) + 0.6f, place.Z), Vector3.Up, type.Reach / 1000f, 0.2f, new Color(0.62f, 1f, 0.60f, 0.8f));
    }

    private static readonly Color Gold = new("ffcf6a");

    /// <summary>The link of a hacker: sparks of light that run from his dish to the building, in the colour of his side. A building that he holds flickers.</summary>
    private void DrawLink(HackView hack, float level, float delta)
    {
        Vector3 to = Now.Place[hack.Building];
        UnitType type = Match.World.Types[Now.Type[hack.Building]];
        to.Y = Math.Max(to.Y, level) + 5;
        if (hack.Hacker >= 0)
        {
            Vector3 from = Now.Place[hack.Hacker] + Vector3.Up * 3.4f;
            Color colour = Sides.Light(hack.Hacker >= 0 ? Now.Team[hack.Hacker] : Sides.Own);
            int count = Math.Clamp((int)(from.DistanceTo(to) / 3.5f), 4, 26);
            for (int n = 0; n < count; n++)
            {
                float part = (n + (float)(_clock * (hack.Done ? 3.2 : 1.6) % 1)) / count;
                if (!hack.Done && part > hack.Part) break;          // it grows towards the building while he is breaking in
                Ring(from.Lerp(to, part) + Vector3.Up * 2.5f * Mathf.Sin(part * Mathf.Pi), Vector3.Up, 0.34f, 0.55f, colour with { A = 0.95f });
            }
        }
        if (hack.Done) _effects.Jammed(to + new Vector3((Random.Shared.NextSingle() - 0.5f) * type.Wide * 1.6f, Random.Shared.NextSingle() * 3 - 1, (Random.Shared.NextSingle() - 0.5f) * type.Deep * 1.6f), delta * 2.5f);
    }

    // ---- Under water ----

    private const float HiddenDepth = 2.6f, SilentDepth = 5.6f;    // m: the sea washes over the back and only the tower stands out, or only its tip
    private readonly float[] _sunk = new float[Snapshot.Capacity];
    private readonly int[] _sunkId = new int[Snapshot.Capacity];
    private readonly double[] _swept = new double[Snapshot.Capacity];

    /// <summary>How deep a submarine lies now. It goes down and comes up in its own time, with foam around it.</summary>
    private float Sink(int i, Vector3 place, float level, float delta)
    {
        float wanted = Now.Depths[i] != Depth.Under ? 0 : Now.Silent[i] ? SilentDepth : HiddenDepth;
        if (_sunkId[i] != Now.Id[i]) (_sunkId[i], _sunk[i]) = (Now.Id[i], wanted); // another one has the slot now
        if (Math.Abs(wanted - _sunk[i]) >= HiddenDepth && _sunk[i] is 0 or HiddenDepth or SilentDepth) _sounds.PlayAt("dive", place);
        _sunk[i] = Mathf.MoveToward(_sunk[i], wanted, delta * 2.6f);
        if (_sunk[i] > 0 && _sunk[i] != wanted && _zoom < 220) _effects.Bubble(new Vector3(place.X, level, place.Z), 7, delta * 2);
        return _sunk[i];
    }

    /// <summary>The hull under the dark water: green while nobody knows, red when it is found. That of an enemy is always red.</summary>
    private void Outline(int i, Vector3 place, float level, float heading, UnitType type)
    {
        bool seen = IsEnemy(i) || Now.Exposed[i];
        Color colour = seen ? new Color(1f, 0.30f, 0.20f, 0.65f + 0.35f * Mathf.Sin((float)_clock * 6)) : new Color(0.45f, 1f, 0.80f, Now.Silent[i] ? 0.35f : 0.7f);
        float half = type.Reach / 1000f, wide = 3.6f;
        var turn = new Basis(Vector3.Up, heading);
        _rings.Put(new Transform3D(turn * Basis.FromScale(new Vector3(wide, 1, half + 1)), new Vector3(place.X, level + 0.35f, place.Z)), colour.SrgbToLinear(), new Color(half, 0.3f, wide - 1, 0));
    }

    /// <summary>A circle of small marks. A whole ring of this size would cost more to draw than the unit.</summary>
    private void Dots(Vector3 place, float level, float radius, Color colour)
    {
        if (!_ringDraw.Visible) return; // not in a picture without rings
        int count = (int)(radius * 0.7f);
        for (int n = 0; n < count; n++)
        {
            float angle = n * Mathf.Tau / count + (float)_clock * 0.05f, x = place.X + radius * Mathf.Sin(angle), z = place.Z + radius * Mathf.Cos(angle);
            Ring(new Vector3(x, Math.Max(HeightAt(x, z), level) + 0.6f, z), Vector3.Up, 0.45f, 0.5f, colour);
        }
    }

    /// <summary>A sonar ping, or a drone that searches: a wave of light that runs outwards, again and again.</summary>
    private void Sweep(int i, Vector3 place, float level, float radius)
    {
        if (_clock < _swept[i]) return;
        _swept[i] = _clock + 1.9;
        bool ship = Now.Kind[i] == Mover.Ship;
        _effects.Ping(new Vector3(place.X, Math.Max(level, HeightAt(place.X, place.Z)) + 0.8f, place.Z), radius, ship ? new Color(0.25f, 1.2f, 0.9f) : new Color(0.5f, 0.8f, 1.4f));
        _sounds.PlayAt("sonar", place);
    }

    /// <summary>The salvage on the seabed. Under the mouse a thin golden ring says that it lies dry and can be collected.</summary>
    private void ShowSalvage(float level)
    {
        if (_salvage == null) return;
        for (int f = 0; f < _fieldSeen.Length; f++)
        {
            if (Now.Fields[f] >= 0) _fieldSeen[f] = Now.Fields[f];
            Vector3 place = _salvage.PlaceOf(f);
            if (_fieldSeen[f] > 0 && (Tides.Speed == SeaSpeed.HighWater || level - place.Y < Map.WadeDepth / 1000f) && Now.Knows(place) && PointsAt(place, Match.SalvageRadius / 1000f + 3)) Ring(place with { Y = Math.Max(place.Y, Tides.Still ? level : place.Y) + 0.7f }, Vector3.Up, Match.SalvageRadius / 1000f, 0.25f, Gold with { A = 0.55f });
        }
        foreach (Vector3 wreck in Now.Wrecks)
        {
            if (!PointsAt(wreck, 8)) continue;
            float ground = _terrain.Land.HeightAt(wreck.X, wreck.Z);
            if (level - ground < Map.WadeDepth / 1000f) Ring(new Vector3(wreck.X, ground + 0.5f, wreck.Z), Vector3.Up, 3.2f, 0.16f, Gold with { A = 0.22f });
        }
        _salvage.Show(Camera, _fieldSeen, Now.Wrecks);
    }

    private static float Stays(Mover kind, bool drowned) => kind == Mover.Air ? 6 : drowned ? 14 : kind == Mover.Ship ? 9 : 13;

    private void Draw(float delta)
    {
        using Spent.Block _ = Spent.Of(Spent.Part.Land);
        float blend = (float)Math.Clamp(_sinceTick / TickLength, 0, 1), tick = Now.Tick - 1 + blend + (float)_after;
        float level = Mathf.Lerp(SeaAt(Tides, Math.Max(0, Now.Tick - 1)), SeaAt(Tides, Now.Tick), blend) + _lift;
        float left = Tides.TicksToNextPhase(Now.Tick) / (float)Tide.TicksPerSecond;
        float warning = !Filmed && Photo == null && Tides.Phase(Now.Tick) == TidePhase.Ebb && left < 25 ? 0.55f + 0.45f * Mathf.Sin((float)_clock * 5) : 0;
        _terrain.Show(level, tick, ShowTide && !Tides.Still ? 1 : 0, warning, _zoom);
        if (_night != null) { _night.Begin(tick, Camera, level); _weather.Night = _night.Mist; }
        if (_wild != null) _weather.Wall = _wild.WallAt(tick);
        _weather.Show(tick, _focus, _zoom, level, delta);
        _terrain.Trails.Send(_focus, _zoom * 2.5f + 60, (float)GetProcessDeltaTime());
        Fog?.Fade(delta);
        Spent.To(Spent.Part.Units);
        (_units.Chosen, _units.Pointed) = (Selected, HoverUnit);
        _units.Begin(Camera, delta);
        DrawRest(delta);
        BeginAlive(level, delta);
        _buildings.Sun = _terrain.Sun.GlobalBasis.Z;
        _buildings.Begin(Camera, delta);
        _beds.Look(Match.World.Map);
        _work.Begin(delta);
        _flags.Begin(Camera, delta);
        _ensigns = 0;
        _domes.Begin(delta);
        _sailing.Begin(delta);
        _seaLife.Begin(delta);
        _under.Begin();
        _vehicles.Begin();
        BeginAloft(level, delta);
        _upgrades.Begin(Camera);
        BeginCompanies();
        _rings.Begin();
        DrawPlans(level);
        long marked = System.Diagnostics.Stopwatch.GetTimestamp();
        DrawWounds();
        _costs += System.Diagnostics.Stopwatch.GetElapsedTime(marked).TotalMilliseconds;
        Catalogue types = Match.World.Types;
        for (int i = 0; i < Now.Count; i++)
        {
            if (Now.Remembered[i]) DrawBuilding(i, Now.Place[i], level, delta);
            if (!Now.Alive[i]) continue;
            UnitType type = types[Now.Type[i]];
            Vector3 place = PlaceOf(i);
            float heading = i < _before.Count && _before.Alive[i] ? Mathf.LerpAngle(_before.Heading[i], Now.Heading[i], blend) : Now.Heading[i];
            Mover kind = Now.Kind[i];
            if (kind == Mover.Fixed) { DrawBuilding(i, place, level, delta); continue; }
            if (Now.Within[i] >= 0 || Now.IsInside(i)) continue; // at a window: DrawHouses. Or behind the gate of a refinery
            if (IsGiant(type)) continue; // DrawGiants
            if (IsOfIsle(type)) { if (Selected.Contains(i)) Ring(place, Vector3.Up, 15, 0.4f, new Color(1f, 0.5f, 0.3f, 0.95f)); continue; } // DrawIsle
            if (Now.Depths[i] != Depth.None) place.Y -= Sink(i, place, level, delta);
            if (Dressing.Shows && type.IsSnare) place.Y += Buoyed(i, place, level);
            // What swims and drives stands still on the ground.
            bool stands = kind == Mover.Hover && (type is { Stilts: true } || !Now.Afloat[i] && type is { Swims: > 0 } or { Paves: true } && place.Y > level - 0.5f);
            if (kind is not (Mover.Tank or Mover.Foot or Mover.Air) && !stands) place.Y += kind == Mover.Ship ? place.Y > level - 0.8f || Dressing.Shows && type.IsSnare ? 0 : 0.16f * Mathf.Sin((float)_clock * 1.6f + i) - Draught(type, place.Y - level) + _sailing.HeaveOf(i) : 0.1f + 0.1f * Mathf.Sin((float)_clock * 2.3f + i) - Settles(type, place, level);
            if ((Filmed || Photo != null) && kind == Mover.Hover && type is { Swims: > 0 } or { Id: "mule" } && Now.Crosses[i] == Crossing.None) place.Y = Math.Min(place.Y, Math.Max(_terrain.Land.HeightAt(place.X, place.Z), level - Snapshot.SwimsIn - 0.35f)); // its wheels are not on the water: from low above it one sees that
            int target = Now.Aim[i];
            DrawWading(i, type, place, heading, level, delta);
            float? aim = target >= 0 && target < Now.Count && Now.Alive[target] ? Mathf.Atan2(Now.Place[target].X - place.X, Now.Place[target].Z - place.Z) : null;
            if (kind == Mover.Foot && Now.Crosses[i] == Crossing.Dig) { DrawDigger(i, type, place, heading, level, delta); continue; }
            if (type.Foils) place.Y += RisesOnWings(i, delta);
            bool aloft = Now.Crosses[i] == Crossing.Leap || Now.OnIce[i];
            if (DrawPose(i, type, place, heading))
            {
                DrawVehicle(i, type, place, level, delta);
                if (Selected.Contains(i)) Ring(place + Vector3.Up * 0.8f, Vector3.Up, UnitModels.CircleOf(type), ChosenLine, new Color(0.55f, 1f, 0.45f, ChosenLight));
                continue;
            }
            if (kind == Mover.Foot) SayDeed(i, type, place, target);
            Basis turn;
            if (kind == Mover.Air)
            {
                turn = LeanOf(i, type, place, heading, level, delta, out Vector3 off);
                (place, _up[i]) = (place + off, Vector3.Up);
            }
            else turn = Stand(i, place, heading, level, delta);
            if (DrawDressed(i, place, turn, delta))
            {
                if (Selected.Contains(i)) Choose(new Vector3(place.X, Math.Max(place.Y, level), place.Z), _up[i], UnitModels.CircleOf(type), heading, 0.86f);
                continue;
            }
            _units.Rests(i, kind == Mover.Air && (Now.Sits[i] >= 0.97f || Soaring.Flies && type.Model == "zeppelin" && !Now.Moving[i]), type.Model == "zeppelin"); // gas carries it: its engines only push
            _units.Fired(i, type, Now.Ammo[i]);
            if (Now.Depths[i] != Depth.None) _units.Shuts(i, _sunk[i] > 0.4f, Now.Silent[i]);
            else if (kind == Mover.Ship) _units.Shuts(i, Now.Health[i] < 0.34f, false); // on a deck that burns nobody stands
            _units.Draw(i, type, Now.Team[i], Now.Player[i], place, turn, heading, aim, Now.Moving[i] && Now.Crosses[i] != Crossing.Leap ? 1 : 0, 0, Now.Figures[i], kind == Mover.Foot && !aloft && !(Now.Swims[i] && Now.Upgrades[i] != 0) ? Map.HouseAt(CellOf(place)) >= 0 ? _footAt ??= FootAt : _footBeside ??= FootBeside : null, HurtLook(i));
            if (kind is Mover.Tank or Mover.Hover) DrawAlive(i, type, place, turn);
            if (kind is not Mover.Air) Parts(i, type, place, heading, turn, level); // UnderUnits.cs
            if (kind == Mover.Foot) { DrawWarrior(i, type, place, heading, level, delta); DrawOwnLife(i, type, delta); DrawWork(i, type, delta); DrawSpy(i, place, heading); }
            if (kind == Mover.Ship) { DrawVessel(i, type, place, heading, level, delta); DrawWave(i, type, place, heading, level, delta); DrawEnsign(i, type, place); }
            if (type.Role == Role.Vehicle) DrawVehicle(i, type, place, level, delta);
            DrawUpgrades(i, type, place, heading, level, delta);
            DrawCompany(i, type, place, heading, level, delta);
            if (kind == Mover.Foot)
            {
                if (Now.Swims[i] && Random.Shared.NextSingle() < delta * 2) _effects.Bubble(new Vector3(place.X, level, place.Z), 1.6f, 0.2f);
                if (type.Ability.Effect == Effect.Mend && Now.Active[i]) _effects.Weld(place, type.Ability.Radius / 1000f, delta);
            }
            else DrawHurt(i, type, place, level, delta);
            if (kind == Mover.Air) DrawAloft(i, type, delta); // Battle.Aloft.cs
            if (kind == Mover.Air) DrawFlyer(i, type, place, heading, level, delta);
            DrawAilments(i, type, place, heading, delta);
            DrawAbility(i, type, place, heading, level, delta); // Battle.Abilities.cs
            if (Now.Jammed[i]) { _effects.Jammed(place, delta); _sounds.PlayAt("zap", place, again: true); }
            if (Hovers(type)) DrawCushion(i, type, place, heading, level, delta);
            else if (kind is Mover.Tank or Mover.Hover) DrawWheelDust(i, type, place, level, delta);
            if (Now.Active[i] && type.Ability.Effect == Effect.Sweep) Sweep(i, place, level, type.Ability.Radius / 1000f);
            if (Now.Depths[i] == Depth.Under) Outline(i, place, level, heading, type);
            // How far it hears submarines. Only for one alone, whose card says so too: around a fleet it is noise.
            if (Selected.Count == 1 && Selected.Contains(i) && type.Sonar > 0) Dots(place, level, type.Sonar / 1000f, new Color(0.35f, 1f, 0.85f, 0.75f));
            // How far a laser or a jammer protects its friends. In a large army only for the one under the mouse.
            if ((HoverUnit == i || Selected.Contains(i) && Selected.Count <= 8) && Math.Max(type.Guards, Now.Active[i] ? type.Jams * type.Ability.Range / 100 : type.Jams) is > 0 and var covers) Ring(new Vector3(place.X, Math.Max(_terrain.Land.HeightAt(place.X, place.Z), level) + 1, place.Z), Vector3.Up, covers / 1000f, 0.25f, new Color(0.45f, 0.85f, 1f, 0.5f));
            if (Selected.Contains(i)) Choose(new Vector3(place.X, Math.Max(place.Y, level) - (kind == Mover.Air ? 1.5f : 0), place.Z), _up[i], UnitModels.CircleOf(type), heading, kind == Mover.Ship ? 0.46f : kind == Mover.Tank ? 0.86f : 1);
        }
        DrawWhere(level);
        DrawLeaving(delta);
        DrawCarrier(delta);
        DrawHonour(delta);
        DrawFinale(delta);
        DrawGiants(tick, level, delta);
        DrawSteps(level);
        DrawIsle(tick, level, delta);
        Spent.To(Spent.Part.Effects);
        DrawPlaces(level, delta);
        DrawThings(delta);
        DrawVillage(level, delta);
        DrawHarbour(level);
        DrawSeaPower(level, delta);
        DrawHouses(delta);
        DrawWrecks(level, delta);
        DrawFieldFire(delta);
        long great = System.Diagnostics.Stopwatch.GetTimestamp();
        DrawGreat(delta);
        _costs += System.Diagnostics.Stopwatch.GetElapsedTime(great).TotalMilliseconds;
        DrawBreaking(level, delta);
        Spent.To(Spent.Part.Units);
        _sailing.End();
        EndSea(level);
        _under.End();
        DrawsMore?.Invoke(level, delta);
        _alive.End();
        _units.End();
        _buildings.End();
        _work.End();
        _pontoons.Begin();
        for (int i = 0; i < Now.Count; i++)
        {
            UnitType rig = Match.World.Types[Now.Type[i]];
            if (!Now.Alive[i] || rig.Carries == 0) continue;
            bool deep = _terrain.Land.HeightAt(Now.Place[i].X, Now.Place[i].Z) < level - 0.35f;
            _pontoons.Draw(i, Now.Id[i], Now.Place[i], Now.Heading[i], rig.Carries / 1000f, Now.Floats[i] && deep, level, Paint.Of(Now.Team[i], Now.Player[i]), delta, p => _terrain.Land.HeightAt(p.X, p.Z));
        }
        _pontoons.End();
        _flags.End();

        Spent.To(Spent.Part.Effects);
        double age = _time - _markTime;
        if (age < 0.7) Mark(_mark, (float)(6 - age * 7), new Color(_markColour, (float)(1 - age / 0.7)));
        if (_formation is { } lineStart && _formationEnd is { } lineEnd)
            for (int n = 0; n < Math.Min(Selected.Count, 40); n++)
                Mark(lineStart.Lerp(lineEnd, Selected.Count == 1 ? 0.5f : n / (Selected.Count - 1f)), 3, new Color("8ff0a8"));
        ShowSalvage(level);
        ShowGold(level, delta);
        ShowMines(level);
        foreach (HackView hack in Now.Hacks) DrawLink(hack, level, delta);
        foreach (CharmView charm in Now.Charms) DrawCharm(charm, delta);
        DrawIce(level);
        DrawStorms(level, delta);
        DrawBoons(level, delta);
        DrawVehicleViews(level, delta);
        _vehicles.End();
        _wheels!.End();
        _upgrades.End();
        _companions.End();
        DrawFlares(level, delta);
        DrawFields(level, delta);
        // Always one, or the first ring would hold up a frame. With nothing to show it is too small to see.
        if (_rings.Count == 0) _rings.Put(new Transform3D(Basis.FromScale(Vector3.One * 0.0001f), Vector3.Down * 50), default, default);
        _rings.End();

        for (int v = 0; v < _vents.Length; v++)
        {
            // All are drawn once behind the loading screen, so that finding one does not hold up a frame.
            bool shown = _vents[v].Visible = Fog == null || _clock == 0 || Fog.Bares(VentPlace(v));
            if (!shown) continue;
            _vents[v].Show(Now.Owner[v], Now.Taker[v], Now.Capture[v], Now.Contested[v], level, _clock, _clock < 1 || Now.Contested[v] || Now.Capture[v] is > 0 and < 1 || WantsExtractor(v) || PointsAt(VentPlace(v), Match.VentRadius / 1000f));
            _effects.Smoulder(VentPlace(v) + Vector3.Up * Math.Max(3.4f, level - VentPlace(v).Y + 0.5f), delta);
        }
        Spent.To(Spent.Part.Buildings);
        _bridges?.Show(Now, level, _clock, delta, _effects);
        _walls.Show(Now, level, delta, _effects, _sounds);
        Spent.To(Spent.Part.Effects);
        _effects.Level = WaterLevel;
        _effects.Living.Show(Now, Match.World.Types, _effects.View, Camera.GlobalPosition, WaterLevel);
        DrawShots(tick, delta);
        _domes.End(); // a harpoon on its way pulls a rope
        DrawStrikes(tick, level, delta);
        DrawWild(tick, level, delta);
        DrawGround(level, delta);
        DrawHome(delta);
        Spent.To(Spent.Part.Life);
        DrawLife(tick, level);
        DrawUnder(level, tick, delta);
        Spent.To(Spent.Part.Effects);
        _effects.Draw(delta);
        DrawNight(level);

        // The ring of a selected unit is flat, so it goes up to where no bump of the ground hides a part of it.
        void Choose(Vector3 place, Vector3 up, float radius, float heading, float slim)
        {
            float bump = 0;
            for (int n = 0; n < 12; n++)
            {
                float x = radius * Mathf.Sin(n * Mathf.Tau / 12), z = radius * Mathf.Cos(n * Mathf.Tau / 12);
                bump = Math.Max(bump, HeightAt(place.X + x, place.Z + z) - (place.Y - (up.X * x + up.Z * z) / up.Y));
            }
            Ring(place + Vector3.Up * (0.35f + Math.Min(bump, 2.4f)), up, radius, ChosenLine, new Color(0.55f, 1f, 0.45f, ChosenLight), heading, slim);
        }

        void Mark(Vector3 place, float radius, Color colour) => Ring(place + Vector3.Up * 0.6f, Vector3.Up, radius, 0.45f, colour);
    }

    /// <summary>The height at which a soldier stands, or swims.</summary>
    private float FootAt(float x, float z) => Math.Max(HeightAt(x, z) + Snapshot.RoofOf(Match.World.Map, Map.CellAt((int)(x * 1000), (int)(z * 1000))) + _walls.TopAt(x, z), WaterLevel - 1.9f);

    /// <summary>Whether a house, a building, a rock or a wall stands there: nobody falls through it.</summary>
    private bool IsFull(float x, float z)
    {
        int cell = Map.CellAt((int)(x * 1000), (int)(z * 1000));
        return !Map.Has(cell) || Map.IsBlocked(cell) || Snapshot.RoofOf(Map, cell) > 2 || _walls.TopAt(x, z) > 0.5f;
    }

    /// <summary>The same for a squad beside a house: nobody of it stands on the roof.</summary>
    private float FootBeside(float x, float z) => Math.Max(HeightAt(x, z), WaterLevel - 1.9f);

    /// <summary>The ground or the road of a bridge, in m.</summary>
    private float HeightAt(float x, float z) => Snapshot.GroundAt(Match.World.Map, (int)(x * 1000), (int)(z * 1000));

    /// <summary>Shots that take their time: missiles and rockets with their smoke. Quick ones are streaks: see Battle.Firing.cs.</summary>
    private void DrawShots(float tick, float delta)
    {
        _missiles.Begin();
        _dive?.Machines.Begin();
        foreach (ShotView shot in Now.Shots)
        {
            Weapon gun = Match.World.Types.Weapons[shot.Gun];
            if (!MissileModels.Shows(gun.Flight) || tick < shot.Start || IsSlag(gun)) continue;
            DrawFlying(shot, gun, tick, delta);
        }
        DrawHoming();
        _missiles.End();
    }

    /// <summary>How strong these rings are: with the whole army chosen they would hide it, so they step back from 40 units on.</summary>
    private float ChosenLight => Mathf.Lerp(1f, 0.4f, Math.Clamp((Selected.Count - 40) / 160f, 0, 1));
    /// <summary>How wide the ring of who is chosen is, in m: as clear from far away as from near.</summary>
    private float ChosenLine => Math.Max(0.35f, _zoom * 0.0036f);

    /// <param name="slim">How wide the ring is across the heading, as a part of its length.</param>
    private void Ring(Vector3 place, Vector3 up, float radius, float line, Color colour, float heading = 0, float slim = 1)
    {
        // The picture is 1 m larger than the ring on each side, so that a line of any width fits.
        Vector3 across = up.Cross(new Vector3(Mathf.Sin(heading), 0, Mathf.Cos(heading))).Normalized();
        _rings.Put(new Transform3D(new Basis(across * (radius * slim + 1), up, across.Cross(up) * (radius + 1)), place), colour.SrgbToLinear(), new Color(radius, line, radius * slim, 0));
    }
}
