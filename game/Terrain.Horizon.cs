using Godot;

namespace TidebreakWars.Game;

// The sky is drawn in a round of its own: the whole picture, with four points for each and their depth, goes from the graphics card to its memory and
// back for it. At 2560 x 1440 that is about 450 MB. Whoever looks down on a battle sees no sky at all, so then it is left out. See docs/speed.md.
public partial class Terrain
{
    /// <summary>To compare: --always-sky, and the speed test.</summary>
    internal static bool AlwaysSky { get; set; } = OS.GetCmdlineUserArgs().Contains("--always-sky"); // no text

    /// <summary>Right before the picture is drawn, when the camera stands where it will be.</summary>
    private void LeaveOutSky()
    {
        if (!IsInsideTree() || GetViewport().GetCamera3D() is not { } eye) return;
        // Haze is painted with the sky, also where there is none.
        var ground = !AlwaysSky && !_air.FogEnabled && OnlyGround(eye) ? Godot.Environment.BGMode.Color : Godot.Environment.BGMode.Sky;
        if (_air.BackgroundMode != ground) _air.BackgroundMode = ground;
    }

    /// <summary>Whether all four corners of the picture meet the sea, which lies under everything and reaches beyond the map.</summary>
    private bool OnlyGround(Camera3D eye)
    {
        if (eye.Projection != Camera3D.ProjectionType.Perspective) return false;
        Transform3D at = eye.GlobalTransform;
        float sea = _surface.GlobalPosition.Y, high = Mathf.Tan(Mathf.DegToRad(eye.Fov) / 2);
        Vector2 size = GetViewport().GetVisibleRect().Size;
        float wide = high * size.X / Math.Max(1, size.Y);
        var all = new Rect2(-1100, -1100, Land.MapWide + 2200, Land.MapHigh + 2200);
        for (int n = 0; n < 4; n++)
        {
            Vector3 way = at.Basis * new Vector3((n & 1) == 0 ? -wide : wide, (n & 2) == 0 ? -high : high, -1);
            if (way.Y > -0.05f || at.Origin.Y <= sea) return false;
            Vector3 meets = at.Origin + way * ((sea - at.Origin.Y) / way.Y);
            if (!all.HasPoint(new Vector2(meets.X, meets.Z)) || (meets - at.Origin).Length() > eye.Far * 0.9f) return false;
        }
        return true;
    }
}
