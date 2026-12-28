using Godot;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

// A small railway where a map has flat land between two villages, and a cable car where it has mountains over the water.
public sealed partial class LifePlan
{
    /// <param name="Wagons">What the engine pulls.</param>
    public sealed record Railway(LifeWay Way, LifeKind[] Wagons, Color Dye);

    /// <summary>A cable from one height to another.</summary>
    /// <param name="Masts">Where it hangs: the foot of each mast, and how large the mast is.</param>
    public sealed record Ropeway((Vector3 Foot, float Size)[] Masts, float Length);

    public Railway? Rails { get; private set; }
    public Ropeway? Rope { get; private set; }

    private void LayRails()
    {
        if (Style.Wagons is not { } wagons) return;
        // Flat, dry, away from the bases and not through a village.
        var price = new byte[_map.Cells];
        var trees = new HashSet<int>(_land.Things.Where(t => t.Size > 0.45f && t.Name is not "stone").SelectMany(t => { int c = CellAt(t.X, t.Z); return (int[])[c, c - 1, c + 1, c - _map.Width, c + _map.Width]; })); // no text
        var bushes = new HashSet<int>(_land.Things.Select(t => CellAt(t.X, t.Z)));
        for (int c = 0; c < _map.Cells; c++)
        {
            if (_onFoot[c] <= 0 || _taken[c] || trees.Contains(c) || KindOf(c) == "forest" || _map.Ground[c] < 3500) continue;
            Vector2 at = Flat(c);
            if (IsForWar(at, 22)) continue;
            int x = c % _map.Width, y = c / _map.Width;
            bool free = x > 7 && y > 7 && x < _map.Wide - 8 && y < _map.High - 8;
            for (int d = 1; d <= 5 && free && x > 7 && y > 7; d++) foreach (int n in (ReadOnlySpan<int>)[c - d, c + d, c - d * _map.Width, c + d * _map.Width, c + d * (_map.Width + 1), c - d * (_map.Width + 1), c + d * (_map.Width - 1), c - d * (_map.Width - 1)]) if (_map.IsBlocked(n) || _map.HouseAt(n) >= 0) free = false;
            if (!free) continue;
            float slope = Math.Max(Math.Abs(_map.Ground[c + 1] - _map.Ground[c - 1]), Math.Abs(_map.Ground[c + _map.Width] - _map.Ground[c - _map.Width])) / 4000f;
            price[c] = LifeSearch.Price(1 + 22 * slope + (IsRoad(c) ? 2.5f : 0) + (bushes.Contains(c) ? 8 : bushes.Contains(c - 1) || bushes.Contains(c + 1) || bushes.Contains(c - _map.Width) || bushes.Contains(c + _map.Width) ? 3 : 0));
        }
        List<int>? best = null;
        float most = 0;
        foreach (Village v in Villages.Where(v => v.Homes.Length > 1).OrderByDescending(v => v.Homes.Length).Take(7))
        {
            int start = CellsAround(v.Middle, v.Reach + 26).Where(c => price[c] > 0).DefaultIfEmpty(-1).MinBy(c => c < 0 ? 0 : Flat(c).DistanceTo(new Vector2(v.Middle.X, v.Middle.Z)));
            if (start < 0) continue;
            _search.Spread(start, price, 260, 1100);
            foreach (Village other in Villages)
            {
                if (other == v) continue;
                foreach (int c in CellsAround(other.Middle, other.Reach + 26))
                {
                    float far = _search.CostOf(c);
                    if (far > 1e6f) continue;
                    float worth = far - Math.Max(0, far - 560) * 2 + 8 * other.Homes.Length;
                    if (far > 220 && worth > most) (most, best) = (worth, _search.WayTo(c));
                }
            }
        }
        if (best == null) // no other village is near: to the end of the line, where they dig
            foreach (Village v in Villages.OrderByDescending(v => v.Homes.Length).Take(7))
            {
                int start = CellsAround(v.Middle, v.Reach + 40).Where(c => price[c] > 0).DefaultIfEmpty(-1).MinBy(c => c < 0 ? 0 : Flat(c).DistanceTo(new Vector2(v.Middle.X, v.Middle.Z)));
                if (start < 0) continue;
                _search.Spread(start, price, 260, 480);
                int end = _search.Reached[^1];
                if (_search.CostOf(end) > Math.Max(240, most)) (most, best) = (_search.CostOf(end), _search.WayTo(end));
            }
        if (best == null) return;
        // Trains turn slowly: the line is drawn through few points and rounded again and again.
        var line = new List<Vector2>();
        for (int n = 0; n < best.Count - 6; n += 9) line.Add(Flat(best[n]));
        line.Add(Flat(best[^1]));
        for (int round = 0; round < 5; round++) for (int n = 1; n < line.Count - 1; n++) line[n] = (line[n - 1] + 2 * line[n] + line[n + 1]) / 4;
        line = LifeWay.Soft(line, 3);
        var heights = line.Select(p => _land.HeightAt(p.X, p.Y)).ToArray();
        for (int round = 0; round < 6; round++) for (int n = 1; n < heights.Length - 1; n++) heights[n] = Math.Max((heights[n - 1] + 2 * heights[n] + heights[n + 1]) / 4, _land.HeightAt(line[n].X, line[n].Y));
        // No bump of the ground comes through between two points or under one of the rails.
        for (int n = 0; n < heights.Length - 1; n++)
        {
            Vector2 along = (line[n + 1] - line[n]).Normalized(), side = new Vector2(along.Y, -along.X) * 1.1f;
            float missing = 0;
            for (float s = 0; s <= 1; s += 0.125f)
                for (int across = -1; across <= 1; across++)
                {
                    Vector2 at = line[n].Lerp(line[n + 1], s) + side * across;
                    missing = Math.Max(missing, _land.HeightAt(at.X, at.Y) - Mathf.Lerp(heights[n], heights[n + 1], s));
                }
            heights[n] += missing;
            heights[n + 1] += missing;
        }
        var way = new LifeWay([.. line.Select((p, n) => new Vector3(p.X, heights[n], p.Y))], 5, 5);
        foreach (Vector2 p in line) Take(p, 1);
        Rails = new Railway(way, wagons, One(Style.Cloth));
    }

