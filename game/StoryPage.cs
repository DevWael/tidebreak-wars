using Godot;
using TidebreakWars.Film;
using TidebreakWars.Rules;
using TidebreakWars.Saves;

namespace TidebreakWars.Game;

/// <summary>
/// The whole match at one look: the living map, the line of the strength below it, and beside it the two or three things that were different in this
/// match. Every moment can be held, and one press shows it as a replay. See docs/story.md.
/// </summary>
/// <param name="field">A battle or its picture lies behind it.</param>
public sealed partial class StoryPage(StoryWork telling, Saga saga, bool field) : Control
{
    public event Action? Closed, Film;
    /// <summary>The player wants to be there: the tick, and the place in m.</summary>
    public event Action<int, Vector2>? Watch;
    /// <summary>He wants to play on from there, with another end.</summary>
    public event Action<int, Vector2>? PlayFrom;
    /// <summary>Says from where one can play on, or null when nobody can.</summary>
    public Comeback? Comeback { get; set; }
    private Button? _play;
    private Advance? _advance;
    internal Button? PlayKey => _play;
    /// <summary>Where it begins, in seconds of the story, and whether it stands still there: so does a moment to which one comes back.</summary>
    public double From { get; init; }
    public bool Stands { get; init; }

    /// <summary>The field of the match when its battle is gone.</summary>
    public Texture2D? Still { get; init; }

    private StoryMap _map = null!;
    private StoryStrip _strip = null!;
    private Label _time = null!;
    private Button _go = null!;
    private bool _runs;
    private double _seconds;
    private double _over;   // for how long the end has been seen
    private bool _rests;    // it has been seen to its end and rests where it turned
    private readonly List<Button> _cards = [];

    internal double Seconds => _seconds;
    internal bool Runs => _runs;
    internal StoryStrip Strip => _strip;
    internal StoryMap Map => _map;

    public override void _Ready()
    {
        SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        MatchSetup setup = telling.Tape.Setup;
        int own = setup.Players[telling.Head.Me].Side;
        if (!field && Still != null)
        {
            var picture = new TextureRect { Texture = Still, ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize, StretchMode = TextureRect.StretchModeEnum.KeepAspectCovered, MouseFilter = MouseFilterEnum.Ignore };
            picture.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
            AddChild(picture);
        }
        Control root = Menu.Ground(field || Still != null ? "" : "above", field || Still != null, field || Still != null ? 0.76f : 0.66f); // no text
        AddChild(root);
        var edges = new MarginContainer { MouseFilter = MouseFilterEnum.Ignore };
        edges.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        foreach (string side in (ReadOnlySpan<string>)["left", "right"]) edges.AddThemeConstantOverride("margin_" + side, 40); // no text
        foreach (string side in (ReadOnlySpan<string>)["top", "bottom"]) edges.AddThemeConstantOverride("margin_" + side, 18); // no text
        root.AddChild(edges);
        VBoxContainer all = Menu.Column(edges, 12);
        HBoxContainer both = Menu.Row(all, 26);
        both.SizeFlagsVertical = SizeFlags.ExpandFill;

        // The map is as large as there is room, in its own proportions.
        Landscape land = Landscape.Of(setup.Map);
        float high = GetViewportRect().Size.Y - 36 - StripHigh - 12, wide = Math.Min(high * land.MapWide / land.MapHigh, GetViewportRect().Size.X * 0.60f);
        _map = new StoryMap(saga, setup.Map) { CustomMinimumSize = new Vector2(wide, 0), SizeFlagsVertical = SizeFlags.ExpandFill, MouseFilter = MouseFilterEnum.Stop, MouseDefaultCursorShape = CursorShape.PointingHand };
        _map.GuiInput += input => { if (input is InputEventMouseButton { ButtonIndex: MouseButton.Left, Pressed: true }) Toggle(); };
        both.AddChild(_map);
        VBoxContainer beside = Menu.Column(both, 12, true);
        RecordScreen.Cut(Menu.Heading(beside, MapName.Full(setup.Map), 40));
        HBoxContainer clock = Menu.Row(beside, 12);
        _go = Menu.Key(clock, "", Toggle, 56, 52, icon: "pause");
        _go.Name = "Go"; // no text
        _time = Menu.Words(clock, "", 34, Menu.Ink, Look.Title);
        Menu.Gap(clock);
        foreach (int side in Enumerable.Range(0, Sides.Count).OrderBy(s => s == own ? 0 : 1).ThenBy(s => s))
            foreach (Nation nation in Sides.NationsOf(side)) clock.AddChild(new Coat(nation, side) { CustomMinimumSize = Sides.Count > 4 ? new Vector2(38, 32) : new Vector2(58, 46) });
        foreach (Lesson lesson in saga.Lessons) AddLesson(beside, lesson);
        if (saga.Lessons.Length == 0) Menu.Gap(beside);
        HBoxContainer keys = Menu.Row(beside, 14);
        Menu.Key(keys, T("Back"), () => Closed?.Invoke(), 150, 56, size: 22, icon: "back");
        if (Film != null) Menu.Key(keys, T("Film"), () => Film(), 150, 56, size: 22, icon: "film").Name = "Film"; // no text
        Button watch = Menu.Key(keys, T("Watch"), Go, Comeback == null ? 0 : 170, 56, Comeback == null ? Menu.Kind.Main : Menu.Kind.Plain, 22, "play");
        if (Comeback == null) watch.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        else
        {
            _play = Menu.Key(keys, T("Play from here"), Play, 0, 56, Menu.Kind.Main, 24, "attack");
            _play.SizeFlagsHorizontal = SizeFlags.ExpandFill;
            _play.AddChild(_advance = new Advance());
        }
        _strip = new StoryStrip(saga, own) { CustomMinimumSize = new Vector2(0, StripHigh), SizeFlagsHorizontal = SizeFlags.ExpandFill };
        _strip.Held += tick => { Stand(); _seconds = saga.Clock.SecondsAt(tick); Place(); };
        all.AddChild(_strip);
        (_seconds, _runs) = (From, !Stands);
        Place();
    }

