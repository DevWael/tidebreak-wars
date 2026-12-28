using Godot;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

// Animals, birds that follow the edge of the sea, and the things around the houses.
public sealed partial class LifeView
{
    // ---- Herds ----

    private record struct BeastState(Vector3 Place, Vector3 Goal, float Timer, float Step, float Pace, float Heading, float Lift);
    private BeastState[][] _herds = [];

    private void BeginHerds() => _herds = [.. _plan!.Herds.Select((herd, h) => herd.Places.Select((p, n) => new BeastState(p, p, Any(0, 9), n, 0, Any(0, Mathf.Tau), 0)).ToArray())];

    private static (float Walk, float Run) Gait(LifeKind kind) => kind switch { LifeKind.Hen or LifeKind.Goose => (0.5f, 2.6f), LifeKind.Cow or LifeKind.Buffalo => (0.7f, 4.5f), _ => (0.8f, 5.5f) };

    private void ShowHerds(float delta, float share)
    {
        for (int h = 0; h < _herds.Length; h++)
        {
            LifePlan.Herd herd = _plan!.Herds[h];
            bool afraid = _fear.Quiet(herd.Middle, _time) < Calm * 0.6f;
            if (!_crowd.Sees(herd.Middle, herd.Reach + (afraid ? 60 : 8))) continue;
            (float walk, float run) = Gait(herd.Kind);
            bool small = herd.Kind is LifeKind.Hen or LifeKind.Goose;
            for (int n = 0; n < herd.Places.Length * share; n++)
            {
                ref BeastState it = ref _herds[h][n];
                Vector3 own = herd.Places[n];
                if (afraid)
                {
                    // They crowd together at the far side of their pasture.
                    var luck = new Vector2(Mathf.Sin(n * 2.4f), Mathf.Cos(n * 2.4f)) * (small ? 0.6f : 1.5f) * Mathf.Sqrt(n + 0.5f);
                    it.Goal = herd.Middle + new Vector3(luck.X, 0, luck.Y);
                }
                else if ((it.Timer -= delta) < 0)
                {
                    it.Timer = Any(4, 16);
                    float round = Any(0, Mathf.Tau), far = Any(0.4f, small ? 1.6f : 3.2f);
                    it.Goal = own + new Vector3(Mathf.Sin(round), 0, Mathf.Cos(round)) * far;
                }
                // Out of the way of what drives.
                foreach ((int unit, float reach) in _near)
                {
                    Vector3 gap = (it.Place - _moment.Now.Place[unit]) with { Y = 0 };
                    if (gap.Length() < reach + 4) { it.Goal = it.Place + gap.Normalized() * 5; it.Timer = 3; }
                }
                Vector3 way = (it.Goal - it.Place) with { Y = 0 };
                float left = way.Length(), wanted = left < 0.15f ? 0 : afraid || left > 5 ? run : walk;
                it.Pace = Mathf.MoveToward(it.Pace, Math.Min(wanted, 0.3f + left * 2), delta * 6);
                if (left > 0.05f) it.Heading = Mathf.LerpAngle(it.Heading, Mathf.Atan2(way.X, way.Z), 1 - Mathf.Exp(-4 * delta));
                float step = Math.Min(left, it.Pace * delta);
                if (left > 0.01f) it.Place += way / left * step;
                it.Step += step * (small ? 14 : 4.2f);
                bool grazes = it.Pace < 0.2f && !afraid && Mathf.Sin(_time * 0.17f + n * 1.9f) > -0.55f;
                it.Lift = Mathf.MoveToward(it.Lift, grazes ? LifeModels.GrazeOf(herd.Kind) : 0, delta * 1.4f);
                it.Place = it.Place with { Y = _land.HeightAt(it.Place.X, it.Place.Z) };
                _crowd.Put(herd.Kind, new Transform3D(small ? Turned(it.Heading, 1.35f) : OnSlope(it.Place, it.Heading, 0.6f).Scaled(Vector3.One * (1.12f + 0.06f * (n % 4))), it.Place), Fleece(herd.Kind, n), 0, grazes ? _time * 5 + n : it.Step, Mathf.Clamp(it.Pace * 0.5f, 0, 0.75f), it.Lift, grazes ? 0.05f : 0.03f);
            }
            if (!herd.Dog || afraid) continue;
            // The dog goes around his herd, and lies down in between.
            float clock = _time * 0.09f + h, turn = clock + 0.8f * Mathf.Sin(clock * 2.1f), quick = 0.09f * Math.Abs(1 + 1.68f * Mathf.Cos(clock * 2.1f)) * (herd.Reach + 4);
            Vector3 dog = herd.Middle + new Vector3(Mathf.Sin(turn), 0, Mathf.Cos(turn)) * (herd.Reach + 4);
            bool ahead = 1 + 1.68f * Mathf.Cos(clock * 2.1f) > 0;
            dog.Y = _land.HeightAt(dog.X, dog.Z);
            _crowd.Put(LifeKind.Dog, new Transform3D(Turned(turn + (ahead ? Mathf.Pi / 2 : -Mathf.Pi / 2)), dog), _hide[h % 5], 0, turn * (herd.Reach + 4) * 5, Mathf.Clamp(quick * 0.5f, 0, 0.8f), 0, 0.05f);
        }
    }

