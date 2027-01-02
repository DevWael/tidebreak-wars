using System.Diagnostics;
using System.Reflection;
using System.Reflection.Emit;
using System.Runtime.CompilerServices;
using Godot;

namespace TidebreakWars.Game;

/// <summary>
/// The computer translates each piece of the program when it is needed for the first time. In a battle that is a stutter: the first shot, the first
/// wreck, the first alarm. So all of it is translated once beside the menu, on a processor that has nothing else to do. Nothing is run, and nothing needs it:
/// what is not ready when the match begins is translated when it comes, as before.
/// </summary>
public static class Rehearsal
{
    private static bool _begun;
    // Not for players, or only for menus that have time.
    private static readonly string[] Leaves = ["SelfTest", "Screens", "Stage", "Showcase", "Portraits", "Parade", "Weigh", "Firsts", "Heaps", "Goodbye", "SpeedTest", "Views", "Range", "Diary", "Pictures", "Budget", "MedalArt", "LoadTest"]; // no text

    /// <summary>How many pieces were translated and how long that took, in s. For the speed test and --times.</summary>
    public static (int Methods, double Seconds) Done { get; private set; }

    public static void Begin()
    {
        if (_begun || OS.GetCmdlineUserArgs().Contains("--unrehearsed")) return;
        _begun = true;
        Beside.Slowly("rehearsal", Work); // no text
    }

    private static readonly System.Threading.Lock _door = new();
    private static bool _played;

    /// <summary>
    /// Plays the first seconds of a match that nobody sees, once in a program. The first tick and the first thought of the computers need
    /// so much of the program at once that the units stood still for a quarter of a second when a player pressed START before the menu had come so far.
    /// Whoever asks while it runs waits for it. Call it beside the drawing.
    /// </summary>
    /// <param name="map">One that is loaded anyway: what follows from the land is found only once.</param>
    public static void FirstTicks(string map, Rules.SeaSpeed sea)
    {
        lock (_door)
        {
            if (_played || OS.GetCmdlineUserArgs().Contains("--unrehearsed")) return;
            _played = true;
            long began = Stopwatch.GetTimestamp();
            try
            {
                // More than two sides think of more.
                var match = new Rules.Match(Rules.MatchSetup.Teams(1, map, Rules.MapFile.PlacesOf(map) >= 4 ? "2v1v1" : "1v1", Rules.BotLevel.Admiral) with { Sea = sea, UnlimitedMoney = true, Landmarks = true, Giants = true, Boons = true, Wild = true }); // no text
                while (match.World.Tick < 61 && !Beside.Ends) { match.Step(); match.World.Events.Clear(); }
            }
            catch (Exception problem) { GD.PushWarning($"No match could begin on {map}: {problem.Message}"); } // no text
            if (OS.GetCmdlineUserArgs().Contains("--times")) GD.Print($"rehearsal: the first ticks in {Stopwatch.GetElapsedTime(began).TotalSeconds:F2} s"); // no text
        }
    }

    private static readonly Assembly[] Ours = [typeof(Rules.World).Assembly, typeof(Rehearsal).Assembly, typeof(Commanders.Talk).Assembly,
        typeof(Record.PlayedMatch).Assembly, typeof(TidebreakWars.Saves.Tape).Assembly, typeof(TidebreakWars.Film.Saga).Assembly, typeof(TidebreakWars.Conquest.War).Assembly]; // these work in the moment in which a match is decided
    private static readonly HashSet<(nint Method, Type? Of)> _seen = [];
    private static readonly Stack<MethodBase> _next = [];

    private static void Work()
    {
        long began = Stopwatch.GetTimestamp();
        int count = 0;
        List<(double Took, string Of)>? slow = OS.GetCmdlineUserArgs().Contains("--times") ? [] : null; // no text
        const BindingFlags all = BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly;
        foreach (Assembly part in Ours)
        {
            if (OS.GetCmdlineUserArgs().Contains("--times")) GD.Print($"rehearsal: {part.GetName().Name} from {Stopwatch.GetElapsedTime(began).TotalSeconds:F1} s"); // no text
            foreach (Type type in part.GetTypes())
            {
                if (Beside.Ends) return;
                if (type.ContainsGenericParameters || type.IsInterface || Leaves.Any(l => (type.FullName ?? "").Contains("." + l))) continue;
                foreach (MethodBase method in type.GetMethods(all).Cast<MethodBase>().Concat(type.GetConstructors(all))) Note(method);
                Drain();
            }
        }
        // Last, and only for who stays in the menu for so long.
        foreach (Type made in _made.ToArray()) { NoteMade(made); Drain(); }
        _seen.Clear();
        _seen.TrimExcess();
        _made.Clear();
        _made.TrimExcess();
        Done = (count, Stopwatch.GetElapsedTime(began).TotalSeconds);
        if (slow == null) return;
        GD.Print($"rehearsal: {count} methods in {Done.Seconds:F1} s"); // no text
        foreach ((double took, string of) in slow.OrderByDescending(s => s.Took).Take(30)) GD.Print($"  {took:F0} ms {of}"); // no text

        void Drain()
        {
            while (!Beside.Ends && _next.TryPop(out MethodBase? method))
                try
                {
                    long from = Stopwatch.GetTimestamp();
                    Translate(method);
                    if (slow != null) slow.Add((Stopwatch.GetElapsedTime(from).TotalMilliseconds, $"{method.DeclaringType?.Name}.{method.Name}")); // no text
                    count++;
                    foreach (MethodBase called in CallsOf(method)) if (NotReady(called)) { Note(called); if (called is ConstructorInfo) _made.Add(called.DeclaringType!); }
                }
                catch (Exception) { } // some cannot be: then it comes when it is needed
        }
    }

