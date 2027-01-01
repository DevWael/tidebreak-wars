using Mono.Cecil;
using Mono.Cecil.Cil;
using Mono.Cecil.Rocks;

// Runs after the compiler, as a part of the build of the game: every object that goes into a call of the engine is held until the call has ended.
// C# gives the engine only the address of an object. When nobody uses the object after the call, the clean-up of C# may take it while the engine is
// still at work with it, and the program ends. See docs/hunt.md, "Lost in the middle of a call".
//   dotnet TidebreakWars.Holder.dll TidebreakWars.dll FILE_WITH_THE_REFERENCES
if (args is ["--library", var shipped, var repaired]) return Library.Repair(shipped, repaired);
if (args is ["--shipped", var players, ..]) return Shipped.Check(players, args.Contains("--list"));
const string Mark = "HeldForTheEngine";
string file = args[0], pdb = Path.ChangeExtension(file, ".pdb");
var resolver = new DefaultAssemblyResolver();
foreach (string folder in File.ReadAllLines(args[1]).Where(l => l != "").Select(l => Path.GetDirectoryName(l)!).Distinct()) resolver.AddSearchDirectory(folder);
bool symbols = File.Exists(pdb);
using var module = ModuleDefinition.ReadModule(new MemoryStream(File.ReadAllBytes(file)), new ReaderParameters { AssemblyResolver = resolver, ReadSymbols = symbols, SymbolStream = symbols ? new MemoryStream(File.ReadAllBytes(pdb)) : null });
if (module.GetType("", Mark) != null) return 0; // the compiler had nothing to do, so this is done already
module.Types.Add(new TypeDefinition("", Mark, TypeAttributes.NotPublic | TypeAttributes.Abstract | TypeAttributes.Sealed, module.TypeSystem.Object));

AssemblyNameReference system = module.AssemblyReferences.First(a => a.Name == "System.Runtime");
var keep = new MethodReference("KeepAlive", module.TypeSystem.Void, new TypeReference("System", "GC", module, system)) { Parameters = { new ParameterDefinition(module.TypeSystem.Object) } };
// Values that hold an object inside: they are held through their address, because KeepAlive would make a copy on the heap each time.
TypeDefinition holder = module.GetType("TidebreakWars.Game.Handed") ?? throw new InvalidOperationException("Handed is gone");
Dictionary<string, MethodReference> holds = holder.Methods.Where(m => m.Name == "Hold").ToDictionary(m => ((ByReferenceType)m.Parameters[0].ParameterType).ElementType.FullName, m => (MethodReference)m);
int calls = 0, filled = 0, once = Once.Mark(module);
foreach (MethodDefinition method in module.GetTypes().SelectMany(t => t.Methods).Where(m => m.HasBody && m.DeclaringType != holder).ToList())
{
    if (!method.Body.Instructions.Any(i => IsForEngine(i, out _))) continue;
    MethodBody body = method.Body;
    body.SimplifyMacros();
    ILProcessor il = body.GetILProcessor();
    // The same variables serve every call of a method. A variable that holds something a little longer does no harm.
    var pool = new Dictionary<string, List<VariableDefinition>>();
    foreach (Instruction call in body.Instructions.ToList())
    {
        if (!IsForEngine(call, out MethodReference? target)) continue;
        var kinds = new List<TypeReference>();
        if (target!.HasThis && call.OpCode != OpCodes.Newobj) kinds.Add(target.DeclaringType.Resolve() is { IsValueType: true } ? new ByReferenceType(target.DeclaringType) : target.DeclaringType);
        kinds.AddRange(target.Parameters.Select(p => Closed(p.ParameterType, target)));
        // Only from the first object on: what lies below it on the stack stays there.
        int first = kinds.FindIndex(k => IsObject(k) || Hold(k) != null);
        if (first < 0) continue;
        var used = new Dictionary<string, int>();
        var own = new VariableDefinition[kinds.Count];
        for (int n = first; n < kinds.Count; n++)
        {
            string name = kinds[n].FullName;
            if (!pool.TryGetValue(name, out var free)) pool[name] = free = [];
            int number = used.GetValueOrDefault(name);
            used[name] = number + 1;
            if (free.Count == number) { free.Add(new VariableDefinition(module.ImportReference(kinds[n], method))); body.Variables.Add(free[number]); }
            own[n] = free[number];
        }
        // Whoever jumps to the call has to come through the new lines: so the old instruction becomes the first of them, and the call a new one.
        Instruction at = call.Previous?.OpCode == OpCodes.Volatile || call.Previous?.OpCode == OpCodes.Tail ? throw new NotSupportedException($"{method}: {call.Previous}") : call;
        Instruction real = il.Create(OpCodes.Nop);
        (real.OpCode, real.Operand) = (call.OpCode, call.Operand);
        var lines = new List<Instruction>();
        for (int n = kinds.Count - 1; n >= first; n--) lines.Add(il.Create(OpCodes.Stloc, own[n]));
        // For a list that is left out the library of the engine makes an empty one inside the call and does not hold it. So it gets one that is held.
        bool isOfObject = target.DeclaringType.Namespace == "Godot" && target.DeclaringType.Resolve() is { IsValueType: false };
        for (int n = first; n < kinds.Count; n++)
        {
            lines.Add(il.Create(OpCodes.Ldloc, own[n]));
            if (!isOfObject || !IsList(kinds[n]) || n == 0 && target.HasThis) continue;
            Instruction there = il.Create(OpCodes.Nop);
            var empty = new MethodReference(".ctor", module.TypeSystem.Void, module.ImportReference(kinds[n], method)) { HasThis = true };
            lines.AddRange([il.Create(OpCodes.Brtrue, there), il.Create(OpCodes.Newobj, empty), il.Create(OpCodes.Stloc, own[n]), there, il.Create(OpCodes.Ldloc, own[n])]);
            filled++;
        }
        lines.Add(real);
        for (int n = first; n < kinds.Count; n++)
            if (Hold(kinds[n]) is { } hold) { lines.Add(il.Create(kinds[n].IsByReference ? OpCodes.Ldloc : OpCodes.Ldloca, own[n])); lines.Add(il.Create(OpCodes.Call, hold)); }
            else if (IsObject(kinds[n])) { lines.Add(il.Create(OpCodes.Ldloc, own[n])); lines.Add(il.Create(OpCodes.Call, keep)); }
        (at.OpCode, at.Operand) = (lines[0].OpCode, lines[0].Operand);
        foreach (Instruction line in lines.Skip(1)) { il.InsertAfter(at, line); at = line; }
        calls++;
    }
    body.OptimizeMacros();
}
var written = new MemoryStream();
var writtenSymbols = new MemoryStream();
module.Write(written, new WriterParameters { WriteSymbols = symbols, SymbolStream = symbols ? writtenSymbols : null, SymbolWriterProvider = symbols ? new PortablePdbWriterProvider() : null });
File.WriteAllBytes(file, written.ToArray());
if (symbols) File.WriteAllBytes(pdb, writtenSymbols.ToArray());
Console.WriteLine($"{calls} calls of the engine hold what they get, {filled} lists are never left out, {once} methods that run once are translated quickly");
return 0;

