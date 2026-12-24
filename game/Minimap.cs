using Godot;
using static TidebreakWars.Game.Look;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

/// <summary>The minimap: ground and water, vents, units and what the camera sees. Left-click looks there, right-click sends the selected units there.</summary>
public sealed partial class Minimap(Hud hud) : HudPart(hud)
{
    private const int MapWidth = 336, MapHeight = 300;

    private readonly ImageTexture _map = new();
    private readonly byte[] _pixels = new byte[Map.Cells * 3];
    private readonly Color[] _groundColour = new Color[Map.Cells];
    private double _nextMap;
    private bool _onMap;

    public Rect2 MapBox => new(Size.X - MapWidth - 21, 21 + MatchControls.High, MapWidth, MapHeight);

    public override void _Ready()
    {
        base._Ready();
        for (int cell = 0; cell < Map.Cells; cell++) _groundColour[cell] = Terrain.ColourOf(Battle.Match.World.Map.Ground[cell] / 1000f);
        PaintMap();
    }

    public override void _Process(double delta)
    {
        if (Clock > _nextMap) { _nextMap = Clock + 0.25; PaintMap(); }
        base._Process(delta);
    }

    public override void _Input(InputEvent input)
    {
        if (Battle.Paused || Battle.Now.Winner >= 0) return;
        Vector2? at = input switch { InputEventMouseButton b => b.Position, InputEventMouseMotion m => m.Position, _ => null };
        if (at is not { } point) return;
        bool inside = MapBox.HasPoint(point) && !Battle.HudHidden;
        switch (input)
        {
            case InputEventMouseButton { ButtonIndex: MouseButton.Left, Pressed: true } when inside: _onMap = true; break;
            case InputEventMouseButton { ButtonIndex: MouseButton.Left, Pressed: false } when _onMap: _onMap = false; break;
            case InputEventMouseButton { ButtonIndex: MouseButton.Right, Pressed: true } when inside:
                Vector2 place = OnMap(point);
                Battle.OrderToPlace(new Vector3(place.X, 0, place.Y), ((InputEventMouseButton)input).AltPressed || ((InputEventMouseButton)input).ShiftPressed);
                GetViewport().SetInputAsHandled();
                return;
            default: if (!_onMap || input is not InputEventMouseMotion) return; break;
        }
        Battle.LookAt(OnMap(point));
        GetViewport().SetInputAsHandled();
    }

    private Vector2 OnMap(Vector2 point)
    {
        Vector2 part = (point - MapBox.Position) / MapBox.Size;
        return new Vector2(Mathf.Clamp(part.X, 0, 1) * Map.Width * 2, Mathf.Clamp(part.Y, 0, 1) * Map.Height * 2);
    }

    private void PaintMap()
    {
        float level = Tide.Level(Battle.Now.Tick) / 1000f;
        int[] ground = Battle.Match.World.Map.Ground;
        Color wade = new("7fb9b4"), sail = new("1f6f8a"), deep = new("0c2f4c");
        for (int cell = 0; cell < Map.Cells; cell++)
        {
            float depth = level - ground[cell] / 1000f;
            Color colour = depth <= 0 ? _groundColour[cell] : depth < 1.2f ? wade : depth < 3 ? sail : deep;
            _pixels[cell * 3] = (byte)colour.R8;
            _pixels[cell * 3 + 1] = (byte)colour.G8;
            _pixels[cell * 3 + 2] = (byte)colour.B8;
        }
        _map.SetImage(Image.CreateFromData(Map.Width, Map.Height, false, Image.Format.Rgb8, _pixels));
        Battle.Fog?.PaintMap();
    }

    protected override void Paint(Snapshot now)
    {
        Rect2 box = MapBox;
        Area(box.Grow(5));
        DrawRect(box.Grow(5), Back);
        DrawTextureRect(_map, box, false);
        if (Battle.Fog is { } fog) DrawTextureRect(fog.MapLayer, box, false);
        Vector2 scale = box.Size / new Vector2(Map.Width * 2, Map.Height * 2);
        for (int v = 0; v < now.Owner.Length; v++)
        {
            if (!now.Found[v]) continue;
            Vector3 vent = Battle.VentPlace(v);
            Vector2 at = box.Position + new Vector2(vent.X, vent.Z) * scale;
            DrawCircle(at, 11, new Color(0, 0, 0, 0.55f));
            DrawArc(at, 10, 0, Mathf.Tau, 24, now.Owner[v] < 0 ? Ink : TeamColour[now.Owner[v]], 4);
        }
        for (int i = 0; i < now.Count; i++)
        {
            if (!now.Alive[i]) continue;
            Vector2 at = box.Position + new Vector2(now.Place[i].X, now.Place[i].Z) * scale;
            float size = now.Kind[i] == Mover.Ship ? 7 : 5;
            DrawRect(new Rect2(at - Vector2.One * (size / 2 + 1), Vector2.One * (size + 2)), new Color(0, 0, 0, 0.6f));
            DrawRect(new Rect2(at - Vector2.One * size / 2, Vector2.One * size), Battle.Selected.Contains(i) ? Colors.White : TeamColour[now.Team[i]]);
        }
        // Fresh news: a ring closes in on the place and then blinks for a while.
        foreach (Alert alert in Battle.Alerts.Newest)
        {
            float age = (float)(Battle.Alerts.Clock - alert.Born), old = (float)(Battle.Alerts.Clock - alert.Last);
            if (old > 7 || age > 1 && old % 0.7f > 0.45f && alert != Battle.Alerts.Shown) continue;
            Vector2 at = box.Position + new Vector2(alert.Place.X, alert.Place.Z) * scale;
            float radius = Mathf.Lerp(60, 11, Mathf.Clamp(age / 0.8f, 0, 1));
            DrawArc(at, radius, 0, Mathf.Tau, 36, new Color(0, 0, 0, 0.7f), 5, true);
            DrawArc(at, radius, 0, Mathf.Tau, 36, alert.Colour, 2.5f, true);
        }
        // What the camera sees.
        var corners = new List<Vector2>();
        foreach (Vector2 corner in (ReadOnlySpan<Vector2>)[Vector2.Zero, new(Size.X, 0), Size, new(0, Size.Y)])
        {
            Vector3 from = Battle.Camera.ProjectRayOrigin(corner), way = Battle.Camera.ProjectRayNormal(corner);
            Vector3 hit = from + way * (from.Y / Math.Max(0.05f, -way.Y));
            corners.Add((box.Position + new Vector2(hit.X, hit.Z) * scale).Clamp(box.Position, box.End));
        }
        corners.Add(corners[0]);
        DrawPolyline([.. corners], new Color(1, 1, 1, 0.8f), 1.5f);
        // How many there are is no secret: the computer knows it too. Where they are is.
        if (now.Found.Contains(false)) Text(this, box.Position + new Vector2(10, 22), $"{now.Found.Count(f => f)} of {now.Found.Length} vents found", 17, Ink);
        DrawRect(box, Line, false, 2);
    }
}
