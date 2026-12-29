using System.Buffers.Binary;
using System.Diagnostics;
using System.IO.Compression;
using TidebreakWars.Rules;

// Turns the files of maps from the form that tools/maps writes (gzip) into the one of the game (src/Rules/Tight.cs) and back. tools/maps/tight.sh starts it.
//   pack FILE ...            each .view and .land in its place. Every array is read again and compared before the file is written
//   plain FILE FOLDER        writes the old form into a folder, for scripts
//   same FOLDER FILE ...     whether each file says exactly the same as the one with its name in the folder
//   time FILE ...            how long it takes to read them all, and how long the processors worked, seven times; the middle one counts
string[] files = [.. args.Skip(args.Length > 0 && args[0] is "same" ? 2 : 1)];
switch (args.FirstOrDefault())
{
    case "pack":
        long before = 0, after = 0;
        foreach (string file in files)
        {
            byte[] old = File.ReadAllBytes(file);
            Layers was = Layers.Read(old, file);
            byte[] now = was.Pack();
            if (was.Differs(Layers.Read(now, file)) is { } wrong) throw new InvalidDataException($"{file}: {wrong} is not the same after packing. Nothing was written");
            if (now.Length >= old.Length) now = old; // packed already, or drawn from plain numbers for a test, which gzip does better
            (before, after) = (before + old.Length, after + now.Length);
            if (now == old) { Console.WriteLine($"     {Path.GetFileName(file)} stays as it is"); continue; }
            File.WriteAllBytes(file, now);
            Console.WriteLine($"ok   {Path.GetFileName(file)} {old.Length:N0} -> {now.Length:N0}");
        }
        Console.WriteLine($"PACKED {before:N0} -> {after:N0}");
        return 0;
    case "plain" when files.Length == 2:
        File.WriteAllBytes(Path.Combine(files[1], Path.GetFileName(files[0])), Layers.Read(File.ReadAllBytes(files[0]), files[0]).Plain());
        return 0;
    case "same":
        bool bad = false;
        foreach (string file in files)
        {
            Layers one = Layers.Read(File.ReadAllBytes(Path.Combine(args[1], Path.GetFileName(file))), file), two = Layers.Read(File.ReadAllBytes(file), file);
            string? wrong = one.Differs(two);
            bad |= wrong != null;
            Console.WriteLine(wrong == null ? $"ok   {Path.GetFileName(file)}: {one.Said} are the same" : $"FAIL {Path.GetFileName(file)}: {wrong} differs");
        }
        Console.WriteLine(bad ? "MAPS FAIL" : $"MAPS PASS {files.Length} files");
        return bad ? 1 : 0;
    case "time":
        byte[][] all = [.. files.Select(File.ReadAllBytes)];
        (double Wall, double Work) Once()
        {
            var clock = Stopwatch.StartNew();
            double worked = Process.GetCurrentProcess().TotalProcessorTime.TotalMilliseconds;
            for (int n = 0; n < all.Length; n++) Layers.Read(all[n], files[n]);
            return (clock.Elapsed.TotalMilliseconds, Process.GetCurrentProcess().TotalProcessorTime.TotalMilliseconds - worked);
        }
        var times = Enumerable.Range(0, 7).Select(_ => Once()).ToArray();
        double[] wall = [.. times.Select(t => t.Wall).Order()], work = [.. times.Select(t => t.Work).Order()];
        Console.WriteLine($"{files.Length} files, {all.Sum(f => (long)f.Length):N0} bytes: {wall[3]:f0} ms, from {wall[0]:f0} to {wall[^1]:f0}; all processors together worked {work[3]:f0} ms, from {work[0]:f0}");
        return 0;
    default:
        Console.WriteLine("pack FILE ... | plain FILE FOLDER | same FOLDER FILE ... | time FILE ...");
        return 1;
}

/// <summary>Everything that is in the file of a map, unpacked.</summary>
/// <param name="Rest">What follows after the land in the file of the conquest.</param>
sealed record Layers(string Kind, int Wide, int High, short[] Heights, byte[] Kinds, byte[] Palette, byte[] Colour, byte[][] Shares, byte[] Things, byte[] Look, byte[] Ice, byte[] Rest)
{
    private const string Coast = "coast";
    public string Said => Kind == Coast ? "size, heights, regions and all the rest" : Kind == "LAND" ? "size, heights and kinds" : $"size, heights, palette, colour, shares, things, look and {(Ice.Length > 0 ? "" : "no ")}ice";