MethodReference? Hold(TypeReference type) => holds.GetValueOrDefault((type is ByReferenceType one ? one.ElementType : type).FullName);

static bool IsForEngine(Instruction line, out MethodReference? target)
{
    target = line.Operand as MethodReference;
    if (target == null || line.OpCode != OpCodes.Call && line.OpCode != OpCodes.Callvirt && line.OpCode != OpCodes.Newobj) return false;
    if (target.Name == ".ctor" && line.OpCode == OpCodes.Call) return false; // the base of an object that is just made
    if (line.Previous?.OpCode == OpCodes.Constrained) return false;     // a value, or something of an unknown kind
    return target.DeclaringType.Scope?.Name is "GodotSharp" or "GodotSharp.dll";
}

// Arrays of numbers and texts are copied before the call, so only objects of the engine count, and what may be one.
static bool IsObject(TypeReference type)
{
    if (type is ArrayType { ElementType: var part }) return part.FullName is "Godot.Variant" or "Godot.Callable" || IsObject(part);
    if (type.IsByReference || type.IsPointer || type.IsValueType || type.IsGenericParameter || type.IsFunctionPointer || type.MetadataType == MetadataType.String) return false;
    // A node lives until somebody frees it, whoever forgets it in C#: its wrapper is held by the library of the engine for so long. Most calls are of nodes.
    for (TypeDefinition? one = type.Resolve(); one != null; one = one.BaseType?.Resolve()) if (one.IsValueType || one.FullName == "Godot.Node") return false;
    return type.Resolve() != null;
}

static bool IsList(TypeReference type) => (type is GenericInstanceType one ? one.ElementType : type).FullName is "Godot.Collections.Array" or "Godot.Collections.Dictionary" or "Godot.Collections.Array`1" or "Godot.Collections.Dictionary`2";

// T of a generic call, as it is here.
static TypeReference Closed(TypeReference type, MethodReference target) => type switch
{
    GenericParameter { Type: GenericParameterType.Method } own when target is GenericInstanceMethod made => made.GenericArguments[own.Position],
    GenericParameter { Type: GenericParameterType.Type } own when target.DeclaringType is GenericInstanceType made => made.GenericArguments[own.Position],
    ByReferenceType one => new ByReferenceType(Closed(one.ElementType, target)),
    ArrayType one => new ArrayType(Closed(one.ElementType, target), one.Rank),
    GenericInstanceType one => Filled(one, target),
    _ => type,
};

static GenericInstanceType Filled(GenericInstanceType type, MethodReference target)
{
    var made = new GenericInstanceType(type.ElementType);
    foreach (TypeReference one in type.GenericArguments) made.GenericArguments.Add(Closed(one, target));
    return made;
}
