using Godot;

namespace TidebreakWars.Game;

/// <summary>How something breaks.</summary>
public enum Ruin : byte
{
    Fold,       // walls tip outwards and the roof sinks in
    Topple,     // high things fall to one side as a whole and break where they hit
    Burst,      // domes and tanks fly apart
    Wound,      // a building that still stands loses some of its pieces, and its chimney leans
    Vehicle,    // the body stays and burns, the turret and what hangs on it fly
    Ship,       // it lists, breaks and goes down
    Crash,      // it falls out of the sky in a spiral and ploughs into the ground
}

/// <summary>
/// The way of every piece of something that breaks, worked out once when it happens and beside the drawing. Each piece is a
/// box that falls, turns, hits the ground and comes to rest; until it comes off it goes with what carries it. The result is
/// a picture with a column for each moment, which the graphics card plays: see Breakage.
/// </summary>
public sealed class Collapse
{
    public const int Keys = 96, Rows = CutModel.Most * 2 + 1;
    private const float Step = 1 / 60f;

    /// <param name="Stands">Where the model stands, with its size.</param>
    /// <param name="Pose">What its moving parts do at that moment: INSTANCE_CUSTOM of the shader.</param>
    /// <param name="Turned">Where a point of a moving part is then, on the model.</param>
    /// <param name="Hit">Where the last blow came from, on the ground.</param>
    /// <param name="Speed">Of an aircraft, in m for each second.</param>
    /// <param name="Harm">Of a wound: 1 or 2.</param>
    /// <param name="End">Of a ship in deep water: 0 it breaks in two, 1 it rolls over, 2 it stands on end as a whole.</param>
    public sealed record Scene(Ruin How, Transform3D Stands, Color Pose, Func<int, Vector3, Vector3> Turned, Func<float, float, float> Ground, float Level, Vector3 Hit, int Seed, Vector3 Speed = default, int Harm = 0, bool Slow = false, bool Quiet = false, int End = 0);

    /// <summary>Something hits the ground or the water: for dust, spray and rings.</summary>
    public readonly record struct Landing(float When, Vector3 Place, float Size, float Speed, bool Wet);

    private sealed class Body
    {
        public Vector3 First, Place, Speed, Spin, Half;     // in the world; Half in the directions of the model
        public Quaternion Turn = Quaternion.Identity;
        public Basis Frame;                                 // how the model stands
        public float Release = float.MaxValue, Rest;
        public int Carrier = -1;
        public Vector3 Kick, KickSpin;
        public bool Free, Still, Landed, Wet;
        public float Crumbles, Into;                        // how much of its height goes to dust when it lies, and how far it has
    }

    /// <summary>How long it takes until everything lies still, in s.</summary>
    public float Lasts { get; private set; }
    public List<Landing> Landings { get; } = [];
    /// <summary>For an aircraft: when it hits, and for a vehicle: when its turret flies. Otherwise 0.</summary>
    public float Bang { get; private set; }
    /// <summary>It lies on the bottom and does not go away under water.</summary>
    public bool Lies { get; private set; } = true;
    /// <summary>For a ship: how high the highest part of the wreck stands in the end, in m.</summary>
    public float Top { get; private set; }
    private readonly Vector3[][] _places;       // for each body, each step
    private Quaternion[][] _turns;
    private readonly CutModel _model;
    private readonly Scene _scene;
    private readonly Body[] _bodies;
    private readonly Random _dice;
    private readonly Vector3 _root, _size;
    private readonly HashSet<int> _gone = [];
    private float _pile, _reach, _pull = 9.8f;
    private int _landed, _steps;
    private Func<int, float, Transform3D>? _carry;

    private float Any(float from, float to) => from + (to - from) * _dice.NextSingle();
    private Vector3 Around(float reach) => new(Any(-reach, reach), Any(-reach, reach), Any(-reach, reach));

    public Collapse(CutModel model, Scene scene)
    {
        (_model, _scene, _dice) = (model, scene, new Random(scene.Seed));
        float scale = scene.Stands.Basis.Scale.X;
        _root = scene.Stands.Origin;
        _size = model.Box.Size * scale;
        Basis frame = scene.Stands.Basis.Orthonormalized();
        _bodies = [.. model.Pieces.Select(p =>
        {
            Vector3 at = scene.Stands * scene.Turned(p.Part, p.Middle);
            return new Body { First = at, Place = at, Half = p.Half * scale, Frame = frame };
        })];
        float most = scene.How switch
        {
            Ruin.Fold or Ruin.Burst => Fold(), Ruin.Topple => Topple(), Ruin.Wound => Wound(), Ruin.Vehicle => Vehicle(), Ruin.Ship => Ship(), _ => Crash(),
        };
        int steps = Math.Min(900, (int)(most / Step));
        // It is not known how long everything takes. So it is written down in arrays that are used again, and only what was needed is kept.
        _places = [.. _bodies.Select(_ => System.Buffers.ArrayPool<Vector3>.Shared.Rent(steps))];
        _turns = [.. _bodies.Select(_ => System.Buffers.ArrayPool<Quaternion>.Shared.Rent(steps))];
        Run(most, steps);
        for (int n = 0; n < _places.Length; n++)
        {
            Vector3[] whole = _places[n];
            _places[n] = whole[.._steps];
            System.Buffers.ArrayPool<Vector3>.Shared.Return(whole);
        }
    }

