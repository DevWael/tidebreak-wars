using Godot;
using TidebreakWars.Rules;
using TidebreakWars.Saves;

namespace TidebreakWars.Game;

/// <summary>Where the camera of the photo mode is, how it looks, and what it sees sharp.</summary>
public sealed class PhotoEye
{
    public const float Normal = 40; // the lens of a match, in degrees from top to bottom
    public Vector3 Place;
    /// <summary>In radians. Pitch: 0 is level, below 0 it looks down.</summary>
    public float Yaw, Pitch, Tilt;
    public float Lens = Normal;
    /// <summary>What is sharp, and how soft the rest is: 0 is sharp everywhere.</summary>
    public Vector3 Sharp;
    public float Soft;
    /// <summary>How fast the match goes on, as a part of the normal speed. 0: it stands still.</summary>
    public double Pace;
    /// <summary>The time of the photo mode, in s. It goes on while the match stands still.</summary>
    public double Clock;

    public Basis Basis => new Basis(Vector3.Up, Yaw) * new Basis(Vector3.Right, Pitch) * new Basis(Vector3.Back, Tilt);
    public Vector3 Ahead => new Basis(Vector3.Up, Yaw) * new Basis(Vector3.Right, Pitch) * Vector3.Forward;
}

// A battle that is photographed: the match stands still, the camera belongs to PhotoMode, and nothing is drawn that only helps a player.
// Everything here can be taken back, and nothing of it reaches the rules. See docs/camera.md.
public partial class Battle
{
    /// <summary>The camera of the photo mode, while it is on.</summary>
    internal PhotoEye? Photo { get; private set; }
    /// <summary>A photo mode is wanted.</summary>
    public event Action? PhotoWanted;
    /// <summary>In a match over a network nobody may stop the time of the others. Whoever builds that says no here; its replay is a match like every other.</summary>
    public bool CanPhoto => !_done && !Filmed && Together == null && !InScene && IsInsideTree();

    private (Vector3 Focus, float Zoom, float Wanted, float Yaw, Vector3? ZoomTo, bool Hidden, bool Plain, bool Fine, CameraAttributes? Lens)? _beforePhoto;

    internal void BeginPhoto(PhotoEye eye)
    {
        EndModes(); // a building that waits for its place would stand in every picture
        _beforePhoto = (_focus, _zoom, _wantedZoom, _yaw, _zoomTo, HudHidden, Strikes.Plain, _vehicles.Fine, Camera.Attributes);
        _cameraBefore = Camera.GlobalTransform;
        Photo = eye;
        Undress(true);
        UnitModels.Close = true;
        Camera.Attributes = new CameraAttributesPractical();
        Camera.Near = 0.12f;
        _terrain.BeginPhoto();
        FollowPhoto(eye);
    }

    /// <summary>Everything is as it was, to the last number.</summary>
    internal void EndPhoto()
    {
        if (Photo == null || _beforePhoto is not { } old) return;
        (Photo, _beforePhoto) = (null, null);
        (_focus, _zoom, _wantedZoom, _yaw, _zoomTo, HudHidden, Strikes.Plain, _vehicles.Fine, Camera.Attributes) = old;
        (Camera.Fov, Camera.Near) = (PhotoEye.Normal, 0.05f);
        Undress(false);
        UnitModels.Close = false;
        _units.Poses.Clear();
        PhotoHour(null);
        PhotoWeather(null);
        _terrain.EndPhoto();
        _terrain.Scenery?.Reach(1);
        MoveCamera(0);
    }

    /// <summary>For the self-test: the view that comes back, how many squads pose, and waiting until no tick is on its way.</summary>
    internal (Transform3D, Vector3, float, float, float) BeforePhoto => (_cameraBefore, _beforePhoto!.Value.Focus, _beforePhoto.Value.Wanted, _beforePhoto.Value.Yaw, PhotoEye.Normal);
    private Transform3D _cameraBefore;
    internal int Posing => _units.Poses.Values.Count(p => p.Pose != UnitModels.PhotoPose.None);
    internal Task Rest() => _step;

    private void Undress(bool on)
    {
        _ringDraw.Visible = !on;
        foreach (VentModel vent in _vents) vent.Undress(on);
        foreach (MeshInstance3D ring in GetChildren().OfType<PlaceMark>().SelectMany(m => m.GetChildren().OfType<MeshInstance3D>())) ring.Layers = on ? 0u : 1u;
        foreach (HarbourMark mark in _harbours) mark.Undress(on);
        if (IsInstanceValid(_boonView)) _boonView.Undress(on);
        if (on) Strikes.Plain = _vehicles.Fine = true;
    }

