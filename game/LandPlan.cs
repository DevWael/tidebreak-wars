using Godot;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

/// <summary>What lies on a field. The numbers are those of ground_fields.gdshaderinc.</summary>
public enum Crop : byte { None, Ploughed, Wheat, Stubble, Hay, Young, Greens, Paddy, Rice, RiceGold, Salt, Rape, Pasture, Orchard, Clover, Cane }

/// <summary>
/// The land that people have made: fields and what stands between them, gardens and yards, poles along the ways, boats on the beach, what lies under
/// the trees. It follows from the map alone, so it is the same in every match and on every computer, and it is worked out once, beside the menu. Only
/// for the eye: no rule knows of it, and it goes flat where something drives or is built. See docs/rich-land.md.
/// </summary>
public sealed partial class LandPlan
{
    /// <summary>One thing: a shape of LandShapes, and where.</summary>
    /// <param name="Floats">It lies on the beach, and swims when the water comes.</param>
    public readonly record struct Put(string Shape, float X, float Y, float Z, float Turn, float Size, float Shade, float Tilt = 0, bool Floats = false);

    /// <param name="Turn">Of its rows: 0 is from west to east.</param>
    /// <param name="Area">In square metres.</param>
    public readonly record struct Field(Crop Crop, Vector2 Middle, float Turn, float Area, float Luck);

    public readonly List<Put> Things = [];
    public readonly List<Field> Fields = [];
    /// <summary>Fruit trees and single ones on the meadows, for Planting: names that only Flora knows.</summary>
    public readonly List<Landscape.Thing> Trees = [];
    /// <summary>One point for each 2 m of the painted world: crop and luck, the way of its rows, how far it is to its edge, and how much people have trodden there.</summary>
    public readonly byte[] Paint;
    public readonly int PaintWide, PaintHigh;

    public const int Cell = 2; // m, as in the rules
    private const int Off = Landscape.Beyond / Cell;
    private readonly Landscape _land;
    private readonly LandStyle _style;
    private readonly MapPlan _plan;
    private readonly Random _dice;
    private readonly int _wide, _high;    // of the grid: the whole painted world
    private readonly Kinds _kind;         // of each cell, of the rules inside of the map and of the picture outside
    private readonly float[] _ground;     // m
    private readonly bool[] _free;        // level, dry and green: here one can sow
    private readonly bool[] _taken;       // by a field or by a thing
    private readonly bool[] _kept;        // for bases, vents and forts: nothing stands there
    private readonly short[] _road;       // cells to the nearest way, up to 60
    private readonly int[] _way;          // and which cell of it that is
    private readonly short[] _sea;        // cells to the nearest ground that floods, up to 60
    private const float Dry = Landscape.FloodLine;

    /// <summary>Development only, --bare-land: without any of it, to compare.</summary>
    private static readonly bool _none = OS.GetCmdlineUserArgs().Contains("--bare-land");

    public LandPlan(Landscape land, string title)
    {
        (_land, _style, _plan) = (land, LandStyle.Of(land.Id), MapFile.Plan(title));
        _dice = new Random(title.Aggregate(29, (sum, letter) => unchecked(sum * 31 + letter)));
        (_wide, _high) = (land.Wide / Cell, land.High / Cell);
        (PaintWide, PaintHigh) = (_wide, _high);
        int all = _wide * _high;
        (_kind, _ground, _free, _taken, _kept, _road, _way, _sea, Paint) = (new Kinds(all), new float[all], new bool[all], new bool[all], new bool[all], new short[all], new int[all], new short[all], new byte[all * 4]);
        if (_none || _plan.Practice) return;
        Read();
        FindHomes();
        Sow();
        Border();
        Settle();
        Lanes(); // LandPlan.Street.cs
        Bank();
        Known();
        Line();
        Cross();
        Shore();
        Woods();
        OldWar();
        Tread();
        Homely(); // LandPlan.Base.cs
        Remember(); // LandPlan.Place.cs
        Trodden();
        Groups(HomeStyle.Of(land.Id).Number);
        Edges(HomeStyle.Of(land.Id).Number);
        Shade();
        (_line, _far) = (null, null);
    }

    // ---- The ground ----

