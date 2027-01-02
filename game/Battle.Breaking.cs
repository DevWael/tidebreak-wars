using Godot;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

// Things break like things: what falls apart, how, and what burns, smokes and splashes while it does. Only for the eye. The
// pieces: Breakage. Their way: Collapse. Dust and fire: Plumes.
public partial class Battle
{
    /// <summary>What lies there: for smoke, foam and sparks as long as it burns.</summary>
    private sealed class Remains(UnitType type, Collapse.Scene scene, bool water)
    {
        public readonly UnitType Type = type;
        public readonly Collapse.Scene Scene = scene;
        public readonly bool Water = water;
        public bool Banged, Fell;
        public float Arcs;
    }

    private Breakage _breakage = null!;
    private Plumes _plumes = null!;
    private BuildingWork _work = null!;
    private readonly HashSet<int> _known = [];                                      // types that are cut, or have nothing to cut
    private readonly Dictionary<int, Hole> _wounds = [];                            // buildings that stand with holes, by slot
    /// <summary>For tests and measurements.</summary>
    public Breakage Breaking => _breakage;

    private void SetUpBreaking()
    {
        AddChild(_work = new BuildingWork(_terrain.Land));
        AddChild(_breakage = new Breakage(_terrain.Land));
        AddChild(_plumes = new Plumes(_terrain.Land));
        _breakage.Lands += Land;
        // Reading a model back stops the drawing until the graphics card has done everything before it. So it is done now for all who play, and not in the battle.
        HashSet<string> cast = Cast.Of(Match.Setup, Match.World.Types);
        LoadClock.Of("models to break", () => { foreach (UnitType type in Match.World.Types.All.Where(t => cast.Contains(t.Model))) { LookOf(type, read: true); if (type.IsBuilding && _buildings.Has(type)) _buildings.ReadParts(type); } });
        // The houses of the land too: a shot at a village stopped the picture for 13 to 40 ms, and on a busy graphics card for longer.
        LoadClock.Of("houses to break", () => { for (int house = 0; house < Map.Houses.Length; house++) foreach (Landscape.Thing thing in ThingsOf(house)) LookOf(thing, read: true); });
    }

    private static bool Sails(UnitType type) => type.Mover == Mover.Ship;

    /// <summary>How the model of a type is cut.</summary>
    internal static (CutModel.Manner Manner, int Triangles) MannerOf(UnitType type) => type.Mover switch
    {
        Mover.Fixed => (new CutModel.Manner(type.Wide > 4 ? 2.4f : 1.6f, type.Wide > 7 ? 42 : type.Wide > 4 ? 30 : 16, 0.45f), 3100),
        Mover.Ship => (new CutModel.Manner(2, 0, 0.25f, Along: UnitModels.LengthOf(type) > 17 ? 3 : 2), 3400),
        Mover.Air => (new CutModel.Manner(1.6f, UnitModels.LengthOf(type) > 15 ? 18 : 9, 0.12f, Flies: true), 2000),
        _ => (new CutModel.Manner(1.5f, 6, 0.16f, Whole: true), 2100),
    };

    /// <summary>Whether something falls apart that has a model of its own.</summary>
    internal static bool Breaks(UnitType type) => type.Mover != Mover.Foot && !type.Chain && (type.IsBuilding || type.Figures <= 1);

    private Breakage.Look? LookOf(UnitType type, bool read = false)
    {
        if (type.Mover == Mover.Foot || type.Chain || (type.IsBuilding ? !_buildings.Has(type) : !UnitModels.Has(type.Model) || type.Figures > 1)) return null;
        (CutModel.Manner manner, int triangles) = MannerOf(type);
        return _breakage.Known(type.Model, read) ?? ReadSkin(type, manner, triangles, read);
    }

    private Breakage.Look ReadSkin(UnitType type, CutModel.Manner manner, int triangles, bool read)
    {
        return _breakage.Prepare(type.Model, () => type.IsBuilding ? _buildings.SkinOf(type) : _units.SkinOf(type), manner, triangles, read);
    }

