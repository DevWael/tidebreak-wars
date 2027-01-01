using Godot;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

/// <summary>What lies on the ground of a base. The numbers are those of ground_home.gdshaderinc.</summary>
public enum HomeLine : byte { None, Wheels, Path, Ditch }

/// <summary>
/// The ground on which a player builds: worn ways between the places where buildings usually stand, ditches, and small things that lie about. Only for the eye:
/// what stands here goes when somebody builds or drives there (land.gdshader and Scenery.MakeRoom), and nothing of it is as high as a man, but for what lies at the rim.
/// </summary>
public sealed partial class LandPlan
{
    /// <summary>One point for each cell, for ground_home.gdshaderinc. r: how much it is home. g and b: the way to the nearest line, 128 + 8 x m. a: 64 x HomeLine + how strong it is.</summary>
    public byte[] BaseGround { get; private set; } = [];

    /// <summary>Development only, --bare-home: the bases as they were, to compare.</summary>
    private static readonly bool _bareHome = OS.GetCmdlineUserArgs().Contains("--bare-home");

    private readonly record struct Stretch(Vector2 From, Vector2 To, HomeLine Kind, float Strong);
    private Random _luck = new(1);
    private float Some(float from, float to) => from + (to - from) * _luck.NextSingle();

    /// <summary>All the other steps are done, and none of their luck is used up here: the land outside stays as it was.</summary>
    private void Homely()
    {
        if (_bareHome) return;
        _luck = new Random(_land.Id.Aggregate(53, (sum, letter) => unchecked(sum * 31 + letter)));
        HomeStyle style = HomeStyle.Of(_land.Id);
        BaseGround = new byte[_wide * _high * 4];
        (Vector2 At, float Reach)[] bases = [.. _plan.Starts.Select(s => (new Vector2(s.Land[0], s.Land[1]) / 1000, BaseOf(s)))];
        bool green = style.Number is 0 or 6 or 9 or 11 or 12; // GREEN in ground_home.gdshaderinc: there more of it would grow over yards and beaches
        Parallel.For(0, _high, z =>
        {
            for (int c = z * _wide; c < (z + 1) * _wide; c++)
            {
                // Three quarters of it lie everywhere, more here and less there: with less, the land between the bases was blurred and bare beside them, and one saw where a base ends.
                float into = -999; // asked for each cell of the map, so it makes nothing
                foreach ((Vector2 at, float reach) in bases) into = Math.Max(into, reach - (at - Middle(c)).Length());
                float around = green && !IsGreen(_kind[c]) ? 0.42f : Math.Clamp(0.74f + 0.22f * Landscape.Noise(Middle(c).X, Middle(c).Y, 90, 86), 0.5f, 0.85f), much = around + (1 - around) * Mathf.SmoothStep(-26, 8, into);
                if (_kind[c] is "road" && !(into > -20 && Broad(c))) much = Math.Max(style.Number == 12 ? EndOfRoad(c) : 0, Mathf.SmoothStep(-22, 40, into + 9 * Landscape.Noise(Middle(c).X, Middle(c).Y, 13, 85))); // a road loses itself among the wheel ways
                else if (_kind[c] is "wall" or "block" or "house" or "ruin") much = 0;
                BaseGround[c * 4] = (byte)(much * 255);
                if (Paint[c * 4] < 16) Paint[c * 4 + 1] = (byte)(255 * Mathf.SmoothStep(-4, 6, into)); // for Undergrowth: nobody sows in a base
            }
        });
        if (OS.GetCmdlineUserArgs().Contains("--home-kinds")) foreach (StartPlace start in _plan.Starts.Take(1)) // development only: what the rules call the ground there
        {
            var middle = new Vector2(start.Land[0], start.Land[1]) / 1000;
            for (float z = -100; z <= 100; z += 8) GD.Print(string.Concat(Enumerable.Range(-13, 27).Select(x => _kind[At(middle.X + x * 8, middle.Y + z)].PadRight(7)[..7])));
        }
        foreach (StartPlace start in _plan.Starts)
        {
            var mine = new List<Stretch>();
            Lead(start, style, mine);
            Lay(mine);
            Strew(start, style, mine);
        }
    }