    // Only for who changes the program while it runs, or writes a record of it as a text: nobody in a match.
    private static readonly HashSet<string> Needless = ["SaveGodotObjectData", "RestoreGodotObjectData", "PrintMembers"]; // no text

    private static void Note(MethodBase method)
    {
        if (Needless.Contains(method.Name)) return;
        if (!method.IsAbstract && !method.ContainsGenericParameters && method.DeclaringType?.ContainsGenericParameters != true && _seen.Add((method.MethodHandle.Value, method.DeclaringType)))
        {
            _next.Push(method);
            // What a list of ours makes once for all of its kind is called by nobody: it comes by itself with the first of them.
            if (method.DeclaringType is { IsGenericType: true, TypeInitializer: { } first }) Note(first);
        }
    }

    // A query of .NET is only made by the code, and then somebody else asks it for the next one. Nothing in the code says which of its methods that will be. These are the usual ones: with all of them this would take twice as long.
    private static readonly HashSet<string> Asked = ["MoveNext", "get_Current", "GetEnumerator", "Dispose", "ToArray", "GetEnumerableSorter", "ComputeKeys", "CompareAnyKeys", "QuickSort", "ToList", "GetCount", "get_Count", "Fill"]; // no text
    private static void NoteMade(Type made)
    {
        for (Type? type = made; type != null && type.Assembly == typeof(Enumerable).Assembly && Holds(type); type = type.BaseType)
        {
            foreach (MethodInfo method in type.GetMethods(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly)) if (method.IsVirtual && Asked.Contains(method.Name[(method.Name.LastIndexOf('.') + 1)..])) Note(method);
            if (type.TypeInitializer is { } first) Note(first);
        }
    }
    private static readonly HashSet<Type> _made = [];

    private static void Translate(MethodBase method)
    {
        RuntimeTypeHandle[] with = [.. (method.DeclaringType is { IsGenericType: true } of ? of.GetGenericArguments() : []).Concat(method.IsGenericMethod ? method.GetGenericArguments() : []).Select(t => t.TypeHandle)];
        if (with.Length > 0) RuntimeHelpers.PrepareMethod(method.MethodHandle, with); else RuntimeHelpers.PrepareMethod(method.MethodHandle);
    }

    // The library of .NET is translated already, except its lists and queries for numbers and for types of ours that are no objects. The one of Godot is not.
    private static bool NotReady(MethodBase method) => method.DeclaringType is { } type && !Ours.Contains(type.Assembly) && (type.Assembly == typeof(Node).Assembly || Holds(type) || method.IsGenericMethod && method.GetGenericArguments().Any(t => t.IsValueType || Holds(t)));
    private static bool Holds(Type type) => type.IsGenericType && type.GetGenericArguments().Any(t => t.IsValueType || Holds(t));

    /// <summary>What a method calls, read from its own code.</summary>
    private static IEnumerable<MethodBase> CallsOf(MethodBase method)
    {
        if (method.GetMethodBody()?.GetILAsByteArray() is not { } code) yield break;
        Type[]? ofType = method.DeclaringType is { IsGenericType: true } type ? type.GetGenericArguments() : null, ofMethod = method.IsGenericMethod ? method.GetGenericArguments() : null;
        for (int at = 0; at < code.Length;)
        {
            OpCode step = code[at] == 0xFE ? Two[code[at + 1]] : One[code[at]];
            at += step.Size;
            if (step.OperandType == OperandType.InlineMethod)
            {
                MethodBase? called = null;
                try { called = method.Module.ResolveMethod(BitConverter.ToInt32(code, at), ofType, ofMethod); } catch (Exception) { }
                if (called != null) yield return called;
            }
            at += step.OperandType switch
            {
                OperandType.InlineNone => 0, OperandType.ShortInlineBrTarget or OperandType.ShortInlineI or OperandType.ShortInlineVar => 1, OperandType.InlineVar => 2,
                OperandType.InlineI8 or OperandType.InlineR => 8, OperandType.InlineSwitch => 4 + 4 * BitConverter.ToInt32(code, at), _ => 4,
            };
        }
    }

    private static readonly OpCode[] One = new OpCode[256], Two = new OpCode[256];

    static Rehearsal()
    {
        foreach (FieldInfo field in typeof(OpCodes).GetFields(BindingFlags.Public | BindingFlags.Static))
            if (field.GetValue(null) is OpCode step) (step.Size == 1 ? One : Two)[step.Value & 255] = step;
    }
}
