using static TidebreakWars.NewCoast.Exact;

namespace TidebreakWars.NewCoast;

/// <summary>
/// The plan of a coast that is no ring. It is drawn flat, u along the water and v across it, and then bent like a river and turned. Fair is not what looks alike but what is alike
/// for everybody: four bases stand at the corners of a cell, two on each side of its axis, so that each has a neighbour on its own shore, with a small fort between them, and one across.
/// What the axis is makes the story: a strait, a river, a bay, a fjord, the spine of a peninsula, a reef. Maps for eight have two cells, one behind the other along the same water.
/// </summary>
internal sealed class Sketch
{
    /// <summary>What lies at an end of the water: the open sea with a bar of sand before it, land that closes it, or a river that comes in.</summary>
    public enum End { Sea, Land, River }

    public readonly Story Story;
    public readonly int Places;
    /// <summary>Half the way between two bases on one shore, from a base to the axis, from the axis to the shore, from the middle to the last base, and from a base back to its road.</summary>
    public readonly float A, B, Half, Last, Back;
    public readonly End West, East;
    /// <summary>The middles of the cells.</summary>
    public readonly P[] Cells;
    /// <summary>One behind the other along one water, and not beside each other.</summary>
    public readonly bool InRow;
    public readonly P[] Bases;
    /// <summary>For each base, on which side of it the water lies: 1 or -1 along v.</summary>
    public readonly float[] Face;
    /// <summary>How far its cove bends to one side, in m.</summary>
    public readonly float[] Crook;
    /// <summary>Where the great fortresses stand, with their corners.</summary>
    public readonly (P At, int Corners)[] Greats;
    /// <summary>How far the island or the cape of a great fortress reaches.</summary>
    public readonly float Isle;
    public const float Between = 268, Shift = 20;
    /// <summary>On which side the ships pass an island. With two islands it is once this side and once the other, and the Ebb joins the island to the other shore.</summary>
    public readonly float Pass;
    public float Side(float u) => InRow && u > 0 ? -Pass : Pass;
    private readonly float _a1, _l1, _f1, _a2, _l2, _f2, _a3, _l3, _f3, _cos, _sin;

    public bool Band => Story is Story.Strait or Story.River or Story.Bay or Story.Fjord;

    public Sketch(Dice d, Story story, int places)
    {
        (Story, Places) = (story, places);
        bool eight = places == 8;
        InRow = eight;
        (A, B, Half) = story switch
        {
            Story.Strait => (284f, 272f, 152f), Story.River => (276, 262, 124), Story.Bay => (284, 268, 150), Story.Fjord => (276, 258, 138), Story.Peninsula => (278, 196, 0), _ => (272, 226, 0),
        };
        if (InRow) A = 226;
        if (eight && story == Story.Chain) B = 212;
        Back = Band ? 132 : story == Story.Peninsula ? B - 6 : 122;
        // In a row the two cells keep a range of hills between them.
        Last = InRow ? Between + 2 * A : A;
        (West, East) = story switch { Story.Strait => (End.Sea, End.Sea), Story.River => (End.River, End.Sea), Story.Bay or Story.Fjord => (End.Land, End.Sea), _ => (End.Sea, End.Sea) };
        Cells = !eight ? [new(0, 0)] : [new(-Between - A, 0), new(Between + A, 0)];
        float face = Band ? 1 : -1;
        var bases = new List<P>();
        if (InRow) for (int n = 0; n < 8; n++) { int k = n < 4 ? n : 7 - n; bases.Add(new(k < 2 ? -Last + 2 * A * k : Last - 2 * A * (3 - k), n < 4 ? -B : B)); }
        else foreach (P c in Cells) bases.AddRange([new(c.X + A, c.Z - B), new(c.X - A, c.Z - B), new(c.X - A, c.Z + B), new(c.X + A, c.Z + B)]);
        Bases = [.. bases.Select(b => b + new P(d.Between(-13, 13), d.Between(-9, 9)))];
        Face = [.. bases.Select(b => b.Z < 0 ? face : -face)];
        Crook = [.. bases.Select(_ => d.One(-1, 1) * d.Between(12, 26))];
        // The great fortress: on an island in the middle of the water, or two smaller ones at both ends: on a cape, before the mouth, at the head of the bay.
        bool ends = !eight && (story is Story.Peninsula or Story.Bay or Story.Fjord or Story.River);
        int corners = eight || ends ? 2 : d.One(2, 3, 3);
        Isle = corners == 2 ? 104 : 118;
        float end = story == Story.Peninsula ? A + 196 : A + 214;
        Pass = d.One(-1, 1);
        Greats = ends ? [(new(-end, 0), 2), (new(end, 0), 2)] : [.. Cells.Select(c => (c, corners))];

        // Whoever has the deep water before the island lives a little nearer to it.
        for (int n = 0; Band && n < Greats.Length; n++) if (Around(Greats[n].At.X) > 0) Greats[n].At = Greats[n].At + new P(0, Side(Greats[n].At.X) * Shift);
        // One long water swings far to both sides.
        float wild = eight ? 1.35f : 1, push = eight ? 0.6f : 1;
        (_a1, _l1, _f1) = (wild * d.Between(46, 88) * d.One(-1, 1), InRow ? d.Between(340, 470) : d.Between(230, 330), d.Between(0, Turn));
        (_a2, _l2, _f2) = ((eight ? 0.5f : 1) * d.Between(12, 24), d.Between(105, 150), d.Between(0, Turn));
        (_a3, _l3, _f3) = (push * d.Between(20, 44), d.Between(200, 280), d.Between(0, Turn));
        // Small maps lie in any direction. Large ones only fit into the world along its sides.
        float turn = eight ? d.Of(4) * Pi / 2 + d.Between(-0.07f, 0.07f) : d.Between(0, Turn);
        (_cos, _sin) = (Cos(turn), Sin(turn));
    }

