using Godot;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

/// <summary>What a squad does besides walking and shooting. The battle says it before it draws the squad.</summary>
public enum Deed : byte { None, Works, Swims, Flies, LiesLow, Cheers, Special, Salutes }

/// <summary>
/// The soldiers. In the rules a squad is one unit; here each man of it walks by himself: he follows his place in the squad at his own
/// pace, turns to where he goes, looks around when nothing happens, kneels or stands to shoot, and falls in his own way. All this is
/// only a number of a row in a picture for each man (SoldierMoves), so a man costs the graphics card one shape and the processor nothing
/// for his bones. None of it can change a match.
/// </summary>
public partial class UnitModels
{
    /// <summary>One man. Rows are those of SoldierMoves.</summary>
    private struct Man
    {
        public Vector3 At;
        public float Faces, Part, Before, Changed, Speed, Turning; // Part: how far he is in his movement; Before: the row he comes from
        public string? Does;
        public double Fired, Since, Began; // Began: when he found something of his own to do
        //                                // Since: when he began to aim, or to do nothing
        public bool There;
        public float Row, Wet, Dirty, Slow; // Row: of the last picture. Wet and dirty from 0 to 1. Slow: how long he needs into what he does now, in s
        public Vector3 Was; // of who rides: where his place in the squad was
        public float Glance; // how far his head is turned while he rests
        public Vector2 Follows; // the way of his squad, a moment late
        public float Steers, Tilts, Nods; // and how fast he turns, in radians in a second, how far he lies in the curve, and how far his nose is down. The last two in a leap too
        public Vector2 Tips, Sways; // how far he leans to his left (X) and ahead (Y), and how fast that changes: UnitModels.Strides.cs
        public double SetOff;       // when he began to go, 0 while he stands
        public float Comes, Turns;  // how far he still had to go when his last step began, in m; how fast he turns while he goes, in rad/s
        public byte Dirt;
        public bool Gets; // he knows how to get up again
    }

    /// <summary>What one knows a man by from the usual height: how much larger his head, what he holds and what stands on his back are drawn there. 1 in the last: what turns belongs to
    /// what he holds. All others have what stands in soldier.gdshader.</summary>
    private static readonly Dictionary<string, Vector4> Signs = new()
    {
        ["hacker"] = new(0.3f, 0.6f, 1.2f, 0), ["cracker"] = new(0.3f, 0.6f, 0.9f, 0), ["volt-trooper"] = new(0.3f, 0.4f, 0.6f, 0), ["stoker"] = new(0.3f, 0.6f, 0.75f, 2), ["frost-walker"] = new(0.3f, 0.5f, 0.35f, 3), ["sappers"] = new(0.4f, 0.5f, 0.5f, 2), ["mole"] = new(0.3f, 0.6f, 0.4f, 1),
        ["grenadiers"] = new(0.3f, 1.0f, 0.6f, 0), ["illusionist"] = new(0.6f, 0.45f, 0, 0), ["understudy"] = new(1.0f, 0.4f, 0, 0), ["mesmer"] = new(0.3f, -0.4f, 0, 1), ["sand-conjurer"] = new(0.3f, 0.5f, 0, 1), ["longshot"] = new(0.3f, 0.7f, 0, 0), ["blade-dancer"] = new(0.6f, 0.8f, 0, 0),
    };

    private readonly Man[] _men = new Man[Snapshot.Capacity * MostFigures];
    private readonly (Deed Deed, float Rise, Vector3? Work)[] _deeds = new (Deed, float, Vector3?)[Snapshot.Capacity];
    private readonly List<(Vector3 Place, float Size, double When)> _blasts = [];
    private readonly List<Dead> _dead = [];
    private const float LiesAmongMany = 5.5f;
    private float _lies = Lies;
    private double _liesAt;
    private const int MostDead = 220;
    private const float Lies = 11, Mixes = 0.17f; // how long he lies there, and how long he needs from one movement to the next, in s

    private readonly record struct Dead(int Model, Color Colour, Transform3D Place, string How, double Born, int Man, int Who, bool Burnt, bool Water, Vector3 Way = default, float Turns = 0);
    /// <summary>What hit a squad last: when, where it was going, how hard from 0 to 1, and whether it burns.</summary>
    private readonly (double When, Vector3 Way, float Hard, bool Burns, bool Zaps)[] _struckBy = new (double, Vector3, float, bool, bool)[Snapshot.Capacity];
    private const float Falls = 12; // m/s2: a little more than on earth, so that it is quick
    /// <summary>A man is lost: where, how he flies, whether he burns, and whether lightning did it.</summary>
    public Action<Vector3, Vector3, bool, bool>? ManLost { get; set; }

    /// <summary>A shot has hit a squad. Whoever falls now falls to it.</summary>
    public void Struck(int unit, Vector3 way, float hard, bool burns, bool zaps) => _struckBy[unit] = (_clock, way, hard, burns || zaps, zaps);


    /// <summary>What a squad does now, how steeply it aims, and where the thing is that it works on. It holds until it is said again.</summary>
    public void Say(int unit, Deed deed, float rise = 0, Vector3? work = null) => _deeds[unit] = (deed, rise, work);

    /// <summary>Something went up here: whoever falls beside it in the same moment is thrown away from it.</summary>
    public void Feel(Vector3 place, float size)
    {
        if (_blasts.Count > 60) _blasts.RemoveAt(0);
        _blasts.Add((place, size, _clock));
        Startle(place, size);
        Shake(place, size); // and what stands on wheels rocks: UnitModels.Weight.cs
    }

