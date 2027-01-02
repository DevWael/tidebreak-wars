using Mono.Cecil;
using Mono.Cecil.Cil;
using Mono.Cecil.Rocks;

/// <summary>
/// Repairs the library of the engine that is shipped with the game, in two ways, and marks what runs only once (Once.cs) and what is small (Close.cs).
/// First: when C# gives back a list, a table, a name or a path, the library hands the engine the
/// address of a field inside a C# object and does not hold it in its place. The clean-up of C# may move the object at that moment: the engine then gives back
/// what belongs to somebody else, and the program dies, there or later. Here the value goes into a local variable first, which never moves.
/// Second: the library takes the inside out of a list, a table, a name, a path or a value and hands it to the engine, and nobody holds the owner meanwhile. The
/// clean-up may take the owner, and what it held goes with it. So each owner is put into a variable of its own when its inside is taken out, and is held until
/// after the next calls that get such an inside. See docs/hunt.md.
///   dotnet TidebreakWars.Holder.dll --library GodotSharp.dll WHERE_THE_REPAIRED_ONE_GOES
/// </summary>
internal static class Library
{
    public const string Mark = "GivenBackFromItsPlace";
    /// <summary>The one version of the library that was looked at: 4.8 stable. Another one gets no repair and stops the build.</summary>
    private const string Version = "4.8.0+6b1d9928daae3867beddb1110a99468b4b09cf34";
    private static readonly string[] Known = ["godot_array", "godot_dictionary", "godot_node_path", "godot_string_name", "godot_variant"];

