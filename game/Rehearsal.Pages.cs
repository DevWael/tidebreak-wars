using System.Diagnostics;
using System.Reflection;
using System.Reflection.Emit;
using System.Runtime.CompilerServices;
using Godot;

namespace TidebreakWars.Game;

// The pages of the menu come first. Whoever presses an entry of the first screen needs several hundred pieces of the program at once that nobody has needed before: that was half of the time in which the
// game stood still. So their code is translated from the first picture on, on a thread of its own, page after page in the order in which a player finds them, and the page under the mouse before all others.
// The rest of the program waits as before until the models and the shaders are there. docs/smooth.md
public static partial class Rehearsal
{
    private static readonly Dictionary<string, Type[]> PagesOf = new()
    {
        ["start"] = [typeof(SetupScreen)], ["missions"] = [typeof(MissionScreen), typeof(Campaign)], ["conquest"] = [typeof(CoastScreen), typeof(CoastLand)], ["rivals"] = [typeof(RivalsScreen)], ["daily"] = [typeof(DailyScreen)], // no text
        ["together"] = [typeof(TogetherScreen)], ["kept"] = [typeof(SavesScreen), typeof(ReplaysScreen), typeof(RecordScreen), typeof(MedalArt)], ["settings"] = [typeof(SettingsScreen)], // no text
        ["help"] = [typeof(HelpScreen)], ["name"] = [typeof(NameWindow), typeof(LanguageWindow)], ["credits"] = [typeof(CreditsScreen)], ["own"] = [typeof(OwnScreen)], ["armoury"] = [typeof(Standins), typeof(ArmouryScreen), typeof(ArmouryView)], ["home"] = [typeof(HomeScreen)], // no text. It is there already: what it has not needed yet comes last
    };
    // Behind these begins the match, which is no page.
    private static readonly HashSet<string> Beyond = ["Main", "Battle", "Hud", "World", "Match", "Terrain", "MatchState", "Bot", "SelfTest", "Film", "FilmWork", "Showing", "ResultScreen", "LoadingScreen", "PauseScreen", "SpeedTest", "Minimap", "Landscape", "Session"]; // no text

    private static volatile string? _first;
    private static bool _pagesBegun;

    /// <summary>How many pieces of the pages were translated, and how long that took, in s. 0 until it is done.</summary>
    public static (int Methods, double Seconds) PagesDone { get; private set; }

    /// <summary>The mouse lies on the way to this page: it comes before the others.</summary>
    public static void First(string page) => _first = page;
    public static string? Wanted => _first;

    public static void BeginPages()
    {
        if (_pagesBegun || OS.GetCmdlineUserArgs().Contains("--unrehearsed")) return; // no text
        _pagesBegun = true;
        Beside.Slowly("pages", WorkPages); // no text
    }

    private static void WorkPages()
    {
        long began = Stopwatch.GetTimestamp();
        bool tells = OS.GetCmdlineUserArgs().Contains("--times"); // no text
        var round = new Walk();
        List<string> left = [.. PagesOf.Keys];
        round.Openers();
        while (left.Count > 0 && !Beside.Ends)
        {
            string page = _first is { } wanted && left.Contains(wanted) ? wanted : left[0];
            left.Remove(page);
            foreach (Type root in PagesOf[page]) round.Whole(root);
            round.Go(() => _first is { } other && other != page && left.Contains(other)); // somebody points at another page: what is left of this one comes with the next
            round.Hand();
            if (tells) GD.Print($"rehearsal: the page {page} after {Stopwatch.GetElapsedTime(began).TotalSeconds:F2} s, {round.Count} pieces"); // no text
        }
        round.Go(() => false);
        round.Hand();
        PagesDone = (round.Count, Stopwatch.GetElapsedTime(began).TotalSeconds);
    }

    /// <summary>Goes from some types through everything that they call, also in our own code.</summary>
    private sealed class Walk
    {
        private const BindingFlags All = BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly;
        private readonly HashSet<(nint, Type?)> _seen = [];
        private readonly HashSet<Type> _whole = [];
        private readonly Stack<MethodBase> _next = [];
        public int Count { get; private set; }
        private readonly List<Type> _classes = [];

        /// <summary>The engine gets to know what was translated: Ahead.Classes.cs.</summary>
        public void Hand() { foreach (Type type in _classes) Ahead.Classes.Enqueue(type); _classes.Clear(); }

