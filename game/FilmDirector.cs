using Godot;
using TidebreakWars.Film;
using Script = TidebreakWars.Film.Script;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

/// <summary>
/// Makes shots out of a take. For each it tries many places for the camera and takes the best one: nothing stands in front, it goes through
/// nothing, the one it is about has a good size, there is something going on, and the light comes from the side. Chance has no part in it:
/// the same take gives the same shots.
/// </summary>
/// <param name="sun">The way to the sun, or null when there is none.</param>
public sealed partial class FilmDirector(Take take, FilmSet set, Vector3? sun, Vector2 size)
{
    private const int Looks = 9; // moments of a shot that are looked at
    private ShotKind? _last;
    private Vector3 _lastWay;
    private Actor? _lastActor;
    private readonly HashSet<Actor> _seen = []; // who had a shot of his own in this scene
    public readonly List<FilmShot> Shots = [];
    private bool _calm; // a shot for the first screen: the view is turned aside for the menu, so both sides of it have to be free

    private readonly record struct Try(ShotKind Kind, Func<double, Vector3> Anchor, Func<double, Vector3> Target, Func<double, (Vector3, float)> About, (float, float) Round, (float, float) Up, (float, float) Far, (float, float) Fov, float Hand, Actor? Who, float Wish, Func<double, Vector3>? Rides = null, Flying? Flight = null);

    // ---- The scenes ----

    /// <summary>The first picture: home, before anything has happened.</summary>
    public void Open(double tick, double seconds, int team)
    {
        Actor[] own = [.. take.Actors.Where(a => a.Team == team && a.Falls > take.Until)];
        Actor? home = own.Where(a => a.IsBuilding).MaxBy(a => (a.Type.Role == Role.Command, a.Type.Cost, -a.Id));
        double first = Math.Round(seconds * 0.55), rest = seconds - first;
        Vector3 middle = home?.Places[0] ?? (own.Length > 0 ? own[0].At(0) : take.Middle);
        // Where most of what is built stands, or it would fly over empty sand.
        Actor[] near = [.. own.Where(a => a.IsBuilding && a.Places[0].DistanceTo(middle) < 120)];
        if (near.Length > 1) middle = near.Aggregate(Vector3.Zero, (sum, a) => sum + a.Places[0]) / near.Length;
        Add(Around(ShotKind.Fly, middle + Vector3.Up * 4, 26, [8, 13, 20], [105, 140], 0.52f, 0.72f, (40, 38), 24, 1), tick, first, [(first, 1.5)]);
        double next = Shots[^1].TickAt(first);
        List<Try> close = [];
        foreach (Actor one in Best(own.Where(a => !a.IsBuilding && Moves(a, next, next + rest * 20) > 5), 5, a => a.Type.Cost)) close.AddRange([.. Alongside(one, next, 1), .. Before(one, next, 0.9f)]);
        if (home != null) close.AddRange(Around(ShotKind.Crane, home.Places[0] + Vector3.Up * FilmSet.HeightOf(home.Type) * 0.4f, home.Reach, [4, 8], [home.Reach * 2.4f + 10, home.Reach * 3.2f + 14], 1, 1, (44, 40), 14, 0.55f));
        if (close.Count > 0) Add(close, next, rest, [(rest, 1)]);
        else Add(Around(ShotKind.Crane, middle, 14, [5, 9], [40, 60], 1, 1, (42, 38), 18, 1), next, rest, [(rest, 1)]);
    }

    /// <summary>One calm shot of a place, for the film behind the first screen.</summary>
    /// <param name="units">It is about whoever is there and moves or shoots, and not about the place.</param>
    public void LookAt(Vector3 place, double tick, double seconds, bool units)
    {
        _calm = true;
        var tries = new List<Try>();
        double until = tick + seconds * 20;
        if (units)
            foreach (Actor one in Best(take.Actors.Where(a => !a.IsBuilding && Lives(a, tick, until) && a.At(take.StepOf((tick + until) / 2)).DistanceTo(place) < 70), 6, a => a.Type.Cost + 60 * a.Shots((int)tick, (int)until) - 10 * a.At(take.StepOf((tick + until) / 2)).DistanceTo(place)))
                tries.AddRange(one.Type.IsGiant ? Tower(ShotKind.Rise, one, take, 1.3f) : [.. Alongside(one, tick, 1), .. Before(one, tick, 1)]);
        if (tries.Count == 0) tries.AddRange([.. Around(ShotKind.Fly, place + Vector3.Up * 4, 17, [5, 9, 14], [38, 52, 68], 1, 0.88f, (42, 40), 14, 1)]);
        Add(tries, tick, seconds, [(seconds, 1)]);
    }

