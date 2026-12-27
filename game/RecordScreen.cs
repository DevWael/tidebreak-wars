using System.Globalization;
using Godot;
using TidebreakWars.Record;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

/// <summary>Your record: what all finished matches come to, a table by country, level, map and kind of match, and the last matches. Its second page shows the medals.</summary>
/// <param name="medals">It begins with the medals.</param>
public sealed partial class RecordScreen(bool medals = false) : Control
{
    public event Action? Closed, Play;

    /// <summary>More are saved, but nobody reads further back, and each one costs time to show.</summary>
    private const int MostShown = 50;
    private static readonly string NotSaved = N("Your record is off. Switch it on in Settings.");
    private static readonly Color Soft = new("d3e2ea"), Won = new("7fd6a2"), Lost = new("ff9a86");
    private static readonly string[] Groups = [N("Countries"), N("Levels"), N("Maps"), N("Kinds of match")];
    /// <summary>In the order of <see cref="MedalRank"/>.</summary>
    internal static readonly string[] RankNames = [N("Bronze"), N("Silver"), N("Gold"), N("Pearl")];

    // Everything must fit when text and panels are at their largest: 1600 x 900 of these units.
    private bool _tight;
    private int _group;
    private bool _medals = medals;
    private Control? _question;
    private VBoxContainer _table = null!;
    private Action _fit = () => { };

    public override void _Ready()
    {
        SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        Records.Book.Retry();
        Build();
        Resized += () => { if (_tight != Menu.Tight) Callable.From(Build).CallDeferred(); };
    }

    // Again when the size of the text changes so much that everything has to move closer together, and when the record is deleted.
    private void Build()
    {
        bool asked = _question != null;
        foreach (Node old in GetChildren()) { RemoveChild(old); old.QueueFree(); }
        _question = null;
        _tight = Menu.Tight;
        RecordBook book = Records.Book;
        Tally tally = book.Tally;
        bool empty = tally.All.Matches == 0;
        (Control root, VBoxContainer body) = Menu.Screen("above", T("Your record"), _medals ? "" : empty ? T("Every match that you finish") : P(tally.All.Matches, $"{tally.All.Matches:N0} match since {Records.Day(book.Matches.Min(m => m.Ended))}", $"{tally.All.Matches:N0} matches since {Records.Day(book.Matches.Min(m => m.Ended))}"), dark: 0.58f);
        AddChild(root);
        AddPages(body.GetChild<HBoxContainer>(0), book);
        if (_medals) AddMedals(body, book);
        else if (empty) AddNothing(body);
        else
        {
            AddTiles(body, tally);
            HBoxContainer both = Menu.Row(body, _tight ? 12 : 18);
            both.SizeFlagsVertical = SizeFlags.ExpandFill;
            AddTable(both, tally);
            AddLast(both, book.Matches);
        }
        HBoxContainer foot = Menu.Row(body, 18);
        Menu.Key(foot, T("Back"), () => Closed?.Invoke(), 170, 56, size: 22, icon: "back");
        if (_medals) { AddMedalNotes(foot, book); return; }
        // What went wrong with the file, or else what counts here.
        bool trouble = book.Trouble != "", off = Settings.Recording == Recording.Off;
        HBoxContainer line = Menu.Row(foot, 12);
        (line.SizeFlagsHorizontal, line.Alignment) = (SizeFlags.ExpandFill, trouble ? BoxContainer.AlignmentMode.Begin : BoxContainer.AlignmentMode.Center);
        if (trouble) Menu.Sign(line, "warning", 26, Menu.Gold);
        if (trouble || !empty)
        {
            Label words = Menu.Words(line, trouble ? Records.Trouble : off ? NotSaved : T("Only finished matches count."), 18, trouble ? new Color("ffdf9e") : Soft, wrap: 200);
            (words.Name, words.SizeFlagsHorizontal, words.VerticalAlignment) = (trouble ? "Trouble" : "Counts", SizeFlags.ExpandFill, VerticalAlignment.Center); // no text
        }
        if (empty) return;
        Button delete = Menu.Key(foot, T("Delete the record"), Ask, 300, 56, Menu.Kind.Danger, 22);
        delete.Alignment = HorizontalAlignment.Left;
        Label key = Menu.Words(delete, T("Del"), 18, new Color("f0c3b9"), Look.Strong);
        key.HorizontalAlignment = HorizontalAlignment.Right;
        key.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        key.OffsetRight = -18;
        if (asked) Ask();
    }

    private void AddPages(HBoxContainer head, RecordBook book)
    {
        Menu.Gap(head);
        VBoxContainer right = Menu.Column(head, 0);
        right.SizeFlagsVertical = SizeFlags.ShrinkCenter;
        Button[] pages = Menu.Choice(right, [T("Matches"), T("Medals")], _medals ? 1 : 0, page => { if (_medals == (page == 1)) return; _medals = page == 1; Callable.From(Build).CallDeferred(); }, 250, 50, 22);
        string[] says = [$"{book.Matches.Count:N0}", T($"{book.Medals.Count(m => m.Won != null)} of {book.Medals.Count}")];
        for (int n = 0; n < 2; n++)
        {
            pages[n].Alignment = HorizontalAlignment.Left;
            Label count = Menu.Words(pages[n], says[n], 19, (n == 1) == _medals ? Menu.Ink : Soft, Look.Strong);
            count.HorizontalAlignment = HorizontalAlignment.Right;
            count.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
            count.OffsetRight = -18;
        }
    }

    // ---- The medals ----

