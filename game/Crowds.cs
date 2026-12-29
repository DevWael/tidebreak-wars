using Godot;

namespace TidebreakWars.Game;

/// <summary>Lists of equal shapes for the graphics card that grow when an army does. Nothing is left out because a list was too short.</summary>
public static class Crowds
{
    public static void Put(MultiMesh group, int index, Transform3D where, Color colour, Color pose)
    {
        MakeRoom(group, index);
        group.SetInstanceTransform(index, where);
        group.SetInstanceColor(index, colour);
        group.SetInstanceCustomData(index, pose);
    }

    /// <summary>Doubles the list when it has no place for this number. Godot empties a list that changes its length, so what is in it is put back.</summary>
    public static void MakeRoom(MultiMesh group, int index)
    {
        int before = group.InstanceCount;
        if (index < before) return;
        float[] kept = group.Buffer;
        group.InstanceCount = Math.Max(index + 1, before * 2);
        if (before == 0 || kept.Length == 0) return; // without a screen nothing is kept
        // One by one and not as a whole (Buffer): after that Godot does not know any more what is in the list, and the next single step reads
        // it back from the graphics card. For that everything stops until all pictures on their way are done.
        int each = kept.Length / before;
        for (int n = 0; n < before; n++)
        {
            ReadOnlySpan<float> of = kept.AsSpan(n * each, each);
            group.SetInstanceTransform(n, new Transform3D(new Vector3(of[0], of[4], of[8]), new Vector3(of[1], of[5], of[9]), new Vector3(of[2], of[6], of[10]), new Vector3(of[3], of[7], of[11])));
            if (group.UseColors) group.SetInstanceColor(n, new Color(of[12], of[13], of[14], of[15]));
            if (group.UseCustomData) { int at = group.UseColors ? 16 : 12; group.SetInstanceCustomData(n, new Color(of[at], of[at + 1], of[at + 2], of[at + 3])); }
        }
    }
}