    /// <summary>Any scene that has a moment to which everything leads.</summary>
    /// <param name="units">The shots, each in units of the music.</param>
    /// <param name="slow">The great moment of the film: the time nearly stands still at its height.</param>
    /// <param name="above">It begins high over the battle, so that one understands who is where. Once in a film.</param>
    /// <param name="after">Seconds that the last shot goes on after its end.</param>
    public void Play(Scene scene, int[] units, double unit, bool slow, double after = 0, bool above = false)
    {
        bool last = scene.Kind == SceneKind.End;
        _isle = scene.Isle;
        double[] lengths = [.. units.Select(u => u * unit)];
        // The blow falls on a bar: one unit after the last cut, or with the last chord of all.
        double lead = last ? lengths[^1] : unit * (units[^1] > 2 && unit < 1.6 ? 2 : 1), tail = lengths[^1] - lead + after;
        // What a giant throws up needs its time to climb, so the slow part is shorter there.
        var pace = new List<(double, double)>();
        if (slow) pace.AddRange([(lead - 0.35, 1), (Math.Min(scene.Kind == SceneKind.GiantFalls ? 1.3 : 2.6, tail + 0.35), 0.28), (tail, 1)]); else pace.Add((lead + tail, 1));
        double begins = scene.Tick - (slow ? (lead - 0.35) + 0.35 * 0.28 : lead) * 20;
        // What comes before it, backwards. The first shot of many shows how they gather, in quick time.
        var starts = new double[lengths.Length];
        var speeds = new double[lengths.Length];
        starts[^1] = begins;
        for (int n = lengths.Length - 2; n >= 0; n--)
        {
            speeds[n] = n == 0 && lengths.Length > 2 && IsQuick(scene.Kind) ? 2.5 : 1;
            starts[n] = starts[n + 1] - lengths[n] * 20 * speeds[n];
        }
        for (int n = 0; n < lengths.Length; n++)
        {
            bool final = n == lengths.Length - 1;
            double until = starts[n] + lengths[n] * 20 * (final ? 1 : speeds[n]);
            List<Try> tries = scene.Isle ? [.. Isle(starts[n], last && final)] : above && !final && n == lengths.Length - 2 ? [.. Around(ShotKind.Fly, Ground(scene) + Vector3.Up * 4, 60, [24, 32, 40], [110, 140, 170], 1, 0.92f, (44, 41), 18, 1)] : final ? Blow(scene, starts[n], until, last) : n == 0 && lengths.Length > 1 ? Gather(scene, starts[n], until) : Fight(scene, starts[n], until);
            Add(tries, starts[n], final ? lengths[n] + after : lengths[n], final ? [.. pace] : [(lengths[n], speeds[n])]);
        }
    }

    /// <summary>Whether the first of many shots of a scene is in quick time. A giant takes eight seconds to fall, and each of them counts.</summary>
    private static bool IsQuick(SceneKind kind) => kind is not (SceneKind.Strike or SceneKind.Tide or SceneKind.GiantFalls or SceneKind.GiantWakes or SceneKind.IsleRises or SceneKind.IsleBreaks);

    /// <summary>How far back a scene begins, in ticks before its height. The same numbers as in Play.</summary>
    public static double Before(SceneKind kind, int[] units, double unit, bool slow)
    {
        double lead = kind == SceneKind.End ? units[^1] * unit : unit * (units[^1] > 2 && unit < 1.6 ? 2 : 1), all = (slow ? lead - 0.35 + 0.1 : lead) * 20;
        for (int n = 0; n < units.Length - 1; n++) all += units[n] * unit * 20 * (n == 0 && units.Length > 2 && IsQuick(kind) ? 2.5 : 1);
        return all;
    }

    /// <summary>A weapon leaves its silo.</summary>
    public void Launch(Vector3 source, double tick, double seconds, Power power)
    {
        Actor? silo = take.Actors.Where(a => a.IsBuilding).MinBy(a => a.Places[0].DistanceSquaredTo(source));
        Vector3 foot = silo?.Places[0] ?? source;
        float reach = silo?.Reach ?? 14, high = silo != null ? FilmSet.HeightOf(silo.Type) : 10;
        bool climbs = power.Works == Works.Hits && power.Aim != Rules.Aim.Line && power.Spread == 0 && power.Health == 0;
        // The missile of MissileStrike: it waits 1.3 s, and then it climbs faster and faster.
        Vector3 Look(double now) { float up = (float)Math.Max(0, (now - tick) / 20 - 1.3), rise = climbs ? up * up * 4.5f * (1 + up * 0.35f) : 0; return foot + Vector3.Up * (high * 0.45f + Math.Min(rise, 150) * 0.8f); }
        Add(Around(ShotKind.Rise, Look, _ => foot, reach, _ => (foot + Vector3.Up * high * 0.5f, reach), [3, 6, 9], climbs ? [reach * 3 + 40, reach * 4 + 60] : [reach * 2.6f + 12, reach * 3.4f + 20], 1, 0.94f, climbs ? (46, 54) : (44, 40), 8, 1), climbs ? tick + 14 : tick - 8, seconds, [(seconds, 1)]);
    }

