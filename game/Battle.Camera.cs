using Godot;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

// Where the player looks, and where a point of the screen lies on the map.
public partial class Battle
{
    public Camera3D Camera { get; } = new() { Fov = 40, Far = 1500 };
    public Vector3 Focus => _focus;
    public float WantedZoom => _wantedZoom;
    public float Yaw => _yaw;
    private Vector3 _focus;
    private float _zoom = 205, _wantedZoom = 205;
    private float _yaw;
    private readonly Vector3?[] _bookmarks = new Vector3?[4];

    public void Zoom(float factor) => _wantedZoom = Mathf.Clamp(_wantedZoom * factor, 55, 330);

    private void ResetCamera() { _yaw = 0; _wantedZoom = 205; }

    private void Pan(Vector2 pixels)
    {
        float scale = _zoom / 900f;
        _focus += new Vector3(pixels.X * scale, 0, pixels.Y * scale * 1.3f).Rotated(Vector3.Up, _yaw);
    }

    /// <summary>Development only.</summary>
    public void LookFrom(Vector2 place, float zoom, float yaw) { LookAt(place); _zoom = _wantedZoom = zoom; _yaw = yaw; }
    /// <summary>Development only.</summary>
    public void HideHud() => HudHidden = true;

    public void LookAt(Vector2 place) => _focus = new Vector3(place.X, 0, place.Y);

    private void MoveCamera(float delta)
    {
        Vector2 way = Vector2.Zero;
        if (!Paused)
        {
            if (Input.IsKeyPressed(Key.Left)) way.X--;
            if (Input.IsKeyPressed(Key.Right)) way.X++;
            if (Input.IsKeyPressed(Key.Up)) way.Y--;
            if (Input.IsKeyPressed(Key.Down)) way.Y++;
            Vector2 mouse = GetViewport().GetMousePosition(), size = GetViewport().GetVisibleRect().Size;
            if (way == Vector2.Zero && GetWindow().HasFocus() && _leftDown == null && _rightDown == null && (GetWindow().Mode == Window.ModeEnum.Fullscreen || new Rect2(-2, -2, size + new Vector2(4, 4)).HasPoint(mouse)))
            {
                if (mouse.X < 6) way.X--;
                if (mouse.X > size.X - 6) way.X++;
                if (mouse.Y < 6) way.Y--;
                if (mouse.Y > size.Y - 6) way.Y++;
            }
        }
        // Rapid scroll: the view keeps moving while the right button is held, faster the further the mouse is pulled.
        if (ScrollFrom is { } anchor && !Paused) Pan((GetViewport().GetMousePosition() - anchor) * 3 * delta);
        _focus += new Vector3(way.X, 0, way.Y).Rotated(Vector3.Up, _yaw) * _zoom * 1.1f * delta;
        _focus = new Vector3(Mathf.Clamp(_focus.X, 10, Map.Width * 2 - 10), 0, Mathf.Clamp(_focus.Z, 10, Map.Height * 2 - 10));
        _zoom = Mathf.Lerp(_zoom, _wantedZoom, 1 - Mathf.Exp(-12 * delta));
        Camera.Position = _focus + new Vector3(0, _zoom, _zoom * 0.72f).Rotated(Vector3.Up, _yaw);
        Camera.LookAt(_focus);
    }

    /// <summary>The spot on the ground, or on the water above it, under a point of the screen.</summary>
    private Vector3? GroundUnder(Vector2 screen)
    {
        Vector3 from = Camera.ProjectRayOrigin(screen), way = Camera.ProjectRayNormal(screen);
        if (way.Y >= -0.01f) return null;
        float water = Tide.Level(Now.Tick) / 1000f;
        for (float t = (from.Y - 9) / -way.Y; t < 1200; t += 0.8f)
        {
            Vector3 point = from + way * t;
            if (point.X < 0 || point.Z < 0 || point.X >= Map.Width * 2 || point.Z >= Map.Height * 2) { if (point.Y < 0) return null; continue; }
            if (point.Y <= Math.Max(water, Snapshot.GroundAt(Match.World.Map, (int)(point.X * 1000), (int)(point.Z * 1000)))) return point;
        }
        return null;
    }

    private bool OnScreen(int i) => !Camera.IsPositionBehind(PlaceOf(i)) && GetViewport().GetVisibleRect().HasPoint(Camera.UnprojectPosition(PlaceOf(i)));
}
