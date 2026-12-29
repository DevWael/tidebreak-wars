using Godot;
using TidebreakWars.Commanders;
using TidebreakWars.Conquest;
using TidebreakWars.Record;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

/// <summary>
/// One of the large doors of the first screen: a picture of what waits behind it, its name, and one fact. The picture comes
/// a little closer while the mouse is on it.
/// </summary>
/// <param name="picture">It fills the card.</param>
/// <param name="about">One fact: which mission is next, how far the war is.</param>
/// <param name="live">A picture that comes later, in place of the one above.</param>
/// <param name="from">Which part of a picture that is too high is seen: 0 is its top, 1 its foot.</param>
public partial class HomeCard(string name, string about, Texture2D? picture, float from = 0.5f, TextureRect? live = null) : Button
{
    private const int Foot = 74;
    private readonly TextureRect _picture = live ?? new() { Texture = picture, ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize, StretchMode = TextureRect.StretchModeEnum.Scale, MouseFilter = MouseFilterEnum.Ignore };
    private float _near;
    /// <summary>What the card shows on its picture besides the words, from the upper left corner.</summary>
    protected virtual void Paint(float near) { }

    public override void _Ready()
    {
        (Text, Alignment, FocusMode, MouseDefaultCursorShape, TextureFilter) = (Shown(name).Caps(), HorizontalAlignment.Left, FocusModeEnum.None, CursorShape.PointingHand, TextureFilterEnum.LinearWithMipmaps);
        (SizeFlagsHorizontal, ClipContents) = (SizeFlags.ExpandFill, true);
        foreach (string state in (ReadOnlySpan<string>)["normal", "hover", "pressed", "focus"]) AddThemeStyleboxOverride(state, new StyleBoxEmpty { ContentMarginLeft = 20, ContentMarginRight = 20, ContentMarginTop = CustomMinimumSize.Y - Foot - 4, ContentMarginBottom = about == "" ? 16 : 34 });
        foreach (string state in (ReadOnlySpan<string>)["font_color", "font_hover_color", "font_pressed_color"]) AddThemeColorOverride(state, state == "font_color" ? Menu.Ink : Menu.Gold);
        AddThemeFontOverride("font", Look.Title);
        AddThemeFontSizeOverride("font_size", 32);
        Pressed += Main.Click;
        // The picture lies in a room of its own, so that it can grow without leaving the card.
        var room = new Control { ClipContents = true, ShowBehindParent = true, MouseFilter = MouseFilterEnum.Ignore };
        room.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        AddChild(room);
        room.AddChild(_picture);
        room.AddChild(new Shade { MouseFilter = MouseFilterEnum.Ignore });
        if (about != "")
        {
            Label words = Menu.Words(this, about, 20, new Color("d3e2ea"), Look.Strong);
            words.SetAnchorsAndOffsetsPreset(LayoutPreset.BottomWide);
            (words.OffsetLeft, words.OffsetRight, words.OffsetTop, words.OffsetBottom) = (20, -20, -38, -10);
            (words.ClipText, words.TextOverrunBehavior) = (true, TextServer.OverrunBehavior.TrimEllipsis);
        }
        var edge = new Edge(this);
        edge.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        AddChild(edge);
    }

    public override void _Process(double delta)
    {
        _near = Mathf.MoveToward(_near, IsHovered() ? 1 : 0, (float)delta * 5);
        Vector2 whole = _picture.Texture?.GetSize() ?? Size;
        _picture.Size = whole * Math.Max(Size.X / whole.X, Size.Y / whole.Y) * (1.01f + 0.05f * Mathf.SmoothStep(0, 1, _near));
        _picture.Position = (Size - _picture.Size) * new Vector2(0.5f, from);
        QueueRedraw();
    }

    public override void _Draw()
    {
        Look.Turn(this);
        Paint(_near);
        Look.Straight(this);
    }

    /// <summary>The dark ground below the words.</summary>
    private sealed partial class Shade : Control
    {
        public override void _Ready() => SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        public override void _Draw()
        {
            Color deep = new(0.012f, 0.035f, 0.055f, 0.95f), clear = new(deep, 0);
            float from = Size.Y - Foot - 34, to = Size.Y - Foot + 8;
            DrawPolygon([new(0, from), new(Size.X, from), new(Size.X, to), new(0, to)], [clear, clear, new Color(deep, 0.82f), new Color(deep, 0.82f)]);
            DrawPolygon([new(0, to), new(Size.X, to), Size, new(0, Size.Y)], [new Color(deep, 0.82f), new Color(deep, 0.82f), deep, deep]);
        }
    }

    private sealed partial class Edge(HomeCard card) : Control
    {
        public override void _Ready() => MouseFilter = MouseFilterEnum.Ignore;
        public override void _Process(double delta) => QueueRedraw();
        public override void _Draw()
        {
            var box = new Rect2(Vector2.Zero, Size);
            DrawRect(box.Grow(-1.5f), new Color(Menu.Dark, 0.95f), false, 3);
            DrawRect(box.Grow(-2.5f), new Color("587382").Lerp(Menu.Gold, card._near), false, 1.6f);
            Look.Corners(this, box.Grow(-2), 1, 16);
        }
    }
}

