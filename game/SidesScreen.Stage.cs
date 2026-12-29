using Godot;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

// The coast between the two sides: as large as its start places allow, cut by the two slanted edges, with who plays and how well above it and its name at its foot.
public abstract partial class SidesScreen
{
    /// <summary>How wide a side is where it meets the foot. All that is written on it stands within that.</summary>
    private protected float Room => Math.Clamp(Size.X * (_tight ? 0.285f : 0.26f), 420, 580);
    private protected float Slant => (Size.Y - SlabFoot.Low) * 0.1f;
    private protected float FootTop => Size.Y - SlabFoot.Low;

    private readonly ImageTexture _mapPicture = new();
    private MapMarks? _marks; // not on the short page
    private Control _map = null!;
    private ColorRect _stage = null!;
    private protected Edges _edges = null!;
    private protected HBoxContainer _fields = null!;
    private CoastName _name = null!;
    private Notice _told = null!, _door = null!;
    private float _sea = -1;
    private double _tideClock;
    private Control? _scene; // in place of the map: that of a mission

    // ---- What the two pages say about it ----

    /// <summary>Who has a start place.</summary>
    /// <param name="Friend">On the own side, or the player himself.</param>
    /// <param name="Fixed">Nobody can take it from him.</param>
    private protected readonly record struct Holder(string Name, int? Colour, bool Mine, bool Friend, bool Fixed = false);

    private protected abstract Holder? HolderOf(int start);
    private protected abstract void TakePlace(int start);
    /// <summary>Whether start places can be chosen in this match.</summary>
    private protected bool CanPlace => !Frame.Isle && !_short && _scene == null && MapFile.PlacesOf(MapNow) > 2;
    /// <summary>Several on a side: then the edge of a disc says who is a friend.</summary>
    private protected abstract bool Many { get; }
    /// <summary>The colour of the player, for the island.</summary>
    private protected abstract int? OwnColour { get; }
    /// <summary>That of the enemy when there is only one, and it is known.</summary>
    private protected abstract int? EnemyColour { get; }
    /// <summary>What stands at the foot of the coast, and whether a press on it opens all of them.</summary>
    private protected virtual (string Name, bool Opens) Title => (Shown(MapNow), !Frame.Isle); // the island has a coast of its own
    private protected virtual void OpenAll() => OpenCoasts();

    /// <summary>The board on which allies draw their plan on the coast.</summary>
    private protected abstract ChalkBoard Board();
    /// <summary>The size of the coast in metres.</summary>
    private protected Vector2 Metres => _mapPicture.GetSize() * (MatchChoice.PlanOf(MapNow).Practice ? PlainLand.CardStep : 1) * Map.CellSize / 1000;

    private void AddStage(Control page)
    {
        _drawing.Clear();
        _scene = null;
        page.AddChild(_stage = new ColorRect { MouseFilter = MouseFilterEnum.Ignore, Material = new ShaderMaterial { Shader = _cut } });
        page.AddChild(_map = new Control { MouseFilter = MouseFilterEnum.Ignore });
        AddSign(_map, false);
        page.AddChild(_edges = new Edges { MouseFilter = MouseFilterEnum.Ignore });
        _edges.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        if (!_short) _map.AddChild(Board()); // below the start places
        if (!_short) _map.AddChild(_marks = new MapMarks(_mapPicture, this) { Seen = at => OnStage(at + _map.Position) });
        page.AddChild(_fields = new HBoxContainer { MouseFilter = MouseFilterEnum.Ignore });
        _fields.AddThemeConstantOverride("separation", 12); // no text
        page.AddChild(_name = new CoastName { Name = "Coast" }); // no text
        _name.Pressed += () => { Main.Click(); OpenAll(); };
        page.AddChild(_door = new Notice());
        page.AddChild(_told = new Notice());
    }

