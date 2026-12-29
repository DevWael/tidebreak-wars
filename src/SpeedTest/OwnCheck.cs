using System.Diagnostics;
using System.IO.Compression;
using TidebreakWars.NewCoast;
using TidebreakWars.Rules;

/// <summary>Coasts that players draw: pictures of the strokes beside the land, how long it takes, and what the judge says.</summary>
internal static class OwnCheck
{
    /// <summary>own [FOLDER] [only=3,4] [repair] [below]: below makes data/coast/below.bin from the maps made by hand.</summary>
    public static int Run(string[] args)
    {
        // own under: a paper that begins with a coast or a map on it.
        if (args.Contains("under"))
        {
            foreach (int under in (int[])[.. Enumerable.Range(1, Below.Maps.Count).Select(n => -n), 24, 32, 45])
            {
                var clock = Stopwatch.StartNew();
                Drawing d = Below.Begin(under);
                long begin = clock.ElapsedMilliseconds;
                clock.Restart();
                var coast = new Coast(d);
                Console.WriteLine($"{(under < 0 ? Below.Maps[-under - 1] : $"New coast {under}"),-15} {d.WideM} x {d.HighM} m, {d.Count} starts, begun in {begin} ms, land {clock.ElapsedMilliseconds} ms, code {Code.Write(d).Length}: {string.Join(", ", coast.Marks.Select(m => $"{m.Fault} {m.Start + 1}"))}");
            }
            return 0;
        }
        // own long: how long the code of a drawing gets that somebody has worked at for hours.
        if (args.Contains("long"))
        {
            var dice = new Random(1);
            var d = new Drawing { Name = "Hook Island" };
            for (int n = 1; n <= Drawing.MostStrokes; n++)
            {
                // A hand that goes on and turns a little, 100 to 600 m far.
                (double x, double z, double way) = (dice.Next(1600), dice.Next(1600), dice.NextDouble() * 6.28);
                var hand = new List<(float, float)>();
                for (int k = dice.Next(12, 75); k > 0; k--) { hand.Add(((float)x, (float)z)); way += (dice.NextDouble() - 0.5) * 0.5; x = Math.Clamp(x + 8 * Math.Cos(way), 0, 1600); z = Math.Clamp(z + 8 * Math.Sin(way), 0, 1600); }
                int size = dice.Next(6);
                d = d.With(new Stroke((Brush)dice.Next(5), size, Fair.None, Drawing.Thin(hand, Math.Max(6, Drawing.Sizes[size] / 7f))));
                if (n is 10 or 25 or 50 or 100 or 200 or 400) Console.WriteLine($"{n} strokes, {d.Strokes.Sum(s => s.Line.Length)} points: {Code.Write(d).Length} letters");
            }
            return 0;
        }
        // own skerry: the coast of the walking island.
        if (args.Contains("skerry"))
        {
            var bay = new Coast(SkerryBay.Drawing);
            Console.WriteLine($"{SkerryBay.Title}\n{bay.Places} starts, vents {bay.Vents.Sum(v => v.Names.Length)}, salvage {bay.Salvage.Count}, {string.Join(", ", bay.Marks.Select(m => $"{m.Fault} {m.Start + 1}"))}");
            foreach (var start in bay.Starts) Console.WriteLine($"   {start.Land[0] / 1000},{start.Land[1] / 1000}  harbour {start.Harbour[0] / 1000},{start.Harbour[1] / 1000}");
            Picture(args[^1], SkerryBay.Drawing, bay);
            return 0;
        }
        // own memory: what stays when a coast is gone.
        if (args.Contains("memory"))
        {
            static void Make(Drawing d) { var coast = new Coast(d); Console.WriteLine($"with a coast {GC.GetTotalMemory(true) >> 20} MB"); GC.KeepAlive(coast.View); Console.WriteLine($"with its picture {GC.GetTotalMemory(true) >> 20} MB"); GC.KeepAlive(coast); }
            Console.WriteLine($"at first {GC.GetTotalMemory(true) >> 20} MB");
            foreach (int n in (int[])[0, 4, 0]) { Make(OwnSamples.All[n]); Console.WriteLine($"without it {GC.GetTotalMemory(true) >> 20} MB"); }
            return 0;
        }

        if (args.Contains("below")) return MakeBelow(args.First(a => a.EndsWith(".bin")));
        string? folder = args.FirstOrDefault(a => !a.Contains('=') && a is not ("repair" or "all"));
        int[] only = args.FirstOrDefault(a => a.StartsWith("only="))?[5..].Split(',').Select(int.Parse).ToArray() ?? [.. Enumerable.Range(0, OwnSamples.All.Length)];
        foreach (int n in only)
        {
            Drawing d = OwnSamples.All[n];
            if (args.Contains("titles")) { Console.WriteLine(OwnCoast.TitleOf(d)); continue; }
            var clock = Stopwatch.StartNew();
            var layout = new Layout(d);
            long sketch = clock.ElapsedMilliseconds;
            clock.Restart();
            var coast = new Coast(d);
            long land = clock.ElapsedMilliseconds;
            string code = Code.Write(d);
            bool same = Code.Read(code) is { } back && Code.Write(back) == code;
            Console.WriteLine($"{n,2} {d.Name,-14} {d.WideM} m, {coast.Places} starts, sketch {sketch} ms, land {land} ms, code {code.Length}{(same ? "" : " BROKEN")}, vents {coast.Vents.Sum(v => v.Names.Length)}, salvage {coast.Salvage.Sum(s => s[0].Length)}, forts {coast.Forts.Count}: {string.Join(", ", coast.Marks.Select(m => $"{m.Fault} {m.Start + 1}"))}");
            if (args.Contains("repair") && coast.Marks.Count > 0)
            {
                clock.Restart();
                if (args.Contains("steps"))
                {
                    Drawing step = d;
                    for (int go = 0; go < 4; go++)
                    {
                        var look = new Coast(step, null, mend: true);
                        Console.WriteLine($"      {step.Strokes.Count} strokes, starts {string.Join(" ", look.LaidStarts)}: {string.Join(", ", look.Marks.Select(m => $"{m.Fault} {m.Start + 1}"))}");
                        if (folder != null) Picture($"{folder}/{n:00}-step{go}.png", step, look);
                        if (look.Marks.Count == 0) break;
                        step = look.Repair(go);
                    }
                }
                Drawing whole = Coast.RepairAll(d);
                var again = new Coast(whole);
                Console.WriteLine($"   repaired in {clock.ElapsedMilliseconds} ms, {whole.Strokes.Count - d.Strokes.Count} strokes more, code {Code.Write(whole).Length}: {string.Join(", ", again.Marks.Select(m => $"{m.Fault} {m.Start + 1}"))}");
                if (folder != null) Picture($"{folder}/{n:00}-repaired.png", whole, again);
            }
            if (folder == null) continue;
            clock.Restart();
            _ = coast.View;
            long view = clock.ElapsedMilliseconds;
            Picture($"{folder}/{n:00}.png", d, coast);
            Console.WriteLine($"   picture {view} ms");
        }
        return 0;
    }

