using Godot;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

/// <summary>
/// A simple picture of a map that has no NAME.view: smooth heights out of the cells of the rules, one material for each kind of
/// ground, and trees in the woods. Outside the map the land goes on as it is at the border. For tests and practice maps.
/// </summary>
internal sealed class PlainLand
{
    public readonly int Wide, High;
    public readonly float[] Height = [];
    public readonly byte[] Colour = []; // red, green, blue
    public readonly byte[][] Share = [];
    public readonly byte[] Palette = [255, 255, 255, 255, 255, 255, 255, 255];
    public readonly Landscape.Thing[] Things = [];
    public readonly byte[]? Ice;

    // In the order of assets/terrain, see tools/maps/pack.py.
    private static readonly string[] Materials = ["sand", "grass", "rock", "wet", "mud", "ripples", "soil", "meadow", "snow", "ice", "forest", "paving", "desert", "gravel", "salt", "jungle"];
    private static readonly Color[] Colours = [new("a8977a"), new("6b7345"), new("7d776d"), new("5d6058"), new("6d6456"), new("988b74"), new("6b5842"), new("7b7d52"), new("dfe6ec"), new("bed2dc"), new("4a5233"), new("8c8880"), new("c2a578"), new("8c8478"), new("d6d0be"), new("42562f")];
    private const int MostTrees = 20_000;

    private readonly int _wide, _high; // in cells
    private readonly float[] _cells;   // height in m
    private readonly byte[] _kind;

    private PlainLand(string id, bool small)
    {
        (_wide, _high, short[] ground, _kind) = MapFile.Read(id);
        (Wide, High) = (_wide * 2 + 2 * Landscape.Beyond, _high * 2 + 2 * Landscape.Beyond);
        _cells = [.. ground.Select(g => g / 1000f)];
        if (!small) _cells = Calm(_cells);
    }

    public const int CardStep = 2;

    /// <summary>The small picture for the choice of map, a point for every CardStep cells in both directions: colours, and heights as in a NAME.card.</summary>
    public static (Image Colour, Image Height, Image Ice) Card(string id)
    {
        const int step = CardStep;
        var land = new PlainLand(id, true);
        int wide = land._wide / step, high = land._high / step, frozen = Array.FindIndex(GroundKind.All, g => g.Id == "ice");
        byte[] colour = new byte[wide * high * 3], height = new byte[colour.Length], ice = new byte[colour.Length];
        for (int at = 0; at < wide * high; at++)
        {
            int cell = at / wide * step * land._wide + at % wide * step;
            Color ground = Colours[land.MaterialOf(cell)];
            (colour[at * 3], colour[at * 3 + 1], colour[at * 3 + 2]) = ((byte)ground.R8, (byte)ground.G8, (byte)ground.B8);
            height[at * 3] = height[at * 3 + 1] = height[at * 3 + 2] = (byte)Math.Clamp((land._cells[cell] + 8) * 16, 0, 255);
            if (land._kind[cell] == frozen) ice[at * 3] = ice[at * 3 + 1] = ice[at * 3 + 2] = 255;
        }
        Image Of(byte[] points) => Image.CreateFromData(wide, high, false, Image.Format.Rgb8, points);
        return (Of(colour), Of(height), Of(ice));
    }

    public PlainLand(string id) : this(id, false)
    {
        byte[] material = [.. Enumerable.Range(0, _cells.Length).Select(MaterialOf)];
        // A map can show eight materials. The rarest have to look like the most common one.
        int[] used = [.. material.CountBy(m => m).OrderByDescending(m => m.Value).ThenBy(m => m.Key).Take(8).Select(m => (int)m.Key)];
        for (int n = 0; n < used.Length; n++) Palette[n] = (byte)used[n];
        byte[] slot = [.. material.Select(m => (byte)Math.Max(0, Array.IndexOf(used, m)))];

        int ice = Array.FindIndex(GroundKind.All, g => g.Id == "ice");
        if (_kind.Contains((byte)ice)) Ice = new byte[Wide * High];
        (Height, Colour, Share) = (new float[Wide * High], new byte[Wide * High * 3], [new byte[Wide * High * 4], new byte[Wide * High * 4]]);
        Parallel.For(0, High, row =>
        {
            Span<float> share = stackalloc float[8];
            (int y, float fy) = Between(row, _high);
            for (int column = 0; column < Wide; column++)
            {
                (int x, float fx) = Between(column, _wide);
                int at = row * Wide + column;
                Height[at] = Smooth(column, row);
                share.Clear();
                float frozen = 0;
                for (int n = 0; n < 4; n++)
                {
                    int cell = Math.Min(y + n / 2, _high - 1) * _wide + Math.Min(x + n % 2, _wide - 1);
                    float part = (n % 2 == 0 ? 1 - fx : fx) * (n / 2 == 0 ? 1 - fy : fy);
                    share[slot[cell]] += part;
                    if (_kind[cell] == ice) frozen += part;
                }
                var colour = new Color(0, 0, 0);
                for (int n = 0; n < used.Length; n++)
                {
                    colour += Colours[used[n]] * share[n];
                    Share[n / 4][at * 4 + n % 4] = (byte)(share[n] * 255);
                }
                colour *= 1 + 0.07f * Landscape.Noise(column, row, 46, 5) + 0.05f * Landscape.Noise(column, row, 11, 6);
                (Colour[at * 3], Colour[at * 3 + 1], Colour[at * 3 + 2]) = ((byte)Math.Clamp(colour.R * 255, 0, 255), (byte)Math.Clamp(colour.G * 255, 0, 255), (byte)Math.Clamp(colour.B * 255, 0, 255));
                if (Ice != null) Ice[at] = (byte)(frozen * 255);
            }
        });
        Things = [.. Woods()];
    }