    private protected void MoveSea(double delta)
    {
        // A coast that is not drawn yet: its sign moves until the picture is there.
        if (!ReadyToShow()) return;
        // One tide takes 12 seconds here. When the sea stands still in the match it does so here too.
        _tideClock = (_tideClock + delta / 12 * Tide.Cycle) % Tide.Cycle;
        int moment = SeaNow switch { SeaSpeed.LowWater => 0, SeaSpeed.HighWater => Tide.FloodAt, _ => (int)_tideClock };
        float sea = Mathf.Snapped(Tide.Level(moment) / 1000f, 0.1f);
        if (Mathf.IsEqualApprox(sea, _sea)) return;
        bool other = _sea < 0;
        _sea = sea;
        Vector2 before = _mapPicture.GetSize();
        Handed.Over(_mapPicture, MapCard.Paint(MapFile.Plan(MapNow).Id, sea));
        if (other || _mapPicture.GetSize() != before) { Arrange(); _marks?.Arrange(); }
    }

    // ---- Where everything stands ----

    private const float Above = 84;                   // the fields above the coast
    private float Below => _tight ? 88 : 104;         // its name

    private protected void Arrange()
    {
        if (_stage == null || !IsInstanceValid(_stage) || Size.X <= 0) return;
        ArrangeSides();
        float wide = Size.X - 2 * Room;
        (_stage.Size, _stage.Position) = (new Vector2(wide, FootTop), new Vector2(Room, 0));
        bool ready = CoastWork.IsReady(MapNow) && _mapPicture.GetSize().X > 0;
        Rect2 map = Fit(ready);
        (_map.Size, _map.Position) = (map.Size, map.Position + _stage.Position);
        var cut = (ShaderMaterial)_stage.Material;
        cut.SetShaderParameter("map", _mapPicture); // no text
        cut.SetShaderParameter("size", _stage.Size); // no text
        cut.SetShaderParameter("place", new Vector4(map.Position.X, map.Position.Y, map.Size.X, map.Size.Y)); // no text
        cut.SetShaderParameter("slant", Slant); // no text
        cut.SetShaderParameter("there", ready ? 1f : 0f); // no text
        (_edges.Room, _edges.Slant, _edges.Foot) = (Room, Slant, FootTop);
        _edges.QueueRedraw();
        _fields.Size = Vector2.Zero;
        _fields.Position = new Vector2((Size.X - _fields.GetCombinedMinimumSize().X) / 2, 16);
        _name.Fit(Math.Min(wide - 2 * Slant * 0.12f - 24, Size.X - 2 * (SlabFoot.Wide + 72)), // the foot rises beside it
             _tight ? 60 : Kit.Vast, Below - 6);
        _name.Position = new Vector2(Size.X / 2 - _name.Middle, FootTop - _name.Size.Y - 4);
        if (_scene != null) (_scene.Size, _scene.Position) = (_stage.Size, _stage.Position);
        _marks?.Arrange();
        PlaceNotices();
    }

    /// <summary>The map of a mission, cut by the two edges like the coast. Nothing: the coast is there again.</summary>
    private protected void ShowScene(MissionPlan? plan)
    {
        if ($"{_scene?.Name}" == (plan?.Id ?? "")) return; // no text
        _scene?.QueueFree();
        _scene = null;
        if (plan != null)
        {
            _scene = new Scene(this) { Name = plan.Id };
            _map.AddSibling(_scene);
            var map = new MissionMap(plan) { Hidden = y => Slant * (1 - y / FootTop) };
            _scene.AddChild(map);
            map.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
            var shade = new Shade { MouseFilter = MouseFilterEnum.Ignore };
            _scene.AddChild(shade);
            shade.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        }
        _map.Visible = plan == null;
        Arrange();
    }

    private sealed partial class Scene(SidesScreen page) : Control
    {
        public override void _Ready() => (MouseFilter, ClipChildren) = (MouseFilterEnum.Ignore, ClipChildrenMode.Only);
        public override void _Draw() => DrawColoredPolygon([new(page.Slant, 0), new(Size.X - page.Slant, 0), Size, new(0, Size.Y)], Colors.White);
    }