    /// <summary>It hits.</summary>
    public void Blast(Scene scene, double tick, double seconds, double unit, bool slow, Power power)
    {
        Vector3 foot = Ground(scene);
        float reach = Math.Clamp(power.Reach / 1000f, 25, 90);
        Vector3 look = foot + Vector3.Up * reach * 0.6f;
        (double, double)[] pace = slow ? [(unit - 0.2, 1), (1.8, 0.35), (seconds, 1)] : [(seconds, 1)];
        List<Try> tries = [.. Around(ShotKind.Blast, look, reach * 0.8f, [5, 9, 14], [reach * 2.6f + 70, reach * 3.4f + 90], 1, 1.12f, (34, 38), 10, 1), .. Around(ShotKind.Long, look, reach * 0.8f, [4, 7], [230, 290], 1, 1, (20, 22), 5, 0.9f)];
        // The blow and its cloud, and then what is left.
        double first = seconds > 7.5 ? Math.Round(seconds * 0.55 / unit) * unit : seconds;
        Add(tries, tick, first, pace);
        if (first >= seconds) return;
        double rest = seconds - first, next = Shots[^1].TickAt(first);
        List<Try> after = [.. Around(ShotKind.Crane, foot + Vector3.Up * 4, reach * 0.45f, [6, 11], [reach * 1.5f + 20, reach * 2 + 30], 1, 1.1f, (42, 40), 20, 1)];
        foreach (Actor one in Best(Near(scene, next, next + rest * 20, reach + 60), 4, a => a.Type.Cost)) after.AddRange([.. Alongside(one, next, 0.9f), .. Before(one, next, 0.9f)]);
        Add(after, next, rest, [(rest, 1)]);
    }

    private Vector3 Ground(Scene scene) => new(scene.X / 1000f, set.TopAt(scene.X / 1000f, scene.Y / 1000f) is var top && take.Actors.Any(a => a.IsBuilding && a.Id == scene.Unit) ? take.Actors.First(a => a.Id == scene.Unit).Places[0].Y : Math.Min(top, set.Level + 14), scene.Y / 1000f);

    // ---- Who ----

    private static IEnumerable<Actor> Best(IEnumerable<Actor> all, int count, Func<Actor, double> worth) => all.OrderByDescending(worth).ThenBy(a => a.Id).Take(count);
    private float Moves(Actor one, double from, double until) => one.At(take.StepOf(from)).DistanceTo(one.At(take.StepOf(until)));
    private bool Lives(Actor one, double from, double until) => take.StepOf(from) >= one.Since - 0.5 && one.Falls >= until;

    private IEnumerable<Actor> Near(Scene scene, double from, double until, float within = 130)
    {
        Vector3 middle = Ground(scene);
        return take.Actors.Where(a => !a.IsBuilding && Lives(a, from, until) && a.At(take.StepOf((from + until) / 2)).DistanceTo(middle) < within);
    }

    /// <summary>How much room somebody needs in a picture. Soldiers are made to be seen as a group: from near their faces are crude.</summary>
    private static float Size(Actor one) => one.Type.Mover == Mover.Foot ? 9.5f : one.Type.IsGiant ? 32 : one.Reach;

    private const float Heart = 25; // m: the middle of a giant above its feet

    /// <summary>A giant as somebody on the ground sees it: from low, and up to it.</summary>
    private static IEnumerable<Try> Tower(ShotKind kind, Actor giant, Take take, float wish)
    {
        Func<double, Vector3> foot = t => giant.At(take.StepOf(t)) + Vector3.Up * 2, look = t => foot(t) + Vector3.Up * Heart;
        return Around(kind, look, foot, Size(giant), t => (look(t), 24), [2.5f, 6, 13], [85, 105, 130], 1, 0.92f, (46, 43), 16, wish, giant);
    }

    /// <summary>It falls: from the side, or towards us. The camera goes down with it.</summary>
    private static IEnumerable<Try> Topple(ShotKind kind, Actor giant, Take take, float wish)
    {
        (Vector3 way, int down) = giant.Topples!.Value;
        Vector3 foot = giant.At(take.StepOf(down)), middle = foot + way * 26 + Vector3.Up * 2;
        Vector3 Look(double t) => (foot + Vector3.Up * Heart).Lerp(foot + way * 28 + Vector3.Up * 9, Mathf.SmoothStep(0, 1, (float)Math.Clamp((t - down + 66) / 70, 0, 1)));
        foreach (Try one in Around(kind, Look, _ => middle, 34, t => (Look(t), 25), [3, 7, 13], [85, 105, 130], 1, kind == ShotKind.Away ? 1.5f : 0.95f, (47, 45), 14, wish, giant, rises: kind == ShotKind.Away ? 12 : 0))
        {
            float round = (one.Round.Item1 + one.Round.Item2) / 2, ahead = Mathf.Sin(round) * way.X + Mathf.Cos(round) * way.Z;
            yield return one with { Wish = wish * (ahead > 0.6f ? 1.25f : ahead > -0.4f ? 1.1f : 0.7f) }; // away from us one sees the least of it
        }
    }

    // ---- What each part of a scene is made of ----