    private static readonly Color[] _wool = [new("ffffff"), new("f0ebe0"), new("fffaf0"), new("e2dacb"), new("6e6258")], _hide = [new("ffffff"), new("d6bfa8"), new("fff4e6"), new("a89484"), new("e8d2b8")];
    private static Color Fleece(LifeKind kind, int n) => kind switch { LifeKind.Sheep => _wool[n % 11 == 7 ? 4 : n % 4], LifeKind.Goat or LifeKind.Cow or LifeKind.Hen => _hide[n * 7 % 5], LifeKind.Goose => _wool[2], _ => Colors.White.Lerp(new Color("c8beb4"), n % 3 / 2f) };

    // ---- Birds ----

    private record struct FlockState(float Far, float Aloft, float Since, float Flown);
    private FlockState[] _flocks = [];
    private float[] _gulls = [];

    private void BeginBirds() => (_flocks, _gulls) = (new FlockState[_plan!.Birds.Count], new float[_plan.Flights.Count]);

    private void ShowBirds(float delta, float share)
    {
        for (int f = 0; f < _flocks.Length; f++)
        {
            LifePlan.Shorebirds flock = _plan!.Birds[f];
            ref FlockState it = ref _flocks[f];
            bool heron = flock.Kind == LifeKind.Heron;
            // Where the sea ends now. The way goes down all the time.
            float wanted = _moment.Level - (heron ? 0.22f : 0.02f), low = 0, high = flock.Way.Length;
            for (int n = 0; n < 12; n++) { float middle = (low + high) / 2; if (flock.Way.At(middle, out _).Y > wanted) low = middle; else high = middle; }
            if (it.Far == 0) it.Far = low;
            it.Far = Mathf.MoveToward(it.Far, low, delta * (it.Aloft > 0.5f ? 9 : 1.6f));
            Vector3 middle0 = flock.Way.At(it.Far, out float heading);
            bool afraid = _fear.Quiet(middle0, _time) < 40 || IsNear(middle0, heron ? 22 : 30);
            if (afraid) it.Since = 0; else it.Since += delta;
            it.Aloft = Mathf.MoveToward(it.Aloft, it.Since < 14 ? 1 : 0, delta * (it.Since < 14 ? 0.55f : 0.22f));
            it.Flown += delta;
            if (!_crowd.Sees(middle0, it.Aloft > 0 ? 60 : 22)) continue;
            var across = new Vector3(Mathf.Cos(heading), 0, -Mathf.Sin(heading));
            for (int n = 0; n < flock.Count * share; n++)
            {
                float luck = Mathf.Abs(Mathf.Sin(n * 12.99f + f * 7.1f)), spread = heron ? 9 : 1.5f, clock = _time + n * 3.7f;
                // They walk to and fro along the edge of the water.
                float wander = Mathf.Sin(clock * 0.13f + luck * 6) * (heron ? 1.5f : 2.4f);
                Vector3 place = flock.Way.At(it.Far - (heron ? 0 : 2.2f * luck) + 0.6f * Mathf.Sin(clock * 0.31f), out _) + across * ((n - flock.Count / 2f) * spread + wander);
                float ground = _land.HeightAt(place.X, place.Z);
                if (ground < _moment.Level - (heron ? 0.6f : 0.12f)) ground = _moment.Level - (heron ? 0.6f : 0.12f);
                place.Y = ground;
                float turn = heading + Mathf.Pi / 2 * Mathf.Sign(Mathf.Cos(clock * 0.13f + luck * 6)) + 0.4f * Mathf.Sin(clock * 0.2f);
                float start = Mathf.Clamp(it.Aloft * 1.5f - luck * 0.5f, 0, 1);
                if (start <= 0)
                {
                    bool pecks = Mathf.Sin(clock * (heron ? 0.5f : 1.3f)) > 0.35f;
                    _crowd.Put(flock.Kind, new Transform3D(Turned(turn, 1.3f), place), Colors.White, 0, clock * 6, heron ? 0.05f : 0.35f, pecks ? LifeModels.GrazeOf(flock.Kind) * (heron ? 0.7f : 1) : 0, pecks ? 0.15f : 0);
                    continue;
                }
                // Up, out over the sea in a wide circle, and back.
                float round = it.Flown * (heron ? 0.28f : 0.5f) + luck * (heron ? 1.2f : 0.7f), wide = (heron ? 34 : 24) + 6 * luck, up = Mathf.SmoothStep(0, 1, start);
                Vector3 air = middle0 + new Vector3(Mathf.Sin(round) * wide, 0, Mathf.Cos(round) * wide);
                air.Y = Math.Max(_land.HeightAt(middle0.X, middle0.Z), _moment.Level) + (heron ? 15 : 9) + 5 * luck + 2 * Mathf.Sin(_time * 1.3f + luck * 9);
                Vector3 at = place.Lerp(air, up);
                float flies = Mathf.LerpAngle(turn, round + Mathf.Pi / 2, Mathf.SmoothStep(0, 0.4f, start));
                _crowd.Put(heron ? LifeKind.HeronFlying : LifeKind.WaderFlying, new Transform3D(Turned(flies) * new Basis(Vector3.Back, -0.35f * up), at), Colors.White, 0, _time * (heron ? 6 : 17) + luck * 9, 0, 0.1f, heron ? 0.5f : 0.75f);
            }
        }
        for (int g = 0; g < _gulls.Length; g++)
        {
            LifePlan.Gulls gulls = _plan!.Flights[g];
            bool afraid = _fear.Quiet(gulls.Middle, _time) < 30;
            float fright = _gulls[g] = Mathf.MoveToward(_gulls[g], afraid ? 1 : 0, delta * (afraid ? 0.5f : 0.06f));
            if (fright > 0.98f || _moment.Dark > 0.7f || !_crowd.Sees(gulls.Middle, gulls.Reach + 25)) continue;
            for (int n = 0; n < gulls.Count * share; n++)
            {
                float luck = Mathf.Abs(Mathf.Sin(n * 45.1f + g * 3.3f)), pace = (0.13f + 0.07f * luck) * (n % 3 == 0 ? -1 : 1), round = (_time + 100 * gulls.Luck) * pace + n * 2.1f;
                float wide = gulls.Reach * (0.35f + 0.6f * luck) * (1 + 3 * fright), wave = Mathf.Sin(_time * 0.21f + n * 1.7f);
                Vector3 at = gulls.Middle + new Vector3(Mathf.Sin(round) * wide, 0, Mathf.Cos(round) * wide * 0.8f);
                at.Y = Math.Max(gulls.Middle.Y, _moment.Level) + 11 + 8 * luck + 3 * wave + 30 * fright;
                bool glides = Mathf.Sin(_time * 0.7f + n * 2.6f) > 0.1f && fright < 0.1f;
                _crowd.Put(LifeKind.Gull, new Transform3D(Turned(round + (pace > 0 ? Mathf.Pi / 2 : -Mathf.Pi / 2)) * new Basis(Vector3.Back, pace > 0 ? -0.3f : 0.3f), at), Colors.White, 0, _time * 8 + n, 0, 0.12f, glides ? 0.05f : 0.5f);
            }
        }
    }