    /// <summary>1 where a road ends on open land, and 0 where it goes on, if only into a yard. In the snow such an end was round and blunt: snow has blown over it.</summary>
    private float EndOfRoad(int cell)
    {
        const int Far = 11; // cells
        int x = cell % _wide, z = cell / _wide, sumX = 0, sumZ = 0, count = 0;
        for (int dz = -Far; dz <= Far; dz++)
            for (int dx = -Far; dx <= Far; dx++)
            {
                if (dx * dx + dz * dz > Far * Far) continue;
                int px = x + dx, pz = z + dz;
                if (px < 0 || pz < 0 || px >= _wide || pz >= _high) return 0; // the edge of the map is no end
                if (_kind[pz * _wide + px] is not ("road" or "block" or "wall" or "house" or "gate" or "bridge")) continue;
                (sumX, sumZ, count) = (sumX + dx, sumZ + dz, count + 1);
            }
        return Mathf.SmoothStep(0.16f, 0.42f, new Vector2(sumX, sumZ).Length() / Math.Max(count, 1) / Far);
    }

    /// <summary>A yard as wide as this is ground to build on, and no way.</summary>
    private bool Broad(int cell)
    {
        int many = 0;
        for (int n = 0; n < 16; n++) if (_kind[At(Middle(cell) + Vector2.FromAngle(n * Mathf.Tau / 16) * 9)] == "road") many++;
        return many >= 8;
    }

    private readonly List<Vector3> _fires = [];
    /// <summary>Where fire shows in the ground of a base: Battle.Home.cs gives it light and steam.</summary>
    public IReadOnlyList<Vector3> Fires => _fires;

    // ---- Ways ----

