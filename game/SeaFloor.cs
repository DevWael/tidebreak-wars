using Godot;

namespace TidebreakWars.Game;

/// <summary>What kind of sea a map has: that decides what grows in it.</summary>
public enum SeaClimate : byte { Temperate, Cold, Reef, Desert, Delta, Fire }

/// <summary>
/// What grows and lies on the floor of the sea of a map. It follows from the heights and materials of the map alone, so it is the same in every match and
/// needs no file. It is planted in patches: a reef, a meadow, a bank of mussels, with bare sand between them. Two rules hold everywhere: where tanks can
/// ever drive only low things lie, and what is tall ends below the hulls of the ships at the lowest water. So nothing of it looks like something in the way.
/// See docs/under-sea.md.
/// </summary>
public sealed class SeaFloor
{
    public readonly record struct Item(SeaKind Kind, Vector3 Place, float Size, float Turn, float Luck);

    public const int Cell = 32;              // m: things are kept in squares of this size
    private const int Patch = 38;            // m: at most one patch in each square
    private const float Highest = 1.72f;     // m: above it lies the dry land
    private const float Wade = -1.35f;       // m: below it no tank ever drives
    public readonly SeaClimate Climate;
    public readonly int Across, Down;
    private readonly Item[] _items;
    private readonly int[] _from;            // where the things of each square begin
    public int Count => _items.Length;
    /// <summary>Where shoals of fish are at home: over reefs, weed and wrecks that are always under water.</summary>
    public IReadOnlyList<Vector3> Homes { get; }

    public ReadOnlySpan<Item> At(int x, int z) => x < 0 || z < 0 || x >= Across || z >= Down ? [] : _items.AsSpan(_from[z * Across + x], _from[z * Across + x + 1] - _from[z * Across + x]);
    public IReadOnlyList<Item> All => _items;

    public static SeaClimate ClimateOf(string map) => Rules.MapFile.Alike(map) switch
    {
        "coral" or "malacca" => SeaClimate.Reef, "salt-coast" => SeaClimate.Desert, "fjords" or "white-sea" => SeaClimate.Cold, "great-delta" or "nile-delta" or "sunken" => SeaClimate.Delta, "ember" => SeaClimate.Fire, _ => SeaClimate.Temperate,
    };

    private enum Bed : byte { None, Reef, Flat, Kelp, Wrack, Meadow, Mussels, Columns, Springs, Stones, Lost, Drift, Few }

