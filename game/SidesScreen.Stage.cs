using Godot;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

// The coast beside the panel, as land in relief with the tide on it (CoastRelief). Everything that lies on it is placed by the same view: the players, their places and what allies draw.
public abstract partial class SidesScreen
{
    /// <summary>How wide the panel is.</summary>
    private protected float Room => _tight ? Math.Clamp(Size.X * 0.34f, 480, 560) : Math.Clamp(Size.X * 0.3125f, 560, 620);
    private protected float FootTop => Size.Y - SlabFoot.Flat;
    /// <summary>The coast and everything on it: from the panel to the other edge of the screen.</summary>
    private Vector2 StageSize => new(Math.Max(1, Size.X - Room), Math.Max(1, FootTop));

    private MapMarks? _marks;
    private Control _stage = null!;
    private CoastRelief _relief = null!;
    private CoastSign _sign = null!;
    private CoastName _name = null!;
    private Notice _told = null!, _door = null!;
    private double _tideClock;
    private Control? _scene; // in place of the coast: the map of a mission

    // ---- What the two pages say about it ----

    /// <summary>Who stands on a place.</summary>
    /// <param name="Friend">On the own side, or the player himself.</param>
    /// <param name="Fixed">Nobody can take it from him.</param>
    private protected readonly record struct Holder(string Name, int? Colour, bool Mine, bool Friend, bool Fixed = false)
    {
        /// <summary>His row in the panel.</summary>
        public string Band { get; init; } = "";
        public Nation? Nation { get; init; }
        public BotLevel? Level { get; init; }
        /// <summary>On his plate, where that is another name than in a sentence.</summary>
        public string Called { get; init; } = "";
        /// <summary>In place of a level.</summary>
        public string Says { get; init; } = "";
        /// <summary>Chance has put him here for the next match, and nobody has chosen it.</summary>
        public bool Dealt { get; init; }
        public Texture2D? Picture { get; init; }
    }

    /// <summary>Who has chosen a place, or stands there by chance.</summary>
    private protected abstract Holder? HolderOf(int start);
    private protected abstract void TakePlace(int start);
    /// <summary>Whether start places can be chosen in this match.</summary>
    private protected bool CanPlace => !Frame.Isle && !_short && _scene == null && MapFile.PlacesOf(MapNow) > 2;
    /// <summary>The name of the coast, and whether a press on it opens all of them.</summary>
    private protected virtual (string Name, bool Opens) Title => (Shown(MapNow), !Frame.Isle); // the island has a coast of its own
    private protected virtual void OpenAll() => OpenCoasts();

    /// <summary>The board on which allies draw their plan on the coast.</summary>
    private protected abstract ChalkBoard Board();
    /// <summary>The size of the coast in metres.</summary>
    private protected Vector2 Metres => _relief.Points * (MatchChoice.PlanOf(MapNow).Practice ? PlainLand.CardStep : 1) * Map.CellSize / 1000;
    private protected (Func<Vector2, Vector2>, Func<Vector2, Vector2>) Lies => (place => Metres is { X: > 0 } all ? _relief.On(place / all) : Vector2.Zero, seen => _relief.Under(seen) * Metres);

    private void AddStage(Control page)
    {
        (_scene, _strip, _door, _told) = (null, null, null!, null!);
        page.AddChild(_stage = new Control { MouseFilter = MouseFilterEnum.Ignore, ClipContents = true, Name = "Stage" }); // no text
        var sea = new ColorRect { Color = new Color("0a2a42"), MouseFilter = MouseFilterEnum.Ignore };
        _stage.AddChild(sea);
        sea.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        _stage.AddChild(_relief = new CoastRelief { Name = "Relief" }); // no text
        _relief.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        _relief.Moved += () => _marks?.Show();
        _stage.AddChild(_sign = new CoastSign { Visible = false });
        if (!_short) _stage.AddChild(Board()); // below the start places
        _stage.AddChild(_marks = new MapMarks(this) { Name = "Marks" }); // no text
        _stage.AddChild(_name = new CoastName { Name = "Coast" }); // no text
        _name.Pressed += () => { Main.Click(); OpenAll(); };
        _stage.AddChild(_door = new Notice());
        _stage.AddChild(_told = new Notice());
    }

    private ReliefLand? LandNow => CoastWork.IsReady(MapNow) ? ReliefLand.Of(MapFile.Plan(MapNow).Id) : null;

