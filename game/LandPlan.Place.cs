using Godot;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

/// <summary>
/// One small place on each coast that a player remembers: a labyrinth of stones, a warm spring, a pond full of lotus. A large map has it up to three times, so
/// that everybody comes by. Only for the eye: it lies on open, level ground away from bases, ways, vents and forts, and everybody drives over it.
/// ground_place.gdshaderinc paints it, and here stands what is around it. See docs/land-two.md.
/// </summary>
public sealed partial class LandPlan
{
    /// <param name="Turn">In radians.</param>
    /// <param name="Wide">From its middle to its rim, in m.</param>
    public readonly record struct Remembered(Vector2 At, float Turn, float Wide);
    private readonly List<Remembered> _places = [];
    public IReadOnlyList<Remembered> Places => _places;

    /// <summary>Steam rises here, without fire: the warm spring of Ember Island.</summary>
    public IReadOnlyList<Vector3> Springs { get; private set; } = [];

    /// <summary>How deep the bushes of Groups and Edges stand in the ground, in m. By this number Planting knows them: each is drawn in its simplest shape and without a shadow, or they would add a third to the triangles of a calm base.</summary>
    public const float Bush = 0.11f;

    private static readonly bool _noPlaces = OS.GetCmdlineUserArgs().Contains("--no-places"); // development only, to compare

    /// <summary>The one that reaches into this square, or nothing.</summary>
    public Remembered? PlaceNear(float x, float z, float side)
    {
        foreach (Remembered place in _places) if (Math.Max(Math.Abs(place.At.X - x), Math.Abs(place.At.Y - z)) < side / 2 + place.Wide * 1.6f) return place;
        return null;
    }

    /// <summary>Between the bases too the tracks lead somewhere: wheels go from each vent to the nearest road or to the next vent, and feet from a remembered place to where people live and drive.</summary>
    private void Trodden()
    {
        if (_bareHome) return;
        Vector2[] vents = [.. _plan.Vents.SelectMany(v => v.Places).SelectMany(p => p).Select(p => new Vector2(p[0], p[1]) / 1000)];
        var all = new List<Stretch>();
        foreach (Vector2 vent in vents)
        {
            if (Road(vent, 90) is { } road) Lead(vent, road, HomeLine.Wheels, 0.75f, 7);
            else if (vents.Where(v => (v - vent).Length() is > 30 and < 190).OrderBy(v => (v - vent).LengthSquared()).Select(v => (Vector2?)v).FirstOrDefault() is { } next) Lead(vent, next, HomeLine.Wheels, 0.6f, 7);
        }
        if (HomeStyle.Of(_land.Id).Number != 2) foreach (Remembered place in _places) // on Ember a trodden line is a crack with fire in it, and that pointed at the spring like an arrow
        {
            Vector2? to = Road(place.At, 110) ?? vents.OrderBy(v => (v - place.At).LengthSquared()).Select(v => (Vector2?)v).FirstOrDefault(v => (v!.Value - place.At).Length() < 170);
            if (to is { } there) Lead(place.At, there, HomeLine.Path, 0.9f, place.Wide * 1.1f);
        }
        Lay(all, afar: true);

        Vector2? Road(Vector2 from, float far) => _road[At(from)] * Cell is var d && d > 12 && d < far && _road[At(from)] < 60 ? Middle(_way[At(from)]) : null;

        void Lead(Vector2 from, Vector2 to, HomeLine kind, float strong, float begin)
        {
            Vector2 on = to - from, side = on.Orthogonal() * Some(0.10f, 0.22f) * (_luck.Next(2) == 0 ? 1 : -1);
            int steps = Math.Max(3, (int)(on.Length() / 3.5f));
            Vector2 last = from;
            float high = _ground[At(from)];
            for (int n = 1; n <= steps; n++)
            {
                float s = n / (float)steps;
                Vector2 next = from + on * s + side * 4 * s * (1 - s) + new Vector2(Landscape.Noise(from.X + on.X * s, from.Y + on.Y * s, 31, 81), Landscape.Noise(from.X + on.X * s, from.Y + on.Y * s, 31, 82)) * 3.6f * Math.Min(1, 6 * (1 - s));
                int c = At(next);
                if (_kind[c] is "house" or "wall" or "block" or "ruin" || Math.Abs(_ground[c] - high) > 1.5f) return; // nobody drives up a cliff or through a wall
                high = _ground[c];
                if ((next - from).Length() > begin) all.Add(new Stretch(last, next, kind, strong * (0.82f + 0.18f * Mathf.Sin(s * 9))));
                last = next;
            }
        }
    }

