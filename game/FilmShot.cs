using Godot;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

/// <summary>Where the camera of a film stands and what it looks at.</summary>
/// <param name="Fov">The angle from the lower to the upper edge of the whole screen, in degrees.</param>
/// <param name="Sharp">How far away the picture is sharp, in m.</param>
public readonly record struct Eye(Vector3 Place, Vector3 Target, float Fov, float Sharp, float Roll = 0)
{
    /// <summary>Where a point is in the picture: 0 in the middle, 1 at the right and the upper edge of what the bars leave. Behind the camera it is far outside.</summary>
    public Vector2 On(Vector3 point)
    {
        Vector3 ahead = (Target - Place).Normalized(), right = ahead.Cross(Vector3.Up).Normalized(), up = right.Cross(ahead), way = point - Place;
        float deep = way.Dot(ahead), half = Mathf.Tan(Mathf.DegToRad(Fov / 2));
        return deep < 0.5f ? new Vector2(99, 99) : new Vector2(way.Dot(right) / (deep * half * 16 / 9), way.Dot(up) / (deep * half * FilmPage.Open));
    }

    public bool Shows(Vector3 point, float edge = 0.94f) => On(point) is var at && Math.Abs(at.X) < edge && Math.Abs(at.Y) < edge;
}

/// <summary>
/// The kinds of shots. Fly: slowly over a base or a fleet. Beside: along with somebody at the height of its driver. Chase: behind him. Front: it comes
/// towards us. Shoulder: past the one who shoots to the one who is hit. Orbit: around what falls. Long: a long lens from far away, over the water.
/// Still: the camera lies on the shore and they go past. Crane: it begins low and rises. Down: from above. Missile: behind one. Rise: a weapon is
/// launched. Below: from under the sea, up to a ship that sinks. Blast: the hit of a great weapon from far away. Away: the last look back.
/// </summary>
public enum ShotKind { Fly, Beside, Chase, Front, Shoulder, Orbit, Long, Still, Crane, Down, Missile, Rise, Blast, Away, Below }

/// <summary>One shot: a way for the camera around something that moves, and how fast the time goes.</summary>
public sealed class FilmShot
{
    public required ShotKind Kind { get; init; }
    /// <summary>Its length on the screen, in seconds.</summary>
    public required double Seconds { get; init; }
    /// <summary>The time of the match, as pieces of so many seconds on the screen at a speed. After the last one it goes on with its speed.</summary>
    public required (double Seconds, double Speed)[] Pace { get; init; }
    /// <summary>The tick of the match with which it begins.</summary>
    public required double Tick { get; init; }
    /// <summary>What the camera goes around, and what it looks at, at a tick.</summary>
    public required Func<double, Vector3> Anchor { get; init; }
    public required Func<double, Vector3> Target { get; init; }
    /// <summary>From the anchor to the camera: the direction (0 is along Z, as with units) and the height as angles, and how far. From the beginning to the end of the shot.</summary>
    public (float From, float To) Round, Up, Far, Fov;
    /// <summary>How much the hand of the cameraman shakes, in degrees.</summary>
    public float Hand;
    /// <summary>The camera itself has a place at every tick: it flies along. Then Round, Up and Far do not count.</summary>
    public Func<double, Vector3>? Rides;
    /// <summary>What it is about, for tests: where it is at a tick and how large, in m.</summary>
    public required Func<double, (Vector3 Place, float Reach)> About { get; init; }
    public double Worth { get; set; }

    /// <summary>The same way of the camera in more time.</summary>
    internal FilmShot Longer(double seconds, double pace) => new()
    {
        Kind = Kind, Seconds = seconds, Pace = [(seconds, pace)], Tick = Tick, Anchor = Anchor, Target = Target, About = About, Round = Round, Up = Up, Far = Far, Fov = Fov, Hand = Hand, Rides = Rides,
    };

    /// <summary>The same time of the match, but the camera goes straight from one place to another.</summary>
    internal FilmShot From(Eye first, Eye last) => Longer(Seconds, Pace[0].Speed).Along((first, last));
    private (Eye First, Eye Last)? _along;
    private FilmShot Along((Eye, Eye) way) { _along = way; return this; }

    /// <summary>The tick at a moment of the shot.</summary>
    public double TickAt(double seconds)
    {
        double tick = Tick, speed = 1;
        foreach ((double lasts, double pace) in Pace)
        {
            speed = pace;
            double part = Math.Min(seconds, lasts);
            tick += part * pace * Tide.TicksPerSecond;
            seconds -= part;
            if (seconds <= 0) return tick;
        }
        return tick + seconds * speed * Tide.TicksPerSecond;
    }

    public double PaceAt(double seconds)
    {
        foreach ((double lasts, double pace) in Pace) { if (seconds < lasts) return pace; seconds -= lasts; }
        return Pace[^1].Speed;
    }

    public Eye At(double seconds)
    {
        float part = (float)Math.Clamp(seconds / Seconds, 0, 1.6), eased = Kind switch { ShotKind.Crane => Mathf.SmoothStep(0, 1, part), ShotKind.Away => Mathf.Lerp(part, Mathf.SmoothStep(0, 1, part), 0.5f), _ => part }; // the last picture never stands still
        double tick = TickAt(seconds);
        if (_along is var (first, last)) return new Eye(first.Place.Lerp(last.Place, part), first.Target.Lerp(last.Target, part), Mathf.Lerp(first.Fov, last.Fov, part), 1000);
        Vector3 target = Target(tick), place;
        float fov = Mathf.Lerp(Fov.From, Fov.To, eased);
        if (Rides != null) place = Rides(tick);
        else
        {
            float round = Mathf.Lerp(Round.From, Round.To, eased), up = Mathf.Lerp(Up.From, Up.To, eased), far = Mathf.Lerp(Far.From, Far.To, eased);
            place = Anchor(tick) + new Vector3(Mathf.Sin(round) * Mathf.Cos(up), Mathf.Sin(up), Mathf.Cos(round) * Mathf.Cos(up)) * far;
        }
        float away = place.DistanceTo(target);
        if (Hand > 0)
        {
            // Two slow waves that never meet: a hand, not a machine.
            float now = (float)seconds, reach = away * Mathf.DegToRad(Hand);
            target += new Vector3(Mathf.Sin(now * 2.1f) + 0.6f * Mathf.Sin(now * 5.3f + 1), Mathf.Sin(now * 2.7f + 2) + 0.5f * Mathf.Sin(now * 6.1f), Mathf.Cos(now * 1.9f)) * reach;
        }
        return new Eye(place, target, fov, Rides != null ? away : place.DistanceTo(About(tick).Place));
    }
}