    /// <summary>For tests: the model of a type and how it is cut, or nothing when it does not break.</summary>
    internal (Mesh[] Levels, CutModel.Manner Manner, int Triangles)? SkinToBreak(UnitType type)
    {
        if (type.Mover == Mover.Foot || type.Chain || (type.IsBuilding ? !_buildings.Has(type) : !UnitModels.Has(type.Model) || type.Figures > 1)) return null;
        (CutModel.Manner manner, int triangles) = MannerOf(type);
        return ((type.IsBuilding ? _buildings.SkinOf(type) : _units.SkinOf(type)).Levels, manner, triangles);
    }
    internal string SkinShader(UnitType type) => (type.IsBuilding ? _buildings.SkinOf(type) : _units.SkinOf(type)).Paint.Shader.Code;
    internal bool ReadyToBreak(UnitType type) => LookOf(type) is { Cut: not null };
    /// <summary>For tests: how long the last picture took for everything here, in ms.</summary>
    internal double BreakingCost { get; private set; }
    private double _costs; // of the events since the last picture

    /// <summary>Each model is cut when the first of its type is seen, long before one breaks.</summary>
    private void PrepareToBreak()
    {
        for (int i = 0; i < Now.Count; i++) if (Now.Alive[i] && _known.Add(Now.Type[i])) LookOf(Match.World.Types[Now.Type[i]]);
    }

    /// <summary>A building, vehicle, ship or aircraft is lost and breaks. False when nobody could break it: then it burns as a whole.</summary>
    private bool BreakApart(int unit, UnitType type, Vector3 spot, bool drowned, bool flew)
    {
        long start = System.Diagnostics.Stopwatch.GetTimestamp();
        bool broke = TryToBreak(unit, type, spot, drowned, flew);
        if (!_sounds.Voices.Rehearses) Abandon(unit, type);
        _costs += System.Diagnostics.Stopwatch.GetElapsedTime(start).TotalMilliseconds;
        return broke;
    }

    private bool TryToBreak(int unit, UnitType type, Vector3 spot, bool drowned, bool flew)
    {
        if (_sounds.Voices.Rehearses || drowned && type.Mover != Mover.Ship || LookOf(type) is not { } look) return false;
        (Transform3D where, Color moves) = type.IsBuilding ? _buildings.LastOf(unit) : _units.LastOf(unit, type);
        // Whoever was never drawn stands where the rules have him.
        if (where.Origin.DistanceTo(spot) > 12 || where.Basis.Determinant() == 0) where = new Transform3D(new Basis(Vector3.Up, _before.Heading[unit]), spot);
        float level = WaterLevel, heading = _before.Heading[unit];
        bool wet = _terrain.Land.HeightAt(spot.X, spot.Z) < level - 0.5f;
        Ruin how = type.IsBuilding ? HowFalls(look, type) : flew ? Ruin.Crash : Sails(type) ? Ruin.Ship : type.Mover == Mover.Air ? Ruin.Fold : Ruin.Vehicle;
        bool slow = flew && World.FallsHard(type);
        var ahead = new Vector3(Mathf.Sin(heading), 0, Mathf.Cos(heading));
        Vector3 speed = flew ? ahead * (type.Jet && !slow ? 26 : slow ? 5 : 9) : default;
        Landscape land = _terrain.Land;
        var scene = new Collapse.Scene(how, where, moves, (part, at) => type.IsBuilding ? BuildingModels.Moved(type, moves, part, at, BuildingModels.LiftIn(where.Basis)) : UnitModels.Moved(type, moves, part, at), how == Ruin.Crash && Soaring.Flies ? RoofsAround(spot) : land.HeightAt, level, type.IsBuilding ? HitFrom(unit, spot) : BlowFrom(unit, spot), unit * 7919 + Now.Tick, speed, Slow: slow, Quiet: type.Role is Role.GoldTruck or Role.Transport, End: unit % 3, Down: Soaring.Flies && flew ? FallOf(type) : FallKind.Spiral, Wing: flew ? _soaring.StateOf(unit).Wound : 0);
        Heal(unit);
        float stays = how switch { Ruin.Ship => 55, Ruin.Vehicle => 26, Ruin.Crash => slow ? 70 : 24, _ => type.IsBuilding ? RuinStays : 24 };
        int weight = type.IsBuilding || Sails(type) || slow ? 3 : how == Ruin.Crash ? 2 : 1;
        bool keeps = Sails(type) && !type.IsSnare && !_sounds.Voices.Rehearses;
        if (_breakage.Break(look, scene, Paint.Of(Now.Team[unit], Now.Player[unit]), keeps ? float.MaxValue : stays, weight, tag: new Remains(type, scene, wet), keeps: keeps, cools: how == Ruin.Vehicle || how == Ruin.Crash && !slow ? 4 : 0) is not { } broken)
        {
            if (!keeps) return false;
            // The first of its kind, and nobody has cut its model yet: it burns as a whole, and its wreck lies there as soon as there is one.
            Remember(unit, type, spot, scene.Seed);
            _toLay?.Add(_sunken[^1]);
            return false;
        }
        if (keeps) { broken.Sank = Now.Tick; Remember(unit, type, spot, scene.Seed); }
        if (slow && UnitModels.LengthOf(type) > 14) HullBursts(type, spot, heading);
        if (how == Ruin.Vehicle && !wet) FliesOff(type, spot, Now.Player[unit]);
        if (Sails(type)) { broken.Sinks = 7; _effects.Explode(spot + Vector3.Up * 2.5f, 1.5f); }
        return true;
    }

