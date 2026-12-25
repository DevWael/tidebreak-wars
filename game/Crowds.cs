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
        Array.Resize(ref kept, kept.Length / before * group.InstanceCount);
        group.Buffer = kept;
    }
}
