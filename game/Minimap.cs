using Godot;
using static TidebreakWars.Game.Look;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

/// <summary>The minimap: ground and water, vents, units and what the camera sees. Left-click looks there, right-click sends the selected units there.</summary>
public sealed partial class Minimap(Hud hud) : HudPart(hud)
{
    private const int MapWidth = 336, MapHeight = 300;
    private const int MostPoints = 800; // along a side of the picture

    private ImageTexture? _map;
    private Vector2 _size; // of the map in m
    private int _wide, _high; // of the picture in points: one for each m, as fine as the landscape that is drawn, or fewer on a large map
    private byte[] _pixels = [], _ground = [], _wade = [];
    private float[] _height = []; // of all points, the lowest first
    private int[] _order = [];   // and which points they are
    private float _painted = -1;
    private double _nextMap;
    private bool _onMap;

    /// <summary>What the panel has for a map.</summary>
    public Rect2 Room => new(Size.X - MapWidth - 28, 20 + MatchControls.High, MapWidth, MapHeight);

    /// <summary>The map itself: in its own proportions in the middle of the room. The maps of 640 x 576 m fill the room.</summary>
    public Rect2 MapBox
    {
        get
        {
            Rect2 room = Room;
            Vector2 size = _size * Math.Min(room.Size.X / _size.X, room.Size.Y / _size.Y);
            return size.X > room.Size.X - 4 && size.Y > room.Size.Y - 4 ? room : new Rect2((room.GetCenter() - size / 2).Round(), size.Round());
        }
    }

    /// <summary>The frame around the map and the buttons above it. The build menu goes below it.</summary>
    public Rect2 Frame => new(Room.Position.X - 12, 12, MapWidth + 24, Room.End.Y);

    public override void _Ready()
    {
        base._Ready();
        Landscape land = Landscape.Of(Map);
        _size = new Vector2(land.MapWide, land.MapHigh);
        int step = (Math.Max(land.MapWide, land.MapHigh) + MostPoints - 1) / MostPoints;
        (_wide, _high) = (land.MapWide / step, land.MapHigh / step);
        (_pixels, _ground, _wade, _height, _order) = (new byte[_wide * _high * 3], new byte[_wide * _high * 3], new byte[_wide * _high * 3], new float[_wide * _high], new int[_wide * _high]);
        using Image picture = land.Picture();
        picture.Convert(Image.Format.Rgb8);
        byte[] colours = picture.GetData();
        var wade = new Color("6d8f90");
        Parallel.For(0, _high, y =>
        {
            for (int x = 0; x < _wide; x++)
            {
                float atX = (x + 0.5f) * step, atY = (y + 0.5f) * step;
                _height[y * _wide + x] = land.HeightAt(atX, atY);
                _order[y * _wide + x] = y * _wide + x;
                // Light from the upper left makes hills and cliffs stand out.
                Vector3 up = land.NormalAt(atX, atY, 1.5f * step);
                float light = Mathf.Clamp(0.55f + 0.75f * up.Dot(new Vector3(-0.45f, 0.75f, -0.48f)), 0.45f, 1.25f);
                var colour = new Color(0, 0, 0);
                for (int n = 0; n < step * step; n++)
                {
                    int at = ((y * step + n / step + Landscape.Beyond) * land.Wide + x * step + n % step + Landscape.Beyond) * 3;
                    colour += new Color(colours[at] / 255f, colours[at + 1] / 255f, colours[at + 2] / 255f);
                }
                colour = (colour / (step * step)).Lightened(0.12f);
                colour = new Color(colour.R * light, colour.G * light, colour.B * light).Clamp();
                Write(_ground, (y * _wide + x) * 3, colour);
                Write(_wade, (y * _wide + x) * 3, wade.Lerp(colour, 0.25f));
            }
        });
        Array.Sort(_height, _order);
        PaintMap();
    }

    private static readonly float[] Depths = [0, 0.12f, 1.2f, 3]; // where the colour of the water changes

    private static void Write(byte[] into, int at, Color colour) => (into[at], into[at + 1], into[at + 2]) = ((byte)(colour.R * 255), (byte)(colour.G * 255), (byte)(colour.B * 255));

    public override void _Process(double delta)
    {
        if (Battle.Paused) _onMap = false;
        if (Clock > _nextMap) { _nextMap = Clock + 0.25; PaintMap(); }
        else Battle.Fog?.PaintMore();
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
            case InputEventMouseButton { ButtonIndex: MouseButton.Left, Pressed: true } when inside && Battle.Aiming >= 0:
                Battle.AimAt(new Vector3(OnMap(point).X, 0, OnMap(point).Y));
                GetViewport().SetInputAsHandled();
                return;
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
        return part.Clamp(Vector2.Zero, Vector2.One) * _size;
    }