    /// <summary>They come: a group from far, somebody who drives, the shore they go past.</summary>
    private List<Try> Gather(Scene scene, double from, double until)
    {
        var tries = new List<Try>();
        foreach (Actor one in Best(Near(scene, from, until, 190).Where(a => Moves(a, from, until) > 12), 5, a => Math.Min(70, Moves(a, from, until)) * (scene.Side < 0 || a.Team == scene.Side ? scene.Kind == SceneKind.End ? 3 : 1.4 : 1) + Math.Min(a.Type.Cost, 2500) / 60.0 + (a.Id == scene.Unit ? 60 : 0) + (a.Type.IsGiant ? 90 : 0)))
        {
            if (one.Type.IsGiant) { tries.AddRange(Tower(ShotKind.Rise, one, take, 1.15f)); continue; }
            tries.AddRange(Behind(one, from, Ground(scene), 1));
            tries.AddRange(Alongside(one, from, 0.95f));
            tries.AddRange(Before(one, from, 0.95f));
            Vector3 passes = one.At(take.StepOf((from + until) / 2)) + Vector3.Up;
            Func<double, Vector3> follow = t => one.At(take.StepOf(t)) + Vector3.Up * 1.2f;
            tries.AddRange(Around(ShotKind.Still, follow, _ => passes, Size(one), t => (follow(t), Size(one)), [3, 6], [Size(one) * 2 + 12, Size(one) * 2 + 20], 1, 1, (38, 34), 0, 1.05f, one));
            tries.AddRange(Around(ShotKind.Long, follow, follow, Size(one) * 1.6f, t => (follow(t), Size(one) * 1.6f), [4, 7], [120, 165], 1, 0.94f, (10.5f, 9.5f), 4, 1.05f, one));
        }
        Vector3 middle = Ground(scene) + Vector3.Up * 3;
        tries.AddRange(Around(ShotKind.Crane, middle, 20, [7, 14], [55, 80], 1, 0.9f, (42, 40), 16, 0.7f));
        // Where nobody drives, whoever stands there is worth a look, and what has been built.
        if (tries.Count > 200) return tries;
        foreach (Actor one in Best(take.Actors.Where(a => Lives(a, from, until) && a.At(take.StepOf(from)).DistanceTo(middle) < 170), 5, a => a.Type.Cost - a.At(take.StepOf(from)).DistanceTo(middle) * 8))
        {
            Vector3 look = one.At(take.StepOf(from)) + Vector3.Up * (one.IsBuilding ? FilmSet.HeightOf(one.Type) * 0.45f : 1.6f);
            tries.AddRange(Around(ShotKind.Orbit, look, Size(one), [5, 10], [Size(one) * 2.3f + 9, Size(one) * 3 + 16], 1, 0.9f, (40, 37), 20, 0.75f, one));
        }
        return tries;
    }

    /// <summary>They shoot.</summary>
    private List<Try> Fight(Scene scene, double from, double until)
    {
        var tries = new List<Try>();
        if (scene.Kind == SceneKind.GiantFalls && take.Actors.Find(a => a.Id == scene.Unit) is { } giant)
        {
            // Nobody looks at anything else now: from the ground, and past those who bring it down.
            Vector3 stands = giant.At(take.StepOf((from + until) / 2));
            tries.AddRange(Tower(ShotKind.Rise, giant, take, 1.15f));
            foreach (Actor one in Best(Near(scene, from, until, 150).Where(a => !a.Type.IsGiant && a.Team != giant.Team && a.At(take.StepOf((from + until) / 2)).DistanceTo(stands) > 40), 6, a => a.Shots((int)from - 40, (int)until) * 12 + a.Type.Cost / 40.0)) tries.AddRange(Over(one, stands, 1.3f));
            return tries;
        }
        foreach (Actor one in Best(Near(scene, from, until).Where(a => a.Shots((int)from - 5, (int)until + 5) > 0), 6, a => Math.Min(8, a.Shots((int)from, (int)until)) * 12 + Math.Min(a.Type.Cost, 3000) / 40.0 + (a.Id == scene.Unit ? 200 : 0) + (a.Type.IsGiant ? 60 : 0)))
        {
            if (one.Type.IsGiant) { tries.AddRange(Tower(ShotKind.Rise, one, take, 1.1f)); continue; }
            Vector3 at = one.At(take.StepOf((from + until) / 2));
            if (Aim(one, from, until) is { } goal && goal.DistanceTo(at) is > 8 and < 190) tries.AddRange(Over(one, goal, 1.15f));
            tries.AddRange(Alongside(one, from, 0.9f));
            tries.AddRange(Before(one, from, 1));
        }
        foreach (Flying flight in take.Flights.Where(f => f.Start >= from && f.Land <= until && f.Land - f.Start >= 14 && f.Gun.Flight is Flight.Missile or Flight.Rocket or Flight.Drone).OrderByDescending(f => f.Land - f.Start).ThenBy(f => f.Start).Take(3)) tries.Add(Follow(flight));
        if (tries.Count == 0) tries.AddRange(Gather(scene, from, until));
        return tries;
    }

