using Godot;
using TidebreakWars.Record;
using TidebreakWars.Rules;
using TidebreakWars.Saves;

namespace TidebreakWars.Game;

/// <summary>The first screen: play, or play the same match as last time, and what else there is.</summary>
public sealed partial class HomeScreen : Control
{
    public event Action? Changed, Saves, Play, Again, Help, Record, Options, Credits, Quit;
    /// <summary>The file of the newest save.</summary>
    public event Action<string>? Continue;
    private const int Wide = 490;

    public override void _Ready()
    {
        MatchChoice.Load();
        SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        (Theme, TextureFilter) = (Menu.Theme, TextureFilterEnum.LinearWithMipmaps);
        AddChild(new Backdrop("home", 0, 560));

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
        left.AddChild(new Control { CustomMinimumSize = new Vector2(0, tight ? 4 : 14) });

        // Whoever has begun a match most likely wants to go on with it.
        SaveEntry[] saves = Game.Saves.Shelf.List();
        SaveEntry? newest = saves.FirstOrDefault(s => s.Trouble == SaveTrouble.None && !s.Ended);
        if (newest is { Head: { } head })
        {
            string country = RecordScreen.NameOf(0, head.Players[head.Me].Country ?? "");
            Entry(left, T("CONTINUE"), Menu.Facts(country, Game.Saves.TimeOf(head)) + "\n" + Shown(head.Map), () => Continue?.Invoke(newest.File), Menu.Kind.Main, 34, 82);
        }
        Entry(left, T("PLAY"), T("Choose country, map and rules"), () => Play?.Invoke(), newest == null ? Menu.Kind.Main : Menu.Kind.Plain, newest == null ? 34 : 25, newest == null ? 82 : 62);
        Nation own = Nation.Find(MatchChoice.Country)!;
        int players = MatchChoice.Many ? MatchChoice.Seats.Count(s => s.Level != null) + 1 : 2;
        Entry(left, T("QUICK MATCH"), Menu.Facts(own.Name, MatchChoice.Map, MatchChoice.Many ? P(players, $"{players} players", $"{players} players") : MatchChoice.NameOf(MatchChoice.Level)), () => Again?.Invoke(), Menu.Kind.Plain, 25, 62);
        left.AddChild(new Control { CustomMinimumSize = new Vector2(0, tight ? 0 : 4) });
        Entry(left, T("SAVED MATCHES"), saves.Length == 0 ? T("None yet") : P(saves.Length, $"{saves.Length:N0} save", $"{saves.Length:N0} saves"), () => Saves?.Invoke());
        Entry(left, T("HOW TO PLAY"), T("The tide, your base, all keys"), () => Help?.Invoke());
        Records.Book.Retry();
        Sum all = Records.Book.Tally.All;
        int medals = Records.Book.Medals.Count(m => m.Won != null);
        Entry(left, T("YOUR RECORD"), Records.Book.Unread ? T("Cannot be opened now") : all.Matches == 0 ? T("No matches yet") : Menu.Facts(T($"{all.Won:N0} won, {all.Lost:N0} lost"), medals == 0 ? "" : P(medals, $"{medals} medal", $"{medals} medals")), () => Record?.Invoke());
        Entry(left, T("SETTINGS"), T("Graphics, sound, controls"), () => Options?.Invoke());
        Entry(left, T("CREDITS"), T("Music, sounds and voices"), () => Credits?.Invoke());
        Entry(left, T("QUIT"), "", () => Quit?.Invoke());
        Menu.Gap(left);
        Menu.Words(left, T($"Version {Main.Version}"), 18, new Color("c3d5de"));

        VBoxContainer right = Menu.Column(both, 12, true);
        HBoxContainer top = Menu.Row(right);
        Menu.Gap(top);
        LanguageWindow.Key(top, this, () => Changed?.Invoke());
        Menu.Gap(right);
        HBoxContainer low = Menu.Row(right);
        Menu.Gap(low);
        VBoxContainer panel = Menu.Panel(low, 10, 860, sides: 24, above: 16);
        panel.AddChild(new TideStrip { CustomMinimumSize = new Vector2(812, 128) });
    }

    /// <summary>A line of the menu: its name, and in small letters what is behind it.</summary>
    private static void Entry(VBoxContainer into, string name, string about, Action press, Menu.Kind kind = Menu.Kind.Plain, int size = 25, int high = 52)
    {
        if (Menu.Tight && high == 52) high = 46;
        Button key = Menu.Key(into, name, press, Wide, high, kind, size);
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

/// <summary>The four phases of the sea in one picture, with a marker that wanders through them. It says what each one is good for.</summary>
public sealed partial class TideStrip : Control
{
    private static readonly (TidePhase Phase, string Icon, string Lines)[] Parts =
        [(TidePhase.Ebb, "tank", N("Low ground is dry.\nTanks cross it.")), (TidePhase.Rising, "rise", N("The sea returns.\nGet your tanks out!")), (TidePhase.Flood, "ship", N("Ships sail over\nthe same ground.")), (TidePhase.Falling, "fall", N("The sea leaves.\nShips run aground."))];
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
            string name = TideClock.NameOf(Parts[n].Phase), about = Shown(Parts[n].Lines);
            Look.Plain(this, new Vector2(x + 54, 32), name, Menu.Letters(name, 25, part - 60, Look.Title), on ? Menu.Gold : Menu.Ink, font: Look.Title);
            int letters = Menu.Letters(about, 18, part - 22, Look.Letters);
            string[] lines = about.Split('\n');
            for (int l = 0; l < lines.Length; l++) Look.Plain(this, new Vector2(x + 14, 58 + 20 * l), lines[l], letters, on ? Menu.Ink : new Color("c9dae2"));
        }
        var at = new Vector2(now * part, Height(now));
        DrawCircle(at, 9, Menu.Dark, true, -1, true);
        DrawCircle(at, 6, Menu.Gold, true, -1, true);
        Look.Straight(this);
    }
}
