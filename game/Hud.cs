using Godot;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

/// <summary>Everything drawn on top of the battle: the tide clock, points, minimap, health bars and warnings.</summary>
public partial class Hud : Control
{
    private static readonly Color Ink = new("eaf4f8"), Quiet = new("a9bfca"), Panel = new(0.03f, 0.07f, 0.10f, 0.84f), Line = new(0.55f, 0.75f, 0.85f, 0.3f);
    private static readonly Color Gold = new("f5b041"), Good = new("8ff0a8"), Bad = new("ff7a66");
    private static readonly Color[] PhaseColour = [new("e7c98f"), new("8fdcf5"), new("4fb4f0"), new("8fdcf5")];
    private static readonly Color[] TeamColour = [new("5aa9ee"), new("ef6b57")];
    private const int MapWidth = 336, MapHeight = 300;

    private readonly Battle _battle;
    private readonly Font _font = ThemeDB.FallbackFont;
    private readonly List<(string Text, Color Colour, double Until)> _messages = [];
    private readonly ImageTexture _map = new();
    private readonly byte[] _pixels = new byte[Map.Cells * 3];
    private readonly Color[] _groundColour = new Color[Map.Cells];
    private double _clock, _nextMap;
    private bool _onMap;

    public Hud(Battle battle)
    {
        _battle = battle;
        battle.Announced += (text, colour) => { _messages.Add((text, colour, _clock + 5)); if (_messages.Count > 3) _messages.RemoveAt(0); };
        for (int cell = 0; cell < Map.Cells; cell++) _groundColour[cell] = Terrain.ColourOf(battle.Match.World.Map.Ground[cell] / 1000f);
        MouseFilter = MouseFilterEnum.Ignore;
    }

    public override void _Ready()
    {
        SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        PaintMap();
    }

    public override void _Process(double delta)
    {
        _clock += delta;
        _messages.RemoveAll(m => m.Until < _clock);
        if (_clock > _nextMap) { _nextMap = _clock + 0.25; PaintMap(); }
        QueueRedraw();
    }

    public Rect2 MapBox => new(Size.X - MapWidth - 20, Size.Y - MapHeight - 20, MapWidth, MapHeight);

