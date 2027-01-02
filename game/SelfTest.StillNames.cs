using System.Reflection;
using System.Runtime.InteropServices;

namespace TidebreakWars.Game;

// Part of --only=cleanup: the library of the engine tells the engine about the fields of a class, and everything moves in C# while the engine reads. docs/steady.md
public partial class SelfTest
{
    private const int Large = 48, NameOfClass = 32; // one field as the engine gets it, in bytes, and where in it the address of the name of its class is
    private delegate void ReadsFields(nint script, nint name, nint fields, int count);
    private static int _fieldsTold, _fieldsLost;

    private void CheckStillNames()
    {
        MethodInfo? tells = typeof(Godot.Node).Assembly.GetType("Godot.Bridge.ScriptManagerBridge")!.GetMethod("GetPropertyInfoListForType", BindingFlags.Static | BindingFlags.NonPublic);
        (_fieldsTold, _fieldsLost) = (0, 0);
        ReadsFields engine = Reads;
        nint address = Marshal.GetFunctionPointerForDelegate(engine);
        foreach (Type type in typeof(SelfTest).Assembly.GetTypes().Where(t => t is { IsAbstract: false, ContainsGenericParameters: false } && typeof(Godot.Node).IsAssignableFrom(t)).Take(150)) tells!.Invoke(null, [type, (nint)0, address]);
        GC.KeepAlive(engine);
        Check("the engine reads the right names of a class while C# moves everything about", tells != null && _fieldsTold > 20 && _fieldsLost == 0, $"{_fieldsLost} of {_fieldsTold} names were somewhere else");
    }

    private static void Reads(nint script, nint name, nint fields, int count)
    {
        nint[] before = new nint[count];
        for (int n = 0; n < count; n++) before[n] = Marshal.ReadIntPtr(fields + n * Large + NameOfClass) is not 0 and var at ? Marshal.ReadIntPtr(at) : 0;
        GC.Collect(2, GCCollectionMode.Forced, true, true);
        object?[] others = new object?[2000];
        for (int n = 0; n < others.Length; n++) others[n] = new long[] { -1, -1, -1, -1 }; // whatever comes to lie there now
        for (int n = 0; n < count; n++)
        {
            if (before[n] == 0) continue;
            _fieldsTold++;
            if (Marshal.ReadIntPtr(Marshal.ReadIntPtr(fields + n * Large + NameOfClass)) != before[n]) _fieldsLost++;
        }
        GC.KeepAlive(others);
    }
}