    /// <summary>A squad comes out of a vehicle in this moment: they jump down, or slide down on ropes when it is in the air.</summary>
    public void GetOut(int unit, bool onRopes = false)
    {
        for (int n = 0; n < MostFigures; n++) _men[unit * MostFigures + n].There = false;
        (_comesOut[unit], _onRopes[unit]) = (_clock, onRopes);
    }

    private readonly double[] _comesOut = [.. Enumerable.Repeat(-10.0, Snapshot.Capacity)];
    private readonly bool[] _onRopes = new bool[Snapshot.Capacity];
    private readonly Vector3[] _top = new Vector3[Snapshot.Capacity]; // where in the helicopter their ropes begin
    private const float Slides = 0.75f, NextOnRope = 0.22f, TouchesDown = 0.36f; // s on the rope, s between two men, and the part of "drop" where his feet meet the ground

    /// <summary>Of a squad that comes down on ropes: how far each man is, from 0 in the helicopter to 1 on the ground. Null when it does not.</summary>
    private float? OnRope(int unit, int n) => _onRopes[unit] && (_clock - _comesOut[unit] - n * NextOnRope) / Slides is var part && part < 1 ? Math.Max(0, (float)part) : null;

    /// <summary>The helicopter of a squad on ropes is here now. Before the squad is drawn.</summary>
    public void Hang(int unit, Vector3 top) => _top[unit] = top;

    /// <summary>Where the rope to a place on the ground begins: they all come out of the doors.</summary>
    private Vector3 RopeTo(int unit, Vector3 end) => _top[unit] + (end with { Y = 0 } - _top[unit] with { Y = 0 }).LimitLength(1.1f);

    /// <summary>Whether a squad comes down on ropes. Asked for each soldier, so before the list is made.</summary>
    public bool IsOnRopes(int unit) => _onRopes[unit];

    /// <summary>The ropes of a squad that comes down now: from where and to where.</summary>
    public IEnumerable<(Vector3 Top, Vector3 End)> RopesOf(int unit, UnitType type)
    {
        if (!_onRopes[unit]) yield break;
        if (_clock - _comesOut[unit] > (type.Figures - 1) * NextOnRope + Slides + 0.25f) { _onRopes[unit] = false; yield break; }
        if (!Find(type, out int m) || Models[m].Rides) yield break;
        for (int n = 0; n < Math.Min(_figures[unit], MostFigures); n++)
        {
            Man man = _men[unit * MostFigures + n];
            if (!man.There || _clock - _comesOut[unit] - n * NextOnRope is < 0 or > Slides + 0.25f) continue;
            Vector3 post = Post(unit, n, type.Figures, Models[m].Apart, _pose[unit].Origin, 0), hands = new Vector3(Mathf.Sin(man.Faces), 0, Mathf.Cos(man.Faces)) * 0.27f * Models[m].Scale;
            yield return (RopeTo(unit, post) + hands, post + hands);
        }
    }

    /// <summary>A number of his own from 0 to 1, the same all the time.</summary>
    private static float Own(int unit, int man, int which)
    {
        uint mix = (uint)(unit * 73856093 ^ man * 19349663 ^ which * 83492791);
        mix = (mix ^ mix >> 13) * 1274126177;
        return ((mix ^ mix >> 16) & 0xffff) / 65535f;
    }

    /// <summary>Where a man of a squad belongs: a loose group that keeps its shape while the squad turns, so nobody runs around his friends.</summary>
    private static Vector3 Post(int unit, int n, int of, float apart, Vector3 place, float heading)
    {
        if (of < 2 || unit >= Parade) return place;
        float angle = (Alone(unit) ? heading : unit * 2.4f) + n * Mathf.Tau / of + 0.5f * Mathf.Sin(unit * 1.3f + n * 2.9f), far = (1.35f + 0.3f * Mathf.Sin(unit * 3.1f + n * 1.7f) + (of > 4 ? 0.5f : of > 2 ? 0.2f : 0)) * apart;
        return new Vector3(place.X + Mathf.Sin(angle) * far, place.Y, place.Z + Mathf.Cos(angle) * far);
    }

    /// <summary>Whether a wall of a house stands at a place.</summary>
    public Func<float, float, bool>? Walled { get; set; }
    /// <summary>Whether one stands within 7 m: most of a land has none, and then nobody has to look around.</summary>
    public Func<float, float, bool>? NearWalls { get; set; }

    /// <summary>Where the middle of a squad is drawn: a step away from the walls beside it.</summary>
    private Vector3 OffWalls(Vector3 place)
    {
        if (Walled == null || NearWalls?.Invoke(place.X, place.Z) == false || Walled(place.X, place.Z)) return place; // a squad on a roof is all right
        Vector3 away = Vector3.Zero;
        for (int n = 0; n < 8; n++)
            if (Turned(Vector3.Back, n * Mathf.Tau / 8) is var way && Walled(place.X + way.X * 2.2f, place.Z + way.Z * 2.2f)) away -= way;
        return away.LengthSquared() < 0.1f ? place : place + away.Normalized() * 1.6f;
    }

    /// <summary>Nobody stands in a wall: he goes around his squad to the nearest side that is free, or stands in the middle.</summary>
    private Vector3 Free(Vector3 middle, Vector3 post)
    {
        Vector3 off = post - middle;
        if (Walled == null || off.LengthSquared() < 0.01f || off.LengthSquared() < 25 && NearWalls?.Invoke(middle.X, middle.Z) == false || Walled(middle.X, middle.Z)) return post;
        Vector3 wide = off.Normalized() * 1.1f; // his shoulders too
        foreach (float turn in (ReadOnlySpan<float>)[0, 0.7f, -0.7f, 1.4f, -1.4f, 2.1f, -2.1f, 3.1f])
            if (Turned(off + wide, turn) is var far && !Walled(middle.X + far.X, middle.Z + far.Z)) return middle + Turned(off, turn);
        return middle;
    }

