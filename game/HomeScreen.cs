using Godot;
using TidebreakWars.Commanders;
using TidebreakWars.Conquest;
using TidebreakWars.Record;
using TidebreakWars.Rules;
using TidebreakWars.Saves;

namespace TidebreakWars.Game;

/// <summary>The first screen: at the left the ways into a match as words on a dark ground, at the foot the small keys and the golden one, above at the right what is not play. The picture behind it stays free.</summary>
public sealed partial class HomeScreen : Control
{
    public event Action? First, Changed, Kept, Missions, Conquest, Play, Rivals, Together, Again, Help, Options, Credits, Quit, Calendar, Armoury;
    /// <summary>The file of the newest save.</summary>
    public event Action<string>? Continue;
    /// <summary>The map of the match that CONTINUE goes on with, or nothing.</summary>
    public string? GoesOnAt { get; private set; }
    private SlabFoot _foot = null!;

    public override void _Ready()
    {
        MatchChoice.Load();
        SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        (Theme, TextureFilter) = (Menu.Theme, TextureFilterEnum.LinearWithMipmaps);
        AddChild(HomeFilm.IsThere ? new HomeFilm() : new Backdrop("home", 0)); // no text
        bool tight = Menu.Tight, isNew = Newcomer.IsNew && !_more;
        Resized += () => { if (tight != Menu.Tight) Callable.From(() => { if (IsInstanceValid(this) && !IsQueuedForDeletion()) Changed?.Invoke(); }).CallDeferred(); }; // everything has to move closer together, or may stand further apart again
        var shade = new HomeShade();
        AddChild(shade);
        _foot = SlabFoot.On(this);

        var edges = new MarginContainer { MouseFilter = MouseFilterEnum.Ignore };
        edges.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        foreach ((string side, int wide) in (ReadOnlySpan<(string, int)>)[("left", 48), ("right", 32), ("top", tight ? 20 : 40), ("bottom", (int)SlabFoot.Low + (tight ? 8 : 24))]) edges.AddThemeConstantOverride("margin_" + side, wide);
        AddChild(edges);
        VBoxContainer all = Menu.Column(edges, tight ? 8 : 16);

        // ---- The name of the game, and what is not play ----
        HBoxContainer top = Menu.Row(all, 0);
        HBoxContainer name = Menu.Row(top, 24);
        name.SizeFlagsVertical = SizeFlags.ShrinkBegin;
        name.AddChild(new Emblem { CustomMinimumSize = tight ? new Vector2(116, 116) : new Vector2(152, 152) });
        VBoxContainer words = Menu.Column(name, tight ? -20 : -28);
        words.SizeFlagsVertical = SizeFlags.ShrinkCenter;
        Label tidebreak = Menu.Heading(words, T("Tidebreak"), tight ? 104 : 136), wars = Menu.Heading(words, T("W A R S"), Kit.Great, Menu.Gold);
        wars.AddThemeConstantOverride("line_spacing", 0);
        foreach (Label one in (Label[])[tidebreak, wars])
        {
            (one.SizeFlagsHorizontal, one.HorizontalAlignment) = (SizeFlags.ShrinkBegin, HorizontalAlignment.Left);
            one.AddChild(new HomeGlow(one, one.Text, 56));
        }
        Menu.Gap(top);
        VBoxContainer corner = Menu.Column(top, 4);
        corner.SizeFlagsVertical = SizeFlags.ShrinkBegin;
        HBoxContainer keys = Menu.Row(corner, 4);
        keys.Alignment = BoxContainer.AlignmentMode.End;
        if (!isNew) Slab.Bare(Menu.Key(keys, T("HOW TO PLAY"), () => Help?.Invoke(), 0, Kit.Low, size: Kit.Text, icon: "book"), 12);
        Slab.Bare(LanguageWindow.Key(keys, this, () => Changed?.Invoke()), 12);
        Slab.Bare(Menu.Key(keys, T("QUIT"), () => Quit?.Invoke(), 0, Kit.Low, size: Kit.Text, icon: "door"), 12);
        HBoxContainer quiet = Menu.Row(corner, 4);
        quiet.Alignment = BoxContainer.AlignmentMode.End;
        if (!isNew) Menu.Link(quiet, T("CREDITS"), () => Credits?.Invoke());
        Label version = Menu.Words(quiet, T($"Version {Main.Version}"), Kit.Small, Kit.Quiet);
        quiet.AddChild(new Control { CustomMinimumSize = new Vector2(8, 0), MouseFilter = MouseFilterEnum.Ignore });
        foreach (Button one in keys.GetChildren().OfType<Button>()) one.AddChild(new HomeGlow(one, one.Text, 24));
        foreach (Button one in quiet.GetChildren().OfType<Button>()) one.AddChild(new HomeGlow(one, one.Text, 16));
        version.AddChild(new HomeGlow(version, version.Text, 16));
        shade.Under(corner, 0.4f, 140);

        // ---- Who has never played: a match that begins at once, and one with a base ----
        if (isNew)
        {
            Newcomer.Meet();
            _foot.Small(T("SETTINGS"), "gear", () => Options?.Invoke());
            _foot.Small(T("MORE"), "plus", () => { _more = true; Changed?.Invoke(); });
            Quick("");
            _foot.Begin(T("PLAY"), () => First?.Invoke());
            return;
        }

        // ---- The foot ----
        _foot.Small(T("SETTINGS"), "gear", () => Options?.Invoke());
        _foot.Small(T("ARMOURY"), "tank", () => Armoury?.Invoke());
        _foot.Small(T("Your matches"), "film", () => Kept?.Invoke());
        int players = MatchChoice.Many ? MatchChoice.Seats.Count(s => s.Level != null) + 1 : 2;
        Quick(Menu.Facts(MatchChoice.Map, MatchChoice.Many ? P(players, $"{players} players", $"{players} players") : MatchChoice.NameOf(MatchChoice.Level)));

        // ---- The ways into a match ----
        VBoxContainer left = Menu.Column(all, tight ? 0 : 4);
        (left.CustomMinimumSize, left.SizeFlagsHorizontal, left.SizeFlagsVertical) = (Vector2.Zero, SizeFlags.ShrinkBegin, SizeFlags.ExpandFill);
        left.Alignment = BoxContainer.AlignmentMode.Center;
        // Whoever has begun a match most likely wants to go on with it.
        SaveEntry? newest = Game.Saves.Shelf.List().FirstOrDefault(s => s.Trouble == SaveTrouble.None && !s.Ended);
        if (newest is { Head: { } head })
        {
            GoesOnAt = head.Map;
            string country = head.Mission != "" ? T(head.Mission) : RecordScreen.NameOf(0, head.Players[head.Me].Country ?? "");
            _foot.Begin(T("CONTINUE"), () => Continue?.Invoke(newest.File), Menu.Facts(country, Shown(head.Map), Game.Saves.TimeOf(head)));
            Way(T("PLAY"), "", () => Play?.Invoke());
        }
        else _foot.Begin(T("PLAY"), () => Play?.Invoke());

        Records.Book.Retry();
        MissionPlan next = Campaign.Next;
        Way(T("MISSIONS"), Campaign.Won(next) == null ? Menu.Facts(Campaign.NameOf(next.Campaign), T(next.Title)) : "", () => Missions?.Invoke());
        War? war = Conquests.Current;
        Way(T("CONQUEST"), war is { Over: false } ? Menu.Facts(T($"Round {war.Round}"), T($"{war.Holds(War.Player)} of {Coast.Regions.Length} regions")) : P(Coast.Regions.Length, $"{Coast.Regions.Length} regions", $"{Coast.Regions.Length} regions"), () => Conquest?.Invoke());
        // Who waits for a revenge looks out beside the word.
        Rivalry? angry = RivalsScreen.MostAngry(Rivalry.All(Records.Book.Matches));
        Way(T("Rivals"), angry != null ? RivalsScreen.RevengeOf(angry) : MatchChoice.NameOf(MatchChoice.RivalLevel), () => Rivals?.Invoke(), angry == null ? null : (on, at) =>
        {
            var face = new Rect2(at + new Vector2(0, -23), new Vector2(38, 44));
            on.DrawRect(face, Kit.Ground);
            CommanderFace.Draw(on, Nation.Find(angry.Country)!, face, look: new(FaceMood.Beaten, 0));
            on.DrawRect(face.Grow(1.5f), RivalCard.Fire, false, 3);
        });
        Daily today = Daily.Of(Daily.Today);
        DayResult? result = Days.Of(Records.Book.Matches).GetValueOrDefault(Daily.NumberOf(today.Date));
        // Played today: a tick with the time, or that it is still to be won.
        Way(T("Daily challenge"), Menu.Facts([T(today.Setup.Map), .. today.Twists.Select(DailyFace.NameOf)]), () => Calendar?.Invoke(), result == null ? null : (on, at) =>
        {
            Look.Icon(on, result.Won ? "check" : "lost", at + new Vector2(14, 0), 28, result.Won ? Kit.Ally : DailyScreen.Lost);
            if (result is { Won: true, Seconds: { } seconds }) Look.Plain(on, at + new Vector2(36, 8), Records.Time(seconds), Kit.Text, Kit.Ally, font: Look.Strong);
        });
        Way(T("PLAY TOGETHER"), "", () => Together?.Invoke());
        HomeWay[] ways = [.. left.GetChildren().OfType<HomeWay>()];
        float reach = ways.Max(w => w.Reach), bar = Math.Max(reach, ways.Max(w => w.Second)) + HomeWay.Fade;
        foreach (HomeWay way in ways) way.Widen(bar);
        shade.Under(left, 0.7f, 190, reach);

        void Way(string called, string about, Action press, Action<CanvasItem, Vector2>? mark = null) => left.AddChild(new HomeWay(called, about, press, mark, tight));
    }

