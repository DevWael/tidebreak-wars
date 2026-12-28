using Godot;

namespace TidebreakWars.Game;

// In the photo mode a squad can look at the camera, salute and cheer. Only what is drawn changes: when it is over each man goes on where he was.
public partial class UnitModels
{
    /// <summary>The photo mode is on: units, buildings and giants near the lens are as fine as they can be, with their own shadow, whatever the settings say.</summary>
    internal static bool Close { get; set; }
    internal const float Closer = 2.5f; // as if everything were so much larger on the screen: a photo can be twice as large as it

    internal enum PhotoPose { None, Looks, Salutes, Cheers }

    /// <summary>Who poses, since when, and the pose before.</summary>
    internal readonly Dictionary<int, (PhotoPose Pose, PhotoPose Before, double Since)> Poses = [];
    internal Vector3 PhotoEye { get; set; }
    /// <summary>It goes on while the match stands still.</summary>
    internal double PhotoClock { get; set; }

    internal void NextPose(int unit)
    {
        PhotoPose now = Poses.TryGetValue(unit, out var old) ? old.Pose : PhotoPose.None;
        Poses[unit] = ((PhotoPose)(((int)now + 1) % 4), now, PhotoClock);
    }

    /// <summary>The man as he is drawn while his squad poses.</summary>
    private Man Posed(int unit, int n, SoldierMoves all, in Man man)
    {
        if (Poses.Count == 0 || !Poses.TryGetValue(unit, out var pose)) return man;
        float own = Own(unit, n, 6), age = (float)(PhotoClock - pose.Since) - 0.35f * own; // not all in the same moment
        (PhotoPose is_, float since) = age > 0 ? (pose.Pose, age) : (pose.Before, 10);
        Man shown = man;
        float to = Mathf.Atan2(PhotoEye.X - man.At.X, PhotoEye.Z - man.At.Z);
        float turned = pose.Pose == PhotoPose.None ? 1 - Mathf.SmoothStep(0, 0.5f, age) : pose.Before == PhotoPose.None ? Mathf.SmoothStep(0, 0.5f, age) : 1;
        shown.Faces = Mathf.LerpAngle(man.Faces, to, turned);
        if (is_ == PhotoPose.None) return shown;
        string does = is_ switch { PhotoPose.Cheers => all.Has("cheer"), PhotoPose.Salutes => all.Has("salute"), _ => "idle" };
        SoldierMoves.Move move = all[does];
        (shown.Does, shown.Part) = (does, move.Loops ? ((float)PhotoClock / move.Seconds * (0.9f + 0.2f * own) + own) % 1 : Mathf.Clamp(since / move.Seconds, 0, 1));
        if (since < 0.25f) (shown.Before, shown.Changed) = (RowOf(man, all), since / 0.25f); else shown.Changed = 1;
        return shown;
    }
}