    private int At(float x, float z) => Math.Clamp((int)((z + Landscape.Beyond) / Cell), 0, _high - 1) * _wide + Math.Clamp((int)((x + Landscape.Beyond) / Cell), 0, _wide - 1);
    private int At(Vector2 at) => At(at.X, at.Y);
    private Vector2 Middle(int cell) => new((cell % _wide + 0.5f) * Cell - Landscape.Beyond, (cell / _wide + 0.5f) * Cell - Landscape.Beyond);
    private float Any(float from, float to) => from + (to - from) * _dice.NextSingle();
    private bool Chance(float share) => _dice.NextSingle() < share;
    private T One<T>(IReadOnlyList<T> of) => of[_dice.Next(of.Count)];

    private static bool IsGreen(string kind) => kind is "grass" or "field" or "farm" or "meadow" or "plain" or "grove" or "snow" or "desert";
    private static bool IsWood(string kind) => kind is "forest" or "jungle" or "mangrove";
    private bool Inside(Vector2 at) => at.X > 2 && at.Y > 2 && at.X < _land.MapWide - 2 && at.Y < _land.MapHigh - 2;

    private void Read()
    {
        (int wide, _, _, byte[] kinds) = MapFile.Read(_land.Id);
        int inWide = _land.MapWide / Cell, inHigh = _land.MapHigh / Cell;
        byte[][] share = _land.Shares!;
        Parallel.For(0, _high, z =>
        {
            for (int x = 0; x < _wide; x++)
            {
                int cell = z * _wide + x, mapX = x - Off, mapZ = z - Off, point = (z * Cell * _land.Wide + x * Cell) * 4;
                _ground[cell] = _land.PointHeight(x * Cell, z * Cell);
                if (mapX >= 0 && mapZ >= 0 && mapX < inWide && mapZ < inHigh) { _kind[cell] = GroundKind.All[kinds[mapZ * wide + mapX]].Id; continue; }
                // Outside of the map the picture says what it is.
                int most = 0, best = 0;
                for (int n = 0; n < 8; n++) if (share[n / 4][point + n % 4] is var much && much > most) (most, best) = (much, n);
                _kind[cell] = _land.Palette[best] switch { 1 or 7 => "grass", 6 => "field", 10 => "forest", 15 => "jungle", 2 => "rock", 11 => "wall", 8 => "snow", 12 => "desert", 4 => "mud", 13 => "gravel", _ => "sand" };
            }
        });
        Spread(_road, c => _kind[c] == "road", _way);
        Spread(_sea, c => _ground[c] < Dry - 0.2f, null);
        short[] thick = _far = new short[_wide * _high];
        Spread(thick, c => IsWood(_kind[c]) || _kind[c] is "hedge" or "wall" or "block" or "ruin" or "house" or "rock" or "reeds", null);
        Parallel.For(3, _high - 3, z =>
        {
            for (int x = 3; x < _wide - 3; x++)
            {
                int c = z * _wide + x;
                float high = _ground[c];
                // Black earth is farmed although the river comes over it: that is why it is black.
                bool farm = _kind[c] == "farm" || _style.Nile && _kind[c] == "grove"; // clover grows under date palms too
                if (high < (farm ? 0.5f : Dry + 0.45f) || !farm && !IsGreen(_kind[c]) || _style.Nile && _kind[c] is not ("farm" or "grove" or "grass" or "field" or "meadow") || _road[c] < 2 || thick[c] < 2 && !(farm && _style.Nile)) continue;
                if (Math.Abs(_ground[c + 2] - _ground[c - 2]) + Math.Abs(_ground[c + 2 * _wide] - _ground[c - 2 * _wide]) > 2.3f) continue;
                // On dunes only the hollows are tilled: the crest is dry.
                if (_style.Dry && high > 0.35f + (_ground[Math.Max(c - 7, 0)] + _ground[Math.Min(c + 7, _ground.Length - 1)] + _ground[Math.Max(c - 7 * _wide, 0)] + _ground[Math.Min(c + 7 * _wide, _ground.Length - 1)]) / 4) continue;
                // What the picture shows bare is no field, whatever the rules call it.
                int point = (z * Cell * _land.Wide + x * Cell) * 4, green = 0;
                for (int n = 0; n < 8; n++) if (_land.Palette[n] is 1 or 7 or 6 or 8 or 12 or 15) green += share[n / 4][point + n % 4];
                _free[c] = farm || green > 120;
            }
        });
        foreach (StartPlace start in _plan.Starts) Clear(start.Land, BaseOf(start));
        foreach (int[] place in _plan.Vents.SelectMany(v => v.Places).SelectMany(p => p).Concat(_plan.Salvage.SelectMany(s => s).SelectMany(s => s)))
        {
            Clear(place, 13);
            _fights.Add((new Vector2(place[0], place[1]) / 1000, 85));
        }
        foreach (FortPlace fort in _plan.Forts ?? [])
        {
            // A fortress as large as a town has people in its streets: there only its middle and its gates stay free.
            Clear(fort.Place, fort.Reach > 80 ? 30 : fort.Reach * 2 + 6);
            _fights.Add((new Vector2(fort.Place[0], fort.Place[1]) / 1000, fort.Reach * 2 + 55));
            if (fort.Reach <= 80) continue;
            foreach (int[] gate in fort.Gates ?? []) Clear(gate, 16);
            _towns.Add((new Vector2(fort.Place[0], fort.Place[1]) / 1000, fort.Reach * 2 + 6));
        }

        void Clear(int[] place, float reach)
        {
            var middle = new Vector2(place[0], place[1]) / 1000;
            for (float z = -reach; z <= reach; z += Cell)
                for (float x = -reach; x <= reach; x += Cell) if (x * x + z * z < reach * reach) _taken[At(middle.X + x, middle.Y + z)] = _kept[At(middle.X + x, middle.Y + z)] = true;
        }
    }