    /// <summary>Things that are much higher than wide topple; what is round and thin like a shell bursts; everything else folds.</summary>
    private static Ruin HowFalls(Breakage.Look look, UnitType type)
    {
        if (look.Cut is not { } cut) return Ruin.Fold;
        Vector3 size = cut.Box.Size;
        if (type.Model.Contains("dome") || type.Model.Contains("uplink") || type.Model.Contains("halo")) return Ruin.Burst;
        return size.Y > (type.Tab == Tab.Defences && type.Guns.Length > 0 ? 0.9f : 1.15f) * Math.Min(size.X, size.Z) && size.Y > (type.Guns.Length > 0 ? 5.8f : 7) ? Ruin.Topple : Ruin.Fold;
    }

    /// <summary>Where the last blow came from: the nearest shot that was on its way, or somebody who aimed at it.</summary>
    private Vector3 BlowFrom(int unit, Vector3 spot)
    {
        for (int i = 0; i < _before.Count; i++) if (_before.Alive[i] && _before.Aim[i] == unit) return _before.Place[i];
        return spot + new Vector3(Mathf.Sin(unit * 2.4f), 0, Mathf.Cos(unit * 2.4f)) * 20;
    }

    /// <summary>A piece hits the ground or the sea.</summary>
    private void Land(Breakage.Broken broken, Collapse.Landing hit)
    {
        if (hit.Speed < 2.5f || broken.Tag is not Remains it) return;
        float size = Math.Clamp(hit.Size * 0.5f, 0.35f, 3.2f), hard = Math.Clamp(hit.Speed / 9, 0.4f, 1.3f);
        if (hit.Wet) { if (size > 0.5f) { _plumes.Column(hit.Place, size * hard * 0.9f); WaterMarks.Ring(hit.Place, Math.Min(5, size * 1.6f)); } return; }
        bool stone = it.Type.IsBuilding;
        for (int n = 0; n < (stone ? 3 : 2); n++)
        {
            Vector3 way = _plumes.Around(1) with { Y = 0.1f };
            _plumes.Puff(Plumes.Of.Smoke, hit.Place + way * size, way * 5 * hard, size * (stone ? 0.8f : 0.55f), size * 0.7f, _plumes.Any(1.2f, 2.4f), Plumes.Dust with { A = stone ? 0.5f : 0.22f }, 0.3f);
        }
        if (size > 0.8f) _plumes.Scatter(hit.Place, size * 0.5f, 3.5f * hard, 3, stone ? new Color(0.36f, 0.33f, 0.30f) : new Color(0.07f, 0.065f, 0.06f), 0.28f);
    }