    /// <summary>Worn ways lead from the middle to where one goes: the harbour, the front, the nearest vents, the neighbour and the road. Between them lie pieces of older ones.</summary>
    private void Lead(StartPlace start, HomeStyle style, List<Stretch> into)
    {
        Vector2 middle = new Vector2(start.Land[0], start.Land[1]) / 1000;
        float reach = BaseOf(start), first = Some(0, Mathf.Tau);
        const int many = 6;
        var spots = new Vector2[many];
        for (int n = 0; n < many; n++) spots[n] = middle + Vector2.FromAngle(first + (n + Some(-0.22f, 0.22f)) * Mathf.Tau / many) * reach * Some(0.26f, 0.72f);
        var ends = new List<Vector2>();
        Aim(new Vector2(start.Harbour[0], start.Harbour[1]) / 1000);
        Aim(new Vector2(start.Front[0], start.Front[1]) / 1000);
        foreach (Vector2 vent in _plan.Vents.SelectMany(v => v.Places).SelectMany(v => v).Select(v => new Vector2(v[0], v[1]) / 1000).OrderBy(v => (v - middle).LengthSquared()).Take(3)) Aim(vent);
        foreach (Vector2 other in _plan.Starts.Where(s => s != start).Select(s => new Vector2(s.Land[0], s.Land[1]) / 1000).OrderBy(s => (s - middle).LengthSquared()).Take(1)) Aim(other);
        if (Enumerable.Range(0, 48).Select(n => At(middle + Vector2.FromAngle(n * Mathf.Tau / 48) * reach * 0.8f)).Where(c => _road[c] is > 0 and < 55).OrderBy(c => _road[c]).Take(1).ToArray() is [int beside]) Aim(Middle(_way[beside]));
        var ways = new List<Vector2[]>();
        foreach (Vector2 end in ends.Take(4))
        {
            // The first two begin at the edge of the yard, the others leave one of them on the way: a star from one point is a drawing and no way.
            Vector2 way = end - middle, begin = middle + way.Normalized().Rotated(Some(-0.6f, 0.6f)) * 15;
            if (ways.Count >= 2) begin = ways.SelectMany(w => w).Where(p => (p - middle).Length() is > 20 and < 52).OrderBy(p => (p - end).LengthSquared()).FirstOrDefault(begin);
            Vector2 on = end - begin, side = on.Orthogonal() * (Chance2() ? 0.55f : -0.55f);
            var line = new Vector2[13];
            for (int k = 0; k < line.Length; k++) line[k] = begin.CubicInterpolate(end, begin - on - side, end + on - side, k / 12f);
            ways.Add(line);
            float strong = ways.Count == 1 ? 1 : ways.Count == 2 ? 0.8f : 0.5f;
            Curve(begin - on - side, begin, end, end + on - side, HomeLine.Wheels, strong, ends: true);
        }

        bool Chance2() => _luck.NextSingle() < 0.5f;
        // A piece of a way around.
        int from = _luck.Next(many);
        foreach (int n in (int[])[from])
            Curve(spots[(n + many - 1) % many], spots[n % many], spots[(n + 1) % many], spots[(n + 2) % many], HomeLine.Wheels, 0.5f, true, true);

        void Aim(Vector2 at)
        {
            Vector2 way = at - middle;
            if (way.Length() < 14 || ends.Any(e => Math.Abs((e - middle).AngleTo(way)) < 0.5f)) return; // two side by side are one
            ends.Add(middle + way.Normalized() * Math.Min(way.Length(), reach * Some(1.25f, 1.5f)));
        }
        int before = _fires.Count;
        for (int n = 0; style.Fire && n < 60 && _fires.Count - before < 3; n++)
        {
            // Where the ground has torn open: short, crooked, and never on a way.
            Vector2 at = middle + Vector2.FromAngle(Some(0, Mathf.Tau)) * reach * Some(0.42f, 1.0f), way = Vector2.FromAngle(first + 1.1f + Some(-0.4f, 0.4f));
            if (_fires.Any(f => new Vector2(f.X - at.X, f.Z - at.Y).Length() < 26) || into.Any(l => l.Kind == HomeLine.Wheels && (Geometry2D.GetClosestPointToSegment(at, l.From, l.To) - at).Length() < 11) || !(_kind[At(at)] == "packed" || IsGreen(_kind[At(at)])) || _ground[At(at)] < Dry + 0.4f) continue;
            int parts = _luck.Next(3, 9);
            Vector2 last = at - way * parts * 1.3f;
            for (int k = 0; k < parts; k++)
            {
                Vector2 next = last + way * 2.6f + way.Orthogonal() * Some(-1.9f, 1.9f);
                Straight(last, next, HomeLine.Path, k == 0 || k == parts - 1 ? 0.3f : Some(0.45f, 0.8f));
                last = next;
            }
            _fires.Add(new Vector3(at.X, _land.HeightAt(at.X, at.Y), at.Y));
        }
        for (int n = 0; n < many && !style.Fire; n++)
        {
            // Short cuts on foot.
            Vector2 a = spots[n], b = spots[(n + 2) % many];
            if (n % 2 == 1) Curve(a - (b - a).Orthogonal() * 0.4f, a, b, b - (b - a).Orthogonal() * 0.4f, HomeLine.Path, 0.8f);
        }
        var dug = new List<Vector2>();
        for (int n = 0; n < style.Ditches; n++)
        {
            // It winds past the middle to the marsh, and smaller ones run into it.
            Vector2 along = Vector2.FromAngle(first + n * 2.1f + Some(-0.3f, 0.3f)), side = along.Orthogonal(), at = middle + side * reach * Some(0.42f, 0.62f);
            var bed = new List<Vector2>();
            float swing = Some(7, 12), turn = Some(0, 6), wave = Some(46, 64);
            for (float u = -0.95f * reach; u <= 1.35f * reach; u += 3) bed.Add(at + along * u + side * swing * 2.2f * (Landscape.Noise(u, turn * 100, wave, 86) + 0.35f * Landscape.Noise(u, turn * 100, wave * 0.37f, 87)) * Mathf.SmoothStep(0, 0.6f, Math.Abs(u) / reach + 0.35f));
            int last_ = bed.Count - 1;
            for (int k = 1; k < bed.Count; k++)
            {
                if (dug.Any(d => (d - bed[k]).Length() < 9)) { last_ = k; Straight(bed[k - 1], dug.MinBy(d => (d - bed[k]).LengthSquared()), HomeLine.Ditch, Math.Min(1, 0.15f + 0.05f * k)); break; } // it runs into the other one
                Straight(bed[k - 1], bed[k], HomeLine.Ditch, Math.Min(1, 0.15f + 0.05f * k));
            }
            bed.RemoveRange(last_, bed.Count - last_);
            dug.AddRange(bed);
            if (bed.Count < 8) continue;
            for (int k = 0; k < 3; k++)
            {
                int into_ = (int)(bed.Count * (0.25f + 0.25f * k + Some(-0.07f, 0.07f)));
                Vector2 last = bed[into_], way = (side * (k % 2 == 0 ? 1 : -1) - along * Some(0.5f, 1.3f)).Normalized();
                int parts = (int)Some(5, 12);
                for (int m = 0; m < parts; m++)
                {
                    way = way.Rotated(Some(-0.22f, 0.22f));
                    Vector2 next = last + way * 3;
                    if ((next - middle).Length() < 20 || dug.Any(d => (d - next).Length() < 5 && m > 1)) break;
                    Straight(last, next, HomeLine.Ditch, 0.62f - 0.48f * m / parts);
                    last = next;
                }
            }
        }

        void Curve(Vector2 before, Vector2 from, Vector2 to, Vector2 after, HomeLine kind, float strong, bool begins = false, bool ends = false)
        {
            int steps = Math.Max(3, (int)((to - from).Length() / 3.5f));
            Vector2 last = Wander(from);
            for (int n = 1; n <= steps; n++)
            {
                Vector2 next = Wander(from.CubicInterpolate(to, before, after, n / (float)steps));
                float part = n / (float)steps; // where nothing goes on, a way fades
                Straight(last, next, kind, strong * (begins ? Mathf.SmoothStep(0, 0.45f, part) : 1) * (ends ? Mathf.SmoothStep(1.05f, 0.55f, part) : 1));
                last = next;
            }
        }

        static Vector2 Wander(Vector2 at) => at + new Vector2(Landscape.Noise(at.X, at.Y, 31, 81), Landscape.Noise(at.X, at.Y, 31, 82)) * 3.6f + new Vector2(Landscape.Noise(at.X, at.Y, 11, 83), Landscape.Noise(at.X, at.Y, 11, 84)) * 0.7f;

        void Straight(Vector2 from, Vector2 to, HomeLine kind, float strong) => into.Add(new Stretch(from, to, kind, strong));
    }