    /// <summary>Where the fields and the name stand it is darker.</summary>
    private sealed partial class Shade : Control
    {
        public override void _Draw()
        {
            Color deep = new(Kit.Ground, 0.86f), clear = new(Kit.Ground, 0);
            DrawPolygon([new(0, 20), new(Size.X, 20), new(Size.X, 110), new(0, 110)], [deep, deep, clear, clear]);
            DrawRect(new Rect2(0, 0, Size.X, 20), deep);
            DrawPolygon([new(0, Size.Y - 135), new(Size.X, Size.Y - 135), new(Size.X, Size.Y - 60), new(0, Size.Y - 60)], [clear, clear, deep, deep]);
            DrawRect(new Rect2(0, Size.Y - 60, Size.X, 60), deep);
        }
    }

    /// <summary>For the self-test: the picture of the coast is there, in its own shape, and every corner of it lies between the edges.</summary>
    internal bool WholeCoast
    {
        get
        {
            Rect2 map = _map.GetRect();
            Vector2 picture = _mapPicture.GetSize();
            bool Between(float x, float y) => Math.Min(x, Size.X - x) >= Room + Slant * (1 - y / FootTop) && y >= 16 + Kit.High && y <= FootTop;
            return picture.X > 0 && Math.Abs(map.Size.X / map.Size.Y - picture.X / picture.Y) < 0.01f && Between(map.Position.X, map.Position.Y) && Between(map.End.X, map.Position.Y) && Between(map.Position.X, map.End.Y) && Between(map.End.X, map.End.Y);
        }
    }

    /// <summary>The map on the stage: all of the coast is seen between the two edges, below the fields and above the name.</summary>
    private Rect2 Fit(bool ready)
    {
        Vector2 room = _stage.Size, picture = ready ? _mapPicture.GetSize() : Vector2.One;
        float shape = picture.X / picture.Y, above = 16 + Kit.High + 6, foot = room.Y - Below + 8, lean = 2 * Slant / room.Y;
        // As low as it can stand: there is the most room between the edges.
        float high = Math.Min(foot - above, (room.X - 16 - lean * (room.Y - foot)) / (shape + lean));
        return new Rect2((room.X - high * shape) / 2, foot - high, high * shape, high);
    }

    private bool OnStage(Vector2 at) => at.Y > Above && at.Y < FootTop - Below && Math.Min(at.X, Size.X - at.X) > Room + Slant * (1 - at.Y / FootTop) + 10;

    /// <summary>Where a place of the map file lies on its picture, from 0 to 1.</summary>
    private static Vector2 ShareOf(Texture2D picture, MapPlan plan, int[] place) => new Vector2(place[0], place[1]) / (Map.CellSize * (plan.Practice ? PlainLand.CardStep : 1)) / picture.GetSize();

    // ---- What has to be said ----

    /// <summary>What the player should know about his last press stands below the fields, and who starts too near to him at the line between the two.</summary>
    private void PlaceNotices()
    {
        float most = Size.X - 2 * (Room + Slant) - 24;
        _told.Say(_note, most);
        _told.Position = new Vector2((Size.X - _told.Size.X) / 2, 16 + Kit.High + 10);
        (int Start, string Name)[] door = AtTheDoor();
        _door.Say(door.Length == 0 || _marks is not { Visible: true } ? ""
            : door.Length == 1 ? T($"{door[0].Name} starts very near to you")
            : T($"{door.Select(d => d.Name).Aggregate((some, one) => T($"{some} and {one}"))} start very near to you"), most);
        if (!_door.Visible || OwnStart is not { } own) return;
        StartPlace[] starts = MatchChoice.PlanOf(MapNow).Starts;
        Vector2 Of(int start) => _map.Position + _marks!.On(starts[start].Land);
        Vector2 here = Of(own), there = Of(door[0].Start), middle = (here + there) / 2, box = _door.Size;
        // Beside the line, where it lies on no start place.
        Rect2[] discs = [.. Enumerable.Range(0, starts.Length).Select(n => new Rect2(Of(n) - Vector2.One * MapMarks.Reach, Vector2.One * MapMarks.Reach * 2))];
        _door.Position = new[] { new Vector2(0, box.Y), new Vector2(0, -box.Y), new Vector2(box.X * 0.6f, 0), new Vector2(-box.X * 0.6f, 0), new Vector2(0, box.Y * 2), new Vector2(0, -box.Y * 2), new Vector2(0, box.Y * 3) }
            .Select(off => (middle + off - box / 2).Clamp(new Vector2(Room + Slant + 8, Above), new Vector2(Size.X - Room - Slant - 8 - box.X, FootTop - Below - box.Y)))
            .MinBy(at => discs.Sum(d => d.Intersection(new Rect2(at, box).Grow(4)).Area) + new Rect2(at, box).Grow(4).Intersection(_told.Visible ? _told.GetRect() : default).Area);
    }