    /// <summary>The match of last time again: a key of its own, with a flag and a frame, away from the small ones and from the golden one.</summary>
    private void Quick(string about)
    {
        Menu.Gap(_foot.Keys);
        bool large = Size.X >= 1700;
        float wide = large ? 380 : 312, from = about == "" ? 16 : 92;
        Button key = Menu.Key(_foot.Keys, T("QUICK MATCH"), () => Again?.Invoke(), wide, SlabFoot.Low - 24, size: Kit.Title);
        _foot.Keys.AddChild(new Control { CustomMinimumSize = new Vector2(large ? 32 : 0, 0), MouseFilter = MouseFilterEnum.Ignore });
        if (about == "") return;
        Nation own = Nation.Find(MatchChoice.Country)!;
        key.Alignment = HorizontalAlignment.Left;
        key.AddThemeFontSizeOverride("font_size", Menu.Letters(key.Text, Kit.Title, wide - from - 12, Look.Title, true));
        foreach (string state in (ReadOnlySpan<string>)["normal", "hover", "pressed", "hover_pressed"]) // no text
        {
            StyleBox plate = key.GetThemeStylebox(state);
            (plate.ContentMarginBottom, plate.ContentMarginLeft, plate.ContentMarginRight) = (30, Game.Language.Rtl ? 12 : from, Game.Language.Rtl ? from : 12);
        }
        var flag = new TextureRect { Texture = own.Flag, ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize, StretchMode = TextureRect.StretchModeEnum.KeepAspectCovered, MouseFilter = MouseFilterEnum.Ignore };
        key.AddChild(flag);
        flag.SetAnchorsAndOffsetsPreset(LayoutPreset.CenterLeft);
        (flag.OffsetLeft, flag.OffsetRight, flag.OffsetTop, flag.OffsetBottom) = (18, 78, -20, 20);
        Slab.Under(key, about, from, 12, 10);
    }

