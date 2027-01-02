using Godot;

namespace TidebreakWars.Game;

// The streets of a village: footpaths that lead from door to door down to the well and the water, and what people have put beside them.
public sealed partial class LandPlan
{
    private readonly Dictionary<int, Vector2> _wells = []; // for the first house of a village: where its well is
    /// <summary>For each house where the path from its door leads: to the neighbour who is nearer to the well, or to the well itself.</summary>
    private readonly Dictionary<int, Vector2> _lanes = [];
    private readonly List<(Vector2 From, Vector2 To)> _shoreways = [];

    private readonly Random _street = new(977); // one of its own: what else the land gets stays where it is
    private float About(float from, float to) => from + (to - from) * _street.NextSingle();

    /// <summary>A place in front of the door of a house.</summary>
    internal static Vector2 DoorOf(in Home home)
    {
        Vector2 front = new(Mathf.Sin(home.Turn), Mathf.Cos(home.Turn)), side = new(front.Y, -front.X);
        if (!LandDoors.Doors.TryGetValue(home.Shape, out LandDoors.Door[]? doors)) return home.Place + front * 5;
        LandDoors.Door door = doors[0];
        return home.Place + side * (door.X + 1.6f * Mathf.Sin(door.Turn)) + front * (door.Z + 1.6f * Mathf.Cos(door.Turn));
    }

