using Mono.Cecil;
using Mono.Cecil.Cil;

/// <summary>
/// Repairs the library of the engine that is shipped with the game. When C# gives back a list, a table, a name or a path, the library hands the engine the
/// address of a field inside a C# object and does not hold it in its place. The clean-up of C# may move the object at that moment: the engine then gives back
/// what belongs to somebody else, and the program dies, there or later. Here the value goes into a local variable first, which never moves. See docs/hunt.md.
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
        if (done.Count != Known.Length) return Stop($"only {string.Join(", ", done)} were found");
        module.Types.Add(new TypeDefinition("", Mark, TypeAttributes.NotPublic | TypeAttributes.Abstract | TypeAttributes.Sealed, module.TypeSystem.Object));
        Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(to))!);
        module.Write(to);
        Console.WriteLine($"the library of the engine gives back from a place that does not move: {string.Join(", ", done)}");
        return 0;
    }

    /// <summary>Loud, and as an error of the build. In docs/hunt.md stands what to do.</summary>
    private static int Stop(string why)
    {
        Console.Error.WriteLine($"src/Holder/Library.cs : error HOLD1: The library of the engine was NOT repaired: {why}. See \"The library of the engine is shipped with a repair\" in docs/hunt.md.");
        return 1;
    }
}
