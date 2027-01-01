using Godot;

namespace TidebreakWars.Game;

/// <summary>
/// A model seen from straight above: how high its top is at each place. So a flame can stand on what burns and not beside it in the air. It comes from the
/// pieces of <see cref="CutModel"/>, beside the drawing, and by one rule for all: no model has a number for it. What is thinner than a cell, such as an aerial, is not there.
/// </summary>
public sealed class Hull
{
    private const int Most = 60; // cells along the longer side
    private const float Around = 0.5f; // m: so far around a place its height is looked at, so that no flame stands on a rail or on the tip of a mast

    private readonly float _cell;
    private readonly Vector2 _corner;
    private readonly int _wide, _deep;
    private readonly List<(float Top, int Piece)>?[] _tops;

    public Hull(Aabb box, IReadOnlyList<Vector3> points, IEnumerable<(int A, int B, int C, int Piece)> triangles)
    {
        _cell = Math.Max(0.2f, Math.Max(box.Size.X, box.Size.Z) / Most);
        _corner = new Vector2(box.Position.X, box.Position.Z);
        (_wide, _deep) = ((int)(box.Size.X / _cell) + 1, (int)(box.Size.Z / _cell) + 1);
        _tops = new List<(float, int)>?[_wide * _deep];
        foreach ((int a, int b, int c, int piece) in triangles) Lay(points[a], points[b], points[c], piece);
    }

    private void Lay(Vector3 a, Vector3 b, Vector3 c, int piece)
    {
        Vector2 o = new(a.X, a.Z), u = new Vector2(b.X, b.Z) - o, v = new Vector2(c.X, c.Z) - o;
        float whole = u.Cross(v);
        if (Math.Abs(whole) < 1e-6f) return;
        int Left(float at, float from) => Math.Max(0, Mathf.CeilToInt((at - from) / _cell - 0.5f));
        for (int z = Left(Math.Min(a.Z, Math.Min(b.Z, c.Z)), _corner.Y); z < _deep && _corner.Y + (z + 0.5f) * _cell <= Math.Max(a.Z, Math.Max(b.Z, c.Z)); z++)
            for (int x = Left(Math.Min(a.X, Math.Min(b.X, c.X)), _corner.X); x < _wide && _corner.X + (x + 0.5f) * _cell <= Math.Max(a.X, Math.Max(b.X, c.X)); x++)
            {
                Vector2 w = _corner + new Vector2(x + 0.5f, z + 0.5f) * _cell - o;
                float s = w.Cross(v) / whole, t = u.Cross(w) / whole;
                if (s < 0 || t < 0 || s + t > 1) continue;
                float top = a.Y + s * (b.Y - a.Y) + t * (c.Y - a.Y);
                List<(float Top, int Piece)> cell = _tops[x + z * _wide] ??= [];
                int known = cell.FindIndex(k => k.Piece == piece);
                if (known < 0) cell.Add((top, piece)); else if (cell[known].Top < top) cell[known] = (top, piece);
            }
    }

    /// <summary>The top of some of its pieces.</summary>
    /// <param name="scale">How much larger the model is drawn than it is in its file.</param>
    /// <returns>Nothing when they have no top that is wide enough to burn.</returns>
    public Top? Of(Func<int, bool> counts, float scale = 1)
    {
        var high = new float[_tops.Length];
        for (int n = 0; n < high.Length; n++)
        {
            high[n] = float.NaN;
            if (_tops[n] is { } cell) foreach ((float top, int piece) in cell) if (counts(piece) && !(high[n] >= top)) high[n] = top;
        }
        // The place is as high as the lower part of what is around it, and where most of that is air there is none.
        int reach = Math.Clamp(Mathf.RoundToInt(Around / scale / _cell), 1, 4);
        var flat = new float[high.Length];
        var some = new List<float>();
        int solid = 0;
        for (int n = 0; n < flat.Length; n++)
        {
            some.Clear();
            int all = 0;
            for (int z = n / _wide - reach; z <= n / _wide + reach; z++)
                for (int x = n % _wide - reach; x <= n % _wide + reach; x++)
                {
                    all++;
                    if (x >= 0 && z >= 0 && x < _wide && z < _deep && high[x + z * _wide] is var it && !float.IsNaN(it)) some.Add(it);
                }
            flat[n] = float.NaN;
            if (some.Count * 10 < all * 6 || float.IsNaN(high[n])) continue;
            some.Sort();
            flat[n] = Math.Min(high[n], some[some.Count * 4 / 10]);
            solid++;
        }
        if (solid < 3) return null;
        // And for each place the nearest one that has a top.
        var near = new int[flat.Length];
        Array.Fill(near, -1);
        var next = new Queue<int>();
        for (int n = 0; n < flat.Length; n++) if (!float.IsNaN(flat[n])) { near[n] = n; next.Enqueue(n); }
        while (next.TryDequeue(out int n))
            foreach ((int x, int z) in (ReadOnlySpan<(int, int)>)[(n % _wide - 1, n / _wide), (n % _wide + 1, n / _wide), (n % _wide, n / _wide - 1), (n % _wide, n / _wide + 1)])
                if (x >= 0 && z >= 0 && x < _wide && z < _deep && near[x + z * _wide] < 0) { near[x + z * _wide] = near[n]; next.Enqueue(x + z * _wide); }
        return new Top(this, flat, near);
    }

