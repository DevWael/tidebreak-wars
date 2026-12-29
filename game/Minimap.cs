using Godot;
using static TidebreakWars.Game.Look;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

/// <summary>The minimap: ground and water, vents, units and what the camera sees. Left-click looks there, right-click sends the selected units there.</summary>
public sealed partial class Minimap(Hud hud) : HudPart(hud)
{
    protected override double Rests => 0.05;
    private const float MapWidth = SteelConsole.Wide - 16;
    private float MapHeight => Battle.Base == null ? 292 : Math.Clamp(Size.Y * 0.245f, 232, 292); // with the largest text the build menu needs the room below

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
    public Rect2 Room => new(Size.X - MapWidth - 8, Battle.Replay == null ? MatchControls.High : 8, MapWidth, MapHeight);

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
    public Rect2 Frame => new(Size.X - SteelConsole.Wide, 0, SteelConsole.Wide, Room.End.Y + 6);

    public override void _Ready()
    {
        base._Ready();
        Landscape land = Landscape.Of(Map);
        MiniGround mini = land.Mini;
        (_size, _wide, _high) = (new Vector2(land.MapWide, land.MapHigh), mini.Wide, mini.High);
        (_pixels, _ground, _wade, _height, _order) = (new byte[_wide * _high * 3], mini.Ground, mini.Wade, mini.Height, mini.Order);
        PaintMap();
    }

    /// <summary>What the camera sees, as a frame on the map. It follows the view in every picture, so it is not a part of the map, which rests in between.</summary>
    internal void PaintView(CanvasItem on)
    {
        Rect2 box = MapBox;
        Vector2 scale = box.Size / _size;
        var corners = new List<Vector2>();
        foreach (Vector2 corner in (ReadOnlySpan<Vector2>)[Vector2.Zero, new(Size.X, 0), Size, new(0, Size.Y)])
        {
            Vector3 from = Battle.Camera.ProjectRayOrigin(corner), way = Battle.Camera.ProjectRayNormal(corner);
            Vector3 hit = from + way * (from.Y / Math.Max(0.05f, -way.Y));
            corners.Add((box.Position + new Vector2(hit.X, hit.Z) * scale).Clamp(box.Position, box.End));
        }
        corners.Add(corners[0]);
        on.DrawPolyline([.. corners], new Color(1, 1, 1, 0.8f), 1.5f);
    }

    private static readonly float[] Depths = [0, 0.12f, 1.2f, 3]; // where the colour of the water changes


    public override void _Process(double delta)
    {
        using Spent.Block _ = Spent.Of(Spent.Part.Panels);
        if (Battle.Paused) _onMap = false;
        if (Clock > _nextMap) { _nextMap = Clock + 0.25; PaintMap(); }
        else Battle.Fog?.PaintMore();
        base._Process(delta);
    }

