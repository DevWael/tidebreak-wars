using Godot;
using static TidebreakWars.Game.Look;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

/// <summary>The minimap: ground and water, vents, units and what the camera sees. Left-click looks there, right-click sends the selected units there.</summary>
public sealed partial class Minimap(Hud hud) : HudPart(hud)
{
    private const int MapWidth = 336;
    private float MapHeight => Battle.Base == null ? 300 : Math.Clamp(Size.Y - 656, 240, 300); // with the largest text the build menu needs the room below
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
    public Rect2 Room => new(Size.X - MapWidth - 28, 20 + (Battle.Replay == null ? MatchControls.High : 0), MapWidth, MapHeight);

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
            case InputEventMouseButton { ButtonIndex: MouseButton.Left, Pressed: true } when inside && Battle.Asking != Battle.Nobody:
                Battle.AskOnMap(new Vector3(OnMap(point).X, 0, OnMap(point).Y), 9 * _size.X / MapBox.Size.X);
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

    private readonly MapMarks _marks = new();
    private static readonly Mover[] Layers = [Mover.Ship, Mover.Land, Mover.Hover, Mover.Foot, Mover.Air]; // the later ones lie on top

    private static readonly Color Edge = new(0.01f, 0.04f, 0.06f, 0.85f);

    private void PaintBuildings(Snapshot now, Vector2 corner, Vector2 scale)
    {
        for (int i = 0; i < now.Count; i++)
        {
            if (now.Kind[i] != Mover.Fixed || !now.Alive[i] && !now.Remembered[i]) continue;
            UnitType building = Battle.Match.World.Types[now.Type[i]];
            if (building.OnVent) continue; // the disc of the vent says it
            Vector2 half = new Vector2(building.Wide, building.Deep) * scale;
            var foot = new Rect2(corner + new Vector2(now.Place[i].X, now.Place[i].Z) * scale - half, half * 2);
            Color side = Sides.ColourOf(now.Player[i]);
            // A building out of sight is only an outline: it was there when somebody looked last.
            if (now.Remembered[i]) _marks.AddMemory(foot, side);
            else _marks.AddBuilding(foot, side, Battle.Selected.Contains(i) ? Colors.White : Edge, now.Team[i] != Sides.Own);
        }
        _marks.Draw(this);
        // What a building is for, where its roof has the room.
        for (int i = 0; i < now.Count; i++)
        {
            if (now.Kind[i] != Mover.Fixed || !now.Alive[i] && !now.Remembered[i]) continue;
            UnitType building = Battle.Match.World.Types[now.Type[i]];
            float room = Math.Min(building.Wide * scale.X, building.Deep * scale.Y) * 2;
            if (building.OnVent || room < 7.5f || MapMarks.SignOf(building) is not { } sign) continue;
            Icon(this, sign, corner + new Vector2(now.Place[i].X, now.Place[i].Z) * scale - new Vector2(0, room * 0.05f), Math.Min(room * 0.8f, 13), now.Remembered[i] ? Sides.ColourOf(now.Player[i]) : new Color("07131c"));
        }
    }

    /// <summary>Walls are thin lines in the colour of their player, one for each straight run. A gate is a gap with a light line in it.</summary>
    private void PaintWalls(Snapshot now, Vector2 corner, Vector2 scale)
    {
        int right = Wall.Wide, down = Wall.Wide * Map.Width;
        foreach (WallView wall in now.Walls)
        {
            bool alone = true;
            foreach (int way in (ReadOnlySpan<int>)[right, down])
            {
                bool before = Goes(wall.Cell - way), after = Goes(wall.Cell + way);
                alone &= !before && !after;
                if (before || !after) continue;
                int end = wall.Cell + way;
                while (Goes(end + way)) end += way;
                Stroke(wall.Cell, end);
            }
            if (alone) Stroke(wall.Cell, wall.Cell);

            // The same player, and the same thing: the line of a gate has another look.
            bool Goes(int cell) => now.WallAt(cell) is { } next && next.Player == wall.Player && next.Gate == wall.Gate;
            void Stroke(int from, int to)
            {
                Vector2 a = Of(from), b = Of(to), half = from == to ? new Vector2(1, 0) * scale : (b - a).Normalized() * 2 * scale;
                Color colour = Sides.ColourOf(wall.Player);
                DrawLine(a - half, b + half, Edge, 3.6f);
                DrawLine(a - half, b + half, wall.Gate ? colour.Lightened(0.65f) : colour, wall.Gate ? 1.2f : 1.9f);
            }
        }
        Vector2 Of(int cell) => corner + new Vector2(cell % Map.Width + 1, cell / Map.Width + 1) * Map.CellSize / 1000f * scale;
    }

