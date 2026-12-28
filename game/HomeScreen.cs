using Godot;
using TidebreakWars.Conquest;
using TidebreakWars.Record;
using TidebreakWars.Rules;
using TidebreakWars.Saves;

namespace TidebreakWars.Game;

/// <summary>The first screen: play, or play the same match as last time, and what else there is.</summary>
public sealed partial class HomeScreen : Control
{
    public event Action? Changed, Saves, Replays, Missions, Conquest, Play, Again, Help, Record, Options, Credits, Quit, Calendar;
    /// <summary>The day that the card shows, also when it is past midnight by now.</summary>
    public event Action<Daily>? Today;
    /// <summary>The file of the newest save.</summary>
    public event Action<string>? Continue;
    private const int Wide = 490;

    public override void _Ready()
    {
        MatchChoice.Load();
        SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        (Theme, TextureFilter) = (Menu.Theme, TextureFilterEnum.LinearWithMipmaps);
        if (HomeFilm.IsThere) AddChild(new HomeFilm());
        AddChild(new Backdrop(HomeFilm.IsThere ? null : "home", 0, 560)); // no text

        var edges = new MarginContainer { MouseFilter = MouseFilterEnum.Ignore };
        edges.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        foreach ((string side, int wide) in (ReadOnlySpan<(string, int)>)[("left", 72), ("right", 60), ("top", 56), ("bottom", 40)]) edges.AddThemeConstantOverride("margin_" + side, wide);
        AddChild(edges);
        HBoxContainer both = Menu.Row(edges, 40);
        bool tight = Menu.Tight;
        VBoxContainer left = Menu.Column(both, tight ? 7 : 12);
        left.CustomMinimumSize = new Vector2(Wide, 0);

        HBoxContainer name = Menu.Row(left, 18);
        name.AddChild(new Emblem { CustomMinimumSize = new Vector2(104, 104) });
        VBoxContainer words = Menu.Column(name, -14);
        words.SizeFlagsVertical = SizeFlags.ShrinkCenter;
        Menu.Heading(words, T("Tidebreak"), 82);
        Label wars = Menu.Heading(words, T("W A R S"), 40, Menu.Gold);
        wars.AddThemeConstantOverride("line_spacing", 0);
        left.AddChild(new Control { CustomMinimumSize = new Vector2(0, tight ? 4 : 8) });

        // Whoever has begun a match most likely wants to go on with it.
        SaveEntry[] saves = Game.Saves.Shelf.List();
        SaveEntry? newest = saves.FirstOrDefault(s => s.Trouble == SaveTrouble.None && !s.Ended);
        if (newest is { Head: { } head })
        {
            string country = head.Mission != "" ? T(head.Mission) : RecordScreen.NameOf(0, head.Players[head.Me].Country ?? "");
            Entry(left, T("CONTINUE"), Menu.Facts(country, Game.Saves.TimeOf(head)) + "\n" + Shown(head.Map), () => Continue?.Invoke(newest.File), Menu.Kind.Main, 34, 82);
        }
        Entry(left, T("PLAY"), "", () => Play?.Invoke(), newest == null ? Menu.Kind.Main : Menu.Kind.Plain, newest == null ? 34 : 25, newest == null ? 82 : 62);
        Entry(left, T("MISSIONS"), Campaign.Next is var mission && Campaign.Won(mission) == null ? Menu.Facts(Campaign.NameOf(mission.Campaign), T(mission.Title)) : "", () => Missions?.Invoke(), Menu.Kind.Plain, 25, 62);
        Entry(left, T("CONQUEST"), Conquests.Current is { Over: false } war ? Menu.Facts(T($"Round {war.Round}"), T($"{war.Holds(War.Player)} of {Coast.Regions.Length} regions")) : "", () => Conquest?.Invoke(), Menu.Kind.Plain, 25, 62);
        Nation own = Nation.Find(MatchChoice.Country)!;
        int players = MatchChoice.Many ? MatchChoice.Seats.Count(s => s.Level != null) + 1 : 2;
        Entry(left, T("QUICK MATCH"), Menu.Facts(own.Name, MatchChoice.Map, MatchChoice.Many ? P(players, $"{players} players", $"{players} players") : MatchChoice.NameOf(MatchChoice.Level)), () => Again?.Invoke(), Menu.Kind.Plain, 25, 62);
        left.AddChild(new Control { CustomMinimumSize = new Vector2(0, tight ? 0 : 2) });
        Entry(left, T("SAVED MATCHES"), saves.Length == 0 ? "" : P(saves.Length, $"{saves.Length:N0} save", $"{saves.Length:N0} saves"), () => Saves?.Invoke());
        int replays = Game.Replays.Shelf.List().Length;
        Entry(left, T("REPLAYS"), replays == 0 ? "" : P(replays, $"{replays:N0} match", $"{replays:N0} matches"), () => Replays?.Invoke());
        Records.Book.Retry();
        Sum all = Records.Book.Tally.All;
        int medals = Records.Book.Medals.Count(m => m.Won != null);
        Entry(left, T("YOUR RECORD"), Records.Book.Unread ? T("Cannot be opened now") : all.Matches == 0 ? "" : Menu.Facts(T($"{all.Won:N0} won, {all.Lost:N0} lost"), medals == 0 ? "" : P(medals, $"{medals} medal", $"{medals} medals")), () => Record?.Invoke());
        const int half = (Wide - 10) / 2;
        HBoxContainer first = Menu.Row(left, 10), second = Menu.Row(left, 10);
        Entry(first, T("HOW TO PLAY"), "", () => Help?.Invoke(), wide: half);
        Entry(first, T("CREDITS"), "", () => Credits?.Invoke(), wide: half);
        Entry(second, T("SETTINGS"), "", () => Options?.Invoke(), wide: half);
        Entry(second, T("QUIT"), "", () => Quit?.Invoke(), wide: half);
        Menu.Gap(left);
        Menu.Words(left, T($"Version {Main.Version}"), 18, new Color("c3d5de"));

        VBoxContainer right = Menu.Column(both, 12, true);
        HBoxContainer top = Menu.Row(right);
        Menu.Gap(top);
        LanguageWindow.Key(top, this, () => Changed?.Invoke());
        Menu.Gap(right);
        HBoxContainer middle = Menu.Row(right);
        Menu.Gap(middle);
        middle.AddChild(new DailyCard(day => Today?.Invoke(day), () => Calendar?.Invoke()) { CustomMinimumSize = new Vector2(690, 0) });
        Menu.Gap(right);
        HBoxContainer low = Menu.Row(right);
        Menu.Gap(low);
        VBoxContainer panel = Menu.Panel(low, 10, 860, sides: 24, above: 16);
        panel.AddChild(new TideStrip { CustomMinimumSize = new Vector2(812, 84) });
    }