    /// <summary>The cell before a point of the picture and how far the point lies behind its middle, in cells.</summary>
    private static (int, float) Between(int point, int cells)
    {
        float at = Math.Clamp((point - Landscape.Beyond + 0.5f) / 2 - 0.5f, 0, cells - 1);
        return ((int)at, at - (int)at);
    }

    /// <summary>A smooth cover over the nine cells around a point.</summary>
    private float Smooth(int column, int row)
    {
        float x = (column - Landscape.Beyond + 0.5f) / 2, y = (row - Landscape.Beyond + 0.5f) / 2, sum = 0;
        int cx = (int)MathF.Floor(x), cy = (int)MathF.Floor(y);
        x -= cx + 0.5f;
        y -= cy + 0.5f;
        for (int dy = -1; dy <= 1; dy++)
        {
            float line = 0;
            int first = Math.Clamp(cy + dy, 0, _high - 1) * _wide;
            for (int dx = -1; dx <= 1; dx++) line += Weight(dx, x) * _cells[first + Math.Clamp(cx + dx, 0, _wide - 1)];
            sum += Weight(dy, y) * line;
        }
        return sum;

        static float Weight(int side, float off) => side == 0 ? 0.75f - off * off : 0.5f * (0.5f + side * off) * (0.5f + side * off);
    }

    /// <summary>The bumps that the practice maps have in every cell are for the rules. Here they would only cost triangles.</summary>
    private float[] Calm(float[] height)
    {
        const int reach = 3;
        var calm = new float[height.Length];
        Parallel.For(0, _high, y =>
        {
            for (int x = 0; x < _wide; x++)
            {
                float sum = 0, here = height[y * _wide + x];
                for (int dy = -reach; dy <= reach; dy++)
                    for (int dx = -reach; dx <= reach; dx++) sum += height[Math.Clamp(y + dy, 0, _high - 1) * _wide + Math.Clamp(x + dx, 0, _wide - 1)];
                float even = sum / ((2 * reach + 1) * (2 * reach + 1));
                calm[y * _wide + x] = Mathf.Lerp(here, even, Mathf.SmoothStep(0.40f, 0.15f, Math.Abs(here - even)));
            }
        });
        return calm;
    }

    private byte MaterialOf(int cell)
    {
        float height = _cells[cell];
        int x = cell % _wide, y = cell / _wide;
        float slope = Math.Max(Math.Abs(_cells[y * _wide + Math.Min(x + 1, _wide - 1)] - _cells[y * _wide + Math.Max(x - 1, 0)]), Math.Abs(_cells[Math.Min(y + 1, _high - 1) * _wide + x] - _cells[Math.Max(y - 1, 0) * _wide + x]));
        string name = GroundKind.All[_kind[cell]].Id switch
        {
            "sand" or "dune" => "sand", "mud" or "mangrove" or "reeds" => "mud", "meadow" or "hedge" => "meadow", "field" or "farm" or "grove" => "soil",
            "road" or "house" or "wall" => "paving", "rock" or "reef" or "block" => "rock", "snow" or "packed" => "snow", "ice" or "quicksand" => "wet",
            "gravel" => "gravel", "forest" => "forest", "jungle" => "jungle", "desert" => "desert",
            _ when slope > 1.6f => "rock",
            "grass" => "grass",
            // Green says "never floods", as on all maps.
            _ => height > Landscape.FloodLine + 0.1f ? "grass" : height > 1 ? "sand" : height > 0 ? "ripples" : "wet",
        };
        return (byte)Array.IndexOf(Materials, name);
    }

    private IEnumerable<Landscape.Thing> Woods()
    {
        string?[] tree = [.. GroundKind.All.Select(k => k.Id switch { "forest" => "pine", "jungle" or "grove" => "palm", "mangrove" or "hedge" => "shrub", "reeds" => "reeds", "block" => "boulder", _ => null })];
        int wooded = _kind.Count(k => tree[k] != null);
        if (wooded == 0) yield break;
        double chance = Math.Min(0.3, MostTrees / (double)wooded);
        var dice = new Random(1917);
        for (int cell = 0; cell < _kind.Length; cell++)
        {
            if (tree[_kind[cell]] is not { } name || dice.NextDouble() > chance) continue;
            yield return new Landscape.Thing(name, (cell % _wide + dice.NextSingle()) * 2, (cell / _wide + dice.NextSingle()) * 2, 0.9f + 0.6f * dice.NextSingle(), dice.NextSingle() * Mathf.Tau, 0.15f);
        }
    }
}