    /// <summary>It falls.</summary>
    private List<Try> Blow(Scene scene, double from, double until, bool last)
    {
        Actor? falls = take.Actors.Find(a => a.Id == scene.Unit && a.Falls != int.MaxValue) ?? take.Actors.Where(a => a.Falls >= scene.Tick - 60 && a.Falls <= scene.Tick + 60 && a.At(take.StepOf(a.Falls)).DistanceTo(Ground(scene)) < 75).MaxBy(a => (a.IsBuilding, a.Type.Cost, -a.Id));
        var tries = new List<Try>();
        ShotKind kind = last ? ShotKind.Away : ShotKind.Orbit;
        if (take.Actors.Find(a => a.Id == scene.Unit && a.Type.IsGiant) is { } giant) return [.. giant.Topples != null ? Topple(kind, giant, take, 1.2f) : Tower(kind, giant, take, 1.2f)];
        if (scene.Kind == SceneKind.Hero && take.Actors.Find(a => a.Id == scene.Unit) is { } hero && Lives(hero, from, until))
        {
            Func<double, Vector3> look = t => hero.At(take.StepOf(t)) + Vector3.Up * 1.6f;
            tries.AddRange(Around(ShotKind.Orbit, look, look, Size(hero), t => (look(t), Size(hero)), [7, 13], [Size(hero) * 2 + 9, Size(hero) * 2.6f + 14], 1, 0.9f, (40, 37), 26, 1.2f, hero));
            if (Aim(hero, from, until) is { } goal && goal.DistanceTo(look(from)) > 8) tries.AddRange(Over(hero, goal, 1.25f));
        }
        if (falls != null)
        {
            float reach = falls.Reach, high = falls.IsBuilding ? FilmSet.HeightOf(falls.Type) : 3;
            Vector3 foot = falls.At(take.StepOf(falls.Falls));
            Func<double, Vector3> look = falls.IsBuilding ? _ => foot + Vector3.Up * high * 0.42f : t => falls.At(take.StepOf(Math.Min(t, falls.Falls))) + Vector3.Up * 1.5f;
            if (last) tries.AddRange(Around(kind, look, look, reach, t => (look(t), reach), [6, 11], [reach * 2.1f + 16, reach * 2.6f + 24], 1, 1.9f, (40, 42), 34, 1.2f, falls, rises: 17));
            else tries.AddRange(Around(kind, look, look, reach, t => (look(t), reach), [6, 12, 19], [reach * 2.2f + 14, reach * 2.8f + 22], 1, 0.92f, (41, 39), 32, 1.1f, falls));
            foreach (Actor shooter in Best(Near(scene, from, until, 170).Where(a => a.Team != falls.Team && a.Shots((int)from, (int)until + 10) > 0), 4, a => a.Shots((int)from, (int)until + 10) * 10 + a.Type.Cost / 60.0))
                if (!last && shooter.At(take.StepOf(from)).DistanceTo(foot) is > 12 and < 170) tries.AddRange(Over(shooter, foot + Vector3.Up * high * 0.3f, 1.05f));
        }
        else
        {
            Vector3 middle = Ground(scene) + Vector3.Up * 3;
            Actor? crowd = Best(Near(scene, from, until, 200), 1, a => a.Type.Cost - a.At(take.StepOf(from)).DistanceTo(middle) * 5).FirstOrDefault() ?? take.Actors.Where(a => a.Falls > until && Lives(a, from, from)).MinBy(a => a.Places[^1].DistanceSquaredTo(middle));
            if (crowd != null) middle = crowd.At(take.StepOf((from + until) / 2)) + Vector3.Up * 2;
            tries.AddRange(last ? Around(kind, middle, crowd?.Reach ?? 14, [8, 14], [44, 60], 1, 2.0f, (40, 42), 22, 1, rises: 14) : Around(kind, middle, 18, [9, 16, 26], [48, 66], 1, 0.9f, (42, 40), 26, 1));
            if (crowd != null && !last) tries.AddRange([.. Before(crowd, from, 1.1f), .. Alongside(crowd, from, 1)]);
        }
        if (!last && falls != null) tries.AddRange(FromBelow(falls));
        if (!last) tries.AddRange(Around(ShotKind.Down, Ground(scene) + Vector3.Up * 2, 24, [58, 66], [85, 110], 1, 0.9f, (40, 40), 14, 0.55f));
        return tries;
    }

    /// <summary>What he shoots at, as the place that he shoots at most.</summary>
    private Vector3? Aim(Actor one, double from, double until)
    {
        Vector3 at = one.At(take.StepOf((from + until) / 2));
        (int, Vector3, Vector3 To)[] fire = [.. take.Fire.Where(f => f.Tick >= from - 10 && f.Tick <= until + 10 && f.From.DistanceTo(one.At(take.StepOf(f.Tick))) < 3)];
        return fire.Length == 0 ? null : fire[fire.Length / 2].To is var to && to.DistanceTo(at) > 1 ? to : null;
    }

    // ---- The places that are tried ----

    private IEnumerable<Try> Around(ShotKind kind, Vector3 look, float reach, float[] up, float[] far, float from, float to, (float, float) fov, float sweep, float wish, Actor? who = null, float rises = 0) =>
        Around(kind, _ => look, _ => look, reach, _ => (look, reach), up, far, from, to, fov, sweep, wish, who, rises);

