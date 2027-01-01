using Godot;

namespace TidebreakWars.Game;

// How a building is hit and falls: docs/hits-buildings.md. It holds its breath, goes down from the side of the blow to the other, and
// leaves corners, columns and a heap.
public sealed partial class Collapse
{
    private const int Sectors = 4, Sinking = 100, Standing = 200, Rising = 300, Hanging = 400; // numbers of carriers, above those of the masts
    private float _settled = 2;     // when what stays has leaned as far as it will, in s

    /// <summary>Where a building that still stands is open: smoke and fire come from there. In the world, the largest hole first.</summary>
    public List<Vector3> Open { get; } = [];
    /// <summary>For tests: where the pieces were that are gone.</summary>
    internal List<Vector3> Holes { get; private set; } = [];
    /// <summary>What is left of it, for the fire in its holes.</summary>
    public Hull.Top? Left { get; private set; }
    /// <summary>When the building begins to go down, and when all of it has: before the first one it only trembles. In s.</summary>
    public (float From, float To) Falls { get; private set; }

    /// <summary>For tests: whether a piece has come off or is about to.</summary>
    internal bool IsOff(int piece) => _gone.Contains(piece) || _bodies[piece].Release < float.MaxValue;

    private float Fold()
    {
        bool burst = _scene.How == Ruin.Burst;
        float high = _size.Y, wide = Math.Max(_size.X, _size.Z), size = Math.Clamp(wide / 22, 0.3f, 1.15f);
        (_pile, _reach) = (Math.Clamp(0.13f * high, 0.3f, 1.7f), wide * 0.55f);
        if (high > 9) _pull = 8.2f;
        // Walls do not lie on the ground whole: what is thick crumbles, or a ruin would be as high as the house.
        foreach (Body body in _bodies) body.Crumbles = Math.Clamp((Math.Min(body.Half.X, Math.Min(body.Half.Y, body.Half.Z)) - 0.35f) * 1.35f, 0, 0.30f * high);
        Vector3 blow = Flat(_root - _scene.Hit), middle = _root + Vector3.Up * high * 0.25f;
        if (blow == Vector3.Zero) blow = Vector3.Forward;
        float breath = burst ? 0.12f : 0.22f + 0.32f * size, each = burst ? 0 : 0.46f * size;
        float[] begins = [.. Enumerable.Range(0, Sectors).Select(n => breath + n * each + Any(0, 0.12f))];
        float Along(Vector3 at) => Math.Clamp(0.5f + (at - _root).Dot(blow) / wide, 0, 0.999f);
        Falls = (breath, begins[^1] + 1.2f);
        Func<int, float, Transform3D> stays = Remain(blow, at => begins[(int)(Along(at) * Sectors)], Falls.To + 0.7f, burst ? 0.28f : 0.62f);

        for (int n = 0; n < _bodies.Length; n++)
        {
            Body body = _bodies[n];
            if (body.Stays) continue;
            CutModel.Cut cut = _model.Pieces[n];
            Vector3 flat = Flat(body.First - middle), looks = Flat(body.Frame * cut.Out);
            int sector = (int)(Along(body.First) * Sectors);
            float start = begins[sector], low = (body.First.Y - _root.Y) / Math.Max(high, 1);
            if (burst)
            {
                body.Release = breath + Any(0, 0.14f);
                body.Kick = (flat * Any(4, 11) + Vector3.Up * Any(4, 13) * (0.4f + low)) * Light(body);
                body.KickSpin = Around(5) * Light(body);
                continue;
            }
            if (cut.Kind is Piece.Tower or Piece.Mast) continue; // below
            // The upper storeys sink as a whole into those that give way under them, and break up on the way.
            body.Carrier = Sinking + sector;
            body.Release = start + (low < 0.3f ? Any(0, 0.25f) : 0.35f + 0.95f * low + Any(0, 0.5f));
            if (looks == Vector3.Zero) looks = flat;
            switch (cut.Kind)
            {
                case Piece.Roof or Piece.Frame:
                    (body.Kick, body.KickSpin) = (-flat * Any(0, 1.2f), Vector3.Up.Cross(-flat) * Any(0.1f, 0.6f) + Around(0.25f));
                    break;
                case Piece.Turret or Piece.Spinner when body.Half.Length() < 4.5f: // a gate or a crane is as heavy as a wall
                    (body.Kick, body.KickSpin) = (Vector3.Up * Any(3, 8) + flat * Any(1, 4) + Around(1.5f), Around(2.6f));
                    break;
                default:
                    // A wall tips over its foot. What stands high also gets a push.
                    (body.Kick, body.KickSpin) = (looks * Any(1.4f, 3.6f) * (0.6f + low) + Around(0.6f), Vector3.Up.Cross(looks) * Any(0.8f, 1.9f) + Around(0.4f));
                    break;
            }
            // Where it was hit some of it flies off first: that is the blow.
            if (cut.Kind is Piece.Wall or Piece.Roof && Along(body.First) < 0.45f && low > 0.3f && _dice.NextSingle() < 0.42f)
                (body.Release, body.Kick, body.KickSpin) = (breath * 0.55f + Any(0, 0.12f), (-blow * Any(3, 8) + flat * Any(2, 5) + Vector3.Up * Any(5, 12)) * Light(body), Around(4) * Light(body));
        }
        // Chimneys and masts topple, and the crane of a dock falls into the harbour.
        Func<int, float, Transform3D> masts = Masts(1, breath + 0.25f);
        Vector3 axis = Vector3.Up.Cross(-blow);
        _carry = (carrier, time) =>
        {
            if (carrier >= Standing) return stays(carrier, time);
            if (carrier < Sinking) return masts(carrier, time);
            int sector = carrier - Sinking;
            float since = time - begins[sector];
            if (since <= 0) return new Transform3D(Basis.Identity, new Vector3(Mathf.Sin(time * 47 + sector), 0, Mathf.Sin(time * 39 + sector * 2)) * 0.09f * Math.Min(1, time / breath)); // it trembles
            // It leans towards what has gone before it.
            Vector3 foot = _root + blow * ((sector + 0.5f) / Sectors - 0.5f) * wide;
            var turn = new Basis(axis, Math.Min(0.62f, (0.15f + 0.07f * sector) * since * since));
            return new Transform3D(turn, foot - turn * foot + Vector3.Down * Math.Min(high, 3.3f * since * since));
        };
        return burst ? 7 : 7 + begins[^1];
    }