    private const float StripHigh = 168;
    private const double Ends = 1.6; // seconds that the end stays, before the page goes back to the moment that decided
    /// <summary>The picture on a card, wide enough that no unit loses its head.</summary>
    private float CardWide => saga.Lessons.Length > 2 ? 280 : 440;

    public override void _Process(double delta)
    {
        OfferPlay();
        if (!_runs) return;
        _seconds = Math.Min(StoryClock.Lasts, _seconds + delta);
        if (_seconds >= StoryClock.Lasts && (_over += delta) > Ends)
        {
            Stand();
            if (_map.Turned > 0) (_seconds, _rests) = (_map.Turned, true);
        }
        Place();
        _strip.Follow(saga.Clock.TickAt(_seconds));
    }

    private void Place()
    {
        _map.Seconds = _seconds;
        double tick = saga.Clock.TickAt(_seconds);
        if (!_runs) _strip.Follow(tick);
        _time.Text = Shown(Look.Minutes((int)tick));
        _go.Icon = Icons.Get(_runs ? "pause" : _rests || _seconds >= StoryClock.Lasts ? "again" : "play", 48);
    }

    /// <summary>For pictures and tests: it stands at this second.</summary>
    internal void Hold(double seconds) { Stand(); _seconds = seconds; Place(); }

    private void Stand() => (_runs, _rests, _over) = (false, false, 0);

    internal void Toggle()
    {
        if (!_runs && (_rests || _seconds >= StoryClock.Lasts)) _seconds = 0;
        bool runs = !_runs;
        Stand();
        _runs = runs;
        Place();
    }

    /// <summary>The key works where it is proven that the match can go on. While that is still being found out, a line on it says how far it is.</summary>
    private void OfferPlay()
    {
        if (_play == null || _advance == null || Comeback == null) return;
        (int tick, _) = Here();
        bool can = tick <= Comeback.Proven;
        _play.Disabled = !can;
        _advance.Part = can || Comeback.Done ? -1 : Math.Clamp(Comeback.Proven / (float)Math.Max(1, tick), 0.02f, 1);
    }