    private static Vector3 Turned(Vector3 way, float angle)
    {
        (float sin, float cos) = Mathf.SinCos(angle);
        return new Vector3(way.X * cos + way.Z * sin, way.Y, way.Z * cos - way.X * sin);
    }

    /// <summary>From this slot on there are men who are in no match: each stands where he is put. See Battle.Overture.cs and Battle.Finale.cs.</summary>
    public const int Parade = Snapshot.Capacity - 60;

    // The first slots are those of portraits and of a stage: there a squad stands as it is turned.
    private static bool Alone(int unit) => unit == 0;

    /// <summary>Where a squad stood in the last picture, and for whom of it the place is known.</summary>
    private struct Stood { public int Type, Known; public Vector3 Place, Middle; public float Heading; }
    private Man _posed; // the one who is drawn now, for a photo
    private readonly Stood[] _stood = new Stood[Snapshot.Capacity];
    private readonly Vector3[] _posts = new Vector3[Snapshot.Capacity * MostFigures];
    private readonly (float X, float Z, float Y, float Squad)[] _feet = new (float, float, float, float)[Snapshot.Capacity * MostFigures]; // where each man was last, the ground there, and how high his squad stood

    private void DrawSquad(int unit, int m, UnitType type, Vector3 place, float heading, float? aim, bool moves, float burnt, int figures, Color colour, Func<float, float, float>? ground)
    {
        Model model = Models[m];
        SoldierMoves all = SoldierMoves.Of(model.Style);
        (Deed deed, float rise, _) = _deeds[unit];
        bool other = _squad[unit] != type.Index || _pose[unit].Origin.DistanceTo(place) > 25; // somebody else has this slot now
        if (other) (_squad[unit], _figures[unit]) = (type.Index, figures);
        if (_figures[unit] < figures) { for (int n = _figures[unit]; n < figures; n++) _men[unit * MostFigures + n].There = false; _figures[unit] = figures; }
        for (; _figures[unit] > figures; _figures[unit]--) Die(unit, _figures[unit] - 1, m, type, place, heading, colour, ground, deed);
        _pose[unit] = new Transform3D(new Basis(Vector3.Up, heading), place);
        // Most squads of an army stand. Then everybody belongs where he belonged in the last picture; now and then it is asked again, for a house may have fallen.
        ref Stood stood = ref _stood[unit];
        bool stands = stood.Type == type.Index && stood.Place == place && stood.Heading == heading && (unit + _picture) % 16 != 0;
        Vector3 middle = stands ? stood.Middle : type.Figures > 1 ? OffWalls(place) : place;
        if (!stands) stood = new Stood { Type = type.Index, Place = place, Heading = heading, Middle = middle };
        bool seen = _edges.See(place, model.Long + 6);
        // From high above men are drawn larger (soldier.gdshader), so they stand farther apart, or they would run into each other.
        float wider = type.Figures > 1 ? 0.42f * Mathf.SmoothStep(110, 190, (place - _eye).Length()) : 0;
        Leaves(unit, moves);
        float sign = seen ? SignAt(m, place) : 0;
        bool near = seen && (place - _eye).LengthSquared() < (SeesSmall + 8) * (SeesSmall + 8);
        for (int n = 0; n < Math.Min(figures, MostFigures); n++)
        {
            ref Man man = ref _men[unit * MostFigures + n];
            int own = unit * MostFigures + n;
            if ((stood.Known & 1 << n) == 0) (_posts[own], stood.Known) = (Free(middle, Post(unit, n, type.Figures, model.Apart, middle, heading)), stood.Known | 1 << n);
            Vector3 post = _posts[own];
            if (other || !man.There || man.At.DistanceTo(post) > (model.Rides ? 18 : 9))
            {
                bool first = other || !man.There;
                man = new Man { Wet = man.There ? man.Wet : 0, Dirty = man.There ? man.Dirty : 0, Dirt = man.Dirt, At = post, Faces = heading + (type.Figures > 1 ? 0.5f * (Own(unit, n, 1) - 0.5f) : 0), Does = first && !_onRopes[unit] && _clock - _comesOut[unit] < 0.4 ? all.Has("drop") : null, Part = 0, Changed = 1, Fired = -10, Since = _clock, There = true };
            }
            float was = man.Part, went = man.Speed;
            string? did = man.Does;
            Step(ref man, unit, n, model, all, type, !moves && Aids(unit, n, model.Scale) is { } beside ? beside : post, heading, aim, moves, deed, rise);
            (man.Row, man.Gets) = (RowOf(man, all), all.Knows("knocked"));
            if (seen) Lives(ref man, unit, n, all, model.Scale, did == man.Does ? was : man.Part, man.Speed > 0.35f && deed is Deed.None or Deed.LiesLow);
            if (!seen) continue;
            Vector3 at = man.At;
            // Who stands still stands on the same ground, and it is asked again with the place of the squad. Not in the water, which rises.
            ref (float X, float Z, float Y, float Squad) foot = ref _feet[own];
            if (ground == null) at.Y = place.Y;
            else if (stands && foot.X == at.X && foot.Z == at.Z && foot.Squad == place.Y && foot.Y > place.Y - 1) at.Y = foot.Y;
            else foot = (at.X, at.Z, at.Y = ground(at.X, at.Z), place.Y);
            if (OnRope(unit, n) is { } down)
            {
                if (down <= 0) continue; // he is still inside
                Vector3 end = post with { Y = at.Y };
                at = end.Lerp(RopeTo(unit, end), (1 - down) * (1 - 0.35f * down)); // he brakes a little before the ground
            }
            man.At.Y = at.Y;
            at += new Vector3(at.X - middle.X, 0, at.Z - middle.Z) * wider; // for the eye only: he stays where he is
            if (Poses.Count > 0) _posed = Posed(unit, n, all, man);
            ref readonly Man shown = ref (Poses.Count > 0 ? ref _posed : ref man);
            float twist = TwistOf(shown, unit, aim, moves);
            if (near && !model.Rides)
            {
                bool rests = man.Does is "idle" or "easy" or "look" or "fiddle" or "sit" or "stamp" or "lie";
                man.Glance = Mathf.Lerp(man.Glance, rests ? Glance(unit, n, man.Does == "lie" ? 0.55f : 0.75f) : 0, 1 - Mathf.Exp(-4 * _delta));
                if (twist == 0 && Poses.Count == 0 && Math.Abs(man.Glance) > 0.01f) twist = (1.6f + 0.4f * Math.Abs(man.Glance)) * Math.Sign(man.Glance);
            }
            var body = new Basis(Vector3.Up, shown.Faces);
            if (model.Rides) body *= new Basis(Vector3.Back, -man.Tilts) * new Basis(Vector3.Right, man.Nods);
            else if (deed == Deed.Flies || man.Nods != 0) body *= Leaps(ref man, n, deed == Deed.Flies ? rise : null);
            else if (near && Tips(ref man, unit, n, went, ground, at) is var tips && tips != Vector2.Zero) body *= new Basis(Vector3.Right, new Vector3(tips.X, 1, tips.Y), Vector3.Back); // his soles stay flat on the ground
            var custom = new Color(twist + 4 * (int)(Own(unit, n, 3) * 15.9f) + (man.Fired > 0 && _clock - man.Fired is >= 0 and < Loads ? 64 : 0), Poses.Count == 0 ? man.Row : RowOf(shown, all), shown.Before, 4 * (n % 4 + 1) + (burnt > 0.5f ? 2 : 0) + Math.Min(shown.Changed, 0.995f));
            if (sign > 0.01f) Mark(m, sign, at, shown.Faces, colour, Own(unit, n, 3), HeadOf(man.Does));
            Put(m, new Transform3D(body * Build(man, unit, n, model.Scale, model.Rides), at), colour, custom);
        }
    }

