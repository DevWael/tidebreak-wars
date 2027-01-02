using Godot;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

// Everything that says: this flies. For the eye only, and only between two ticks: docs/sky-alive.md. How it lies in the air is in Soaring.cs.
public partial class Battle
{
    /// <summary>What the air remembers of one aircraft.</summary>
    private struct InAir
    {
        public int Id;
        public Vector3 Left, Right;     // where the lines of its wing tips end
        public float Gone, Power, Ropes; // Ropes: how far an airship has let them down, 0 to 1
        public bool Landed, Burnt;
        public int Home;                // whose deck or field it last stood on, + 1
        public float Deck;              // and how high it stood there, seen from the middle of that one
        public double Coned;
    }

    private readonly InAir[] _wakes = new InAir[Snapshot.Capacity];
    private Undercarriage? _wheels;
    private const float LinesEnd = 330; // zoom: from higher up nobody sees a line of cloud

    private void BeginAloft(float level, float delta)
    {
        if (_wheels == null) AddChild(_wheels = new Undercarriage(_terrain.Land));
        _wheels.Begin(Camera.GlobalPosition);
        WeatherKind kind = _weather.Now.Kind;
        _soaring.Wind = kind is WeatherKind.Clear or WeatherKind.Fog ? 0 : _weather.Now.Strength;
        if (Soaring.Flies)
        {
            if (_flock == null) AddChild(_flock = new Flock(_terrain.Land, Rules.MapFile.Alike(_terrain.Land.Id)));
            if (_sunRays == null) AddChild(_sunRays = new SunRays(_terrain.Land));
            _sunRays.Show(_focus, _zoom, level, kind == WeatherKind.Clear || kind == WeatherKind.Fog ? 0 : _weather.Now.Strength, _terrain.Sun.GlobalBasis.Z, _night == null ? 1 : Mathf.SmoothStep(0.5f, 0.2f, _night.Dark),
                _night == null || _weather.Now.Strength > 0.05f && kind != WeatherKind.Clear ? 0 : Mathf.SmoothStep(0.12f, 0.42f, _night.Dark) * Mathf.SmoothStep(0.68f, 0.55f, _night.Dark), delta);
            _flock.Show(_focus, _zoom, kind == WeatherKind.Clear && _night is not { Dark: > 0.45f } && Now.Isle == null, delta, _units.View);
        }
        _damp = kind is WeatherKind.Rain or WeatherKind.Snow or WeatherKind.Fog ? _weather.Now.Strength : 0;
    }

    private Flock? _flock;
    private SunRays? _sunRays;
    /// <summary>For pictures and tests.</summary>
    internal Flock Birds => _flock!;

    private float _damp; // how much water is in the air, 0 to 1

    /// <summary>How an aircraft lies there, with everything on it that moves.</summary>
    private Basis LeanOf(int i, UnitType type, Vector3 place, float heading, float level, float delta, out Vector3 off)
    {
        float above = place.Y - Math.Max(HeightAt(place.X, place.Z), level);
        // A deck or a field on sea legs is the ground for the one that comes home to it.
        if (type.Jet && (Match.World.MotherOf(i) is >= 0 and var mother ? mother : Match.World.FieldOf(i)) is >= 0 and var home && home < Now.Count)
        {
            ref InAir last = ref _wakes[i];
            if (last.Id != Now.Id[i] + 1) last = new InAir { Id = Now.Id[i] + 1, Landed = Now.Landed[i], Burnt = Now.Active[i] };
            if (Now.Landed[i]) (last.Home, last.Deck) = (home + 1, place.Y - Now.Place[home].Y - 1.3f);
            else if (last.Home == home + 1 && ((place - Now.Place[home]) with { Y = 0 }).LengthSquared() < 70 * 70) above = Math.Min(above, place.Y - Now.Place[home].Y - last.Deck);
        }
        _soaring.Hurts = Mathf.Clamp((0.55f - Now.Health[i]) / 0.5f, 0, 1);
        bool aims = Now.Aim[i] >= 0 || Now.Slung[i] >= 0;
        Basis turn = _soaring.Lean(i, type, place, heading, Now.Landed[i] ? 1 : Now.Sits[i], Now.Jammed[i], _clock, delta, out off, above, aims);
        _units.Steers(i, _soaring.SteeringOf(i, type));
        return turn;
    }