    private void FollowPhoto(PhotoEye eye)
    {
        Camera.GlobalTransform = new Transform3D(eye.Basis, eye.Place);
        Camera.Fov = eye.Lens;
        _terrain.Scenery?.Reach(Mathf.Clamp(Mathf.Tan(Mathf.DegToRad(PhotoEye.Normal / 2)) / Mathf.Tan(Mathf.DegToRad(eye.Lens / 2)), 1, 5));
        (_units.PhotoEye, _units.PhotoClock) = (eye.Place, eye.Clock);
        // The rest of the game asks for the place it looks at and how far away that is: how fine things are, where grass and rain are, how far shadows reach.
        Vector3 ahead = eye.Ahead, flat = ahead with { Y = 0 };
        float high = Math.Max(1, eye.Place.Y - Math.Max(WaterLevel, _terrain.Land.HeightAt(eye.Place.X, eye.Place.Z)));
        float far = Math.Min(ahead.Y < -0.02f ? high * flat.Length() / -ahead.Y : 1e6f, 42 + high * 1.5f);
        _focus = (eye.Place + flat.Normalized() * far) with { Y = 0 };
        _focus = new Vector3(Mathf.Clamp(_focus.X, 0, Map.Wide * 2), 0, Mathf.Clamp(_focus.Z, 0, Map.High * 2));
        _zoom = Mathf.Clamp(new Vector2(far, high).Length() / 1.232f, 70, 330);
        _yaw = eye.Yaw;
        if (Camera.Attributes is not CameraAttributesPractical lens) return;
        bool soft = eye.Soft > 0.01f && CanBlur;
        float sharp = Math.Max(0.6f, (eye.Sharp - eye.Place).Dot(ahead)), deep = 0.5f + sharp * Mathf.Lerp(0.16f, 0.04f, eye.Soft); // around the thing itself all is sharp
        (lens.DofBlurFarEnabled, lens.DofBlurFarDistance, lens.DofBlurFarTransition) = (soft, sharp + deep, 2 + sharp * Mathf.Lerp(2.6f, 0.7f, eye.Soft));
        (lens.DofBlurNearEnabled, lens.DofBlurNearDistance, lens.DofBlurNearTransition) = (soft && sharp > 2, Math.Max(0.1f, sharp - deep), Math.Max(0.5f, sharp * Mathf.Lerp(0.8f, 0.45f, eye.Soft)));
        lens.DofBlurAmount = 0.02f + 0.10f * eye.Soft;
    }

    /// <summary>The simple renderer has no soft pictures.</summary>
    internal static bool CanBlur => Telling.Renderer != "gl_compatibility";

    // ---- What the eye sees and what stands in its way ----

    private float PhotoLevel => Tides.Level(Now.Tick) / 1000f;
    private const float EyeHigh = 1.7f; // of a soldier as he is drawn, he is a little larger than life

    /// <summary>The thing under a point of the screen: a unit or a building that can be seen, the ground, or the sea.</summary>
    internal (Vector3 Place, int Unit)? PhotoHit(Vector2 screen)
    {
        Vector3 from = Camera.ProjectRayOrigin(screen), way = Camera.ProjectRayNormal(screen);
        float level = PhotoLevel, best = float.MaxValue;
        int unit = -1;
        for (int i = 0; i < Now.Count; i++)
        {
            if (!Now.Alive[i] && !Now.Remembered[i] || Now.Within[i] >= 0 || Now.IsInside(i)) continue;
            (Vector3 middle, Vector3 half, float turn) = PhotoBox(i);
            if ((middle - from).Dot(way) < -half.Length() || HitsBox(from, way, middle, half.Max(Vector3.One * 0.9f), turn) is not { } at || at >= best) continue;
            (best, unit) = (at, i);
        }
        float ground = float.MaxValue;
        for (float t = 0.5f, step = 0.4f; t < Math.Min(best, 1400); t += step, step = 0.4f + t * 0.006f)
        {
            Vector3 point = from + way * t;
            if (point.Y > 90 && way.Y >= 0) break;
            if (!InIsle(point) && point.Y > (from.Y < level ? StandsAt(point.X, point.Z) : Math.Max(level, StandsAt(point.X, point.Z)))) continue;
            ground = t;
            break;
        }
        if (Math.Min(best, ground) is var near && near > 1399) return null;
        return best <= ground ? (unit >= 0 ? PhotoBox(unit).Middle : from + way * best, unit) : (from + way * ground, -1);
    }