    /// <summary>Who rests turns his head now to one side and now to the other, each in his own time. In radians; it begins and ends in the middle.</summary>
    private float Glance(int unit, int n, float wide)
    {
        float t = (float)(_clock % 3600), own = Own(unit, n, 11) * 20;
        return wide * Math.Clamp(1.7f * Mathf.Sin(t * 0.83f + own) * Mathf.Sin(t * 0.31f + own * 1.7f), -1, 1);
    }

    private static float RowOf(in Man man, SoldierMoves all) => all[man.Does ?? "idle"].At(man.Part);

    /// <summary>How far he turns his body from his legs to what he shoots at.</summary>
    private float TwistOf(in Man man, int unit, float? aim, bool moves) =>
        moves && aim is { } target && man.Does == "press" ? Mathf.Clamp(Mathf.AngleDifference(man.Faces, target), -1.25f, 1.25f) : 0;

    /// <summary>One man lives on for a moment: where he goes, where he looks, and what he does.</summary>
    private void Step(ref Man man, int unit, int n, Model model, SoldierMoves all, UnitType type, Vector3 post, float heading, float? aim, bool moves, Deed deed, float rise)
    {
        if (_delta <= 0 && man.Does != null) return;
        float own = Own(unit, n, 4), scale = model.Scale;
        // He follows his place in the squad, some closer and some farther behind, and does not make tiny steps.
        var way = new Vector2(post.X - man.At.X, post.Z - man.At.Z);
        float far = way.Length(), step = 0;
        if (model.Rides) step = Drive(ref man, unit, n, type, post, heading, moves);
        else if (type.Figures < 2) step = deed != Deed.None ? far : Trails(far);
        else if (moves || far > 0.45f || man.Speed > 0.3f && far > 0.08f) step = Math.Min(far, Math.Max(far * (1 - Mathf.Exp(-(2.6f + 1.8f * own) * _delta)), Math.Min(far, 0.9f * scale * _delta)));
        if (moves && !model.Rides && man.Speed < 0.3f && Gathers(unit, n, type.Figures)) step = 0;
        // Who sits or lies in wait gets up first, and quickly: nobody is on his feet from one picture to the next.
        bool rises = !model.Rides && aim == null && (moves || far > 0.45f) && (man.Does == "sit" || all.Waits && man.Does == "lie" || man.Does == "get_up" && man.Part < 0.9f) && all.Knows("get_up") && (man.At - _eye).LengthSquared() < SeesSmall * SeesSmall;
        if (rises) step = 0;
        bool down = man.Does is "knocked" && man.Part < 1 && !moves;
        if (down) step = 0;
        if (model.Rides) far = 0; // he has gone already, and looks where he goes
        // Nobody is at full speed at once, and they do not all set off in the same moment: some look up first.
        if (type.Figures > 1 && _delta > 0 && step > 0 && (man.At - _eye).LengthSquared() < SeesSmall * SeesSmall) step = Math.Min(step, (man.Speed + (man.Speed < 0.2f ? 0.16f + 0.40f * own : 0.55f)) * scale * _delta);
        bool halts = !model.Rides && Halts(ref man, unit, far, scale, all, moves || aim != null || deed is not (Deed.None or Deed.Works));
        if (halts && man.Does == "halt") step = Math.Max(0, far - man.Comes * Mathf.Pow(Math.Max(0, 1 - man.Part / Halted), 2));
        if (far > 1e-4f) (man.At.X, man.At.Z) = (man.At.X + way.X / far * step, man.At.Z + way.Y / far * step);
        float speed = _delta > 0 ? step / _delta / scale : 0; // in m of his own size
        if (!model.Rides) man.Speed = Mathf.Lerp(man.Speed, speed, 1 - Mathf.Exp(-12 * _delta));
        bool goes = man.Speed > 0.35f && deed is not Deed.Flies && !halts;
        if (!goes) man.SetOff = 0;
        else if (man.SetOff <= 0) man.SetOff = _clock;

        // Where he turns: to his way, to his target, or a little aside to keep watch.
        float ahead = goes && far > 1e-3f && step > 1e-4f && type.Figures > 1 ? Mathf.LerpAngle(heading, Mathf.Atan2(way.X, way.Y), moves ? 0.45f : 1) : heading;
        bool backwards = false;
        if (aim is { } target && !model.Rides)
        {
            float off = Mathf.AngleDifference(ahead, target);
            backwards = goes && Math.Abs(off) > 1.9f;
            ahead = goes ? backwards ? ahead + Mathf.Pi : ahead + Math.Sign(off) * Math.Max(0, Math.Abs(off) - 0.9f) : target;
        }
        else if (!goes && _deeds[unit].Work is { } work) ahead = Mathf.Atan2(work.X - man.At.X, work.Z - man.At.Z);
        else if (!goes && deed == Deed.None && Heeds(man, unit, n) is { } there) ahead = there;
        else if (!goes && deed == Deed.None && type.Figures > 1 && _clock - man.Since > 1 + 2 * own) ahead = heading + (Own(unit, n, 5) - 0.5f) * 2.3f;
        if (model.Rides) ahead = man.Faces;
        float turn = Mathf.AngleDifference(man.Faces, ahead), can = (goes ? aim != null ? 9 : 4.8f : aim != null ? 7 : halts ? 0 : 2.6f) * _delta;
        turn = Mathf.Clamp(turn, -can, can);
        man.Faces = Mathf.Wrap(man.Faces + turn, -Mathf.Pi, Mathf.Pi);
        if (_delta > 0 && (man.At - _eye).LengthSquared() < SeesSmall * SeesSmall) man.Turns += ((goes ? turn / _delta : 0) - man.Turns) * (1 - Mathf.Exp(-14 * _delta));
        turn = Mathf.AngleDifference(man.Faces, ahead);
        man.Turning = Math.Abs(turn) > 0.22f ? 1 : Mathf.MoveToward(man.Turning, 0, _delta * 5);

        double fired = _clock - man.Fired;
        if (aim == null && fired > 0.7 || goes) man.Since = Math.Max(man.Since, goes ? _clock : man.Since);
        string wants;
        bool once = false, lands = false, hot = _clock - Math.Max(_shaken[unit], _struckBy[unit].When > 0 ? _struckBy[unit].When : -99) < Uneasy;
        if (OnRope(unit, n) != null) wants = all.Has("rope", "drop");
        else if (man.Does == "rope" || man.Does == "fly" && deed != Deed.Flies && !moves && all.Knows("drop")) (wants, once, lands) = ("drop", true, true); // his knees take it
        else if (man.Does == "drop" && man.Part < 1) (wants, once) = ("drop", true);
        else if (rises && deed is not (Deed.Swims or Deed.Flies)) wants = "get_up";
        else if (deed == Deed.Swims) wants = "swim";
        else if (deed == Deed.Flies) wants = all.Has("fly", "run");
        else if (deed == Deed.Cheers) wants = "cheer";
        else if (deed == Deed.Salutes && !goes && man.Turning < 0.5f) wants = all.Has("salute");
        else if (halts) wants = "halt";
        else if (goes && aim == null && SetsOff(man, unit, n, all)) wants = "off";
        else if (goes) wants = aim != null && !model.Rides && all.Knows("press") ? "press" : hot && all.Knows("dash") && man.Speed > 1.4f ? (n + unit) % 2 == 0 ? all.Has("dash_b", "dash") : "dash" : man.Speed > (Runs(man.Does) ? 1.75f : 2.05f) && all.Knows("run") ? ((n + unit) % 3) switch { 0 => all.Has("run_b", "run"), 1 => all.Has("run_c", "run"), _ => "run" } : "walk";
        else if (deed == Deed.Works && all.Knows("work")) wants = "work";
        else if (deed == Deed.Special && all.Knows("special")) wants = "special";
        else if (aim != null || fired < 0.7)
        {
            bool high = rise > 0.35f, low = (deed == Deed.LiesLow || hot && own > 0.6f && type.Figures > 1) && all.Knows("lie") && !high, kneels = !high && !low && all.Knows("kneel") && (deed == Deed.LiesLow || own < 0.5f || hot) && (hot || _clock - man.Since > 0.5 + own);
            // While he fires, and in the moment before, he stays as he is: or his flash would hang in the air above him who goes down on his knee.
            if (fired < 0.7 && !high) (low, kneels) = (FiresLying(man, deed, all), !FiresLying(man, deed, all) && OnKnee(man, all));
            string aims = low ? "lie" : kneels ? "kneel" : high ? all.Has("aim_up", "aim") : "aim";
            once = fired >= 0 && fired < all["fire"].Seconds;
            wants = once ? low ? "fire_lie" : kneels ? "fire_kneel" : high ? all.Has("fire_up", "fire") : "fire" : aims;
        }
        else if (deed == Deed.LiesLow && all.Knows("lie")) wants = "lie";
        else if (man.Turning > 0.5f && man.Does is not ("sit" or "sit_down" or "get_up" or "knocked" or "help" or "duck")) wants = "walk";
        else wants = Rests(ref man, unit, n, all);

        if (model.Rides) wants = Curves(man, wants);
        if (wants != man.Does || once && fired < _delta * 1.5)
        {
            if (man.Does != null && !(wants.StartsWith("fire", StringComparison.Ordinal) && man.Does!.StartsWith("fire", StringComparison.Ordinal))) (man.Before, man.Changed) = (RowOf(man, all), 0);
            // Two who walk do not walk in step, and from walking to running a foot stays where it is.
            bool gait = Gait(wants);
            man.Part = gait && Gait(man.Does) ? man.Part : once ? (float)Math.Clamp(fired / all[wants].Seconds, 0, 1) : gait ? (own * 7 % 1 < 0.5f ? 0 : 0.5f) + 0.12f * own : own * 7 % 1; // one begins with the left foot, one with the right
            if (wants == "drop") man.Part = lands ? TouchesDown : 0;
            if (PlaysOnce(wants) || halts) man.Part = 0;
            // Down into cover and up from the ground takes longer than from one step to the next.
            man.Slow = once ? 0.07f : rises ? 0.16f : man.Does is "sit" or "knocked" or "duck" || wants is "duck" or "watch" or "lie" or "gaze" or "wave" or "easy" or "smoke" or "peer" or "check" or "stamp" ? 0.34f : Mixes;
            man.Does = wants;
        }
        man.Changed = Math.Min(1, man.Changed + _delta / Math.Max(once ? 0.07f : 0.05f, once ? 0 : man.Slow));
        SoldierMoves.Move move = all[man.Does];
        if (move.Stride > 0) man.Part += goes ? step / scale / move.Stride * (backwards ? -1 : 1) : _delta * 0.85f; // his feet hold the ground
        else man.Part += _delta / move.Seconds * (rises ? 2.2f : once || halts || PlaysOnce(man.Does) ? 1 : 0.88f + 0.24f * own);
        if (move.Loops && man.Part is >= 1 or < 0)
        {
            man.Part = Mathf.PosMod(man.Part, 1);
            // Now and then he looks around, puts his helmet right, smokes or sits down.
            if (man.Does is "idle" or "look" or "fiddle" or "easy" or "smoke" or "sit" or "peer" or "check" or "stamp" && Next(man, unit, n, all) is var next && next != man.Does) (man.Before, man.Changed, man.Slow, man.Does) = (all[man.Does].At(0.999f), 0, 0.34f, next);
        }
    }

