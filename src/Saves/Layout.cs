using System.Reflection;
using TidebreakWars.Rules;

namespace TidebreakWars.Saves;

/// <summary>Everything a match is made of, found from its types alone: for the test that no field is forgotten.</summary>
public static class Layout
{
    /// <summary>A field of a match, and why it is not saved, or null when it is.</summary>
    public readonly record struct Entry(string Owner, string Field, string? LeftOut);

    /// <summary>All fields that a type and everything in it can have. It throws, with the name of the field, at the first one that nothing can save.</summary>
    public static Entry[] Of(Type root)
    {
        var entries = new List<Entry>();
        var seen = new HashSet<Type>();
        var waiting = new Queue<(Type Type, string From)>();
        waiting.Enqueue((root, root.Name));
        while (waiting.TryDequeue(out var next))
        {
            (Type type, string from) = next;
            if (type == typeof(string) || Fields.IsPlain(type) || !seen.Add(type)) continue;
            if (type.IsArray) { waiting.Enqueue((type.GetElementType()!, from)); Try(type, from); continue; }
            if (!Form.IsOurs(type)) { foreach (Type part in type.IsGenericType ? type.GetGenericArguments() : []) waiting.Enqueue((part, from)); Try(type, from); continue; }
            Try(type, from);
            foreach (FieldInfo field in Fields.Of(type))
            {
                string name = Fields.NameOf(field);
                string? reason = LeftOut.Fields.GetValueOrDefault((field.DeclaringType!, name));
                entries.Add(new Entry(type.Name, name, reason));
                if (reason == null) waiting.Enqueue((field.FieldType, $"{type.Name}.{name}"));
            }
        }
        return [.. entries];
    }

    private static void Try(Type type, string from)
    {
        // Behind an interface can be many things. Which of them is there shows only in a match, and the tests save many of those.
        if (type.IsInterface || type.IsAbstract) return;
        try { if (type.IsValueType) _ = typeof(Form<>).MakeGenericType(type).GetProperty("The")!.GetValue(null); else _ = Body.Of(type); }
        catch (Exception problem)
        {
            while (problem is TargetInvocationException or TypeInitializationException && problem.InnerException is { } inner) problem = inner;
            if (problem is not NotSupportedException) throw;
            throw new NotSupportedException($"{from}: {problem.Message}", problem);
        }
    }

    /// <summary>Static fields of the rules that can change. A match may not keep anything there, because no save and no second match would know.</summary>
    public static string[] Loose() => [.. typeof(Match).Assembly.GetTypes().Where(t => !t.Name.StartsWith('<'))
        .SelectMany(t => t.GetFields(BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly))
        .Where(f => !f.IsLiteral && !f.IsInitOnly).Select(f => $"{f.DeclaringType!.Name}.{Fields.NameOf(f)}").Where(f => !LeftOut.Statics.ContainsKey(f))];

    /// <summary>What is in the tables that all matches share, each as a number. They can be read-only and still change inside. A table that cannot be looked into has the number 0.</summary>
    public static Dictionary<string, ulong> Shared()
    {
        var all = new Dictionary<string, ulong>();
        foreach (Type type in typeof(Match).Assembly.GetTypes().Where(t => !t.Name.StartsWith('<') && !t.ContainsGenericParameters))
            foreach (FieldInfo field in type.GetFields(BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly).Where(f => f.IsInitOnly && !Fields.IsPlain(f.FieldType) && f.FieldType != typeof(string) && !LeftOut.Statics.ContainsKey($"{type.Name}.{Fields.NameOf(f)}")))
                all[$"{type.Name}.{Fields.NameOf(field)}"] = (ulong)typeof(Layout).GetMethod(nameof(PrintOf), BindingFlags.Static | BindingFlags.NonPublic)!.MakeGenericMethod(field.FieldType).Invoke(null, [field.GetValue(null)])!;
        return all;
    }

    private static ulong PrintOf<T>(T value)
    {
        try
        {
            var pen = new Pen();
            Form<T>.The.Write(pen, ref value);
            return Origin.Print(pen.Written) | 1;
        }
        catch (Exception problem) when (problem is NotSupportedException or TypeInitializationException) { return 0; }
    }
}