    /// <summary>The room that a unit or a building takes.</summary>
    internal (Vector3 Middle, Vector3 Half, float Turn) PhotoBox(int i)
    {
        UnitType type = Match.World.Types[Now.Type[i]];
        Vector3 place = PlaceOf(i);
        float reach = type.Reach / 1000f;
        if (Now.Kind[i] == Mover.Fixed)
        {
            float tall = _tall.TryGetValue(type.Index, out float known) ? known : _tall[type.Index] = FilmSet.Measured(type), foot = Math.Max(place.Y, _terrain.Land.HeightAt(place.X, place.Z));
            if (Now.Floats[i] || Now.Legs[i]) foot = Math.Max(foot, PhotoLevel);
            return (new Vector3(place.X, foot + tall / 2, place.Z), new Vector3(type.Wide, tall, type.Deep) / 2 * new Vector3(2, 1, 2), 0);
        }
        float high = IsGiant(type) ? GiantModels.HeightOf(type.Model) : Now.Kind[i] switch { Mover.Foot => 3.2f, Mover.Ship => 3 + reach * 0.5f, _ => 3.2f };
        return (place + Vector3.Up * high / 2, new Vector3(Now.Kind[i] == Mover.Foot || IsGiant(type) ? reach : Math.Min(reach, 1 + reach * 0.4f), high / 2, reach), Now.Heading[i]);
    }

    private static float? HitsBox(Vector3 from, Vector3 way, Vector3 middle, Vector3 half, float turn)
    {
        var back = new Basis(Vector3.Up, -turn);
        Vector3 at = back * (from - middle), along = back * way;
        float near = 0, far = float.MaxValue;
        for (int n = 0; n < 3; n++)
        {
            if (Math.Abs(along[n]) < 1e-6f) { if (Math.Abs(at[n]) > half[n]) return null; continue; }
            float a = (-half[n] - at[n]) / along[n], b = (half[n] - at[n]) / along[n];
            (near, far) = (Math.Max(near, Math.Min(a, b)), Math.Min(far, Math.Max(a, b)));
        }
        return near <= far ? near : null;
    }

    private readonly Dictionary<int, float> _tall = []; // of the buildings, by type
    private Dictionary<(int, int), List<Landscape.Thing>>? _stands; // houses, rocks and trunks, in squares of 32 m

    /// <summary>The top of what the land has at a place: the ground, a house, a rock, the road of a bridge.</summary>
    private float StandsAt(float x, float z)
    {
        float top = HeightAt(x, z);
        if (_stands == null)
        {
            _stands = [];
            FilmSet.MeasureLand(_terrain.Land);
            foreach (Landscape.Thing thing in _terrain.Land.Things)
                if (FilmSet.SizeOf(_terrain.Land, thing) is { Y: > 1.2f })
                    (_stands.TryGetValue(((int)(thing.X / 32), (int)(thing.Z / 32)), out List<Landscape.Thing>? list) ? list : _stands[((int)(thing.X / 32), (int)(thing.Z / 32))] = []).Add(thing);
        }
        for (int row = (int)(z / 32) - 1; row <= (int)(z / 32) + 1; row++)
            for (int column = (int)(x / 32) - 1; column <= (int)(x / 32) + 1; column++)
                if (_stands.TryGetValue((column, row), out List<Landscape.Thing>? near))
                    foreach (Landscape.Thing thing in near)
                    {
                        Vector3 size = FilmSet.SizeOf(_terrain.Land, thing);
                        Vector2 off = new Vector2(x - thing.X, z - thing.Z).Rotated(thing.Turn);
                        if (Math.Abs(off.X) > size.X / 2 || Math.Abs(off.Y) > size.Z / 2) continue;
                        int house = Map.HouseAt(CellOf(new Vector3(thing.X, 0, thing.Z)));
                        if (house >= 0 && house < _houseFell.Length && _houseFell[house]) continue;
                        top = Math.Max(top, _terrain.Land.HeightAt(thing.X, thing.Z) - thing.Sink + size.Y);
                    }
        return top;
    }