    /// <summary>Every unit has a mark of its own. So an army shows how many it has, what they are and where they go.</summary>
    private void PaintUnits(Snapshot now, Vector2 corner, Vector2 scale)
    {
        foreach (Mover layer in Layers)
            for (int i = 0; i < now.Count; i++)
            {
                if (now.Kind[i] != layer || !now.Alive[i]) continue;
                bool own = now.Team[i] == Sides.Own, mine = now.Player[i] == Battle.Player;
                Vector2 at = corner + new Vector2(now.Place[i].X, now.Place[i].Z) * scale;
                // Your own are lighter than land and sea.
                bool chosen = mine && Battle.Selected.Contains(i);
                float size = MapMarks.SizeOf(Battle.Match.World.Types[now.Type[i]]);
                // With several enemies it matters more whose it is than what it is.
                if (Sides.Many && !own) { _marks.AddSign(Sides.SignOf(now.Team[i]), at, Math.Max(3.4f, size * 0.95f), Sides.ColourOf(now.Player[i]), Edge); continue; }
                _marks.Add(MapMarks.Of(layer, own), at, layer == Mover.Foot && !own ? 0 : now.Heading[i], size, chosen ? Colors.White : mine ? Sides.ColourOf(now.Player[i]).Lightened(0.4f) : Sides.ColourOf(now.Player[i]), chosen ? new Color("1c6fb5") : Edge);
            }
        _marks.Draw(this);
    }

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
        for (int f = 0; f < now.Gold.Length; f++)
        {
            GoldField field = Battle.Match.Gold[f];
            if (!now.Knows(field.Cell)) continue;
            // Three grains, and fewer when less is left. An empty one is a dark patch.
            Vector2 middle = box.Position + new Vector2(field.X, field.Y) / 1000 * scale;
            float grain = field.Size switch { GoldSize.Small => 1.9f, GoldSize.Large => 2.6f, _ => 3.4f };
            int grains = now.Gold[f] > 0.6f ? 3 : now.Gold[f] > 0.25f ? 2 : now.Gold[f] > 0.02f ? 1 : 0;
            for (int n = 0; n < 3; n++)
            {
                Vector2 spot = middle + Vector2.FromAngle(n * Mathf.Tau / 3 - Mathf.Pi / 2) * grain * 1.25f;
                DrawCircle(spot, grain + 1.1f, new Color(Edge, 0.75f), true, -1, true);
                DrawCircle(spot, grain, n < grains ? new Color("ffc93c") : new Color("6e5a2c"), true, -1, true);
            }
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
        for (int n = 0; n < now.Places.Length; n++)
        {
            PlaceView place = now.Places[n];
            if (!place.Found) continue;
            Vector3 spot = Battle.SpotOf(n);
            Vector2 at = box.Position + new Vector2(spot.X, spot.Z) * scale;
            // A square plate, filled with the colour of who holds it: a vent has six corners and is dark.
            Color side = place.Holder < 0 ? new Color("d3dde2") : Sides.ColourOf(place.Owner);
            float half = Battle.Places[n].Kind == LandmarkKind.Fortress ? 10 : 8;
            var plate = new Rect2(at - Vector2.One * half, Vector2.One * half * 2);
            DrawRect(plate.Grow(1.5f), new Color("0a141b"));
            if (place.Holder >= 0) DrawRect(plate, side);
            DrawRect(plate, place.Taker >= 0 && Clock % 0.6 < 0.3 ? Gold : side, false, 1.5f);
            Icon(this, PlaceLabels.IconOf(Battle.Places[n].Kind), at, half * 1.7f, place.Holder >= 0 ? new Color("07131c") : side);
        }
        PaintWalls(now, box.Position, scale);
        PaintBuildings(now, box.Position, scale);
        PaintMines(now, box.Position, scale);
        PaintUnits(now, box.Position, scale);
        // Where the selected units will go.
        foreach (GroupRoute route in Battle.Routes.Groups)
            for (int n = 0; n < route.Legs.Count; n++)
            {
                if (route.Lines[n].Length < 2) continue;
                Color colour = route.Legs[n].Risk == Risk.None ? Of(route.Legs[n].Kind) : Danger;
                DrawPolyline([.. route.Lines[n].Where((_, k) => k % 6 == 0 || k == route.Lines[n].Length - 1).Select(p => box.Position + new Vector2(p.X, p.Z) * scale)], new Color(colour, 0.9f), 1.8f, true);
            }
        if (now.Harbour is { } harbour) PaintHarbour(harbour, box.Position, scale);
        PaintAllies(now, box, scale);
        if (now.Wave is { } wave) PaintWave(now, wave, box.Position, scale);
        if (now.Sight is { } sight) GoalPanel.Mark(this, box.Position + new Vector2(sight.X, sight.Z) * scale, 12, Clock * 2);
        if (now.Duty is { Place: { } goal }) GoalPanel.Mark(this, box.Position + new Vector2(goal.X, goal.Z) * scale, 9, Clock);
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
        // What a radio mast shows for a moment.
        foreach ((Vector3 seen, double since) in Battle.Glimpses)
        {
            float beat = 0.6f + 0.4f * Mathf.Sin((float)(Battle.Alerts.Clock - since) * 6);
            Round(new Vector2(seen.X, seen.Z), Match.ListenReach / 1000f, Gold with { A = beat }, 0.14f, 2);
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
        if (now.Found.Contains(false)) Plate(this, new Vector2(box.Position.X + 11, box.End.Y - 9), P(now.Found.Length, $"{now.Found.Count(f => f)} of {now.Found.Length} vent found", $"{now.Found.Count(f => f)} of {now.Found.Length} vents found"), 15, Ink);
        DrawRect(box, Line, false, 2);
    }
}