    /// <summary>A column for each rank. When there are more rows than fit, a part of the next one shows that it goes on.</summary>
    private void AddMedals(VBoxContainer into, RecordBook book)
    {
        const int between = 10;
        VBoxContainer panel = Menu.Panel(into, _tight ? 4 : 8, 0, false, _tight ? 14 : 20, _tight ? 10 : 16);
        ((Control)panel.GetParent()).SizeFlagsVertical = SizeFlags.ExpandFill;
        MedalState[][] ranks = [.. Enum.GetValues<MedalRank>().Select(rank => book.Medals.Where(m => m.Medal.Rank == rank).ToArray())];
        var edge = new MarginContainer { MouseFilter = MouseFilterEnum.Ignore };
        panel.AddChild(edge);
        HBoxContainer heads = Menu.Row(edge, between);
        foreach (MedalState[] rank in ranks)
        {
            MedalRank which = (MedalRank)Array.IndexOf(ranks, rank);
            HBoxContainer head = Menu.Row(heads, 10);
            (head.SizeFlagsHorizontal, head.CustomMinimumSize) = (SizeFlags.ExpandFill, new Vector2(100, 34));
            head.AddChild(new Control { CustomMinimumSize = new Vector2(0, 0), MouseFilter = MouseFilterEnum.Ignore });
            head.AddChild(new MedalPicture("", which, true) { CustomMinimumSize = new Vector2(32, 32) });
            Menu.Heading(head, RankNames[(int)which], 27, MedalArt.Light(which)).SizeFlagsHorizontal = SizeFlags.ExpandFill;
            Menu.Words(head, T($"{rank.Count(m => m.Won != null)} of {rank.Length} won"), 19, Menu.Ink, Look.Strong);
            head.AddChild(new Control { CustomMinimumSize = new Vector2(2, 0), MouseFilter = MouseFilterEnum.Ignore });
        }
        (ScrollContainer scroll, VBoxContainer list) = Scroll(panel, 0);
        var inner = new MarginContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill, MouseFilter = MouseFilterEnum.Ignore }; // keeps the cards away from the bar
        scroll.RemoveChild(list);
        scroll.AddChild(inner);
        inner.AddChild(list);
        int rows = ranks.Max(r => r.Length), gap = _tight ? 5 : 8;
        list.AddThemeConstantOverride("separation", gap);
        var cards = new List<Card>();
        for (int n = 0; n < rows; n++)
        {
            HBoxContainer row = Menu.Row(list, between);
            foreach (MedalState[] rank in ranks)
                if (n < rank.Length) cards.Add(new Card(row, rank[n], _tight, rank.Max(Card.FarWide)));
                else row.AddChild(new Control { SizeFlagsHorizontal = SizeFlags.ExpandFill, CustomMinimumSize = new Vector2(100, 0), MouseFilter = MouseFilterEnum.Ignore });
        }
        VScrollBar bar = scroll.GetVScrollBar();
        bar.VisibilityChanged += () =>
        {
            edge.AddThemeConstantOverride("margin_right", bar.Visible ? 18 : 0);
            inner.AddThemeConstantOverride("margin_right", bar.Visible ? 8 : 0);
        };
        scroll.Resized += Fit;
        scroll.GuiInput += input =>
        {
            // One turn of the wheel is one row.
            if (input is not InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.WheelUp or MouseButton.WheelDown } wheel || !bar.Visible) return;
            // At the end a part of a row can be hidden above. The next turn up shows it.
            double row = bar.Value / bar.Step;
            bar.Value = bar.Step * (wheel.ButtonIndex == MouseButton.WheelUp ? Math.Ceiling(row - 0.01) - 1 : Math.Floor(row + 0.01) + 1);
            scroll.AcceptEvent();
        };

        void Fit()
        {
            float wide = (scroll.Size.X - 18 - 3 * between) / 4, room = scroll.Size.Y + gap, side = _tight ? 68 : Mathf.Clamp(Mathf.Round(wide * 0.23f), 68, 124);
            float words = Mathf.Ceil(cards.Max(c => c.High(wide, side))) + gap, high = Mathf.Floor(room / rows);
            // The words keep away from the edge of their card, a little less when all rows fit only so.
            float above = Mathf.Clamp(Mathf.Floor((high - words) / 2), Card.Least, Card.Most), least = words + 2 * above;
            if (least > high)
            {
                least = words + 2 * Card.Most;
                high = Mathf.Ceil(Mathf.Max(least, room / (Mathf.Max(1, Mathf.Floor(room / least - 0.3f)) + 0.55f)));
                above = Card.Most;
            }
            foreach (Card card in cards) card.Fit(high - gap, side, above);
            bar.Step = high;
        }
    }

    /// <summary>One medal: its picture, its name, what it asks for, and how far it is.</summary>
    private sealed class Card
    {
        public const int Least = 4, Most = 8; // above the words and below them
        private const int Sides = 12, Space = 12, Letters = 18;
        private readonly PanelContainer _field;
        private readonly MedalPicture _picture;
        private readonly string _about;

        /// <summary>What a medal says about how far it is, and how wide that is.</summary>
        private static string Far(MedalState state) => state.Medal.InOneMatch ? T($"Best: {Counted(state.Progress, state.Medal.Goal, state.Medal.Counts)}") : Counted(state.Progress, state.Medal.Goal, state.Medal.Counts);

        /// <summary>"3 of 5 maps". Each thing that a medal counts has a text of its own, because its form goes with the number.</summary>
        private static string Counted(int done, int goal, string what) => what switch
        {
            "buildings" => P(goal, $"{done:N0} of {goal:N0} buildings", $"{done:N0} of {goal:N0} buildings"), // no text
            "countries" => P(goal, $"{done:N0} of {goal:N0} countries", $"{done:N0} of {goal:N0} countries"), // no text
            "maps" => P(goal, $"{done:N0} of {goal:N0} maps", $"{done:N0} of {goal:N0} maps"), // no text
            "ranks" => P(goal, $"{done:N0} of {goal:N0} ranks", $"{done:N0} of {goal:N0} ranks"), // no text
            "sides" => P(goal, $"{done:N0} of {goal:N0} sides", $"{done:N0} of {goal:N0} sides"), // no text
            "tides" => P(goal, $"{done:N0} of {goal:N0} tides", $"{done:N0} of {goal:N0} tides"), // no text
            "units" => P(goal, $"{done:N0} of {goal:N0} units", $"{done:N0} of {goal:N0} units"), // no text
            "vents" => P(goal, $"{done:N0} of {goal:N0} vents", $"{done:N0} of {goal:N0} vents"), // no text
            "wins, best row" => P(goal, $"{done:N0} of {goal:N0} wins, best row", $"{done:N0} of {goal:N0} wins, best row"), // no text
            "wrecks" => P(goal, $"{done:N0} of {goal:N0} wrecks", $"{done:N0} of {goal:N0} wrecks"), // no text
            _ => T($"{done:N0} of {goal:N0}"),
        };
        public static float FarWide(MedalState state) => state.Won != null || state.Medal.Goal <= 1 ? 0 : Mathf.Ceil(Look.Wide(Far(state), Letters)) + 1;

        /// <param name="far">The room for these words in the whole column, so that all its bars are equally long.</param>
        public Card(HBoxContainer into, MedalState state, bool tight, float far)
        {
            Medal medal = state.Medal;
            bool won = state.Won != null;
            Color light = MedalArt.Light(medal.Rank);
            _about = medal.About;
            _field = Menu.Field(into, Sides, Least, won ? new Color(light, 0.55f) : null);
            (_field.Name, _field.SizeFlagsHorizontal, _field.CustomMinimumSize) = ("Medal", SizeFlags.ExpandFill, new Vector2(100, 0)); // no text
            if (_field.GetThemeStylebox("panel") is StyleBoxFlat style) style.BgColor = won ? new Color(light, 0.13f) : new Color(0, 0, 0, 0.22f);
            HBoxContainer row = Menu.Row(_field, Space);
            row.AddChild(_picture = new MedalPicture(medal, won) { SizeFlagsVertical = SizeFlags.ShrinkCenter });
            // The names of a row stand in one line, and so does how far each medal is.
            VBoxContainer words = Menu.Column(row, 0, true);
            HBoxContainer head = Menu.Row(words, 6);
            Cut(Menu.Words(head, medal.Name, 20, won ? light : new Color("a6b9c5"), Look.Strong));
            if (medal.Tide) Menu.Sign(head, "wave", 20, Menu.Sea).SizeFlagsVertical = SizeFlags.ShrinkCenter;
            Label about = Menu.Words(words, medal.About, Letters, won ? Menu.Ink : new Color("bccbd5"), wrap: 60);
            about.AddThemeConstantOverride("line_spacing", -1);
            Menu.Gap(words);
            HBoxContainer foot = Menu.Row(words, 8);
            if (state.Won is { } match)
            {
                Menu.Sign(foot, "check", 18, Won).SizeFlagsVertical = SizeFlags.ShrinkCenter;
                {
                    string day = Menu.Facts(Records.ShortDay(match.Ended), NameOf(2, match.Map));
                    if (tight || !Language.IsEnglish && Look.Wide(day, Letters) > 230) day = Menu.Facts(Records.ShortestDay(match.Ended), NameOf(2, match.Map)); // the year goes first when there is little room
                    Cut(Menu.Words(foot, day, Letters, Won));
                }
                if (!tight) foot.AddChild(new Sign(0, match.Own.Country ?? "") { CustomMinimumSize = new Vector2(30, 19), SizeFlagsVertical = SizeFlags.ShrinkCenter });
            }
            else if (medal.Goal > 1)
            {
                foot.AddChild(new Way(state.Progress / (float)medal.Goal) { CustomMinimumSize = new Vector2(40, 10), SizeFlagsHorizontal = SizeFlags.ExpandFill });
                Menu.Words(foot, Far(state), Letters, state.Progress > 0 ? Menu.Gold : Menu.Quiet).CustomMinimumSize = new Vector2(far, 0);
            }
            else Cut(Menu.Words(foot, state.Near is { } near ? T($"Closest: {Records.Told(near)}") : T("Not yet"), Letters, state.Closest == "" ? Menu.Quiet : Menu.Gold));
        }

        /// <summary>How high it has to be when it is so wide, without the room above and below the words.</summary>
        public float High(float wide, float side)
        {
            float room = wide - 2 * Sides - Space - side - 3, line = Look.Letters.GetHeight(Letters);
            float about = Look.Tall(_about, room, Letters), lines = Mathf.Round(about / line);
            return Mathf.Max(side, Look.Strong.GetHeight(20) + about - lines + 1 + line) + 2;
        }

        public void Fit(float high, float side, float above)
        {
            (_field.CustomMinimumSize, _picture.CustomMinimumSize) = (new Vector2(100, high), Vector2.One * Mathf.Min(side, high - 2 * Least - 2));
            StyleBox style = _field.GetThemeStylebox("panel");
            (style.ContentMarginTop, style.ContentMarginBottom) = (above, above);
        }
    }

    /// <summary>How far a medal is.</summary>
    private sealed partial class Way(float share) : Control
    {
        public override void _Ready() => MouseFilter = MouseFilterEnum.Ignore;

        public override void _Draw()
        {
            Look.Turn(this);
            var box = new Rect2(0, Mathf.Floor(Size.Y / 2) - 5, Size.X, 10);
            Look.Bar(this, box, share, Menu.Gold);
            DrawRect(box, new Color(0.55f, 0.75f, 0.84f, 0.30f), false, 1);
        }
    }

    // What the small wave means, and below it the one thing that is most worth knowing.
    private static void AddMedalNotes(HBoxContainer foot, RecordBook book)
    {
        VBoxContainer notes = Menu.Column(foot, 0, true);
        notes.SizeFlagsVertical = SizeFlags.ShrinkCenter;
        HBoxContainer tide = Menu.Row(notes, 8);
        Menu.Sign(tide, "wave", 22, Menu.Sea).SizeFlagsVertical = SizeFlags.ShrinkCenter;
        Menu.Words(tide, T("Medals with this sign need a tide."), 18, Soft);
        bool trouble = book.Trouble != "", off = Settings.Recording == Recording.Off;
        string more = trouble ? Records.Trouble : off ? NotSaved : "";
        if (more == "") return;
        HBoxContainer line = Menu.Row(notes, 8);
        if (trouble || off) Menu.Sign(line, "warning", 22, Menu.Gold).SizeFlagsVertical = SizeFlags.ShrinkCenter;
        else line.AddChild(new Control { CustomMinimumSize = new Vector2(22, 0), MouseFilter = MouseFilterEnum.Ignore });
        Label words = Cut(Menu.Words(line, more, 18, trouble || off ? new Color("ffdf9e") : Soft));
        words.Name = trouble ? "Trouble" : "Counts"; // no text
    }

    // ---- Nothing yet ----

    private void AddNothing(VBoxContainer into)
    {
        var centre = new CenterContainer { SizeFlagsVertical = SizeFlags.ExpandFill, MouseFilter = MouseFilterEnum.Ignore };
        into.AddChild(centre);
        VBoxContainer panel = Menu.Panel(centre, _tight ? 12 : 16, 860, sides: 48, above: 36);
        HBoxContainer head = Menu.Row(panel, 24);
        head.AddChild(new Emblem { CustomMinimumSize = new Vector2(104, 104) });
        VBoxContainer words = Menu.Column(head, 2, true);
        words.SizeFlagsVertical = SizeFlags.ShrinkCenter;
        bool unread = Records.Book.Unread;
        Menu.Heading(words, unread ? T("Not readable now") : T("No matches yet"), 46);
        Menu.Words(words, unread ? T("Your matches are still in the file. Close other programs that use it.") : Settings.Recording == Recording.Off ? NotSaved : T("Finish a match first."), 20, Menu.Gold, Look.Strong);
        Menu.Line(panel);
        Will("flag", T("Your matches"), T("Won and lost, by country, level, map and kind of match"));
        Will("best", T("Your best"), T("The fastest win, the longest match, the most wins in a row"));
        Will("drowns", T("The sea"), T("How many units it took from you, and how many from your enemies"));
        Will("door", T("What does not count"), T("A match that you leave before its end"));
        Menu.Line(panel);
        Menu.Key(panel, T("Play"), () => Play?.Invoke(), 330, 64, Menu.Kind.Main, 34).SizeFlagsHorizontal = SizeFlags.ShrinkCenter;

        void Will(string icon, string name, string about)
        {
            HBoxContainer row = Menu.Row(panel, 16);
            Menu.Sign(row, icon, 28, Menu.Sea);
            Menu.Tag(row, name, Menu.Ink, 21).CustomMinimumSize = new Vector2(186, 0);
            Menu.Words(row, about, 19, Soft);
        }
    }

    // ---- The large numbers ----

    private const int NumberHigh = 54;

    private void AddTiles(VBoxContainer into, Tally tally)
    {
        VBoxContainer panel = Menu.Panel(into, 0, 0, false, 24, _tight ? 12 : 18);
        HBoxContainer row = Menu.Row(panel, _tight ? 14 : 20);
        Sum all = tally.All;
        int neither = all.Matches - all.Won - all.Lost;
        VBoxContainer tile = Tile("flag", T("Matches"), $"{all.Matches:N0}");
        tile.AddChild(new Share(all) { CustomMinimumSize = new Vector2(0, 18) });
        HBoxContainer results = Menu.Row(tile, 8);
        Menu.Words(results, P(all.Won, $"{all.Won:N0} won", $"{all.Won:N0} won"), 18, Won, Look.Strong).SizeFlagsHorizontal = SizeFlags.ExpandFill;
        if (neither > 0) Menu.Words(results, P(neither, $"{neither:N0} other", $"{neither:N0} other"), 18, Soft).SizeFlagsHorizontal = SizeFlags.ExpandFill;
        Menu.Words(results, P(all.Lost, $"{all.Lost:N0} lost", $"{all.Lost:N0} lost", "matches"), 18, Lost, Look.Strong);

        tile = Tile("best", T("Share of wins"), all.Won + all.Lost == 0 ? "–" : $"{all.Percent}%");
        Line(tile, T($"Wins in a row now: {tally.Row:N0}"));
        Line(tile, T($"Most in a row: {tally.LongestRow:N0}"));

        tile = Tile("faster", T("Fastest win"), all.Fastest == null ? "–" : Records.Time(all.Fastest.Seconds));
        Where(tile, all.Fastest, all.Won == 0 ? T("You have not won yet") : T("No victory counts for it yet"));

        tile = Tile("clock", T("Longest match"), Records.Time(all.Longest!.Seconds));
        Where(tile, all.Longest, "");

        tile = Tile("drowns", T("Lost to the sea"), $"{all.LostToSea:N0}");
        Line(tile, P((int)Math.Min(all.LostToSea, int.MaxValue), $"unit of yours", $"units of yours"));
        Line(tile, P((int)Math.Min(all.TheirsToSea, int.MaxValue), $"and {all.TheirsToSea:N0} of your enemies", $"and {all.TheirsToSea:N0} of your enemies"));

        Sum? most = tally.Favourite == null ? null : tally.Countries[tally.Favourite];
        tile = Tile("flag", T("Favourite country"), "");
        HBoxContainer flag = Menu.Row(tile, 12);
        flag.CustomMinimumSize = new Vector2(0, NumberHigh);
        flag.AddChild(new Sign(0, tally.Favourite ?? "") { CustomMinimumSize = new Vector2(66, 42) });
        Label name = Cut(Menu.Heading(flag, NameOf(0, tally.Favourite ?? ""), 26));
        name.VerticalAlignment = VerticalAlignment.Center;
        Line(tile, most == null ? "" : Menu.Facts(P(most.Matches, $"{most.Matches:N0} match", $"{most.Matches:N0} matches"), P(most.Won, $"{most.Won:N0} won", $"{most.Won:N0} won")));
        Line(tile, most == null ? "" : T($"Last played {Records.ShortDay(most.Last!.Ended)}"));

        VBoxContainer Tile(string icon, string name, string number)
        {
            if (row.GetChildCount() > 0) row.AddChild(new ColorRect { Color = new Color(0.55f, 0.75f, 0.84f, 0.16f), CustomMinimumSize = new Vector2(2, 0), MouseFilter = MouseFilterEnum.Ignore });
            VBoxContainer tile = Menu.Column(row, 0, true);
            tile.CustomMinimumSize = new Vector2(100, 0); // all six are equally wide, whatever they say
            HBoxContainer head = Menu.Row(tile, 8);
            Menu.Sign(head, icon, 20, Menu.Sea);
            Cut(Menu.Tag(head, name, Menu.Gold, 19));
            if (number != "") Cut(Menu.Words(tile, number, 44, Menu.Ink, Look.Title)).CustomMinimumSize = new Vector2(0, NumberHigh);
            return tile;
        }

        static void Line(VBoxContainer into, string text) => Cut(Menu.Words(into, text, 18, Soft)).CustomMinimumSize = new Vector2(0, 23);

        static void Where(VBoxContainer into, PlayedMatch? match, string none)
        {
            Line(into, match == null ? none : NameOf(2, match.Map));
            Line(into, match == null ? "" : Menu.Facts(NameOf(1, match.Level), Shown(NameOf(3, match.Kind)).ToLower()));
        }
    }

    // ---- The table ----

    private void AddTable(HBoxContainer into, Tally tally)
    {
        VBoxContainer panel = Menu.Panel(into, _tight ? 7 : 12, 0, true, 24, _tight ? 14 : 22);
        Menu.Choice(panel, Groups, _group, n => { _group = n; Fill(); });
        _table = Menu.Column(panel, 4);
        _table.SizeFlagsVertical = SizeFlags.ExpandFill;
        _table.Resized += () => _fit();
        Fill();

        void Fill()
        {
            foreach (Node old in _table.GetChildren()) { _table.RemoveChild(old); old.QueueFree(); }
            IReadOnlyDictionary<string, Sum> sums = _group switch { 0 => tally.Countries, 1 => tally.Levels, 2 => tally.Maps, _ => tally.Kinds };
            string[] keys = [.. KeysOf(_group), .. sums.Keys.Except(KeysOf(_group)).OrderByDescending(k => sums[k].Matches).ThenBy(k => k, StringComparer.Ordinal).Take(40)];
            // Ten countries are many: those that were played come first.
            if (_group == 0) keys = [.. keys.OrderByDescending(k => sums.TryGetValue(k, out Sum? sum) ? sum.Matches : 0)];
            var edge = new MarginContainer { MouseFilter = MouseFilterEnum.Ignore };
            edge.AddThemeConstantOverride("margin_left", 12);
            edge.AddThemeConstantOverride("margin_right", 12);
            _table.AddChild(edge);
            HBoxContainer head = Menu.Row(edge, Gap);
            Label first = Menu.Tag(head, _group switch { 0 => T("Country"), 1 => T("Level"), 2 => T("Map"), _ => T("Kind") }, size: 18);
            first.SizeFlagsHorizontal = SizeFlags.ExpandFill;
            foreach ((string name, int wide) in (ReadOnlySpan<(string, int)>)[(T("Played"), Small), (T("Won"), Small), (T("Lost"), Small), (T("Share of wins"), Before + Bar + 2 * Gap + Part), (T("Fastest win"), Long), (T("Longest"), Long)])
                Right(Menu.Tag(head, name, size: 18), wide);
            var pictures = new List<(Control Row, Sign Picture, Label? About)>();
            (ScrollContainer scroll, VBoxContainer list) = Scroll(_table, 5);
            foreach (string key in keys) pictures.Add(AddRow(list, key, sums.GetValueOrDefault(key)));
            var course = new Balance(Records.Book.Matches) { SizeFlagsVertical = SizeFlags.ExpandFill };
            _table.AddChild(course);
            _fit = Fit;
            scroll.GetVScrollBar().VisibilityChanged += () => edge.AddThemeConstantOverride("margin_right", 12 + (scroll.GetVScrollBar().Visible ? 10 : 0));
            Fit();

            void Fit()
            {
                // Few rows are higher and have larger pictures. What is left then shows how the wins and losses came.
                const float usual = 96;
                float room = _table.Size.Y - edge.GetCombinedMinimumSize().Y - 4, rows = keys.Length * (usual + 5), rest = room - rows;
                course.Visible = rest >= 190 && Records.Book.Matches.Count > 1;
                (scroll.SizeFlagsStretchRatio, course.SizeFlagsStretchRatio) = (Mathf.Max(1, rows), Mathf.Max(1, rest));
                // Only whole rows are seen, also when there are more than fit.
                float shown = Mathf.Min(keys.Length, Mathf.Max(1, Mathf.Floor((room + 5) / (_tight ? 43 : 49))));
                float high = course.Visible ? usual : Mathf.Min(140, Mathf.Floor((room + 5) / shown) - 5);
                foreach ((Control row, Sign picture, Label? about) in pictures)
                {
                    row.CustomMinimumSize = new Vector2(0, high);
                    float side = Mathf.Min(high - 12, 84);
                    picture.CustomMinimumSize = new Vector2(Mathf.Min(Mathf.Round(side * 1.6f), _tight ? 74 : 118), side);
                    if (about != null) about.Visible = high >= 62;
                }
            }
        }
    }

    // The widths of the columns. The name takes the rest.
    private int Gap => _tight ? 8 : 12;
    private int Small => _tight ? 60 : 68;
    private int Bar => _tight ? 72 : 146;
    private int Part => 52;
    private int Before => _tight ? 6 : 14; // so that the bar does not touch the number
    private int Long => _tight ? 98 : 112;

    private (Control Row, Sign Picture, Label? About) AddRow(VBoxContainer into, string key, Sum? sum)
    {
        PanelContainer field = Menu.Field(into, 11, 2);
        HBoxContainer row = Menu.Row(field, Gap);
        var picture = new Sign(_group, key);
        row.AddChild(picture);
        VBoxContainer words = Menu.Column(row, 0, true);
        words.SizeFlagsVertical = SizeFlags.ShrinkCenter;
        Cut(Menu.Words(words, NameOf(_group, key), 20, sum == null ? new Color(Menu.Quiet, 0.75f) : Menu.Ink, Look.Strong));
        if (sum == null)
        {
            picture.Modulate = new Color(1, 1, 1, 0.45f);
            Menu.Words(row, T("not played yet"), 18, new Color(Menu.Quiet, 0.75f));
            return (field, picture, null);
        }
        Label about = Cut(Menu.Words(words, T($"Last {Records.ShortDay(sum.Last!.Ended)}"), 18, Soft));
        Right(Menu.Words(row, $"{sum.Matches:N0}", 20), Small);
        Right(Menu.Words(row, $"{sum.Won:N0}", 20, sum.Won > 0 ? Won : Menu.Quiet), Small);
        Right(Menu.Words(row, $"{sum.Lost:N0}", 20, sum.Lost > 0 ? Lost : Menu.Quiet), Small);
        row.AddChild(new Control { CustomMinimumSize = new Vector2(Before, 0), MouseFilter = MouseFilterEnum.Ignore });
        row.AddChild(new Share(sum) { CustomMinimumSize = new Vector2(Bar, 12) });
        Right(Menu.Words(row, sum.Won + sum.Lost == 0 ? "–" : $"{sum.Percent}%", 20, Menu.Ink, Look.Strong), Part);
        Right(Menu.Words(row, sum.Fastest == null ? "–" : Records.Time(sum.Fastest.Seconds), 20, sum.Fastest == null ? Menu.Quiet : Menu.Gold, Look.Strong), Long);
        Right(Menu.Words(row, Records.Time(sum.Longest!.Seconds), 20), Long);
        return (field, picture, about);
    }

    private static string[] KeysOf(int group) => group switch
    {
        0 => [.. Nation.All.Select(n => n.Id)],
        1 => Enum.GetNames<BotLevel>(),
        2 => [.. MatchChoice.Maps.Select(m => m.Title)],
        _ => [nameof(MatchMode.Bases), nameof(MatchMode.Vents), PlayedMatch.Survival],
    };

    /// <summary>The name of a country, level, map or kind of match. What this version does not know is named as it is saved.</summary>
    internal static string NameOf(int group, string key) => (group, key) switch
    {
        (0, "") => T("No country"),
        (0, _) => Nation.Find(key)?.Name ?? CultureInfo.InvariantCulture.TextInfo.ToTitleCase(key.Replace('-', ' ')),
        (1, "") => T("No computer"),
        (2, "") => T("No name"),
        (3, nameof(MatchMode.Bases)) => T("With bases"),
        (3, nameof(MatchMode.Vents)) => T("Vents only"),
        _ => key,
    };

    // ---- The last matches ----

    private void AddLast(HBoxContainer into, IReadOnlyList<PlayedMatch> matches)
    {
        VBoxContainer panel = Menu.Panel(into, _tight ? 7 : 12, _tight ? 560 : 640, false, 24, _tight ? 14 : 22);
        HBoxContainer head = Menu.Row(panel, 14);
        head.CustomMinimumSize = new Vector2(0, 40);
        Menu.Heading(head, T("Last matches"), 28, Menu.Gold).SizeFlagsHorizontal = SizeFlags.ExpandFill;
        if (matches.Count > MostShown) Menu.Words(head, T($"The newest {MostShown} of {matches.Count:N0}"), 18, Soft);
        (ScrollContainer scroll, VBoxContainer list) = Scroll(panel, 5);
        // The rows are as high as it takes to show whole ones.
        scroll.Resized += () =>
        {
            float least = _tight ? 59 : 62, room = scroll.Size.Y + 5;
            foreach (Control row in list.GetChildren().OfType<Control>()) row.CustomMinimumSize = new Vector2(0, Mathf.Floor(room / Math.Max(1, Mathf.Floor(room / (least + 5)))) - 5);
        };
        foreach (PlayedMatch match in matches.OrderByDescending(m => m.Ended).Take(MostShown))
        {
            PanelContainer field = Menu.Field(list, 11, 3);
            HBoxContainer row = Menu.Row(field, _tight ? 9 : 12);
            Vector2 flag = _tight ? new(46, 30) : new(54, 36);
            Menu.Tag(row, match.Won ? T("Won") : match.Lost ? T("Lost") : T("Done"), match.Won ? Won : match.Lost ? Lost : Soft, 22).CustomMinimumSize = new Vector2(44, 0);
            PlayedPlace? enemy = match.Enemies.FirstOrDefault();
            row.AddChild(new Sign(0, match.Own.Country ?? "") { CustomMinimumSize = flag });
            if (enemy != null) row.AddChild(new Sign(0, enemy.Country ?? "") { CustomMinimumSize = flag });
            VBoxContainer words = Menu.Column(row, 0, true);
            words.SizeFlagsVertical = SizeFlags.ShrinkCenter;
            int friends = match.Players.Length - match.Enemies.Count() - 1, others = match.Enemies.Count() - 1;
            Cut(Menu.Words(words, enemy == null ? Side(match.Own, friends) : Language.IsEnglish ? T($"{Side(match.Own, friends)} vs {Side(enemy, others)}") : T($"Against {Side(enemy, others)}"), 19, Menu.Ink, Look.Strong));
            Cut(Menu.Words(words, Menu.Facts(match.Kind == PlayedMatch.Survival ? P(match.Waves ?? 0, $"{match.Waves} wave", $"{match.Waves} waves") : match.Players.Length > 2 ? match.Sides : "", NameOf(2, match.Map), NameOf(1, match.Level)), 18, Soft));
            VBoxContainer when = Menu.Column(row, 0);
            when.SizeFlagsVertical = SizeFlags.ShrinkCenter;
            Right(Menu.Words(when, Records.Time(match.Seconds), 19, Menu.Ink, Look.Strong), 104);
            Right(Menu.Words(when, Records.Moment(match.Ended), 18, Soft), 104);
        }

        static string Side(PlayedPlace place, int more) => NameOf(0, place.Country ?? "") is var name && more > 0 ? P(more, $"{name} and {more} more", $"{name} and {more} more") : Shown(name);
    }

    // ---- The question ----

    /// <summary>Nothing is deleted without this question.</summary>
    public void Ask()
    {
        if (_question != null || _medals || Records.Book.Matches.Count == 0) return;
        Sum all = Records.Book.Tally.All;
        int medals = Records.Book.Medals.Count(m => m.Won != null);
        (_question, VBoxContainer body) = Menu.Question(this, T("Delete the record?"), 760, Keep);
        string gone = Menu.Facts(P(all.Matches, $"{all.Matches:N0} match", $"{all.Matches:N0} matches"), P(all.Won, $"{all.Won:N0} win", $"{all.Won:N0} wins"), medals == 0 ? "" : P(medals, $"{medals:N0} medal", $"{medals:N0} medals"));
        Menu.Words(body, T($"{gone} and all best times will be gone for ever."), 21, wrap: Language.IsEnglish ? 0 : 690);
        Menu.Line(body);
        HBoxContainer row = Menu.Row(body, 14);
        Menu.Key(row, T("Delete"), Delete, 280, 58, Menu.Kind.Danger, 24);
        Menu.Gap(row);
        Menu.Key(row, T("Keep it"), Keep, 280, 58, Menu.Kind.Main, 24, "check");
    }

    private void Keep()
    {
        _question?.QueueFree();
        _question = null;
    }

    // What went wrong stands at the foot of the page.
    private void Delete()
    {
        Records.Book.Delete();
        Keep();
        Callable.From(Build).CallDeferred();
    }

    // Esc closes the question first, then the page.
    public override void _Input(InputEvent input)
    {
        if (input is not InputEventKey { Pressed: true, Echo: false, PhysicalKeycode: Key.Escape or Key.Delete } key) return;
        if (key.PhysicalKeycode == Key.Escape && _question == null) return;
        GetViewport().SetInputAsHandled();
        if (key.PhysicalKeycode == Key.Delete) Ask(); else Keep();
    }

    // ---- Building blocks ----

    /// <summary>Words that end in dots when there is no room for all of them.</summary>
    internal static Label Cut(Label label)
    {
        (label.SizeFlagsHorizontal, label.ClipText, label.TextOverrunBehavior) = (SizeFlags.ExpandFill, true, TextServer.OverrunBehavior.TrimEllipsis);
        return label;
    }

    internal static void Right(Label label, int wide) => (label.HorizontalAlignment, label.CustomMinimumSize) = (HorizontalAlignment.Right, new Vector2(wide, 0));

    internal static (ScrollContainer Scroll, VBoxContainer List) Scroll(VBoxContainer into, int gap)
    {
        var scroll = new ScrollContainer { SizeFlagsVertical = SizeFlags.ExpandFill, HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled, FocusMode = FocusModeEnum.None };
        into.AddChild(scroll);
        VBoxContainer list = Menu.Column(scroll, gap, true);
        return (scroll, list);
    }

    /// <summary>Won and lost in one bar.</summary>
    private sealed partial class Share(Sum sum) : Control
    {
        public override void _Ready() => MouseFilter = MouseFilterEnum.Ignore;

        public override void _Draw()
        {
            Look.Turn(this);
            var box = new Rect2(0, Mathf.Floor(Size.Y / 2) - 5, Size.X, 10);
            DrawRect(box, new Color(1, 1, 1, 0.08f));
            int decided = sum.Won + sum.Lost;
            if (decided == 0) return;
            float wide = Mathf.Round(box.Size.X * sum.Won / decided);
            DrawRect(new Rect2(box.Position, wide, 10), new Color("3fa56c"));
            DrawRect(new Rect2(wide, box.Position.Y, box.Size.X - wide, 10), new Color("8f3f35"));
            if (wide > 0 && wide < box.Size.X) DrawRect(new Rect2(wide - 1, box.Position.Y - 2, 2, 14), Menu.Ink);
        }
    }

    /// <summary>Wins minus losses after every match, from the first to the last.</summary>
    private sealed partial class Balance : Control
    {
        private const int Points = 200; // no screen shows more
        private readonly int[] _lead;
        private readonly string _from, _to;

        public Balance(IReadOnlyList<PlayedMatch> matches)
        {
            PlayedMatch[] played = [.. matches.OrderBy(m => m.Ended)];
            var all = new List<int> { 0 };
            foreach (PlayedMatch match in played) all.Add(all[^1] + (match.Won ? 1 : match.Lost ? -1 : 0));
            _lead = all.Count <= Points ? [.. all] : [.. Enumerable.Range(0, Points).Select(n => all[(int)((long)n * (all.Count - 1) / (Points - 1))])];
            (_from, _to) = (Records.Day(played[0].Ended), Records.Day(played[^1].Ended));
        }

        public override void _Ready() => MouseFilter = MouseFilterEnum.Ignore;

        public override void _Draw()
        {
            Look.Turn(this);
            const float head = 40, foot = 26;
            if (Size.Y < head + foot + 40) return;
            Look.Plain(this, new Vector2(12, 28), T("HOW IT WENT"), 20, Menu.Gold, font: Look.Title);
            Look.Plain(this, new Vector2(12 + Look.Wide(T("HOW IT WENT"), 20, Look.Title) + 14, 28), T("Wins minus losses"), 18, Soft);
            var box = new Rect2(0, head, Size.X, Size.Y - head - foot);
            DrawRect(box, new Color(0, 0, 0, 0.30f));
            float most = Math.Max(1, _lead.Max()), least = Math.Min(0, _lead.Min()), part = (box.Size.Y - 28) / (most - least);
            float Height(float lead) => box.Position.Y + 14 + (most - lead) * part;
            Vector2[] line = [.. _lead.Select((lead, n) => new Vector2(22 + (box.Size.X - 86) * n / (_lead.Length - 1), Height(lead)))];
            // Green above the middle and red below it, each step for itself.
            for (int n = 1; n < line.Length; n++)
            {
                float middle = (_lead[n - 1] + _lead[n]) / 2f, top = Height(middle), zero = Height(0);
                DrawRect(new Rect2(line[n - 1].X, Mathf.Min(top, zero), line[n].X - line[n - 1].X, Mathf.Abs(zero - top)), new Color(middle >= 0 ? "3fa56c" : "c4604f", 0.20f));
            }
            DrawRect(new Rect2(0, Mathf.Floor(Height(0)), box.Size.X, 1), new Color(1, 1, 1, 0.35f));
            Look.Plain(this, new Vector2(6, Mathf.Clamp(Height(0) - 5, box.Position.Y + 18, box.End.Y - 5)), "0", 17, Soft);
            DrawPolyline(line, new Color(Menu.Dark, 0.8f), 6, true);
            DrawPolyline(line, Menu.Sea, 3, true);
            DrawCircle(line[^1], 6, Menu.Dark, true, -1, true);
            DrawCircle(line[^1], 4.5f, Menu.Gold, true, -1, true);
            Look.Plain(this, new Vector2(box.End.X - 10, Mathf.Clamp(line[^1].Y + 8, box.Position.Y + 24, box.End.Y - 8)), $"{_lead[^1]:+#,0;-#,0;0}", 24, _lead[^1] < 0 ? Lost : _lead[^1] > 0 ? Won : Menu.Ink, HorizontalAlignment.Right, Look.Title);
            DrawRect(box, new Color(0.55f, 0.75f, 0.84f, 0.3f), false, 1);
            Look.Plain(this, new Vector2(2, Size.Y - 6), _from, 17, Soft);
            Look.Plain(this, new Vector2(Size.X - 2, Size.Y - 6), _to, 17, Soft, HorizontalAlignment.Right);
        }
    }

    /// <summary>The picture of a row: a flag, bars for a level, the shore of a map, a sign for a kind of match.</summary>
    private sealed partial class Sign(int group, string key) : Control
    {
        private Texture2D? _picture;

        public override void _Ready()
        {
            (MouseFilter, TextureFilter, SizeFlagsVertical) = (MouseFilterEnum.Ignore, TextureFilterEnum.LinearWithMipmaps, SizeFlags.ShrinkCenter);
            if (group == 0) _picture = Nation.Find(key)?.Flag;
            if (group == 2 && MatchChoice.Maps.FirstOrDefault(m => m.Title == key) is { } plan) _picture = ImageTexture.CreateFromImage(MapCard.Paint(plan.Id, 1.2f));
        }

        public override void _Draw()
        {
            var box = new Rect2(Vector2.Zero, Size);
            if (group == 0 && _picture != null) { SetupScreen.DrawFlag(this, _picture, box); return; }
            DrawRect(box, new Color(0.006f, 0.022f, 0.034f));
            if (_picture != null)
            {
                Vector2 size = _picture.GetSize();
                float high = size.X * Size.Y / Size.X;
                DrawTextureRectRegion(_picture, box, new Rect2(0, (size.Y - high) / 2, size.X, high));
            }
            else if (group == 1 && PlayedMatch.Rank(key) >= 0)
            {
                // One bar for Easy, four for Admiral.
                int rank = PlayedMatch.Rank(key), most = Enum.GetValues<BotLevel>().Length;
                float wide = Size.Y * 0.16f, start = (Size.X - wide * (most * 1.5f - 0.5f)) / 2, foot = Size.Y * 0.82f;
                for (int n = 0; n < most; n++)
                {
                    float high = Size.Y * (0.22f + 0.14f * n);
                    DrawRect(new Rect2(start + n * wide * 1.5f, foot - high, wide, high), n <= rank ? Menu.Gold : new Color(1, 1, 1, 0.13f));
                }
            }
            else Look.Icon(this, group switch { 0 => "flag", 1 => "person", 2 => "wave", _ => key == nameof(MatchMode.Bases) ? "base" : key == nameof(MatchMode.Vents) ? "vent" : key == PlayedMatch.Survival ? "shield" : "attack" }, box.GetCenter(), Size.Y * 0.68f, Menu.Sea);
            DrawRect(box, new Color(0.55f, 0.75f, 0.84f, 0.35f), false, 1);
        }
    }
}