    /// <param name="up">Angles above the ground, in degrees.</param>
    /// <param name="from">The distance at the beginning and at the end, as a part of far.</param>
    /// <param name="sweep">How far it goes around, in degrees, both ways round.</param>
    private static IEnumerable<Try> Around(ShotKind kind, Func<double, Vector3> look, Func<double, Vector3> anchor, float reach, Func<double, (Vector3, float)> about, float[] up, float[] far, float from, float to, (float, float) fov, float sweep, float wish, Actor? who = null, float rises = 0)
    {
        for (int n = 0; n < 16; n++)
            foreach (float high in up)
                foreach (float away in far)
                    foreach (int side in sweep == 0 ? (int[])[1] : [-1, 1])
                    {
                        float round = n * Mathf.Tau / 16, turn = Mathf.DegToRad(sweep) * side, angle = Mathf.DegToRad(high);
                        yield return new Try(kind, anchor, look, about, (round - turn / 2, round + turn / 2), (angle, angle + Mathf.DegToRad(kind == ShotKind.Crane ? 16 : rises)), (away * from, away * to), fov, kind is ShotKind.Orbit or ShotKind.Still ? 0.10f : 0.03f, who, wish);
                    }
    }

    private IEnumerable<Try> Moving(ShotKind kind, Actor one, double from, float[] round, float[] up, float[] far, (float, float) fov, float drift, Func<double, Vector3> look, float wish)
    {
        float heading = Course(one, from);
        Func<double, Vector3> anchor = t => one.At(take.StepOf(t)) + Vector3.Up;
        foreach (float angle in round)
            foreach (int side in (int[])[-1, 1])
                foreach (float high in up)
                    foreach (float away in far)
                    {
                        float begin = heading + Mathf.DegToRad(angle) * side, high0 = Mathf.DegToRad(high);
                        yield return new Try(kind, anchor, look, t => (anchor(t), Size(one)), (begin, begin + Mathf.DegToRad(drift) * side), (high0, high0), (away, away * 0.92f), fov, 0.12f, one, wish);
                    }
    }

    /// <summary>Where he goes, or where he looks when he stands.</summary>
    private float Course(Actor one, double from)
    {
        Vector3 way = one.At(take.StepOf(from) + 15) - one.At(take.StepOf(from) - 2);
        return new Vector2(way.X, way.Z).Length() > 2.5f ? Mathf.Atan2(way.X, way.Z) : one.HeadingAt(take.StepOf(from));
    }

    private IEnumerable<Try> Alongside(Actor one, double from, float wish)
    {
        float heading = Course(one, from), ahead = Size(one) * 0.9f;
        return Moving(ShotKind.Beside, one, from, [58, 82, 112], [5, 9], [Size(one) * 2 + 6, Size(one) * 2.5f + 10], (38, 36), 12, t => one.At(take.StepOf(t)) + new Vector3(Mathf.Sin(heading) * ahead, 1.7f, Mathf.Cos(heading) * ahead), wish);
    }

    private IEnumerable<Try> Before(Actor one, double from, float wish) =>
        Moving(ShotKind.Front, one, from, [14, 28, 42], [4, 8], [Size(one) * 2 + 9, Size(one) * 2.6f + 15], (32, 30), 8, t => one.At(take.StepOf(t)) + Vector3.Up * 1.8f, wish);

    private IEnumerable<Try> Behind(Actor one, double from, Vector3 goal, float wish) =>
        Moving(ShotKind.Chase, one, from, [158, 170], [9, 14], [Size(one) * 2.2f + 8, Size(one) * 2.8f + 14], (44, 42), 7, t => one.At(take.StepOf(t)) is var at ? at + (goal - at).Normalized() * Math.Min(16, at.DistanceTo(goal)) * 0.8f + Vector3.Up * 1.5f : default, wish);

    /// <summary>Past his shoulder to what he shoots at.</summary>
    private IEnumerable<Try> Over(Actor one, Vector3 goal, float wish)
    {
        if (one.Type.Mover == Mover.Foot) wish *= 0.85f; // soldiers in the front fall, and then one looks at them
        Func<double, Vector3> anchor = t => one.At(take.StepOf(t)) + Vector3.Up * 1.4f;
        // At a giant one looks up.
        if (take.Actors.Exists(a => a.Type.IsGiant && new Vector2(a.At(take.StepOf(take.From)).X - goal.X, a.At(take.StepOf(take.From)).Z - goal.Z).Length() < 45)) goal += Vector3.Up * 20;
        foreach (float angle in (float[])[11, 19, 30])
            foreach (int side in (int[])[-1, 1])
                foreach (float high in (float[])[6, 11, 17])
                    foreach (float away in (float[])[Size(one) * 2 + 7, Size(one) * 2.7f + 12])
                    {
                        Vector3 way = anchor(0) - goal;
                        float begin = Mathf.Atan2(way.X, way.Z) + Mathf.DegToRad(angle) * side, high0 = Mathf.DegToRad(high);
                        yield return new Try(ShotKind.Shoulder, anchor, t => anchor(t).Lerp(goal + Vector3.Up * 1.5f, 0.45f), t => (anchor(t), Size(one)), (begin, begin + Mathf.DegToRad(5) * side), (high0, high0), (away, away * 0.93f), (38, 35), 0.14f, one, wish);
                    }
    }

