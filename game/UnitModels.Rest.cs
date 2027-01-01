using Godot;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

/// <summary>What a squad with nothing to do knows of the world around it. The battle says it, for squads near the camera only.</summary>
public enum Mood : byte { None, Danger, Aircraft, Friend }

/// <summary>Small things that a man does or leaves behind: a step, one that pushes him ahead or around a corner, the last one, a breath, smoke of a cigarette, its glow.</summary>
public enum Trace : byte { Step, Push, Skid, Breath, Smoke, Ember }

/// <summary>
/// Soldiers when nobody tells them anything: they stand easy, smoke, sit down after a while, watch on one knee when an enemy is near, look up at
/// aircraft, wave at a tank of their own, duck when something bursts beside them, and help each other up. And what they carry away from
/// where they were: water up to the knees, mud, sand and snow. For the eye only; the movements are made by tools/soldiers/rest.py. docs/soldiers.md
/// </summary>
public partial class UnitModels
{
    private const float Uneasy = 3.2f, Startled = 1.5f; // s after a hit in which nobody stands upright, and in which they duck
    private readonly (Mood Mood, Vector3 About, double Until)[] _moods = new (Mood, Vector3, double)[Snapshot.Capacity];
    private readonly double[] _shaken = [.. Enumerable.Repeat(-99.0, Snapshot.Capacity)];
    /// <summary>In each squad: who fell, who helps him, and when it began. Helper -1: nobody.</summary>
    private readonly (int Fell, int Helps, double When)[] _aid = [.. Enumerable.Repeat((-1, -1, -99.0), Snapshot.Capacity)];
    private const float LiesFor = 1.9f, Bends = 1.0f; // s until he sits up, and how far before him his friend stands, in m of the model

    /// <summary>Tells of steps and breaths, when somebody listens: where, which way he looks, what, and how large he is.</summary>
    public Action<Vector3, float, Trace, float>? Traces { get; set; }
    /// <summary>How deep the water is at a place, below 0 on dry land, and what lies on the ground there: 0 nothing that sticks, 1 mud, 2 sand, 3 snow, 4 grass and 5 stone, which do not stick.</summary>
    public Func<Vector3, (float Deep, int Dirt)>? Underfoot { get; set; }
    /// <summary>From nearer than this the small things are done, in m.</summary>
    private const float SeesSmall = 130;

    /// <summary>What a squad notices. It holds for some seconds.</summary>
    public void Notice(int unit, Mood mood, Vector3 about, float lasts) => _moods[unit] = (mood, about, _clock + lasts);
    /// <summary>Whether it already notices something.</summary>
    public bool Notices(int unit) => _moods[unit].Until > _clock;