    // ---- Buildings ----

    private float Fold()
    {
        bool burst = _scene.How == Ruin.Burst;
        float high = _size.Y, wide = Math.Max(_size.X, _size.Z);
        (_pile, _reach) = (Math.Clamp(0.13f * high, 0.3f, 1.7f), wide * 0.55f);
        if (high > 9) _pull = 8.2f;
        // Walls do not lie on the ground whole: what is thick crumbles, or a ruin would be as high as the house.
        foreach (Body body in _bodies) body.Crumbles = Math.Clamp((Math.Min(body.Half.X, Math.Min(body.Half.Y, body.Half.Z)) - 0.35f) * 1.35f, 0, 0.30f * high);
        Vector3 blow = Flat(_root - _scene.Hit), middle = _root + Vector3.Up * high * 0.25f;
        for (int n = 0; n < _bodies.Length; n++)
        {
            Body body = _bodies[n];
            CutModel.Cut cut = _model.Pieces[n];
            Vector3 way = body.First - middle, flat = Flat(way), looks = Flat(body.Frame * cut.Out);
            // The side that was hit goes first, and the rest follows it.
            float start = 0.05f + 0.75f * Math.Clamp(0.5f + way.Dot(blow) / wide, 0, 1) * Math.Clamp(wide / 22, 0.3f, 1), low = (body.First.Y - _root.Y) / Math.Max(high, 1);
            body.Release = start + Any(0, 0.28f);
            if (burst)
            {
                body.Release = Any(0, 0.12f);
                body.Kick = (flat * Any(4, 11) + Vector3.Up * Any(4, 13) * (0.4f + low)) * Light(body);
                body.KickSpin = Around(5) * Light(body);
                continue;
            }
            switch (cut.Kind)
            {
                case Piece.Roof:
                    body.Kick = -flat * Any(0, 1.2f) + Vector3.Down * Any(0, 1.5f);
                    body.KickSpin = Vector3.Up.Cross(-flat) * Any(0.1f, 0.7f) + Around(0.25f);
                    break;
                case Piece.Tower or Piece.Mast: break; // below
                case Piece.Turret or Piece.Spinner when body.Half.Length() < 4.5f: // a gate or a crane is as heavy as a wall
                    body.Kick = Vector3.Up * Any(3, 8) + flat * Any(1, 4) + Around(1.5f);
                    body.KickSpin = Around(2.6f);
                    break;
                default:
                    // A wall tips over its foot. What stands high also gets a push.
                    if (looks == Vector3.Zero) looks = flat;
                    body.Kick = looks * Any(1.2f, 3.4f) * (0.6f + low) + Around(0.6f);
                    body.KickSpin = Vector3.Up.Cross(looks) * Any(0.8f, 1.9f) + Around(0.4f);
                    if (_dice.NextSingle() < 0.22f) { body.Kick = body.Kick * 2 + Vector3.Up * Any(3, 9) * Light(body) + flat * Any(2, 6) * Light(body); body.KickSpin += Around(3); }
                    break;
            }
        }
        // Chimneys and masts topple, and the crane of a dock falls into the harbour.
        _carry = Masts(1, 0.35f);
        return 7;
    }

    /// <summary>Small pieces fly further.</summary>
    private static float Light(Body body) => Math.Clamp(2.2f / (0.6f + body.Half.Length()), 0.35f, 1.6f);

    private static Vector3 Flat(Vector3 way) => (way with { Y = 0 }) is { } flat && flat.LengthSquared() > 0.0001f ? flat.Normalized() : Vector3.Zero;

    /// <summary>The side to which the ground falls most: there the water is, and there a crane falls.</summary>
    private Vector3 Lowest(float reach)
    {
        float best = 0.6f, here = _scene.Ground(_root.X, _root.Z);
        Vector3 way = Vector3.Zero;
        for (int n = 0; n < 12; n++)
        {
            var to = new Vector3(Mathf.Sin(n * Mathf.Tau / 12), 0, Mathf.Cos(n * Mathf.Tau / 12));
            float down = here - _scene.Ground(_root.X + to.X * reach, _root.Z + to.Z * reach);
            if (down > best) (best, way) = (down, to);
        }
        return way;
    }

    /// <summary>How far a pole of this length has fallen over after a time: slowly at first.</summary>
    private static float[] Falling(float length, float most, float hurry = 1)
    {
        var angle = new float[900];
        float at = 0.03f, speed = 0.10f;
        for (int n = 0; n < angle.Length; n++)
        {
            speed += 14.7f / Math.Max(2, length) * Mathf.Sin(at) * Step * hurry;
            angle[n] = at = Math.Min(most, at + speed * Step);
        }
        return angle;
    }