    /// <summary>A line that grows at the foot of a key.</summary>
    private sealed partial class Advance : Control
    {
        private float _part = -1;
        public float Part { get => _part; set { if (_part == value) return; _part = value; QueueRedraw(); } }
        public override void _Ready() { MouseFilter = MouseFilterEnum.Ignore; SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect); }
        public override void _Draw()
        {
            if (_part < 0) return;
            Look.Turn(this);
            DrawRect(new Rect2(8, Size.Y - 10, Size.X - 16, 5), new Color(0, 0, 0, 0.6f));
            DrawRect(new Rect2(8, Size.Y - 10, (Size.X - 16) * _part, 5), Menu.Gold);
        }
    }

    private void Play() { (int tick, Vector2 at) = Here(); if (tick <= Comeback!.Proven) PlayFrom?.Invoke(tick, at); }

    private void Go()
    {
        (int tick, Vector2 at) = Here();
        Watch?.Invoke(tick, at);
    }

    private (int Tick, Vector2 Place) Here()
    {
        int tick = Math.Min((int)saga.Clock.TickAt(_seconds), Math.Max(0, saga.Ticks - 5 * Tide.TicksPerSecond)); // after the end there is nothing to see
        return (tick, saga.Focus(tick) is { } at ? new Vector2(at.X, at.Y) / 1000 : new Vector2(-1, -1));
    }

    public override void _Input(InputEvent input)
    {
        if (input is not InputEventKey { Pressed: true } key) return;
        double step = 0.4 * (Language.Rtl ? -1 : 1);
        switch (key.PhysicalKeycode)
        {
            case Key.Escape: Closed?.Invoke(); break;
            case Key.Space: if (!key.Echo) Toggle(); break;
            case Key.Enter or Key.KpEnter: if (!key.Echo) { if (_play == null) Go(); else if (!_play.Disabled) Play(); } break; // the golden key
            case Key.W: if (!key.Echo) Go(); break;
            case Key.Left: Move(-step); break;
            case Key.Right: Move(step); break;
            case Key.Home: Move(-StoryClock.Lasts); break;
            case Key.End: Move(StoryClock.Lasts); break;
            default: return;
        }
        GetViewport()?.SetInputAsHandled();

        void Move(double by) { Stand(); _seconds = Math.Clamp(_seconds + by, 0, StoryClock.Lasts); Place(); }
    }

    // ---- What was different ----

    private void AddLesson(VBoxContainer into, Lesson lesson)
    {
        Button card = Menu.Key(into, "", () => { Stand(); _seconds = saga.Clock.SecondsAt(lesson.From); _runs = true; Place(); }, 0, 138);
        card.SizeFlagsVertical = SizeFlags.ExpandFill;
        _cards.Add(card);
        card.Name = $"Lesson{lesson.Kind}"; // no text
        card.MouseEntered += () => _strip.Lit = (lesson.From, lesson.Until);
        card.MouseExited += () => _strip.Lit = null;
        var inside = new MarginContainer { MouseFilter = MouseFilterEnum.Ignore };
        inside.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        foreach (string side in (ReadOnlySpan<string>)["left", "right", "top", "bottom"]) inside.AddThemeConstantOverride("margin_" + side, 6); // no text
        card.AddChild(inside);
        bool alone = saga.Lessons.Length == 1; // then there is room for a large picture with the words below it
        BoxContainer row = alone ? Menu.Column(inside, 8) : Menu.Row(inside, 20);
        UnitType? type = lesson.Type < 0 ? null : Catalogue.Standard[lesson.Type];
        if (type != null)
        {
            TextureRect picture = Menu.Unit(row, Look.Portrait(type, true) ?? Look.Portrait(type), CardWide, 0);
            (picture.SizeFlagsHorizontal, picture.SizeFlagsVertical) = (alone ? SizeFlags.ExpandFill : SizeFlags.Fill, SizeFlags.ExpandFill);
            if (lesson.Kind == LessonKind.Nothing) picture.Modulate = new Color(0.62f, 0.56f, 0.56f);
            if (lesson.Rank > 0) picture.AddChild(new Stars(lesson.Rank));
        }
        else row.AddChild(new Heap(telling, saga, lesson) { CustomMinimumSize = new Vector2(CardWide, 0), SizeFlagsHorizontal = alone ? SizeFlags.ExpandFill : SizeFlags.Fill, SizeFlagsVertical = SizeFlags.ExpandFill });
        var room = new MarginContainer { MouseFilter = MouseFilterEnum.Ignore, SizeFlagsHorizontal = SizeFlags.ExpandFill };
        foreach (string side in (ReadOnlySpan<string>)["left", "right", "bottom"]) room.AddThemeConstantOverride("margin_" + side, alone ? 16 : 0); // no text
        row.AddChild(room);
        VBoxContainer words = Menu.Column(room, 2, true);
        words.SizeFlagsVertical = alone ? SizeFlags.ShrinkEnd : SizeFlags.ShrinkCenter;
        if (lesson.Kind == LessonKind.Most) Menu.Tag(words, T("Unit of the match"), Menu.Quiet, 20);
        RecordScreen.Cut(Menu.Heading(words, type?.Name ?? T("Unused money"), 26, lesson.Kind == LessonKind.Nothing ? new Color("ffb3a3") : Menu.Gold));
        HBoxContainer deed = Menu.Row(words, 10);
        switch (lesson.Kind)
        {
            case LessonKind.Most: Number(lesson.Count, T("Destroyed", "units"), Menu.Ink); break;
            case LessonKind.Nothing: Number(lesson.Count, T("Lost", "units"), new Color("ffb3a3")); Number(lesson.Other, T("Destroyed", "units"), Menu.Ink); break;
            default: Menu.Words(deed, $"{lesson.Count:N0}", 52, Menu.Ink, Look.Title); break;
        }

        // The word stands under its number: a sign alone was read the wrong way round.
        void Number(int count, string name, Color colour)
        {
            VBoxContainer one = Menu.Column(deed, 0);
            one.CustomMinimumSize = new Vector2(130, 0);
            Menu.Words(one, $"{count}", 52, colour, Look.Title);
            Menu.Tag(one, name, Menu.Quiet, 20);
        }
    }

    private sealed partial class Stars(int rank) : Control
    {
        public override void _Ready() { MouseFilter = MouseFilterEnum.Ignore; SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect); }
        public override void _Draw() { for (int n = 0; n < rank; n++) Look.Icon(this, "best", new Vector2(Size.X - 18 - 24 * n, 18), 22, Menu.Gold); }
    }

    /// <summary>The flag of a player over a line in the colour of his side.</summary>
    private sealed partial class Coat(Nation nation, int side) : Control
    {
        public override void _Ready() => (MouseFilter, TextureFilter, SizeFlagsVertical) = (MouseFilterEnum.Ignore, TextureFilterEnum.LinearWithMipmaps, SizeFlags.ShrinkCenter);
        public override void _Draw()
        {
            SetupScreen.DrawFlag(this, nation.Flag, new Rect2(0, 0, Size.X, Size.Y - 9));
            DrawRect(new Rect2(0, Size.Y - 6, Size.X, 6), Sides.Colour(side));
        }
    }

    /// <summary>The money that lay there, as a hill over the time.</summary>
    private sealed partial class Heap(StoryWork telling, Saga saga, Lesson lesson) : Control
    {
        public override void _Ready() => MouseFilter = MouseFilterEnum.Ignore;
        public override void _Draw()
        {
            Look.Turn(this);
            DrawRect(new Rect2(Vector2.Zero, Size), new Color(0.02f, 0.05f, 0.075f, 0.8f));
            int[][] money = saga.Chart.Money;
            if (money.Length < 2) return;
            int own = telling.Tape.Setup.Players[telling.Head.Me].Side;
            int[] mine = [.. Enumerable.Range(0, telling.Tape.Setup.Players.Length).Where(p => telling.Tape.Setup.Players[p].Side == own)];
            float most = Math.Max(1, money.Max(m => mine.Sum(p => Math.Max(0, m[p]))));
            int points = (int)(Size.X / 3);
            for (int p = 0; p < points; p++)
            {
                float High(int n) => (Size.Y - 10) * mine.Sum(i => Math.Max(0, money[Math.Min(money.Length - 1, n * money.Length / points)][i])) / most;
                float x = Size.X * p / points, next = Size.X * (p + 1) / points, tick = saga.Ticks * p / (float)points;
                Color colour = tick >= lesson.From && tick <= lesson.Until ? Menu.Gold : new Color(Menu.Gold, 0.30f);
                DrawPrimitive([new(x, Size.Y), new(x, Size.Y - High(p)), new(next, Size.Y - High(p + 1)), new(next, Size.Y)], [colour, colour, colour, colour], []);
            }
        }
    }
}
