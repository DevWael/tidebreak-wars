using System.IO.Compression;
using System.Security.Cryptography;
using System.Text.Json;
using TidebreakWars.Pictures;

// Makes the pictures that Godot has imported smaller for the download: docs/download.md. tools/release.sh runs it after the import.
//   dotnet run -c Release --project src/Pictures -- GAME_FOLDER [--manner=PRICE/COUNTS/SMOOTH] [--only=PART_OF_A_NAME] [--two]
// Pictures that are done already are left alone. After a change of Version or of a price Godot has to import them again: the program throws its files away and ends with 3.
const int Version = 1;
string game = Path.GetFullPath(args.FirstOrDefault(a => !a.StartsWith("--")) ?? throw new ArgumentException("Which folder is the game in?"));
string Word(string name) => args.FirstOrDefault(a => a.StartsWith(name + "="))?[(name.Length + 1)..] ?? "";
Manner? forced = Word("--manner") is { Length: > 0 } asked && asked.Split('/') is [var p, var c, var s] ? new(Number(p), [.. c.Split(',').Select(int.Parse)], Number(s)) : null;
string only = Word("--only"), ledger = Path.Combine(game, ".godot/pictures.json");
// Two at once would take what the other has written for a picture of Godot, and change it a second time.
FileStream alone;
try { alone = new FileStream(ledger + ".lock", FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.None); }
catch (IOException) { Console.WriteLine("Another one of these is at work in this folder already"); return 1; }
using FileStream keep = alone;
Dictionary<string, Done> done = File.Exists(ledger) ? JsonSerializer.Deserialize<Dictionary<string, Done>>(File.ReadAllText(ledger))! : [];
var news = new Dictionary<string, Done>(done);
var clock = System.Diagnostics.Stopwatch.StartNew();
Lock key = new();
var kinds = new SortedDictionary<string, long[]>();
var rows = new List<string>();
int again = 0;
var strange = new List<string>();
// First what will stand there, then the picture: whoever pulls the plug finds a list that knows it.
void Note(string name, Done how) { lock (key) { news[name] = how; Whole(ledger, JsonSerializer.SerializeToUtf8Bytes(news)); } }

