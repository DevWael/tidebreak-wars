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
    public const float NormalZoom = 205, NormalTilt = 54.2f;
    private float _zoom = NormalZoom, _wantedZoom = NormalZoom, _chosenZoom = NormalZoom, _chosenTurn;
    // Pictures and measurements always look the same, whatever the player has chosen.
    private float ChosenZoom => _follows ? Settings.Zoom : NormalZoom;
    private float ChosenTurn => _follows ? Mathf.DegToRad(Settings.Turn) : 0;
    private float ChosenTilt => _follows ? Settings.Tilt : NormalTilt;
    private float _yaw;
    internal const int MostBookmarks = 4;
    private readonly Vector3?[] _bookmarks = new Vector3?[MostBookmarks];

    private Vector3? _zoomTo; // the place on the ground that stays under the mouse while the view zooms

    /// <param name="mouse">The view goes towards what is here. Without it, towards the middle.</param>
    public void Zoom(float factor, Vector2? mouse = null)
    {
        _wantedZoom = Mathf.Clamp(_wantedZoom * Mathf.Pow(factor, Settings.ZoomSpeed), 55, 330);
        _zoomTo = mouse is { } at && !PointerOnScreen && Settings.Has(Habit.ZoomToMouse) ? GroundUnder(at) : null;
    }

    private void ResetCamera() { _yaw = ChosenTurn; _wantedZoom = ChosenZoom; _zoomTo = null; }

    private void Pan(Vector2 pixels)
    {
        float scale = _zoom / 900f;
        _focus += new Vector3(pixels.X * scale, 0, pixels.Y * scale * 1.3f * Mathf.Sin(Mathf.DegToRad(NormalTilt)) / Mathf.Sin(Mathf.DegToRad(ChosenTilt))).Rotated(Vector3.Up, _yaw);
    }

    /// <summary>Development only.</summary>
    public void LookFrom(Vector2 place, float zoom, float yaw) { LookAt(place); _zoom = _wantedZoom = zoom; _yaw = yaw; }
    /// <summary>Development only.</summary>
    public void HideHud() => HudHidden = true;
    public void HideRings() => _ringDraw.Visible = false;

    /// <summary>The main building of an ally, or any other that he has.</summary>
    public void LookAtAlly(int player)
    {
        int home = Enumerable.Range(0, Now.Count).Where(i => Now.Alive[i] && Now.Player[i] == player && Now.Kind[i] == Mover.Fixed).OrderBy(i => Match.World.Types[Now.Type[i]].Role == Role.Command ? 0 : 1).FirstOrDefault(-1);
        if (home >= 0) LookAt(new Vector2(Now.Place[home].X, Now.Place[home].Z));
    }

    public void LookAt(Vector2 place) { _focus = new Vector3(place.X, 0, place.Y); _zoomTo = null; }

    /// <summary>Development only: somebody else holds the camera, before anything is drawn for it. See Inspect.cs.</summary>
    internal Action? Cameraman { get; set; }

    private float _heldFor; // how long a key for turning or for near and far is down

    /// <summary>The press gives one step at once. Held, the view goes on until the key is let go.</summary>
    private void KeepTurning(float delta)
    {
        int turn = (Keys.Holds(Act.TurnRight) ? 1 : 0) - (Keys.Holds(Act.TurnLeft) ? 1 : 0), near = (Keys.Holds(Act.ZoomIn) ? 1 : 0) - (Keys.Holds(Act.ZoomOut) ? 1 : 0);
        _heldFor = turn == 0 && near == 0 ? 0 : _heldFor + delta;
        if (_heldFor < 0.25f) return;
        _yaw += turn * 1.6f * delta;
        if (near != 0) Zoom(Mathf.Exp(-near * 1.4f * delta));
    }

    private void MoveCamera(float delta)
    {
        if (Cameraman != null) { Cameraman(); return; }
        if (Filmed) { FollowDirector(); return; }
        if (Photo is { } eye) { FollowPhoto(eye); return; }
        if (WatchesIsleFall(delta) || WatchesDive(delta)) return;
        Vector2 way = Vector2.Zero;
        if (!Paused)
        {
            if (Keys.Holds(Act.ScrollLeft)) way.X--;
            if (Keys.Holds(Act.ScrollRight)) way.X++;
            if (Keys.Holds(Act.ScrollUp)) way.Y--;
            if (Keys.Holds(Act.ScrollDown)) way.Y++;
            KeepTurning(delta);
            Vector2 mouse = GetViewport().GetMousePosition(), size = GetViewport().GetVisibleRect().Size;
            way += Pad.View;
            if (Settings.Has(Habit.EdgeScroll) && (!Pad.InUse || Pad.Pushes) && way == Vector2.Zero && GetWindow().HasFocus() && _leftDown == null && _rightDown == null && (GetWindow().Mode == Window.ModeEnum.Fullscreen || new Rect2(-2, -2, size + new Vector2(4, 4)).HasPoint(mouse)))
            {
                if (mouse.X < 6) way.X--;
                if (mouse.X > size.X - 6) way.X++;
                if (mouse.Y < 6) way.Y--;
                if (mouse.Y > size.Y - 6) way.Y++;
            }
        }
        // Rapid scroll: the view keeps moving while the right button is held, faster the further the mouse is pulled.
        if (ScrollFrom is { } anchor && !Paused) Pan((GetViewport().GetMousePosition() - anchor) * 3 * Settings.ScrollSpeed * delta);
        _focus += new Vector3(way.X, 0, way.Y).Rotated(Vector3.Up, _yaw) * _zoom * 1.1f * Settings.ScrollSpeed * delta;
        if (ChosenZoom != _chosenZoom) (_chosenZoom, _wantedZoom, _zoomTo) = (ChosenZoom, ChosenZoom, null); // changed in the settings: show it at once
        if (ChosenTurn != _chosenTurn) _yaw = _chosenTurn = ChosenTurn;
        float before = _zoom;
        _zoom = Mathf.Lerp(_zoom, _wantedZoom, 1 - Mathf.Exp(-12 * delta));
        if (_zoomTo is { } target && way == Vector2.Zero && ScrollFrom == null) _focus += (target with { Y = 0 } - _focus) * (1 - _zoom / before);
        _focus = new Vector3(Mathf.Clamp(_focus.X, 10, Map.Wide * 2 - 10), 0, Mathf.Clamp(_focus.Z, 10, Map.High * 2 - 10));
        // From above everything is judged best. Close to the ground the view tips up, at the same distance.
        float low = Settings.Has(Habit.LowView) ? Mathf.SmoothStep(125, 55, _zoom) : 0, steep = Mathf.DegToRad(Mathf.Lerp(ChosenTilt, 38, low)), far = _zoom * 1.232f;
        Camera.Position = _focus + new Vector3(0, far * Mathf.Sin(steep), far * Mathf.Cos(steep)).Rotated(Vector3.Up, _yaw);
        Camera.LookAt(_focus);
        Camera.Position += Vector3.Up * RaisedOverIsle(delta);
        Camera.Position += Shaking;
    }

    /// <summary>The spot on the ground, or on the water above it, under a point of the screen.</summary>
    public Vector3? GroundUnder(Vector2 screen)
    {
        Vector3 from = Camera.ProjectRayOrigin(screen), way = Camera.ProjectRayNormal(screen);
        if (way.Y >= -0.01f) return null;
        float water = Tides.Level(Now.Tick) / 1000f;
        for (float t = Math.Max(0, from.Y - (Match.World.Map.OnIsle == null ? 9 : 40)) / -way.Y; t < 1200; t += 0.8f)
        {
            Vector3 point = from + way * t;
            if (point.X < 0 || point.Z < 0 || point.X >= Map.Wide * 2 || point.Z >= Map.High * 2) { if (point.Y < 0) return null; continue; }
            if (point.Y <= Math.Max(water, Snapshot.GroundAt(Match.World.Map, (int)(point.X * 1000), (int)(point.Z * 1000)))) return point;
        }
        return null;
    }

    private bool OnScreen(int i) => OnScreen(PlaceOf(i));
    internal bool OnScreen(Vector3 place) => !Camera.IsPositionBehind(place) && GetViewport().GetVisibleRect().HasPoint(Camera.UnprojectPosition(place));
}
