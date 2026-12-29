using Godot;

namespace TidebreakWars.Game;

// How far the shadow of the sun reaches: as far as the picture shows ground, and no further. See docs/smooth.md.
public partial class Terrain
{
    /// <summary>Development only, for the film of the first screen: shadows up to the horizon, or a line crosses the sea where they end.</summary>
    internal static bool FarShadows { get; set; }

    /// <summary>
    /// The camera looks down on the battle, so near and far ground are nearly the same distance away. One picture of the shadows for all of it is as
    /// sharp there as two, and everything that throws a shadow is drawn once instead of twice. A camera near the ground looks far, and gets both.
    /// </summary>
    private void ReachOfShadows(float zoom)
    {
        float far = zoom * 2.3f;
        bool steep = false;
        if (IsInsideTree() && GetViewport().GetCamera3D() is { } eye)
        {
            float half = Mathf.DegToRad(eye.Fov) / 2, down = Mathf.Asin(Mathf.Clamp(eye.GlobalBasis.Z.Y, -1, 1)) - half; // how steeply the upper edge of the picture looks down
            steep = down > 0.45f;
            if (down > 0.2f) far = Math.Min(far, (eye.GlobalPosition.Y + 6) / Mathf.Sin(down) * Mathf.Cos(half) * 1.06f);
        }
        if (_undoPhoto != null)
        {
            // A soldier stands near before the camera of the photo mode, and the hills behind it are far.
            (_sun.DirectionalShadowMode, _sun.DirectionalShadowMaxDistance, _sun.DirectionalShadowSplit1, _sun.DirectionalShadowSplit2, _sun.DirectionalShadowSplit3) =
                (DirectionalLight3D.ShadowMode.Parallel4Splits, Math.Max(far, 260), 0.09f, 0.24f, 0.52f);
            return;
        }
        if (FarShadows)
        {
            (_sun.DirectionalShadowMode, _sun.DirectionalShadowMaxDistance, _sun.DirectionalShadowSplit1, _sun.DirectionalShadowSplit2, _sun.DirectionalShadowSplit3) =
                (DirectionalLight3D.ShadowMode.Parallel4Splits, Math.Max(far, 900), 0.07f, 0.18f, 0.42f);
            return;
        }
        DirectionalLight3D.ShadowMode mode = steep ? DirectionalLight3D.ShadowMode.Orthogonal : DirectionalLight3D.ShadowMode.Parallel2Splits;
        if (_sun.DirectionalShadowMode != mode) _sun.DirectionalShadowMode = mode;
        _sun.DirectionalShadowMaxDistance = far;
        _sun.DirectionalShadowSplit1 = 0.55f;
    }
}