    public override void _Input(InputEvent input)
    {
        if (!IsVisibleInTree() || Battle.Paused || Battle.Now.Winner >= 0) return; // a page of the menu may lie over the battle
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
            // A key of an order was pressed and now the place follows, as on the ground.
            case InputEventMouseButton { ButtonIndex: MouseButton.Left, Pressed: true } order when inside && Battle.Pending != null && Battle.Selected.Count > 0:
                Battle.OrderToPlace(new Vector3(OnMap(point).X, 0, OnMap(point).Y), order.AltPressed || order.ShiftPressed);
                GetViewport().SetInputAsHandled();
                return;
            case InputEventMouseButton { ButtonIndex: MouseButton.Left, Pressed: true } when inside && ArrowAt(point) is >= 0 and var arrow:
                Battle.TakeSide(arrow);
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
        if (_map == null) _map = Handed.Texture(image); else _map.Update(image);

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
    private readonly List<(Mover Kind, Vector2 At)> _dots = [];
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
            // Your own base is one quiet ground under the units: you know what stands there. What one looks for on it is who comes.
            if (now.Team[i] == Sides.Own && now.Alive[i] && !Battle.Selected.Contains(i)) { _marks.AddGround(foot.Grow(1.4f), side.Darkened(0.42f)); continue; }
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
            if (now.Team[i] == Sides.Own || building.OnVent || room < 7.5f || MapMarks.SignOf(building) is not { } sign) continue;
            Icon(this, sign, corner + new Vector2(now.Place[i].X, now.Place[i].Z) * scale - new Vector2(0, room * 0.05f), Math.Min(room * 0.8f, 13), now.Remembered[i] ? Sides.ColourOf(now.Player[i]) : Kit.Ground);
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

    /// <summary>Every enemy has a mark of its own, and of your own all that do not stand in a crowd. So an army shows how large it is, what they are and where they go.</summary>
    private void PaintUnits(Snapshot now, Vector2 corner, Vector2 scale)
    {
        _dots.Clear();
        // The enemies lie on top: they are what one looks for.
        foreach (bool ours in (ReadOnlySpan<bool>)[true, false])
        foreach (Mover layer in Layers)
            for (int i = 0; i < now.Count; i++)
            {
                if (now.Kind[i] != layer || !now.Alive[i] || now.Team[i] == Sides.Own != ours) continue;
                bool own = now.Team[i] == Sides.Own, mine = now.Player[i] == Battle.Player;
                Vector2 at = corner + new Vector2(now.Place[i].X, now.Place[i].Z) * scale;
                // Your own are lighter than land and sea.
                bool chosen = mine && Battle.Selected.Contains(i);
                // Of those that stand as one crowd only a few have a mark: nobody can count them here, and the enemy among them must be seen.
                if (ours) { float apart = layer == Mover.Foot ? 25 : 60; if (IsCrowded(layer, at, apart)) continue; _dots.Add((layer, at)); }
                float size = MapMarks.SizeOf(Battle.Match.World.Types[now.Type[i]]) * (ours ? 1.15f : 1.5f);
                // With several enemies it matters more whose it is than what it is.
                if (Sides.Many && !own) { _marks.AddSign(Sides.SignOf(now.Team[i]), at, Math.Max(3.4f, size * 0.95f), Sides.ColourOf(now.Player[i]), Edge); continue; }
                _marks.Add(MapMarks.Of(layer, own), at, layer == Mover.Foot && !own ? 0 : now.Heading[i], size, chosen ? Colors.White : mine ? Sides.ColourOf(now.Player[i]).Lightened(0.4f) : Sides.ColourOf(now.Player[i]), chosen ? Kit.Lit : Edge);
            }
        _marks.Draw(this);
    }

    private bool IsCrowded(Mover layer, Vector2 at, float apart)
    {
        foreach ((Mover kind, Vector2 other) in _dots) if (kind == layer && other.DistanceSquaredTo(at) < apart) return true;
        return false;
    }

    /// <summary>What the map leaves of its room is under clouds, as all that nobody has seen: the edge of the clouds goes on there as in a mirror.</summary>
    private void PaintBeside(Rect2 box)
    {
        DrawRect(Room, new Color("3f4f60"));
        if (Battle.Fog is not { } fog) return;
        Vector2 left = box.Position - Room.Position, picture = fog.MapLayer.GetSize();
        if (left.X >= 1)
        {
            float part = Math.Min(1, left.X / box.Size.X) * picture.X;
            DrawTextureRectRegion(fog.MapLayer, new Rect2(Room.Position.X, box.Position.Y, -left.X, box.Size.Y), new Rect2(0, 0, part, picture.Y));
            DrawTextureRectRegion(fog.MapLayer, new Rect2(box.End.X, box.Position.Y, -left.X, box.Size.Y), new Rect2(picture.X - part, 0, part, picture.Y));
        }
        if (left.Y >= 1)
        {
            float part = Math.Min(1, left.Y / box.Size.Y) * picture.Y;
            DrawTextureRectRegion(fog.MapLayer, new Rect2(box.Position.X, Room.Position.Y, box.Size.X, -left.Y), new Rect2(0, 0, picture.X, part));
            DrawTextureRectRegion(fog.MapLayer, new Rect2(box.Position.X, box.End.Y, box.Size.X, -left.Y), new Rect2(0, picture.Y - part, picture.X, part));
        }
    }

    protected override void Paint(Snapshot now)
    {
        Rect2 box = MapBox;
        Area(Frame);
        if (box != Room) PaintBeside(box);
        DrawTextureRect(_map, box, false);
        Vector2 scale = box.Size / _size;
        if (Battle.Match.HasWild) PaintFields(now, box.Position, scale);
        if (Battle.Fog is { } fog) DrawTextureRect(fog.MapLayer, box, false);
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
            if (field.Asleep || !now.Knows(field.Cell)) continue;
            // Three grains, and fewer when less is left. An empty one is a dark patch.
            Vector2 middle = box.Position + new Vector2(field.X, field.Y) / 1000 * scale;
            float grain = field.Size switch { GoldSize.Small => 1.4f, GoldSize.Large => 1.9f, _ => 2.4f };
            int grains = now.Gold[f] > 0.6f ? 3 : now.Gold[f] > 0.25f ? 2 : now.Gold[f] > 0.02f ? 1 : 0;
            for (int n = 0; n < 3; n++)
            {
                Vector2 spot = middle + Vector2.FromAngle(n * Mathf.Tau / 3 - Mathf.Pi / 2) * grain * 1.25f;
                Disc(this, spot, grain + 0.8f, new Color(Edge, 0.75f));
                Disc(this, spot, grain, n < grains ? new Color("b8954a") : new Color("5a4c2c"));
            }
        }
        for (int v = 0; v < now.Owner.Length; v++)
        {
            if (!now.Found[v]) continue;
            Vector3 vent = Battle.VentPlace(v);
            Vector2 at = box.Position + new Vector2(vent.X, vent.Z) * scale;
            // A dark plate with six corners and a flame in the colour of its owner: nothing else has this shape. Rings are only for news.
            Color side = now.Owner[v] < 0 ? Kit.Quiet : Sides.Colour(now.Owner[v]).Lightened(0.12f);
            if (now.Owner[v] >= 0)
            {
                // Who holds it hardly ever changes: a small disc, so that the armies are seen. Only a free one is large.
                Disc(this, at, 3.9f, Kit.Ground);
                if (Sides.Many) Sides.Draw(this, at, 4, Sides.SignOf(now.Owner[v]), side, Kit.Ground); else Disc(this, at, 2.4f, side.Darkened(0.15f));
                continue;
            }
            Vector2[] hexagon = [.. Enumerable.Range(0, 6).Select(n => at + Vector2.FromAngle(n * Mathf.Tau / 6) * 9)];
            DrawColoredPolygon(hexagon, Kit.Ground);
            DrawPolyline([.. hexagon, hexagon[0]], side, 1.6f, true);
            Icon(this, "vent", at, 12, side);
        }
        for (int n = 0; n < now.Places.Length; n++)
        {
            PlaceView place = now.Places[n];
            if (!place.Found) continue;
            Vector3 spot = Battle.SpotOf(n);
            Vector2 at = box.Position + new Vector2(spot.X, spot.Z) * scale;
            // A square plate, filled with the colour of who holds it: a vent has six corners and is dark.
            Color side = place.Holder < 0 ? Kit.Quiet : Sides.ColourOf(place.Owner);
            float half = Battle.Places[n].Kind == LandmarkKind.Fortress ? 10 : 8;
            var plate = new Rect2(at - Vector2.One * half, Vector2.One * half * 2);
            DrawRect(plate.Grow(1.5f), Kit.Ground);
            if (place.Holder >= 0) DrawRect(plate, side);
            DrawRect(plate, place.Taker >= 0 ? Gold : side, false, 1.5f);
            Icon(this, PlaceLabels.IconOf(Battle.Places[n].Kind), at, half * 1.7f, place.Holder >= 0 ? Kit.Ground : side);
        }
        PaintStarts(now, box.Position, scale);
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
        if (now.Isle is { } isle) PaintIsle(isle, box.Position, scale);
        PaintPlans(box, scale);
        PaintAllies(now, box, scale);
        PaintSigns(box, scale);
        if (now.Wave is { } wave) PaintWave(now, wave, box.Position, scale);
        if (now.Sight is { } sight) GoalPanel.Mark(this, box.Position + new Vector2(sight.X, sight.Z) * scale, 12, Clock * 2);
        if (now.FriendDuty is { Place: { } his } && now.FriendDuty.Number != now.Duty?.Number) // his goal is a ring in his colour, and does not beat
        {
            Vector2 at = box.Position + new Vector2(his.X, his.Z) * scale;
            DrawCircle(at, 7, new Color(Dark, 0.9f), true, -1, true);
            DrawArc(at, 5, 0, Mathf.Tau, 24, Sides.ColourOf(Battle.Match.FriendOf(Battle.Player)), 2.6f, true);
        }
        if (now.Duty is { Place: { } goal }) GoalPanel.Mark(this, box.Position + new Vector2(goal.X, goal.Z) * scale, 9, Clock);
        if (Battle.Match.HasWild) PaintWild(now, box.Position, scale);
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
        // The last buildings of a side that cannot make units any more: a ring closes around each, three times.
        foreach ((Vector3 last, double since) in Battle.LastShown)
        {
            float gone = (float)(Battle.Alerts.Clock - since), part = gone / Battle.LastShownFor * 3 % 1;
            if (gone < Battle.LastShownFor) Round(new Vector2(last.X, last.Z), Mathf.Lerp(90, 14, part), Danger with { A = Mathf.Min(1, part * 3) }, 0.12f, 2.5f);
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
        // Fresh news: a ring around the place, the one of the first alarm before all others. Only that one closes in, blinks and has its colour.
        Alert? told = null;
        bool lit = false;
        foreach (Alert alert in Battle.Alerts.Newest)
        {
            if (Battle.Alerts.Clock - alert.Last > 7) continue;
            bool first = Alarms.KindOf(alert) is { } kind ? Hud.Alarms.Lights(kind) : Hud.Alarms.Calls.Count == 0;
            if (told == null || first && !lit || first == lit && told.Good && !alert.Good) (told, lit) = (alert, first);
        }
        if (told != null && told != Battle.Alerts.BaseHit)
        {
            float age = (float)(Battle.Alerts.Clock - told.Born), old = (float)(Battle.Alerts.Clock - told.Last);
            Vector2 at = box.Position + new Vector2(told.Place.X, told.Place.Z) * scale;
            bool shown = !lit || age <= 1 || old % 0.7f <= 0.45f || told == Battle.Alerts.Shown;
            float radius = lit ? Mathf.Lerp(46, 17, Mathf.Clamp(age / 0.8f, 0, 1)) : 17;
            if (shown) DrawArc(at, radius, 0, Mathf.Tau, 36, new Color(0, 0, 0, 0.5f), 3.5f, true);
            if (shown) DrawArc(at, radius, 0, Mathf.Tau, 36, lit ? told.Colour : Quiet, 1.8f, true);
        }
        // The own base is hit: its place beats in red over all other marks, until nobody shoots any more.
        if (Battle.Alerts.BaseHit is { } hit)
        {
            Vector2 at = box.Position + new Vector2(hit.OwnPlace.X, hit.OwnPlace.Z) * scale;
            float beat = 0.5f + 0.5f * Mathf.Sin((float)Clock * 7);
            DrawCircle(at, 15 + 8 * beat, new Color(Danger, 0.45f), true, -1, true);
            DrawCircle(at, 11, Danger.Lightened(0.35f * beat), true, -1, true);
            DrawArc(at, 11, 0, Mathf.Tau, 32, Colors.White, 2, true);
        }
        // How many there are is no secret: the computer knows it too. Where they are is.
        DrawRect(box, Line, false, 2);
    }
}

/// <summary>The frame on the minimap: see <see cref="Minimap.PaintView"/>.</summary>
public sealed partial class ViewFrame(Hud hud, Minimap map) : HudPart(hud)
{
    protected override void Paint(Snapshot now) => map.PaintView(this);
}
