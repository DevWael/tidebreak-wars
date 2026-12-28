using Godot;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

/// <summary>
/// The way of the camera in the first seconds of a match: in over the sea, low past a village or a fort, once around the base that is just
/// being put up, and then up to exactly the usual view of it. It is found by trying: hundreds of ways are compared, and the one wins that
/// comes over open water, has something to pass, turns little and sees the base. The same match always has the same way. docs/first-last.md
/// </summary>
public sealed class Overture
{
    /// <summary>The seconds in which the flight ends, the turn around the base ends, and everything is over.</summary>
    public readonly double Arrives, Turned, Lasts;
    /// <summary>What it flies past, for tests and pictures, and its name there.</summary>
    public string Passes { get; private set; } = "";
    /// <summary>The direction from the base to where the camera comes from, as an angle: 0 is along Z.</summary>
    public float From => _round.From;
    /// <summary>Whether it comes in over water.</summary>
    public float OverSea { get; private set; }

    private readonly Skyline _sky;
    private readonly Vector3 _base, _last, _lastEye;
    private readonly float _lastYaw, _lastUp, _lastFar;
    private Vector2[] _way = [];          // every two metres
    private float[] _height = [];
    private Vector3? _sight;              // what it passes, and how large that is
    private float _sightReach;
    private (float From, float To) _round;
    private float _up, _far;
    /// <summary>From which side the camera sees the base when it is unfolded.</summary>
    public float Rests => _round.To;
    private const float Step = 2, Usual = 40, Wide = 54, Near = 33; // m, and the angle of the lens at the end, low over the ground and before the base, in degrees

    /// <summary>What can be flown past.</summary>
    public readonly record struct Sight(string Name, Vector3 Place, float Reach, float Worth);

    /// <param name="home">The middle of the main building.</param>
    /// <param name="focus">What the usual view looks at, with its distance, its angle down and its turn, in radians.</param>
    /// <param name="rivals">Where the enemies live: it stays away from there, so it tells nothing.</param>
    /// <param name="brief">Somebody has seen this coast today: only the end of the way.</param>
    public Overture(Skyline sky, Vector2 size, Vector3 home, Vector3 focus, float far, float down, float yaw, IEnumerable<Sight> sights, IReadOnlyList<Vector3> rivals, bool brief)
    {
        (_sky, _base, _last, _lastFar, _lastUp, _lastYaw) = (sky, home, focus, far, down, yaw);
        _lastEye = focus + Polar(yaw, down, far);
        (Arrives, Turned, Lasts) = brief ? (1.5, 2.9, 5.0) : (5.2, 7.7, 9.8);
        Find(size, [.. sights], rivals, brief);
    }

    private static Vector3 Polar(float round, float up, float far) => new Vector3(Mathf.Sin(round) * Mathf.Cos(up), Mathf.Sin(up), Mathf.Cos(round) * Mathf.Cos(up)) * far;

    // ---- The search ----