    private static bool _more;
    internal static void Forget() => _more = false; // for the self-test. He sees the page of somebody new until the program ends, wherever he comes back from
}

/// <summary>One way into a match: a word. Pointed at it has the blue bar and ground, and only then its second line.</summary>
/// <param name="mark">Painted behind the word also at rest: what happened there, or who waits.</param>
public sealed partial class HomeWay(string called, string about, Action press, Action<CanvasItem, Vector2>? mark, bool tight) : Button
{
    private const int Side = 24, Marked = 96;
    /// <summary>So far beyond the longest word the blue bar ends.</summary>
    internal const float Fade = 150;
    private Label? _about;
    private int _size;

    /// <summary>So far go its words and what stands behind them.</summary>
    internal float Reach => Side + Look.Wide(Text, _size, Look.Title) + (mark == null ? 0 : 24 + Marked);
    internal float Second => about == "" ? 0 : Math.Min(520, Side + Look.Wide(Shown(about), Kit.Text, Look.Strong) + 8);

    public override void _Ready()
    {
        (Text, Alignment, FocusMode, MouseDefaultCursorShape) = (Shown(called).Caps(), HorizontalAlignment.Left, FocusModeEnum.None, CursorShape.PointingHand);
        CustomMinimumSize = new Vector2(0, tight ? 80 : 84);
        _size = Menu.Letters(Text, Kit.Great, 520 - 2 * Side - (mark == null ? 0 : 24 + Marked), Look.Title, true);
        bool rtl = Game.Language.Rtl;
        _ground = new Gradient { Colors = [new Color(Kit.Lit, 0.95f), new Color(Kit.Lit, 0)] };
        var lit = new GradientTexture2D { FillFrom = new Vector2(rtl ? 1 : 0, 0), FillTo = new Vector2(rtl ? 0 : 1, 0), Gradient = _ground, Width = 256, Height = 4 };
        foreach (string state in (ReadOnlySpan<string>)["normal", "hover", "pressed", "hover_pressed"]) // no text
        {
            StyleBox ground = state == "normal" ? new StyleBoxEmpty() : new StyleBoxTexture { Texture = lit }; // no text
            (ground.ContentMarginLeft, ground.ContentMarginRight, ground.ContentMarginTop, ground.ContentMarginBottom) = (Side, Side, 0, state == "normal" || about == "" ? 0 : rtl ? 34 : 26); // no text. Arabic letters reach further down
            AddThemeStyleboxOverride(state, ground);
            AddThemeColorOverride(state == "normal" ? "font_color" : $"font_{state}_color", state == "normal" ? Kit.Rest : Colors.White); // no text
        }
        AddThemeFontOverride("font", Look.Title); // no text
        AddThemeFontSizeOverride("font_size", _size); // no text
        if (about != "") (_about = Slab.Under(this, about, Side, Side, rtl ? 5 : 7, Kit.Rest, Look.Strong, Kit.Text)).Visible = false;
        MouseEntered += () => { Main.Point(); Light(true); };
        MouseExited += () => Light(false);
        Pressed += Main.Click;
        Pressed += press;
    }