    /// <summary>
    /// What stays of a building: some corners of its walls and columns of its frame, bent, and the heap that comes up where the rest goes down.
    /// It chooses them, and tells where they are at any time.
    /// </summary>
    /// <param name="begins">When a place begins to fall.</param>
    /// <param name="share">How many of the walls at the ground.</param>
    private Func<int, float, Transform3D> Remain(Vector3 blow, Func<Vector3, float> begins, float settled, float share)
    {
        _settled = settled;
        float high = _size.Y, heap = 0;
        var leans = new Dictionary<int, (Vector3 Foot, Vector3 Axis, float Angle, float Sink, float Begin)>();
        bool Low(Body body) => body.First.Y - body.Half.Y - _root.Y < 0.10f * high + 0.6f;
        int[] walls = [.. Enumerable.Range(0, _bodies.Length).Where(n => _model.Pieces[n].Kind == Piece.Wall && Low(_bodies[n]))];
        // Corners stand best, and those on the far side of the blow.
        float Stands(int n)
        {
            Vector3 at = _model.Pieces[n].Middle - _model.Box.GetCenter();
            return Math.Abs(at.X) / Math.Max(1, _model.Box.Size.X) + Math.Abs(at.Z) / Math.Max(1, _model.Box.Size.Z) + 0.35f * (_bodies[n].First - _root).Dot(blow) / Math.Max(1, Math.Max(_size.X, _size.Z)) + Any(0, 0.22f) + (_bodies[n].Half.Y > 1.1f ? 0.15f : 0);
        }
        var standing = walls.OrderByDescending(Stands).Take((int)MathF.Ceiling(walls.Length * share)).ToHashSet();
        // The plates that the building stands on lie there as before.
        foreach (int n in walls) if (_bodies[n].Half.Y < 0.55f) standing.Add(n);
        // On the ones that stand best the next storey stands too, so that the ruin has gables and corners and one knows whose it was.
        var upon = new Dictionary<int, int>();
        foreach (int foot in walls.Where(standing.Contains).OrderByDescending(Stands).Take((int)MathF.Ceiling(walls.Length * share * 0.55f)))
            foreach (int n in Enumerable.Range(0, _bodies.Length).Where(n => _model.Pieces[n].Kind == Piece.Wall && !Low(_bodies[n]) && !upon.ContainsKey(n)))
            {
                Body over = _bodies[n], under = _bodies[foot];
                float gap = over.First.Y - over.Half.Y - under.First.Y - under.Half.Y;
                if (Math.Abs(gap) > 0.12f * high || new Vector2(over.First.X - under.First.X, over.First.Z - under.First.Z).Length() > 0.8f * Math.Max(1, Math.Max(under.Half.X, under.Half.Z))) continue;
                upon[n] = foot;
                break;
            }
        // Chimneys of several pieces leave their stumps.
        var stumps = Enumerable.Range(0, _bodies.Length).Where(n => _model.Pieces[n].Group >= 0).GroupBy(n => _model.Pieces[n].Group).Where(g => g.Count() > 1).Select(g => g.MinBy(n => _bodies[n].First.Y)).Where(n => Low(_bodies[n])).ToHashSet();
        for (int n = 0; n < _bodies.Length; n++)
        {
            Body body = _bodies[n];
            Piece kind = _model.Pieces[n].Kind;
            if (upon.TryGetValue(n, out int stands)) { (body.Stays, body.Carrier) = (true, Standing + stands); continue; }
            if (kind == Piece.Rubble) { (body.Stays, body.Carrier, heap) = (true, Rising, 2 * body.Half.Y + 0.4f); continue; }
            bool frame = kind == Piece.Frame;
            if (frame) body.Crumbles = Math.Max(body.Crumbles, 1.5f * Math.Min(body.Half.X, Math.Min(body.Half.Y, body.Half.Z))); // columns and floors lie flat in the end
            if (!(frame ? Low(body) && _dice.NextSingle() < 0.72f : standing.Contains(n) || stumps.Contains(n))) continue;
            Vector3 flat = Flat(body.First - _root), to = (flat * (frame ? -0.6f : _dice.NextSingle() < 0.5f ? -1 : 1) - blow * 0.4f + Around(0.4f)) with { Y = 0 };
            if (to.LengthSquared() < 0.01f) to = Vector3.Right;
            (body.Stays, body.Carrier) = (true, Standing + n);
            leans[Standing + n] = (body.First + Vector3.Down * body.Half.Y, Vector3.Up.Cross(to.Normalized()), body.Half.Y < 0.55f ? 0 : frame ? Any(0.05f, 0.24f) : Any(0.02f, 0.17f), frame ? Any(0, 0.22f) * body.Half.Y : 0, begins(body.First) + Any(0.2f, 0.6f));
        }
        float from = begins(_scene.Hit) + 0.3f;
        return (carrier, time) =>
        {
            if (carrier == Rising) return new Transform3D(Basis.Identity, Vector3.Down * heap * (1 - Mathf.SmoothStep(from, settled, time)));
            (Vector3 foot, Vector3 axis, float angle, float sink, float begin) = leans[carrier];
            float since = Math.Max(0, time - begin), part = 1 - Mathf.Exp(-since * 2.6f) * (1 + 0.35f * Mathf.Sin(since * 8)); // it swings a little and stands
            if (since == 0) part = 0;
            var turn = new Basis(axis, angle * part);
            return new Transform3D(turn, foot - turn * foot + Vector3.Down * sink * Math.Min(1, since));
        };
    }

