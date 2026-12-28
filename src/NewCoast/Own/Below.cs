using System.IO.Compression;

namespace TidebreakWars.NewCoast;

/// <summary>
/// What can lie under the first stroke: a new coast by its number, or one of the big maps. Only its areas are taken, as if somebody had drawn them with a fine brush; the land is made anew. The maps
/// made by hand were read once (SpeedTest own-below) and stand in data/coast/below.bin, so that a drawing on them stays what it is when such a map changes.
/// </summary>
public static class Below
{
    private sealed record Sheet(string Map, int Wide, int High, string Climate, Peg[] Starts, Keep[] Forts, byte[] Kind);
    private static readonly Lazy<Sheet[]> _sheets = new(Read);

    /// <summary>The titles of the maps, in the order of their numbers: the first is -1.</summary>
    public static IReadOnlyList<string> Maps => [.. _sheets.Value.Select(s => s.Map)];
    public static bool Knows(int under) => under <= Coast.MostNumber && under >= -Drawn;
    private static int Drawn => _sheets.Value.Length;

    /// <summary>A drawing with nothing on it but this. A coast by its number is drawn first, which takes seconds.</summary>
    public static Drawing Begin(int under)
    {
        Sheet s = Of(under);
        return new Drawing { Wide = s.Wide, High = s.High, Climate = Array.IndexOf(Drawing.Climates, s.Climate), Places = s.Starts.Length, Under = under, Starts = s.Starts, Forts = s.Forts };
    }

    /// <summary>Whether <see cref="Begin"/> is there at once, and does not draw a coast first.</summary>
    public static bool IsReady(int under) { if (under <= 0) return true; lock (_door) return _coasts.Any(c => c.Number == under); }

    internal static void Lay(int under, Paper paper)
    {
        Sheet s = Of(under);
        int wide = s.Wide * 2, high = s.High * 2;
        for (int r = 0; r < paper.High; r++)
            for (int c = 0; c < paper.Wide; c++) paper.Kind[r * paper.Wide + c] = s.Kind[Math.Min(r, high - 1) * wide + Math.Min(c, wide - 1)];
    }

    private static readonly Lock _door = new();
    private static readonly List<(int Number, Sheet Sheet)> _coasts = [];

    private static Sheet Of(int under)
    {
        if (under < 0) return _sheets.Value[-under - 1];
        lock (_door) { int at = _coasts.FindIndex(c => c.Number == under); if (at >= 0) return _coasts[at].Sheet; }
        Coast coast = Coast.Of(under);
        Peg At(int[] mm) => new((mm[0] + 4000) / 8000, (mm[1] + 4000) / 8000);
        var sheet = Make("", coast.Wide, coast.High, coast.Climate, coast.Ground, coast.Kind, [.. coast.Starts.Select(s => At(s.Land))], [.. coast.Forts.Select(f => (At(f.Place), f.Reach, f.Great))]);
        lock (_door)
        {
            _coasts.Add((under, sheet));
            if (_coasts.Count > 6) _coasts.RemoveAt(0);
        }
        return sheet;
    }

