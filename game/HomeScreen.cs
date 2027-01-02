using Godot;
using TidebreakWars.Commanders;
using TidebreakWars.Conquest;
using TidebreakWars.Record;
using TidebreakWars.Rules;
using TidebreakWars.Saves;

namespace TidebreakWars.Game;

/// <summary>The first screen: at the left the ways into a match as words on a dark ground, at the foot the small keys, and the golden one only when there is a match to go on with, above at the right what is not play. The picture behind it stays free.</summary>
public sealed partial class HomeScreen : Control
{
    public event Action? First, Changed, Kept, Missions, Conquest, Play, Rivals, Together, Again, Help, Options, Credits, Quit, Calendar, Armoury, Survive;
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
        _foot = SlabFoot.On(this, flat: !isNew); // who is new has one large key, everybody else the list

        var edges = new MarginContainer { MouseFilter = MouseFilterEnum.Ignore };
        edges.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        foreach ((string side, int wide) in (ReadOnlySpan<(string, int)>)[(Game.Language.Rtl ? "right" : "left", HomeWay.Edge - HomeWay.Side), (Game.Language.Rtl ? "left" : "right", 12), ("top", tight ? 20 : 40), ("bottom", (int)(isNew ? SlabFoot.Low : SlabFoot.Flat) + (tight ? 8 : 24))]) edges.AddThemeConstantOverride("margin_" + side, wide);
        AddChild(edges);
        VBoxContainer all = Menu.Column(edges, tight ? 8 : 16);

