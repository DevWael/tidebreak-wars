using Godot;

namespace TidebreakWars.Game;

// The same eye that finds the shots of a film finds those of the last minute of a match. There nothing moves any more, so the take is one moment.
public sealed partial class FilmDirector
{
    /// <summary>What has just fallen, from the side and not far away: it goes down while the time nearly stands still.</summary>
    /// <param name="by">Where those stand who brought it down: past them is best.</param>
    /// <param name="air">Where aircraft are.</param>
    public FilmShot? Falls(Vector3 foot, float reach, float high, double seconds, Vector3? by, Vector3[] air)
    {
        Vector3 look = foot + Vector3.Up * high * 0.45f;
        Try[] all = [.. Around(ShotKind.Orbit, look, reach, [5, 10, 17], [reach * 2.3f + 15, reach * 3 + 24], 1, 0.90f, (43, 39), 26, 1)];
        // Whoever has won stands on the near side of the picture, and it falls away from him.
        if (by is { } victor && victor.DistanceTo(foot) > 8)
        {
            Vector3 way = ((victor - foot) with { Y = 0 }).Normalized();
            for (int n = 0; n < all.Length; n++) { float round = (all[n].Round.Item1 + all[n].Round.Item2) / 2; all[n] = all[n] with { Wish = 1 + 0.22f * (Mathf.Sin(round) * way.X + Mathf.Cos(round) * way.Z) }; }
        }
        // The time nearly stands still, so whoever flies through the picture would hang in front of it.
        for (int n = 0; n < all.Length; n++)
        {
            float round = (all[n].Round.Item1 + all[n].Round.Item2) / 2, up = all[n].Up.Item1;
            Vector3 eye = look + new Vector3(Mathf.Sin(round) * Mathf.Cos(up), Mathf.Sin(up), Mathf.Cos(round) * Mathf.Cos(up)) * all[n].Far.Item1, way = look - eye;
            int hides = air.Count(a => (a - eye).Dot(way) / way.LengthSquared() is > -0.1f and < 0.85f and var part && (eye + way * part).DistanceTo(a) < 4 + 9 * part);
            all[n] = all[n] with { Wish = all[n].Wish / (1 + 0.5f * hides) };
        }
        return Take(all, seconds);
    }

    /// <summary>Those who raise it stand large in front, at the height of their eyes, and behind the flag is as much of the army as there is.</summary>
    /// <param name="crowd">Where the army is.</param>
    /// <param name="rubble">What fell not long ago, and how far each lies around. It hides those who stand behind it.</param>
    public FilmShot? Among(Vector3 foot, float tall, double seconds, Vector3[] crowd, (Vector3 Place, float Half)[] rubble)
    {
        Try[] all = [.. Around(ShotKind.Orbit, foot + Vector3.Up * tall * 0.43f, 9, [-4.5f, -2, 1, 4], [23, 27, 32], 1, 0.95f, (46, 44), 16, 1)];
        for (int n = 0; n < all.Length; n++)
        {
            float round = (all[n].Round.Item1 + all[n].Round.Item2) / 2;
            var away = new Vector2(-Mathf.Sin(round), -Mathf.Cos(round));
            int behind = crowd.Count(c => new Vector2(c.X - foot.X, c.Z - foot.Z) is var way && way.Length() is > 12 and < 220 && way.Normalized().Dot(away) > 0.82f);
            all[n] = all[n] with { Wish = (1 + 0.4f * Math.Min(1, behind / 10f)) / (1 + 0.9f * Before(foot, round, all[n].Far.Item1, rubble)) };
        }
        return Take(all, seconds) ?? Rises(foot, tall, seconds, rubble);
    }

    /// <summary>Low over the water, inside the ring that ships sail around a flag: it stands large in front, and they pass behind it.</summary>
    /// <param name="ring">How far they are from it, in m.</param>
    /// <param name="side">Where they are, when it is not a whole ring.</param>
    public FilmShot? Ring(Vector3 foot, float tall, double seconds, float ring, Vector3? side)
    {
        Vector3 look = foot + Vector3.Up * tall * 0.36f;
        Try[] all = [.. Around(ShotKind.Orbit, look, 13, [-8, -5, -2, 2], [Math.Min(27, ring - 14), Math.Min(32, ring - 11)], 1, 0.96f, (48, 46), 12, 1)];
        for (int n = 0; n < all.Length; n++)
        {
            float round = (all[n].Round.Item1 + all[n].Round.Item2) / 2;
            var from = new Vector3(Mathf.Sin(round), 0, Mathf.Cos(round));
            Vector3 eye = look + from * all[n].Far.Item1;
            all[n] = all[n] with { Wish = (set.TopAt(eye.X, eye.Z) <= set.Level + 0.05f ? 1.25f : 0.8f) * (side is { } way ? 1 - 0.6f * from.Dot(way) : 1) };
        }
        return Take(all, seconds);
    }

    /// <summary>A flag goes up: from low, and up with it.</summary>
    public FilmShot? Rises(Vector3 foot, float tall, double seconds, (Vector3 Place, float Half)[] rubble)
    {
        Vector3 look = foot + Vector3.Up * tall * 0.52f;
        Try[] all = [.. Around(ShotKind.Crane, look, 11, [3, 6, 10], [44, 54, 66], 1, 1.06f, (44, 42), 24, 1)];
        for (int n = 0; n < all.Length; n++) all[n] = all[n] with { Wish = 1 / (1 + 0.6f * Before(foot, (all[n].Round.Item1 + all[n].Round.Item2) / 2, all[n].Far.Item1, rubble)) };
        return Take(all, seconds);
    }

    /// <summary>How many heaps lie between the camera and the flag, or under the camera.</summary>
    private static int Before(Vector3 foot, float round, float far, (Vector3 Place, float Half)[] rubble)
    {
        Vector2 way = new Vector2(Mathf.Sin(round), Mathf.Cos(round)) * (far + 2);
        return rubble.Count(r => new Vector2(r.Place.X - foot.X, r.Place.Z - foot.Z) is var at && (way * Math.Clamp(at.Dot(way) / way.LengthSquared(), 0.12f, 1)).DistanceTo(at) < r.Half + 4);
    }

    private FilmShot? Take(Try[] tries, double seconds)
    {
        int before = Shots.Count;
        Add(tries, take.From, seconds, [(seconds, 1)]);
        return Shots.Count > before && Shots[^1].Worth >= 0 ? Shots[^1] : null;
    }
}