    /// <summary>A top on which something can stand, in m of the model.</summary>
    public sealed class Top
    {
        private readonly Hull _hull;
        private readonly float[] _flat;
        private readonly int[] _near;
        internal Top(Hull hull, float[] flat, int[] near) => (_hull, _flat, _near) = (hull, flat, near);

        private int CellAt(Vector3 at) => Math.Clamp((int)((at.X - _hull._corner.X) / _hull._cell), 0, _hull._wide - 1) + Math.Clamp((int)((at.Z - _hull._corner.Y) / _hull._cell), 0, _hull._deep - 1) * _hull._wide;

        /// <summary>The height there, or nothing where there is only air.</summary>
        public float? HeightAt(Vector3 at) => at.X >= _hull._corner.X && at.Z >= _hull._corner.Y && at.X < _hull._corner.X + _hull._wide * _hull._cell && at.Z < _hull._corner.Y + _hull._deep * _hull._cell && _flat[CellAt(at)] is var y && !float.IsNaN(y) ? y : null;

        /// <summary>The nearest place on the top, sideways and down: for a hole in a wall that lies high over the ground. To go down counts a little less than to go aside.</summary>
        /// <param name="over">It may lie so much higher.</param>
        public Vector3 Near(Vector3 at, float over)
        {
            Vector3 best = On(at);
            float least = float.MaxValue;
            for (int n = 0; n < _flat.Length; n++)
            {
                if (float.IsNaN(_flat[n]) || _flat[n] > at.Y + over) continue;
                var here = new Vector3(_hull._corner.X + (n % _hull._wide + 0.5f) * _hull._cell, _flat[n], _hull._corner.Y + (n / _hull._wide + 0.5f) * _hull._cell);
                float far = new Vector2(here.X - at.X, here.Z - at.Z).Length() + 0.75f * Math.Abs(here.Y - at.Y);
                if (far < least) (least, best) = (far, here);
            }
            return best;
        }

        /// <summary>Whether it still stands around a place as high as that: then fire there burns inside of it, and comes out of its hole.</summary>
        public bool Holds(Vector3 at)
        {
            const float around = 0.5f;
            for (int n = 0; n < 9; n++)
                if (HeightAt(at + new Vector3(n % 3 - 1, 0, n / 3 - 1) * around) is { } y && y > at.Y - 0.3f && y < at.Y + 0.8f) return true; // what is far above, such as a crane or the roof of a hall, stands over air
            return false;
        }

        /// <summary>The same place on the top, or the nearest one that has a top.</summary>
        public Vector3 On(Vector3 at)
        {
            int cell = CellAt(at), near = _near[cell];
            if (near == cell && HeightAt(at) is { } y) return at with { Y = y };
            return new Vector3(_hull._corner.X + (near % _hull._wide + 0.5f) * _hull._cell, _flat[near], _hull._corner.Y + (near / _hull._wide + 0.5f) * _hull._cell);
        }
    }
}

/// <summary>Where the fire of one thing stands: on its hull, or on its turret where that is above it.</summary>
/// <param name="Where">How it stands, with its size.</param>
/// <param name="Turns">Brings a place to the turret as it lies in the file.</param>
/// <param name="Most">Not higher than this over the place that burns, nor deeper below it, in m: a fire in a wall stands neither on the roof above it nor at the foot of the tower.</param>
public readonly record struct Pyre(Hull.Top Hull, Transform3D Where, Hull.Top? Turret = null, Transform3D Turns = default, float Most = 1000)
{
    /// <param name="heart">Where it goes when there is nothing to stand on at about its height: the middle of the fire.</param>
    public Vector3 On(Vector3 place, Vector3? heart = null)
    {
        Vector3 at = Where.AffineInverse() * place, on = Hull.On(at);
        if (Turret is { } turret && turret.HeightAt(Turns * on) is { } high && high > on.Y) on.Y = high;
        Vector3 seat = Where * on;
        return Math.Abs(seat.Y - place.Y) > Most ? heart ?? place : seat;
    }
}