    /// <summary>Something burst here: whoever stands beside it ducks, and who is very near is thrown off his feet and gets up again.</summary>
    private void Startle(Vector3 place, float size)
    {
        float reach = 5 + 7 * size;
        for (int unit = 0; unit < Parade; unit++)
        {
            Vector3 at = _pose[unit].Origin;
            if (_figures[unit] == 0 || Math.Abs(at.X - place.X) > reach || Math.Abs(at.Z - place.Z) > reach) continue;
            _shaken[unit] = _clock;
            if (size < 0.5f || (at - _eye).Length() > SeesSmall || _aid[unit].When > _clock - 5) continue;
            // The nearest of them falls, and the next one helps him. One of them is enough.
            (int fell, float nearest, int all) = (-1, 2.5f + 3 * size, Math.Min(_figures[unit], MostFigures));
            for (int n = 0; n < all; n++)
            {
                Man one = _men[unit * MostFigures + n];
                if (one.There && one.Gets && one.Speed < 0.3f && one.Does is "idle" or "look" or "fiddle" or "easy" or "smoke" or "peer" or "check" or "stamp" or "watch" or "duck" or "wave" or "gaze" && new Vector2(one.At.X - place.X, one.At.Z - place.Z).Length() is var far && far < nearest) (fell, nearest) = (n, far);
            }
            if (fell < 0 || Random.Shared.NextSingle() < 0.3f && !AlwaysFalls) continue;
            ref Man man = ref _men[unit * MostFigures + fell];
            // On his back, away from it, and to the side where nobody stands.
            float towards = Mathf.Atan2(place.X - man.At.X, place.Z - man.At.Z), room = -1;
            foreach (float aside in (ReadOnlySpan<float>)[0, 0.8f, -0.8f, 1.5f, -1.5f])
            {
                Vector3 lies = man.At - new Vector3(Mathf.Sin(towards + aside), 0, Mathf.Cos(towards + aside)) * 1.6f;
                float free = 9;
                for (int n = 0; n < all; n++) if (n != fell && _men[unit * MostFigures + n] is { There: true } one) free = Math.Min(free, new Vector2(one.At.X - lies.X, one.At.Z - lies.Z).Length());
                if (Math.Min(free, 2) > room + 0.2f) (room, man.Faces) = (Math.Min(free, 2), towards + aside);
            }
            (man.Before, man.Changed, man.Does, man.Part) = (man.Row, 0, "knocked", 0);
            _aid[unit] = (fell, all > 1 ? (fell + 1) % all : -1, _clock);
        }
    }
    /// <summary>The front of a great blast passes one unit: soldiers duck, and what stands on wheels rocks away from it.</summary>
    /// <param name="hard">0 to 1.</param>
    public void Passes(int unit, Vector3 from, float hard)
    {
        if (hard < 0.02f) return;
        if (_figures[unit] > 0) { _shaken[unit] = _clock; return; }
        Vector3 way = (_heft[unit].Place - from) with { Y = 0 };
        if (_clock - _heft[unit].Seen < Lately && _heft[unit].Model >= 0 && way.LengthSquared() > 0.2f) Push(unit, _heft[unit].Model, way, Math.Min(0.075f, 0.16f * hard) * Math.Clamp(9 / Models[_heft[unit].Model].Long, 0.4f, 1.3f));
    }

    /// <summary>For pictures: no luck in it.</summary>
    internal static bool AlwaysFalls;

    /// <summary>He helps a friend now: where he has to stand for that. Null when he does not.</summary>
    private Vector3? Aids(int unit, int n, float scale)
    {
        (int fell, int helps, double when) = _aid[unit];
        if (helps != n || _clock - when > 6) return null;
        Man friend = _men[unit * MostFigures + fell];
        if (!friend.There || friend.Does != "knocked") return null;
        return friend.At + new Vector3(Mathf.Sin(friend.Faces), 0, Mathf.Cos(friend.Faces)) * Bends * scale;
    }

    private static bool PlaysOnce(string does) => does is "sit_down" or "get_up" or "knocked" or "help";

    /// <summary>What a man does who neither goes nor fights.</summary>
    private string Rests(ref Man man, int unit, int n, SoldierMoves all)
    {
        string does = man.Does ?? (!all.Knows("easy") || Own(unit, n, 6) < 0.3f ? "idle" : Own(unit, n, 6) < 0.7f ? "easy" : "look");
        // Who waits with the long rifle lies down behind it: so one knows him from high above. Not in water.
        if (all.Waits && _clock - man.Since > 1.1 && (Underfoot?.Invoke(man.At).Deep ?? 0) < 0.05f) return "lie";
        if (!all.Knows("easy")) return does is "look" or "fiddle" or "idle" ? does : "idle";
        if (PlaysOnce(does) && man.Part < 1) return does;
        if (does == "sit_down") return "sit";
        (int fell, int helps, double when) = _aid[unit];
        if (helps == n && _clock - when is > LiesFor and < LiesFor + 0.6 && _men[unit * MostFigures + fell].Does == "knocked") return "help";
        float own = Own(unit, n, 6);
        if (_clock - _shaken[unit] < Startled + own) return all.Has("duck", "look");
        if (_clock - _shaken[unit] < Uneasy + 5 * own) return all.Has("watch", "look");
        (Mood mood, _, double until) = _moods[unit];
        if (until > _clock)
        {
            string wants = mood switch
            {
                Mood.Danger => own < 0.75f ? all.Has("watch", "look") : "look",
                Mood.Aircraft when own < 0.8f => "gaze",
                Mood.Friend when all.Knows("wave") && own < 0.55f => "wave",
                _ => "",
            };
            if (wants != "") return does == "sit" ? "get_up" : wants;
        }
        // Soon each man of a squad finds something of his own to do.
        double rests = _clock - man.Since, begins = 1.2 + 1.1 * ((n * 3 + unit) % 4) + own;
        if (rests > begins && man.Began < man.Since && does is "idle" or "look" or "fiddle" or "easy")
        {
            man.Began = _clock;
            if (Task(unit, n, all) is { } task) return task;
        }
        return does is "idle" or "look" or "fiddle" or "easy" or "smoke" or "sit" or "peer" or "check" or "stamp" ? does : "idle";
    }