    /// <summary>
    /// A village grows along the ways that its people walk. Nobody can move a house, for the rules know where it stands, but the paths between them, the yards and the
    /// market say why it stands there.
    /// </summary>
    private void Lanes()
    {
        Random dice = _street;
        foreach ((Vector2 middle, float reach, int[] homes) in _villages)
        {
            Vector2 square = _wells.TryGetValue(homes[0], out Vector2 well) ? well : DoorOf(Homes[homes.MinBy(h => (Homes[h].Place - middle).LengthSquared())]);
            bool paved = homes.Count(h => Paved(Homes[h].Place, 9)) * 2 > homes.Length;
            foreach (int h in homes)
            {
                Vector2 door = DoorOf(Homes[h]);
                float far = (door - square).Length();
                Vector2 to = square;
                float best = far * 1.15f;
                // The nearest door that is a good piece nearer to the well.
                foreach (int o in homes) if (o != h && DoorOf(Homes[o]) is var other && (other - square).Length() < far - 3 && (other - door).Length() is var gap && gap + 4 < best) (best, to) = (gap, other);
                if (far > 1) _lanes[Homes[h].Thing] = to;
            }
            Beach(square, reach, homes.Length);
            for (int n = 0; n < _style.Beds; n++) Water(square, reach);
            int ovens = 0;
            foreach (int h in homes)
            {
                Home home = Homes[h];
                Vector2 front = new(Mathf.Sin(home.Turn), Mathf.Cos(home.Turn)), side = new(front.Y, -front.X), door = DoorOf(home);
                // Somebody bakes for six houses.
                for (int n = 0; n < 12 && ovens * 6 <= Array.IndexOf(homes, h); n++)
                    if (Put(_style.Oven, home.Place + side * About(6, 10) * (n % 2 * 2 - 1) + front * About(-6, 6), home.Turn, 1.9f)) ovens++;
                // Beside the door and along the path.
                for (int n = 0, set = 0; n < 9 && set < 2; n++)
                    if (Put(_style.Doorstep[dice.Next(_style.Doorstep.Length)], door + side * About(1.8f, 4.6f) * (dice.Next(2) * 2 - 1) + front * About(-0.8f, 1.2f), home.Turn + About(-0.3f, 0.3f), 1.0f)) set++;
                if (_lanes.TryGetValue(home.Thing, out Vector2 to) && (to - door).Length() is > 9 and < 40)
                {
                    Vector2 way = (to - door).Normalized(), beside = new(-way.Y, way.X);
                    for (int n = 0, set = 0; n < 6 && set < 1; n++)
                        if (Put(_style.Doorstep[dice.Next(_style.Doorstep.Length)], door.Lerp(to, About(0.25f, 0.8f)) + beside * (dice.Next(2) * 2 - 1) * About(2.6f, 3.6f), Mathf.Atan2(beside.X, beside.Y), 1.1f)) set++;
                }
                int hand = dice.Next(2) * 2 - 1;
                if (dice.NextSingle() < (paved ? 0.5f : 0.7f) && homes.Length < 24) Yard(home, front, side, hand, paved);
                // A tree that somebody planted when the house was new.
                for (int n = 0; n < 6 && _style.Tree is { } kind && (paved || h % 3 > 0); n++)
                {
                    Vector2 at = home.Place - side * hand * About(7, 10.5f) + front * About(-7, 6);
                    int c = At(at);
                    if (_taken[c] || !paved && _road[c] < 3 || _ground[c] < Dry + 0.2f || Crosses(at, 1.6f) || _kind[c] is "house" or "wall" or "block" or "ruin" || Homes.Any(o => (o.Place - at).LengthSquared() < 36)) continue;
                    Trees.Add(new Landscape.Thing(kind, at.X, at.Y, About(0.8f, 1.05f), About(0, 6), 0.15f));
                    Take(at, 1);
                    break;
                }
            }

            bool Put(string shape, Vector2 at, float turn, float room) => !Crosses(at, room + 0.7f) && Set(shape, at, turn, room, 1.2f, onRoad: paved);
        }

        // Down to the water: a path, and nets on both sides of its end.
        void Beach(Vector2 square, float reach, int houses)
        {
            Vector2 best = default;
            float near = reach + 55;
            for (int n = 0; n < 48; n++)
            {
                Vector2 off = Vector2.FromAngle(n * Mathf.Tau / 48);
                for (float s = 8; s < near; s += 2)
                {
                    float high = _ground[At(square + off * s)];
                    if (high > Dry + 0.5f) continue;
                    if (high > 0.6f) (near, best) = (s, square + off * (s - 3));
                    break;
                }
            }
            if (best == default) return;
            _shoreways.Add((square, best));
            Vector2 down = (best - square).Normalized(), along = new(-down.Y, down.X);
            for (int n = 0, set = 0; n < 40 && set < Math.Min(6, 2 + houses / 3); n++)
            {
                string what = _style.Landing[set % _style.Landing.Length];
                if (Set(what, best - down * About(0, 9) + along * (dice.Next(2) * 2 - 1) * About(3.4f, 17), Mathf.Atan2(down.X, down.Y) + (what == "repair" ? Mathf.Pi / 2 : 0) + About(-0.2f, 0.2f), what == "netline" ? 2.2f : 1.5f)) set++; // no text
            }
        }

        // Along the Nile, in the great delta and at the sunken harbour a ditch brings water between the houses, and beside it lie green beds. It runs where most of it finds room, and leaves every path free.
        void Water(Vector2 square, float reach)
        {
            const float piece = 4;
            (Vector2 From, Vector2 Way, int Many) best = default;
            for (int n = 0; n < 240; n++)
            {
                Vector2 way = Vector2.FromAngle(n % 24 * Mathf.Pi / 24), from = square + way.Orthogonal() * ((n / 24 - 4.5f) * 6.5f) - way * (reach + 14);
                int many = 0;
                for (float s = 0; s < 2 * reach + 28; s += piece) if (Runs(from + way * s) && (Lies(from + way * s + way.Orthogonal() * 4.9f) || Lies(from + way * s - way.Orthogonal() * 4.9f))) many++;
                if (many > best.Many) best = (from, way, many);
            }
            if (best.Many < 5) return;
            Vector2 side = best.Way.Orthogonal();
            // No ditch that men have dug is as straight as a ruler.
            float luck = About(0, 6);
            Vector2 Bent(float s) => best.From + best.Way * s + side * (1.5f * Mathf.Sin(s * 0.11f + luck) + 0.6f * Mathf.Sin(s * 0.27f + 2 * luck));
            (Vector2 At, Vector2 Way) On(float s) => (Bent(s), (Bent(s + 1) - Bent(s - 1)).Normalized());
            var ditch = new List<float>();
            for (float s = 0; s < 2 * reach + 28; s += piece) if (Runs(Bent(s))) ditch.Add(s);
            // No piece lies alone.
            ditch.RemoveAll(s => !ditch.Any(o => o != s && Math.Abs(o - s) < piece * 1.6f));
            foreach (float s in ditch) { (Vector2 at, Vector2 way) = On(s); Add("channel", at, Mathf.Atan2(-way.Y, way.X), 1.04f, along: way); Take(at, 1.2f); }
            float last = -100;
            for (int hand = -1; hand <= 1; hand += 2, last = -100)
                foreach (float s in ditch)
                {
                    (Vector2 at, Vector2 way) = On(s);
                    Vector2 bed = at + way.Orthogonal() * hand * About(4.9f, 5.5f);
                    if (s - last < 8.3f || !Lies(bed)) continue;
                    Add("plot", bed, Mathf.Atan2(-way.Y, way.X) + About(-0.07f, 0.07f), About(0.78f, 1.02f), along: way);
                    Take(bed, 2.6f);
                    last = s;
                }

            bool Runs(Vector2 at) => Free(at, 1.3f, 1) && !Crosses(at, 2.6f);
            bool Lies(Vector2 at) => Free(at, 3.0f, 2) && !Crosses(at, 4.4f);
            bool Free(Vector2 at, float room, int road)
            {
                for (float z = -room; z <= room; z += 1.3f)
                    for (float x = -room; x <= room; x += 1.3f)
                    {
                        int c = At(at.X + x, at.Y + z);
                        if (_taken[c] || _ground[c] < Dry + 0.1f || _road[c] < road || _kind[c] is "house" or "wall" or "block" or "ruin" or "forest" or "grove") return false;
                    }
                return true;
            }
        }

        // Two sides of a yard, each from the corner of the house, with the gate left open.
        void Yard(in Home home, Vector2 front, Vector2 side, int hand, bool paved)
        {
            float wide = home.Name is "farmhouse" ? 9.4f : home.Name is "norman-b" or "house-b" ? 7.9f : home.Name is "house-c" ? 7 : 5.6f;
            bool grows = _style.Around == "hedge"; // no text
            Vector2 corner = home.Place + side * hand * (wide + 7) - front * 3;
            for (int n = 0; n < 2; n++) Piece(corner + front * (n * 4.1f), home.Turn + Mathf.Pi / 2);
            Piece(home.Place + side * hand * (wide + 4.8f) - front * 5.1f, home.Turn);
            Piece(home.Place + side * hand * (wide + 0.9f) - front * 5.1f, home.Turn);

            void Piece(Vector2 at, float turn)
            {
                int c = At(at);
                if (Crosses(at, 2.6f) || !paved && _road[c] < 3 || _ground[c] < Dry + 0.2f || _taken[c] || _kind[c] is "house" or "wall" or "block" or "ruin") return;
                Add(grows && dice.Next(2) == 0 ? "hedge-b" : _style.Around, at, turn, 1, along: new Vector2(Mathf.Cos(turn), -Mathf.Sin(turn)));
                Take(at, 1);
            }
        }
    }