    private void Die(int unit, int n, int m, UnitType type, Vector3 place, float heading, Color colour, Func<float, float, float>? ground, Deed deed)
    {
        if (n < 0 || n >= MostFigures) return;
        ref Man man = ref _men[unit * MostFigures + n];
        Vector3 at = man.There ? man.At : Post(unit, n, type.Figures, Models[m].Apart, place, heading);
        float faces = man.There ? man.Faces : heading;
        man.There = false;
        if (_dead.Count >= MostDead) _dead.RemoveAt(0);
        bool water = deed == Deed.Swims;
        at.Y = water ? place.Y : ground?.Invoke(at.X, at.Z) ?? place.Y;
        // What went up beside him in this moment?
        _blasts.RemoveAll(b => _clock - b.When > 0.35);
        string how = "";
        bool burnt = false;
        float nearest = float.MaxValue;
        foreach ((Vector3 from, float size, double _) in _blasts)
        {
            float far = new Vector2(at.X - from.X, at.Z - from.Z).Length();
            if (far > 4 + 5 * size || far > nearest || from.Y > at.Y + 7) continue;
            nearest = far;
            how = "blast";
            burnt = size > 0.9f && Own(unit, n, 8) < 0.5f;
            faces = far < 0.3f ? Random.Shared.NextSingle() * Mathf.Tau : Mathf.Atan2(from.X - at.X, from.Z - at.Z) + (Random.Shared.NextSingle() - 0.5f) * 0.9f; // he looks at it, and flies back
        }
        // A shell throws him high and far, fire lets him hop, a bullet only pushes him.
        (double when, Vector3 to, float hard, bool burns, bool zaps) = _struckBy[unit];
        Vector3 flies = default;
        float turns = 0;
        if (!water && _clock - when < 0.6 && how == "" && (hard > 0.3f || burns)) { how = "blast"; burnt = burns || hard > 0.6f && Own(unit, n, 8) < 0.5f; faces = Mathf.Atan2(-to.X, -to.Z) + (Random.Shared.NextSingle() - 0.5f) * 0.9f; }
        if (!water && how == "blast")
        {
            float strong = Math.Clamp(nearest < 99 ? 1 - nearest / 16 : burns ? 0.35f : hard, 0.35f, 1);
            flies = new Vector3(-Mathf.Sin(faces), 0, -Mathf.Cos(faces)) * (1.5f + 4.5f * strong) * (0.7f + 0.6f * Random.Shared.NextSingle()) + Vector3.Up * (3.2f + 6.2f * strong) * (0.75f + 0.5f * Random.Shared.NextSingle());
            turns = burns ? 0 : strong > 0.7f && Own(unit, n, 5) < 0.6f ? -2 : -1;
            // A wall stops him: he comes down in front of it, all of him.
            Vector2 over = new Vector2(flies.X, flies.Z) * (2 * flies.Y / Falls), step = over.Normalized();
            if (Free(at, step, over.Length() + 2) is var free && free < over.Length() + 2) flies = flies with { X = step.X, Z = step.Y } * new Vector3(Math.Max(0, free - 2) * Falls / (2 * flies.Y), 1, Math.Max(0, free - 2) * Falls / (2 * flies.Y));
        }
        if (!water) ManLost?.Invoke(at, flies, burnt, zaps && _clock - when < 0.6);
        if (water) how = "drown";
        else if (how == "") how = Random.Shared.NextSingle() switch { < 0.40f => "back", < 0.72f => "front", _ => "side" };
        if (how is "back" or "front" or "side") faces = Room(unit, n, at, faces, how == "front" ? 1 : -1, Models[m].Scale);
        var body = new Basis(Vector3.Up, faces) * Basis.FromScale(Vector3.One * Models[m].Scale);
        _dead.Add(new Dead(m, colour, new Transform3D(body, at), how, _clock, n % 4 + 1, (int)(Own(unit, n, 3) * 15.9f), burnt, water, flies, turns));
    }