    /// <summary>A line of the menu: its name, and in small letters a fact about it: how many saves, the last match.</summary>
    private static void Entry(Container into, string name, string about, Action press, Menu.Kind kind = Menu.Kind.Plain, int size = 25, int high = 52, int wide = Wide)
    {
        if (Menu.Tight) high = high switch { 52 => 46, 62 => 56, _ => high };
        Button key = Menu.Key(into, name, press, wide, high, kind, size);
        key.Alignment = HorizontalAlignment.Left;
        if (about == "") return;
        // A long name ends in dots before it runs into the words at the left.
        float begins = 34 + Look.Wide(name, size, Look.Title);
        Font letters = kind == Menu.Kind.Main ? Look.Strong : Look.Letters;
        Label words = Menu.Words(key, about, Menu.Letters(about, 18, Wide - 18 - begins, letters), kind == Menu.Kind.Main ? new Color("3d2903") : new Color("d3e2ea"), kind == Menu.Kind.Main ? letters : null);
        words.HorizontalAlignment = HorizontalAlignment.Right;
        words.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        words.OffsetRight = -18;
        words.OffsetLeft = begins;
        (words.ClipText, words.TextOverrunBehavior) = (true, TextServer.OverrunBehavior.TrimEllipsis);
    }
}

/// <summary>The four phases of the sea in one picture, with a marker that wanders through them.</summary>
public sealed partial class TideStrip : Control
{
    private static readonly (TidePhase Phase, string Icon)[] Parts =
        [(TidePhase.Ebb, "tank"), (TidePhase.Rising, "rise"), (TidePhase.Flood, "ship"), (TidePhase.Falling, "fall")];
    private static double _clock = 12 * 0.62;

    public override void _Ready() => (MouseFilter, TextureFilter) = (MouseFilterEnum.Ignore, TextureFilterEnum.LinearWithMipmaps);

    public override void _Process(double delta) { _clock += delta; QueueRedraw(); }

    public override void _Draw()
    {
        Look.Turn(this, new Rect2(Vector2.Zero, Size));
        // One tide takes 24 seconds here instead of eight minutes, and every phase is equally wide.
        float now = (float)(_clock / 24 % 1) * 4, part = Size.X / 4, low = Size.Y - 8, high = Size.Y - 34;
        float Height(float x) => Mathf.Lerp(low, high, x < 1 ? 0 : x < 2 ? Mathf.SmoothStep(0, 1, x - 1) : x < 3 ? 1 : 1 - Mathf.SmoothStep(0, 1, x - 3));
        DrawRect(new Rect2(0, high - 6, Size.X, Size.Y - high + 6), new Color(0, 0, 0, 0.35f));
        const int steps = 96;
        var line = new Vector2[steps + 1];
        for (int n = 0; n <= steps; n++) line[n] = new Vector2(Size.X * n / steps, Height(4f * n / steps) + 1.3f * Mathf.Sin(n * 0.9f + (float)_clock * 2));
        DrawColoredPolygon([.. line, Size, new Vector2(0, Size.Y)], new Color("2e9be0", 0.55f));
        DrawPolyline(line, Menu.Sea, 2.5f, true);
        for (int n = 0; n < 4; n++)
        {
            bool on = n == (int)now;
            float x = part * n;
            if (on) DrawRect(new Rect2(x, 0, part, Size.Y), new Color(Menu.Sea, 0.10f));
            if (n > 0) DrawRect(new Rect2(x, 0, 1, Size.Y), new Color(0.55f, 0.75f, 0.84f, 0.25f));
            Look.Icon(this, Parts[n].Icon, new Vector2(x + 30, 24), 30, on ? Menu.Gold : Menu.Quiet);
            string name = TideClock.NameOf(Parts[n].Phase);
            Look.Plain(this, new Vector2(x + 54, 32), name, Menu.Letters(name, 25, part - 60, Look.Title), on ? Menu.Gold : Menu.Ink, font: Look.Title);
        }
        var at = new Vector2(now * part, Height(now));
        DrawCircle(at, 9, Menu.Dark, true, -1, true);
        DrawCircle(at, 6, Menu.Gold, true, -1, true);
        Look.Straight(this);
    }
}