    /// <summary>For each cell near a line the way to it. A wheel way goes before a ditch, and both before a path.</summary>
    private void Lay(List<Stretch> lines, bool afar = false)
    {
        const float far = 7;
        var best = new Dictionary<int, float>();
        foreach (Stretch one in lines.OrderBy(l => l.Kind == HomeLine.Path ? 2 : l.Kind == HomeLine.Ditch ? 1 : 0))
        {
            Vector2 low = one.From.Min(one.To) - Vector2.One * far, high = one.From.Max(one.To) + Vector2.One * far;
            for (float z = low.Y; z <= high.Y; z += Cell)
                for (float x = low.X; x <= high.X; x += Cell)
                {
                    int c = At(x, z);
                    Vector2 at = Middle(c), near = Geometry2D.GetClosestPointToSegment(at, one.From, one.To);
                    // What is worn or dug lies on dry and fairly level ground.
                    if (_ground[c] < Dry - 0.1f || _kind[c] == "road" && !Broad(c) || afar && (BaseGround[c * 4 + 3] > 0 || _plot[c] > 0 || IsWood(_kind[c]))) continue;
                    float d = (near - at).Length() + (one.Kind == HomeLine.Wheels ? 0 : 2.2f);
                    if (d > far || best.TryGetValue(c, out float had) && had <= d) continue;
                    best[c] = d;
                    (BaseGround[c * 4 + 1], BaseGround[c * 4 + 2]) = (Byte(near.X - at.X), Byte(near.Y - at.Y));
                    BaseGround[c * 4 + 3] = (byte)((int)one.Kind * 64 + (int)(63 * one.Strong * (afar ? 1 : Mathf.SmoothStep(60, 20, ToBase(at)))));
                }
        }

        static byte Byte(float m) => (byte)Math.Clamp(128 + Mathf.RoundToInt(m * 8), 1, 255);
    }