    private void Find(Vector2 size, Sight[] sights, IReadOnlyList<Vector3> rivals, bool brief)
    {
        var home = new Vector2(_base.X, _base.Z);
        // From where the base is seen well while the camera goes around it. It turns towards the usual view, never away from it.
        var rounds = new List<(float Round, float To, float Up, float Far, float Worth)>();
        for (int n = 0; n < 24; n++)
        {
            float round = n * Mathf.Tau / 24, left = Mathf.AngleDifference(round, _lastYaw), to = round + Math.Clamp(left, -0.75f, 0.75f);
            foreach (float up in (float[])[0.09f, 0.14f, 0.21f, 0.32f, 0.46f])
                foreach (float far in (float[])[36, 42, 50, 64])
                {
                    bool good = true;
                    for (int k = 0; k <= 4 && good; k++)
                    {
                        Vector3 eye = _base + Vector3.Up * 4 + Polar(Mathf.Lerp(round, to, k / 4f), up, far);
                        good = eye.Y > _sky.TopAt(eye.X, eye.Z) + 3 && _sky.Sees(eye, _base + Vector3.Up * 6, 20) && _sky.Sees(eye, _base + Vector3.Up * 2 + Polar(_lastYaw + 0.6f, 0, 14), 8);
                    }
                    if (good) rounds.Add((round, to, up, far, -up * 26 - Math.Abs(left) * 5 - Math.Abs(far - 40) * 0.2f - Math.Max(0, Math.Abs(left) - 2.3f) * 14));
                }
        }
        if (rounds.Count == 0) rounds.Add((_lastYaw - 0.7f, _lastYaw, 0.7f, 90, 0)); // in a deep forest one looks from higher up

        float best = float.MinValue;
        foreach (var turn in rounds.GroupBy(r => r.Round).Select(g => g.MaxBy(r => r.Worth)))
        {
            Vector3 meets = _base + Vector3.Up * 4 + Polar(turn.Round, turn.Up, turn.Far);
            var end = new Vector2(meets.X, meets.Z);
            foreach (Sight? sight in sights.Select(s => (Sight?)s).Append(null))
                foreach (int side in sight == null ? (int[])[0] : [-1, 1])
                {
                    Vector2 pass = end;
                    if (sight is { } one)
                    {
                        var at = new Vector2(one.Place.X, one.Place.Z);
                        Vector2 leads = (end - at).Normalized();
                        pass = at + new Vector2(-leads.Y, leads.X) * side * (one.Reach * 0.55f + 26);
                        if (pass.DistanceTo(end) is < 50 or > 300) continue;
                    }
                    for (int n = 0; n < 24; n++)
                        foreach (float away in (float[])[70, 110, 160, 220])
                        {
                            Vector2 first = pass + Vector2.FromAngle(n * Mathf.Tau / 24) * away;
                            float length = away + pass.DistanceTo(end);
                            if (first.X < -120 || first.Y < -120 || first.X > size.X + 120 || first.Y > size.Y + 120 || length < 150 || length > (sight == null ? 320 : 380)) continue;
                            Vector2 comes = (pass - first).Normalized(), goes = sight == null ? comes : (end - pass).Normalized(), inwards = (home - end).Normalized();
                            float bend = Math.Abs(comes.AngleTo(goes)), last = Math.Abs(goes.AngleTo(inwards));
                            if (bend > 1.15f || last > 1.5f) continue;
                            int wet = 0, of = 0;
                            float climb = 0, before = _sky.Level, coast = 0;
                            for (float at = 0; at < length; at += 12, of++)
                            {
                                Vector2 here = at < away ? first + comes * at : pass + goes * (at - away);
                                float top = _sky.TopAt(here.X, here.Y);
                                if (top <= _sky.Level + 0.05f) { wet++; coast = at; }
                                (climb, before) = (climb + Math.Max(0, top - before), top);
                            }
                            bool starts = _sky.TopAt(first.X, first.Y) <= _sky.Level + 0.05f;
                            float sea = wet / (float)Math.Max(1, of), rival = rivals.Count == 0 ? 999 : rivals.Min(r => new Vector2(r.X, r.Z).DistanceTo(first)), own = home.DistanceTo(first);
                            float worth = turn.Worth + (sight?.Worth + 14 ?? 0) + (starts ? 30 : 0) + 34 * Math.Min(sea, 0.6f) - bend * 13 - last * 7 - climb * 0.16f - Math.Abs(length - 230) * 0.06f - (rival < own ? 40 + (own - rival) * 0.3f : 0);
                            if (worth <= best) continue;
                            (best, OverSea, Passes, _sight, _sightReach) = (worth, sea, sight?.Name ?? "", sight?.Place, sight?.Reach ?? 0);
                            (_round, _up, _far) = ((turn.Round, turn.To), turn.Up, turn.Far);
                            _way = Smooth(sight == null ? [first, end] : [first, pass, end]);
                        }
                }
        }
        if (_way.Length == 0) { Vector2 far = home + new Vector2(Mathf.Sin(_round.From), Mathf.Cos(_round.From)) * 300; Vector3 near = _base + Polar(_round.From, _up, _far); _way = Smooth([far, new(near.X, near.Z)]); }
        if (brief) _way = _way[Math.Max(0, _way.Length - (int)(90 / Step))..];
        Climb();
    }