    /// <summary>How high a flight from one place to another has to go over the straight line, as a part of its length, to touch nothing.</summary>
    internal float PhotoHump(Vector3 from, Vector3 to)
    {
        float far = from.DistanceTo(to);
        int steps = Math.Clamp((int)(far / 2), 8, 80);
        foreach (float hump in (ReadOnlySpan<float>)[0.10f, 0.03f, 0.25f, 0.45f, 0.8f])
        {
            bool free = true;
            for (int n = 1; n < steps && free; n++)
            {
                float part = (float)n / steps;
                Vector3 at = from.Lerp(to, part) + Vector3.Up * Mathf.Sin(part * Mathf.Pi) * far * hump;
                free = at.Y > GroundBelow(at) + 1 && !IsFilled(at);
            }
            if (free) return hump;
        }
        return 1.2f; // over everything
    }

    /// <summary>Whether the camera would be inside of something: a house, a rock, a trunk, a building, a unit, a wall.</summary>
    private bool IsFilled(Vector3 at)
    {
        const float air = 0.7f; // around the lens
        if (InIsle(at, 2)) return true;
        ReadOnlySpan<Vector2> around = [new(0, 0), new(air, 0), new(-air, 0), new(0, air), new(0, -air)];
        foreach (Vector2 off in around)
        {
            float x = at.X + off.X, z = at.Z + off.Y, land = _terrain.Land.HeightAt(x, z), stands = StandsAt(x, z), road = HeightAt(x, z);
            if (road > land + 2.5f && stands <= road) { if (at.Y > road - 2 && at.Y < road + air) return true; } // below a bridge there is room
            else if (stands > land + 0.6f && at.Y < stands + air) return true;
            if (at.Y < Math.Max(land, 0) + 8 && at.Y < _walls.TopAt(x, z) + road + air && _walls.TopAt(x, z) > 0.1f) return true;
        }
        for (int i = 0; i < Now.Count; i++)
        {
            if (!Now.Alive[i] && !Now.Remembered[i] || Now.Within[i] >= 0 || Now.IsInside(i) || Now.Place[i].DistanceSquaredTo(at) > 90 * 90) continue;
            (Vector3 middle, Vector3 half, float turn) = PhotoBox(i);
            Vector3 off = new Basis(Vector3.Up, -turn) * (at - middle);
            if (Math.Abs(off.X) < half.X + 0.4f && Math.Abs(off.Y) < half.Y + 0.4f && Math.Abs(off.Z) < half.Z + 0.4f) return true;
        }
        return false;
    }

    /// <summary>Moves the camera as far as there is room: along a wall and not into it, and over the ground at the height of the eyes of a soldier.</summary>
    internal Vector3 PhotoStep(Vector3 from, Vector3 to)
    {
        to = Within(to);
        float far = from.DistanceTo(to);
        if (far < 1e-4f) return Within(from);
        if (IsFilled(from)) return Within(from.MoveToward(to with { Y = Math.Max(to.Y, from.Y + far) }, far)); // something has come here: up and out of it
        int steps = Math.Clamp(Mathf.CeilToInt(far / 0.8f), 1, 60);
        Vector3 at = from, step = (to - from) / steps;
        for (int n = 0; n < steps; n++)
        {
            Vector3 next = Within(at + step);
            if (!IsFilled(next)) { at = next; continue; }
            bool slides = false;
            foreach (Vector3 part in (ReadOnlySpan<Vector3>)[step with { Y = 0 }, step with { X = 0 }, step with { Z = 0 }, new(step.X, 0, 0), new(0, 0, step.Z), new(0, step.Y, 0)])
                if (part != step && part.LengthSquared() > 1e-8f && Within(at + part) is var aside && !IsFilled(aside)) { (at, slides) = (aside, true); break; }
            if (!slides) break;
        }
        return at;
    }

    private Vector3 Within(Vector3 at)
    {
        at.X = Mathf.Clamp(at.X, 4, Map.Wide * 2 - 4);
        at.Z = Mathf.Clamp(at.Z, 4, Map.High * 2 - 4);
        // Where the sea is deep enough the camera goes down into it, to just over the floor.
        float land = _terrain.Land.HeightAt(at.X, at.Z), ground = CanDive && PhotoLevel - land > 1.8f ? land + 0.75f : Math.Max(land + EyeHigh, PhotoLevel + 1.1f);
        at.Y = Mathf.Clamp(at.Y, ground, 330);
        return at;
    }

    // ---- Hour and weather, only for the eye ----

    private bool _photoNight; // the match is one by day, and has a night only for the photo