    private protected void MoveSea(double delta)
    {
        bool drawn = CoastWork.Want(MapNow, CoastWork.Page.Match);
        ReliefLand? land = drawn ? LandNow : null;
        // While a coast is drawn its sign moves, and no other coast stands in its place.
        bool waits = _scene == null && land == null;
        if (_sign.Visible != waits) { (_sign.Visible, _relief.Visible) = (waits, !waits); _marks?.Show(); }
        if (land == null) return;
        // One tide takes 12 seconds here. When the sea stands still in the match it does so here too.
        _tideClock = (_tideClock + delta / 12 * Tide.Cycle) % Tide.Cycle;
        int moment = SeaNow switch { SeaSpeed.LowWater => 0, SeaSpeed.HighWater => Tide.FloodAt, _ => (int)_tideClock };
        MapPlan plan = MatchChoice.PlanOf(MapNow);
        _relief.Look_(land, Mathf.Snapped(Tide.Level(moment) / 1000f, CoastRelief.SeaStep), DayNow, [.. plan.Starts.Select(s => ShareOf(land, plan, s.Land))], CoastRoom);
    }

    /// <summary>The coast that is chosen, made while the player looks at the first screen: then it stands there when the page opens. Call it beside the drawing.</summary>
    internal static ReliefLand PaintAhead(string id) => ReliefLand.Make(id);
    internal static void LayAhead(ReliefLand made) => ReliefLand.Lay(made);

    // ---- Where everything stands ----

    /// <summary>Where the coast lies: below its name, with room for the plates of those who stand at its far edge, and above what is open at the foot.</summary>
    private Rect2 CoastRoom
    {
        get
        {
            float top = _tight ? 128 : 150, foot = StageSize.Y - (_strip is { } strip && IsInstanceValid(strip) ? strip.Size.Y : 0);
            return new Rect2(24, top, StageSize.X - 48, foot - top - 12);
        }
    }

    private protected void Arrange()
    {
        if (_stage == null || !IsInstanceValid(_stage) || Size.X <= 0) return;
        bool rtl = Game.Language.Rtl;
        ArrangeSides();
        (_stage.Size, _stage.Position) = (StageSize, new Vector2(rtl ? 0 : Room, 0));
        _name.Fit(StageSize.X - 48, _tight ? Kit.Page : Kit.Great, 70);
        _name.Position = new Vector2(rtl ? 12 : StageSize.X - _name.Size.X - 12, _tight ? 8 : 12);
        if (_scene != null) (_scene.Size, _scene.Position) = (new Vector2(StageSize.X - 80, StageSize.Y - _name.Size.Y - 60), new Vector2(40, _name.Size.Y + 30));
        _marks?.Arrange();
        PlaceNotices();
    }

    /// <summary>The map of a mission, in place of the coast. Nothing: the coast is there again.</summary>
    private protected void ShowScene(MissionPlan? plan)
    {
        if ($"{_scene?.Name}" == (plan?.Id ?? "")) return; // no text
        _scene?.QueueFree();
        _scene = null;
        if (plan != null)
        {
            _scene = new MissionMap(plan) { Name = plan.Id };
            _relief.AddSibling(_scene);
        }
        _relief.Visible = plan == null;
        Arrange();
    }

    /// <summary>For the self-test: the coast is there, its far corners and every start place are seen, and no start place lies behind the foot.</summary>
    internal bool WholeCoast
    {
        get
        {
            if (_relief.Shown != MapFile.Plan(MapNow).Id || !_relief.IsVisibleInTree() || LandNow is not { } land) return false;
            var room = new Rect2(Vector2.Zero, StageSize);
            MapPlan plan = MatchChoice.PlanOf(MapNow);
            return plan.Starts.Select(s => ShareOf(land, plan, s.Land)).Append(new(0.04f, 0.06f)).Append(new(0.96f, 0.06f)).All(s => room.HasPoint(_relief.On(s)));
        }
    }

    /// <summary>For the self-test: the part of the screen that belongs to the coast.</summary>
    internal Rect2 CoastFrame => new(_stage.GlobalPosition, _stage.Size);
    /// <summary>For the self-test: where a start place lies on the screen.</summary>
    internal Vector2 SeenStart(int start) => _stage.GlobalPosition + OnStage(MatchChoice.PlanOf(MapNow).Starts[start].Land);

