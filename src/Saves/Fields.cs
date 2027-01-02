using System.Reflection;
using System.Reflection.Emit;
using System.Runtime.CompilerServices;

namespace TidebreakWars.Saves;

/// <summary>The place of a field in an object, to read it and to write it, also when it is private or read-only.</summary>
internal delegate ref TField At<TOwner, TField>(ref TOwner owner);

/// <summary>Finds the fields of a type, whoever has added them.</summary>
internal static class Fields
{
    private const BindingFlags Own = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly;

    /// <summary>All fields of a type and of those it comes from, in an order that stays the same.</summary>
    public static FieldInfo[] Of(Type type)
    {
        var all = new List<FieldInfo>();
        for (Type? t = type; t != null && t != typeof(object) && t != typeof(ValueType); t = t.BaseType) all.InsertRange(0, t.GetFields(Own).OrderBy(f => f.MetadataToken));
        return [.. all];
    }

    /// <summary>The name as it stands in the code: "Winner" for the field behind the property Winner.</summary>
    public static string NameOf(FieldInfo field) => field.Name.StartsWith('<') ? field.Name[1..field.Name.IndexOf('>')] : field.Name;

    public static At<TOwner, TField> At<TOwner, TField>(string name) =>
        At<TOwner, TField>(Of(typeof(TOwner)).FirstOrDefault(f => NameOf(f) == name && f.FieldType == typeof(TField)) ?? throw new MissingFieldException(typeof(TOwner).Name, name));

    public static At<TOwner, TField> At<TOwner, TField>(FieldInfo field)
    {
        var method = new DynamicMethod($"at {field.Name}", typeof(TField).MakeByRefType(), [typeof(TOwner).MakeByRefType()], typeof(Fields).Module, skipVisibility: true);
        ILGenerator code = method.GetILGenerator();
        code.Emit(OpCodes.Ldarg_0);
        if (!typeof(TOwner).IsValueType) code.Emit(OpCodes.Ldind_Ref);
        code.Emit(OpCodes.Ldflda, field);
        code.Emit(OpCodes.Ret);
        return method.CreateDelegate<At<TOwner, TField>>();
    }

    /// <summary>A type without anything that points to an object: its bytes are all there is.</summary>
    public static bool IsPlain(Type type) => type.IsValueType && !(bool)typeof(RuntimeHelpers).GetMethod(nameof(RuntimeHelpers.IsReferenceOrContainsReferences))!.MakeGenericMethod(type).Invoke(null, null)!;

    /// <summary>A record that never changes. Only its values count, and not which copy it is.</summary>
    public static bool IsValueRecord(Type type) => IsValueRecord(type, []);

    /// <summary>A thing in a list that never changes as long as it lies there: such a record, or a pair with one.</summary>
    public static bool NeverChanges(Type type) => IsValueRecord(type) || type.IsValueType && !IsPlain(type) && Of(type).All(f => Never(f.FieldType, []));

    private static bool IsValueRecord(Type type, HashSet<Type> above) =>
        type.IsClass && type.GetMethod("<Clone>$") != null && above.Add(type) && Of(type).All(f => f.IsInitOnly && Never(f.FieldType, [.. above]));

    private static bool Never(Type type, HashSet<Type> above) =>
        type == typeof(string) || IsPlain(type) || (type.IsArray ? Never(type.GetElementType()!, above) : IsValueRecord(type, above));
}