    private void Heal(int slot)
    {
        if (!_wounds.Remove(slot, out Hole? hole)) return;
        _breakage.Free(hole.Broken);
        if (hole.Before != null) _breakage.Free(hole.Before);
        _buildings.InPieces.Remove(slot);
    }

    /// <summary>Smoke, foam, sparks and light of what lies in pieces.</summary>
    private void DrawBreaking(float level, float delta)
    {
        long start = System.Diagnostics.Stopwatch.GetTimestamp();
        PrepareToBreak();
        ClearSites();
        LaySunken(level);
        foreach (Breakage.Broken broken in _breakage.All)
        {
            if (broken.Lives || broken.Way is not { } way || broken.Tag is not Remains it) continue;
            float age = (float)(_clock - broken.Born);
            if (age > broken.Stays || it == _ofHouses || broken.Keeps && age > way.Lasts + 4) continue;
            Vector3 heart = way.PlaceOf(way.Heart, age);
            switch (it.Scene.How)
            {
                case Ruin.Vehicle: SmokeOf(broken, it, way, heart, age, level, delta); break;
                case Ruin.Ship: Sinking(it, way, heart, age, level, delta); break;
                case Ruin.Crash: Spiral(broken, it, way, heart, age, level, delta); break;
                default:
                    if (it.Type.IsBuilding && !it.Fell) { it.Fell = true; if (age < 1) FallDown(it, broken, way); }
                    if (!it.Banged && age > 1.6f) { it.Banged = true; if (!it.Water) Scars.Burn(it.Scene.Stands.Origin, it.Type.IsBuilding ? it.Type.Wide * 1.2f : 5, it.Type.IsBuilding ? 170 : 80); if (!it.Type.IsBuilding) { _plumes.Ball(heart, 1.8f); _plumes.Fire(it.Scene.Stands.Origin + Vector3.Up * 0.8f, 1.1f, 13, 1, 0.3f); } }
                    // A plant that made power ends in arcs of light.
                    if (it.Type.Role is Role.Power && age < 5 && (it.Arcs -= delta) < 0)
                    {
                        it.Arcs = _plumes.Any(0.45f, 0.8f) + age * 0.08f;
                        float wide = it.Type.Wide * 0.8f;
                        Vector3 from = it.Scene.Stands.Origin + new Vector3(_plumes.Any(-wide, wide), _plumes.Any(1, 5), _plumes.Any(-wide, wide)), to = it.Scene.Stands.Origin + new Vector3(_plumes.Any(-wide, wide), 0.6f, _plumes.Any(-wide, wide)) * 1.3f;
                        _effects.Lightning(from, to, 0.8f, 1);
                    }
                    break;
            }
        }
        _plumes.Draw(_clock, level);
        _breakage.Draw(_clock, Camera, delta);
        (BreakingCost, _costs) = (_costs + System.Diagnostics.Stopwatch.GetElapsedTime(start).TotalMilliseconds, 0);
    }

    private int _cleared; // the tick in which somebody last looked for ruins under new buildings

    /// <summary>Where somebody builds again the rubble goes into the ground.</summary>
    private void ClearSites()
    {
        if (Now.Tick < _cleared + 10 && Now.Tick >= _cleared) return;
        _cleared = Now.Tick;
        foreach (Breakage.Broken ruin in _breakage.All)
        {
            if (ruin.Lives || ruin.Tag is not Remains { Type.IsBuilding: true } it || it == _ofHouses || _clock - ruin.Born is not (> 1 and var age) || age > ruin.Stays) continue;
            for (int i = 0; i < Now.Count; i++)
                if (Now.Alive[i] && Now.Kind[i] == Mover.Fixed && (Now.Place[i] - ruin.Where.Origin) is var way && Match.World.Types[Now.Type[i]] is var next && Math.Abs(way.X) < next.Wide + it.Type.Wide - 0.5f && Math.Abs(way.Z) < next.Deep + it.Type.Deep - 0.5f) // a neighbour touches it, but only a new one stands on it
                {
                    (ruin.Stays, ruin.Sinks) = ((float)age, 1.4f);
                    if (it.Type.Role == Role.GiantDock) foreach (GiantModels.Half half in Giants.Halves) if (half.Place.DistanceTo(ruin.Where.Origin) < 8) half.Stays = Math.Min(half.Stays, half.Age);
                    break;
                }
        }
    }