    private bool _lit;
    private Gradient _ground = null!;

    /// <summary>All of them are equally wide.</summary>
    internal void Widen(float wide)
    {
        CustomMinimumSize = new Vector2(wide, CustomMinimumSize.Y);
        _ground.Offsets = [(wide - Fade) / wide, 1];
        if (_about != null) _about.OffsetRight = -Fade * 0.8f;
    }

    private void Light(bool on)
    {
        _lit = on;
        if (_about != null) _about.Visible = on;
        QueueRedraw();
    }

    public override void _Draw()
    {
        Look.Turn(this);
        if (_lit) DrawRect(new Rect2(0, 0, 6, Size.Y), Kit.Chosen);
        mark?.Invoke(this, new Vector2(Side + Look.Wide(Text, _size, Look.Title) + 24, Size.Y / 2 - (_lit && _about != null ? Game.Language.Rtl ? 17 : 13 : 0)));
        Look.Straight(this);
    }
}

/// <summary>A soft dark ring around the letters that stand in the sky, so that the sky itself can stay as it is.</summary>
public sealed partial class HomeGlow(Control of, string text, int most) : Control
{
    public override void _Ready()
    {
        (MouseFilter, ShowBehindParent) = (MouseFilterEnum.Ignore, true);
        SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
    }

