using System.Collections.Concurrent;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;

namespace TidebreakWars.Saves;

/// <summary>
/// How something is written, read and compared. The forms are made from the types of the match itself, field by field, so
/// a new field needs no line here. What no form can keep is refused with its name: see <see cref="NotSupportedException"/>.
/// </summary>
internal abstract class Form
{
    protected static object Make(Type form, params Type[] types) => Activator.CreateInstance(form.MakeGenericType(types), nonPublic: true)!;

    /// <summary>Makes everything that lies in it ready to be written, also what the thing that is there now does not have: it would be made and translated in the middle of the first save.</summary>
    public void Prepare(HashSet<Form> known)
    {
        if (!known.Add(this)) return;
        Translate(this);
        foreach (Form inside in Inside()) inside.Prepare(known);
    }

    /// <summary>The forms of what lies in it.</summary>
    protected virtual IEnumerable<Form> Inside() => [];

    internal static void Translate(object form)
    {
        foreach (MethodInfo method in form.GetType().GetMethods(BindingFlags.Instance | BindingFlags.Public).Where(m => m.Name is "Write" or "WriteSize" && !m.IsAbstract)) // no text
            RuntimeHelpers.PrepareMethod(method.MethodHandle, method.DeclaringType!.IsGenericType ? [.. method.DeclaringType.GetGenericArguments().Select(a => a.TypeHandle)] : null);
    }

    /// <summary>Types with fields of their own, which are looked through. The library has others, and what is in them is its own affair.</summary>
    public static bool IsOurs(Type type) => type.Assembly != typeof(object).Assembly && type.Assembly.GetName().Name is { } name && !name.StartsWith("System") && !name.StartsWith("Godot");
}

/// <summary>The form of a place that holds a T.</summary>
internal abstract class Form<T> : Form
{
    private static Form<T>? _the;
    public static Form<T> The => _the ??= Choose();

    public abstract void Write(Pen pen, ref T value);
    public abstract void Read(Reading from, ref T value);
    /// <summary>The way to the first thing that is not the same, or null.</summary>
    public abstract string? Differs(Twins twins, ref T one, ref T other);
    /// <summary>Finds the objects that are there when a match begins.</summary>
    public virtual void Visit(Origin origin, ref T value) { }

    private static Form<T> Choose()
    {
        Type type = typeof(T);
        if (type == typeof(string)) return (Form<T>)(object)new TextForm();
        if (type.IsPointer || type.IsByRefLike || type == typeof(IntPtr) || type == typeof(UIntPtr) || typeof(Delegate).IsAssignableFrom(type) || type == typeof(object)) throw new NotSupportedException($"{type.Name} cannot be saved");
        return (Form<T>)(Fields.IsPlain(type) ? Make(typeof(PlainForm<>), type) : type.IsValueType ? Make(typeof(StructForm<>), type) : Make(typeof(LinkForm<>), type));
    }
}

internal static class Plain
{
    /// <summary>The bytes of numbers. Only for types that <see cref="Fields.IsPlain"/> knows; an int that can be missing is one too.</summary>
    public static Span<byte> Bytes<T>(Span<T> numbers) => MemoryMarshal.CreateSpan(ref Unsafe.As<T, byte>(ref MemoryMarshal.GetReference(numbers)), checked(numbers.Length * Unsafe.SizeOf<T>()));

    /// <summary>
    /// Whether some of the bytes belong to no number. Three int in a tuple take 16 bytes and not 12, and what is in the last four is
    /// left from other work. So the bytes of two equal ones can differ: compare such things as what they are, and make no print of them.
    /// </summary>
    public static bool HasHoles(Type type) => Filled(type) != SizeOf(type);

    private static int Filled(Type type) => type.IsPrimitive || type.IsEnum || type.IsPointer ? SizeOf(type) : Fields.Of(type).Sum(f => Filled(f.FieldType));
    private static int SizeOf(Type type) => (int)typeof(Unsafe).GetMethod(nameof(Unsafe.SizeOf))!.MakeGenericMethod(type).Invoke(null, null)!;
}

/// <summary>Numbers, enums and structs of them.</summary>
internal sealed class PlainForm<T> : Form<T>
{
    public override void Write(Pen pen, ref T value) => pen.Bytes(Plain.Bytes(new Span<T>(ref value)));

    public override void Read(Reading from, ref T value)
    {
        ReadOnlySpan<byte> bytes = from.Bytes(Unsafe.SizeOf<T>());
        if (typeof(T) == typeof(bool) && bytes[0] > 1) throw new BrokenSaveException("A yes or no is neither");
        bytes.CopyTo(Plain.Bytes(new Span<T>(ref value)));
    }

    public override string? Differs(Twins twins, ref T one, ref T other) => EqualityComparer<T>.Default.Equals(one, other) ? null : $" is {one} and {other}";
}

internal sealed class TextForm : Form<string?>
{
    public override void Write(Pen pen, ref string? value) => pen.Text(value);
    public override void Read(Reading from, ref string? value) => value = from.Text();
    public override string? Differs(Twins twins, ref string? one, ref string? other) => one == other ? null : $" is '{one}' and '{other}'";
}