    private int? OwnStart => CanPlace && Enumerable.Range(0, MapFile.PlacesOf(MapNow)).Where(n => HolderOf(n) is { Mine: true }).ToArray() is [var own] ? own : null;

    /// <summary>The enemies who start very near to the player.</summary>
    private (int Start, string Name)[] AtTheDoor()
    {
        if (Frame.Survival || OwnStart is not { } own) return [];
        MapPlan plan = MatchChoice.PlanOf(MapNow);
        return [.. Enumerable.Range(0, plan.Starts.Length).Where(n => n != own && HolderOf(n) is { Friend: false } && MatchChoice.AreNear(plan, own, n)).Select(n => (n, HolderOf(n)!.Value.Name))];
    }

    /// <summary>Words on a dark plate over the coast.</summary>
    private sealed partial class Notice : PanelContainer
    {
        private readonly Label _words = new() { MouseFilter = MouseFilterEnum.Ignore, HorizontalAlignment = HorizontalAlignment.Center };

        public Notice()
        {
            (MouseFilter, Visible) = (MouseFilterEnum.Ignore, false);
            AddThemeStyleboxOverride("panel", new StyleBoxFlat { BgColor = new Color(Kit.Ground, 0.92f), BorderColor = Kit.Enemy, BorderWidthLeft = 4, ContentMarginLeft = 16, ContentMarginRight = 14, ContentMarginTop = 5, ContentMarginBottom = 6 }); // no text
            _words.AddThemeFontOverride("font", Look.Strong); // no text
            _words.AddThemeColorOverride("font_color", Kit.Warning); // no text
            AddChild(_words);
        }

        public void Say(string words, float most)
        {
            (Visible, _words.Text) = (words != "", words);
            if (!Visible) return;
            _words.AddThemeFontSizeOverride("font_size", Menu.Letters(words, Kit.Text, most - 30, Look.Strong, true)); // no text
            Size = Vector2.Zero;
            Size = GetCombinedMinimumSize();
        }
    }

    // ---- The name of the coast ----

    private void ShowName() => _name.Say(Title.Name.Caps(), Title.Opens);

    /// <summary>The name of the coast is the key to all of them.</summary>
    private sealed partial class CoastName : Button
    {
        private readonly Label _words = new() { MouseFilter = MouseFilterEnum.Ignore, VerticalAlignment = VerticalAlignment.Center };
        private int _letters = Kit.Vast;
        /// <summary>Of the words alone: they stand in the middle, and the arrow beside them.</summary>
        public float Middle => _words.Position.X + _words.Size.X / 2;
        private float Arrow => Disabled ? 0 : _letters * 0.75f;

        public CoastName()
        {
            (FocusMode, MouseDefaultCursorShape) = (FocusModeEnum.None, CursorShape.PointingHand);
            foreach (string state in (ReadOnlySpan<string>)["normal", "hover", "pressed", "disabled"]) AddThemeStyleboxOverride(state, new StyleBoxEmpty()); // no text
            _words.AddThemeFontOverride("font", Look.Title); // no text
            AddChild(_words);
            MouseEntered += Main.Point;
        }

        public void Say(string name, bool opens) => (_words.Text, Disabled) = (name, !opens);