    public static Layers Read(byte[] file, string name)
    {
        string kind = System.Text.Encoding.ASCII.GetString(file, 0, 4);
        if (System.Text.Encoding.ASCII.GetString(file, 4, 4) == "LAND")
        {
            int end = 4 + BitConverter.ToInt32(file);
            return Read(file[4..end], name) with { Kind = Coast, Rest = file[end..] };
        }
        if (kind == "LAND")
        {
            var (wide, high, ground, kinds) = MapFile.Read(file, name);
            return new Layers(kind, wide, high, ground, kinds, [], [], [], [], [], [], []);
        }
        if (kind != "VIEW") throw new FormatException($"{name} is no file of a map");
        ViewFile view = ViewFile.Read(file, name);
        return new Layers(kind, view.Wide, view.High, view.Heights, [], view.Palette, view.Colour, view.Shares, view.Things, view.Look, view.Ice ?? [], []);
    }

    public string? Differs(Layers other) =>
        (Kind, Wide, High) != (other.Kind, other.Wide, other.High) ? "the size" : !Heights.AsSpan().SequenceEqual(other.Heights) ? "the heights" : !Same(Kinds, other.Kinds) ? "the kinds of ground" : !Same(Palette, other.Palette) ? "the palette" :
        !Same(Colour, other.Colour) ? "the colour" : Shares.Length != other.Shares.Length || Shares.Zip(other.Shares).Any(p => !Same(p.First, p.Second)) ? "the shares" : !Same(Things, other.Things) ? "the things" : !Same(Look, other.Look) ? "the look" : !Same(Ice, other.Ice) ? "the ice" : !Same(Rest, other.Rest) ? "the rest" : null;

    private static bool Same(byte[] one, byte[] two) => one.AsSpan().SequenceEqual(two);

    /// <summary>The form of the game.</summary>
    public byte[] Pack() => Kind == Coast ? [.. Block((this with { Kind = "LAND" }).Pack()), .. Rest] : Kind == "LAND" ? File([Block(Tight.WriteNumbers(Heights, Wide, High)), Tight.WriteKinds(Kinds, Wide, High)])
        : File([Palette, Block(Tight.WriteNumbers(Heights, Wide, High)), Block(Colour), Block(Tight.WriteShares(Shares, Wide, High)), Block([]), Block(ViewFile.Sorted(Things)), Block(Look),
            Block(Ice.Length == 0 ? [] : Tight.WriteNumbers([.. Ice.Select(i => (short)i)], Wide, High))]);

    /// <summary>The form of tools/maps/pack.py.</summary>
    public byte[] Plain()
    {
        if (Kind == Coast) return [.. Block((this with { Kind = "LAND" }).Plain()), .. Rest];
        byte[] heights = new byte[Heights.Length * 2];
        for (int n = 0; n < Heights.Length; n++) BinaryPrimitives.WriteInt16LittleEndian(heights.AsSpan(n * 2), (short)(Heights[n] - (n % Wide == 0 ? 0 : Heights[n - 1])));
        if (Kind == "LAND") return File([Zip([.. heights, .. Kinds])]);
        byte[] Rows(byte[] picture)
        {
            var rows = new byte[picture.Length];
            for (int n = 0; n < picture.Length; n++) rows[(n / 4 / Wide * 4 + n % 4) * Wide + n / 4 % Wide] = (byte)(picture[n] - (n / 4 % Wide == 0 ? 0 : picture[n - 4]));
            return rows;
        }
        byte[] ice = [.. Ice.Select((i, n) => (byte)(i - (n % Wide == 0 ? 0 : Ice[n - 1])))];
        return File([Palette, Block(Zip(heights)), Block(Colour), Block(Zip(Rows(Shares[0]))), Block(Zip(Rows(Shares[1]))), Block(Zip(Things)), Block(Look), Block(ice.Length == 0 ? [] : Zip(ice))]);
    }

    private byte[] File(byte[][] parts) => [.. System.Text.Encoding.ASCII.GetBytes(Kind), (byte)Wide, (byte)(Wide >> 8), (byte)High, (byte)(High >> 8), .. parts.SelectMany(p => p)];
    private static byte[] Block(byte[] data) => [.. BitConverter.GetBytes(data.Length), .. data];

    private static byte[] Zip(byte[] data)
    {
        var packed = new MemoryStream();
        using (var zip = new GZipStream(packed, CompressionLevel.SmallestSize)) zip.Write(data);
        return packed.ToArray();
    }
}