/// <summary>One field of a class or a struct.</summary>
internal abstract class FieldForm<TOwner>(FieldInfo field)
{
    public readonly string Name = Fields.NameOf(field);
    public abstract void Write(Pen pen, ref TOwner owner);
    public abstract void Read(Reading from, ref TOwner owner);
    public abstract string? Differs(Twins twins, ref TOwner one, ref TOwner other);
    public abstract void Visit(Origin origin, ref TOwner owner);
    public abstract Form Form { get; }

    /// <summary>All fields of a type that are saved.</summary>
    public static FieldForm<TOwner>[] All()
    {
        var forms = new List<FieldForm<TOwner>>();
        foreach (FieldInfo field in Fields.Of(typeof(TOwner)))
        {
            if (LeftOut.Fields.ContainsKey((field.DeclaringType!, Fields.NameOf(field)))) continue;
            try { forms.Add((FieldForm<TOwner>)Activator.CreateInstance(typeof(FieldForm<,>).MakeGenericType(typeof(TOwner), field.FieldType), field)!); }
            catch (TargetInvocationException problem) when (problem.InnerException is NotSupportedException reason) { throw new NotSupportedException($"{typeof(TOwner).Name}.{Fields.NameOf(field)}: {reason.Message}. Give the field another type, or say in LeftOut.cs why a loaded match has it all the same", reason); }
        }
        return [.. forms];
    }
}

internal sealed class FieldForm<TOwner, TField>(FieldInfo field) : FieldForm<TOwner>(field)
{
    private readonly At<TOwner, TField> _at = Fields.At<TOwner, TField>(field);
    private readonly Form<TField> _form = Form<TField>.The;
    public override Form Form { get { Saves.Form.Translate(this); return _form; } }

    public override void Write(Pen pen, ref TOwner owner) => _form.Write(pen, ref _at(ref owner));
    public override void Read(Reading from, ref TOwner owner) => _form.Read(from, ref _at(ref owner));
    public override string? Differs(Twins twins, ref TOwner one, ref TOwner other) => _form.Differs(twins, ref _at(ref one), ref _at(ref other));
    public override void Visit(Origin origin, ref TOwner owner) => _form.Visit(origin, ref _at(ref owner));
}

/// <summary>A struct that holds objects too.</summary>
internal sealed class StructForm<T> : Form<T> where T : struct
{
    private readonly FieldForm<T>[] _fields = FieldForm<T>.All();
    protected override IEnumerable<Form> Inside() => _fields.Select(f => f.Form);

    public override void Write(Pen pen, ref T value) { foreach (var field in _fields) field.Write(pen, ref value); }
    public override void Read(Reading from, ref T value) { foreach (var field in _fields) field.Read(from, ref value); }
    public override void Visit(Origin origin, ref T value) { foreach (var field in _fields) field.Visit(origin, ref value); }

    public override string? Differs(Twins twins, ref T one, ref T other)
    {
        foreach (var field in _fields) if (field.Differs(twins, ref one, ref other) is { } way) return $".{field.Name}{way}";
        return null;
    }
}

internal enum LinkKind : byte { None, Before, Origin, Table, New, NewNamed, Value, Fixed }

/// <summary>
/// A place that points to an object. The file says which one: none, one that came before, one that every match has from
/// its beginning, one of the tables of the game, or a new one. So two places that share an object still share it afterwards.
/// </summary>
internal sealed class LinkForm<T> : Form<T> where T : class?
{
    private static readonly bool _isValue = Fields.IsValueRecord(typeof(T));
    private Body? _usual;
    private Body Usual => _usual ??= Body.Of(typeof(T));
    protected override IEnumerable<Form> Inside() => typeof(T).IsInterface || typeof(T).IsAbstract ? [] : [Usual];

    public override void Write(Pen pen, ref T value)
    {
        object? thing = value;
        if (thing == null) { pen.Byte((byte)LinkKind.None); return; }
        if (pen.Origin?.Tables.TryGetValue(thing, out int number) == true) { pen.Byte((byte)LinkKind.Table); pen.Int(number); return; }
        if (_isValue && pen.Origin?.Fixed.TryGetValue(thing, out number) == true) { pen.Byte((byte)LinkKind.Fixed); pen.Int(number); return; }
        if (_isValue) { pen.Byte((byte)LinkKind.Value); Usual.Write(pen, thing); return; }
        if (pen.Met.TryGetValue(thing, out number)) { pen.Byte((byte)LinkKind.Before); pen.Taking?.Before(pen); pen.Int(number); return; }
        pen.Met.Add(thing, pen.Count++);
        int mark = pen.Taking?.New(pen, thing) ?? 0;
        Type type = thing.GetType();
        Body body = type == typeof(T) ? Usual : Body.Of(type);
        if (pen.Origin?.Numbers.TryGetValue(thing, out number) == true) { pen.Byte((byte)LinkKind.Origin); pen.Int(number); }
        else
        {
            if (body.OnlyFromOrigin) throw new NotSupportedException($"A {type.Name} that comes in the middle of a match cannot be saved, because LeftOut.cs leaves out a part of it");
            if (type == typeof(T)) pen.Byte((byte)LinkKind.New);
            else { pen.Byte((byte)LinkKind.NewNamed); pen.Text(NameOf(type)); }
        }
        body.WriteSize(pen, thing);
        body.Write(pen, thing);
        pen.Taking?.EndOf(mark, pen);
    }