    /// <summary>Lets every mast fall around its foot. Returns what carries its pieces.</summary>
    private Func<int, float, Transform3D> Masts(float share, float start)
    {
        var masts = new Dictionary<int, (Vector3 Foot, Vector3 Axis, float[] Angle, float Start, float Drop)>();
        foreach (var group in _model.Pieces.Select((p, n) => (Cut: p, Number: n)).Where(p => p.Cut.Group >= 0).GroupBy(p => p.Cut.Group))
        {
            Body[] own = [.. group.Select(g => _bodies[g.Number])];
            float low = own.Min(b => b.First.Y - b.Half.Y), top = own.Max(b => b.First.Y + b.Half.Y), length = top - low;
            Vector3 way = Lowest(length + 6);
            if (way == Vector3.Zero) way = Flat(own[0].First - _root + (_root - _scene.Hit).Normalized() * 3 + Around(2.5f));
            if (way == Vector3.Zero) way = Vector3.Right;
            float thick = own.Max(b => Math.Min(b.Half.X, b.Half.Z));
            masts[group.Key] = (own[0].First with { Y = low } + way * thick * 0.8f, Vector3.Up.Cross(way), Falling(length, share >= 1 ? 1.62f : share), start + Any(0, 0.35f), Math.Max(0, low - _scene.Ground(own[0].First.X, own[0].First.Z) - 0.3f));
            foreach (Body body in own) (body.Carrier, body.Release) = (group.Key, float.MaxValue);
        }
        return (group, time) =>
        {
            (Vector3 foot, Vector3 axis, float[] angle, float begin, float drop) = masts[group];
            float since = time - begin;
            if (since <= 0) return Transform3D.Identity;
            var turn = new Basis(axis, angle[Math.Min((int)(since / Step), angle.Length - 1)]);
            // What stands on a roof goes down with it.
            float down = share >= 1 ? Math.Min(drop, 3.4f * since * since) : 0;
            return new Transform3D(turn, foot - turn * foot + Vector3.Down * down);
        };
    }

    private float Topple()
    {
        float high = _size.Y, wide = Math.Max(_size.X, _size.Z);
        (_pile, _reach) = (0.4f, wide * 0.5f);
        foreach (Body body in _bodies) body.Crumbles = Math.Clamp((Math.Min(body.Half.X, Math.Min(body.Half.Y, body.Half.Z)) - 0.35f) * 1.2f, 0, 2.5f);
        Vector3 way = Lowest(high + 4);
        if (way == Vector3.Zero) way = Flat(Flat(_root - _scene.Hit) + Around(0.6f));
        if (way == Vector3.Zero) way = Vector3.Forward;
        Vector3 axis = Vector3.Up.Cross(way), foot = _root + way * wide * 0.28f + Vector3.Up * 0.16f * high;
        float[] angle = Falling(high, 1.7f, 1.15f);
        for (int n = 0; n < _bodies.Length; n++)
        {
            Body body = _bodies[n];
            float up = (body.First.Y - _root.Y) / high;
            Vector3 flat = Flat(body.First - _root);
            if (up < 0.24f)
            {
                // The foot breaks away under it.
                body.Release = Any(0.05f, 0.9f);
                (body.Kick, body.KickSpin) = (flat * Any(1, 4) + Vector3.Up * Any(0, 3) * Light(body), Vector3.Up.Cross(flat) * Any(0.3f, 1.5f) + Around(0.5f));
                continue;
            }
            body.Carrier = 0;
            // Some of it comes loose on the way down.
            if (_dice.NextSingle() < 0.35f) body.Release = Array.FindIndex(angle, a => a > Any(0.35f, 1.2f)) * Step + 0.25f;
            (body.Kick, body.KickSpin) = (Around(0.7f), Around(0.5f));
        }
        _carry = (_, time) =>
        {
            float since = time - 0.25f;
            if (since <= 0) return Transform3D.Identity;
            var turn = new Basis(axis, angle[Math.Min((int)(since / Step), angle.Length - 1)]);
            return new Transform3D(turn, foot - turn * foot + Vector3.Down * Math.Min(0.14f * high, 1.6f * since * since));
        };
        return 8.5f;
    }

    /// <summary>It still stands, but not all of it.</summary>
    private float Wound()
    {
        float high = _size.Y;
        _pile = 0;
        int most = _scene.Harm > 1 ? 7 : 3;
        // High and small pieces go first, the same ones each time, so a second wound takes more of the same building.
        int[] order = [.. Enumerable.Range(0, _bodies.Length).Where(n => _model.Pieces[n].Kind is Piece.Wall or Piece.Roof && _bodies[n].First.Y - _root.Y > 0.3f * high)
            .OrderBy(n => _model.Pieces[n].Area * (0.6f + ((n * 7919 + _scene.Seed) % 100) / 90f))];
        most = Math.Min(most, order.Length / 3);
        for (int n = 0; n < most; n++)
        {
            Body body = _bodies[order[n]];
            Vector3 flat = Flat(body.First - _root);
            if (_scene.Harm > 1 && n < 3) { _gone.Add(order[n]); continue; } // these fell the first time
            body.Release = Any(0.02f, 0.5f);
            (body.Kick, body.KickSpin) = (flat * Any(2.5f, 5.5f) + Vector3.Up * Any(1, 4), Vector3.Up.Cross(flat) * Any(1, 3) + Around(1));
        }
        if (_scene.Harm > 1) _carry = Masts(0.20f, 0.1f);
        return 4;
    }

    // ---- Vehicles ----