    /// <summary>Whether a house, a wall or a rock stands at a place, for those who fall beside it.</summary>
    public Func<float, float, bool>? Full { get; set; }

    /// <summary>How far it is to the next wall, in m, or as far as was asked for. Who stands in one himself, on a roof or at a window, has none.</summary>
    private float Free(Vector3 at, Vector2 way, float most)
    {
        if (Full == null || (at - _eye).LengthSquared() > SeesSmall * SeesSmall || Full(at.X, at.Z)) return most;
        for (float far = 0.5f; far < most; far += 0.5f) if (Full(at.X + way.X * far, at.Z + way.Y * far)) return far - 0.5f;
        return most;
    }

    /// <summary>Which way he turns so that he does not fall into a friend or onto one who lies there already.</summary>
    /// <param name="falls">1: on his face. -1: on his back.</param>
    private float Room(int unit, int n, Vector3 at, float faces, int falls, float scale)
    {
        if ((at - _eye).LengthSquared() > SeesSmall * SeesSmall) return faces;
        (float best, float room) = (faces, -9);
        foreach (float aside in (ReadOnlySpan<float>)[0, 0.7f, -0.7f, 1.4f, -1.4f, 2.2f, -2.2f])
        {
            var way = new Vector2(Mathf.Sin(faces + aside), Mathf.Cos(faces + aside)) * falls;
            Vector2 middle = new Vector2(at.X, at.Z) + way * 0.9f * scale;
            float free = Math.Min(2, Free(at, way, 2 * scale) - 2); // through a wall nobody falls
            for (int k = 0; k < MostFigures; k++) if (k != n && _men[unit * MostFigures + k] is { There: true } friend) free = Math.Min(free, middle.DistanceTo(new Vector2(friend.At.X, friend.At.Z)));
            for (int k = Math.Max(0, _dead.Count - 12); k < _dead.Count; k++)
                if (_dead[k].Way == default && _dead[k].Place is var lies) free = Math.Min(free, middle.DistanceTo(new Vector2(lies.Origin.X, lies.Origin.Z) + new Vector2(lies.Basis.Z.X, lies.Basis.Z.Z) * (_dead[k].How == "front" ? 0.9f : -0.9f)));
            if (free > room + 0.15f) (best, room) = (faces + aside, free);
        }
        return best;
    }