    /// <summary>Flames, wheels, lines and cones of cloud. Call it when it is drawn.</summary>
    private void DrawAloft(int i, UnitType type, float delta)
    {
        bool landed = Now.Landed[i], burns = Now.Active[i];
        Vector3[] jets = UnitModels.JetsOf(type);
        if (!Soaring.Flies)
        {
            if (!landed) foreach (Vector3 jet in jets) _effects.Jet(_units.PlaceOn(i, jet), (_units.On(i, Vector3.Back) - _units.On(i, Vector3.Zero)).Normalized(), burns, _zoom, delta);
            return;
        }
        ref InAir it = ref _wakes[i];
        if (it.Id != Now.Id[i] + 1) it = new InAir { Id = Now.Id[i] + 1, Landed = landed, Burnt = burns };
        Vector3 middle = _units.PlaceOn(i, Vector3.Zero);
        float reach = type.Reach / 1000f;
        if (!_units.Sees(middle, reach + 8)) { (it.Gone, it.Landed, it.Burnt) = (0, landed, burns); return; }
        (float wheels, float pulls, float bank, _, float rises) = _soaring.StateOf(i);
        Vector3 ahead = (_units.PlaceOn(i, Vector3.Back) - middle).Normalized();
        if (wheels > 0.02f && Undercarriage.Has(type)) _wheels!.Draw(type, new Transform3D(_units.TurnOf(i), middle), wheels, landed ? 0.07f : 0);

        // An airship at rest lets its ropes hang: two at the nose, one behind.
        if (type.Model == "zeppelin") it.Ropes = Mathf.MoveToward(it.Ropes, Now.Moving[i] ? 0 : 1, delta * 0.6f);
        if (it.Ropes > 0.02f && _zoom < LinesEnd)
            for (int n = 0; n < 3; n++)
            {
                Vector3 tied = _units.PlaceOn(i, new Vector3(n == 2 ? 0 : (n * 2 - 1) * reach * 0.07f, -reach * 0.16f, n == 2 ? -reach * 0.62f : reach * 0.66f));
                _companions.Hangs(tied, Math.Min(reach * (n == 2 ? 0.38f : 0.5f), (tied.Y - Math.Max(0, HeightAt(tied.X, tied.Z))) * 0.85f) * Mathf.SmoothStep(0, 1, it.Ropes), (float)_clock, i + n * 2.1f);
            }

        // It touches the ground.
        if (landed && !it.Landed && type.Reach > 2500)
        {
            Vector3 low = Vector3.Down * 1.2f;
            for (int side = -1; side <= 1; side += 2) _effects.Touches(_units.PlaceOn(i, new Vector3(side * reach * 0.30f, 0, -reach * 0.35f)) + low, ahead, Math.Clamp(reach / 6, 0.7f, 1.4f));
        }
        // Full power at the start, and when its crew asks for more.
        float wanted = landed ? 0 : burns ? 1 : rises > 0.3f ? 0.9f : wheels > 0.3f ? 0.12f : 0.22f + 0.25f * pulls;
        it.Power = Mathf.MoveToward(it.Power, wanted, delta * (wanted > it.Power ? 4 : 1.6f));
        if (!landed || it.Power > 0.1f) foreach (Vector3 jet in jets) _effects.Exhaust(_units.PlaceOn(i, jet), ahead, it.Power, delta, _zoom < 150);

        if (burns && !it.Burnt && type.Jet && jets.Length > 0 && !landed && _clock > it.Coned && _zoom < LinesEnd)
        {
            it.Coned = _clock + 4;
            _effects.Cone(middle + ahead * reach * 0.1f, ahead, ahead * type.Speed * Tide.TicksPerSecond / 1000f * 1.3f, reach * 0.9f);
        }
        (it.Landed, it.Burnt) = (landed, burns);
        float tip = UnitModels.TipOf(type);
        if (tip <= 0 || !type.Jet || type.Circles > 0 || landed || wheels > 0.5f || _zoom > LinesEnd) { it.Gone = 0; return; }
        // A hard curve squeezes the water out of the air, and wet air gives it sooner.
        float strong = Math.Clamp((Math.Abs(bank) - 0.62f) * 2.4f, 0, 1) * Math.Clamp(pulls * 1.2f, 0, 1) + _damp * 0.5f * Math.Clamp(Math.Abs(bank) * 2.4f - 0.6f, 0, 1);
        if (strong < 0.12f) { it.Gone = 0; return; }
        float back = -0.22f * reach;
        Vector3 left = _units.PlaceOn(i, new Vector3(tip, _units.BentAt(i, type, tip), back)), right = _units.PlaceOn(i, new Vector3(-tip, _units.BentAt(i, type, -tip), back));
        if (it.Gone <= 0 || it.Left.DistanceTo(left) > 30) { (it.Left, it.Right, it.Gone) = (left, right, 0.01f); return; }
        float step = it.Left.DistanceTo(left);
        if (step < Mathf.Lerp(1.6f, 4, Mathf.SmoothStep(60, 220, _zoom))) return;
        float fades = Math.Min(1, it.Gone / 7);
        _effects.TipLine(it.Left, left, Math.Min(1, strong) * fades, i * 0.37f % 1, it.Gone);
        _effects.TipLine(it.Right, right, Math.Min(1, strong) * fades, i * 0.71f % 1, it.Gone);
        (it.Left, it.Right, it.Gone) = (left, right, it.Gone + step);
    }