    private float Vehicle()
    {
        (_pile, _reach) = (0, 1);
        bool cooks = _model.Pieces.Any(p => p.Kind == Piece.Turret) && !_scene.Quiet;
        // Many stop and burn, then the ammunition goes up. Some lose the turret at once, and some never do.
        float luck = _dice.NextSingle();
        Bang = !cooks || luck > 0.62f ? 0 : luck < 0.22f ? 0.03f : Any(0.9f, 2.6f);
        for (int n = 0; n < _bodies.Length; n++)
        {
            Body body = _bodies[n];
            CutModel.Cut cut = _model.Pieces[n];
            Vector3 flat = Flat(body.First - _root + Around(0.4f));
            switch (cut.Kind)
            {
                case Piece.Turret when Bang > 0:
                    body.Release = Bang;
                    body.Kick = Vector3.Up * Any(8, 14) + Flat(Around(1)) * Any(1, 4);
                    body.KickSpin = Around(1) .Normalized() * Any(2.5f, 6) + Vector3.Up * Any(-3, 3);
                    break;
                case Piece.Panel when _dice.NextSingle() < (_scene.Quiet ? 0.25f : 0.42f):
                    body.Release = Bang > 0.2f && _dice.NextSingle() < 0.35f ? Bang : Any(0, 0.05f);
                    body.Kick = flat * Any(4, 10) + Vector3.Up * Any(4, 10);
                    body.KickSpin = Around(9);
                    break;
                case Piece.Spinner when _dice.NextSingle() < 0.7f:
                    body.Release = Any(0, 0.1f);
                    body.Kick = flat * Any(2, 6) + Vector3.Up * Any(5, 11);
                    body.KickSpin = Vector3.Up * Any(8, 14) + Around(2);
                    break;
                case Piece.Hull:
                    // The blast lifts it a little and it falls back.
                    body.Release = 0.01f;
                    body.Kick = Vector3.Up * Any(0.6f, 2.2f) + Around(0.3f);
                    body.KickSpin = Around(0.5f) with { Y = Any(-0.3f, 0.3f) };
                    break;
            }
        }
        // What stays on the body goes with it.
        int hull = Array.FindIndex(_model.Pieces, p => p.Kind == Piece.Hull);
        if (hull >= 0)
        {
            Body body = _bodies[hull];
            _carry = (_, _) => new Transform3D(new Basis(body.Turn), body.Place - new Basis(body.Turn) * body.First);
            foreach (Body other in _bodies) if (other != body) other.Carrier = 0;
            (_bodies[0], _bodies[hull]) = (_bodies[hull], _bodies[0]); // it moves first in each step; put back at the end
        }
        return 6;
    }

    // ---- Ships ----