    /// <summary>What a patch consists of: how often each kind comes, how large it is, and how far from the middle at most, as a part of the patch.</summary>
    private static readonly Dictionary<Bed, (SeaKind Kind, float Share, float Least, float Most, float Out)[]> Mixes = new()
    {
        [Bed.Reef] = [(SeaKind.Brain, 0.22f, 0.7f, 2.0f, 0.8f), (SeaKind.Table, 0.17f, 0.8f, 1.9f, 0.75f), (SeaKind.Staghorn, 0.22f, 0.8f, 1.7f, 1), (SeaKind.Fan, 0.08f, 0.8f, 1.5f, 0.9f), (SeaKind.Tubes, 0.09f, 0.7f, 1.4f, 0.9f), (SeaKind.Crust, 0.14f, 0.8f, 1.5f, 1), (SeaKind.Stones, 0.04f, 0.6f, 1.4f, 1), (SeaKind.Stars, 0.02f, 1, 1.4f, 1), (SeaKind.Urchins, 0.02f, 1, 1.3f, 1)],
        [Bed.Flat] = [(SeaKind.Crust, 0.55f, 0.5f, 1.15f, 1), (SeaKind.Lettuce, 0.10f, 0.7f, 1.1f, 1), (SeaKind.Grass, 0.10f, 0.6f, 1.0f, 1), (SeaKind.Shells, 0.13f, 0.9f, 1.4f, 1), (SeaKind.Stars, 0.07f, 1, 1.4f, 1), (SeaKind.Urchins, 0.05f, 0.9f, 1.2f, 0.8f)],
        [Bed.Kelp] = [(SeaKind.Kelp, 0.70f, 0.7f, 1.5f, 0.9f), (SeaKind.Stones, 0.12f, 0.7f, 1.7f, 1), (SeaKind.Wrack, 0.10f, 0.8f, 1.3f, 1), (SeaKind.Stars, 0.04f, 1, 1.5f, 1), (SeaKind.Urchins, 0.04f, 1, 1.4f, 1)],
        [Bed.Wrack] = [(SeaKind.Wrack, 0.62f, 0.8f, 1.7f, 1), (SeaKind.Stones, 0.16f, 0.30f, 0.46f, 0.9f), (SeaKind.Mussels, 0.08f, 0.8f, 1.2f, 0.8f), (SeaKind.Lettuce, 0.08f, 0.8f, 1.2f, 1), (SeaKind.Shells, 0.06f, 0.9f, 1.3f, 1)],
        [Bed.Meadow] = [(SeaKind.Grass, 0.90f, 0.9f, 1.6f, 1), (SeaKind.Shells, 0.05f, 0.9f, 1.3f, 1), (SeaKind.Stars, 0.03f, 1, 1.3f, 1), (SeaKind.Lettuce, 0.02f, 0.8f, 1.1f, 1)],
        [Bed.Mussels] = [(SeaKind.Mussels, 0.66f, 0.8f, 1.5f, 0.9f), (SeaKind.Shells, 0.16f, 0.9f, 1.5f, 1), (SeaKind.Wrack, 0.15f, 0.6f, 1.0f, 1), (SeaKind.Stars, 0.03f, 1, 1.3f, 1)],
        [Bed.Columns] = [(SeaKind.Basalt, 0.60f, 0.7f, 1.7f, 0.8f), (SeaKind.Stones, 0.24f, 0.7f, 1.6f, 1), (SeaKind.Kelp, 0.12f, 0.5f, 0.9f, 1), (SeaKind.Urchins, 0.04f, 1, 1.4f, 1)],
        [Bed.Springs] = [(SeaKind.Smoker, 0.34f, 0.7f, 1.35f, 0.5f), (SeaKind.Basalt, 0.24f, 0.6f, 1.1f, 1), (SeaKind.Stones, 0.34f, 0.5f, 1.2f, 1), (SeaKind.Stars, 0.08f, 1, 1.4f, 1)],
        [Bed.Stones] = [(SeaKind.Stones, 0.62f, 0.7f, 1.9f, 0.9f), (SeaKind.Wrack, 0.20f, 0.7f, 1.2f, 1), (SeaKind.Mussels, 0.10f, 0.7f, 1.1f, 1), (SeaKind.Stars, 0.08f, 1, 1.4f, 1)],
        [Bed.Lost] = [(SeaKind.Grass, 0.42f, 0.7f, 1.2f, 1), (SeaKind.Stones, 0.26f, 0.5f, 1.1f, 1), (SeaKind.Shells, 0.20f, 1, 1.4f, 1), (SeaKind.Stars, 0.12f, 1, 1.5f, 1)],
        [Bed.Few] = [(SeaKind.Stones, 0.24f, 0.4f, 1.3f, 1), (SeaKind.Grass, 0.24f, 0.7f, 1.2f, 1), (SeaKind.Shells, 0.16f, 1, 1.4f, 1), (SeaKind.Stars, 0.12f, 1, 1.5f, 1), (SeaKind.Urchins, 0.10f, 1, 1.4f, 1), (SeaKind.Lettuce, 0.14f, 0.8f, 1.2f, 1)],
        [Bed.Drift] = [(SeaKind.Roots, 0.30f, 0.8f, 1.6f, 0.8f), (SeaKind.Grass, 0.36f, 0.7f, 1.2f, 1), (SeaKind.Stones, 0.12f, 0.4f, 0.8f, 1), (SeaKind.Mussels, 0.12f, 0.7f, 1.1f, 1), (SeaKind.Shells, 0.10f, 1, 1.4f, 1)],
    };

    /// <summary>What can be on flats that fall dry, in the shallows, and in the deep, for each sea. Named more than once: more often. None: bare ground.</summary>
    private static (Bed[] Dry, Bed[] Shallow, Bed[] Deep) BedsOf(SeaClimate climate) => climate switch
    {
        SeaClimate.Reef => ([Bed.Flat, Bed.Flat, Bed.Meadow, Bed.None], [Bed.Reef, Bed.Reef, Bed.Reef, Bed.Meadow, Bed.None], [Bed.Reef, Bed.Reef, Bed.Reef, Bed.Meadow, Bed.Meadow, Bed.Lost, Bed.Few]),
        SeaClimate.Desert => ([Bed.Meadow, Bed.Meadow, Bed.Flat, Bed.None], [Bed.Reef, Bed.Meadow, Bed.Meadow], [Bed.Reef, Bed.Lost, Bed.Meadow, Bed.Few]),
        SeaClimate.Cold => ([Bed.Wrack, Bed.Wrack, Bed.Wrack, Bed.Mussels, Bed.None], [Bed.Kelp, Bed.Kelp, Bed.Stones, Bed.None], [Bed.Kelp, Bed.Stones, Bed.Lost, Bed.Few]),
        SeaClimate.Fire => ([Bed.Wrack, Bed.Wrack, Bed.Mussels, Bed.None], [Bed.Columns, Bed.Kelp, Bed.Stones, Bed.None], [Bed.Columns, Bed.Springs, Bed.Kelp, Bed.Lost, Bed.Few]),
        SeaClimate.Delta => ([Bed.Meadow, Bed.Meadow, Bed.Mussels, Bed.None], [Bed.Meadow, Bed.Meadow, Bed.Drift], [Bed.Drift, Bed.Meadow, Bed.Lost, Bed.Few]),
        _ => ([Bed.Wrack, Bed.Mussels, Bed.Meadow, Bed.None], [Bed.Kelp, Bed.Meadow, Bed.Stones, Bed.None], [Bed.Kelp, Bed.Stones, Bed.Lost, Bed.Few]),
    };

