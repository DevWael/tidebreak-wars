using Godot;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

// Who rides cannot turn on the spot: each bike follows its place in the squad in curves of its own, lies down into them and stops where its brakes let it.
// For the eye only: the squad is where the rules say. docs/motion-two.md
public partial class UnitModels
{
    private const float BikeLies = 0.62f, BikeRoom = 3.6f; // how far a bike lies down at most, in radians, and how near another may come, in m
    private const float Holds = 16, Speeds = 18, Stops = 30; // m/s2: in a curve, when he starts and when he brakes

    /// <summary>One bike rides on for a moment.</summary>
    /// <returns>How far it went, in m.</returns>
    private float Drive(ref Man man, int unit, int n, UnitType type, Vector3 post, float heading, bool moves)
    {
        if (_delta <= 0) return 0;
        Vector2 at = new(man.At.X, man.At.Z), goal = new(post.X, post.Z), was = new(man.Was.X, man.Was.Z);
        float dt = Math.Min(_delta, 1), scale = ManScale, pace = man.Speed * scale, full = Math.Max(3, type.Speed * Tide.TicksPerSecond / 1000f), gone = 0, before = pace;
        Vector2 flow = man.Was == default || was.DistanceTo(goal) > 5 ? Vector2.Zero : ((goal - was) / dt).LimitLength(1.3f * full);
        man.Was = post;
        // Who rides behind sees the first one turn, and turns after him.
        if (n > 0) { man.Follows = man.Follows.Lerp(flow, 1 - Mathf.Exp(-dt / (0.22f * n))); flow = man.Follows; goal -= flow * 0.22f * n; }
        // The other bike keeps its distance.
        Vector2 off = Vector2.Zero;
        for (int k = 0; k < MostFigures; k++)
            if (k != n && _men[unit * MostFigures + k] is { There: true } friend && new Vector2(at.X - friend.At.X, at.Y - friend.At.Z) is var away && away.Length() is > 0.01f and < BikeRoom and var near) off += away / near * (BikeRoom - near) * 2.2f;
        for (float left = dt; left > 1e-4f; left -= 0.033f)
        {
            float step = Math.Min(left, 0.033f);
            Vector2 way = goal - at, ahead = new(Mathf.Sin(man.Faces), Mathf.Cos(man.Faces));
            float far = way.Length(), wants = 0, steers = 0;
            bool there = !moves && far < 3.2f && (far < 0.9f || way.Dot(ahead) < 0.35f * far);
            if (!there)
            {
                Vector2 goes = flow + way * 2.1f + (pace > 1 ? off : Vector2.Zero);
                if (!moves) goes = goes.LimitLength(Mathf.Sqrt(1.6f * Stops * far));
                float turn = Mathf.AngleDifference(man.Faces, Mathf.Atan2(goes.X, goes.Y)), can = Math.Min(3.9f, Holds / Math.Max(1.5f, pace));
                wants = Math.Min(goes.Length(), 1.45f * full) * Math.Clamp(Mathf.Cos(turn), 0.25f, 1);
                steers = Math.Clamp(turn * 5, -can, can);
            }
            man.Steers = Mathf.Lerp(man.Steers, pace > 0.3f || wants > 0.3f ? steers : 0, 1 - Mathf.Exp(-11 * step));
            pace = Mathf.MoveToward(pace, wants, (wants > pace ? Speeds : Stops) * step);
            man.Faces = Mathf.Wrap(man.Faces + man.Steers * Math.Clamp(pace / 1.2f, 0, 1) * step, -Mathf.Pi, Mathf.Pi);
            at += new Vector2(Mathf.Sin(man.Faces), Mathf.Cos(man.Faces)) * pace * step;
            gone += pace * step;
        }
        (man.At.X, man.At.Z) = (at.X, at.Y);
        man.Speed = pace / scale; // at once: Step would smooth it a second time
        // He lies as far into the curve as it pulls him out of it. The fork goes down when he brakes, and comes up when he leaves.
        float push = (pace - before) / dt;
        man.Tilts = Mathf.Lerp(man.Tilts, Math.Clamp(Mathf.Atan(man.Steers * pace / 9.8f) * 0.62f, -BikeLies, BikeLies), 1 - Mathf.Exp(-9 * dt));
        man.Nods = Mathf.Lerp(man.Nods, push > 0 ? -0.011f * push : 0.006f * -push, 1 - Mathf.Exp(-10 * dt));
        return gone;
    }

    /// <summary>In a curve he sits more upright than his bike lies.</summary>
    private static string Curves(in Man man, string wants) => wants is "walk" or "run" && Math.Abs(man.Tilts) > (man.Does is "left" or "right" ? 0.10f : 0.20f) ? man.Tilts > 0 ? "left" : "right" : wants;

    /// <summary>Each bike of a squad: where its back wheel stands, which way it goes, how fast in m/s, and how hard it pulls, brakes or lies in a curve, from 0 to 1.</summary>
    public IEnumerable<(Vector3 Wheel, Vector3 Way, float Pace, float Hard)> BikesOf(int unit, UnitType type)
    {
        if (!_models.TryGetValue(type.Model, out int m) || !Models[m].Rides) yield break;
        for (int n = 0; n < Math.Min(_figures[unit], MostFigures); n++)
        {
            Man man = _men[unit * MostFigures + n];
            if (!man.There) continue;
            Vector3 way = new(Mathf.Sin(man.Faces), 0, Mathf.Cos(man.Faces));
            yield return (man.At - way * 0.74f * Models[m].Scale, way, man.Speed * Models[m].Scale, Math.Clamp(Math.Abs(man.Nods) * 7 + Math.Abs(man.Tilts) * 1.1f, 0, 1));
        }
    }
}
