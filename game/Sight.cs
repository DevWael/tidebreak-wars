using Godot;

namespace TidebreakWars.Game;

/// <summary>
/// Where places of the world are on the screen, for everything that the panels write over units and vents. The engine is asked once for each picture where
/// the camera stands; asking it for each place took as long as painting it.
/// </summary>
public sealed class Sight
{
    private ulong _picture = ulong.MaxValue;
    private Projection _all;
    private Vector3 _eye, _back;
    private float _near;
    private Vector2 _size;

    /// <summary>Call it before a panel is painted: all of them come after the camera has moved.</summary>
    /// <param name="again">The camera may have moved since.</param>
    public void Refresh(Camera3D camera, bool again = false)
    {
        ulong now = Engine.GetProcessFrames();
        if (now == _picture && !again || !camera.IsInsideTree()) return;
        _picture = now;
        Transform3D stands = camera.GetCameraTransform();
        (_eye, _back, _near, _size) = (stands.Origin, stands.Basis.Z.Normalized(), camera.Near, camera.GetViewport().GetVisibleRect().Size);
        _all = camera.GetCameraProjection() * new Projection(stands.AffineInverse());
    }

    /// <summary>The same as IsPositionBehind and UnprojectPosition of the camera. False when it is behind.</summary>
    public bool See(Vector3 place, out Vector2 at)
    {
        at = default;
        if (_back.Dot(place - _eye) > -_near) return false;
        Vector4 seen = _all * new Vector4(place.X, place.Y, place.Z, 1);
        at = new Vector2((seen.X / seen.W * 0.5f + 0.5f) * _size.X, (0.5f - seen.Y / seen.W * 0.5f) * _size.Y);
        return true;
    }
}