    private void HangRope()
    {
        if (!Style.Ropeway) return;
        (float Worth, Vector2 A, Vector2 B) best = default;
        for (int n = 0; n < 30000; n++)
        {
            Village v = One(Villages);
            Vector2 a = new Vector2(v.Middle.X, v.Middle.Z) + new Vector2(Any(-1, 1), Any(-1, 1)) * (v.Reach + 45);
            float way = Any(0, Mathf.Tau), far = Any(130, 330);
            Vector2 b = a + new Vector2(Mathf.Sin(way), Mathf.Cos(way)) * far;
            if (!Holds(a, false) || !Holds(b, true)) continue;
            float ha = _land.HeightAt(a.X, a.Y), hb = _land.HeightAt(b.X, b.Y);
            float wet = 0, over = 0;
            for (float s = 0.05f; s < 1; s += 0.05f)
            {
                Vector2 p = a.Lerp(b, s);
                float ground = _land.HeightAt(p.X, p.Y), rope = Mathf.Lerp(ha, hb, s) + 11 - Sag(far) * 4 * s * (1 - s);
                if (ground < 2) wet++;
                if (rope - ground < 6) over++;
            }
            float worth = Math.Abs(hb - ha) * 3 + wet * 6 + far * 0.05f - over * 40;
            if (worth > best.Worth) best = (worth, a, b);
        }
        if (best.Worth < 40) return;
        Vector3 from = Stand(best.A), to = Stand(best.B);
        Rope = new Ropeway([(from, 0.95f), (to, 0.95f)], from.DistanceTo(to));
        foreach (Vector2 end in (ReadOnlySpan<Vector2>)[best.A, best.B]) Take(end, 3);

        // The upper end may stand where nobody can walk to: that is what a cable car is for.
        bool Holds(Vector2 at, bool high)
        {
            if (at.X < 12 || at.Y < 12 || at.X > _land.MapWide - 12 || at.Y > _land.MapHigh - 12 || IsForWar(at, 35)) return false;
            int c = CellAt(at.X, at.Y);
            return (_onFoot[c] > 0 || high && _map.HouseAt(c) < 0 && _map.Ground[c] > 9000) && !IsRoad(c) && !_taken[c] && _land.NormalAt(at.X, at.Y, 3).Y > 0.95f;
        }
    }

    /// <summary>How far the cable hangs down in its middle.</summary>
    public static float Sag(float length) => length * 0.022f;
}
