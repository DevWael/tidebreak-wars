using Godot;
using TidebreakWars.Commanders;
using TidebreakWars.Conquest;
using TidebreakWars.Record;
using TidebreakWars.Rules;
using TidebreakWars.Saves;

namespace TidebreakWars.Game;

/// <summary>The first screen: at the left the way into a match, below three large doors with pictures, above at the right what is not play. The film behind it stays free.</summary>
public sealed partial class HomeScreen : Control
{
    public event Action? First, Changed, Saves, Replays, Missions, Conquest, Play, Rivals, Together, Again, Help, Record, Options, Credits, Quit, Calendar, Armoury;
    /// <summary>The file of the newest save.</summary>
    public event Action<string>? Continue;
    /// <summary>The map of the match that CONTINUE goes on with, or nothing.</summary>
    public string? GoesOnAt { get; private set; }
    private const int Wide = 520;

    public override void _Ready()
    {
        MatchChoice.Load();
        SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        (Theme, TextureFilter) = (Menu.Theme, TextureFilterEnum.LinearWithMipmaps);
        if (HomeFilm.IsThere) AddChild(new HomeFilm());
        AddChild(new Backdrop(HomeFilm.IsThere ? null : "home", 0, 470)); // no text
        bool tight = Menu.Tight;
        Resized += () => { if (tight != Menu.Tight) Callable.From(() => { if (IsInstanceValid(this) && !IsQueuedForDeletion()) Changed?.Invoke(); }).CallDeferred(); }; // everything has to move closer together, or may stand further apart again

        var edges = new MarginContainer { MouseFilter = MouseFilterEnum.Ignore };
        edges.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        foreach ((string side, int wide) in (ReadOnlySpan<(string, int)>)[("left", 60), ("right", 60), ("top", tight ? 28 : 44), ("bottom", tight ? 12 : 18)]) edges.AddThemeConstantOverride("margin_" + side, wide);
        AddChild(edges);
        VBoxContainer all = Menu.Column(edges, tight ? 10 : 14);

        // ---- The name of the game, and what is not play ----
        HBoxContainer top = Menu.Row(all, 10);
        top.AddChild(new Emblem { CustomMinimumSize = new Vector2(104, 104) });
        VBoxContainer words = Menu.Column(top, -14);
        words.SizeFlagsVertical = SizeFlags.ShrinkCenter;
        Menu.Heading(words, T("Tidebreak"), 82);
        Menu.Heading(words, T("W A R S"), 40, Menu.Gold).AddThemeConstantOverride("line_spacing", 0);
        Menu.Gap(top);
        LanguageWindow.Key(top, this, () => Changed?.Invoke());
        bool isNew = Newcomer.IsNew && !_more;
        if (!isNew) Small(T("ARMOURY"), "tank", () => Armoury?.Invoke());
        if (!isNew) Small(T("HOW TO PLAY"), "book", () => Help?.Invoke());
        Small(T("SETTINGS"), "gear", () => Options?.Invoke());
        Small(T("QUIT"), "door", () => Quit?.Invoke());
        foreach (Button key in top.GetChildren().OfType<Button>()) key.SizeFlagsVertical = SizeFlags.ShrinkBegin;
        void Small(string name, string icon, Action press) => Menu.Key(top, name, press, 0, 46, size: 20, icon: icon);

        if (isNew) { Welcome(all, tight); return; }

        // ---- Into a match ----
        VBoxContainer left = Menu.Column(all, tight ? 8 : 12);
        (left.CustomMinimumSize, left.SizeFlagsHorizontal, left.SizeFlagsVertical) = (new Vector2(Wide, 0), SizeFlags.ShrinkBegin, SizeFlags.ExpandFill);
        left.Alignment = BoxContainer.AlignmentMode.Center;
        // Whoever has begun a match most likely wants to go on with it.
        SaveEntry[] saves = Game.Saves.Shelf.List();
        SaveEntry? newest = saves.FirstOrDefault(s => s.Trouble == SaveTrouble.None && !s.Ended);
        // With large letters and a match that waits there is no room to spare.
        int line = tight && newest != null ? 58 : 66, first = tight && newest != null ? 80 : 88;
        if (tight && newest != null) left.AddThemeConstantOverride("separation", 7); // no text
        if (newest is { Head: { } head })
        {
            GoesOnAt = head.Map;
            string country = head.Mission != "" ? T(head.Mission) : RecordScreen.NameOf(0, head.Players[head.Me].Country ?? "");
            Entry(left, T("CONTINUE"), Menu.Facts(country, Game.Saves.TimeOf(head)) + "\n" + Shown(head.Map), () => Continue?.Invoke(newest.File), Menu.Kind.Main, 38, first);
        }
        Entry(left, T("PLAY"), "", () => Play?.Invoke(), newest == null ? Menu.Kind.Main : Menu.Kind.Plain, newest == null ? 38 : 28, newest == null ? first : line);
        Nation own = Nation.Find(MatchChoice.Country)!;
        int players = MatchChoice.Many ? MatchChoice.Seats.Count(s => s.Level != null) + 1 : 2;
        Entry(left, T("QUICK MATCH"), Menu.Facts(own.Name, MatchChoice.Map, MatchChoice.Many ? P(players, $"{players} players", $"{players} players") : MatchChoice.NameOf(MatchChoice.Level)), () => Again?.Invoke(), Menu.Kind.Plain, 28, line);
        Button rivals = Entry(left, T("Rivals"), "", () => Rivals?.Invoke(), Menu.Kind.Plain, 28, line);
        if (Rivalry.All(Records.Book.Matches).Where(r => r.WantsRevenge).MaxBy(r => r.Last!.Match.Ended) is { } angry && Nation.Find(angry.Country) is { } from && Commander.Of(angry.Country) is { } who) Wants(rivals, from, who.Woman ? T($"Revenge: {who.Name}", "woman") : T($"Revenge: {who.Name}"));
        Entry(left, T("PLAY TOGETHER"), "", () => Together?.Invoke(), Menu.Kind.Plain, 28, line);
        left.AddChild(new Control { CustomMinimumSize = new Vector2(0, tight ? 2 : 10) });

        // ---- What was played ----
        Records.Book.Retry();
        HBoxContainer kept = Menu.Row(left, 8);
        foreach ((string name, Action press) in (ReadOnlySpan<(string, Action)>)[(T("SAVED MATCHES"), () => Saves?.Invoke()), (T("REPLAYS"), () => Replays?.Invoke()), (T("YOUR RECORD"), () => Record?.Invoke())])
        {
            Button key = Menu.Key(kept, name, press, (Wide - 16) / 3, 46, size: 19);
            key.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        }

        // ---- The three great doors ----
        HBoxContainer cards = Menu.Row(all, tight ? 14 : 18);
        Daily today = Daily.Of(Daily.Today);
        Card(new MissionCard(Campaign.Next), () => Missions?.Invoke());
        Card(new CoastCard(Conquests.Current), () => Conquest?.Invoke());
        Card(new DayCard(today, Days.Of(Records.Book.Matches).GetValueOrDefault(Daily.NumberOf(today.Date))), () => Calendar?.Invoke());
        void Card(HomeCard card, Action press) { card.CustomMinimumSize = new Vector2(0, tight ? 212 : 262); card.Pressed += press; cards.AddChild(card); }

        HBoxContainer foot = Menu.Row(all, 4);
        Menu.Words(foot, T($"Version {Main.Version}"), 17, new Color("c3d5de"));
        Menu.Link(foot, T("CREDITS"), () => Credits?.Invoke(), 17);
    }