    /// <summary>Development only: how much of each ground there is, by its height.</summary>
    internal string Grounds() => string.Join(", ", Enumerable.Range(0, _kind.Length).Where(c => Middle(c) is var at && at.X > 0 && at.Y > 0 && at.X < _land.MapWide && at.Y < _land.MapHigh && _ground[c] > 0.2f)
        .GroupBy(c => (_kind[c], Height: MathF.Floor(_ground[c] * 2) / 2)).Where(g => g.Count() > 60).OrderBy(g => g.Key).Select(g => $"{g.Key.Item1} {g.Key.Height}: {g.Count()}"));

    private readonly List<(Vector2 Middle, float Reach)> _towns = []; // behind walls: streets and houses, no fields
    private bool InTown(Vector2 at) // asked for each cell of the map, so it makes nothing
    {
        foreach ((Vector2 middle, float reach) in _towns) if ((middle - at).LengthSquared() < reach * reach) return true;
        return false;
    }

    /// <summary>How far around a start place nothing stands, in m.</summary>
    private static float BaseOf(StartPlace start) => Math.Max(46, start.LandReach * 2 + 8);

    /// <summary>How far it is from here to the nearest base, in m: around it the land stays calm, because there one builds, and there the armies gather.</summary>
    private float ToBase(Vector2 at) => _plan.Starts.Length == 0 ? 999 : _plan.Starts.Min(s => (new Vector2(s.Land[0], s.Land[1]) / 1000 - at).Length() - BaseOf(s));

    // Room for work that is needed again and again while a land is worked out, as large as the map. It goes with the last step.
    private int[]? _line;
    private short[]? _far;

    /// <summary>For each cell how many cells it is to the nearest one that is like this, up to 60.</summary>
    private void Spread(short[] far, Func<int, bool> like, int[]? which)
    {
        const short most = 60;
        // Every place comes once at most: the nearest reach it first.
        int[] line = _line ??= new int[far.Length];
        int count = 0;
        Array.Fill(far, most);
        for (int c = 0; c < far.Length; c++) if (like(c)) { far[c] = 0; if (which != null) which[c] = c; line[count++] = c; }
        for (int n = 0; n < count; n++)
        {
            int c = line[n], x = c % _wide, z = c / _wide;
            if (far[c] >= most - 1) continue;
            if (x > 0) Next(c - 1);
            if (x < _wide - 1) Next(c + 1);
            if (z > 0) Next(c - _wide);
            if (z < _high - 1) Next(c + _wide);

            void Next(int to)
            {
                if (far[to] <= far[c] + 1) return;
                far[to] = (short)(far[c] + 1);
                if (which != null) which[to] = which[c];
                line[count++] = to;
            }
        }
    }

    // ---- Fields ----

    private short[] _plot = [];   // for each cell the number of its field + 1
    private bool[] _torn = [];    // its edge is here because of a stone, a dip or a pond, and nobody builds a wall around those
    private float[] _edge = [];   // m to the edge of its field