    /// <param name="share">How much of each material lies where: roads and ramps stay free. See Landscape.</param>
    public SeaFloor(Landscape land, byte[][]? share)
    {
        Climate = ClimateOf(land.Id);
        (Across, Down) = (land.MapWide / Cell + 1, land.MapHigh / Cell + 1);
        int paved = Array.IndexOf(land.Palette, (byte)11);
        // Large things that stand in the water already, in squares.
        var stands = land.Things.Where(t => t.Size >= 0.45f && t.X > 0 && t.Z > 0 && land.HeightAt(t.X, t.Z) < 2.2f).ToLookup(t => ((int)t.X / Cell, (int)t.Z / Cell));
        (Bed[] dry, Bed[] shallow, Bed[] deep) = BedsOf(Climate);
        bool stage = land.Id == "armoury"; // the first dive goes here: a reef, planted twice. From above one does not see so deep
        if (stage) shallow = deep = [Bed.Reef, Bed.Meadow, Bed.Reef, Bed.Kelp, Bed.Meadow, Bed.Lost];
        int rows = land.MapHigh / Patch + 1, columns = land.MapWide / Patch + 1;
        var found = new List<Item>[rows];
        var homes = new List<Vector3>[rows];
        Parallel.For(0, rows, row =>
        {
            var list = found[row] = [];
            homes[row] = [];
            for (int column = 0; column < columns; column++)
            {
                Plant(column, row, list, 0);
                if (Climate is SeaClimate.Cold or SeaClimate.Fire or SeaClimate.Temperate) Plant(column, row, list, 1); // cold coasts are brown with weed
            }
        });
        Item[] all = [.. found.SelectMany(f => f)];
        Homes = [.. homes.SelectMany(h => h)];
        // Sorted into the squares, those that count most first: from far away the last ones are left out.
        _from = new int[Across * Down + 1];
        int Square(in Item one) => (int)one.Place.Z / Cell * Across + (int)one.Place.X / Cell;
        foreach (Item one in all) _from[Square(one) + 1]++;
        for (int n = 0; n < Across * Down; n++) _from[n + 1] += _from[n];
        int[] next = [.. _from];
        _items = new Item[all.Length];
        foreach (Item one in all.OrderByDescending(i => i.Size * SeaShapes.HeightOf(i.Kind) + i.Luck)) _items[next[Square(one)]++] = one;

        void Plant(int column, int row, List<Item> list, int again)
        {
            var dice = new Random(column * 7919 + row * 104729 + land.MapWide + again * 15485863);
            float Any(float from, float to) => from + (to - from) * dice.NextSingle();
            var middle = new Vector2((column + Any(0.2f, 0.8f)) * Patch, (row + Any(0.2f, 0.8f)) * Patch);
            if (middle.X >= land.MapWide - 2 || middle.Y >= land.MapHigh - 2) return;
            float high = land.HeightAt(middle.X, middle.Y);
            if (high > Highest || again > 0 && high < Wade != stage) return; // the second time only what falls dry
            if (high > -3.4f && dice.NextSingle() < (Climate is SeaClimate.Cold or SeaClimate.Fire or SeaClimate.Temperate && high > Wade ? 0.05f : Climate is SeaClimate.Desert or SeaClimate.Delta ? 0.08f : 0.32f)) return; // what is seen in a battle is a third thinner than what only a diver sees
            Bed[] beds = high > Wade ? dry : high > -3.4f ? shallow : deep;
            Bed bed = beds[dice.Next(beds.Length)];
            if (bed == Bed.None) return;
            // Grass and weed need the sea often: high on the shore the ground is bare.
            if (bed is Bed.Meadow && high > 0.45f || bed is Bed.Flat && high > 1.1f) return;
            float reach = bed switch { Bed.Few => Any(16, 24), Bed.Meadow => Any(11, 24), Bed.Kelp => Any(9, 19), Bed.Reef => Any(8, 17), Bed.Wrack => Any(11, 24), Bed.Springs => Any(5, 8), Bed.Lost => Any(6, 9), _ => Any(6, 13) };
            if (high < -1.7f && bed is Bed.Reef or Bed.Kelp or Bed.Lost or Bed.Columns && dice.NextSingle() < 0.6f && high < -1.7f) homes[row].Add(new Vector3(middle.X, high, middle.Y));
            // A patch is drawn out along the shore, as the sea does it.
            var along = new Vector2(land.HeightAt(middle.X, middle.Y + 4) - land.HeightAt(middle.X, middle.Y - 4), land.HeightAt(middle.X - 4, middle.Y) - land.HeightAt(middle.X + 4, middle.Y));
            float turn = along.LengthSquared() > 0.0025f ? along.Angle() : Any(0, Mathf.Pi), slim = bed == Bed.Wrack ? Any(0.28f, 0.6f) : Any(0.45f, 0.85f), space = bed switch { Bed.Meadow => 1.9f, Bed.Wrack => 2.5f, Bed.Reef => 1.75f, Bed.Kelp => 1.9f, Bed.Mussels => 2.1f, Bed.Lost => 2.6f, Bed.Few => 3.8f, _ => 2.2f };
            float shift = Any(0, 6);
            if (bed == Bed.Lost && high < -2.9f)
            {
                SeaKind what = dice.Next(5) switch { 0 or 1 => SeaKind.Ribs, 2 => SeaKind.Jars, _ => SeaKind.Anchor };
                Put(new Vector2(middle.X, middle.Y), what, what == SeaKind.Ribs ? Any(0.9f, 1.35f) : Any(1.1f, 1.7f));
            }
            int most = (int)(reach * reach * slim * Mathf.Pi / (space * space));
            for (int n = 0; n < most; n++)
            {
                float out_ = Mathf.Sqrt((n + 0.5f) / most), round = n * 2.39996f;
                // Its edge has bays and tongues.
                float edge = 0.78f + 0.22f * Mathf.Sin(round * 3 + shift) + 0.12f * Mathf.Sin(round * 7 + shift * 2);
                if (out_ > edge || dice.NextSingle() < 0.12f + 0.45f * out_ * out_) continue;
                Vector2 off = new Vector2(Mathf.Cos(round) * out_ * reach, Mathf.Sin(round) * out_ * reach * slim).Rotated(turn) + new Vector2(Any(-0.8f, 0.8f), Any(-0.8f, 0.8f));
                float luck = dice.NextSingle();
                foreach ((SeaKind kind, float part, float least, float largest, float outer) in Mixes[bed])
                {
                    if ((luck -= part) > 0) continue;
                    if (out_ <= outer) Put(middle + off, kind, Mathf.Lerp(largest, least, Mathf.Clamp(out_ * 0.8f + Any(-0.3f, 0.4f), 0, 1)));
                    break;
                }
            }

            void Put(Vector2 at, SeaKind kind, float size)
            {
                if (at.X < 2 || at.Y < 2 || at.X > land.MapWide - 2 || at.Y > land.MapHigh - 2) return;
                float y = land.HeightAt(at.X, at.Y), tall = SeaShapes.HeightOf(kind);
                if (y > Highest) return;
                bool bends = SeaShapes.Bends(kind);
                // Where tanks come only low things lie. Below that nothing reaches up to the hulls of the ships at the lowest water.
                if (y > Wade) { if (bends ? kind == SeaKind.Kelp : tall * size > 0.52f) { if (bends || tall > 1.2f) return; size = Math.Max(0.25f, 0.5f / tall); } }
                else if (!bends) { float room = y < -2.2f ? -1.12f - y : -0.35f - y; if (tall * size > room) { if (room / tall < 0.4f) return; size = room / tall; } }
                float slope = Math.Max(Math.Abs(land.HeightAt(at.X + 1.5f, at.Y) - land.HeightAt(at.X - 1.5f, at.Y)), Math.Abs(land.HeightAt(at.X, at.Y + 1.5f) - land.HeightAt(at.X, at.Y - 1.5f)));
                if (slope > 2.4f) return;
                int point = ((int)at.Y + Landscape.Beyond) * land.Wide + (int)at.X + Landscape.Beyond;
                if (paved >= 0 && share != null && share[paved / 4][point * 4 + paved % 4] > 40) return;
                for (int z = (int)at.Y / Cell - 1; z <= (int)at.Y / Cell + 1; z++) for (int x = (int)at.X / Cell - 1; x <= (int)at.X / Cell + 1; x++)
                    foreach (Landscape.Thing thing in stands[(x, z)]) if (new Vector2(thing.X - at.X, thing.Z - at.Y).LengthSquared() < 5) return;
                list.Add(new Item(kind, new Vector3(at.X, y - 0.02f - slope * 0.05f, at.Y), size, dice.NextSingle() * Mathf.Tau, dice.NextSingle()));
            }
        }
    }
}