    /// <summary>By night a field has lamps around its pads, and the way in burns while somebody comes home.</summary>
    private void LightPads(NightView night, int i, UnitType type, float delta)
    {
        if (!Soaring.Flies) return;
        (Transform3D where, _) = _buildings.LastOf(i);
        Vector3 place = Now.Place[i] with { Y = where.Origin.Y }; // the model of a field stands beside its place: see Shift in BuildingModels
        if (!night.Shows(place, 60)) return;
        int pads = type.Pads;
        Basis turn = where.Basis.Orthonormalized(); // the model is larger or smaller than it was made, the pads are not
        for (int pad = 0; pad < pads; pad++)
        {
            (int x, int z) = World.PadAt(pad, pads);
            Vector3 At(float dx, float dz) => place + turn * new Vector3((x / 1000f) + dx, 1.1f, z / 1000f + dz);
            night.Glow(At(0, 0), 11, Cool * 0.34f);
            if (_zoom > 260) continue;
            for (int n = 0; n < 4; n++) _effects.Burns(At(n % 2 == 0 ? 5.2f : -5.2f, n < 2 ? 5.4f : -5.4f), new Color(0.35f, 0.75f, 2.0f) * 0.9f, 0.62f, delta);
        }
    }

    /// <summary>A lost one draws a long dark line behind itself, from the wing that was hit.</summary>
    private void FallsWith(Remains it, Collapse way, float age, float delta)
    {
        if (it.Scene.Slow || it.Type.Reach < 2700) return;
        float off = UnitModels.TipOf(it.Type) * 0.4f * (it.Scene.Wing == 0 ? 1 : it.Scene.Wing);
        _effects.FallLine(way.At(it.Scene.Stands * new Vector3(off, 0, 0), Math.Max(0, age - delta)), way.At(it.Scene.Stands * new Vector3(off, 0, 0), age), Math.Clamp(it.Type.Reach / 6500f, 0.6f, 1.3f), it.Scene.Seed % 97 / 97f, age);
    }

    private static FallKind FallOf(UnitType type) => World.FallsHard(type) ? FallKind.Sinks : type.Model switch
    {
        "nightjar" or "ghost" or "night-owl" or "solar-ibis" => FallKind.Leaf, "arrow" or "blizzard" => FallKind.Dive, "night-crane" or "storm-glider" => FallKind.Flutter, "lammergeier" => FallKind.Drop,
        "gull" or "shrike" or "hornets" or "fledgling" => FallKind.Tumble,
        _ => type.Jet ? FallKind.Spiral : FallKind.Whirl,
    };

    /// <summary>The ground with the roofs on it, as it is now: what falls out of the sky lies on a house and not in it.</summary>
    private Func<float, float, float> RoofsAround(Vector3 place)
    {
        Landscape land = _terrain.Land;
        Map map = Match.World.Map;
        List<(Vector3 Middle, float Sin, float Cos, float Wide, float Deep, float Top)> roofs = [];
        for (int i = 0; i < Now.Count; i++)
        {
            if (!Now.Alive[i] || Now.Kind[i] != Mover.Fixed || (Now.Place[i] - place) with { Y = 0 } is var far && far.LengthSquared() > 90 * 90) continue;
            UnitType type = Match.World.Types[Now.Type[i]];
            if (type.Wide < 2 || !_buildings.Has(type)) continue;
            float tall = LookOf(type) is { Cut: { } cut } ? cut.Box.Size.Y * 0.72f : Portraits.TallOf(type) * 0.6f;
            roofs.Add((_buildings.LastOf(i).Where.Origin, Mathf.Sin(Now.Heading[i]), Mathf.Cos(Now.Heading[i]), type.Wide * 0.86f, type.Deep * 0.86f, tall));
        }
        return (x, z) =>
        {
            int cell = map.CellAt((int)(x * 1000), (int)(z * 1000));
            float high = land.HeightAt(x, z) + Snapshot.RoofOf(map, cell);
            foreach ((Vector3 middle, float sin, float cos, float wide, float deep, float top) in roofs)
            {
                float dx = x - middle.X, dz = z - middle.Z;
                if (Math.Abs(dx * cos - dz * sin) < wide && Math.Abs(dx * sin + dz * cos) < deep) high = Math.Max(high, middle.Y + top);
            }
            return high;
        };
    }
}