    /// <summary>
    /// The land is cut up as people have done it: parishes, each with its own way of lying, in them blocks, and the blocks in strips. Borders wander a little,
    /// and end at woods, ways and shores. Some pieces stay as they are.
    /// </summary>
    private void Sow()
    {
        const float parish = 230;
        int across = (int)(_land.Wide / parish) + 3, down = (int)(_land.High / parish) + 3;
        var sites = new (Vector2 Middle, Vector2 Along, float Luck)[across * down];
        for (int n = 0; n < sites.Length; n++)
        {
            Vector2 at = new((n % across - 0.5f + Any(-0.32f, 0.32f)) * parish - Landscape.Beyond, (n / across - 0.5f + Any(-0.32f, 0.32f)) * parish - Landscape.Beyond);
            int cell = At(at);
            Vector2 to = at - Middle(_way[cell]);
            float turn = _road[cell] is > 1 and < 60 && to.Length() > 1 ? Mathf.Atan2(to.Y, to.X) + (Chance(0.5f) ? Mathf.Pi / 2 : 0) : Any(0, Mathf.Pi);
            sites[n] = (at, Vector2.FromAngle(turn), _dice.NextSingle());
        }
        short[] shut = _far!;
        Spread(shut, c => !_free[c] || _taken[c] || InTown(Middle(c)), null);
        _torn = new bool[_wide * _high];
        (_plot, _edge) = (new short[_wide * _high], new float[_wide * _high]);
        var key = new long[_wide * _high];
        float tall = _style.Long, wide = _style.Wide;
        Parallel.For(0, _high, z =>
        {
            for (int x = 0; x < _wide; x++)
            {
                int c = z * _wide + x;
                if (shut[c] == 0) continue;
                Vector2 p = Middle(c);
                p += new Vector2(Landscape.Noise(p.X, p.Y, 74, 51), Landscape.Noise(p.X, p.Y, 74, 52)) * 7 + new Vector2(Landscape.Noise(p.X, p.Y, 23, 53), Landscape.Noise(p.X, p.Y, 23, 54)) * 1.6f;
                int column = (int)((p.X + Landscape.Beyond) / parish + 0.5f), row = (int)((p.Y + Landscape.Beyond) / parish + 0.5f), best = 0;
                float first = float.MaxValue, second = float.MaxValue;
                for (int dz = -1; dz <= 2; dz++)
                    for (int dx = -1; dx <= 2; dx++)
                    {
                        if (column + dx < 0 || row + dz < 0 || column + dx >= across || row + dz >= down) continue;
                        int n = (row + dz) * across + column + dx;
                        float far = (sites[n].Middle - p).Length();
                        if (far < first) (second, first, best) = (first, far, n); else second = Math.Min(second, far);
                    }
                (Vector2 middle, Vector2 along, float luck) = sites[best];
                float u = (p - middle).Dot(along), v = (p - middle).Dot(new Vector2(-along.Y, along.X));
                // Rows of blocks, each shifted, each cut into strips that lie along it or across.
                int j = Mathf.FloorToInt(v / tall + luck);
                float fv = v / tall + luck - j;
                float shift = Hash(best, j, 1), i = Mathf.Floor(u / tall + shift), fu = u / tall + shift - i;
                float left = i == 0 ? 0 : 0.16f * (Hash(best, j, (int)i * 7 + 2) - 0.5f), right = 0.16f * (Hash(best, j, (int)i * 7 + 9) - 0.5f);
                fu = (fu - left) / (1 + right - left);
                bool lies = Hash(best, j * 31 + (int)i, 3) < 0.6f;
                int strips = Math.Max(1, (int)MathF.Round(tall / wide * (0.65f + 0.9f * Hash(best, j * 31 + (int)i, 4))));
                float t = lies ? fv : fu;
                int k = 0;
                float near = Math.Min(Math.Min(fu, 1 - fu), Math.Min(fv, 1 - fv));
                for (int cut = 1; cut < strips; cut++)
                {
                    float at = (cut + 0.36f * (Hash(best * 7 + cut, j * 31 + (int)i, 5) - 0.5f)) / strips;
                    if (t > at) k = cut;
                    near = Math.Min(near, Math.Abs(t - at));
                }
                _edge[c] = Math.Min(Math.Min(near * tall, (second - first) / 2), shut[c] * Cell - 1.2f) - _style.Strip / 2;
                _torn[c] = shut[c] * Cell - 1.2f < Math.Min(near * tall, (second - first) / 2) && _road[c] > 7;
                key[c] = ((((long)best * 4096 + j + 2048) * 4096 + (int)i + 2048) * 32 + k) * 2 + (lies ? 1 : 0);
            }
        });
        // Which of them are large enough, and what grows there.
        var pieces = new Dictionary<long, (int Cells, Vector2 Sum, float Deep)>();
        for (int c = 0; c < key.Length; c++) if (key[c] != 0 && _edge[c] > 0) { var one = pieces.GetValueOrDefault(key[c]); pieces[key[c]] = (one.Cells + 1, one.Sum + Middle(c), Math.Max(one.Deep, _edge[c])); }
        var numbers = new Dictionary<long, short>();
        foreach ((long of, (int cells, Vector2 sum, float deep)) in pieces.OrderBy(p => p.Key))
        {
            float area = cells * Cell * Cell;
            if (area < _style.Least * _style.Least || area > 17 * deep * deep && !_style.Nile) continue; // too small, or what is left between other things and has no shape
            Vector2 middle = sum / cells;
            float home = Homes.Count == 0 ? 300 : Homes.Min(h => (h.Place - middle).Length()), high = _land.HeightAt(middle.X, middle.Y);
            if (_style.Dry && home > 70 && _kind[At(middle)] is "desert" or "dune") continue; // green is only where somebody brings water
            // Far from every house, high up and on the capes it stays open.
            if (_style.Tilled == 0 || _dice.NextSingle() > _style.Tilled + (home < 110 ? 0.25f : 0) - 0.0011f * Math.Max(0, home - 160) - 0.035f * Math.Max(0, high - 9)) continue;
            (Vector2 _, Vector2 along, _) = sites[(int)(of / 2 / 32 / 4096 / 4096)];
            float turn = Mathf.PosMod(Mathf.Atan2(along.Y, along.X) + ((of & 1) == 1 ? 0 : Mathf.Pi / 2), Mathf.Pi);
            Crop crop = _style.Choose(_dice.NextSingle(), home, area, IsCalm(middle));
            float luck = _dice.NextSingle();
            if (crop == Crop.Orchard) luck = _style.Vines > luck ? 0.64f + 0.35f * luck / _style.Vines : 0.6f * luck;
            Fields.Add(new Field(crop, middle, Along(crop, middle, turn), area, luck));
            numbers[of] = (short)Fields.Count;
        }
        Parallel.For(0, _high, z =>
        {
            for (int c = z * _wide; c < (z + 1) * _wide; c++)
            {
                if (key[c] == 0 || !numbers.TryGetValue(key[c], out short number)) continue;
                _plot[c] = number;
                Field field = Fields[number - 1];
                (Paint[c * 4], Paint[c * 4 + 1], Paint[c * 4 + 2]) = ((byte)((int)field.Crop * 16 + (int)(field.Luck * 15.99f)), (byte)(field.Turn / Mathf.Pi * 255.99f), (byte)Math.Clamp(128 + _edge[c] * 8, 1, 255)); // 1/8 m
                if (_edge[c] > -0.5f) _taken[c] = true;
            }
        });

        static float Hash(int a, int b, int c) => Flora.Luck(a * 3.13f + c * 0.625f, b * 1.875f + c * 17.5f, c);
    }

