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
    /// <summary>What the library must have. With another version of the engine this has to be looked at again.</summary>
    private static readonly string[] Known = ["godot_array", "godot_dictionary", "godot_node_path", "godot_string_name", "godot_variant"];

    public static int Repair(string from, string to)
    {
        using var module = ModuleDefinition.ReadModule(new MemoryStream(File.ReadAllBytes(from)));
        var done = new List<string>();
        foreach (TypeDefinition type in module.Types.Where(t => t is { Namespace: "Godot.NativeInterop", IsValueType: true } && Known.Contains(t.Name)))
        {
            MethodDefinition give = type.Methods.Single(m => m is { Name: "Dispose", Parameters.Count: 0 });
            Instruction call = give.Body.Instructions.Single(i => i.Operand is MethodReference { DeclaringType.Name: "NativeFuncs" } to && to.Name.EndsWith("_destroy"));
            if (call.Previous.OpCode != OpCodes.Ldarg_0) throw new NotSupportedException($"{give} is not as it was");
            var still = new VariableDefinition(type);
            give.Body.Variables.Add(still);
            give.Body.InitLocals = true;
            ILProcessor il = give.Body.GetILProcessor();
            foreach (Instruction line in (Instruction[])[il.Create(OpCodes.Ldobj, type), il.Create(OpCodes.Stloc, still), il.Create(OpCodes.Ldloca, still)]) il.InsertBefore(call, line);
            done.Add(type.Name);
        }
        if (done.Count != Known.Length) throw new NotSupportedException($"the library of the engine has only {string.Join(", ", done)}");
        module.Types.Add(new TypeDefinition("", Mark, TypeAttributes.NotPublic | TypeAttributes.Abstract | TypeAttributes.Sealed, module.TypeSystem.Object));
        Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(to))!);
        module.Write(to);
        Console.WriteLine($"the library of the engine gives back from a place that does not move: {string.Join(", ", done)}");
        return 0;
    }
}