        // ---- The name of the game, and what is not play ----
        // Sign, words and the foot begin on one line.
        HBoxContainer top = Menu.Row(all, 0);
        top.AddChild(new Control { CustomMinimumSize = new Vector2(HomeWay.Side - 4, 0), MouseFilter = MouseFilterEnum.Ignore }); // the ring does not fill its picture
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
            one.AddChild(new HomeGlow(one, one.Text, 14));
        }
        Menu.Gap(top);
        // At the right one line: small and quiet what hardly anybody needs, then the keys.
        VBoxContainer corner = Menu.Column(top, 0);
        corner.SizeFlagsVertical = SizeFlags.ShrinkBegin;
        HBoxContainer keys = Menu.Row(corner, 4);
        keys.Alignment = BoxContainer.AlignmentMode.End;
        Slab.Bare(NameWindow.Key(keys, this), 12);
        if (!isNew) Slab.Bare(Menu.Key(keys, T("HOW TO PLAY"), () => Help?.Invoke(), 0, Kit.Low, size: Kit.Text, icon: "book"), 12);
        Slab.Bare(LanguageWindow.Key(keys, this, () => Changed?.Invoke()), 12);
        Slab.Bare(Menu.Key(keys, T("QUIT"), () => Quit?.Invoke(), 0, Kit.Low, size: Kit.Text, icon: "door"), 12);
        HBoxContainer quiet = Menu.Row(corner, 4);
        quiet.Alignment = BoxContainer.AlignmentMode.End;
        Label version = Menu.Tag(quiet, T($"Version {Main.Version}"), Kit.Quiet);
        if (!isNew)
        {
            Button credits = Menu.Key(quiet, T("CREDITS"), () => Credits?.Invoke(), 0, Kit.Low, size: Kit.Small);
            Slab.Bare(credits, 12);
            credits.AddThemeColorOverride("font_color", Kit.Quiet);
        }
        foreach (Button one in (Button[])[.. keys.GetChildren().OfType<Button>(), .. quiet.GetChildren().OfType<Button>()]) one.AddChild(new HomeGlow(one, one.Text, 10));
        // With long words or large letters they stay below the keys.
        if (top.GetCombinedMinimumSize().X + quiet.GetCombinedMinimumSize().X + HomeWay.Edge < Size.X) { quiet.Reparent(keys); keys.MoveChild(quiet, 0); }
        version.AddChild(new HomeGlow(version, version.Text, 10));

        // ---- Who has never played: a match that begins at once, and one with a base ----
        if (isNew)
        {
            Newcomer.Meet();
            _foot.Small(T("SETTINGS"), "gear", () => Options?.Invoke());
            _foot.Small(T("PLAY TOGETHER"), "person", () => Together?.Invoke()); // two who came to play together found nothing about it here
            _foot.Small(T("MORE"), "plus", () => { _more = true; Changed?.Invoke(); });
            Quick();
            // What comes, before it is pressed: two strangers did not expect a mission, left it, and one of them then kept away from PLAY.
            MissionPlan begins = MissionPlan.Find(Newcomer.First)!;
            _foot.Begin(T("PLAY"), () => First?.Invoke(), Menu.Facts(T("Mission"), T(begins.Title), About(begins.Minutes)));
            return;
        }

        // ---- The foot ----
        _foot.Small(T("SETTINGS"), "gear", () => Options?.Invoke());
        _foot.Small(T("Your matches"), "film", () => Kept?.Invoke()); // where MORE was: a second press opens at once and leads back
        _foot.Small(T("ARMOURY"), "tank", () => Armoury?.Invoke());
        int players = MatchChoice.Many ? MatchChoice.Seats.Count(s => s.Level != null) + 1 : 2;
        string[] last = [Nation.Find(MatchChoice.Country)!.Name, MatchChoice.Map, MatchChoice.Many ? P(players, $"{players} players", $"{players} players") : T($"{MatchChoice.NameOf(MatchChoice.Level)}", "level")];
        Quick(last);

        // ---- The ways into a match ----
        VBoxContainer left = Menu.Column(all, tight ? 0 : 4);
        (left.CustomMinimumSize, left.SizeFlagsHorizontal, left.SizeFlagsVertical) = (Vector2.Zero, SizeFlags.ShrinkBegin, SizeFlags.ExpandFill);
        left.Alignment = BoxContainer.AlignmentMode.Center;
        // Whoever has begun a match most likely wants to go on with it.
        War? war = Conquests.Current;
        SaveEntry? newest = Game.Saves.Shelf.List().FirstOrDefault(s => s.Trouble == SaveTrouble.None && !s.Ended && s.Head!.Friends == null); // one with friends would go on without them. It is among the saved matches
        if (newest is { Head: { } head })
        {
            GoesOnAt = head.Map;
            string country = head.Mission != "" ? T(head.Mission) : RecordScreen.NameOf(0, head.Players[head.Me].Country ?? "");
            _foot.Begin(T("CONTINUE"), () => Continue?.Invoke(newest.File), Menu.Facts(head.War != 0 ? T("Conquest") : country, Shown(head.Map), Game.Saves.TimeOf(head)));
        }
        else if (war is { Over: false } or { News.Count: > 0 })
        {
            // Between two battles the war waits here, and not behind a word in the middle of the row.
            _foot.Begin(T("CONTINUE"), () => Conquest?.Invoke(), war.Over ? Menu.Facts(T("Conquest"), T("The coast is yours")) : Menu.Facts(T("Conquest"), war.IsLast ? T("The last battle") : T($"Round {war.Round}"), T($"{war.Holds(War.Player)} of {Coast.Regions.Length} regions")));
        }
        // The usual match comes first, and is lit until the mouse goes to another: what stands below it is what was chosen last.
        Way(T("Skirmish"), Menu.Facts(last), () => Play?.Invoke());

        Records.Book.Retry();
        MissionPlan next = Campaign.Next;
        // The sharp battles are the first page there: their name stands here too.
        string sharp = Menu.Facts(Campaign.NameOf("sharp"), Of(Campaign.Stars, 3 * MissionPlan.Sharp.Length));
        Way(T("MISSIONS"), Campaign.Won(next) == null ? Menu.Facts(Campaign.NameOf(next.Campaign), T(next.Title), sharp) : sharp, () => Missions?.Invoke());
        // Somebody who did not know its name found it only at the twentieth press, behind PLAY and the rules (docs/interface.md).
        Way(T("Survival"), P(Survival.Goal, $"{Survival.Goal} wave", $"{Survival.Goal} waves"), () => Survive?.Invoke());
        Way(T("CONQUEST"), war is { Over: false } ? Menu.Facts(war.IsLast ? T("The last battle") : T($"Round {war.Round}"), T($"{war.Holds(War.Player)} of {Coast.Regions.Length} regions")) : P(Coast.Regions.Length, $"{Coast.Regions.Length} regions", $"{Coast.Regions.Length} regions"), () => Conquest?.Invoke());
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
        Way(T("PLAY TOGETHER"), Wars.Newest is { } ours ? Menu.Facts(T("Conquest"), T($"Round {ours.War.Round}")) : "", () => Together?.Invoke());
        HomeWay[] ways = [.. left.GetChildren().OfType<HomeWay>()];
        float reach = ways.Max(w => w.Reach), bar = Math.Max(reach, ways.Max(w => w.Second)) + HomeWay.Fade;
        // Seven of them with large letters still end above the foot.
        ways[0].First(ways[1..]);
        float room = Size.Y - (tight ? 28 : 64) - SlabFoot.Flat - top.GetCombinedMinimumSize().Y - (tight ? 8 : 16);
        foreach (HomeWay way in ways) way.Widen(bar, (room - (tight ? 0 : 4) * (ways.Length - 1)) / ways.Length);
        shade.Reach = reach + 48;

        void Way(string called, string about, Action press, Action<CanvasItem, Vector2>? mark = null) => left.AddChild(new HomeWay(called, about, press, mark, tight));
    }

    /// <summary>The match of last time again. It begins at once: the sign says so, and below its name stands what begins. No frame: only the golden key is a box.</summary>
    /// <param name="facts">With what it begins, the most important one last: a small screen or large letters have no room for all of them.</param>
    private void Quick(params string[] facts)
    {
        if (facts.Length == 0) { Menu.Gap(_foot.Keys); _foot.Small(T("QUICK MATCH"), "play", () => Again?.Invoke()); return; }
        const float side = 16, sign = 32, from = side + sign + 12;
        Button key = Menu.Key(_foot.Main, T("QUICK MATCH"), () => Again?.Invoke(), 0, SlabFoot.Flat - 24, size: Kit.Title);
        Label second = Slab.Under(key, Menu.Facts(facts), from, side, 2);
        float most = Size.X >= 1700 ? 420 : 330, needs;
        for (int first = 0; ; second.Text = Menu.Facts(facts[++first..]))
        {
            needs = second.GetThemeFont("font").GetStringSize(second.Text, HorizontalAlignment.Left, -1, second.GetThemeFontSize("font_size")).X; // no text. Its own letters: Japanese and Korean ones are wider than ours
            if (first == facts.Length - 1 || needs + 4 <= most - from - side) break;
        }
        float wide = Math.Min(most, from + Math.Max(Look.Wide(key.Text, Kit.Title, Look.Title), needs + 4) + side);
        (key.CustomMinimumSize, key.Alignment) = (new Vector2(wide, key.CustomMinimumSize.Y), HorizontalAlignment.Left);
        key.AddThemeFontSizeOverride("font_size", Menu.Letters(key.Text, Kit.Title, wide - from - side, Look.Title, true));
        Slab.Bare(key);
        foreach (string state in (ReadOnlySpan<string>)["normal", "hover", "pressed", "hover_pressed"]) // no text
        {
            StyleBox plate = key.GetThemeStylebox(state);
            (plate.ContentMarginBottom, plate.ContentMarginLeft, plate.ContentMarginRight) = (26, Game.Language.Rtl ? side : from, Game.Language.Rtl ? from : side);
        }
        var play = new TextureRect { Texture = Icons.Get("play", 64), ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize, MouseFilter = MouseFilterEnum.Ignore }; // no text
        key.AddChild(play);
        play.SetAnchorsAndOffsetsPreset(LayoutPreset.CenterLeft);
        (play.OffsetLeft, play.OffsetRight, play.OffsetTop, play.OffsetBottom) = (side, side + sign, -sign / 2, sign / 2);
    }

    private static bool _more;
    internal static void Forget() => _more = false; // for the self-test. He sees the page of somebody new until the program ends, wherever he comes back from
}