    /// <summary>Here battles happen: around bases, vents, what can be salvaged, and forts. The land is plain there, and rich in the corners of the map.</summary>
    private bool IsCalm(Vector2 at)
    {
        if (ToBase(at) < Calm) return true;
        foreach ((Vector2 middle, float reach) in _fights) if ((middle - at).LengthSquared() < reach * reach) return true;
        return false;
    }

    private readonly List<(Vector2 Middle, float Reach)> _fights = [];

    private const float Calm = 60; // m around a base without borders and bright crops

    private readonly Dictionary<(int, int), List<Vector2>> _borders = []; // what stands between fields, by squares of 6 m
    private bool Crowded(Vector2 at, float room)
    {
        int x = Mathf.FloorToInt(at.X / 6), z = Mathf.FloorToInt(at.Y / 6);
        for (int n = 0; n < 9; n++) if (_borders.TryGetValue((x + n % 3 - 1, z + n / 3 - 1), out var list)) foreach (Vector2 one in list) if ((one - at).LengthSquared() < room * room) return true;
        return false;
    }

    /// <summary>Hedges, walls and fences between the fields, with gates. Each is followed along its edge from where it begins.</summary>
    private void Border()
    {
        const float part = 4.0f;
        var gates = new bool[Fields.Count + 1];
        for (int c = 3 * _wide + 3; c < _plot.Length - 3 * _wide - 3; c++)
        {
            int number = _plot[c];
            if (number == 0 || Math.Abs(_edge[c]) > 1.2f) continue;
            Field field = Fields[number - 1];
            bool wild = Landscape.Noise(field.Middle.X, field.Middle.Y, 260, 77) > 0.05f;
            if (_style.BorderOf(field.Crop, field.Luck, wild) is not { } with || ToBase(field.Middle) < Calm || with != "palms" && (field.Area < 420 || IsCalm(field.Middle) && field.Luck > 0.3f)) continue; // a hedge around a corner of land is no field
            if (Onto(Middle(c), number) is not { } start || Crowded(start.At, part * 0.93f)) continue;
            var chain = new List<Action>();
            bool tied = false; // it meets another one
            foreach (int side in (ReadOnlySpan<int>)[1, -1])
            {
                Vector2 at = start.At, ahead = new Vector2(-start.Out.Y, start.Out.X) * side;
                for (int n = 0; n < 60; n++)
                {
                    // The next one begins where this one ends.
                    if (Onto(at + ahead * part * (n == 0 && side == 1 ? 0 : 1), number) is not { } next) break;
                    if (Crowded(next.At, part * 0.80f)) { tied = true; break; }
                    Vector2 way = new Vector2(-next.Out.Y, next.Out.X) * side;
                    if (n > 0 && way.Dot(ahead) < 0.2f) way = ahead;
                    int cell = At(next.At);
                    (at, ahead) = (next.At, way);
                    int x = Mathf.FloorToInt(at.X / 6), z = Mathf.FloorToInt(at.Y / 6);
                    if (!_borders.TryGetValue((x, z), out var list)) _borders[(x, z)] = list = [];
                    list.Add(at);
                    if (with == "palms")
                    {
                        // Date palms along the water, on one side of a field.
                        if (side == 1 && n < 14 && n % 2 == 0 && _road[cell] > 2 && _ground[cell] > 0.5f && new Landscape.Thing("palm", at.X + Any(-0.7f, 0.7f), at.Y + Any(-0.7f, 0.7f), Any(0.75f, 1.1f), Any(0, 6), 0.2f) is var palm) chain.Add(() => Trees.Add(palm));
                        continue;
                    }
                    if (_torn[cell] || !_free[cell] && _road[cell] < 2 || _ground[cell] < Dry + 0.1f) continue;
                    bool gate = !gates[number] && n > 1 && _road[cell] < 9;
                    if (gate) gates[number] = true;
                    else if (Chance(_style.Gaps)) continue;
                    if (with == "hedge" && !gate && Chance(0.28f) && !IsCalm(at))
                    {
                        var tree = new Landscape.Thing(Chance(0.035f) ? "lone" : "hedgerow", at.X + Any(-0.6f, 0.6f), at.Y + Any(-0.6f, 0.6f), Any(0.62f, 0.95f), Any(0, 6), 0.25f);
                        chain.Add(() => Trees.Add(tree));
                    }
                    (string shape, Vector2 place, float turn, float size) = (gate ? "gate" : with == "hedge" && Chance(0.5f) ? "hedge-b" : with, at, -Mathf.Atan2(way.Y, way.X) + (Chance(0.5f) ? Mathf.Pi : 0), with == "hedge" ? Any(0.86f, 1.0f) : 1.07f);
                    chain.Add(() => Add(shape, place, turn, size, along: way));
                }
            }
            // A few m of hedge that lead from nowhere to nowhere are only in the way of the eye.
            if (tied || chain.Count > 6) foreach (Action one in chain) one();
        }
        foreach ((Field field, int number) in Fields.Select((f, n) => (f, n + 1)).ToArray()) Fill(field, number);

        // The nearest place on the line just outside of a field, and which way is out there.
        (Vector2 At, Vector2 Out)? Onto(Vector2 at, int number)
        {
            Vector2 out_ = default;
            for (int n = 0; n < 3; n++)
            {
                float here = EdgeAt(at, number);
                out_ = new Vector2(EdgeAt(at - new Vector2(1.5f, 0), number) - EdgeAt(at + new Vector2(1.5f, 0), number), EdgeAt(at - new Vector2(0, 1.5f), number) - EdgeAt(at + new Vector2(0, 1.5f), number));
                if (out_.LengthSquared() < 0.01f) return null;
                out_ = out_.Normalized();
                at += out_ * Math.Clamp(here + 0.7f, -3, 3);
            }
            return Math.Abs(EdgeAt(at, number) + 0.7f) < 0.8f ? (at, out_) : null;
        }
    }

