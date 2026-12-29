using System.Text.Json;
using Mono.Cecil;

/// <summary>
/// Looks whether a game for players has all that its code can ask for. src/Holder/not-shipped.txt names files of .NET that are left out; when the code begins to
/// need one of them, the game would start and stop with an error in the middle of something. So this follows every reference from our code on, through .NET
/// too, and every name of a library that stands in the code as a text. tools/publish_check.sh runs it. See docs/download-parts.md.
///   dotnet TidebreakWars.Holder.dll --shipped FOLDER [--list]     the folder with TidebreakWars.dll and TidebreakWars.deps.json
/// </summary>
internal static class Shipped
{
    /// <summary>Where it begins. The core of .NET asks for the last one by its name, for the line numbers of an error.</summary>
    private static readonly string[] First = ["TidebreakWars", "GodotSharp", "System.Private.CoreLib", "System.Diagnostics.StackTrace"];

    /// <summary>Names of libraries that stand in the code of .NET as a text, and why the game never comes there.</summary>
    private static readonly Dictionary<string, string> NeverAsked = new()
    {
        ["System.Resources.Writer"] = "only compared with what stands at the beginning of a resource",
        ["System.Numerics"] = "a namespace, not the library",
        ["System.Reflection"] = "a namespace, not the library",
        ["System.Drawing.Primitives"] = "colours of COM objects on Windows, and the game has none",
        ["System.ComponentModel.TypeConverter"] = "licences of COM objects on Windows, and the game has none",
    };

    public static int Check(string folder, bool list)
    {
        var there = new Dictionary<string, AssemblyDefinition>(StringComparer.OrdinalIgnoreCase);
        foreach (string file in Directory.GetFiles(folder, "*.dll")) try { there[Path.GetFileNameWithoutExtension(file)] = AssemblyDefinition.ReadAssembly(file); } catch (BadImageFormatException) { } // a library of Windows
        var native = Directory.GetFiles(folder).Select(f => Bare(Path.GetFileName(f))).ToHashSet(StringComparer.OrdinalIgnoreCase);
        bool windows = File.Exists(Path.Combine(folder, "coreclr.dll"));
        var why = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        var open = new Queue<string>();
        var wrong = new List<string>();
        void Ask(string name, string from) { if (why.TryAdd(name, from)) open.Enqueue(name); }
        foreach (string name in First) Ask(name, "the beginning");
        while (open.TryDequeue(out string? name))
        {
            if (!there.TryGetValue(name, out AssemblyDefinition? assembly)) { wrong.Add($"{name}.dll is missing, and {why[name]} needs it"); continue; }
            foreach (ModuleDefinition module in assembly.Modules)
            {
                foreach (AssemblyNameReference next in module.AssemblyReferences) Ask(next.Name, name);
                foreach (ModuleReference next in module.ModuleReferences) if (IsOfNet(next.Name, windows) && !native.Contains(Bare(next.Name))) wrong.Add($"the library {next.Name} is missing, and {name} calls it");
                foreach (string text in TextsOf(module))
                    if (LibraryIn(text) is { } said && !there.ContainsKey(said) && !NeverAsked.ContainsKey(said)) wrong.Add($"{said}.dll is missing, and {name} has its name as a text: \"{text}\". If the game never comes there, say so in src/Holder/Shipped.cs");
            }
        }
        foreach ((string name, AssemblyDefinition assembly) in there)
            if (name.StartsWith("TidebreakWars") && assembly.CustomAttributes.Any(a => a.AttributeType.Name == "DebuggableAttribute" && a.ConstructorArguments is [{ Value: int modes }] && (modes & 0x100) != 0)) wrong.Add($"{name}.dll was built for a debugger and is several times slower: see src/Directory.Build.props");
        // The program that starts .NET does not go on when a file of this list is missing.
        string deps = Path.Combine(folder, "TidebreakWars.deps.json");
        int listed = 0;
        foreach (JsonProperty library in JsonDocument.Parse(File.ReadAllText(deps)).RootElement.GetProperty("targets").EnumerateObject().SelectMany(t => t.Value.EnumerateObject()))
            foreach (string kind in (string[])["runtime", "native"])
                if (library.Value.TryGetProperty(kind, out JsonElement files))
                    foreach (JsonProperty file in files.EnumerateObject()) { listed++; if (!File.Exists(Path.Combine(folder, Path.GetFileName(file.Name)))) wrong.Add($"{file.Name} stands in TidebreakWars.deps.json and is missing"); }
        foreach (string line in wrong.Distinct()) Console.WriteLine($"     {line}");
        string[] idle = [.. there.Keys.Where(n => !why.ContainsKey(n)).Order()];
        Console.WriteLine($"     {why.Count} libraries of C# are needed, {there.Count} are there, {listed} files are in the list{(idle.Length == 0 ? "" : $"; not needed: {string.Join(", ", idle)}")}");
        if (list) foreach ((string name, string from) in why.OrderBy(w => w.Key)) Console.WriteLine($"     {name} <- {from}");
        return wrong.Count == 0 ? 0 : 1;
    }

    // Windows has its own library for languages, and .NET brings none there.
    private static bool IsOfNet(string library, bool windows) => Bare(library) is var name && name.StartsWith("System.", StringComparison.Ordinal) && name.EndsWith(".Native", StringComparison.Ordinal) | name.Contains(".Native.") && (name != "System.Globalization.Native" || !windows);

    private static string Bare(string file)
    {
        foreach (string end in (string[])[".dll", ".so", ".dylib"]) if (file.EndsWith(end, StringComparison.OrdinalIgnoreCase)) file = file[..^end.Length];
        return file.StartsWith("lib", StringComparison.Ordinal) ? file[3..] : file;
    }

    private static IEnumerable<string> TextsOf(ModuleDefinition module) => module.GetTypes().SelectMany(t => t.Methods).Where(m => m.HasBody).SelectMany(m => m.Body.Instructions).Select(i => i.Operand).OfType<string>().Distinct();

    /// <summary>"System.Net.Http", or the end of "System.Net.Http.HttpClient, System.Net.Http, Version=...".</summary>
    private static string? LibraryIn(string text)
    {
        string[] parts = text.Split(',', StringSplitOptions.TrimEntries);
        string name = parts.Length > 1 ? parts[1] : parts[0];
        return name.StartsWith("System.", StringComparison.Ordinal) && Known.Value.Contains(name) ? name : name.StartsWith("Microsoft.", StringComparison.Ordinal) && Known.Value.Contains(name) ? name : null;
    }

    /// <summary>All libraries that .NET has: those of the one that runs this.</summary>
    private static readonly Lazy<HashSet<string>> Known = new(() => [.. Directory.GetFiles(Path.GetDirectoryName(typeof(object).Assembly.Location)!, "*.dll").Select(f => Path.GetFileNameWithoutExtension(f))]);
}