        public void Fit(float room, int most, float high)
        {
            _letters = most;
            while (_letters > Kit.Title && (Look.Wide(_words.Text, _letters, Look.Title) + _letters * 1.5f + 32 > room || Look.Title.GetHeight(_letters) > high)) _letters--;
            _words.AddThemeFontSizeOverride("font_size", _letters); // no text
            float wide = Look.Wide(_words.Text, _letters, Look.Title) + 2;
            Size = new Vector2(wide + Arrow + 32, Look.Title.GetHeight(_letters));
            (_words.Size, _words.Position) = (new Vector2(wide, Size.Y), new Vector2(Game.Language.Rtl ? Size.X - 16 - wide : 16, 0));
            QueueRedraw();
        }

        public override void _Draw()
        {
            Look.Turn(this);
            if (IsHovered() && !Disabled) Look.Part(this, new Rect2(Vector2.Zero, Size), new Color(Kit.Lit, 0.7f), Kit.Chosen, 2);
            float side = _letters * 0.2f;
            Vector2 at = new(Size.X - 16 - side, Size.Y / 2 + 3);
            if (!Disabled) DrawPolyline([at + new Vector2(-side, -side / 2), at + new Vector2(0, side / 2), at + new Vector2(side, -side / 2)], Kit.Chosen, _letters * 0.075f, true);
            Look.Straight(this);
        }
    }

    // ---- How it is painted ----

    /// <summary>The two slanted edges: green where the own side is, red where the enemies are.</summary>
    private protected sealed partial class Edges : Control
    {
        public float Room, Slant, Foot;
        public bool Alone; // nobody is on the other side yet

        public override void _Draw()
        {
            Look.Turn(this);
            Edge(Room + Slant, Room, Kit.Ally);
            if (!Alone) Edge(Size.X - Room - Slant, Size.X - Room, Kit.Enemy);
            Look.Straight(this);
        }

        private void Edge(float top, float foot, Color colour)
        {
            Vector2 over = new((top - foot) * 0.02f, -Foot * 0.02f);
            DrawLine(new Vector2(top, 0) + over, new Vector2(foot, Foot), Kit.Ground, 11, true);
            DrawLine(new Vector2(top, 0) + over, new Vector2(foot, Foot), colour, 4, true);
        }
    }

    // Beyond its edges the map is mirrored, dark and out of focus: the picture goes on, but nobody takes it for a part of the map. Where the fields and the name stand it is darker.
    private static readonly Shader _cut = new() { Code = """
        shader_type canvas_item;
        #include "res://flat_light.gdshaderinc"
        uniform sampler2D map : filter_linear;
        uniform vec2 size;
        uniform vec4 place;
        uniform float slant;
        uniform float there;
        void fragment() {
            vec2 at = (UV * size - place.xy) / place.zw, out_ = max(-at, at - 1.0);
            float edge = min(UV.x, 1.0 - UV.x) * size.x - slant * (1.0 - UV.y), off = max(out_.x, out_.y);
            vec3 c = textureLod(map, at, 0.0).rgb;
            if (off > 0.0) {
                float far = 0.003 + 0.12 * off;
                c = vec3(0.0);
                for (int x = -2; x <= 2; x++) for (int y = -2; y <= 2; y++) c += textureLod(map, 1.0 - abs(1.0 - abs(at + vec2(float(x), float(y)) * far)), 0.0).rgb;
                c *= 0.3 / 25.0;
            }
            // A fine line where it ends, so that everybody sees that this is all of it.
            vec2 inside = min(at, 1.0 - at) * place.zw;
            c = mix(c, vec3(0.37, 0.49, 0.55), 0.7 * (1.0 - smoothstep(0.8, 1.8, abs(min(inside.x, inside.y)))));
            c = mix(vec3(0.043, 0.165, 0.251), c, there);
            float from_top = UV.y * size.y, from_foot = size.y - from_top;
            float shade = max(0.75 * (1.0 - smoothstep(20.0, 110.0, from_top)), 0.86 * (1.0 - smoothstep(60.0, 135.0, from_foot)));
            COLOR = as_shown(vec4(mix(c, vec3(0.02, 0.05, 0.08), shade), clamp(edge, 0.0, 1.0)));
        }
        """ }; // no text
}