    public override void _Draw()
    {
        Font font = of.GetThemeFont("font"); // no text
        int size = of.GetThemeFontSize("font_size"); // no text
        // Beside a sign the words stand at the end of a key.
        float x = of is Button key ? Game.Language.Rtl ? key.GetThemeStylebox("normal").ContentMarginLeft : Size.X - key.GetThemeStylebox("normal").ContentMarginRight - font.GetStringSize(text, HorizontalAlignment.Left, -1, size).X : 0; // no text
        var at = new Vector2(x, (Size.Y - font.GetHeight(size)) / 2 + font.GetAscent(size));
        for (int wide = most; wide > 0; wide -= most / 8) DrawStringOutline(font, at, text, HorizontalAlignment.Left, -1, size, wide, new Color(HomeShade.Dark, 0.2f));
    }
}

/// <summary>
/// The dark ground behind the words of the first screen, whatever picture or film runs behind it. It follows the words, so it fits every language. It is
/// worked out only when they move, on a small picture that is stretched.
/// </summary>
public sealed partial class HomeShade : Control
{
    internal static readonly Color Dark = new(4 / 255f, 13 / 255f, 20 / 255f);
    private const int Across = 240, Down = 135;
    private readonly List<(Control Words, float Deep, float Fade, float Wide)> _under = [];
    private ImageTexture? _picture;

    public override void _Ready()
    {
        (MouseFilter, TextureFilter) = (MouseFilterEnum.Ignore, TextureFilterEnum.Linear);
        SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        Resized += Forget;
    }

    /// <param name="deep">How dark it is behind them, from 0 to 1: enough also on white.</param>
    /// <param name="fade">How far beyond the words it ends.</param>
    /// <param name="wide">Of a list: so far its words mostly reach. It is dark from the edge of the screen to there, and from its top to its foot.</param>
    public void Under(Control words, float deep, float fade, float wide = 0)
    {
        _under.Add((words, deep, fade, wide));
        words.ItemRectChanged += Forget;
    }

    private void Forget() { _picture = null; QueueRedraw(); }

    /// <summary>How dark it is at a place, from 0 to 1.</summary>
    private float At(Vector2 place)
    {
        float light = 1;
        foreach ((Control words, float deep, float fade, float wide) in _under)
        {
            Rect2 box = words.GetGlobalRect();
            if (wide > 0) box = Game.Language.Rtl ? new Rect2(box.End.X - wide, 0, wide, Size.Y) : new Rect2(box.Position.X, 0, wide, Size.Y);
            Vector2 from = box.Position, to = box.End;
            // On to the edges of the screen that are near.
            if (from.X < 60) from.X = 0;
            if (to.X > Size.X - 60) to.X = Size.X;
            if (from.Y < 60) from.Y = 0;
            if (wide > 0) (from.X, to.X) = Game.Language.Rtl ? (from.X, Size.X) : (0, to.X);
            light *= 1 - deep * (1 - Mathf.SmoothStep(0, 1, place.DistanceTo(place.Clamp(from, to)) / fade));
        }
        return 1 - light;
    }

    public override void _Draw()
    {
        if (_picture == null)
        {
            var points = new byte[Across * Down * 4];
            for (int n = 0; n < Across * Down; n++)
            {
                (points[n * 4], points[n * 4 + 1], points[n * 4 + 2]) = ((byte)Dark.R8, (byte)Dark.G8, (byte)Dark.B8);
                points[n * 4 + 3] = (byte)(255 * At(new Vector2((n % Across + 0.5f) / Across, (n / Across + 0.5f) / Down) * Size) + 0.5f);
            }
            using var image = Image.CreateFromData(Across, Down, false, Image.Format.Rgba8, points);
            _picture = Handed.Texture(image);
        }
        DrawTextureRect(_picture, new Rect2(Vector2.Zero, Size), false);
    }
}