    /// <summary>m to the edge of a field, between the middles of the cells. Outside of it less than 0.</summary>
    private float EdgeAt(Vector2 at, int number)
    {
        float x = (at.X + Landscape.Beyond) / Cell - 0.5f, z = (at.Y + Landscape.Beyond) / Cell - 0.5f;
        int left = Math.Clamp((int)x, 0, _wide - 2), top = Math.Clamp((int)z, 0, _high - 2);
        x -= left;
        z -= top;
        float One(int c) => _plot[c] == number ? _edge[c] : -Math.Max(1.6f, Math.Abs(_edge[c]) + _style.Strip);
        int c = top * _wide + left;
        return Mathf.Lerp(Mathf.Lerp(One(c), One(c + 1), x), Mathf.Lerp(One(c + _wide), One(c + _wide + 1), x), z);
    }

    public const byte Laid = 118; // of 255: so deep a track stays in corn

    /// <summary>How deep the track of a vehicle stays here to the end of the match, of 255: corn does not stand up again, and grass only half.</summary>
    public byte SoftAt(float x, float z)
    {
        if (_plot.Length == 0) return 0;
        int c = At(x, z);
        if (_plot[c] > 0 && _edge[c] > 0) return Fields[_plot[c] - 1].Crop is Crop.Ploughed or Crop.Salt or Crop.Stubble or Crop.Orchard or Crop.Pasture ? (byte)46 : Laid;
        return _kind[c] is "grass" or "meadow" or "field" ? (byte)46 : (byte)0;
    }