    private void SmokeOf(Breakage.Broken broken, Remains it, Collapse way, Vector3 heart, float age, float level, float delta)
    {
        bool wet = heart.Y < level - 0.3f;
        if (!it.Banged && age >= way.Bang)
        {
            it.Banged = true;
            float size = Math.Clamp(it.Type.Reach / 5000f, 0.6f, 1.6f);
            if (way.Bang > 0.2f) _effects.CookOff(heart, size); // the ammunition goes: a jet of fire straight up, and the turret flies on it
            if (!wet) Scars.Burn(heart, 7.0f * size, 80);
            if (!wet) BurnOut(way.PlaceOf(way.Heart, 99), it.Scene.Stands.Basis.Z.Normalized(), size, IsThronged(heart));
        }
        if (wet && age < 14) _effects.Bubble(heart with { Y = level }, 2.5f, delta);
    }

    private void Sinking(Remains it, Collapse way, Vector3 heart, float age, float level, float delta)
    {
        Transform3D stands = it.Scene.Stands;
        float half = it.Type.Reach / 1000f, size = Math.Clamp(half / 12, 0.5f, 1.5f);
        Vector3 ahead = stands.Basis.Z.Normalized(), on = stands.Origin with { Y = level };
        bool dry = _terrain.Land.HeightAt(on.X, on.Z) > level - 0.3f; // lost while it lay on the sand
        if (!it.Banged && age >= way.Bang)
        {
            it.Banged = true;
            _plumes.Ball(stands.Origin + Vector3.Up * 2.5f, 3.4f * size);
            if (!dry) { _plumes.Column(on, 2.6f * size, 0.05f); _plumes.Column(on + ahead * 3 * size, 1.8f * size, 0.15f); Shock.Send(on, 0.11f * size); }
            _plumes.Scatter(stands.Origin + Vector3.Up * 3, 2, 16, 14, new Color(0.10f, 0.10f, 0.11f), 0.45f, hot: 1);
            WaterMarks.Ring(on, 5 * size);
            WaterMarks.Foam(on, half * 0.9f, 8);
            Jolt(on, 2.1f * size);
            // The tanks run out, and the sea burns long after the ship is gone.
            if (half > 7) WaterMarks.Oil(on + ahead * _plumes.Any(-0.3f, 0.3f) * half, half * 0.8f, 40 + 14 * size);
            _effects.Glow(on + Vector3.Up * 4, 12 * size, new Color(1f, 0.46f, 0.12f), 0.5f);
        }
        if (age > way.Lasts + (way.Lies ? 0 : 3)) return;
        if (age < way.Lasts * 0.6f && heart.Y > level - 3) _effects.Burn(heart + Vector3.Up * 3, 0.95f, delta * 1.6f);
        if (dry) return;
        // Air comes up all along the hull, most where it goes under.
        if ((it.Arcs -= delta) < 0 && age < way.Lasts)
        {
            it.Arcs = 1.5f;
            WaterMarks.Foam(on + ahead * half * _plumes.Any(-0.5f, 0.5f), half * _plumes.Any(0.35f, 0.6f), 4.5f);
            if (!way.Lies && age > way.Lasts * 0.7f) { WaterMarks.Ring(on, 3.5f * size); _plumes.Column(on + ahead * half * _plumes.Any(-0.4f, 0.4f), 1.1f * size); }
        }
        _effects.Bubble(on + ahead * half * _plumes.Any(-0.5f, 0.5f), 3 * size, delta);
    }