    /// <summary>Where a place of the map file lies on its picture, from 0 to 1.</summary>
    private static Vector2 ShareOf(ReliefLand land, MapPlan plan, int[] place) => new Vector2(place[0], place[1]) / (Map.CellSize * (plan.Practice ? PlainLand.CardStep : 1)) / new Vector2(land.Wide, land.High);
    private Vector2 OnStage(int[] place) => _relief.Points.X > 0 ? _relief.On(new Vector2(place[0], place[1]) / (Map.CellSize * (MatchChoice.PlanOf(MapNow).Practice ? PlainLand.CardStep : 1)) / _relief.Points) : Vector2.Zero;

    // ---- What has to be said ----

    /// <summary>What the player should know about his last press, and who starts too near to him: both beside the name of the coast, over the far sea where nobody stands.</summary>
    private void PlaceNotices()
    {
        if (_told == null) return; // the page is being built
        float most = StageSize.X - _name.Size.X - 64, top = _tight ? 14 : 22;
        (int Start, string Name)[] door = AtTheDoor();
        _door.Say(door.Length == 0 || _marks is not { Visible: true } ? ""
            : door.Length == 1 ? T($"{door[0].Name} starts very near to you")
            : T($"{door.Select(d => d.Name).Aggregate((some, one) => T($"{some} and {one}"))} start very near to you"), most);
        _told.Say(_note, most);
        foreach (Notice one in (Notice[])[_door, _told])
        {
            if (!one.Visible) continue;
            one.Position = new Vector2(Game.Language.Rtl ? StageSize.X - one.Size.X - 20 : 20, top);
            top += one.Size.Y + 6;
        }
    }

    private int? OwnStart => CanPlace && Enumerable.Range(0, MapFile.PlacesOf(MapNow)).Where(n => HolderOf(n) is { Mine: true, Dealt: false }).ToArray() is [var own] ? own : null;

    /// <summary>The enemies who start very near to the player, when he and they have chosen it. Chance puts nobody at his door.</summary>
    private (int Start, string Name)[] AtTheDoor()
    {
        if (Frame.Survival || OwnStart is not { } own) return [];
        MapPlan plan = MatchChoice.PlanOf(MapNow);
        return [.. Enumerable.Range(0, plan.Starts.Length).Where(n => n != own && HolderOf(n) is { Friend: false, Dealt: false } && MatchChoice.AreNear(plan, own, n)).Select(n => (n, HolderOf(n)!.Value.Name))];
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
        private int _letters = Kit.Great;
        private float Arrow => Disabled ? 0 : _letters * 0.8f;

        public CoastName()
        {
            (FocusMode, MouseDefaultCursorShape) = (FocusModeEnum.None, CursorShape.PointingHand);
            foreach (string state in (ReadOnlySpan<string>)["normal", "hover", "pressed", "disabled"]) AddThemeStyleboxOverride(state, new StyleBoxEmpty()); // no text
            _words.AddThemeFontOverride("font", Look.Title); // no text
            _words.AddThemeColorOverride("font_shadow_color", new Color(0, 0.02f, 0.05f, 0.8f)); // no text
            foreach (string way in (ReadOnlySpan<string>)["shadow_offset_x", "shadow_offset_y"]) _words.AddThemeConstantOverride(way, 2); // no text
            AddChild(_words);
            MouseEntered += () => { if (!Disabled) Main.Point(); };
        }

        public void Say(string name, bool opens) => (_words.Text, Disabled) = (name, !opens);

        public void Fit(float room, int most, float high)
        {
            _letters = most;
            while (_letters > Kit.Text && (Look.Wide(_words.Text, _letters, Look.Title) + _letters * 1.5f + 32 > room || Look.Title.GetHeight(_letters) > high)) _letters--;
            _words.AddThemeFontSizeOverride("font_size", _letters); // no text
            float wide = Look.Wide(_words.Text, _letters, Look.Title) + 2;
            Size = new Vector2(wide + Arrow + 32, Look.Title.GetHeight(_letters) + 4);
            (_words.Size, _words.Position) = (new Vector2(wide, Size.Y), new Vector2(Game.Language.Rtl ? Size.X - 16 - wide : 16, 0));
            QueueRedraw();
        }

        public override void _Draw()
        {
            Look.Turn(this);
            if (IsHovered() && !Disabled) Look.Part(this, new Rect2(Vector2.Zero, Size), new Color(Kit.Rest, 0.16f));
            float side = _letters * 0.2f;
            Vector2 at = new(Size.X - 12 - side, Size.Y / 2 + 3);
            if (!Disabled) DrawPolyline([at + new Vector2(-side, -side / 2), at + new Vector2(0, side / 2), at + new Vector2(side, -side / 2)], Kit.Chosen, _letters * 0.075f, true);
            Look.Straight(this);
        }
    }
}