    /// <summary>An orchard of this luck is a vineyard, and no tree stands in it. undergrowth.gdshader and ground_fields.gdshaderinc ask the same.</summary>
    public static bool IsVines(in Field field) => field.Crop == Crop.Orchard && (int)(field.Luck * 15.99f) > 9;

    /// <summary>Who ploughs goes along a slope and not up and down. Less than 3 in 100 is no slope.</summary>
    private float Along(Crop crop, Vector2 middle, float turn)
    {
        if (crop is not (Crop.Ploughed or Crop.Young or Crop.Orchard or Crop.Greens or Crop.Stubble or Crop.Wheat)) return turn;
        Vector2 up = new(_land.HeightAt(middle.X + 14, middle.Y) - _land.HeightAt(middle.X - 14, middle.Y), _land.HeightAt(middle.X, middle.Y + 14) - _land.HeightAt(middle.X, middle.Y - 14));
        return up.Length() < 28 * 0.03f ? turn : Mathf.PosMod(Mathf.Atan2(up.X, -up.Y), Mathf.Pi);
    }

    /// <summary>Something that burns well grows or lies here.</summary>
    public bool Burns(float x, float z)
    {
        if (_plot.Length == 0 || x < 0 || z < 0) return false;
        int c = At(x, z);
        return _plot[c] > 0 && _edge[c] > 0.5f && Fields[_plot[c] - 1].Crop is Crop.Wheat or Crop.Stubble or Crop.Hay or Crop.RiceGold;
    }

    /// <summary>What stands on a field.</summary>
    private void Fill(Field field, int number)
    {
        string hay = _style.Hay;
        bool bales = hay == "bale";
        if (IsCalm(field.Middle)) return;
        switch (field.Crop)
        {
            case Crop.Stubble or Crop.Hay:
                if (field.Luck < 0.25f) break; // it is brought in already
                Rows(field, number, hay == "haystack" ? 24 : bales ? 12 : field.Crop == Crop.Hay ? 8.5f : 7, hay == "haystack" ? 26 : bales ? 15 : 8, 3.5f, (at, turn) => { if (Chance(0.8f)) Add(field.Crop == Crop.Stubble && !bales && hay != "haystack" ? "stook" : hay, at, turn + Any(-0.5f, 0.5f), Any(0.92f, 1.1f)); });
                if (hay != "haystack") Spot(bales ? "bales" : "haystack", 1, 5, 1);
                Spot("cart", 0.4f, 5, 1.1f);
                break;
            case Crop.Orchard:
                Rows(field, number, 7.2f, 7.2f, 2.6f, (at, turn) => { if (Chance(0.92f) && new Landscape.Thing("orchard", at.X, at.Y, Any(0.8f, 1.05f), Any(0, 6), 0.1f) is var tree && !IsVines(field)) Trees.Add(tree); }); // no text
                Spot("hives", 0.5f, 3, 1);
                Spot("cart", 0.3f, 3, 1.1f);
                break;
            case Crop.Salt:
                Rows(field, number, 9, 7, 3, (at, turn) => { if (Chance(0.45f)) Add("salt", at, turn, Any(0.8f, 1.15f)); });
                break;
            case Crop.Rice or Crop.Paddy when _style.Homes.ContainsKey("delta-house") && field.Luck < 0.4f:
                Spot("wheel", 0.6f, 3.5f, 1.1f);
                break;
            case Crop.Wheat or Crop.Young or Crop.Greens:
                Spot("scarecrow", 0.3f, 6, 1.25f);
                break;
            case Crop.Pasture:
                Spot("trough", 0.7f, 2.5f, 1.1f);
                Spot(bales ? "bales" : hay, 0.4f, 4, 1);
                for (int n = 0; n < 2; n++) if (Chance(0.18f) && Free(6) is { } at) Trees.Add(new Landscape.Thing("lone", at.X, at.Y, Any(0.8f, 1.15f), Any(0, 6), 0.3f));
                break;
        }

        void Spot(string shape, float chance, float deep, float size) { if (Chance(chance) && Free(deep) is { } at) Add(shape, at, -field.Turn + Any(-0.4f, 0.4f), size); }
        Vector2? Free(float deep)
        {
            float reach = MathF.Sqrt(field.Area);
            for (int n = 0; n < 12; n++)
            {
                Vector2 at = field.Middle + new Vector2(Any(-1, 1), Any(-1, 1)) * reach;
                if (_plot[At(at)] == number && _edge[At(at)] > deep) return at;
            }
            return null;
        }
    }