    private void PaintMap()
    {
        float level = Battle.Tides.Level(Battle.Now.Tick) / 1000f;
        Battle.Fog?.PaintMap();
        if (Math.Abs(level - _painted) < 0.01f) return;
        Span<byte> foam = stackalloc byte[3], sail = stackalloc byte[3], deep = stackalloc byte[3]; // quiet, so that blue marks stand out on it
        (foam[0], foam[1], foam[2]) = (0xb9, 0xcc, 0xc8);
        (sail[0], sail[1], sail[2]) = (0x28, 0x43, 0x4f);
        (deep[0], deep[1], deep[2]) = (0x12, 0x1f, 0x29);
        if (_map == null) Colour(0, _height.Length, foam, sail, deep);
        // The sea has only reached or left what lies between its old and its new line, and the lines of the other depths.
        else foreach (float depth in Depths) Colour(First(Math.Min(level, _painted) - depth - 0.001f), First(Math.Max(level, _painted) - depth + 0.001f), foam, sail, deep);
        _painted = level;
        using Image image = Image.CreateFromData(_wide, _high, false, Image.Format.Rgb8, _pixels);
        if (_map == null) _map = ImageTexture.CreateFromImage(image); else _map.Update(image);

        int First(float height) { int at = Array.BinarySearch(_height, height); return at < 0 ? ~at : at; }

        void Colour(int from, int to, ReadOnlySpan<byte> foam, ReadOnlySpan<byte> sail, ReadOnlySpan<byte> deep)
        {
            for (int n = from; n < to; n++)
            {
                // The same colours say the same as on the battlefield: tanks can wade through the pale water, ships need the dark.
                float depth = level - _height[n];
                int at = _order[n] * 3;
                ReadOnlySpan<byte> colour = depth <= 0 ? _ground.AsSpan(at, 3) : depth < Depths[1] ? foam : depth < Depths[2] ? _wade.AsSpan(at, 3) : depth < Depths[3] ? sail : deep;
                (_pixels[at], _pixels[at + 1], _pixels[at + 2]) = (colour[0], colour[1], colour[2]);
            }
        }
    }

    private readonly List<(Vector2 At, int Team, int Player, float Area, int Count, bool Chosen, bool Ship)> _crowds = [];

    private static readonly Color Mine = new("a8dcff"); // lighter than land and sea

    private void Hull(Vector2 at, float reach, Color colour) => DrawColoredPolygon([at + new Vector2(-reach * 1.5f, -reach * 0.55f), at + new Vector2(reach * 0.7f, -reach * 0.55f), at + new Vector2(reach * 1.6f, 0), at + new Vector2(reach * 0.7f, reach * 0.55f), at + new Vector2(-reach * 1.5f, reach * 0.55f)], colour);

    private void Diamond(Vector2 at, float reach, Color colour) => DrawColoredPolygon([at + Vector2.Up * reach, at + Vector2.Right * reach, at + Vector2.Down * reach, at + Vector2.Left * reach], colour);