    private void Spiral(Breakage.Broken broken, Remains it, Collapse way, Vector3 heart, float age, float level, float delta)
    {
        bool great = it.Scene.Slow && UnitModels.LengthOf(it.Type) > 14;
        Vector3 ahead = it.Scene.Stands.Basis.Z with { Y = 0 };
        if (great && age < way.Bang) { HullBurns(it.Type, heart, ahead.Normalized(), delta); return; }
        if (age < way.Bang) { if (Soaring.Flies) FallsWith(it, way, age, delta); _effects.Burn(heart, 0.9f, delta * 3, it.Type.Reach < 2700 ? 0.4f : 0.9f, (way.PlaceOf(way.Heart, age + 0.1f) - heart) * 10, 1 + it.Scene.Seed % 997); return; }
        if (it.Banged) return;
        it.Banged = true;
        bool wet = _terrain.Land.HeightAt(heart.X, heart.Z) < level - 0.3f, tiny = it.Type.Reach < 2700 && !it.Scene.Slow; // a drone, not much larger than a man
        float size = it.Scene.Slow ? 2 : tiny ? 0.45f : Math.Clamp(it.Type.Reach / 5500f, 0.7f, 1.5f);
        Vector3 at = heart with { Y = Math.Max(it.Scene.Ground(heart.X, heart.Z), level) };
        bool roof = at.Y > Math.Max(_terrain.Land.HeightAt(heart.X, heart.Z), level) + 1.5f;
        _effects.Explode(at, size);
        if (size > 1) Jolt(at, 1.6f * size);
        if (great) HullStrikes(it.Type, at, ahead.Normalized(), wet);
        if (wet) { _plumes.Column(at, 2.4f * size); WaterMarks.Ring(at, 3 * size); WaterMarks.Foam(at, 4 * size, 5); if (size > 1) WaterMarks.Oil(at, 4.5f * size, 25); return; }
        if (!roof) Scars.Burn(at, 3.6f * size, 90);
        LightField(at);
        if (size > 1 && !roof) Scars.Crater(at, 2.2f * size);
        if (!roof) _terrain.Trails.Stain(at, 5 * size, false, 255);
        _plumes.Scatter(at + Vector3.Up, 1.5f, 13, 8, Plumes.Dust with { A = 1 }, 0.4f);
        _plumes.Ball(at + Vector3.Up, 2 * size, 0.05f);
        _plumes.Fire(way.PlaceOf(way.Heart, 99) + Vector3.Up * 0.5f, (tiny ? 0.7f : 1.1f) * size, tiny ? 4 : IsThronged(at) ? 5 : 13, tiny ? 0.34f : 1, tiny ? 0.2f : 0.8f);
    }

    // ---- Houses of the land ----

    private const int MostOfHouse = 5; // models of one house that break: a block of flats is one, a farm three

    // A stone is made by the code, and a palm in a yard is a plant: neither has a file to cut, and a shot at such a house ended in an error.
    private static bool HasModel(string name) => name != "stone" && !Flora.IsPlant(name); // no text
    private readonly Dictionary<int, Landscape.Thing[]> _partsOf = [];

    /// <summary>The models of a house. They stay the same for the whole match, and every damaged house asks for them in every picture: so the land is searched once.</summary>
    private Landscape.Thing[] ThingsOf(int house)
    {
        if (!_partsOf.TryGetValue(house, out Landscape.Thing[]? parts)) _partsOf[house] = parts = [.. Search(house)];
        return parts;
    }

    private IEnumerable<Landscape.Thing> Search(int house)
    {
        LandPlan plan = _terrain.Land.Worked; // it is drawn in the shape that it has here
        Landscape.Thing[] all = [.. _terrain.Land.Things.Where(t => t.Size >= 0.45f && HasModel(t.Name) && Map.HouseAt(Map.CellAt((int)(t.X * 1000), (int)(t.Z * 1000))) == house).OrderByDescending(t => t.Size).Take(MostOfHouse).Select(plan.Dress)];
        if (all.Length > 0) return all;
        // The middle of a round tower is a court and belongs to nobody: then it is the one that stands there.
        (float x, float z) = (Map.Houses[house].X / 1000f, Map.Houses[house].Y / 1000f);
        return [.. _terrain.Land.Things.Where(t => t.Size >= 0.45f && HasModel(t.Name) && Math.Abs(t.X - x) + Math.Abs(t.Z - z) < 3 && Map.HouseAt(Map.CellAt((int)(t.X * 1000), (int)(t.Z * 1000))) < 0).OrderBy(t => Math.Abs(t.X - x) + Math.Abs(t.Z - z)).Take(1).Select(plan.Dress)];
    }