    /// <summary>From the drawing to metres around the middle of the map.</summary>
    public P Bend(P p)
    {
        float v = p.Z + _a1 * Sin(p.X / _l1 + _f1) + _a2 * Sin(p.X / _l2 + _f2), u = p.X + _a3 * Sin(v / _l3 + _f3);
        return new(u * _cos - v * _sin, u * _sin + v * _cos);
    }

    public P Flat(P m)
    {
        float u = m.X * _cos + m.Z * _sin, v = m.Z * _cos - m.X * _sin;
        u -= _a3 * Sin(v / _l3 + _f3);
        v -= _a1 * Sin(u / _l1 + _f1) + _a2 * Sin(u / _l2 + _f2);
        return new(u, v);
    }

    /// <summary>What must lie on the map, with how much room around it.</summary>
    public IEnumerable<(P At, float Room)> Extent()
    {
        foreach (P b in Bases) yield return (b, 232);
        foreach (var (at, _) in Greats) yield return (at, 170);
        if (Band)
        {
            if (East == End.Sea) yield return (new(Last + 214, 0), 40);
            if (InRow && West == End.Land) yield return (new(-Last - 214, 0), 60);
            if (West == End.Sea) yield return (new(-Last - 214, 0), 40);
        }
        else
        {
            foreach (P b in Loop()) yield return (b, 44);
            if (Story == Story.Peninsula && !InRow) yield return (new(-A - 500, 0), 20);
        }
    }

    /// <summary>How far beyond the last bases the land of a peninsula begins to round off.</summary>
    public float Cape => InRow ? Last + 56 : Last + 196;

    /// <summary>The way of the ships around the land, where the harbours look outward.</summary>
    public P[] Loop()
    {
        float east = InRow ? Last + 206 : Story == Story.Peninsula ? Last + 352 : Last + 236, west = east, high = B + 236;
        return [new(-west, 0), new(-west + 30, 120 - high), new(-Last, -high), new(0, -high - 6), new(Last, -high), new(east - 40, 120 - high), new(east, 0), new(east - 40, high - 120), new(Last, high), new(0, high + 6), new(-Last, high), new(-west + 30, high - 120), new(-west, 0)];
    }

    /// <summary>Where the fleet of a start waits.</summary>
    public P Sea(int start)
    {
        P b = Bases[start];
        if (Band) return new(b.X + Crook[start], b.Z + Face[start] * 148); // in its own cove, out of reach of the one across
        return new(b.X, b.Z + Face[start] * 236);
    }
    public P Harbour(int start) => Bases[start] + new P(0, Face[start] * 101);
    /// <summary>Between a base and the next one on the same shore, a little back from the water. Only for even gaps.</summary>
    public P Fort(int gap) => (Bases[gap] + Bases[gap + 1]) * 0.5f + new P(0, -Face[gap] * 34);
    public float Behind(int start, float far) => Bases[start].Z - Face[start] * far;

    /// <summary>How far from the axis the ships pass an island in the middle of the water. 0: there is none here.</summary>
    public float Around(float u)
    {
        float most = 0;
        foreach (var (at, _) in Greats) { float t = (u - at.X) / (InRow ? 214 : 232); if (Math.Abs(t) < 1 && !(West == End.Land && at.X < -Last)) most = Math.Max(most, (Isle + 62) * Sqrt(1 - t * t)); }
        return most;
    }

    /// <summary>Metres from the axis to the shore at this place along it.</summary>
    public float Shore(float u)
    {
        float half = Half;
        half = Math.Max(half, Around(u) + 66);
        if (East == End.Sea) half += 120 * Step(Last + 230, Last + 420, u);
        if (West == End.Sea) half += 120 * Step(Last + 230, Last + 420, -u);
        if (West == End.River) half = Mix(half, 26, Step(Last + 60, Last + 170, -u) * (Greats[0].At.X < -Last ? Step(Last + 330, Last + 420, -u) : 1));
        return half;
    }
}