    /// <summary>Bushes stand in groups where water gathers: at the foot of a slope and in hollows, never on a way, and lower than a tank. The Strait of Malacca is full already.</summary>
    private void Groups(int coast)
    {
        if (_bareHome || coast is 6 or 12) return;
        var set = new List<Vector2>();
        int want = (int)(_land.MapWide * _land.MapHigh / (coast is 7 or 8 or 10 ? 20_000f : 15_000f));
        for (int n = 0; n < want * 60 && set.Count < want; n++)
        {
            Vector2 at = new(Some(12, _land.MapWide - 12), Some(12, _land.MapHigh - 12));
            int c = At(at);
            if (_taken[c] || _kept[c] || _plot[c] > 0 || _road[c] < 4 || _ground[c] < Dry + 0.3f || !IsGreen(_kind[c]) || ToBase(at) < 8) continue;
            float around = 0;
            for (int k = 0; k < 6; k++) around += _ground[At(at + Vector2.FromAngle(k * Mathf.Tau / 6) * 13)] / 6;
            if (around - _ground[c] < 0.22f || set.Any(s => (s - at).LengthSquared() < 34 * 34)) continue;
            set.Add(at);
            int many = _luck.Next(3, 8);
            for (int k = 0; k < many; k++)
            {
                Vector2 one = at + Vector2.FromAngle(Some(0, Mathf.Tau)) * Some(0.5f, 6.5f);
                int there = At(one);
                if (_taken[there] || _plot[there] > 0 || _road[there] < 2 || _ground[there] < Dry + 0.2f || !IsGreen(_kind[there])) continue;
                Trees.Add(new Landscape.Thing("shrub", one.X, one.Y, Some(0.45f, 0.95f), Some(0, 6), Bush));
            }
        }
    }

    /// <summary>Where a meadow ends, at a beach, a way or a field, bushes stand in a row along the edge, here a few and there none: from above their shade draws the edge.</summary>
    private void Edges(int coast)
    {
        if (_bareHome || coast == 6) return;
        bool dry = coast is 7 or 8 or 10 or 12 or 2;
        var set = new List<Vector2>();
        int want = (int)(_land.MapWide * _land.MapHigh / (dry ? 11_000f : 7_800f));
        for (int n = 0; n < want * 40 && set.Count < want; n++)
        {
            Vector2 at = new(Some(10, _land.MapWide - 10), Some(10, _land.MapHigh - 10));
            if (!Grows(at) || ToBase(at) < 6) continue;
            // Which way the other ground lies.
            Vector2 out_ = default;
            for (int k = 0; k < 8; k++)
            {
                Vector2 to = Vector2.FromAngle(k * Mathf.Tau / 8);
                int there = At(at + to * 5);
                if (!IsGreen(_kind[there]) && !IsWood(_kind[there]) || _plot[there] > 0 || _ground[there] < Dry) out_ += to;
            }
            if (out_.Length() < 1.6f || set.Any(s => (s - at).LengthSquared() < 20 * 20)) continue;
            set.Add(at);
            Vector2 along = out_.Orthogonal().Normalized();
            int many = _luck.Next(3, 8);
            for (int k = 0; k < many; k++)
            {
                Vector2 one = at + along * (k - many / 2f) * Some(1.5f, 2.3f) + new Vector2(Some(-0.9f, 0.9f), Some(-0.9f, 0.9f));
                if (Grows(one)) Trees.Add(new Landscape.Thing("shrub", one.X, one.Y, Some(0.38f, 0.85f), Some(0, 6), Bush));
            }
        }

        bool Grows(Vector2 at) => At(at) is var c && !_taken[c] && !_kept[c] && _plot[c] == 0 && _road[c] >= 2 && _ground[c] > Dry + 0.25f && IsGreen(_kind[c]);
    }