    private float Ship()
    {
        float length = _size.Z, k = Math.Clamp(length / 24, 0.85f, 1.3f), side = _dice.NextSingle() < 0.5f ? -1 : 1;
        Basis frame = _scene.Stands.Basis.Orthonormalized();
        Vector3 ahead = Flat(frame.Z), beam = Vector3.Up.Cross(ahead);
        // How deep it is under both ends: the wreck lies on the shallower one.
        float bed = Math.Max(_scene.Ground(_root.X + ahead.X * length * 0.35f, _root.Z + ahead.Z * length * 0.35f), _scene.Ground(_root.X - ahead.X * length * 0.35f, _root.Z - ahead.Z * length * 0.35f)), deep = _scene.Level - bed;
        bool shallow = deep < 4.2f, over = !shallow && _scene.End == 1, whole = !shallow && _scene.End == 2;
        Lies = shallow;
        int[] hull = [.. Enumerable.Range(0, _bodies.Length).Where(n => _model.Pieces[n].Kind == Piece.Hull).OrderBy(n => _model.Pieces[n].Middle.Z)];
        int parts = hull.Length, last = parts - 1;
        // Three parts break into two: which of the two seams opens differs.
        int seam = parts < 3 ? 1 : _dice.Next(1, parts);
        float cut = parts < 2 ? _root.Dot(ahead) : (_bodies[hull[seam - 1]].First.Dot(ahead) + _bodies[hull[seam]].First.Dot(ahead)) / 2 + (_bodies[hull[seam - 1]].Half.Z - _bodies[hull[seam]].Half.Z) / 2;
        Vector3 joint = _root + ahead * (cut - _root.Dot(ahead)) + Vector3.Up * _size.Y * 0.12f;
        for (int n = 0; n < _bodies.Length; n++)
        {
            Body body = _bodies[n];
            body.Carrier = body.First.Dot(ahead) < cut ? 0 : 1;
            CutModel.Cut piece = _model.Pieces[n];
            if (piece.Kind == Piece.Hull) continue;
            // What stands on the deck flies off, now or when the ship breaks.
            if (_dice.NextSingle() > (piece.Kind == Piece.Mast ? 0.4f : 0.55f)) continue;
            body.Release = _dice.NextSingle() < 0.5f ? Any(0, 0.12f) : 1.15f * k + Any(0, 0.3f);
            body.Kick = Flat(Around(1)) * Any(2, 8) + Vector3.Up * Any(6, 14) * Light(body);
            body.KickSpin = Around(4);
        }
        Bang = 1.15f * k;
        bool bowUp = _dice.NextSingle() < 0.6f;
        float steep = shallow ? Any(0.10f, 0.24f) : Any(0.95f, 1.35f), flat_ = shallow ? Any(0.05f, 0.18f) : Any(0.25f, 0.7f), roll = (shallow ? Any(0.22f, 0.55f) : Any(0.2f, 0.5f)) * side, roll2 = -roll * Any(-0.6f, 0.9f);
        float keel = _root.Y + _model.Box.Position.Y * _scene.Stands.Basis.Scale.Y, sinks = shallow ? Math.Max(0, keel - bed) + 0.7f : 0, late = Any(0.8f, 1.5f);
        // In deep water both parts come to rest on the floor: each leans on its side there, a little turned away from the other.
        Transform3D[] rests = new Transform3D[2];
        Vector3[] hearts = new Vector3[2];
        if (!shallow)
            for (int part = 0; part < 2; part++)
            {
                int[] own = over || whole ? [.. Enumerable.Range(0, _bodies.Length)] : [.. Enumerable.Range(0, _bodies.Length).Where(n => _bodies[n].Carrier == part)];
                if (own.Length == 0) continue;
                Vector3 middle = own.Aggregate(Vector3.Zero, (sum, n) => sum + _bodies[n].First) / own.Length, out_ = over || whole ? Vector3.Zero : (part == 1 ? ahead : -ahead) * Math.Clamp(length * 0.08f, 1.2f, 3f);
                float lean = over ? side * 2.75f : (part == 0 ? side : -side * (whole ? -1 : 1)) * Any(0.28f, 0.85f), turned = over || whole ? (part == 0 ? Any(-0.2f, 0.2f) : 0) : Any(-0.45f, 0.45f);
                if (part == 1 && (over || whole)) { (rests[1], hearts[1]) = (rests[0], hearts[0]); continue; }
                Vector3 to = middle + out_, nose = to + ahead * 3, tail = to - ahead * 3;
                float falls = Mathf.Clamp((_scene.Ground(nose.X, nose.Z) - _scene.Ground(tail.X, tail.Z)) / 6, -0.3f, 0.3f); // it lies along the slope
                Basis lies = new Basis(Vector3.Up, turned) * new Basis(ahead.Cross(Vector3.Up), falls) * new Basis(ahead, lean);
                float sinks_ = float.MinValue; // no corner of the hull looks far into the ground
                foreach (int n in own)
                {
                    if (_model.Pieces[n].Kind != Piece.Hull && hull.Length > 0) continue;
                    Basis box = lies * _bodies[n].Frame;
                    Vector3 at = to + lies * (_bodies[n].First - middle), half = _bodies[n].Half;
                    sinks_ = Math.Max(sinks_, _scene.Ground(at.X, at.Z) - (at.Y - 0.8f * (Math.Abs(box.X.Y) * half.X + Math.Abs(box.Y.Y) * half.Y + Math.Abs(box.Z.Y) * half.Z)));
                }
                (rests[part], hearts[part]) = (new Transform3D(lies, to + Vector3.Up * (sinks_ - 0.35f) - lies * middle), middle);
            }
        Func<int, float, Transform3D> afloat = null!;
        if (!shallow)
            _carry = (part, time) =>
            {
                Transform3D sinks_ = afloat(part, time), rests_ = rests[part];
                float t = time / k, near = Mathf.SmoothStep(whole ? 7.6f : 5.5f, 12.2f, t);
                Vector3 heart = hearts[part], now = sinks_ * heart, end = rests_ * heart;
                Quaternion turn = sinks_.Basis.GetRotationQuaternion().Slerp(rests_.Basis.GetRotationQuaternion(), near);
                Vector3 at = now.Lerp(end, near);
                at.Y = Math.Max(end.Y, Mathf.Lerp(now.Y, Math.Max(now.Y, end.Y), near)); // it comes down on the floor and stays there
                var basis = new Basis(turn);
                return new Transform3D(basis, at - basis * heart);
            };
        afloat = (part, time) =>
        {
            float t = time / k;
            var rock = new Basis(ahead, (over ? side * 2.75f * Mathf.SmoothStep(0.3f, 6.2f, t) : (part == 0 ? roll : roll2) * Mathf.SmoothStep(0.1f, 3.4f, t)) + 0.05f * Mathf.Sin(t * 2.2f) * Mathf.Exp(-t * 0.3f));
            Vector3 lift = Vector3.Up * 0.9f * k * Mathf.Exp(-t * 2.4f) * Mathf.Sin(Math.Min(t * 6, 3.1f));
            if (over)
            {
                var stern = new Basis(ahead.Cross(Vector3.Up), 0.42f * Mathf.SmoothStep(4.5f, 9, t));
                float down_ = 0.05f * t * t + 1.1f * Math.Max(0, t - 6) * Math.Max(0, t - 6);
                Basis both = stern * rock;
                return new Transform3D(both, _root - both * _root + lift + Vector3.Down * down_);
            }
            if (whole)
            {
                // One end fills, the other rises until the ship stands upright; there it waits a moment, and then it slides down.
                Vector3 high = bowUp ? ahead : -ahead;
                Basis stand = new Basis(high.Cross(Vector3.Up), 1.38f * Mathf.SmoothStep(0.9f, 6.4f, t)) * rock;
                Vector3 about = _root - high * length * 0.10f;
                return new Transform3D(stand, about - stand * about + lift + Vector3.Down * (0.10f * length * Mathf.SmoothStep(1, 6, t) + 1.5f * Mathf.Pow(Math.Max(0, t - 7.2f), 2)));
            }
            bool up = (part == 1) == bowUp; // the half that stands on end
            Vector3 outward = part == 1 ? ahead : -ahead;
            float rise = (up ? steep : flat_) * Mathf.SmoothStep(1.1f, up ? 5.4f : 4.2f, t), under = shallow ? sinks * Mathf.SmoothStep(0.8f, 5.5f, t)
                : 0.35f * Math.Max(0, t - 0.8f) + (up ? 1.0f : 1.6f) * Mathf.Pow(Math.Max(0, t - (up ? 4.6f * late : 2.6f)), 1.7f);
            Basis turn = new Basis(outward.Cross(Vector3.Up), rise) * rock;
            Vector3 away = outward * 1.5f * k * Mathf.SmoothStep(1.1f, 4, t);
            return new Transform3D(turn, joint - turn * joint + lift + away + Vector3.Down * under);
        };
        if (shallow) _carry = afloat;
        return shallow ? 7 * k : 13.5f * k;
    }