    private static int MakeBelow(string file)
    {
        // The climates as MapFile.Coast.cs has them.
        (string Id, string Climate)[] maps = [("storm-coast", "storm"), ("salt-coast", "desert"), ("great-delta", "delta"), ("fjords", "north"), ("coral", "coral"), ("estuary", "autumn"), ("ember", "ash")];
        File.WriteAllBytes(file, Below.Pack(maps.Select(m =>
        {
            MapPlan plan = MapFile.All.First(p => p.Id == m.Id);
            var (wide, high, ground, kind) = MapFile.Read(m.Id);
            return (plan.Title, wide, high, m.Climate, ground, kind, plan.Starts.Select(s => s.Land).ToArray(), (plan.Forts ?? []).Select(f => (f.Place, f.Reach, f.Great)).ToArray());
        })));
        Console.WriteLine($"{file}: {new FileInfo(file).Length} bytes");
        return 0;
    }

    // ---- Pictures ----

    private static readonly (byte, byte, byte)[] _ink = [(22, 62, 92), (206, 184, 134), (122, 150, 78), (92, 84, 78), (52, 88, 46), (60, 120, 140)];

    /// <summary>The strokes, the coast at low water and at high water, side by side.</summary>
    public static void Picture(string file, Drawing d, Coast coast)
    {
        int wide = coast.Wide, high = coast.High, gap = 12, all = 3 * wide + 2 * gap;
        var pixels = new byte[all * high * 3];
        void Put(int x, int y, (byte R, byte G, byte B) c) { int at = (y * all + x) * 3; (pixels[at], pixels[at + 1], pixels[at + 2]) = c; }
        var paper = new Paper(d);
        for (int y = 0; y < high; y++) for (int x = 0; x < wide; x++) Put(x, y, _ink[paper.Kind[Math.Min(y / 2, paper.High - 1) * paper.Wide + Math.Min(x / 2, paper.Wide - 1)]]);
        View view = coast.View;
        for (int part = 0; part < 2; part++)
            for (int y = 0; y < high; y++)
                for (int x = 0; x < wide; x++)
                {
                    int from = (y * 2 + Grid.Beyond) * view.Wide + x * 2 + Grid.Beyond;
                    float light = Math.Clamp(1.12f + 0.16f * (view.Height[from + view.Wide + 1] - view.Height[from - view.Wide - 1]), 0.62f, 1.45f), depth = part * 3 - view.Height[from];
                    float r = view.Colour[from * 3] * light, g = view.Colour[from * 3 + 1] * light, b = view.Colour[from * 3 + 2] * light;
                    if (part == 0 && view.Ice != null && view.Ice[from] > 127) (r, g, b) = (188, 208, 219);
                    else if (depth > 0)
                    {
                        float t = depth < 0.1f ? 0.5f : depth < 1.2f ? 0.35f : 0, k = Math.Clamp((depth - 1.2f) / 4, 0, 1);
                        (float R, float G, float B) sea = depth < 0.1f ? (213, 235, 230) : depth < 1.2f ? (111, 179, 174) : (31 + k * (12 - 31), 111 + k * (47 - 111), 138 + k * (76 - 138));
                        (r, g, b) = (sea.R + (r - sea.R) * t, sea.G + (g - sea.G) * t, sea.B + (b - sea.B) * t);
                    }
                    Put((part + 1) * (wide + gap) + x, y, ((byte)Math.Clamp(r, 0, 255), (byte)Math.Clamp(g, 0, 255), (byte)Math.Clamp(b, 0, 255)));
                }
        void Dot(int[] mm, int size, (byte, byte, byte) c)
        {
            foreach (int part in (int[])[0, 1, 2]) for (int y = -size; y <= size; y++) for (int x = -size; x <= size; x++) if (x * x + y * y <= size * size && mm[0] / 2000 + x is var px && mm[1] / 2000 + y is var py && px >= 0 && py >= 0 && px < wide && py < high) Put(part * (wide + gap) + px, py, c);
        }
        foreach (var v in coast.Vents) foreach (int[] p in v.Places[0]) Dot(p, 3, (255, 196, 60));
        foreach (var v in coast.Salvage) foreach (int[] p in v[0]) Dot(p, 2, (220, 220, 220));
        foreach (var f in coast.Forts) Dot(f.Place, 5, (200, 90, 220));
        for (int s = 0; s < coast.Places; s++) { bool bad = coast.Marks.Any(m => m.Start == s); Dot(coast.Starts[s].Land, 9, (20, 20, 20)); Dot(coast.Starts[s].Land, 7, bad ? ((byte)230, (byte)60, (byte)50) : ((byte)80, (byte)170, (byte)255)); }
        SavePng(file, all, high, pixels);
    }