/// <summary>One way into a match: a word. Pointed at it has the blue bar and ground, and only then its second line.</summary>
/// <param name="mark">Painted behind the word also at rest: what happened there, or who waits.</param>
public sealed partial class HomeWay(string called, string about, Action press, Action<CanvasItem, Vector2>? mark, bool tight) : Button
{
    /// <summary>All of the first screen begins this far from the edge, and the blue bar of a word goes a little before it.</summary>
    internal const int Edge = 48, Side = 24;
    private const int Marked = 96;
    /// <summary>So far beyond the longest word the blue bar ends.</summary>
    internal const float Fade = 150;
    private Label? _about;
    private int _size;

    /// <summary>So far go its words and what stands behind them.</summary>
    internal float Reach => Side + Look.Wide(Text, _size, Look.Title) + (mark == null ? 0 : 24 + Marked);
    /// <summary>Its word alone, without the face or the tick beside it.</summary>
    internal Rect2 Word => Game.Language.Rtl ? new(Size.X - Side - Look.Wide(Text, _size, Look.Title), 0, Look.Wide(Text, _size, Look.Title), Size.Y) : new(Side, 0, Look.Wide(Text, _size, Look.Title), Size.Y);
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
        MouseExited += () => Light(_rests);
        Pressed += Main.Click;
        Pressed += press;
    }

    private bool _lit, _rests;
    private HomeWay[] _others = [];

    /// <summary>It is lit as long as no other one is.</summary>
    internal void First(HomeWay[] others)
    {
        (_others, _rests) = (others, true);
        AddThemeStyleboxOverride("normal", GetThemeStylebox("hover")); // no text
        AddThemeColorOverride("font_color", Colors.White); // no text
        foreach (HomeWay one in others) { one.MouseEntered += Yield; one.MouseExited += Yield; one.FocusEntered += Yield; one.FocusExited += Yield; }
        Light(true);
        void Yield()
        {
            bool rests = !_others.Any(o => IsInstanceValid(o) && (o.IsHovered() || o.HasFocus()));
            if (rests == _rests) return;
            _rests = rests;
            StyleBox empty = new StyleBoxEmpty { ContentMarginLeft = Side, ContentMarginRight = Side };
            AddThemeStyleboxOverride("normal", rests ? GetThemeStylebox("hover") : empty); // no text
            Light(rests);
        }
    }

    private Gradient _ground = null!;

    /// <summary>All of them are equally wide.</summary>
    internal void Widen(float wide, float most)
    {
        CustomMinimumSize = new Vector2(wide, Math.Min(CustomMinimumSize.Y, MathF.Floor(most)));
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
        for (int wide = most; wide > 0; wide -= 2) DrawStringOutline(font, at, text, HorizontalAlignment.Left, -1, size, wide, new Color(HomeShade.Dark, 2.4f / most));
    }
}