    /// <summary>The fallen lie there for a while and then sink into the sand.</summary>
    private void DrawDead()
    {
        // Where many fall they make room sooner, or the field is one dark mass in which nobody finds the living. It changes slowly, so that nobody sinks at once.
        _lies = Mathf.MoveToward(_lies, Mathf.Lerp(Lies, LiesAmongMany, Math.Clamp((_dead.Count - 30) / 60f, 0, 1)), (float)Math.Clamp(_clock - _liesAt, 0, 1) * 0.6f);
        _liesAt = _clock;
        _dead.RemoveAll(d => _clock - d.Born > (d.Water ? 2.6 : _lies));
        foreach (Dead dead in _dead)
        {
            SoldierMoves all = SoldierMoves.Of(Models[dead.Model].Style);
            SoldierMoves.Move move = all[all.Has(dead.How, "back")];
            float age = (float)(_clock - dead.Born), gone = dead.Water ? age * 1.1f : 0.75f * Mathf.SmoothStep(_lies - 2.5f, _lies, age);
            Transform3D lies = dead.Place with { Origin = dead.Place.Origin + Vector3.Down * gone };
            if (dead.Way != default)
            {
                // He turns over in the air, and lands on his back.
                float air = 2 * dead.Way.Y / Falls, t = Math.Min(age, air), part = t / air;
                Vector3 middle = Vector3.Up * 0.9f * Mathf.Sin(part * Mathf.Pi);
                var over = new Basis(dead.Place.Basis.X.Normalized(), dead.Turns * Mathf.Tau * part);
                lies.Origin += dead.Way * t + Vector3.Down * 0.5f * Falls * t * t + middle - over * middle;
                lies.Basis = over * dead.Place.Basis;
            }
            Put(dead.Model, lies, dead.Colour, new Color(4 * dead.Who, move.At(age / move.Seconds), 0, 4 * dead.Man + (dead.Burnt ? 2 : 0) + 0.995f));
        }
    }

    private const float Loads = 2.4f; // s: so long the tube of a Grenadier is empty after a shot. The rules load for 3.4