    public static int Repair(string from, string to)
    {
        using var module = ModuleDefinition.ReadModule(new MemoryStream(File.ReadAllBytes(from)));
        string? version = module.Assembly.CustomAttributes.FirstOrDefault(a => a.AttributeType.Name == "AssemblyInformationalVersionAttribute")?.ConstructorArguments[0].Value as string;
        if (version != Version) return Stop($"this is GodotSharp {version}, and the repair is for {Version}");
        if (module.GetType("", Mark) != null) return Stop($"{from} has the repair already");
        var done = new List<string>();
        foreach (TypeDefinition type in module.Types.Where(t => t is { Namespace: "Godot.NativeInterop", IsValueType: true } && Known.Contains(t.Name)))
        {
            MethodDefinition give = type.Methods.Single(m => m is { Name: "Dispose", Parameters.Count: 0 });
            Instruction call = give.Body.Instructions.Single(i => i.Operand is MethodReference { DeclaringType.Name: "NativeFuncs" } to && to.Name.EndsWith("_destroy"));
            if (call.Previous.OpCode != OpCodes.Ldarg_0) return Stop($"{give.FullName} is not as it was");
            var still = new VariableDefinition(type);
            give.Body.Variables.Add(still);
            give.Body.InitLocals = true;
            ILProcessor il = give.Body.GetILProcessor();
            foreach (Instruction line in (Instruction[])[il.Create(OpCodes.Ldobj, type), il.Create(OpCodes.Stloc, still), il.Create(OpCodes.Ldloca, still)]) il.InsertBefore(call, line);
            done.Add(type.Name);
        }
        int once = Once.Mark(module), close = Close.Mark(module); // before anything is put in: the places of the lines are known only for what was read
        (int places, int calls) = HoldOwners(module);
        if (places < 1000) return Stop($"only {places} places were found where the library takes the inside out of something");
        if (done.Count != Known.Length) return Stop($"only {string.Join(", ", done)} were found");
        module.Types.Add(new TypeDefinition("", Mark, TypeAttributes.NotPublic | TypeAttributes.Abstract | TypeAttributes.Sealed, module.TypeSystem.Object));
        Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(to))!);
        module.Write(to);
        Console.WriteLine($"the library of the engine gives back from a place that does not move: {string.Join(", ", done)}; {places} owners are held in {calls} calls; {once} methods that run once are translated quickly, and {close} small ones are built into their callers");
        return 0;
    }

    /// <summary>What has an inside that is given to the engine, and the field with it. Of a value the field with the object that gives it back.</summary>
    private static bool IsInside(Instruction line, out FieldReference inside) =>
        (inside = (line.Operand as FieldReference)!) != null && line.OpCode.Code is Code.Ldfld or Code.Ldflda
        && (inside.Name == "NativeValue" && inside.DeclaringType.FullName is "Godot.Collections.Array" or "Godot.Collections.Dictionary" or "Godot.StringName" or "Godot.NodePath"
            || inside.Name == "NativeVar" && inside.DeclaringType.FullName == "Godot.Variant"
            || inside.Name == "NativePtr" && inside.DeclaringType.FullName == "Godot.GodotObject");

    private static bool IsPointerOf(Instruction line) => line.OpCode == OpCodes.Call && line.Operand is MethodReference { Name: "GetPtr", DeclaringType.FullName: "Godot.GodotObject" };

    /// <summary>A call that may get such an inside: into the engine itself, or with a type or an address that only the engine understands.</summary>
    private static bool Uses(Instruction line)
    {
        if (line.OpCode == OpCodes.Calli) return true;
        if (line.OpCode != OpCodes.Call && line.OpCode != OpCodes.Callvirt && line.OpCode != OpCodes.Newobj || line.Operand is not MethodReference to) return false;
        if (to.Name is ".ctor" && line.OpCode == OpCodes.Call) return false;
        return to.DeclaringType.Name is "NativeFuncs" or "NativeCalls" || to.Parameters.Any(p => Bare(p.ParameterType).Namespace == "Godot.NativeInterop" || Bare(p.ParameterType).DeclaringType?.Namespace == "Godot.NativeInterop");

        static TypeReference Bare(TypeReference type) => type is TypeSpecification { ElementType: var inner } and not GenericInstanceType ? Bare(inner) : type;
    }

    private static (int Places, int Calls) HoldOwners(ModuleDefinition module)
    {
        MethodReference keep = module.GetMemberReferences().OfType<MethodReference>().FirstOrDefault(m => m is { Name: "KeepAlive", DeclaringType.FullName: "System.GC" })
            ?? new MethodReference("KeepAlive", module.TypeSystem.Void, new TypeReference("System", "GC", module, module.AssemblyReferences.First(a => a.Name == "System.Runtime"))) { Parameters = { new ParameterDefinition(module.TypeSystem.Object) } };
        FieldDefinition giver = module.GetType("Godot.Variant").Fields.Single(f => f.Name == "_disposer");
        giver.IsAssembly = true; // it was private, and the lists have to reach it
        int places = 0, calls = 0;
        foreach (MethodDefinition method in module.GetTypes().SelectMany(t => t.Methods).Where(m => m.HasBody))
        {
            // The names that the library knows from the start stay for good: they come from a static field.
            List<Instruction> takes = [.. method.Body.Instructions.Where(i => (IsInside(i, out _) || IsPointerOf(i)) && i.Previous?.OpCode != OpCodes.Ldsfld)];
            if (takes.Count == 0) continue;
            MethodBody body = method.Body;
            body.SimplifyMacros();
            ILProcessor il = body.GetILProcessor();
            body.InitLocals = true;
            var owners = new List<VariableDefinition>();
            List<Instruction> uses = [.. body.Instructions.Where(Uses)];
            foreach (Instruction take in takes)
            {
                bool isValue = IsInside(take, out FieldReference inside) && inside.Name == "NativeVar";
                var owner = new VariableDefinition(module.TypeSystem.Object);
                body.Variables.Add(owner);
                owners.Add(owner);
                // Whoever jumps to the line has to come through the new ones: it becomes the first of them.
                Instruction real = il.Create(OpCodes.Nop);
                (real.OpCode, real.Operand) = (take.OpCode, take.Operand);
                int use = uses.IndexOf(take);
                if (use >= 0) uses[use] = real;
                List<Instruction> lines = isValue ? [il.Create(OpCodes.Ldfld, giver), il.Create(OpCodes.Stloc, owner), real] : [il.Create(OpCodes.Stloc, owner), real];
                (take.OpCode, take.Operand) = (OpCodes.Dup, null);
                Instruction at = take;
                foreach (Instruction line in lines) { il.InsertAfter(at, line); at = line; }
                places++;
            }
            foreach (Instruction use in uses)
            {
                Instruction at = use;
                foreach (VariableDefinition owner in owners)
                    foreach (Instruction line in (Instruction[])[il.Create(OpCodes.Ldloc, owner), il.Create(OpCodes.Call, keep)]) { il.InsertAfter(at, line); at = line; }
                calls++;
            }
            body.OptimizeMacros();
        }
        return (places, calls);
    }

    /// <summary>Loud, and as an error of the build. In docs/hunt.md stands what to do.</summary>
    private static int Stop(string why)
    {
        Console.Error.WriteLine($"src/Holder/Library.cs : error HOLD1: The library of the engine was NOT repaired: {why}. See \"The library of the engine is shipped with a repair\" in docs/hunt.md.");
        return 1;
    }
}