    /// <summary>What is his own among his squad, so that never two begin with the same: one sits, one looks out, one sees to his weapon, one smokes. In the cold some stamp their feet instead.</summary>
    private string? Task(int unit, int n, SoldierMoves all)
    {
        if (Cold && all.Knows("stamp") && (n + unit) % 2 == 0) return "stamp";
        for (int k = 0; k < 4; k++)
            if (((n + unit * 7 + k) % 4) switch { 0 => "peer", 1 => "check", 2 => "sit_down", _ => "smoke" } is var task && all.Knows(task)) return task;
        return null;
    }
    /// <summary>What a man does now, by its name in tools/soldiers.</summary>
    public string? DoesNow(int unit, int n = 0) => _men[unit * MostFigures + n] is { There: true } man ? man.Does : null;
    /// <summary>Whether they freeze: on a coast with snow, or while snow falls.</summary>
    public bool Cold { get; set; }

    /// <summary>One round is over: what comes next, by chance. Only half of them ever sit, so that a squad never looks lost.</summary>
    private string Next(in Man man, int unit, int n, SoldierMoves all)
    {
        float chance = Random.Shared.NextSingle();
        double rests = _clock - man.Since;
        if (!all.Knows("easy")) return chance < 0.30f ? all.Has("look") : chance < 0.45f ? all.Has("fiddle") : "idle";
        if (man.Does == "sit") return chance < 0.25f ? "get_up" : "sit";
        if (Cold && all.Knows("stamp") && chance < 0.5f) return "stamp";
        chance = Random.Shared.NextSingle();
        if (rests > 10 && all.Knows("sit") && Own(unit, n, 7) < 0.5f && chance < 0.22f) return "sit_down";
        if (all.Knows("smoke") && Own(unit, n, 8) < 0.45f && chance < 0.45f) return "smoke";
        return chance switch { < 0.55f => all.Has("peer", "easy"), < 0.66f => all.Has("check", "easy"), < 0.80f => "easy", < 0.88f => "look", < 0.94f => "fiddle", _ => "idle" };
    }

    /// <summary>Where he looks when he neither goes nor fights, or null as he likes.</summary>
    private float? Heeds(in Man man, int unit, int n)
    {
        if (man.Does == "knocked") return man.Faces;
        if (_aid[unit] is var aid && aid.Helps == n && _clock - aid.When < 5 && _men[unit * MostFigures + aid.Fell] is { There: true, Does: "knocked" } friend) return Mathf.Atan2(friend.At.X - man.At.X, friend.At.Z - man.At.Z);
        if (_moods[unit] is not { Mood: not Mood.None } mood || mood.Until < _clock) return null;
        float to = Mathf.Atan2(mood.About.X - man.At.X, mood.About.Z - man.At.Z);
        return mood.Mood == Mood.Danger ? to + (Own(unit, n, 5) - 0.5f) * 1.5f : to; // they share the land between them
    }