    private static void SavePng(string file, int wide, int high, byte[] rgb)
    {
        using var to = File.Create(file);
        to.Write([137, 80, 78, 71, 13, 10, 26, 10]);
        uint Crc(ReadOnlySpan<byte> data) { uint c = 0xFFFFFFFF; foreach (byte b in data) { c ^= b; for (int k = 0; k < 8; k++) c = (c & 1) != 0 ? 0xEDB88320 ^ c >> 1 : c >> 1; } return ~c; }
        void Chunk(string name, byte[] data)
        {
            byte[] body = [.. System.Text.Encoding.ASCII.GetBytes(name), .. data];
            void Big(uint v) => to.Write([(byte)(v >> 24), (byte)(v >> 16), (byte)(v >> 8), (byte)v]);
            Big((uint)data.Length); to.Write(body); Big(Crc(body));
        }
        byte[] Four(int v) => [(byte)(v >> 24), (byte)(v >> 16), (byte)(v >> 8), (byte)v];
        Chunk("IHDR", [.. Four(wide), .. Four(high), 8, 2, 0, 0, 0]);
        using var packed = new MemoryStream();
        using (var zip = new ZLibStream(packed, CompressionLevel.Fastest, true)) for (int y = 0; y < high; y++) { zip.WriteByte(0); zip.Write(rgb, y * wide * 3, wide * 3); }
        Chunk("IDAT", packed.ToArray());
        Chunk("IEND", []);
    }
}