/// <summary>The missions: the picture of the next one, and who gives it.</summary>
public sealed partial class MissionCard(MissionPlan next) : HomeCard(T("MISSIONS"), Campaign.Won(next) == null ? Menu.Facts(Campaign.NameOf(next.Campaign), T(next.Title)) : "", GD.Load<Texture2D>($"res://assets/menu/{MissionScreen.PictureOf(next)}.webp"), 0.12f)
{
    protected override void Paint(float near)
    {
        string who = next.Briefing[0].Who;
        var face = new Rect2(Size.X - 122, Size.Y - 140, 106, 124);
        DrawRect(face.Grow(3), Menu.Dark);
        CommanderFace.Draw(this, Nation.Find(who), face, young: who == "ten", look: new(FaceMood.Content, near)); // no text
    }
}

/// <summary>The war for the coast: the living map, and who holds how much of it.</summary>
public sealed partial class CoastCard(War? war) : HomeCard(T("CONQUEST"), war is { Over: false } ? Menu.Facts(T($"Round {war.Round}"), T($"{war.Holds(War.Player)} of {Coast.Regions.Length} regions")) : P(Coast.Regions.Length, $"{Coast.Regions.Length} regions", $"{Coast.Regions.Length} regions"), GD.Load<Texture2D>("res://assets/menu/coast.webp"), 0.35f)
{
    protected override void Paint(float near)
    {
        if (war is not { Over: false }) return;
        // One piece for each region, in the colour of who holds it.
        int count = Coast.Regions.Length;
        float wide = (Size.X - 12) / count;
        int[] owners = [.. war.Posts.Select(p => p.Owner).Order()];
        for (int n = 0; n < count; n++) DrawRect(new Rect2(6 + n * wide, Size.Y - 9, wide - 2, 4), Sides.Shade(war.Powers[owners[n]].Colour));
    }
}

/// <summary>The rivals: three of the ten, and in the middle the one who waits for the player.</summary>
public sealed partial class RivalsDoor(IReadOnlyList<Rivalry> all) : HomeCard(T("Rivals"), Angry(all) is { } who ? RivalsScreen.RevengeOf(who) : "", GD.Load<Texture2D>("res://assets/menu/defeat.webp"))
{
    private static Rivalry? Angry(IReadOnlyList<Rivalry> all) => RivalsScreen.MostAngry(all);

    protected override void Paint(float near)
    {
        Rivalry? angry = Angry(all);
        string[] others = [.. all.Where(r => r != angry).OrderByDescending(r => r.Last?.Match.Ended ?? default).Take(3).Select(r => r.Country)];
        string first = angry?.Country ?? others[0];
        float high = Size.Y - 88, wide = high * 0.8f;
        // The two at the sides stand behind him.
        for (int n = 0; n < 2; n++) Face(others[n + (angry == null ? 1 : 0)], new Rect2(Size.X / 2 + (n == 0 ? -1.38f : 0.5f) * wide, 32, wide * 0.88f, high * 0.88f), 0.75f, FaceMood.Calm);
        var middle = new Rect2((Size.X - wide) / 2, 12, wide, high);
        DrawRect(middle.Grow(4), Menu.Dark);
        Face(first, middle, 1, angry != null ? FaceMood.Beaten : FaceMood.Content);
        if (angry != null) DrawRect(middle.Grow(1.5f), RivalCard.Fire, false, 3);

        void Face(string country, Rect2 box, float strength, FaceMood mood)
        {
            if (Nation.Find(country) is not { } nation) return;
            DrawRect(box, Menu.Dark);
            CommanderFace.Draw(this, nation, box, strength, look: new(mood, near));
        }
    }
}

/// <summary>The challenge of the day: its map, who plays against whom, and what became of it.</summary>
public sealed partial class DayCard(Daily day, DayResult? result) : HomeCard(T("Daily challenge"), Menu.Facts([T(day.Setup.Map), .. day.Twists.Select(DailyFace.NameOf)]), null, live: new MapPicture(day.Setup.Map, CoastWork.Page.Day))
{
    protected override void Paint(float near)
    {
        PlayerSetup[] players = [.. day.Setup.Players.GroupBy(p => p.Side).Select(s => s.First())];
        // Two stand beside the name and above the line below it. More of them stand above it, or they would cover it.
        bool two = players.Length <= 2;
        for (int n = 0; n < players.Length; n++)
            SetupScreen.DrawFlag(this, Nation.Find(players[n].Country)!.Flag, two ? new Rect2(Size.X - 20 - 62 * (players.Length - n) + 8, Size.Y - 78, 54, 36) : new Rect2(20 + 56 * n, 18, 48, 32));
        if (result == null) return;
        // Played today: a tick with the time, or that it is still to be won.
        string says = result is { Won: true, Seconds: { } seconds } ? Records.Time(seconds) : "";
        float wide = 44 + (says == "" ? 0 : Look.Wide(says, 20, Look.Strong) + 8);
        DrawRect(new Rect2(Size.X - 14 - wide, 14, wide, 38), new Color(Menu.Dark, 0.85f));
        Look.Icon(this, result.Won ? "check" : "lost", new Vector2(Size.X + 8 - wide, 33), 24, result.Won ? Menu.Gold : DailyScreen.Lost);
        if (says != "") Look.Plain(this, new Vector2(Size.X - 24, 40), says, 20, Menu.Gold, HorizontalAlignment.Right, Look.Strong);
    }
}