    /// <summary>Something in rows all over a field.</summary>
    private void Rows(Field field, int number, float lane, float step, float deep, Action<Vector2, float> put)
    {
        Vector2 along = Vector2.FromAngle(field.Turn), across = new(-along.Y, along.X);
        float reach = Math.Min(90, MathF.Sqrt(field.Area) * 1.5f), begin = Any(0, step);
        for (float v = -reach; v < reach; v += lane)
            for (float u = -reach + begin; u < reach; u += step)
            {
                Vector2 at = field.Middle + along * (u + Any(-0.12f, 0.12f) * step) + across * (v + Any(-0.5f, 0.5f));
                if (_plot[At(at)] == number && _edge[At(at)] > deep) put(at, -field.Turn);
            }
    }

    // ---- One thing ----

    /// <param name="along">It is long and follows the ground this way.</param>
    private void Add(string shape, Vector2 at, float turn, float size = 1, bool floats = false, Vector2? along = null)
    {
        if (_kept[At(at)] || along == null && !floats && !Stands(shape, at)) return;
        float high = _land.HeightAt(at.X, at.Y), tilt = 0;
        if (along is { } way)
        {
            Vector2 front = new(Mathf.Cos(-turn), Mathf.Sin(-turn)); // where its right end is
            float a = _land.HeightAt(at.X + front.X * 2, at.Y + front.Y * 2), b = _land.HeightAt(at.X - front.X * 2, at.Y - front.Y * 2);
            (high, tilt) = ((a + b + high) / 3, Mathf.Atan2(a - b, 4));
        }
        Things.Add(new Put(shape, at.X, high, at.Y, turn, size, Any(0.88f, 1.10f), tilt, floats));
    }

    /// <summary>Whether the ground carries it. On a cliff or the edge of the shore its foot would hang in the air, and a haystack sticks to no rock. What grows holds on to steeper ground.</summary>
    private bool Stands(string shape, Vector2 at)
    {
        float around = shape == "pillbox" ? 3.2f : 1.8f, falls = shape is "ferns" or "caps" or "stones" or "stump" or "bamboo" ? 2.6f : 1, high = _land.HeightAt(at.X, at.Y);
        for (int way = 0; way < 8; way++)
        {
            Vector2 off = at + Vector2.FromAngle(way * Mathf.Tau / 8) * around;
            if (Mathf.Abs(_land.HeightAt(off.X, off.Y) - high) > falls) return false;
        }
        return true;
    }

    /// <summary>Puts it where nothing is yet.</summary>
    private bool Set(string shape, Vector2 at, float turn, float room, float size = 1, bool floats = false, bool onRoad = false)
    {
        for (float z = -room; z <= room; z += 1.8f)
            for (float x = -room; x <= room; x += 1.8f)
            {
                int c = At(at.X + x, at.Y + z);
                if (_taken[c] || !floats && _ground[c] < Dry + 0.1f || !onRoad && _road[c] < 2 || _kind[c] is "house" or "wall" or "block" or "ruin" or "hedge" or "jungle" or "forest") return false;
            }
        if (!floats && !Stands(shape, at)) return false;
        Add(shape, at, turn, size, floats);
        Take(at, room);
        return true;
    }

    private void Take(Vector2 at, float room)
    {
        for (float z = -room; z <= room; z += 1.8f)
            for (float x = -room; x <= room; x += 1.8f) _taken[At(at.X + x, at.Y + z)] = true;
    }
}