    protected override void Paint(Snapshot now)
    {
        Rect2 box = MapBox;
        Box(this, Frame);
        Area(Frame);
        if (box != Room) DrawRect(Room, new Color("0a141b"));
        DrawTextureRect(_map, box, false);
        if (Battle.Fog is { } fog) DrawTextureRect(fog.MapLayer, box, false);
        Vector2 scale = box.Size / _size;
        Bridge[] bridges = Map.Bridges;
        for (int n = 0; n < bridges.Length && n < now.BridgeStands.Length; n++)
        {
            int[] from = bridges[n].Plan.From, to = bridges[n].Plan.To;
            if (!now.Knows(Map.CellAt((from[0] + to[0]) / 2, (from[1] + to[1]) / 2))) continue;
            Vector2 a = box.Position + new Vector2(from[0], from[1]) / 1000 * scale, b = box.Position + new Vector2(to[0], to[1]) / 1000 * scale;
            DrawLine(a, b, new Color(0, 0, 0, 0.7f), 7);
            if (now.BridgeStands[n]) DrawLine(a, b, new Color("f2e6c8"), 4);
            else { DrawLine(a, a.Lerp(b, 0.28f), Look.Danger, 4); DrawLine(b, b.Lerp(a, 0.28f), Look.Danger, 4); }
        }
        for (int v = 0; v < now.Owner.Length; v++)
        {
            if (!now.Found[v]) continue;
            Vector3 vent = Battle.VentPlace(v);
            Vector2 at = box.Position + new Vector2(vent.X, vent.Z) * scale;
            // A dark plate with six corners and a flame in the colour of its owner: nothing else has this shape. Rings are only for news.
            Color side = now.Owner[v] < 0 ? new Color("d3dde2") : Sides.Colour(now.Owner[v]).Lightened(0.12f);
            Vector2[] hexagon = [.. Enumerable.Range(0, 6).Select(n => at + Vector2.FromAngle(n * Mathf.Tau / 6) * 11)];
            DrawColoredPolygon(hexagon, new Color("0a141b"));
            DrawPolyline([.. hexagon, hexagon[0]], side, 1.6f, true);
            if (Sides.Many && now.Owner[v] >= 0) Sides.Draw(this, at, 6, Sides.SignOf(now.Owner[v]), side, new Color("0a141b"));
            else Icon(this, "vent", at, 14, side);
        }
        _crowds.Clear();
        for (int i = 0; i < now.Count; i++)
        {
            if (!now.Alive[i] && !now.Remembered[i]) continue;
            Vector2 at = box.Position + new Vector2(now.Place[i].X, now.Place[i].Z) * scale;
            if (now.Kind[i] == Mover.Fixed)
            {
                UnitType building = Battle.Match.World.Types[now.Type[i]];
                if (building.OnVent) continue; // the disc of the vent says it
                var foot = new Rect2(at - new Vector2(building.Wide, building.Deep) * scale, new Vector2(building.Wide, building.Deep) * scale * 2);
                DrawRect(foot.Grow(1.5f), new Color(0, 0, 0, 0.7f));
                // A building out of sight is only an outline: it was there when somebody looked last.
                if (now.Remembered[i]) { DrawRect(foot, Sides.ColourOf(now.Player[i]), false, 1.5f); continue; }
                DrawRect(foot, Battle.Selected.Contains(i) ? Colors.White : Sides.ColourOf(now.Player[i]).Darkened(0.12f));
                continue;
            }
            // Units close together become one larger mark, so that a fight shows two sides and not a heap of dots.
            float size = now.Kind[i] switch { Mover.Ship => 9, Mover.Foot => 6.5f, _ => 7.5f };
            int near = _crowds.FindIndex(c => c.Team == now.Team[i] && (c.Player == now.Player[i] || c.Team != Sides.Own) && c.Ship == (now.Kind[i] == Mover.Ship) && c.At.DistanceTo(at) < 11);
            if (near < 0) { _crowds.Add((at, now.Team[i], now.Player[i], size * size, 1, Battle.Selected.Contains(i), now.Kind[i] == Mover.Ship)); continue; }
            var crowd = _crowds[near];
            _crowds[near] = ((crowd.At * crowd.Count + at) / (crowd.Count + 1), crowd.Team, crowd.Player, crowd.Area + size * size, crowd.Count + 1, crowd.Chosen || Battle.Selected.Contains(i), crowd.Ship);
        }
        foreach ((Vector2 at, int team, int player, float area, _, bool picked, bool ship) in _crowds)
        {
            float size = Math.Min(17, Mathf.Sqrt(area));
            Color edge = picked ? Colors.White : new Color(0, 0, 0, 0.75f);
            // An enemy is a diamond: whoever does not tell red from blue still sees the difference.
            if (team != Sides.Own)
            {
                if (Sides.Many) { Sides.Draw(this, at, size * 0.70f, Sides.SignOf(team), Sides.Colour(team), edge); continue; }
                Diamond(at, size * 0.74f + 1.8f, edge);
                Diamond(at, size * 0.74f, Sides.Colour(team));
                continue;
            }
            Color mine = player == Battle.Player ? Mine : Sides.ColourOf(player);
            // Buildings are squares, vehicles and squads are round, ships have the shape of a hull.
            if (ship) { Hull(at, size * 0.62f + 1.8f, edge); Hull(at, size * 0.62f, mine); }
            else { DrawCircle(at, size * 0.56f + 1.7f, edge, true, -1, true); DrawCircle(at, size * 0.56f, mine, true, -1, true); }
        }
        // Where the selected units will go.
        foreach (GroupRoute route in Battle.Routes.Groups)
            for (int n = 0; n < route.Legs.Count; n++)
            {
                if (route.Lines[n].Length < 2) continue;
                Color colour = route.Legs[n].Risk == Risk.None ? Of(route.Legs[n].Kind) : Danger;
                DrawPolyline([.. route.Lines[n].Where((_, k) => k % 6 == 0 || k == route.Lines[n].Length - 1).Select(p => box.Position + new Vector2(p.X, p.Z) * scale)], new Color(colour, 0.9f), 1.8f, true);
            }
        // Where a strike will hit, for everybody, and where fallout lies.
        foreach (StrikeState strike in now.Strikes)
        {
            Power power = strike.Power;
            bool coming = strike.Done == 0, works = !coming && now.Tick < strike.Start + power.Warning + power.Lasts;
            float beat = 0.5f + 0.5f * Mathf.Sin((float)Clock * 8);
            if (coming || works) AreaOf(power, [.. strike.Places.Select(p => new Vector2(p.X, p.Z))], Danger, coming ? 0.22f + 0.25f * beat : 0.2f);
            if (works && power.Works is Works.Beam or Works.Storm or Works.Shells) DrawCircle(box.Position + new Vector2(strike.At.X, strike.At.Z) * scale, Math.Max(3, power.Outer / 1000f * scale.X), new Color(Colors.White, 0.8f));
            if (!coming && power.Fallout > 0) Round(new Vector2(strike.Places[0].X, strike.Places[0].Z), power.Fallout / 1000f, new Color("a8e83a"), 0.28f, 1.5f);
        }
        // What the player aims at.
        if (Battle.AimPlaces is { } aimed && Power.Of(Battle.Match.World.Types[Battle.Aiming]) is { } chosen) AreaOf(chosen, [.. aimed.Select(p => new Vector2(p.X, p.Y) / 1000)], Gold, 0.25f);

        void AreaOf(Power power, Vector2[] places, Color colour, float strength)
        {
            float reach = power.Reach / 1000f;
            if (power.Aim is not (Aim.Line or Aim.Way)) { foreach (Vector2 place in places) Round(place, reach, colour, strength, 2.5f); return; }
            // Everything near the line from the first to the second place.
            Vector2 way = (places[1] - places[0]).Normalized();
            float angle = way.Angle();
            var border = new List<Vector2>();
            for (int n = 0; n <= 24; n++)
                border.Add(box.Position + ((n <= 12 ? places[1] : places[0]) + Vector2.FromAngle(angle - Mathf.Pi / 2 + (n <= 12 ? n : n - 1) * Mathf.Pi / 12 + (n <= 12 ? 0 : Mathf.Pi / 12)) * reach) * scale);
            DrawColoredPolygon([.. border], new Color(colour, strength));
            border.Add(border[0]);
            DrawPolyline([.. border], colour, 2, true);
            if (power.Aim != Aim.Way) return;
            Vector2 tip = box.Position + places[1] * scale, along = way * 9, side = way.Orthogonal() * 7;
            DrawLine(box.Position + places[0] * scale, tip, colour, 2, true);
            DrawColoredPolygon([tip + along, tip + side - along * 0.4f, tip - side - along * 0.4f], colour);
        }

        void Round(Vector2 place, float reach, Color colour, float strength, float line)
        {
            Vector2 at = box.Position + place * scale;
            DrawCircle(at, reach * scale.X, new Color(colour, strength));
            DrawArc(at, reach * scale.X, 0, Mathf.Tau, 40, colour, line, true);
        }
        // Fresh news: a ring closes in on the place and then blinks for a while. Only the newest danger has one.
        var ringed = new List<Vector2>();
        foreach (Alert alert in Battle.Alerts.Newest.OrderBy(a => a.Good))
        {
            float age = (float)(Battle.Alerts.Clock - alert.Born), old = (float)(Battle.Alerts.Clock - alert.Last);
            if (old > 7) continue;
            Vector2 at = box.Position + new Vector2(alert.Place.X, alert.Place.Z) * scale;
            if (ringed.Count >= 1 || ringed.Any(r => r.DistanceTo(at) < 60)) continue;
            ringed.Add(at);
            if (age > 1 && old % 0.7f > 0.45f && alert != Battle.Alerts.Shown) continue;
            float radius = Mathf.Lerp(46, 17, Mathf.Clamp(age / 0.8f, 0, 1));
            DrawArc(at, radius, 0, Mathf.Tau, 36, new Color(0, 0, 0, 0.5f), 3.5f, true);
            DrawArc(at, radius, 0, Mathf.Tau, 36, alert.Colour, 1.8f, true);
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
        if (now.Found.Contains(false)) Plate(this, new Vector2(box.Position.X + 11, box.End.Y - 9), $"{now.Found.Count(f => f)} of {now.Found.Length} vents found", 15, Ink);
        DrawRect(box, Line, false, 2);
    }
}