    // ---- Aircraft ----

    private float Crash()
    {
        (_pile, _reach) = (0, 1);
        Vector3 speed = _scene.Speed;
        float side = _dice.NextSingle() < 0.5f ? -1 : 1, wind = Any(0.6f, 1.1f) * side;
        // The lost aircraft flies on, turns into a spiral and goes down faster and faster.
        Vector3 At(float time)
        {
            if (_scene.Slow) return speed * time + Vector3.Down * 9 * time * time; // a large one falls where the rules have it: see World.FallsHard
            float turn = wind * time * time * 0.55f;
            Vector3 way = speed.Rotated(Vector3.Up, turn * 0.6f) * time * 0.86f, across = Flat(speed) == Vector3.Zero ? Vector3.Right : Flat(speed).Rotated(Vector3.Up, turn + 1.57f * side);
            return way + across * Math.Min(3.5f, time * time * 1.6f) + Vector3.Down * (1.2f * time * time + 2.0f * time * time * time);
        }
        Basis Lean(float time)
        {
            Basis frame = _scene.Stands.Basis.Orthonormalized();
            Vector3 nose = frame.Z, across = frame.X;
            if (_scene.Slow) return new Basis(Vector3.Up, time * 0.25f) * new Basis(across, Math.Min(0.5f, time * 0.28f)) * new Basis(nose, 0.35f * Mathf.Sin(time * 1.3f));
            return new Basis(Vector3.Up, wind * time * time * 0.55f) * new Basis(across, Math.Min(0.85f, time * 0.55f)) * new Basis(nose, side * (time * 1.1f + time * time * 1.5f));
        }
        _carry = (_, time) => { Basis turn = Lean(time); return new Transform3D(turn, _root + At(time) - turn * _root); };
        float hit = 0;
        for (; hit < 7; hit += Step) { Vector3 at = _root + At(hit); if (at.Y - 0.4f <= Math.Max(_scene.Ground(at.X, at.Z), _scene.Level)) break; }
        Bang = Math.Max(hit, 0.02f);
        // One wing or a rotor is gone before.
        int first = Enumerable.Range(0, _bodies.Length).MaxBy(n => _model.Pieces[n].Kind == Piece.Spinner ? 100 + n : Math.Abs(_model.Pieces[n].Middle.X) - (_model.Pieces[n].Middle.X * side < 0 ? 3 : 0));
        Vector3 fast = (At(Bang) - At(Bang - 0.05f)) / 0.05f;
        for (int n = 0; n < _bodies.Length; n++)
        {
            Body body = _bodies[n];
            body.Carrier = 0;
            if (n == first && _bodies.Length > 2) { (body.Release, body.Kick, body.KickSpin) = (0.04f, Vector3.Up * Any(2, 6) + Around(3), Around(7)); continue; }
            body.Release = Bang + Any(0, 0.05f);
            Vector3 flat = Flat(fast);
            // It ploughs on: forward, and up again a little.
            body.Kick = flat * Math.Min(17, (fast with { Y = 0 }).Length() * 0.62f + 2) * Any(0.35f, 1) + Vector3.Up * Any(1, _scene.Slow ? 3 : 8) * Light(body) + Around(_scene.Slow ? 2 : 3.2f);
            body.KickSpin = Around(_scene.Slow ? 0.8f : 5) * Light(body);
        }
        return Math.Min(14, Bang + 5);
    }

    // ---- Falling ----

    private float GroundUnder(float x, float z)
    {
        float ground = _scene.Ground(x, z);
        if (_pile <= 0) return ground;
        // Rubble piles up: whatever lands late lies on top.
        float dx = (x - _root.X) / _reach, dz = (z - _root.Z) / _reach, off = 1 - dx * dx - dz * dz;
        return off <= 0 ? ground : ground + _pile * off * _landed / _bodies.Length;
    }