    // ---- Small things ----

    private void Strew(StartPlace start, HomeStyle style, List<Stretch> lines)
    {
        Vector2 middle = new Vector2(start.Land[0], start.Land[1]) / 1000;
        float reach = BaseOf(start) + 14;
        var stands = new List<(Vector2 At, float Room)>();
        foreach (HomeStyle.Lies what in style.Things)
        {
            int want = (int)(what.Many * reach * reach / 11_000), set = 0;
            for (int n = 0; n < want * 14 && set < want; n++)
            {
                Vector2 at = middle + Vector2.FromAngle(Some(0, Mathf.Tau)) * reach * Mathf.Sqrt(Some(0, 1));
                float from = (at - middle).Length();
                // The middle, where the first buildings and tanks stand, is free. What is large lies at the rim.
                if (from < Math.Max(33, what.Rim * reach) || Landscape.Noise(at.X, at.Y, what.Group, 91 + what.Shape.Length) < what.Loose || !Fits(at, what.Room, what.Low)) continue;
                int together = 1 + (int)Some(0, what.Together);
                for (int k = 0; k < together; k++)
                {
                    Vector2 one = k == 0 ? at : at + Vector2.FromAngle(Some(0, Mathf.Tau)) * what.Room * Some(1.6f, 3.4f);
                    if (k > 0 && (!Fits(one, what.Room, what.Low) || (one - middle).Length() < 33)) continue;
                    float size = Some(what.Small, what.Large) * (k == 0 ? 1 : 0.72f), turn = Some(0, Mathf.Tau);
                    stands.Add((one, what.Room));
                    if (Flora.IsPlant(what.Shape)) Trees.Add(new Landscape.Thing(what.Shape, one.X, one.Y, size, turn, 0.1f));
                    else Things.Add(new Put(what.Shape, one.X, _land.HeightAt(one.X, one.Y) - what.Sink * size, one.Y, turn, size, Some(0.86f, 1.10f) * what.Shade, 0, false));
                    set++;
                }
            }
        }

        bool Fits(Vector2 at, float room, float low)
        {
            int c = At(at);
            if (!Inside(at) || _road[c] < 2 + room / Cell && !Broad(c) || _ground[c] < low || !(IsGreen(_kind[c]) || _kind[c] is "packed" or "sand" or "dune" or "gravel" or "salt")) return false;
            if (_taken[c] && !_kept[c]) return false; // something of the land outside
            float high = _land.HeightAt(at.X, at.Y);
            for (int way = 0; way < 6; way++) { Vector2 off = at + Vector2.FromAngle(way * Mathf.Tau / 6) * Math.Max(1.2f, room); if (Math.Abs(_land.HeightAt(off.X, off.Y) - high) > 0.55f + 0.12f * room) return false; }
            foreach ((Vector2 other, float wide) in stands) if ((other - at).LengthSquared() < (wide + room) * (wide + room)) return false;
            foreach (Stretch line in lines) if ((Geometry2D.GetClosestPointToSegment(at, line.From, line.To) - at).LengthSquared() < (room + 2.0f) * (room + 2.0f)) return false;
            foreach (int[] vent in _plan.Vents.SelectMany(v => v.Places).SelectMany(p => p)) if ((new Vector2(vent[0], vent[1]) / 1000 - at).LengthSquared() < 13 * 13) return false;
            return true;
        }
    }
}