    /// <summary>One of the squad fires, another one than the last time. Returns the end of his barrel.</summary>
    private Vector3 FireOfSquad(int unit, Model model, UnitType type, Vector3 place, float heading, float way)
    {
        SoldierMoves all = SoldierMoves.Of(model.Style);
        int count = Math.Clamp(Math.Min(_figures[unit], type.Figures), 1, MostFigures), who = 0;
        // Who has his weapon up already goes first, and of those who waited longest.
        for (int n = 1; n < count; n++)
            if ((!Ready(_men[unit * MostFigures + n]), _men[unit * MostFigures + n].Fired).CompareTo((!Ready(_men[unit * MostFigures + who]), _men[unit * MostFigures + who].Fired)) < 0) who = n;
        ref Man man = ref _men[unit * MostFigures + who];
        man.Fired = _clock;
        Vector3 end = BarrelOf(unit, who, model, all, type, place, heading, way);
        _barrels.Clear();
        _barrels.Add((end, 0));
        // With rifles the others follow at once, each a little later than the last. The rules know one shot, and it is that of the first.
        if (count > 1 && type.Guns is [{ Flight: Flight.Instant, Damage: < 100 }, ..])
            for (int n = 1; n < count; n++)
            {
                int next = (who + n) % count;
                if (count > 2 && Random.Shared.NextSingle() < 0.4f) continue; // he aims, or loads
                if (!Ready(_men[unit * MostFigures + next])) continue; // he still lifts his rifle, or goes down on his knee
                float wait = n * 0.11f + 0.09f * Random.Shared.NextSingle();
                _men[unit * MostFigures + next].Fired = _clock + wait;
                _barrels.Add((BarrelOf(unit, next, model, all, type, place, heading, way), wait));
            }
        return end;
    }

    /// <summary>The ends of all barrels of the last volley of men, and how long after the first each of them fires, in s.</summary>
    public IReadOnlyList<(Vector3 Place, float Wait)> Barrels => _barrels;
    private readonly List<(Vector3 Place, float Wait)> _barrels = [];

    private Vector3 BarrelOf(int unit, int who, Model model, SoldierMoves all, UnitType type, Vector3 place, float heading, float way)
    {
        ref Man man = ref _men[unit * MostFigures + who];
        // Who was not drawn for a while, as in a house, is where his squad is now.
        Vector3 post = Post(unit, who, type.Figures, model.Apart, place, heading), at = man.There && new Vector2(man.At.X - post.X, man.At.Z - post.Z).Length() < 5 ? man.At : post;
        if (Math.Abs(at.Y - place.Y) > 2) at.Y = place.Y;
        (Deed deed, float rise, _) = _deeds[unit];
        string does = man.There && man.Does is "press" && all.Knows("press") ? "press" : rise > 0.35f ? all.Has("aim_up", "aim") : FiresLying(man, deed, all) ? "lie" : OnKnee(man, all) ? "kneel" : all.Has("aim");
        Vector3 end = all.Bone(all.MuzzleOn, all[does].At(0)) * all.Muzzle;
        if (man.There && man.Changed < 1 && Aims(man)) end = (all.Bone(all.MuzzleOn, man.Before) * all.Muzzle).Lerp(end, man.Changed); // he is on his way down or up
        return at + new Basis(Vector3.Up, way) * end * model.Scale;
    }

    // How he fires follows from how he was before: who watched on one knee fires from it. The flash and the man have to ask the same.
    private static bool FiresLying(in Man man, Deed deed, SoldierMoves all) => (deed == Deed.LiesLow || man.There && man.Does is "lie" or "fire_lie") && all.Knows("lie");
    private static bool OnKnee(in Man man, SoldierMoves all) => man.There && man.Does is "kneel" or "fire_kneel" or "watch" or "duck" && all.Knows("kneel");
    /// <summary>He goes on his feet. There are three ways to run and two under fire, and each man keeps to his.</summary>
    private static bool Gait(string? does) => does is "walk" or "press" or "dash" or "dash_b" or "off" || Runs(does);
    private static bool Runs(string? does) => does is "run" or "run_b" or "run_c";
    private static bool Aims(in Man man) => man.Does is "aim" or "fire" or "kneel" or "fire_kneel" or "lie" or "fire_lie" or "aim_up" or "fire_up" or "press";
    private static bool Ready(in Man man) => man.There && man.Changed >= 0.6f && Aims(man);

    /// <summary>The end of what a man holds, as he was drawn last. Null when he is not there.</summary>
    public Vector3? EndOf(int unit, UnitType type, int n)
    {
        if (!Find(type, out int m) || Models[m].Style == "" || _men[unit * MostFigures + n] is not { There: true } man) return null;
        SoldierMoves all = SoldierMoves.Of(Models[m].Style);
        return man.At + new Basis(Vector3.Up, man.Faces) * (all.Bone(all.MuzzleOn, man.Row) * all.Muzzle) * Models[m].Scale;
    }

    /// <summary>Where the tools of those are who work now, one after another.</summary>
    public Vector3? ToolOf(int unit, UnitType type)
    {
        if (_deeds[unit].Deed != Deed.Works || !Find(type, out int m) || Models[m].Style == "") return null;
        Man man = _men[unit * MostFigures + GD.RandRange(0, Math.Max(0, Math.Min(_figures[unit], MostFigures) - 1))];
        if (!man.There || man.Does != "work" || man.Changed < 1) return null;
        SoldierMoves all = SoldierMoves.Of(Models[m].Style);
        return man.At + new Basis(Vector3.Up, man.Faces) * (all.Bone(all.MuzzleOn, RowOf(man, all)) * all.Muzzle) * Models[m].Scale;
    }

    /// <summary>Where the chest of each man is: what he wears over it is put there. In m as it is drawn, from a man who stands straight.</summary>
    private IEnumerable<Transform3D> ChestsOf(int unit, UnitType type, int m, int figures)
    {
        SoldierMoves all = SoldierMoves.Of(Models[m].Style);
        for (int n = 0; n < Math.Min(figures, MostFigures); n++)
        {
            Man man = _men[unit * MostFigures + n];
            if (!man.There) continue;
            Transform3D chest = all.Bone(SoldierMoves.Chest, RowOf(man, all));
            yield return new Transform3D(new Basis(Vector3.Up, man.Faces), man.At) * chest with { Origin = chest.Origin * Models[m].Scale };
        }
    }
}