    private void Run(float most, int steps)
    {
        for (_steps = 0; _steps < steps; _steps++)
        {
            float time = _steps * Step;
            bool all = true;
            for (int n = 0; n < _bodies.Length; n++)
            {
                Body body = _bodies[n];
                if (!body.Free)
                {
                    if (body.Carrier >= 0 && _carry != null)
                    {
                        Transform3D now = _carry(body.Carrier, time);
                        (Vector3 place, Quaternion turn) = (now * body.First, now.Basis.GetRotationQuaternion());
                        if (_steps > 0) (body.Speed, body.Spin) = ((place - body.Place) / Step, TurnOf(body.Turn, turn) / Step);
                        (body.Place, body.Turn) = (place, turn);
                        // A chimney or a tower breaks where it hits the ground.
                        if (_scene.How is Ruin.Fold or Ruin.Topple or Ruin.Burst && time > 0.5f && body.Release > time && (Lowest(body) < GroundUnder(body.Place.X, body.Place.Z) && (_scene.How != Ruin.Fold || body.Turn.GetAngle() > 0.75f) || time > most * 0.55f)) body.Release = time;
                        if (_scene.How is not (Ruin.Wound or Ruin.Vehicle)) all = false;
                    }
                    if (time >= body.Release)
                    {
                        body.Free = true;
                        // What hits the ground has the speed of the whole, not that of a wing tip that whirls around.
                        body.Speed = (_scene.How == Ruin.Crash && time >= Bang ? Vector3.Zero : body.Speed.LimitLength(40)) + body.Kick;
                        body.Spin = body.Spin.LimitLength(6) + body.KickSpin;
                    }
                    else if (body.Release < float.MaxValue) all = false;
                }
                if (body.Free && !body.Still) { Fall(body, time); all = false; }
                (_places[n][_steps], _turns[n][_steps]) = (body.Place, body.Turn);
            }
            if (all && _steps > 20) { _steps++; break; }
        }
        Lasts = Math.Max(0.2f, (_steps - 1) * Step);
        Top = _bodies.Max(b => 2 * b.Place.Y - Lowest(b));
    }

    private static Vector3 TurnOf(Quaternion from, Quaternion to)
    {
        Quaternion turn = to * from.Inverse();
        if (turn.W < 0) turn = -turn;
        var axis = new Vector3(turn.X, turn.Y, turn.Z);
        float half = axis.Length();
        return half < 1e-5f ? Vector3.Zero : axis / half * 2 * Mathf.Atan2(half, turn.W);
    }

    private static float Lowest(Body body)
    {
        Basis box = new Basis(body.Turn) * body.Frame;
        return body.Place.Y - Math.Abs(box.X.Y) * body.Half.X - Math.Abs(box.Y.Y) * body.Half.Y - Math.Abs(box.Z.Y) * body.Half.Z;
    }

    /// <summary>One step of a free piece: a box that hits the ground with its corners.</summary>
    private void Fall(Body body, float time)
    {
        bool wet = body.Place.Y < _scene.Level;
        if (wet && !body.Wet) { body.Wet = true; if (_scene.How != Ruin.Wound || body.Speed.Y < -2) Landings.Add(new Landing(time, body.Place with { Y = _scene.Level }, body.Half.Length(), -body.Speed.Y, true)); }
        body.Speed.Y -= (wet ? 0.35f : 1) * _pull * Step;
        if (wet) { body.Speed *= Mathf.Exp(-2.4f * Step); body.Spin *= Mathf.Exp(-1.8f * Step); }
        body.Spin = body.Spin.LimitLength(16);
        body.Place += body.Speed * Step;
        float turned = body.Spin.Length() * Step;
        if (turned > 1e-5f) body.Turn = (new Quaternion(body.Spin.Normalized(), turned) * body.Turn).Normalized();

        Basis box = new Basis(body.Turn) * body.Frame;
        Vector3 half = body.Half;
        // How hard it is to turn around each side of the box, for a weight of 1.
        var ease = new Vector3(3 / (half.Y * half.Y + half.Z * half.Z), 3 / (half.X * half.X + half.Z * half.Z), 3 / (half.X * half.X + half.Y * half.Y));
        Vector3 Ease(Vector3 v) => box.X * (box.X.Dot(v) * ease.X) + box.Y * (box.Y.Dot(v) * ease.Y) + box.Z * (box.Z.Dot(v) * ease.Z);
        float deepest = 0;
        int touching = 0;
        for (int corner = 0; corner < 8; corner++)
        {
            Vector3 arm = box.X * ((corner & 1) == 0 ? -half.X : half.X) + box.Y * ((corner & 2) == 0 ? -half.Y : half.Y) + box.Z * ((corner & 4) == 0 ? -half.Z : half.Z), at = body.Place + arm;
            float under = GroundUnder(at.X, at.Z) - body.Into - at.Y;
            if (under <= 0) continue;
            touching++;
            deepest = Math.Max(deepest, under);
            Vector3 up = Vector3.Up, moves = body.Speed + body.Spin.Cross(arm);
            float into = moves.Y;
            if (into >= 0) continue;
            if (!body.Landed)
            {
                body.Landed = true;
                _landed++;
                if (into < -2) Landings.Add(new Landing(time, at, half.Length(), -into, wet));
            }
            float bounce = into < -3 ? 0.18f : 0, push = -(1 + bounce) * into / (1 + up.Dot(Ease(arm.Cross(up)).Cross(arm)));
            Vector3 slide = moves with { Y = 0 };
            float slides = slide.Length();
            Vector3 rub = Vector3.Zero;
            if (slides > 0.01f)
            {
                Vector3 way = slide / slides;
                rub = -way * Math.Min(0.55f * push, slides / (1 + way.Dot(Ease(arm.Cross(way)).Cross(arm))));
            }
            Vector3 blow = up * push + rub;
            body.Speed += blow;
            body.Spin += Ease(arm.Cross(blow));
        }
        if (touching > 0 && body.Into < body.Crumbles) { body.Into += Step * (0.6f + 1.6f * body.Crumbles); body.Rest = 0; }
        if (deepest > 0) body.Place.Y += Math.Min(deepest, 0.25f) * 0.5f;
        if (touching > 0) { body.Spin *= 0.97f; body.Speed *= 0.99f; }
        bool slow = touching > 1 && body.Into >= body.Crumbles && body.Speed.LengthSquared() < 0.12f && body.Spin.LengthSquared() < 0.10f;
        body.Rest = slow ? body.Rest + Step : 0;
        if (body.Rest > 0.2f || body.Place.Y < _scene.Level - 14) body.Still = true;
    }

