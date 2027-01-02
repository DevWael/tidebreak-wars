using System.Collections.Concurrent;
using System.Reflection;
using System.Reflection.Emit;
using Godot;

namespace TidebreakWars.Game;

// The engine has to get to know each class of ours before the first of its kind is made: its methods, its properties and what they are at the beginning. That is some ms for each, and a page has ten
// or twenty of them. Here it happens while the player looks at the first screen, one class with each picture. docs/smooth.md
public static partial class Ahead
{
    /// <summary>The classes of the pages, in the order in which they are translated: see Rehearsal.Pages.cs.</summary>
    internal static readonly ConcurrentQueue<Type> Classes = [];
    private static Func<Type, GodotObject?>? _introduce;
    private static readonly List<GodotObject> _known = []; // as long as somebody holds them the engine does not forget them again
    private static bool _cannot;
    /// <summary>So many of them the engine knows so far.</summary>
    internal static int Introduced { get; private set; }

    /// <returns>Whether there was one.</returns>
    private static bool IntroduceOne()
    {
        if (_cannot || !Classes.TryDequeue(out Type? type)) return false;
        try { if ((_introduce ??= Introducer())(type) is { } known) _known.Add(known); Introduced++; }
        catch (Exception problem)
        {
            _cannot = true; // another version of the engine: then each class comes when it is needed, as before
            GD.PushWarning($"The engine could not get to know {type.Name}: {problem.Message}"); // no text
        }
        return true;
    }

    // What the constructor of every object of the engine calls. It is not open to others, and wants a place for its answer: the class, as the engine knows it.
    private static Func<Type, GodotObject?> Introducer()
    {
        const BindingFlags all = BindingFlags.Static | BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
        MethodInfo ask = typeof(GodotObject).Assembly.GetType("Godot.Bridge.ScriptManagerBridge", true)!.GetMethod("GetOrLoadOrCreateScriptForType", all) ?? throw new MissingMethodException("GetOrLoadOrCreateScriptForType"); // no text
        Type answer = ask.GetParameters()[1].ParameterType.GetElementType()!;
        MethodInfo own = typeof(GodotObject).Assembly.GetType("Godot.NativeInterop.InteropUtils", true)!.GetMethod("UnmanagedGetManaged", all)!; // no text
        var call = new DynamicMethod("Introduce", typeof(GodotObject), [typeof(Type)], typeof(Ahead).Module, true); // no text
        ILGenerator code = call.GetILGenerator();
        LocalBuilder place = code.DeclareLocal(answer);
        code.Emit(OpCodes.Ldloca, place);
        code.Emit(OpCodes.Initobj, answer);
        code.Emit(OpCodes.Ldarg_0);
        code.Emit(OpCodes.Ldloca, place);
        code.Emit(OpCodes.Conv_U);
        code.Emit(OpCodes.Call, ask);
        code.Emit(OpCodes.Ldloca, place);
        code.Emit(OpCodes.Call, answer.GetProperty("Reference", all)!.GetMethod!); // no text
        code.Emit(OpCodes.Call, own);
        if (answer.GetMethod("Dispose", all, []) is { } leave) { code.Emit(OpCodes.Ldloca, place); code.Emit(OpCodes.Call, leave); } // no text
        code.Emit(OpCodes.Ret);
        return call.CreateDelegate<Func<Type, GodotObject?>>();
    }
}