    /// <param name="hour">0 to 24, or null for that of the match.</param>
    internal void PhotoHour(float? hour)
    {
        NightView.Held = hour is { } at ? Terrain.DarkAt(at) : null;
        _terrain.PhotoHour = hour;
        if (hour != null && _night == null) { _photoNight = true; SetUpNight(new NightView(_terrain, new DayClock(DayChoice.Night))); }
        if (hour != null || !_photoNight) return;
        _photoNight = false;
        ForceNight(false);
        _night = null;
    }

    /// <param name="kind">Clear is a kind too. Null is that of the match.</param>
    internal void PhotoWeather(WeatherKind? kind)
    {
        WeatherView.Forced = kind is { } wanted ? (wanted, 70, false) : null;
        if (kind == null) _weather.Forget();
    }

    // ---- Time ----

    /// <summary>For a moment out of the past: plays the last bit up to it at once, so that smoke hangs in the air and foam lies behind the ships.</summary>
    internal void RunTo(double tick, int most = 200)
    {
        for (int n = 0; n < most && TickNow < tick - 0.01 && !AtEnd; n++)
        {
            _step.Wait();
            double delta = Math.Min(1.0 / 30, (tick - TickNow) * TickLength + 1e-4);
            _clock += delta;
            AdvanceMatch(delta);
            Draw((float)delta);
        }
    }

    /// <summary>For pictures: some time for weather and smoke while the match stands still.</summary>
    internal void PlayALittle(int steps) { for (int n = 0; n < steps; n++) { MoveCamera(0); Draw(1 / 30f); } }

    internal void PhotoLook(Texture? cube) => _terrain.SetLook(cube);
    internal float GroundBelow(Vector3 place) => Math.Max(PhotoLevel, _terrain.Land.HeightAt(place.X, place.Z));
    /// <summary>The same for a camera: under water it is the floor of the sea.</summary>
    internal float FloorBelow(Vector3 eye) => eye.Y < PhotoLevel ? _terrain.Land.HeightAt(eye.X, eye.Z) : GroundBelow(eye);
    internal bool SeesUnit(int unit) => unit < Now.Count && (Now.Alive[unit] || Now.Remembered[unit]);

    /// <summary>A free place before a thing, near and low, on the side from which the camera comes. Null when there is no room.</summary>
    internal Vector3? PhotoStand(int unit, Vector3 place, PhotoEye eye)
    {
        (Vector3 middle, Vector3 half, float turn) = unit >= 0 ? PhotoBox(unit) : (place + Vector3.Up, new Vector3(2, 1, 2), 0f);
        float size = half.Length(), far = Mathf.Clamp(size * 2.9f, 9, 130) * Mathf.Tan(Mathf.DegToRad(PhotoEye.Normal / 2)) / Mathf.Tan(Mathf.DegToRad(Math.Clamp(eye.Lens, 20, 60) / 2));
        Vector3 off = (eye.Place - middle) with { Y = 0 };
        float from = off.LengthSquared() > 0.01f ? Mathf.Atan2(off.X, off.Z) : eye.Yaw;
        foreach (float high in (ReadOnlySpan<float>)[0.16f, 0.45f, 0.9f])
            foreach (float aside in (ReadOnlySpan<float>)[0, 0.45f, -0.45f, 0.9f, -0.9f, 1.4f, -1.4f, 2.1f, -2.1f, 3.1f])
            {
                Vector3 at = Within(middle + new Vector3(Mathf.Sin(from + aside), high, Mathf.Cos(from + aside)) * far);
                if (IsFilled(at)) continue;
                Vector3 way = middle - at;
                bool free = true;
                for (float part = 0.06f; part < 1 - size * 1.1f / way.Length() && free; part += 0.05f) free = at + way * part is var point && point.Y > Math.Max(PhotoLevel, StandsAt(point.X, point.Z));
                if (free) return at;
            }
        return null;
    }

    /// <summary>The match up to now, for its last seconds.</summary>
    internal (ReplayHead Head, Tape Tape) PhotoTape() { _step.Wait(); return Taped(); }

    internal void WantPhoto() { if (CanPhoto) PhotoWanted?.Invoke(); }

    /// <summary>Soldiers near the camera look at it, then cheer, then do again what they did.</summary>
    /// <returns>Whether somebody could do it.</returns>
    internal bool Pose(int unit)
    {
        if (unit < 0 || !Now.Alive[unit] || Now.Kind[unit] != Mover.Foot || Now.Swims[unit] || PlaceOf(unit).DistanceTo(Photo!.Place) > 60) return false;
        _units.NextPose(unit);
        return true;
    }
}
