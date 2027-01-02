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
    private Vector4 _x, _y, _w; // its rows: what is behind a place on the screen goes through them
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
        (_x, _y, _w) = (new(_all.X.X, _all.Y.X, _all.Z.X, _all.W.X), new(_all.X.Y, _all.Y.Y, _all.Z.Y, _all.W.Y), new(_all.X.W, _all.Y.W, _all.Z.W, _all.W.W));
    }

    /// <summary>The same as IsPositionBehind and UnprojectPosition of the camera. False when it is behind.</summary>
    public bool See(Vector3 place, out Vector2 at)
    {
        at = default;
        float px = place.X, py = place.Y, pz = place.Z;
        if (_back.X * (px - _eye.X) + _back.Y * (py - _eye.Y) + _back.Z * (pz - _eye.Z) > -_near) return false;
        float x = _x.X * px + _x.Y * py + _x.Z * pz + _x.W, y = _y.X * px + _y.Y * py + _y.Z * pz + _y.W, w = _w.X * px + _w.Y * py + _w.Z * pz + _w.W;
        at = new Vector2((x / w * 0.5f + 0.5f) * _size.X, (0.5f - y / w * 0.5f) * _size.Y);
        return true;
    }
}