string[] all = [.. Directory.EnumerateFiles(game, "*.import", SearchOption.AllDirectories).Where(f => !f.Contains("/.godot/") && !f.Contains("\\.godot\\") && f.Contains(only)).Order(StringComparer.Ordinal)];
Parallel.ForEach(all, new ParallelOptions { MaxDegreeOfParallelism = args.Contains("--two") ? 2 : Environment.ProcessorCount }, file =>
{
    string text = File.ReadAllText(file);
    if (!text.Contains("importer=\"texture\"")) return;
    string source = file[..^".import".Length], name = Path.GetRelativePath(game, source).Replace('\\', '/');
    string? Entry(string start) => text.Split('\n').FirstOrDefault(l => l.StartsWith(start + "="))?.Split('"')[1]["res://".Length..];
    string? made = Entry("path.bptc") ?? Entry("path");
    if (made == null || !File.Exists(made = Path.Combine(game, made))) return;
    byte[] data = File.ReadAllBytes(made);
    var picture = new Picture(data);
    if (!picture.Known) { if (data.Length < 40 || !data.AsSpan(0, 4).SequenceEqual("GST2"u8) || picture.Kind == Picture.Blocks) lock (key) strange.Add(name); return; }
    string hash = Hash(data), want = picture.Kind == Picture.Blocks ? $"{Version}/{forced ?? How(name, picture.Wide)}" : $"{Version}/git";
    if (done.TryGetValue(name, out Done? before) && before.Hash == hash)
    {
        if (before.How == want) return;
        File.Delete(made);
        lock (key) again++;
        return;
    }
    byte[]? now = picture.Kind == Picture.Blocks ? picture.Rewritten(forced ?? How(name, picture.Wide)) : picture.Kind == Picture.WebP && source.EndsWith(".webp") ? picture.WithSource(File.ReadAllBytes(source)) : null;
    if (now == null) return;
    double off = picture.Off;
    int was = Packed(data), left = Packed(now);
    if (left >= was) { Note(name, new Done(hash, want)); return; }
    Note(name, new Done(Hash(now), want));
    Whole(made, now);
    // Godot imports a picture again when its file is not the one that it knows.
    string known = Path.Combine(game, ".godot/imported", Path.GetFileName(made).Split(".webp-")[0] + ".webp-" + Path.GetFileName(made).Split(".webp-")[1].Split('.')[0] + ".md5");
    string[] files = [.. text.Split('\n').First(l => l.StartsWith("dest_files=")).Split('"').Where((_, n) => n % 2 == 1).Select(f => Path.Combine(game, f["res://".Length..]))];
    using var sum = IncrementalHash.CreateHash(HashAlgorithmName.MD5);
    foreach (string one in files) sum.AppendData(File.ReadAllBytes(one));
    string[] lines = File.ReadAllLines(known);
    for (int n = 0; n < lines.Length; n++) if (lines[n].StartsWith("dest_md5=")) lines[n] = $"dest_md5=\"{Convert.ToHexStringLower(sum.GetHashAndReset())}\"";
    Whole(known, System.Text.Encoding.UTF8.GetBytes(string.Join('\n', lines) + "\n"));
    string kind = Path.GetDirectoryName(name)!.Replace('\\', '/') + (name.Contains("_colour.") ? ": colour" : name.Contains("_detail.") ? ": detail" : picture.Kind == Picture.WebP ? ": as it is in git" : "");
    lock (key)
    {
        if (!kinds.TryGetValue(kind, out long[]? count)) kinds[kind] = count = new long[3];
        count[0]++; count[1] += was; count[2] += left;
        rows.Add($"{name,-58} {was / 1e6,6:F2} -> {left / 1e6,6:F2} MB  off by {off:F2} of 255, at most {picture.Most}");
    }
});
if (args.Contains("--files")) foreach (string row in rows.Order(StringComparer.Ordinal)) Console.WriteLine(row);
foreach ((string kind, long[] count) in kinds) Console.WriteLine($"{kind,-44} {count[0],4}  {count[1] / 1e6,7:F1} -> {count[2] / 1e6,6:F1} MB");
Console.WriteLine($"{kinds.Values.Sum(k => k[0])} pictures, {kinds.Values.Sum(k => k[1]) / 1e6:F1} -> {kinds.Values.Sum(k => k[2]) / 1e6:F1} MB in a .zip, {clock.Elapsed.TotalSeconds:F0} s");
foreach (string name in strange.Order(StringComparer.Ordinal)) Console.WriteLine($"NOT KNOWN {name}: Godot has stored it in a way that this program does not know, and it stays as it is");
if (again > 0) { Console.WriteLine($"{again} pictures were made in another way before. Import once more, then start this again"); return 3; }
return 0;

// By what one sees from near. See docs/download.md before you change one.
// The fewer points there are for a metre, the larger each stands on the screen: a small house has 256 for all its walls, and there a changed window frame shows.
// A vehicle has as many for 7 m as a building for 25 m.
static Manner How(string name, int wide) => name switch
{
    _ when name.StartsWith("assets/portraits/") || name.StartsWith("assets/terrain/") || name.StartsWith("assets/nature/") => new(4, [1, 1, 1, 1], 0.06f),
    _ when name.Contains("_detail.") => new(20 * Part(name, wide), [3, 3, 1, 1], 0.06f, true), // normal, normal, roughness, metal
    _ => new(15 * Part(name, wide), [1, 1, 1, 1], 0.06f),
};
static float Part(string name, int wide) => wide <= 256 ? 0.1f : wide <= 512 || name.StartsWith("assets/scenery/") ? 0.35f : name.StartsWith("assets/buildings/") ? 0.5f : 1;
static float Number(string text) => float.Parse(text, System.Globalization.CultureInfo.InvariantCulture);
// Whole or not at all: a file that is half written would go into the package.
static void Whole(string file, byte[] data) { File.WriteAllBytes(file + ".new", data); File.Move(file + ".new", file, true); }
static string Hash(byte[] data) => Convert.ToHexStringLower(SHA256.HashData(data))[..32];
static int Packed(byte[] data) { using var to = new MemoryStream(); using (var zip = new ZLibStream(to, CompressionLevel.Optimal, true)) zip.Write(data); return (int)to.Length; }

internal sealed record Done(string Hash, string How);