    private Breakage.Look LookOf(Landscape.Thing thing, bool read = false) => _breakage.Prepare("scenery/" + thing.Name, () => (LandShapes.Levels(thing.Name), Scenery.Paint(thing.Name)), new CutModel.Manner(2.2f, 22, 0.4f), 1300, read);

    /// <summary>Somebody shoots at a house: its models are cut, before it falls.</summary>
    internal void PrepareHouse(int house) { foreach (Landscape.Thing thing in ThingsOf(house)) LookOf(thing); }

    /// <summary>A house of the land comes down. What is left of it under the pieces: see Scenery.Fall.</summary>
    private void BreakHouse(int house, Vector3 middle)
    {
        HealHouse(house);
        foreach (Landscape.Thing thing in ThingsOf(house))
        {
            Transform3D where = StandsOf(thing);
            Breakage.Look look = LookOf(thing);
            var scene = new Collapse.Scene(look.Cut is { } cut && cut.Box.Size.Y > 1.4f * Math.Min(cut.Box.Size.X, cut.Box.Size.Z) && cut.Box.Size.Y * thing.Size > 7 ? Ruin.Topple : Ruin.Fold, where, default, (_, at) => at, _terrain.Land.HeightAt, WaterLevel, middle + _plumes.Around(20), house * 31 + (int)thing.X);
            _breakage.Break(look, scene, new Color(0.112f, 0, 0), RuinStays, 2, tag: _bricks);
        }
        float high = 5;
        _plumes.Scatter(middle, 4, 9, 26, new Color(0.42f, 0.30f, 0.23f), 0.42f);
        _plumes.Glass(middle + Vector3.Down * 3, 5, 9, 22);
        Vector3 foot = middle with { Y = middle.Y - high };
        Color dust = new(0.50f, 0.40f, 0.31f, 0.34f);
        _plumes.Shards(Plumes.Form.Beam, middle, 4, 9, 7, new Color(0.13f, 0.08f, 0.05f), 1.8f, 0.4f, 0.2f, 60);
        _plumes.Shards(Plumes.Form.Slab, middle, 4, 7, 8, new Color(0.45f, 0.36f, 0.28f), 1.3f, 0, 0.3f, 60);
        Skirt(foot, 6, dust, 0.5f, 10);
        Skirt(foot, 8, dust, 1.3f, 14);
        _plumes.Pillar(foot + Vector3.Up * 2, 1.7f, 40, 0.7f, 1.4f, 7);
        for (int n = 0; n < 4; n++) _plumes.Fire(foot + new Vector3(Mathf.Sin(n * 2.4f) * 4.5f, 0.8f, Mathf.Cos(n * 2.4f) * 4.5f), _plumes.Any(1.4f, 2.6f), _plumes.Any(24, 50), 0, 1.6f + n * 0.3f);
        Scars.Burn(foot, 10, 85);
    }
    private Remains _bricks => _ofHouses ??= new Remains(Match.World.Types[Match.World.Types.Find("barracks")], new Collapse.Scene(Ruin.Fold, Transform3D.Identity, default, (_, at) => at, _terrain.Land.HeightAt, 0, default, 0), false);
    private Remains? _ofHouses;

    /// <summary>For pictures and tests: a unit is destroyed, whatever its health is.</summary>
    internal void Wreck(int unit)
    {
        _step.Wait();
        if (Match.World.TypeOf(unit).IsGiant) { typeof(World).GetMethod("Fell", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)!.Invoke(Match.World, [unit, -1, -1]); return; } // no text
        typeof(World).GetMethod("Destroy", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)!.Invoke(Match.World, [unit, EventKind.Destroyed, -1]); // no text
        _wentDown.Note(Match);
    }
}