    /// <summary>The market stands around the well and looks at it. One way stays open.</summary>
    private void Sell(Vector2 square, int houses, bool paved)
    {
        int wanted = Math.Min(paved ? 9 : 6, 2 + houses / 2), set = 0, cloths = 0;
        float open = About(0, Mathf.Tau);
        // First the large cloths, and two tables in the shade of each.
        for (int n = 0; n < 200 && _style.Canopies.Length > 0 && cloths < Math.Min(4, 1 + houses / 4); n++)
        {
            float way = open + 0.7f + n * 2.39996f % (Mathf.Tau - 1.4f);
            Vector2 off = new(Mathf.Sin(way), Mathf.Cos(way)), along = new(off.Y, -off.X), at = square + off * About(4.8f, 7 + n * 0.05f);
            if (!Set(_style.Canopies[cloths % _style.Canopies.Length], at, way + Mathf.Pi, 2.3f, onRoad: paved)) continue;
            cloths++;
            for (int k = -1; k <= 1; k += 2) Add(_style.Market[set++ % _style.Market.Length], at + along * k * 1.55f, way + Mathf.Pi + About(-0.2f, 0.2f), 1.1f);
        }
        wanted = Math.Max(wanted, set + 2);
        for (int n = 0; n < wanted * 7 && set < wanted; n++)
        {
            float way = open + 0.5f + (n * 2.39996f) % (Mathf.Tau - 1);
            Vector2 off = new(Mathf.Sin(way), Mathf.Cos(way));
            if (Set(_style.Market[set % _style.Market.Length], square + off * About(4.6f, 7.6f), way + Mathf.Pi + About(-0.15f, 0.15f), 1.6f, 1.25f, onRoad: paved)) set++;
        }
    }

    /// <summary>Whether a path goes through here.</summary>
    private bool Crosses(Vector2 at, float room)
    {
        foreach (Home home in Homes) if ((home.Place - at).LengthSquared() < 60 * 60 && _lanes.TryGetValue(home.Thing, out Vector2 to) && Near(DoorOf(home), to)) return true;
        foreach ((Vector2 from, Vector2 to) in _shoreways) if (Near(from, to)) return true;
        return false;

        bool Near(Vector2 from, Vector2 to)
        {
            Vector2 way = to - from;
            float share = Math.Clamp((at - from).Dot(way) / Math.Max(0.01f, way.LengthSquared()), 0, 1);
            return (from + way * share - at).LengthSquared() < room * room;
        }
    }

    /// <summary>The path of one house, a little crooked, and that of its village to the water.</summary>
    private void TreadLane(in Home home, Action<Vector2, float, float> mark)
    {
        if (_lanes.TryGetValue(home.Thing, out Vector2 to)) Walk(DoorOf(home), to, 5.0f);
        if (home.Thing == Homes[_villages[home.Village].Homes[0]].Thing) foreach ((Vector2 from, Vector2 end) in _shoreways) if (_villages[home.Village] is var v && (from - v.Middle).Length() < v.Reach + 12) Walk(from, end, 5.2f);

        void Walk(Vector2 from, Vector2 end, float wide)
        {
            Vector2 way = end - from, side = new Vector2(-way.Y, way.X).Normalized();
            float far = way.Length(), luck = Flora.Luck(from.X, from.Y, 5) * 6;
            for (float s = 0; s <= far; s += 1.4f) mark(from + way * (s / Math.Max(far, 0.1f)) + side * (Math.Min(2.2f, far * 0.07f) * Mathf.Sin(s * 0.16f + luck) * Mathf.Sin(Mathf.Pi * s / Math.Max(far, 0.1f))), wide, 1);
        }
    }
}