    // The overlay ignores the mouse, except on the minimap.
    public override void _Input(InputEvent input)
    {
        if (_battle.Paused || _battle.Now.Winner >= 0) return;
        Vector2? at = input switch { InputEventMouseButton b => b.Position, InputEventMouseMotion m => m.Position, _ => null };
        if (at is not { } point) return;
        if (input is InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.Left or MouseButton.Right } press)
            foreach ((int unit, Rect2 chip) in Chips().ToArray())
            {
                if (!chip.HasPoint(point)) continue;
                if (press.ButtonIndex == MouseButton.Right) _battle.Deselect(unit); else _battle.SelectOnly(unit);
                GetViewport().SetInputAsHandled();
                return;
            }
        bool inside = MapBox.HasPoint(point) && !_battle.HudHidden;
        switch (input)
        {
            case InputEventMouseButton { ButtonIndex: MouseButton.Left, Pressed: true } when inside: _onMap = true; break;
            case InputEventMouseButton { ButtonIndex: MouseButton.Left, Pressed: false } when _onMap: _onMap = false; break;
            case InputEventMouseButton { ButtonIndex: MouseButton.Right, Pressed: true } when inside:
                Vector2 place = OnMap(point);
                _battle.OrderToPlace(new Vector3(place.X, 0, place.Y), ((InputEventMouseButton)input).AltPressed);
                GetViewport().SetInputAsHandled();
                return;
            default: if (!_onMap || input is not InputEventMouseMotion) return; break;
        }
        _battle.LookAt(OnMap(point));
        GetViewport().SetInputAsHandled();
    }

    private Vector2 OnMap(Vector2 point)
    {
        Vector2 part = (point - MapBox.Position) / MapBox.Size;
        return new Vector2(Mathf.Clamp(part.X, 0, 1) * Map.Width * 2, Mathf.Clamp(part.Y, 0, 1) * Map.Height * 2);
    }

    private void PaintMap()
    {
        float level = Tide.Level(_battle.Now.Tick) / 1000f;
        int[] ground = _battle.Match.World.Map.Ground;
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
    }

    public override void _Draw()
    {
        Snapshot now = _battle.Now;
        if (_battle.HudHidden) return;
        DrawBars(now);
        DrawVents(now);
        DrawTide(now);
        DrawPoints(now);
        DrawMap(now);
        DrawSelection(now);
        DrawMessages();
        DrawPointer(now);
        if (_battle.ScrollFrom is { } anchor)
        {
            Vector2 mouse = GetViewport().GetMousePosition();
            DrawArc(anchor, 14, 0, Mathf.Tau, 28, Ink, 3);
            DrawLine(anchor, mouse, new Color(Ink, 0.7f), 3);
            DrawCircle(mouse, 5, Ink);
        }
        if (_battle.DragBox is { } box) { DrawRect(box, new Color(Good, 0.12f)); DrawRect(box, Good, false, 2); }
    }

    private void Text(Vector2 place, string text, int size, Color colour, HorizontalAlignment align = HorizontalAlignment.Left)
    {
        float width = _font.GetStringSize(text, HorizontalAlignment.Left, -1, size).X;
        if (align == HorizontalAlignment.Center) place.X -= width / 2;
        if (align == HorizontalAlignment.Right) place.X -= width;
        DrawStringOutline(_font, place, text, HorizontalAlignment.Left, -1, size, 6, new Color(0, 0, 0, 0.75f));
        DrawString(_font, place, text, HorizontalAlignment.Left, -1, size, colour);
    }

    private void Box(Rect2 box) { DrawRect(box, Panel); DrawRect(box, Line, false, 1.5f); }

    private static string Clock(int ticks) => $"{ticks / Tide.TicksPerSecond / 60}:{ticks / Tide.TicksPerSecond % 60:00}";

    private void DrawTide(Snapshot now)
    {
        TidePhase phase = Tide.Phase(now.Tick);
        int left = Tide.TicksToNextPhase(now.Tick) + Tide.TicksPerSecond - 1;
        var box = new Rect2(Size.X / 2 - 300, 14, 600, 92);
        Box(box);
        bool urgent = left < 11 * Tide.TicksPerSecond && phase is TidePhase.Ebb or TidePhase.Flood && left < 11 * Tide.TicksPerSecond;
        Text(box.Position + new Vector2(18, 40), phase.ToString().ToUpper(), 32, PhaseColour[(int)phase]);
        string next = phase switch { TidePhase.Ebb => "Sea returns in", TidePhase.Rising => "Flood in", TidePhase.Flood => "Sea leaves in", _ => "Ebb in" };
        Text(box.Position + new Vector2(582, 40), Clock(left), 32, urgent && _clock % 0.6 < 0.3 ? Bad : Ink, HorizontalAlignment.Right);
        Text(box.Position + new Vector2(494, 38), next, 20, Quiet, HorizontalAlignment.Right);
        float x = box.Position.X + 18, full = 564;
        int[] length = [90, 60, 90, 60];
        for (int p = 0; p < 4; p++)
        {
            float width = full * length[p] / 300f;
            bool on = p == (int)phase;
            var part = new Rect2(x, box.Position.Y + 54, width - 4, 24);
            DrawRect(part, on ? PhaseColour[p] : new Color(1, 1, 1, 0.12f));
            DrawString(_font, part.Position + new Vector2(0, 18), ((TidePhase)p).ToString(), HorizontalAlignment.Center, width - 4, 16, on ? new Color("06121a") : Quiet);
            x += width;
        }
        float marker = box.Position.X + 18 + full * (now.Tick % Tide.Cycle) / Tide.Cycle;
        DrawRect(new Rect2(marker - 2, box.Position.Y + 49, 4, 34), Gold);
    }

    private void DrawPoints(Snapshot now)
    {
        var box = new Rect2(20, 14, 400, 118);
        Box(box);
        string[] name = ["You", "Enemy"];
        for (int team = 0; team < 2; team++)
        {
            float y = box.Position.Y + 34 + team * 46;
            int held = now.Owner.Count(o => o == team);
            Text(new Vector2(36, y), name[team], 22, TeamColour[team]);
            Text(new Vector2(404, y), $"{now.Score[team]}", 24, Ink, HorizontalAlignment.Right);
            Text(new Vector2(118, y), $"{held} {(held == 1 ? "vent" : "vents")} · {now.Army[team]} units", 18, Quiet);
            DrawRect(new Rect2(36, y + 9, 368, 8), new Color(1, 1, 1, 0.12f));
            DrawRect(new Rect2(36, y + 9, 368 * Math.Min(1, now.Score[team] / (float)_battle.Match.PointsToWin), 8), TeamColour[team]);
        }
        Text(new Vector2(22, 158), $"First to {_battle.Match.PointsToWin} points wins. Each vent you hold earns 1 point a second.", 17, Quiet);
        Text(new Vector2(Size.X - 20, 36), "Esc: pause and keys", 17, Quiet, HorizontalAlignment.Right);
    }

    private void DrawVents(Snapshot now)
    {
        for (int v = 0; v < 3; v++)
        {
            Vector3 place = _battle.VentPlace(v) + Vector3.Up * 25;
            if (_battle.Camera.IsPositionBehind(place)) continue;
            Vector2 at = _battle.Camera.UnprojectPosition(place);
            Color colour = now.Owner[v] < 0 ? Ink : TeamColour[now.Owner[v]];
            Text(at, Match.VentName[v], 20, colour, HorizontalAlignment.Center);
            string state = now.Contested[v] ? "Contested" : now.Owner[v] == Battle.Player ? "Yours" : now.Owner[v] < 0 ? "Free" : "Enemy";
            Text(at + new Vector2(0, 20), state, 16, now.Contested[v] ? Gold : Quiet, HorizontalAlignment.Center);
            // The bar fills towards the side that is taking the vent.
            float capture = now.Capture[v];
            if (now.Owner[v] == 0 && capture <= -1 || now.Owner[v] == 1 && capture >= 1 || capture == 0) continue;
            DrawRect(new Rect2(at.X - 50, at.Y + 28, 100, 7), new Color(0, 0, 0, 0.6f));
            DrawRect(capture < 0 ? new Rect2(at.X + capture * 50, at.Y + 28, -capture * 50, 7) : new Rect2(at.X, at.Y + 28, capture * 50, 7), TeamColour[capture < 0 ? 0 : 1]);
        }
    }

    private void DrawBars(Snapshot now)
    {
        for (int i = 0; i < now.Count; i++)
        {
            if (!now.Alive[i]) continue;
            bool chosen = _battle.Selected.Contains(i);
            if (!chosen && now.Health[i] > 0.995f && i != _battle.HoverUnit && !now.Caught[i]) continue;
            Vector3 place = _battle.PlaceOf(i) + Vector3.Up * (UnitModels.Height[(int)now.Kind[i]] + 2.2f);
            if (_battle.Camera.IsPositionBehind(place)) continue;
            Vector2 at = _battle.Camera.UnprojectPosition(place);
            float width = now.Kind[i] == Mover.Ship ? 46 : 34, health = Mathf.Clamp(now.Health[i], 0, 1);
            DrawRect(new Rect2(at.X - width / 2 - 1, at.Y - 1, width + 2, 7), new Color(0, 0, 0, 0.7f));
            DrawRect(new Rect2(at.X - width / 2, at.Y, width * health, 5), now.Team[i] != Battle.Player ? TeamColour[1] : health > 0.6f ? Good : health > 0.3f ? Gold : Bad);
            for (int g = 0; g < 10 && chosen; g++) if (_battle.GroupMembers(g)?.Contains(i) == true) { Text(at + new Vector2(-width / 2 - 12, 7), $"{g}", 14, Ink); break; }
            if (now.Caught[i] && now.Team[i] == Battle.Player && _clock % 0.8 < 0.55)
                Text(at + new Vector2(0, -6), now.Kind[i] == Mover.Tank ? "Swamped" : "Beached", 15, Bad, HorizontalAlignment.Center);
        }
    }

    private void DrawMap(Snapshot now)
    {
        Rect2 box = MapBox;
        DrawRect(box.Grow(5), Panel);
        DrawTextureRect(_map, box, false);
        Vector2 scale = box.Size / new Vector2(Map.Width * 2, Map.Height * 2);
        for (int v = 0; v < 3; v++)
        {
            Vector3 vent = _battle.VentPlace(v);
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
            DrawRect(new Rect2(at - Vector2.One * size / 2, Vector2.One * size), _battle.Selected.Contains(i) ? Colors.White : TeamColour[now.Team[i]]);
        }
        // What the camera sees.
        var corners = new List<Vector2>();
        foreach (Vector2 corner in (ReadOnlySpan<Vector2>)[Vector2.Zero, new(Size.X, 0), Size, new(0, Size.Y)])
        {
            Vector3 from = _battle.Camera.ProjectRayOrigin(corner), way = _battle.Camera.ProjectRayNormal(corner);
            Vector3 hit = from + way * (from.Y / Math.Max(0.05f, -way.Y));
            corners.Add((box.Position + new Vector2(hit.X, hit.Z) * scale).Clamp(box.Position, box.End));
        }
        corners.Add(corners[0]);
        DrawPolyline([.. corners], new Color(1, 1, 1, 0.8f), 1.5f);
        DrawRect(box, Line, false, 2);
    }

    private const int ChipWide = 44, ChipHigh = 30;

    /// <summary>The selection window: a small tile for each unit. Left-click keeps only that unit, right-click drops it.</summary>
    private IEnumerable<(int Unit, Rect2 Box)> Chips()
    {
        int n = 0;
        foreach (int unit in _battle.Selected.OrderBy(i => _battle.Now.Kind[i]).ThenBy(i => i).Take(36))
            yield return (unit, new Rect2(36 + n % 18 * (ChipWide + 4), Size.Y - 112 + n++ / 18 * (ChipHigh + 4), ChipWide, ChipHigh));
    }

    private void DrawSelection(Snapshot now)
    {
        var box = new Rect2(20, Size.Y - 188, 884, 168);
        Box(box);
        Vector2 at = box.Position + new Vector2(16, 30);
        if (_battle.Selected.Count == 0)
        {
            Text(at, "Q: select the whole army, or drag a box around units", 21, Ink);
            Text(at + new Vector2(0, 32), "Right-click: move or attack     A then right-click: attack-move     D: reverse     G: force move     Ctrl-click: force attack", 15, Quiet);
            Text(at + new Vector2(0, 56), "S: stop     X: scatter     F: ability     Tab: next unit type     W: same type on screen, twice for all     Alt-click: waypoints", 15, Quiet);
            Text(at + new Vector2(0, 80), "Ctrl + number: make a group     H: base     Space: last event     B: back to safe ground     Hold V: tide preview     Esc: all keys", 15, Quiet);
            return;
        }
        string[] ability = ["Lock Down", "Surge Boost", "Flare"];
        int first = _battle.Selected.Where(i => now.Kind[i] == _battle.Subgroup).DefaultIfEmpty(-1).Min();
        string state = first < 0 ? "" : now.Locked[first] ? " (on)" : now.AbilityReady[first] > now.Tick ? $" in {(now.AbilityReady[first] - now.Tick) / Tide.TicksPerSecond + 1} s" : "";
        if (first >= 0 && now.Auto[first]) state += " (by itself)";
        string waiting = _battle.Pending switch { OrderKind.AttackMove => "Attack-move: click a place", OrderKind.Reverse => "Reverse: click a place", OrderKind.Move => "Force move: click a place", _ => "" };
        Text(at, waiting != "" ? waiting : $"{MoverData.Name[(int)_battle.Subgroup]} · F: {ability[(int)_battle.Subgroup]}{state} · {(first < 0 ? "" : now.Stances[first] switch { Stance.HoldGround => "Hold Ground", Stance.HoldFire => "Hold Fire", var s => s.ToString() })}", 21, waiting != "" ? Gold : Ink);
        Text(at + new Vector2(850, 0), $"{_battle.Selected.Count} selected", 18, Quiet, HorizontalAlignment.Right);
        foreach ((int unit, Rect2 chip) in Chips())
        {
            bool active = now.Kind[unit] == _battle.Subgroup;
            DrawRect(chip, active ? new Color("2f5f86") : new Color("1b2f3c"));
            DrawRect(new Rect2(chip.Position + new Vector2(3, ChipHigh - 7), new Vector2((ChipWide - 6) * now.Health[unit], 4)), now.Health[unit] > 0.6f ? Good : now.Health[unit] > 0.3f ? Gold : Bad);
            DrawString(_font, chip.Position + new Vector2(0, 17), now.Kind[unit] switch { Mover.Tank => "Tank", Mover.Hover => "Skiff", _ => "Ship" }, HorizontalAlignment.Center, ChipWide, 13, Ink);
            if (active) DrawRect(chip, Gold, false, 1.5f);
        }
    }

    private void DrawMessages()
    {
        for (int m = 0; m < _messages.Count; m++)
        {
            float fade = (float)Math.Clamp((_messages[m].Until - _clock) / 0.8, 0, 1);
            Text(new Vector2(Size.X / 2, 146 + m * 34), _messages[m].Text, 26, new Color(_messages[m].Colour, fade), HorizontalAlignment.Center);
        }
        if (_battle.Planning) Text(new Vector2(Size.X / 2, 292), "PLANNING MODE   Ctrl-Z: start all orders", 22, Gold, HorizontalAlignment.Center);
        if (_battle.ShowTide) Text(new Vector2(Size.X / 2, 260), "Blue stripes: dry now, under water at Flood.   Sand stripes: water now, dry at Ebb.", 20, Ink, HorizontalAlignment.Center);
    }

    /// <summary>Next to the mouse: what an order here would mean for the selected units and the tide.</summary>
    private void DrawPointer(Snapshot now)
    {
        if (_battle.Pointer is not { } place || _battle.Selected.Count == 0 || _battle.HoverUnit >= 0 || _battle.Paused) return;
        Vector2 mouse = GetViewport().GetMousePosition();
        if (MapBox.Grow(6).HasPoint(mouse)) return;
        World world = _battle.Match.World;
        int cell = Map.CellAt((int)(place.X * 1000), (int)(place.Z * 1000)), line = 0;
        foreach (Mover kind in (ReadOnlySpan<Mover>)[Mover.Tank, Mover.Ship])
        {
            int first = _battle.Selected.Where(i => now.Kind[i] == kind).DefaultIfEmpty(-1).First();
            if (first < 0) continue;
            string who = kind == Mover.Tank ? "Tanks" : "Ships";
            (string text, Color colour) = Advice(world, kind, who, cell, now, first);
            if (text != "") Text(mouse + new Vector2(22, 28 + line++ * 22), text, 17, colour);
        }
    }

    private static (string, Color) Advice(World world, Mover kind, string who, int cell, Snapshot now, int unit)
    {
        Map map = world.Map;
        if (!map.EverOpen(kind, cell)) return ($"{who} cannot go here", Quiet);
        if (map.NeverCloses(kind, cell)) return ("", Ink);
        if (map.IsClosed(kind, cell, now.Tick)) return ($"{(kind == Mover.Tank ? "Under water" : "Too shallow")}: {who.ToLower()} can enter in {Clock(map.UntilOpen(kind, cell, now.Tick))}", Gold);
        float way = new Vector2(now.Place[unit].X - Map.CentreX(cell) / 1000f, now.Place[unit].Z - Map.CentreY(cell) / 1000f).Length();
        int arrive = now.Tick + (int)(way * 1250 / MoverData.Speed[(int)kind]), left = map.UntilClosed(kind, cell, now.Tick);
        string end = kind == Mover.Tank ? "Floods" : "Dries out";
        return world.IsTrap(Battle.Player, kind, cell, arrive) || arrive - now.Tick > left
            ? ($"{end} in {Clock(left)}: {who.ToLower()} may not get back", Bad)
            : ($"{end} in {Clock(left)}", Quiet);
    }
}