    private static bool _more;
    internal static void Forget() => _more = false; // for the self-test

    /// <summary>Who has never played has two lines: a first match that begins at once, and one with a base. One press on MORE brings the usual screen with all the rest.</summary>
    /// <remarks>He sees it until the program ends, wherever he comes back from.</remarks>
    private void Welcome(VBoxContainer all, bool tight)
    {
        Newcomer.Meet();
        VBoxContainer left = Menu.Column(all, tight ? 8 : 12);
        (left.CustomMinimumSize, left.SizeFlagsHorizontal, left.SizeFlagsVertical) = (new Vector2(Wide, 0), SizeFlags.ShrinkBegin, SizeFlags.ExpandFill);
        left.Alignment = BoxContainer.AlignmentMode.Center;
        Entry(left, T("PLAY"), "", () => First?.Invoke(), Menu.Kind.Main, 44, 104);
        Entry(left, T("QUICK MATCH"), "", () => Again?.Invoke(), Menu.Kind.Plain, 28, 66);
        HBoxContainer foot = Menu.Row(all, 4);
        Menu.Link(foot, T("MORE"), () => { _more = true; Changed?.Invoke(); }, 22);
        Menu.Gap(foot);
        Menu.Words(foot, T($"Version {Main.Version}"), 17, new Color("c3d5de"));
    }

    /// <summary>A line of the menu: its name, and in small letters a fact about it: the match that waits, the choice of last time.</summary>
    private static Button Entry(Container into, string name, string about, Action press, Menu.Kind kind, int size, int high)
    {
        Button key = Menu.Key(into, name, press, Wide, high, kind, size);
        key.Alignment = HorizontalAlignment.Left;
        if (about == "") return key;
        // A long name ends in dots before it runs into the words at the left.
        float begins = 34 + Look.Wide(name, size, Look.Title);
        Font letters = kind == Menu.Kind.Main ? Look.Strong : Look.Letters;
        Label words = Menu.Words(key, about, Menu.Letters(about, 18, Wide - 18 - begins, letters), kind == Menu.Kind.Main ? new Color("3d2903") : new Color("d3e2ea"), kind == Menu.Kind.Main ? letters : null);
        words.HorizontalAlignment = HorizontalAlignment.Right;
        words.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        words.OffsetRight = -18;
        words.OffsetLeft = begins;
        (words.ClipText, words.TextOverrunBehavior) = (true, TextServer.OverrunBehavior.TrimEllipsis);
        return key;
    }

    /// <summary>Somebody waits behind this line: his face and what he wants.</summary>
    private static void Wants(Button key, Nation nation, string says)
    {
        var face = new CommanderFace(nation) { CustomMinimumSize = new Vector2(64, 56), Name = "Face" }; // no text
        key.AddChild(face);
        face.SetAnchorsAndOffsetsPreset(LayoutPreset.RightWide);
        (face.OffsetLeft, face.OffsetRight, face.OffsetTop, face.OffsetBottom) = (-82, -14, 5, -5);
        Label words = Menu.Words(key, says, Menu.Letters(says, 20, 270, Look.Strong), new Color("ffb27a"), Look.Strong);
        words.HorizontalAlignment = HorizontalAlignment.Right;
        words.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        (words.OffsetLeft, words.OffsetRight, words.ClipText, words.TextOverrunBehavior) = (150, -96, true, TextServer.OverrunBehavior.TrimEllipsis);
    }
}