    private bool IsNear(Vector3 place, float reach)
    {
        foreach ((int unit, _) in _near) if (_moment.Now.Kind[unit] != Mover.Fixed && _moment.Now.Place[unit].DistanceSquaredTo(place) < reach * reach) return true;
        return false;
    }

    // ---- Things ----

    private byte[] _flat = []; // 1: somebody drove over it, or built there
    private int _asked;
    private float[] _roofs = []; // how high the smoke of each home rises, or 0

    private void BeginThings()
    {
        _flat = new byte[_plan!.Props.Count];
        var highs = new Dictionary<string, float>();
        _roofs = [.. _plan.Homes.Select((home, n) =>
        {
            if (n % 5 is 1 or 3) return 0;
            if (!highs.TryGetValue(home.Name, out float high)) high = highs[home.Name] = UnitModels.LoadLevels($"res://assets/scenery/{home.Name}.glb")[^1].GetAabb().End.Y;
            return high;
        })];
    }

    private void ShowThings(float share)
    {
        // A few each time: nobody sees whether a fence breaks a moment later.
        for (int n = 0; n < Math.Min(60, _flat.Length); n++)
        {
            int one = _asked++ % _flat.Length;
            if (_flat[one] != 0) continue;
            Vector3 place = _plan!.Props[one].Place;
            foreach ((int unit, float reach) in _near)
                if (_moment.Now.Kind[unit] != Mover.Foot && new Vector2(_moment.Now.Place[unit].X - place.X, _moment.Now.Place[unit].Z - place.Z).Length() < reach + 0.6f) { _flat[one] = 1; if (_crowd.Sees(place, 2)) _effects.Whirl(place + Vector3.Up * 0.5f); break; }
        }
        for (int n = 0; n < _flat.Length; n++)
        {
            LifePlan.Prop thing = _plan!.Props[n];
            if (n * 0.618f % 1 > share) continue;
            if (!_crowd.Sees(thing.Place, 3)) continue;
            float ease = thing.Village >= 0 ? _villages[thing.Village].Ease : 1;
            Vector3 size = Vector3.One * thing.Size;
            if (thing.Kind == LifeKind.Washing)
            {
                // It is taken in before the rain, the night and the war.
                float hangs = Mathf.SmoothStep(0.4f, 0.9f, ease) * (_moment.Wet || _moment.Dark > 0.6f ? 0 : 1);
                if (hangs <= 0) continue;
                size *= hangs;
            }
            if (_flat[n] != 0) size.Y *= 0.10f;
            bool lamp = thing.Kind == LifeKind.LampPost && _flat[n] == 0 && _moment.Dark > 0.12f && ease > 0.5f;
            _crowd.Put(thing.Kind, new Transform3D(new Basis(Vector3.Up, thing.Turn) * Basis.FromScale(size), thing.Place), thing.Kind == LifeKind.Hay ? Colors.White : thing.Dye, 0, 0, lamp ? 1 : 0);
            if (lamp) _battle.Night?.Glow(thing.Place, 11, Lantern * 0.55f);
        }
        if (_moment.Zoom > 300) return;
        for (int h = 0; h < _roofs.Length; h++)
        {
            LifePlan.Home home = _plan!.Homes[h];
            if (_roofs[h] <= 0 || IsDark(home.Village) || HasFallen(home.House) || !_crowd.Sees(home.Place, 7) || _battle.Fog is { } fog && fog.SightAt(home.Place) < 0.5f) continue;
            _effects.Hearth(home.Place + Vector3.Up * (_roofs[h] - 0.3f), _smoking);
        }
    }

    private float _smoking;
}