    /// <summary>Behind a missile to its target.</summary>
    private Try Follow(Flying flight)
    {
        Vector3 Behind(double tick)
        {
            Vector3 here = flight.At(tick), next = flight.At(tick + 1), way = (tick < flight.Land - 1 ? next - here : flight.To - flight.At(flight.Land - 2)).Normalized();
            return here - way * 6.5f + Vector3.Up * 1.3f;
        }
        return new Try(ShotKind.Missile, flight.At, t => flight.At(t).Lerp(flight.To, 0.6f), t => (flight.At(t), 1.1f), default, default, default, (50, 44), 0.05f, null, 1.35f, Behind, flight);
    }

    // ---- The choice ----

    /// <param name="wide">The smoke itself belongs to the picture.</param>
    private void Add(IEnumerable<Try> tries, double tick, double seconds, (double, double)[] pace, bool wide = false)
    {
        Try[] all = [.. tries];
        if (all.Length == 0) return;
        foreach (Actor one in take.Actors) one.At(0); // makes its calm way, before many ask for it at once
        var shots = new FilmShot[all.Length];
        // Side by side, but the choice is in the order of the tries: every computer makes the same film.
        Parallel.For(0, all.Length, new ParallelOptions { MaxDegreeOfParallelism = Math.Max(1, System.Environment.ProcessorCount - 2) }, n => shots[n] = Shoot(all[n]));
        int best = 0;
        for (int n = 1; n < all.Length; n++) if (shots[n].Worth > shots[best].Worth) best = n;
        // Something stands before every place, mostly smoke. Then one steps back and sees the whole of it.
        if (shots[best].Worth < 0 && !wide)
        {
            Vector3 there = all[best].About(tick).Item1;
            Add(Around(ShotKind.Crane, there + Vector3.Up * 6, 45, [9, 14, 21], [120, 160, 200], 1, 0.94f, (40, 37), 16, 1), tick, seconds, pace, wide: true);
            return;
        }
        Eye middle = shots[best].At(seconds / 2);
        (_last, _lastWay, _lastActor) = (all[best].Kind, (middle.Target - middle.Place).Normalized(), all[best].Who);
        if (all[best].Who is { } own) _seen.Add(own);
        Shots.Add(shots[best]);

        FilmShot Shoot(Try one)
        {
            (double, double)[] own = pace;
            double begins = tick;
            if (one.Flight is { } flight)
            {
                // The missile leaves shortly after the cut, and is so slow that its flight fills the shot.
                double flies = (flight.Land - flight.Start) / 20.0, speed = Math.Clamp(flies / Math.Max(0.5, seconds - 0.5), 0.22, 1);
                (own, begins) = ([(seconds, speed)], flight.Start + 1);
            }
            var shot = new FilmShot { Kind = one.Kind, Seconds = seconds, Pace = own, Tick = begins, Anchor = one.Anchor, Target = one.Target, About = one.About, Round = one.Round, Up = one.Up, Far = one.Far, Fov = one.Fov, Hand = one.Hand, Rides = one.Rides };
            shot.Worth = Judge(shot, one, wide);
            return shot;
        }
    }

    /// <summary>The number of the first shot at or after a tick.</summary>
    private int FirstShot(double tick)
    {
        int low = 0, high = take.Fire.Count;
        while (low < high) if (take.Fire[(low + high) / 2].Tick < tick) low = (low + high) / 2 + 1; else high = (low + high) / 2;
        return low;
    }

