using Mono.Cecil;
using Mono.Cecil.Cil;

/// <summary>
/// The small methods of places, directions and colours are built into those who call them. .NET does that by itself where it has watched the program for a while,
/// but everything is translated well at once here and never watched (docs/lighter.md), and then it leaves these calls as they are. What a method does stays the
/// same. All small methods of the game as well: tried, and a battle got slower, because the long methods that draw it became too long. See docs/lighter-two.md.
/// </summary>
internal static class Close
{
    private const int Always = 16; // .NET does these by itself
    private const int Most = 320;  // bytes

    public static int Mark(ModuleDefinition module)
    {
        int marked = 0;
        foreach (MethodDefinition method in module.Types.Where(t => t.Namespace == "Godot" && _numbers.Contains(t.Name)).SelectMany(t => t.Methods).Where(m => m.HasBody && m.Name is not (".cctor" or "ToString" or "GetHashCode")))
        {
            if ((method.ImplAttributes & (MethodImplAttributes.NoInlining | MethodImplAttributes.NoOptimization | MethodImplAttributes.AggressiveInlining)) != 0) continue;
            if (method.Body.CodeSize <= Always || method.Body.CodeSize > Most || method.Body.HasExceptionHandlers || method.IsVirtual && !method.IsFinal && !method.DeclaringType.IsSealed) continue;
            // A number is nearly always asked for by a fixed place, and then nothing is left of the question. Who goes round, calls himself or only ends the work is called seldom for what he does.
            if (method.Name != "get_Item" && method.Body.Instructions.Any(i => i.OpCode.Code is Code.Throw or Code.Localloc or Code.Switch || i.Operand is Instruction to && to.Offset <= i.Offset || i.Operand is MethodReference next && next.FullName == method.FullName)) continue;
            method.ImplAttributes |= MethodImplAttributes.AggressiveInlining;
            marked++;
        }
        return marked;
    }

    private static readonly string[] _numbers = ["Vector2", "Vector2I", "Vector3", "Vector3I", "Vector4", "Basis", "Transform2D", "Transform3D", "Quaternion", "Plane", "Projection", "Rect2", "Rect2I", "Aabb", "Color", "Mathf"];
}