    // How much of the upper walls and of the roof is gone in each of the three states.
    private static readonly float[] Lost = [0, 0.16f, 0.38f, 0.64f];

    /// <summary>It still stands, but not all of it: a bite out of its roof and its walls that grows with each state, with the frame in it.</summary>
    private float Wound()
    {
        float high = _size.Y;
        _pile = 0;
        // The hole lies where the shots come from and where one sees it: players look from the south.
        Vector3 to = (Flat(_scene.Hit - _root) + Vector3.Back * 0.75f) with { Y = 0 };
        to = to.LengthSquared() < 0.01f ? Vector3.Back : to.Normalized();
        Vector3 bite = _root + new Vector3(to.X * _size.X, 0, to.Z * _size.Z) * (high > 0.6f * Math.Max(_size.X, _size.Z) ? 0.20f : 0.36f) + Vector3.Up * 0.92f * high; // of a tall one it takes the crown
        HashSet<int> carries = Carries();
        int[] order = [.. Enumerable.Range(0, _bodies.Length).Where(n => _model.Pieces[n].Kind is Piece.Wall or Piece.Roof && !carries.Contains(n) && _bodies[n].First.Y - _root.Y > (high < 7 ? 0.12f : 0.27f) * high)
            .OrderBy(n => _bodies[n].First.DistanceTo(bite) + 0.09f * _size.Length() * (((n * 7919 + _scene.Seed) % 100) / 100f))];
        float all = order.Sum(n => _model.Pieces[n].Area), sum = 0;
        int before = 0, now = 0;
        for (int n = 0; n < order.Length - 1; n++)
        {
            if (sum < Lost[_scene.Harm - 1] * all) before = n + 1;
            if (sum < Lost[_scene.Harm] * all) now = n + 1;
            sum += _model.Pieces[order[n]].Area;
        }
        if (_scene.Harm < 2) before = 0;
        for (int n = 0; n < now; n++)
        {
            Body body = _bodies[order[n]];
            if (Open.Count < 6 && Open.All(o => o.DistanceTo(body.First) > 0.16f * _size.Length())) Open.Add(body.First.Lerp(_root + Vector3.Up * body.First.Y - Vector3.Up * _root.Y, 0.2f) + Vector3.Down * 0.10f * high);
            if (n < before) { _gone.Add(order[n]); continue; } // these fell the first time
            Vector3 flat = Flat(body.First - _root);
            body.Release = Any(0.02f, 0.35f) + 0.4f * (n - before) / Math.Max(1, now - before);
            (body.Kick, body.KickSpin) = ((flat + to * 0.7f) * Any(2.2f, 4.8f) + Vector3.Up * Any(1, 5) * Light(body), Vector3.Up.Cross(flat) * Any(1, 3) + Around(1));
            body.Crumbles = Math.Clamp(Math.Min(body.Half.X, Math.Min(body.Half.Y, body.Half.Z)) - 0.35f, 0, 1.6f);
        }
        List<(int Piece, bool First)> alone = LeftAlone(order, before, now);
        // A chimney carries no fire, but where the tower is the building itself it does.
        HashSet<int> broad = [.. _model.Pieces.Where(c => c.Kind == Piece.Tower).GroupBy(c => c.Group).Where(g => Math.Min(g.Max(c => c.Middle.X + c.Half.X) - g.Min(c => c.Middle.X - c.Half.X), g.Max(c => c.Middle.Z + c.Half.Z) - g.Min(c => c.Middle.Z - c.Half.Z)) > 0.45f * Math.Min(_model.Box.Size.X, _model.Box.Size.Z)).Select(g => g.Key)];
        Left = _model.Seen.Of(n => _model.Pieces[n] is { Part: 0 } cut && (cut.Kind != Piece.Tower || broad.Contains(cut.Group)) && cut.Kind is not (Piece.Mast or Piece.Spinner or Piece.Rubble) && Array.IndexOf(order, n, 0, now) < 0 && !alone.Exists(a => a.Piece == n), _scene.Stands.Basis.Scale.X);
        // The fire stands on what is left beside the hole, and not in the air where the piece has been.
        Holes = [.. Open];
        if (Left != null) for (int n = 0; n < Open.Count; n++) if (_scene.Stands.AffineInverse() * Open[n] is var at && !Left.Holds(at)) Open[n] = _scene.Stands * Left.Near(at, 0.5f);
        // At last every second chimney breaks off, the nearest one to the hole first.
        if (_scene.Harm > 2)
            foreach (var group in Enumerable.Range(0, _bodies.Length).Where(n => _model.Pieces[n].Group >= 0).GroupBy(n => _model.Pieces[n].Group).OrderBy(g => _bodies[g.First()].First.DistanceTo(bite)).Where((_, n) => n % 2 == 0))
                foreach (int n in group.OrderBy(n => _bodies[n].First.Y).Skip(group.Count() > 1 ? 1 : 0))
                {
                    Body body = _bodies[n];
                    Vector3 flat = Flat(body.First - _root + to * 2);
                    (body.Release, body.Kick, body.KickSpin) = (0.25f + Any(0, 0.1f), flat * Any(2, 3.5f), Vector3.Up.Cross(flat) * Any(0.7f, 1.2f));
                }
        // What hung on it hangs into the hole.
        var hangs = new Dictionary<int, (Vector3 Hinge, Vector3 Axis, float Angle)>();
        for (int n = now; n < Math.Min(order.Length, now + _scene.Harm + 1); n++)
        {
            Body body = _bodies[order[n]];
            Vector3 way = Flat(bite - body.First);
            if (way == Vector3.Zero) continue;
            body.Carrier = Hanging + n;
            hangs[Hanging + n] = (body.First - way * Math.Min(body.Half.X, body.Half.Z), Vector3.Up.Cross(way), _model.Pieces[order[n]].Kind == Piece.Roof ? Any(0.16f, 0.42f) : Any(0.05f, 0.13f));
        }
        for (int n = 0; n < _bodies.Length; n++) if (_model.Pieces[n].Kind == Piece.Rubble) _gone.Add(n);
        Func<int, float, Transform3D>? masts = _scene.Harm > 1 ? Masts(_scene.Harm > 2 ? 0.22f : 0.08f, 0.1f) : null;
        // What stood on a piece that is gone comes down too.
        foreach ((int n, bool first) in alone)
        {
            if (first) { _gone.Add(n); continue; }
            Body body = _bodies[n];
            Vector3 flat = Flat(body.First - _root);
            (body.Carrier, body.Release, body.Kick, body.KickSpin) = (-1, 0.45f + Any(0, 0.2f), (flat + to) * Any(0.8f, 2), Vector3.Up.Cross(flat + to) * Any(0.5f, 1.4f));
        }
        _carry = (carrier, time) =>
        {
            if (carrier < Sinking) return masts?.Invoke(carrier, time) ?? Transform3D.Identity;
            (Vector3 hinge, Vector3 axis, float angle) = hangs[carrier];
            float since = Math.Max(0, time - 0.25f);
            var turn = new Basis(axis, since == 0 ? 0 : angle * (1 - Mathf.Exp(-since * 3) * Mathf.Cos(since * 7)));
            return new Transform3D(turn, hinge - turn * hinge);
        };
        return 4;
    }
}