    /// <summary>Steps, breath and smoke in the moment when they happen, and what he is dirty of.</summary>
    /// <param name="was">How far he was in his movement before.</param>
    private void Lives(ref Man man, int unit, int n, SoldierMoves all, float scale, float was, bool goes)
    {
        if (_delta <= 0 || Underfoot == null) return;
        // Water runs off slowly, and mud dries and falls off.
        man.Wet = Math.Max(0, man.Wet - _delta / 45);
        man.Dirty = Math.Max(0, man.Dirty - _delta / (man.Dirt == 3 ? 25 : 80));
        if ((man.At - _eye).LengthSquared() > SeesSmall * SeesSmall) return;
        bool left = was < 0.05f && man.Part >= 0.05f || was > man.Part && man.Part >= 0.05f && was < 1, right = was < 0.55f && man.Part >= 0.55f;
        if (goes && (left || right) && Gait(man.Does))
        {
            Vector3 foot = man.At + new Vector3(Mathf.Cos(man.Faces), 0, -Mathf.Sin(man.Faces)) * (left ? 0.09f : -0.09f) * scale + new Vector3(Mathf.Sin(man.Faces), 0, Mathf.Cos(man.Faces)) * 0.2f * scale;
            (float deep, int dirt) = Underfoot(foot);
            if (deep > 0.04f)
            {
                man.Wet = Math.Max(man.Wet, Math.Min(1, (deep / scale + 0.12f) / 1.4f));
                man.Dirty *= 0.8f;
            }
            else if (dirt is > 0 and < 4)
            {
                if (dirt != man.Dirt) (man.Dirt, man.Dirty) = ((byte)dirt, man.Dirty * 0.3f);
                man.Dirty = Math.Min(1, man.Dirty + (dirt == 1 ? 0.14f : 0.09f));
            }
            bool around = Math.Abs(man.Turns) > 1.3f;
            // Around a corner his outer boot pushes him in: what it throws up flies out.
            Traces?.Invoke(foot, man.Faces + (around ? 0.9f * Math.Sign(man.Turns) : 0), man.Does == "off" || around ? Trace.Push : Trace.Step, Runs(man.Does) || man.Does is "dash" or "dash_b" or "off" ? 1.3f : 0.8f);
        }
        float now = man.Part;
        bool Stamps(float at) => now >= at && (was < at || was > now);
        if (man.Does == "halt" && (Stamps(0.04f) || Stamps(0.74f)))
        {
            (float side, float before) = Stamps(0.04f) ? (0.12f, 0.45f) : (-0.13f, 0);
            Traces?.Invoke(man.At + Turned(new Vector3(side, 0, before) * scale, man.Faces), man.Faces, side > 0 ? Trace.Skid : Trace.Step, 0.8f);
        }
        if (Traces == null) return;
        // He breathes out every 3.4 s, quicker after a run.
        float breath = (float)((_clock + 3.4 * Own(unit, n, 3)) % 3.4);
        if (breath < _delta) Traces(Mouth(man, all, scale), man.Faces, Trace.Breath, 1);
        if (man.Does != "smoke" || man.Changed < 1) return;
        if (man.Part is > 0.51f and < 0.68f && Random.Shared.NextSingle() < _delta * 7) Traces(Mouth(man, all, scale), man.Faces, Trace.Smoke, 1);
        if (Random.Shared.NextSingle() < _delta * 20)
        {
            Transform3D hand = all.Bone(6, man.Row); // the left one
            Traces(man.At + new Basis(Vector3.Up, man.Faces) * (hand * new Vector3(0.52f, 0.93f, 0.04f)) * scale, man.Faces, Trace.Ember, man.Part is > 0.18f and < 0.34f ? 1 : 0.4f);
        }
    }

    private static Vector3 Mouth(in Man man, SoldierMoves all, float scale) => man.At + new Basis(Vector3.Up, man.Faces) * (all.Bone(3, man.Row) * new Vector3(0, 1.60f, 0.16f)) * scale;

    /// <summary>His build, 3 % taller or smaller and 6 % broader or thinner. How dirty and wet he is stands in it too, too small to see: how much deeper than broad he is,
    /// in 1/10,000, is a number that soldier.gdshader takes apart. So nothing more goes to the graphics card.</summary>
    private static Basis Build(in Man man, int unit, int n, float scale, bool rides)
    {
        float tall = scale * (0.965f + 0.07f * Own(unit, n, 2)), broad = rides ? tall : tall * (0.95f + 0.13f * Own(unit, n, 10));
        int code = (int)(man.Wet * 7 + 0.5f) + 8 * (man.Dirty > 0.03f ? man.Dirt : 0) + 32 * (int)(man.Dirty * 7 + 0.5f);
        return Basis.FromScale(new Vector3(broad, tall, broad * (1 + code * 1e-4f)));
    }
}