        /// <summary>All of a type, and of those it comes from: the engine calls _Ready and _Draw, and no code says so.</summary>
        public void Whole(Type root)
        {
            for (Type? type = root; type != null && Ours.Contains(type.Assembly) && _whole.Add(type); type = type.BaseType)
            {
                if (type.ContainsGenericParameters || type.IsInterface) return;
                if (typeof(GodotObject).IsAssignableFrom(type) && !type.IsGenericType) _classes.Add(type);
                foreach (MethodBase method in type.GetMethods(All).Cast<MethodBase>().Concat(type.GetConstructors(All))) Add(method);
                // What the engine asks of a class when the first of its kind is made: the build has written it beside the class.
                if (typeof(GodotObject).IsAssignableFrom(type)) foreach (Type named in type.GetNestedTypes(All)) if (named.Name is "MethodName" or "PropertyName" or "SignalName" or "GodotInternal") Whole(named); // no text
            }
        }

        /// <summary>What Main does when a page is asked for. It alone, because behind Main begins everything else.</summary>
        public void Openers()
        {
            foreach (MethodInfo method in typeof(Main).GetMethods(All).Where(m => m.Name.StartsWith("Show") || m.Name.StartsWith("Enter") || m.Name is "Close" or "EndBattle")) Alone(method); // no text
            foreach (Type steps in typeof(Main).GetNestedTypes(All).Where(t => t.Name.StartsWith("<Enter"))) foreach (MethodInfo method in steps.GetMethods(All)) Alone(method); // no text
            static void Alone(MethodInfo method) { try { Translate(method); } catch (Exception) { } }
        }

        private void Add(MethodBase method)
        {
            if (Needless.Contains(method.Name) || method.IsAbstract || method.ContainsGenericParameters || method.DeclaringType?.ContainsGenericParameters == true) return;
            if (_seen.Add((method.MethodHandle.Value, method.DeclaringType))) _next.Push(method);
        }

        public void Go(Func<bool> leaves)
        {
            while (!Beside.Ends && _next.TryPop(out MethodBase? method))
            {
                try { Translate(method); Count++; Follow(method); }
                catch (Exception) { } // some cannot be: then it comes when it is needed
                if (leaves()) return;
            }
        }

        private void Follow(MethodBase method)
        {
            if (method.GetCustomAttribute<StateMachineAttribute>() is { } steps && !steps.StateMachineType.ContainsGenericParameters) Whole(steps.StateMachineType);
            foreach (MethodBase called in CallsOf(method))
            {
                if (called.DeclaringType is not { } of) continue;
                // The engine's own classes have their names in classes beside them.
                if (of.Assembly == typeof(Node).Assembly && _whole.Add(of)) foreach (Type named in of.GetNestedTypes(All)) if (named.Name is "MethodName" or "PropertyName" or "SignalName" && named.TypeInitializer is { } names) Add(names); // no text
                if (!Ours.Contains(of.Assembly) && (of.Assembly == typeof(Node).Assembly || Holds(of)) && of.TypeInitializer is { } begins) Add(begins);
                if (!Ours.Contains(of.Assembly)) { if (NotReady(called)) { Add(called); if (called is ConstructorInfo) Made(of); } continue; }
                if (IsBeyond(of)) continue;
                if (of.TypeInitializer is { } first) Add(first);
                // Of what is made here the engine or a query calls the rest.
                if (called is ConstructorInfo && !called.IsStatic && (typeof(GodotObject).IsAssignableFrom(of) || of.Name.Contains('<'))) Whole(of); else Add(called);
            }
        }

        private void Made(Type made)
        {
            for (Type? type = made; type != null && type.Assembly == typeof(Enumerable).Assembly && Holds(type) && _whole.Add(type); type = type.BaseType)
            {
                foreach (MethodInfo method in type.GetMethods(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly)) if (method.IsVirtual && Asked.Contains(method.Name[(method.Name.LastIndexOf('.') + 1)..])) Add(method);
                if (type.TypeInitializer is { } first) Add(first);
            }
        }

        private static bool IsBeyond(Type type)
        {
            for (Type? of = type; of != null && of != typeof(PauseScreen.FlagFrame); of = of.DeclaringType) if (Beyond.Contains(of.Name)) return true;
            return false;
        }
    }
}
