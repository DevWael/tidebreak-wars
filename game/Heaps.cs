using System.Reflection;
using Godot;

namespace TidebreakWars.Game;

/// <summary>
/// Development only: what the memory of C# is full of. It begins at every static field and at the nodes of the tree, goes to whatever they
/// hold, and counts each thing for the first one from which it was reached. For --firsts with --heap. See docs/smooth.md.
/// </summary>
internal static class Heaps
{
    public static void Tell(SceneTree tree, string when)
    {
        long live = GC.GetTotalMemory(true);
        GCMemoryInfo info = GC.GetGCMemoryInfo(GCKind.Any);
        GD.Print($"HEAP {when}: {live >> 20} MB live, large things {info.GenerationInfo[3].SizeAfterBytes >> 20} MB, committed {info.TotalCommittedBytes >> 20} MB, program {System.Environment.WorkingSet >> 20} MB");
        var seen = new HashSet<object>(ReferenceEqualityComparer.Instance);
        var sums = new Dictionary<string, long>();
        var next = new Stack<(object Thing, string Owner)>();
        foreach (Assembly part in AppDomain.CurrentDomain.GetAssemblies().Where(a => a.GetName().Name!.StartsWith("Tidebreak")))
            foreach (Type type in part.GetTypes().Where(t => !t.ContainsGenericParameters))
                foreach (FieldInfo field in type.GetFields(BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly))
                {
                    if (field.IsLiteral || field.FieldType.IsPrimitive) continue;
                    try { if (field.GetValue(null) is { } value) Walk(value, $"{type.Name}.{field.Name}"); } catch (Exception) { } // a type that cannot be made here
                }
        foreach (Node node in All(tree.Root)) if (node.GetType().Assembly == typeof(Heaps).Assembly) Walk(node, node.GetType().Name);
        foreach ((string owner, long size) in sums.OrderByDescending(s => s.Value).Take(45)) if (size > 1 << 20) GD.Print($"  {size / 1048576.0,7:F1} MB {owner}");
        GD.Print($"  {sums.Values.Sum() >> 20} MB found");

        void Walk(object first, string owner)
        {
            next.Push((first, owner));
            while (next.TryPop(out var one))
            {
                (object thing, string of) = one;
                Type type = thing.GetType();
                if (thing is Type or MemberInfo or Assembly or Delegate or Pointer || thing is Node && !ReferenceEquals(thing, first)) continue;
                if (!type.IsValueType && !seen.Add(thing)) continue;
                if (thing is string text) { Count(of, 22 + 2 * text.Length); continue; }
                if (thing is Array array)
                {
                    Type inner = type.GetElementType()!;
                    int each = inner.IsValueType ? SizeOf(inner) : 8;
                    string name = $"{of} {inner.Name}[]";
                    Count(array.LongLength * each > 200_000 ? $"{name} {array.LongLength}" : name, 24 + array.LongLength * each);
                    if (inner.IsPrimitive || inner.IsEnum || inner.IsValueType && !Holds(inner)) continue;
                    foreach (object? value in array) if (value != null) next.Push((value, of));
                    continue;
                }
                if (!type.IsValueType) Count(of, 24);
                for (Type? t = type; t != null && t != typeof(object) && t != typeof(GodotObject); t = t.BaseType)
                    foreach (FieldInfo field in t.GetFields(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly))
                    {
                        if (!type.IsValueType) Count(of, field.FieldType.IsValueType ? SizeOf(field.FieldType) : 8);
                        if (field.FieldType.IsPointer || field.FieldType.IsPrimitive || field.FieldType.IsEnum || field.FieldType.IsValueType && !Holds(field.FieldType)) continue;
                        if (field.FieldType.IsByRefLike) continue;
                        object? value = field.GetValue(thing);
                        if (value == null) continue;
                        // One step below the first thing the way still has a name: that tells most.
                        next.Push((value, ReferenceEquals(thing, first) && of == owner && !of.Contains('/') ? $"{of}/{field.Name}" : of));
                    }
            }
        }
        void Count(string owner, long size) => sums[owner] = sums.GetValueOrDefault(owner) + size;
    }

    private static readonly Dictionary<Type, bool> _holds = [];
    private static bool Holds(Type type)
    {
        if (_holds.TryGetValue(type, out bool holds)) return holds;
        _holds[type] = false;
        return _holds[type] = type.GetFields(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic).Any(f => !f.FieldType.IsPointer && (!f.FieldType.IsValueType || !f.FieldType.IsPrimitive && !f.FieldType.IsEnum && Holds(f.FieldType)));
    }

    private static readonly Dictionary<Type, int> _sizes = [];
    private static int SizeOf(Type type)
    {
        if (_sizes.TryGetValue(type, out int size)) return size;
        try { size = (int)typeof(System.Runtime.CompilerServices.Unsafe).GetMethod("SizeOf")!.MakeGenericMethod(type).Invoke(null, null)!; } catch (Exception) { size = 8; } // no text
        return _sizes[type] = size;
    }

    private static IEnumerable<Node> All(Node from) => from.GetChildren(true).SelectMany(All).Prepend(from);
}