    /// <summary>Under single trees and at the edge of a wood the grass is thin, and leaves and roots lie there: ground_worn.gdshaderinc and Undergrowth read it in the third number of Paint.</summary>
    private void Shade()
    {
        if (_bareHome) return;
        foreach (Landscape.Thing tree in _land.Things.Concat(Trees))
        {
            float reach = tree.Size * (tree.Name switch { "lone" => 5.2f, "jungle" or "pine" or "larch" => 4.4f, "orchard" => 2.8f, "palm" => 2.6f, _ => 0 });
            if (tree.Sink == Bush) reach = 1.2f + tree.Size * 1.4f; // it throws no shadow, so its shade is painted
            if (reach < 1.5f) continue;
            for (float z = -reach; z <= reach; z += Cell)
                for (float x = -reach; x <= reach; x += Cell)
                {
                    int c = At(tree.X + x, tree.Z + z);
                    if (Paint[c * 4] > 15 || IsWood(_kind[c]) || _kind[c] is "road" or "wall" or "block" or "house") continue;
                    float much = 0.56f * Math.Clamp(1.25f - (Middle(c) - new Vector2(tree.X, tree.Z)).Length() / reach, 0, 1);
                    if (Paint[c * 4 + 2] < 200) Paint[c * 4 + 2] = Math.Max(Paint[c * 4 + 2], (byte)(much * 255));
                }
        }
    }

    private void Remember()
    {
        if (_noPlaces || _bareHome) return;
        _luck = new Random(_land.Id.Aggregate(71, (sum, letter) => unchecked(sum * 31 + letter)));
        int coast = HomeStyle.Of(_land.Id).Number, many = _plan.Starts.Length > 4 ? 3 : 1;
        float wide = coast is 7 or 4 ? 13 : 12, apart = Math.Min(_land.MapWide, _land.MapHigh) * 0.38f;
        int give = 0; // how much it gives way on a full map: first a field makes room, then it lies nearer to a way and a base, then trees reach over its rim
        while (_places.Count < many)
        {
            (float Good, Vector2 At) best = (float.MinValue, default);
            for (int n = 0; n < 5000; n++)
            {
                Vector2 at = new(Some(40, _land.MapWide - 40), Some(40, _land.MapHigh - 40));
                float good = Suits(at, wide, apart, give);
                if (good > best.Good) best = (good, at);
            }
            if (best.Good <= -1000)
            {
                if (give < 3 && _places.Count == 0) { give++; continue; }
                if (wide < 8) break; // no room for it on this map
                wide *= 0.85f;
                continue;
            }
            _places.Add(new Remembered(best.At, Some(0, Mathf.Tau), wide));
        }
        foreach (Remembered place in _places) Furnish(place, coast);
        if (coast == 2) Springs = [.. _places.Select(p => new Vector3(p.At.X, _land.HeightAt(p.At.X, p.At.Y), p.At.Y))];
        if (OS.GetCmdlineUserArgs().Contains("--places")) foreach (Remembered place in _places) GD.Print($"PLACE {_land.Id} {place.At.X:0} {place.At.Y:0} {place.Wide:0.0}"); // development only
    }