    /// <summary>From 0, never, upwards. Below 0 something is in the way.</summary>
    private double Judge(FilmShot shot, in Try from, bool wide)
    {
        double worth = 0;
        int blocked = 0;
        Eye middle = shot.At(shot.Seconds / 2);
        for (int n = 0; n < Looks; n++)
        {
            double at = Math.Min(shot.Seconds, 14) * n / (Looks - 1), tick = shot.TickAt(at);
            Eye eye = shot.At(at);
            bool under = from.Kind == ShotKind.Below;
            float top = set.TopAt(eye.Place.X, eye.Place.Z, under);
            if (under && eye.Place.Y > set.Level - 1.1f) return -100 - blocked;
            if (eye.Place.Y < top + 0.9f) return -100 - blocked; // in the ground, a tree, a building or the sea
            (Vector3 place, float reach) = shot.About(tick);
            if (take.InIsle(eye.Place, tick, 14)) return -95 - blocked;
            bool clear = set.Sees(eye.Place, place + Vector3.Up * Math.Min(2, reach * 0.3f), reach + 2.5f, under) && (wide || under || !take.IsVeiled(eye.Place, place, tick));
            if (!clear || !_isle && take.IsBehindIsle(eye.Place, place, tick)) blocked++;
            // Not for a base from above: there the ground itself is near. And not for one who stands before us himself.
            if (from.Rides == null && !under && eye.Place.DistanceTo(place) > reach + 20)
            {
                if (set.IsClose(eye.Place, eye.Target, 0)) return -80 - blocked;
                if (set.IsClose(eye.Place, eye.Target, 0.28f) || set.IsClose(eye.Place, eye.Target, -0.28f)) worth -= 4;
            }
            if (_calm)
            {
                if (set.IsClose(eye.Place, eye.Target, 0.15f) || set.IsClose(eye.Place, eye.Target, 0.30f) || set.IsClose(eye.Place, eye.Target, 0.45f) || set.IsClose(eye.Place, eye.Target, -0.2f)) return -70;
                foreach (Actor house in take.Actors)
                    if (house.IsBuilding && house != from.Who && take.StepOf(tick) >= house.Since && tick < house.Falls && house.Places[0].DistanceTo(eye.Place) is var near && near < house.Reach + 38 && eye.Shows(house.Places[0].Lerp(eye.Target, 0.2f))) worth -= 9;
            }
            float far = eye.Place.DistanceTo(place), tall = reach / (far * Mathf.Tan(Mathf.DegToRad(eye.Fov / 2)));
            // It should fill from a sixth to a half of the height.
            worth += clear ? 12 * Math.Clamp(1.2 - Math.Abs(Math.Log2(Math.Max(0.01, tall) / 0.38)) * 0.55, 0, 1) : 0;
            if (!eye.Shows(place)) worth -= 8;
            // All of it, and not a half at the edge.
            else if (from.Kind != ShotKind.Shoulder && Math.Abs(eye.On(place).X) + tall * 9 / 16 > 1.02f) worth -= 5;
            foreach (Actor other in take.Actors)
            {
                if (other.IsBuilding || tick > other.Falls || take.StepOf(tick) < other.Since) continue;
                Vector3 there = other.At(take.StepOf(tick));
                float away = there.DistanceTo(eye.Place);
                if (other.Type.IsGiant && other != from.Who)
                {
                    // Between its legs one sees nothing, and behind it neither.
                    Vector2 stands = new(there.X, there.Z), here = new(eye.Place.X, eye.Place.Z), way = new Vector2(place.X, place.Z) - here;
                    if (stands.DistanceTo(here) < 26) return -90;
                    float along = way.LengthSquared() < 1 ? 0 : Math.Clamp((stands - here).Dot(way) / way.LengthSquared(), 0, 1);
                    if (along < 0.85f && (here + way * along).DistanceTo(stands) < 14) blocked++;
                }
                if (away > 150) continue;
                if (away < other.Reach + 1.6f && from.Rides == null) return -90; // it would drive through us
                if (away < 22 && other.Type.Mover == Mover.Foot && eye.Shows(there)) worth -= 5;
                if (other != from.Who && eye.Shows(there)) worth += 1.6 / (1 + away / 40);
            }
        }
        if (blocked > Looks / 4) return -50 - blocked;
        worth -= blocked * 6;
        // What goes on in the picture: shots, and what falls.
        double begins = shot.Tick, ends = shot.TickAt(Math.Min(shot.Seconds, 14));
        int fire = 0;
        double falls = 0;
        // In a great battle a part of the shots is enough to know how much is going on.
        (int first, int count) = (FirstShot(begins), FirstShot(ends));
        int step = Math.Max(1, (count - first) / 80);
        for (int n = first; n < count && fire * step < 60; n += step) if (take.Fire[n] is var (tick, a, b) && shot.At((tick - begins) / Math.Max(1, ends - begins) * shot.Seconds) is var eye && (eye.Shows(a) || eye.Shows(b)) && a.DistanceTo(eye.Place) < 200) fire++;
        foreach ((int tick, Vector3 a, int cost) in take.Falls) if (tick >= begins && tick <= ends && shot.At((tick - begins) / Math.Max(1, ends - begins) * shot.Seconds) is var eye && eye.Shows(a) && a.DistanceTo(eye.Place) < 220) falls += Math.Sqrt(cost);
        worth += Math.Sqrt(Math.Min(60, fire * step)) * 5 + Math.Min(60, falls * 0.6);
        // Light from the side or a little from behind the subject gives it a shape. Straight from behind us it is flat.
        Vector3 look = ((middle.Target - middle.Place) with { Y = 0 }).Normalized();
        if (sun is { } light) worth += 14 * (0.5 - 0.5 * look.Dot((light with { Y = 0 }).Normalized()) is var flat && flat < 0.35 ? 0.75 : 1.15 - flat);
        // A wide picture without a horizon is a map.
        if (from.Kind is ShotKind.Fly or ShotKind.Crane && middle.On(middle.Place + look * 5000).Y is > 0.25f and < 0.9f) worth += 16;
        // Not out over the edge of the world, and rather over water than over bare ground when it is far away.
        Vector3 horizon = middle.Place + look * 420;
        if (horizon.X < -120 || horizon.Z < -120 || horizon.X > size.X + 120 || horizon.Z > size.Y + 120) worth -= 14;
        if (from.Kind == ShotKind.Long && set.TopAt(middle.Place.X + look.X * 60, middle.Place.Z + look.Z * 60) <= set.Level + 0.05f) worth += 14;
        // Two shots in a row are never the same picture.
        if (_last == from.Kind) worth *= 0.6;
        if (from.Who != null && _seen.Contains(from.Who)) worth *= 0.55;
        if (from.Who is { IsBuilding: true } && shot.About(shot.Tick).Place is var spot && Shots.Exists(s => s.About(s.Tick).Place.DistanceTo(spot) < 8)) worth *= 0.5;
        if (_last != null && _lastActor == from.Who && look.Dot((_lastWay with { Y = 0 }).Normalized()) > 0.82f) worth *= 0.6;
        return Math.Max(0, worth) * from.Wish;
    }
}