    /// <summary>The areas of a land: for each 4 m what most of it is.</summary>
    private static Sheet Make(string map, int cellsWide, int cellsHigh, string climate, short[] ground, byte[] kind, Peg[] starts, (Peg At, int Reach, bool Great)[] forts)
    {
        int wide = Math.Min(Drawing.MostSide, cellsWide / 4), high = Math.Min(Drawing.MostSide, cellsHigh / 4);
        var sheet = new byte[wide * high * 4];
        Span<int> many = stackalloc int[8];
        for (int n = 0; n < sheet.Length; n++)
        {
            int x = n % (wide * 2), y = n / (wide * 2);
            many.Clear();
            for (int k = 0; k < 4; k++) many[(int)One((y * 2 + k / 2) * cellsWide + x * 2 + k % 2)]++;
            int most = 0;
            for (int k = 1; k < 6; k++) if (many[k] > many[most]) most = k;
            sheet[n] = (byte)most;
            Brush One(int at)
            {
                int h = ground[at];
                var soil = (Soil)kind[at];
                if (h is > -1200 and < -1100) return Brush.Ford;
                if (h < -150) return Brush.Sea;
                if (soil is Soil.Wall or Soil.House or Soil.Hedge) return Brush.Land;
                // What stands in a fort is no hill.
                if (soil == Soil.Block) { foreach (var (f, reach, _) in forts) { long dx = f.X * 4 - at % cellsWide, dy = f.Y * 4 - at / cellsWide; if (dx * dx + dy * dy < (long)(reach + 6) * (reach + 6)) return Brush.Land; } return Brush.Cliff; }
                if (h < 1900) return Brush.Flats;
                return soil is Soil.Forest or Soil.Jungle or Soil.Grove or Soil.Mangrove ? Brush.Wood : Brush.Land;
            }
        }
        return new Sheet(map, wide, high, climate, [.. starts.Select(s => new Peg(Math.Min(s.X, wide), Math.Min(s.Y, high)))], [.. forts.Take(Drawing.MostKeeps).Select(f => new Keep(new(Math.Min(f.At.X, wide), Math.Min(f.At.Y, high)), f.Great))], sheet);
    }

    // ---- The file ----

    /// <summary>For the tool that makes the file. New maps go to the end: the numbers stay.</summary>
    internal static byte[] Pack(IEnumerable<(string Map, int Wide, int High, string Climate, short[] Ground, byte[] Kind, int[][] Starts, (int[] At, int Reach, bool Great)[] Forts)> maps)
    {
        static Peg At(int[] mm) => new((mm[0] + 4000) / 8000, (mm[1] + 4000) / 8000);
        using var packed = new MemoryStream();
        using (var zip = new GZipStream(packed, CompressionLevel.SmallestSize))
        using (var file = new BinaryWriter(zip))
        {
            Sheet[] all = [.. maps.Select(m => Make(m.Map, m.Wide, m.High, m.Climate, m.Ground, m.Kind, [.. m.Starts.Select(At)], [.. m.Forts.Select(f => (At(f.At), f.Reach, f.Great))]))];
            file.Write(all.Length);
            foreach (Sheet s in all)
            {
                file.Write(s.Map); file.Write(s.Wide); file.Write(s.High); file.Write(s.Climate);
                file.Write(s.Starts.Length); foreach (Peg p in s.Starts) { file.Write(p.X); file.Write(p.Y); }
                file.Write(s.Forts.Length); foreach (Keep k in s.Forts) { file.Write(k.At.X); file.Write(k.At.Y); file.Write(k.Great); }
                file.Write(s.Kind);
            }
        }
        return packed.ToArray();
    }

    private static Sheet[] Read()
    {
        using Stream? packed = typeof(Below).Assembly.GetManifestResourceStream("coast/below.bin");
        if (packed == null) return [];
        using var file = new BinaryReader(new GZipStream(packed, CompressionMode.Decompress));
        var all = new Sheet[file.ReadInt32()];
        for (int n = 0; n < all.Length; n++)
        {
            string map = file.ReadString();
            int wide = file.ReadInt32(), high = file.ReadInt32();
            string climate = file.ReadString();
            var starts = new Peg[file.ReadInt32()];
            for (int k = 0; k < starts.Length; k++) starts[k] = new(file.ReadInt32(), file.ReadInt32());
            var forts = new Keep[file.ReadInt32()];
            for (int k = 0; k < forts.Length; k++) forts[k] = new(new(file.ReadInt32(), file.ReadInt32()), file.ReadBoolean());
            all[n] = new Sheet(map, wide, high, climate, starts, forts, file.ReadBytes(wide * high * 4));
        }
        return all;
    }
}