    /// <summary>Lays a line of points at equal steps through the corners and takes the corners away.</summary>
    private static Vector2[] Smooth(Vector2[] corners)
    {
        var line = new List<Vector2>();
        for (int n = 0; n < corners.Length - 1; n++)
        {
            float length = corners[n].DistanceTo(corners[n + 1]);
            for (float at = 0; at < length; at += Step) line.Add(corners[n].Lerp(corners[n + 1], at / length));
        }
        line.Add(corners[^1]);
        Vector2[] so = [.. line];
        const int reach = 22;
        for (int round = 0; round < 3; round++)
        {
            var next = new Vector2[so.Length];
            for (int n = 0; n < so.Length; n++)
            {
                int near = Math.Min(reach, Math.Min(n, so.Length - 1 - n)); // both ends stay where they are
                Vector2 sum = default;
                for (int d = -near; d <= near; d++) sum += so[n + d];
                next[n] = sum / (2 * near + 1);
            }
            so = next;
        }
        return so;
    }

    /// <summary>How high it flies: low over the water, higher over trees and roofs that are still to come, and never with a jump.</summary>
    private void Climb()
    {
        int count = _way.Length;
        var needs = new float[count];
        float end = _base.Y + 4 + Mathf.Sin(_up) * _far;
        for (int n = 0; n < count; n++)
        {
            float top = _sky.Level;
            foreach (Vector2 aside in (Vector2[])[default, new(4, 0), new(-4, 0), new(0, 4), new(0, -4)]) top = Math.Max(top, _sky.TopAt(_way[n].X + aside.X, _way[n].Y + aside.Y));
            // Over land high enough that single plants are no picture, and down again where the base comes into sight.
            needs[n] = top <= _sky.Level + 0.05f ? top + 7.5f : Math.Max(top + 7, Math.Min(top, _sky.Level + 9) + 16 * Mathf.SmoothStep(16, 80, (count - 1 - n) * Step)); // walls and trees are passed as near as before
        }
        needs[^1] = end;
        // As high as it must be with a slope that is no more than so steep, seen from both sides.
        const float steep = 0.24f * Step;
        for (int n = 1; n < count; n++) needs[n] = Math.Max(needs[n], needs[n - 1] - steep);
        for (int n = count - 2; n >= 0; n--) needs[n] = Math.Max(needs[n], needs[n + 1] - steep);
        const int reach = 14;
        _height = new float[count];
        for (int n = 0; n < count; n++)
        {
            float sum = 0;
            int near = Math.Min(reach, Math.Min(n, count - 1 - n));
            for (int d = -near; d <= near; d++) sum += needs[n + d];
            _height[n] = Math.Max(sum / (2 * near + 1), needs[n] - 4.5f);
        }
    }

    // ---- The picture of a moment ----

    private (Vector3 Place, Vector3 Ahead) OnWay(float part)
    {
        Vector3 here = At(part * (_way.Length - 1)), next = At(part * (_way.Length - 1) + 32);
        return (here, next);

        Vector3 At(float n)
        {
            if (n >= _way.Length - 1) { Vector2 far = (_way[^1] - _way[Math.Max(0, _way.Length - 8)]).Normalized() * Step * (n - _way.Length + 1); return new Vector3(_way[^1].X + far.X, _height[^1], _way[^1].Y + far.Y); }
            int low = Math.Max(0, (int)n);
            float rest = n - low;
            return new Vector3(Mathf.Lerp(_way[low].X, _way[low + 1].X, rest), Mathf.Lerp(_height[low], _height[low + 1], rest), Mathf.Lerp(_way[low].Y, _way[low + 1].Y, rest));
        }
    }

    /// <summary>The same pace for most of the way, and slower towards the base: the part of the way after a part of the time.</summary>
    private static float Eased(float part)
    {
        const float brakes = 0.62f, pace = 2 / (1 + brakes); // from here on it slows down to nothing
        return part < brakes ? pace * part : 1 - pace * (1 - part) * (1 - part) / (2 * (1 - brakes));
    }