    /// <summary>How well it would lie here. Less than -1000: not at all.</summary>
    private float Suits(Vector2 at, float wide, float apart, int give)
    {
        int middle = At(at);
        const float no = -5000;
        if (_taken[middle] && give == 0 || _kept[middle] || _road[middle] * Cell < (give < 2 ? wide + 5 : wide * 0.8f) || _ground[middle] < Dry + 0.3f || ToBase(at) < (give < 2 ? 22 : 12)) return no;
        foreach (Remembered other in _places) if ((other.At - at).Length() < apart) return no;
        float low = 99, high = -99;
        int used = 0, count = 0;
        for (float z = -wide - 2; z <= wide + 2; z += Cell)
            for (float x = -wide - 2; x <= wide + 2; x += Cell)
            {
                if (x * x + z * z > (wide + 2) * (wide + 2)) continue;
                int c = At(at.X + x, at.Y + z);
                if (_kept[c] || _plot[c] > 0 && give == 0 || _ground[c] < Dry + 0.1f || !(give > 2 && IsWood(_kind[c]) || IsGreen(_kind[c]) || _kind[c] is "sand" or "dune" or "gravel" or "salt" or "packed" or "farm")) return no;
                (low, high) = (Math.Min(low, _ground[c]), Math.Max(high, _ground[c]));
                if (_taken[c]) used++;
                count++;
            }
        if (high - low > (give < 2 ? 2.4f : 3.6f) || used > count / 12 && give == 0) return no;
        foreach (Landscape.Thing thing in _land.Things) if (new Vector2(thing.X - at.X, thing.Z - at.Y).Length() < wide + (give < 3 ? 5 : -2)) return no;
        foreach (int[] vent in _plan.Vents.SelectMany(v => v.Places).SelectMany(p => p).Concat(_plan.Salvage.SelectMany(s => s).SelectMany(s => s))) if ((new Vector2(vent[0], vent[1]) / 1000 - at).Length() < wide + 20) return no;
        foreach (FortPlace fort in _plan.Forts ?? []) if ((new Vector2(fort.Place[0], fort.Place[1]) / 1000 - at).Length() < fort.Reach * 2 + wide + 8) return no;
        // Level, and where armies come by: between a base and what lies before it.
        float front = _plan.Starts.Min(s => Geometry2D.GetClosestPointToSegment(at, new Vector2(s.Land[0], s.Land[1]) / 1000, new Vector2(s.Front[0], s.Front[1]) / 1000).DistanceTo(at));
        return -Math.Max(0, front - 45) * 0.6f - (high - low) * 22 - used - Math.Max(0, 35 - _road[middle] * Cell) * 0.2f;
    }