    // ---- The picture ----

    /// <summary>Where the middle of a piece is after a time, in the world.</summary>
    public Vector3 PlaceOf(int body, float time) => _places[body][Math.Clamp((int)(time / Step), 0, _steps - 1)];

    /// <summary>The body of a wreck, or its largest piece: smoke comes from there.</summary>
    public int Heart => _heart ??= _model.Pieces.Select((p, n) => (p, n)).MaxBy(p => p.p.Area + (p.p.Kind == Piece.Hull ? 1000 : 0)).n;
    private int? _heart;

    /// <summary>
    /// For each piece two rows: its place on the model with its size, and how it has turned. The last row has the pose of the
    /// moving parts, how long everything takes, and the middle of each piece.
    /// </summary>
    public byte[] ToPicture()
    {
        if (_scene.How == Ruin.Vehicle && Array.FindIndex(_model.Pieces, p => p.Kind == Piece.Hull) is > 0 and var hull)
            (_bodies[0], _bodies[hull], _places[0], _places[hull], _turns[0], _turns[hull]) = (_bodies[hull], _bodies[0], _places[hull], _places[0], _turns[hull], _turns[0]);
        var bytes = new byte[Keys * Rows * 4 * 2];
        Transform3D back = _scene.Stands.AffineInverse();
        Quaternion stands = _scene.Stands.Basis.GetRotationQuaternion(), undo = stands.Inverse();
        for (int n = 0; n < _bodies.Length; n++)
        {
            Quaternion last = Quaternion.Identity;
            for (int key = 0; key < Keys; key++)
            {
                float at = key * (_steps - 1f) / (Keys - 1);
                int step = Math.Min((int)at, _steps - 1), next = Math.Min(step + 1, _steps - 1);
                Vector3 place = back * _places[n][step].Lerp(_places[n][next], at - step);
                Quaternion turn = undo * _turns[n][step].Slerp(_turns[n][next], at - step) * stands;
                if (turn.Dot(last) < 0) turn = -turn; // the shorter way from one moment to the next
                last = turn;
                // The small parts of a vehicle do not lie around for long, or nobody would find his units between them.
                bool litter = _scene.How is Ruin.Vehicle or Ruin.Crash && _model.Pieces[n].Kind is not (Piece.Hull or Piece.Turret) && _bodies[n].Free && _model.Pieces[n].Half.Length() < 1.6f;
                Put(key, n * 2, place.X, place.Y, place.Z, _gone.Contains(n) ? 0 : litter ? Mathf.SmoothStep(1, 0.75f, key / (Keys - 1f)) : 1);
                Put(key, n * 2 + 1, turn.X, turn.Y, turn.Z, turn.W);
            }
            Vector3 middle = _scene.Turned(_model.Pieces[n].Part, _model.Pieces[n].Middle);
            Put(n + 2, Rows - 1, middle.X, middle.Y, middle.Z, 0);
        }
        Put(0, Rows - 1, _scene.Pose.R, _scene.Pose.G, _scene.Pose.B, _scene.Pose.A);
        Put(1, Rows - 1, Lasts, 0, 0, 0);
        foreach (Quaternion[] turns in _turns) System.Buffers.ArrayPool<Quaternion>.Shared.Return(turns);
        _turns = []; // only the picture needs them
        return bytes;

        void Put(int column, int row, float a, float b, float c, float d)
        {
            Span<Half> picture = System.Runtime.InteropServices.MemoryMarshal.Cast<byte, Half>(bytes.AsSpan());
            int at = (row * Keys + column) * 4;
            (picture[at], picture[at + 1], picture[at + 2], picture[at + 3]) = ((Half)a, (Half)b, (Half)c, (Half)d);
        }
    }
}
