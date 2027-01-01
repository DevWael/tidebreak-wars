using Mono.Cecil;
using Mono.Cecil.Cil;

/// <summary>
/// Everything of the game is translated well at once (docs/lighter.md). For code that runs a single time that is only waiting, and there is much of it before
/// the first screen: the starting values of each class, and the lists with which each class tells the engine what it has. These are translated quickly.
/// So is what a node does when it comes into the game. What goes round and round stays as it is, and so does whatever the engine calls afterwards.
/// </summary>
internal static class Once
{
    public static int Mark(ModuleDefinition module)
    {
        int marked = 0;
        foreach (MethodDefinition method in module.GetTypes().SelectMany(t => t.Methods).Where(m => m.HasBody && IsOnce(m) && !GoesRound(m)))
        {
            method.ImplAttributes |= MethodImplAttributes.NoOptimization | MethodImplAttributes.NoInlining;
            marked++;
        }
        return marked;
    }

    private static bool IsOnce(MethodDefinition method) => method is { IsConstructor: true, IsStatic: true }
        || method.Name is "_Ready" or "GetGodotMethodList" or "GetGodotPropertyList" or "GetGodotSignalList" or "GetGodotPropertyDefaultValues" or "GetGodotMethodTrampolines" or "GetGodotPropertyTrampolines" or "GetGodotSignalTrampolines";

    private static bool GoesRound(MethodDefinition method) => method.Body.Instructions.Any(i => i.Operand is Instruction to && to.Offset <= i.Offset || i.Operand is Instruction[] ways && ways.Any(w => w.Offset <= i.Offset));
}