    // Only a few kinds of objects can stand behind another type: a list or an array behind an interface, or one of our own classes.
    private static string NameOf(Type type) => type.IsArray ? "array" : type.IsGenericType && type.GetGenericTypeDefinition() == typeof(List<>) ? "list" :
        IsOurs(type) && !type.IsGenericType ? type.FullName! : throw new NotSupportedException($"A {type.Name} behind a {typeof(T).Name} cannot be saved");

    private static Type TypeOf(string? name)
    {
        Type? type = name switch
        {
            "array" or "list" when typeof(T).IsGenericType && typeof(T).GetGenericArguments() is [var element] => name == "list" ? typeof(List<>).MakeGenericType(element) : element.MakeArrayType(),
            null or "array" or "list" => null,
            _ => typeof(T).Assembly.GetType(name),
        };
        return type != null && typeof(T).IsAssignableFrom(type) && !type.IsAbstract ? type : throw new BrokenSaveException($"There can be no '{name}' in a {typeof(T).Name}");
    }

    public override void Read(Reading from, ref T value)
    {
        if (++from.Depth > Deepest) throw new BrokenSaveException("Objects lie in one another without end");
        Follow(from, ref value);
        from.Depth--;
    }

    private const int Deepest = 200; // a match has less than 20

    private void Follow(Reading from, ref T value)
    {
        switch ((LinkKind)from.Byte())
        {
            case LinkKind.None: value = null!; return;
            case LinkKind.Table: value = Fitting(from.Origin?.TableAt(from.Int())); return;
            case LinkKind.Fixed: value = Fitting(from.Origin?.FixedAt(from.Int())); return;
            case LinkKind.Before: value = Fitting(from.Int() is var before && (uint)before < (uint)from.Met.Count ? from.Met[before] : null); return;
            case LinkKind.Value:
                if (!_isValue) throw new BrokenSaveException($"A {typeof(T).Name} is no record");
                object copy = Usual.New(from);
                Usual.Read(from, copy);
                // The one that is there already may be shared with others.
                if (value == null || Usual.Differs(new Twins(), value, copy) != null) value = (T)copy;
                return;
            case LinkKind.Origin:
                T old = Fitting(from.Origin?.Claim(from.Int()));
                from.Met.Add(old!);
                Body body = Body.Of(old!.GetType());
                body.CheckSize(from, old);
                body.Read(from, old);
                value = old;
                return;
            case LinkKind.New: Fresh(from, Usual, ref value); return;
            case LinkKind.NewNamed: Fresh(from, Body.Of(TypeOf(from.Text())), ref value); return;
            default: throw new BrokenSaveException("A link leads nowhere");
        }
    }

    private static void Fresh(Reading from, Body body, ref T value)
    {
        if (body.OnlyFromOrigin) throw new BrokenSaveException("A new object that only the start of a match can make");
        object made = body.New(from);
        from.Met.Add(made);
        body.Read(from, made);
        value = (T)made;
    }

    private static T Fitting(object? thing) => thing is T fits ? fits : throw new BrokenSaveException($"A link to a {typeof(T).Name} leads to a {thing?.GetType().Name ?? "wrong number"}");

    public override string? Differs(Twins twins, ref T one, ref T other)
    {
        if (one == null || other == null) return one == null && other == null ? null : $" is there only once";
        if (ReferenceEquals(one, other)) return null;
        if (one.GetType() != other.GetType()) return $" is a {one.GetType().Name} and a {other.GetType().Name}";
        if (_isValue) return Usual.Differs(new Twins(), one, other);
        return twins.Pair(one, other) switch { true => null, false => " is shared with other places", _ => Body.Of(one.GetType()).Differs(twins, one, other) };
    }

    public override void Visit(Origin origin, ref T value)
    {
        if (value == null) return;
        if (_isValue) { origin.Keep(value); return; }
        if (!origin.Meet(value)) return;
        Body.Of(value.GetType()).Visit(origin, value);
    }
}

/// <summary>Which object of one match stands for which of the other.</summary>
internal sealed class Twins
{
    private readonly Dictionary<object, object> _there = new(ReferenceEqualityComparer.Instance), _back = new(ReferenceEqualityComparer.Instance);

    /// <summary>True: they are known as a pair. False: one of them belongs to another. Null: they are a pair from now on.</summary>
    public bool? Pair(object one, object other)
    {
        bool known = _there.TryGetValue(one, out object? there), back = _back.TryGetValue(other, out object? here);
        if (known || back) return ReferenceEquals(there, other) && ReferenceEquals(here, one);
        (_there[one], _back[other]) = (other, one);
        return null;
    }
}