    /// <summary>What stands around it. All of it is lower than a house, and goes flat under a tank like everything that LandView draws.</summary>
    private void Furnish(Remembered place, int coast)
    {
        (Vector2 at, float turn, float wide) = place;
        // No grass out of water, mosaic or snow: Undergrowth reads this.
        float clear = coast switch { 0 or 4 => 0, 3 => wide * 0.5f, 5 => wide * 0.78f, 1 or 2 or 6 or 8 or 11 => wide * 0.72f, _ => wide };
        for (float z = -wide; z <= wide; z += Cell)
            for (float x = -wide; x <= wide; x += Cell)
            {
                int c = At(at.X + x, at.Y + z);
                _taken[c] = true;
                if (_plot[c] > 0) (_plot[c], Paint[c * 4], Paint[c * 4 + 1], Paint[c * 4 + 2]) = (0, 0, 0, 0); // a field makes room
                if (clear > 0 && Paint[c * 4] < 16 && (Middle(c) - at).Length() < clear) Paint[c * 4 + 2] = 255;
            }
        // What the land had here before makes room.
        Things.RemoveAll(t => (new Vector2(t.X, t.Z) - at).LengthSquared() < wide * wide * 1.3f);
        Trees.RemoveAll(t => (new Vector2(t.X, t.Z) - at).LengthSquared() < wide * wide * 1.3f);
        switch (coast)
        {
            case 0: // old stones, no two alike and most of a side gone, and an oak that is younger than they are. An even ring looked like a place to capture
                for (int n = 0; n < 9; n++) if (n is not (2 or 5 or 6)) Stone(n * Mathf.Tau / 9 + Some(-0.25f, 0.25f), Some(0.52f, 0.95f), Some(0.30f, 0.75f));
                Tree("lone", 0.4f, 0.38f, 0.95f);
                break;
            case 1:
                for (int n = 0; n < 5; n++) Tree("palm", n * 0.62f + Some(-0.15f, 0.15f), Some(0.78f, 1.0f), Some(0.75f, 1.05f));
                Put_("outrigger", 3.9f, 0.86f, 1, 1.9f);
                break;
            case 2:
                for (int n = 0; n < 7; n++) Stone(n * 0.9f + Some(-0.3f, 0.3f), Some(0.98f, 1.15f), Some(0.14f, 0.30f), 0.40f);
                Put_("bench", 0.9f, 0.98f, 1.1f, Mathf.Pi);
                break;
            case 3:
                Tree("lone", 0, 0, 1.25f);
                Tree("lone", 2.6f, 0.75f, 0.8f);
                Put_("bench", 0.9f, 0.34f, 1.15f, 0);
                break;
            case 4: // the two ends of the ship are its highest stones
                Stone(0, 1.0f, 0.55f);
                Stone(Mathf.Pi, 1.0f, 0.48f);
                Tree("lone", 1.3f, 0.95f, 0.8f);
                break;
            case 5:
                Put_("shelter", 1.1f, 1.05f, 1.15f, Mathf.Pi);
                Put_("long-boat", -0.55f, 0.55f, 0.9f, 0.6f);
                for (int n = 0; n < 3; n++) Tree("palm", 2.6f + n * 0.5f, Some(0.95f, 1.1f), Some(0.7f, 0.95f));
                break;
            case 6:
                for (int n = 0; n < 4; n++) Tree("palm", -0.6f + n * 0.55f, Some(0.88f, 1.05f), Some(0.75f, 1.0f));
                for (int n = 0; n < 5; n++) Tree("shrub", 2.2f + n * 0.45f, Some(0.82f, 1.0f), Some(0.5f, 0.8f));
                for (int n = 0; n < 9; n++) Put_("ferns", n * 0.7f, Some(0.70f, 0.86f), Some(0.9f, 1.3f), n);
                break;
            case 7:
                Column(0.9f, 1.02f, 0.30f);
                Column(2.3f, 0.98f, 0.24f);
                Put_("jars", -1.2f, 0.80f, 1, 0);
                Tree("palm", -2.1f, 0.9f, 1);
                break;
            case 8:
                for (int n = 0; n < 6; n++) Put_("salt", Some(0.2f, 2.9f), Some(0.72f, 1.15f), Some(0.6f, 1.4f), n); // in no order: an even row looked like a field to harvest
                Put_("cart", 3.6f, 0.9f, 1.05f, 0.4f);
                break;
            case 9:
                Tree("lone", -0.5f, 0.86f, 0.9f); // a croft has one tree in its lee
                Put_("bench", 1.2f, 0.45f, 1.1f, Mathf.Pi);
                for (int n = 0; n < 4; n++) Tree("shrub", 2.3f + n * 0.5f, Some(0.55f, 0.95f), Some(0.5f, 0.8f));
                break;
            case 10:
                foreach ((float side, float far, float tall) in new[] { (0.57f, 0.95f, 0.36f), (2.57f, 0.95f, 0.20f), (-0.57f, 0.93f, 0.24f), (1.57f, 0.52f, 0.16f) }) Column(side, far, tall); // at the corners of the room
                break;
            case 11:
                Put_("ribs", 0, 0, 1.55f, Mathf.Pi / 2 - turn);
                Put_("stakes", 1.8f, 0.85f, 1, 0.5f);
                Put_("drift", -1.2f, 0.72f, 1.1f, 0.2f);
                break;
            case 12:
                Put_("cairn", 0.12f, 1.16f, 1.3f, 0);
                Put_("cairn", -0.12f, 1.16f, 1.2f, 1);
                break;
        }

        Vector2 Spot(float angle, float far) => at + Vector2.FromAngle(angle + turn) * far * wide; // as ground_place.gdshaderinc turns it
        void Stone(float angle, float far, float size, float shade = 1) => Lay("boulder", angle, far, size, Some(0, 6), 0.30f * size, shade);
        void Column(float angle, float far, float size) => Lay("sunk-column", angle, far, size, Some(0, 6), 0.3f * size, 1);
        void Put_(string shape, float angle, float far, float size, float off) => Lay(shape, angle, far, size, Mathf.Pi / 2 - (angle + turn) + off, 0, 1);
        void Lay(string shape, float angle, float far, float size, float way, float sink, float shade)
        {
            Vector2 spot = Spot(angle, far);
            Things.Add(new Put(shape, spot.X, _land.HeightAt(spot.X, spot.Y) - sink, spot.Y, way, size, shade * Some(0.9f, 1.08f)));
        }
        void Tree(string name, float angle, float far, float size) { Vector2 spot = Spot(angle, far); Trees.Add(new Landscape.Thing(name, spot.X, spot.Y, size, Some(0, 6), 0.1f)); }
    }
}