    private float RoundAt(double now) => Mathf.Lerp(_round.From, _round.To, Mathf.SmoothStep(0, 1, (float)Math.Clamp((now - Arrives + 0.6) / (Turned - Arrives + 1.2), 0, 1)));
    private float FarAt(double now) => _far * (1 - 0.10f * (float)Math.Clamp((now - Arrives) / (Turned - Arrives), 0, 1));
    private Vector3 Turning(double now) => _base + Vector3.Up * 4 + Polar(RoundAt(now), _up, FarAt(now));

    public Eye At(double now)
    {
        if (now >= Lasts) return new Eye(_lastEye, _last, Usual, _lastFar);
        // First the flight, and from its end on the turn around the base. They run into each other.
        float meets = Mathf.SmoothStep(0, 1, (float)Math.Clamp((now - Arrives + 0.9) / 1.4, 0, 1));
        (Vector3 place, Vector3 ahead) = OnWay(Eased((float)Math.Clamp(now / Arrives, 0, 1)));
        if (meets > 0) place = place.Lerp(Turning(now), meets);
        Vector3 look = ahead with { Y = Mathf.Lerp(ahead.Y, Math.Max(_sky.Level, _sky.TopAt(ahead.X, ahead.Z)), 0.5f) - 5 }, heart = _base + Vector3.Up * 7.5f;
        // It looks at what it passes, for as long as that lies ahead and near.
        if (_sight is { } sight)
        {
            Vector3 way = (sight - place) with { Y = 0 }, goes = (ahead - place) with { Y = 0 };
            float near = Mathf.SmoothStep(260 + _sightReach, 90, way.Length()), front = Mathf.SmoothStep(0.05f, 0.65f, way.Normalized().Dot(goes.Normalized()));
            look = look.Lerp(sight + Vector3.Up * 5, 0.75f * near * front);
        }
        float home = Mathf.SmoothStep(0, 1, (float)Math.Clamp((now - Arrives * 0.56) / (Arrives * 0.44 + 0.3), 0, 1));
        look = Towards(place, look, heart, home);
        double leaves = Turned - 0.8;
        float fov = Mathf.Lerp(Wide, Near, home), rise = (float)Math.Clamp((now - leaves) / (Lasts - leaves), 0, 1);
        if (rise > 0)
        {
            // Up to the usual view: around the base, not straight through what stands there, and out of the turn without a stop.
            float part = rise * rise * (3 - 2 * rise), round = Mathf.LerpAngle(RoundAt(now), _lastYaw, part), up = Mathf.Lerp(_up, _lastUp, part), far = Mathf.Lerp(FarAt(now), _lastFar, part);
            place = (_base + Vector3.Up * 4).Lerp(_last, part) + Polar(round, up, far);
            look = heart.Lerp(_last, part);
            fov = Mathf.Lerp(Near, Usual, part);
        }
        // A pilot, not a rail.
        float sways = (float)(1 - Math.Clamp((now - Arrives) / 1.5, 0, 1)) * 0.5f, t = (float)now;
        place += new Vector3(Mathf.Sin(t * 1.3f), 0.8f * Mathf.Sin(t * 1.7f + 1), Mathf.Cos(t * 1.1f)) * sways;
        return new Eye(place, look, fov, place.DistanceTo(look));
    }

    /// <summary>Between two things to look at, by the angle and not by the place: so the picture turns evenly.</summary>
    private static Vector3 Towards(Vector3 eye, Vector3 one, Vector3 other, float part)
    {
        Vector3 a = one - eye, b = other - eye;
        if (part <= 0) return one;
        if (part >= 1 || a.LengthSquared() < 1 || b.LengthSquared() < 1) return other;
        float turn = Mathf.LerpAngle(Mathf.Atan2(a.X, a.Z), Mathf.Atan2(b.X, b.Z), part), up = Mathf.Lerp(Mathf.Asin(a.Y / a.Length()), Mathf.Asin(b.Y / b.Length()), part);
        return eye + Polar(turn, up, Mathf.Lerp(a.Length(), b.Length(), part));
    }
}