/// <summary>
/// The dark ground behind the words of the first screen, whatever picture or film runs behind it: one long fade from the edge where the words stand, and a
/// light one from the top. It has no edge that anybody could see, and leaves the picture alone from its middle on.
/// </summary>
public sealed partial class HomeShade : Control
{
    internal static readonly Color Dark = new(4 / 255f, 13 / 255f, 20 / 255f);
    private const float Deep = 0.86f, Top = 0.49f, TopHigh = 260;
    private const int Steps = 48;
    private float _reach = 420;

    /// <summary>How far the words of the list reach, from the edge of the screen.</summary>
    public float Reach { set { _reach = value; QueueRedraw(); } }

    public override void _Ready()
    {
        MouseFilter = MouseFilterEnum.Ignore;
        SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        Resized += QueueRedraw;
    }

    public override void _Draw()
    {
        float wide = Math.Min(Size.X * 0.5f, Math.Max(760, _reach * 1.8f));
        // Strips with a colour at both ends: fine enough that nobody sees them.
        for (int n = 0; n < Steps; n++)
        {
            (float near, float far) = (n / (float)Steps, (n + 1) / (float)Steps);
            Color a = Of(Deep, near), b = Of(Deep, far);
            (float from, float to) = Game.Language.Rtl ? (Size.X - wide * near, Size.X - wide * far) : (wide * near, wide * far);
            DrawPolygon([new(from, 0), new(to, 0), new(to, Size.Y), new(from, Size.Y)], [a, b, b, a]);
            (a, b) = (Of(Top, near), Of(Top, far));
            DrawPolygon([new(0, TopHigh * near), new(Size.X, TopHigh * near), new(Size.X, TopHigh * far), new(0, TopHigh * far)], [a, a, b, b]);
        }
    }

    // It begins and ends without a bend.
    private static Color Of(float deep, float far) => new(Dark, deep * (1 - Mathf.SmoothStep(0, 1, far)));
}
