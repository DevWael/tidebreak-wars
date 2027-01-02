using System.Globalization;
using Godot;
using TidebreakWars.Record;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

/// <summary>Your record: what all finished matches come to, and below it a table by country, level, coast or kind of match, or the last matches. Or the medals.</summary>
/// <param name="medals">It shows the medals.</param>
public sealed partial class RecordScreen(bool medals = false) : Control
{
    public event Action? Closed, Play;
    public event Action<Kept>? Page;

    /// <summary>More are saved, but nobody reads further back, and each one costs time to show.</summary>
    private const int MostShown = 50;
    private static readonly string NotSaved = N("Your record is off. Switch it on in Settings.");
    private static readonly string[] Groups = [N("Countries"), N("Levels"), N("Coasts"), N("Kinds of match"), N("Last matches")];
    private const int Newest = 4; // the last of these pages
    /// <summary>In the order of <see cref="MedalRank"/>.</summary>
    internal static readonly string[] RankNames = [N("Bronze"), N("Silver"), N("Gold"), N("Pearl")];

    // Everything must fit when text and panels are at their largest: 1600 x 900 of these units.
    private bool _tight;
    private int _group;
    private Control? _question;
    private VBoxContainer _table = null!;
    private Action _fit = () => { };

    /// <summary>Whose matches these are, and whose medals.</summary>
    private static void Owner(HBoxContainer head)
    {
        head.AddChild(new Control { CustomMinimumSize = new Vector2(12, 0), MouseFilter = MouseFilterEnum.Ignore });
        Crest.Write(head, Identity.Called, Kit.Page, Kit.Rest, Identity.Colour, 44);
    }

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
        (Control root, VBoxContainer body) = Menu.Screen(empty && !medals ? "home" : "above", T("Your matches"), dark: empty && !medals ? KeptPages.Bright : 0.58f);
        AddChild(root);
        if (!Identity.IsNobody) Owner(body.GetChild<HBoxContainer>(0));
        KeptPages.Keys(body, medals ? Kept.Medals : Kept.Record, page => Page?.Invoke(page));
        if (medals) AddMedals(body, book);
        else if (empty) AddNothing(body);
        else
        {
            AddTiles(body, tally);
            AddTable(body, tally, book.Matches);
        }
        SlabFoot steel = SlabFoot.Under(body, () => Closed?.Invoke());
        HBoxContainer foot = steel.Keys;
        if (medals) { AddMedalNotes(foot, book); return; }
        // What went wrong with the file, or that nothing is saved.
        bool trouble = book.Trouble != "", off = Settings.Recording == Recording.Off;
        HBoxContainer line = Menu.Row(foot, 12);
        (line.SizeFlagsHorizontal, line.Alignment) = (SizeFlags.ExpandFill, trouble ? BoxContainer.AlignmentMode.Begin : BoxContainer.AlignmentMode.Center);
        if (trouble) Menu.Sign(line, "warning", 26, Kit.Warning);
        if (trouble || !empty)
        {
            Label words = Menu.Words(line, trouble ? Records.Trouble : off ? NotSaved : "", 18, trouble ? Kit.Warning : Kit.Quiet, wrap: 200);
            (words.Name, words.SizeFlagsHorizontal, words.VerticalAlignment) = (trouble ? "Trouble" : "Counts", SizeFlags.ExpandFill, VerticalAlignment.Center); // no text
        }
        if (empty) { steel.Begin(T("Play"), () => Play?.Invoke()); return; }
        steel.Small(T("Delete the record"), "lost", Ask, ends: true);
        if (asked) Ask();
    }

    // ---- The medals ----

    /// <summary>A column for each rank, each medal with its name, and below them what there is to say about one of them.</summary>
    private void AddMedals(VBoxContainer into, RecordBook book)
    {
        VBoxContainer panel = Menu.Panel(into, _tight ? 4 : 10, 0, false, _tight ? 14 : 22, _tight ? 10 : 18);
        panel.GetParent<Control>().SizeFlagsVertical = SizeFlags.ExpandFill;
        HBoxContainer columns = Menu.Row(panel, _tight ? 16 : 28);
        columns.SizeFlagsVertical = SizeFlags.ExpandFill;
        MedalState chosen = book.Medals.Where(m => m.Won != null).MaxBy(m => m.Won!.Ended) ?? book.Medals[0];
        VBoxContainer about = Menu.Panel(into, 0, 0, false, _tight ? 20 : 28, _tight ? 10 : 14);
        about.CustomMinimumSize = new Vector2(0, _tight ? 62 : 68);
        var group = new ButtonGroup();
        foreach (MedalRank rank in Enum.GetValues<MedalRank>())
        {
            VBoxContainer column = Menu.Column(columns, _tight ? 2 : 6, true);
            Label name = Menu.Heading(column, RankNames[(int)rank], Kit.Title, MedalArt.Light(rank));
            name.HorizontalAlignment = HorizontalAlignment.Center;
            var grid = new GridContainer { Columns = 2, SizeFlagsVertical = SizeFlags.ExpandFill, MouseFilter = MouseFilterEnum.Ignore };
            foreach (string gap in (ReadOnlySpan<string>)["h_separation", "v_separation"]) grid.AddThemeConstantOverride(gap, _tight ? 4 : 8);
            column.AddChild(grid);
            foreach (MedalState state in book.Medals.Where(m => m.Medal.Rank == rank))
            {
                var key = new MedalKey(state) { ToggleMode = true, ButtonGroup = group, ButtonPressed = state == chosen, Name = "Medal" }; // no text
                key.Pressed += () => Tell(chosen = state);
                key.MouseEntered += () => Tell(state);
                key.MouseExited += () => Tell(chosen);
                grid.AddChild(key);
            }
        }
        Tell(chosen);

        void Tell(MedalState state)
        {
            foreach (Node old in about.GetChildren()) { about.RemoveChild(old); old.QueueFree(); }
            HBoxContainer row = Menu.Row(about, 20);
            row.SizeFlagsVertical = SizeFlags.ExpandFill;
            if (state.Medal.Tide) Menu.Sign(row, "wave", 30, Kit.Quiet); // no text
            Label words = Menu.Words(row, state.Medal.About, Kit.Text, Kit.Rest, Look.Strong, 200);
            (words.SizeFlagsHorizontal, words.VerticalAlignment) = (SizeFlags.ExpandFill, VerticalAlignment.Center);
            if (state.Won is { } match)
            {
                Menu.Sign(row, "check", 26, Kit.Ally); // no text
                Menu.Words(row, Menu.Facts(Records.ShortDay(match.Ended), NameOf(2, match.Map)), Kit.Text, Kit.Ally);
                row.AddChild(new Sign(0, match.Own.Country ?? "") { CustomMinimumSize = new Vector2(48, 31) });
            }
            else if (state.Medal.Goal > 1) Menu.Words(row, Far(state), Kit.Text, state.Progress > 0 ? Kit.Rest : Kit.Quiet);
            else if (state.Near is { } near) Menu.Words(row, T($"Closest: {Records.Told(near)}"), Kit.Text, Kit.Rest);
        }
    }

    /// <summary>What a medal says about how far it is.</summary>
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

    /// <summary>One medal, large, with its name, and with a thin bar when it is on its way.</summary>
    private sealed partial class MedalKey(MedalState state) : Button
    {
        public override void _Ready()
        {
            bool won = state.Won != null;
            Color light = MedalArt.Light(state.Medal.Rank);
            (FocusMode, MouseDefaultCursorShape) = (FocusModeEnum.None, CursorShape.PointingHand);
            (SizeFlagsHorizontal, SizeFlagsVertical, CustomMinimumSize) = (SizeFlags.ExpandFill, SizeFlags.ExpandFill, new Vector2(100, 100));
            foreach (string way in (ReadOnlySpan<string>)["normal", "hover", "pressed", "hover_pressed"]) // no text
            {
                var ground = new StyleBoxFlat { BgColor = way == "normal" ? Colors.Transparent : new Color(0.55f, 0.78f, 0.90f, 0.10f), BorderColor = way.EndsWith("pressed") ? Kit.Chosen : Colors.Transparent }; // no text
                ground.SetBorderWidthAll(2);
                ground.SetCornerRadiusAll(4);
                AddThemeStyleboxOverride(way, ground);
            }
            Pressed += Main.Click;
            var all = new VBoxContainer { MouseFilter = MouseFilterEnum.Ignore };
            all.AddThemeConstantOverride("separation", 4); // no text
            AddChild(all);
            all.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect, LayoutPresetMode.Minsize, 6);
            all.AddChild(new MedalPicture(state.Medal, won) { SizeFlagsVertical = SizeFlags.ExpandFill });
            Label name = Cut(Menu.Words(all, state.Medal.Name, Kit.Text, won ? light : Kit.Quiet, Look.Strong));
            name.HorizontalAlignment = HorizontalAlignment.Center;
            name.SetMeta("fitted", true); // no text
            name.Resized += () => name.AddThemeFontSizeOverride("font_size", Menu.Letters(name.Text, Kit.Text, name.Size.X, Look.Strong, true)); // no text
            Control bar = !won && state.Medal.Goal > 1 && state.Progress > 0 ? new Way(state.Progress / (float)state.Medal.Goal) : new Control { MouseFilter = MouseFilterEnum.Ignore };
            (bar.CustomMinimumSize, bar.SizeFlagsHorizontal) = (new Vector2(120, 6), SizeFlags.ShrinkCenter);
            all.AddChild(bar);
        }
    }

    /// <summary>How far a medal is.</summary>
    private sealed partial class Way(float share) : Control
    {
        public override void _Ready() => MouseFilter = MouseFilterEnum.Ignore;

        public override void _Draw()
        {
            Look.Turn(this);
            var box = new Rect2(Vector2.Zero, Size);
            Look.Bar(this, box, share, Kit.Chosen);
            DrawRect(box, new Color(0.55f, 0.75f, 0.84f, 0.30f), false, 1);
        }
    }

    // What is wrong with the record, if anything is.
    private static void AddMedalNotes(HBoxContainer foot, RecordBook book)
    {
        VBoxContainer notes = Menu.Column(foot, 0, true);
        notes.SizeFlagsVertical = SizeFlags.ShrinkCenter;
        bool trouble = book.Trouble != "", off = Settings.Recording == Recording.Off;
        string more = trouble ? Records.Trouble : off ? NotSaved : "";
        if (more == "") return;
        HBoxContainer line = Menu.Row(notes, 8);
        if (trouble || off) Menu.Sign(line, "warning", 22, Kit.Warning).SizeFlagsVertical = SizeFlags.ShrinkCenter;
        else line.AddChild(new Control { CustomMinimumSize = new Vector2(22, 0), MouseFilter = MouseFilterEnum.Ignore });
        Label words = Cut(Menu.Words(line, more, 18, trouble || off ? Kit.Warning : Kit.Quiet));
        words.Name = trouble ? "Trouble" : "Counts"; // no text
    }

    // ---- Nothing yet ----

    private static void AddNothing(VBoxContainer into)
    {
        bool unread = Records.Book.Unread;
        VBoxContainer words = KeptPages.Nothing(into, unread ? T("Not readable now") : T("No matches yet"));
        string why = unread ? T("Your matches are still in the file. Close other programs that use it.") : Settings.Recording == Recording.Off ? NotSaved : "";
        if (why != "") Menu.Words(words, why, Kit.Text, Kit.Rest, Look.Strong);
    }

    // ---- The large numbers ----

    private void AddTiles(VBoxContainer into, Tally tally)
    {
        VBoxContainer panel = Menu.Panel(into, 0, 0, false, 24, _tight ? 12 : 16);
        HBoxContainer row = Menu.Row(panel, 24);
        Sum all = tally.All;
        Tile("best", T("Won", "match"), T($"{all.Won:N0} of {all.Matches:N0}"), ""); // the share stands in the table
        Tile("faster", T("Wins in a row"), $"{tally.Row:N0}", tally.LongestRow > tally.Row ? T($"Most in a row: {tally.LongestRow:N0}") : "");
        Tile("drowns", T("Lost to the sea"), $"{all.LostToSea:N0}", T($"Enemies: {all.TheirsToSea:N0}"));
        Tile("clock", T("Time"), Records.Time(all.Seconds), "");

        void Tile(string icon, string name, string number, string more)
        {
            if (row.GetChildCount() > 0) row.AddChild(new ColorRect { Color = new Color(0.55f, 0.75f, 0.84f, 0.16f), CustomMinimumSize = new Vector2(2, 0), MouseFilter = MouseFilterEnum.Ignore });
            VBoxContainer tile = Menu.Column(row, 0, true);
            tile.CustomMinimumSize = new Vector2(100, 0); // all are equally wide, whatever they say
            HBoxContainer head = Menu.Row(tile, 8);
            Menu.Sign(head, icon, 20, Kit.Quiet);
            Cut(Menu.Tag(head, name, Kit.Quiet, Kit.Small));
            HBoxContainer line = Menu.Row(tile, 16);
            Menu.Words(line, number, Kit.Great, Kit.Rest, Look.Title);
            if (more != "") Cut(Menu.Words(line, more, Kit.Small, Kit.Quiet));
        }
    }

    // ---- The table ----

    private void AddTable(VBoxContainer into, Tally tally, IReadOnlyList<PlayedMatch> matches)
    {
        VBoxContainer panel = Menu.Panel(into, _tight ? 8 : 12, 0, true, 24, _tight ? 12 : 20);
        panel.GetParent<Control>().SizeFlagsVertical = SizeFlags.ExpandFill;
        Menu.Choice(panel, Groups, _group, n => { _group = n; Fill(); }, high: Kit.Low, size: Kit.Text);
        _table = Menu.Column(panel, 4);
        _table.SizeFlagsVertical = SizeFlags.ExpandFill;
        _table.Resized += () => _fit();
        Fill();

        void Fill()
        {
            foreach (Node old in _table.GetChildren()) { _table.RemoveChild(old); old.QueueFree(); }
            _fit = () => { };
            if (_group == Newest) { AddLast(_table, matches); return; }
            IReadOnlyDictionary<string, Sum> sums = _group switch { 0 => tally.Countries, 1 => tally.Levels, 2 => tally.Maps, _ => tally.Kinds };
            // Only what was played. The levels keep their order, of all others the most played come first.
            string[] known = KeysOf(_group), keys = [.. known.Where(sums.ContainsKey), .. sums.Keys.Except(known).OrderByDescending(k => sums[k].Matches).ThenBy(k => k, StringComparer.Ordinal).Take(40)];
            if (_group != 1) keys = [.. keys.OrderByDescending(k => sums[k].Matches)];
            var edge = new MarginContainer { MouseFilter = MouseFilterEnum.Ignore };
            edge.AddThemeConstantOverride("margin_left", 12);
            edge.AddThemeConstantOverride("margin_right", 12);
            _table.AddChild(edge);
            HBoxContainer head = Menu.Row(edge, Gap);
            Label first = Menu.Tag(head, _group switch { 0 => T("Country"), 1 => T("Level"), 2 => T("Coast"), _ => T("Kind") }, Kit.Quiet);
            first.SizeFlagsHorizontal = SizeFlags.ExpandFill;
            foreach ((string name, int wide) in (ReadOnlySpan<(string, int)>)[(T("Played"), Small), (T("Share of wins"), Before + Bar + 2 * Gap + Part), (T("Fastest win"), Long), (T("Longest"), Long)])
                Right(Menu.Tag(head, name, Kit.Quiet), wide);
            var pictures = new List<(Control Row, Sign Picture)>();
            (ScrollContainer scroll, VBoxContainer list) = Scroll(_table, 4);
            foreach (string key in keys) pictures.Add(AddRow(list, key, sums[key]));
            var course = new Balance(Records.Book.Matches) { SizeFlagsVertical = SizeFlags.ExpandFill };
            _table.AddChild(course);
            _fit = Fit;
            scroll.GetVScrollBar().VisibilityChanged += () => edge.AddThemeConstantOverride("margin_right", 12 + (scroll.GetVScrollBar().Visible ? 10 : 0));
            Fit();

            void Fit()
            {
                // Few rows are higher and have larger pictures. What is left then shows how the wins and losses came.
                const float usual = 68;
                float room = _table.Size.Y - edge.GetCombinedMinimumSize().Y - 4, rows = keys.Length * (usual + 4), rest = room - rows;
                course.Visible = rest >= 190 && Records.Book.Matches.Count > 1;
                (scroll.SizeFlagsStretchRatio, course.SizeFlagsStretchRatio) = (Mathf.Max(1, rows), Mathf.Max(1, rest));
                // Only whole rows are seen, also when there are more than fit.
                float shown = Mathf.Min(keys.Length, Mathf.Max(1, Mathf.Floor((room + 4) / 50)));
                float high = course.Visible ? usual : Mathf.Min(84, Mathf.Floor((room + 4) / shown) - 4);
                foreach ((Control row, Sign picture) in pictures)
                {
                    row.CustomMinimumSize = new Vector2(0, high);
                    float side = Mathf.Min(high - 12, 84);
                    picture.CustomMinimumSize = new Vector2(Mathf.Min(Mathf.Round(side * 1.6f), _tight ? 74 : 118), side);
                }
            }
        }
    }

    // The widths of the columns. The name takes the rest.
    private int Gap => _tight ? 8 : 12;
    private int Small => _tight ? 110 : 130;
    private int Bar => _tight ? 300 : 420;
    private int Part => 70;
    private int Before => 32; // so that the bar does not touch the number
    private int Long => _tight ? 150 : 180;

    private (Control Row, Sign Picture) AddRow(VBoxContainer into, string key, Sum sum)
    {
        PanelContainer field = Menu.Field(into, 11, 2);
        HBoxContainer row = Menu.Row(field, Gap);
        var picture = new Sign(_group, key);
        row.AddChild(picture);
        Cut(Menu.Words(row, NameOf(_group, key), Kit.Text, Kit.Rest, Look.Strong));
        Right(Menu.Words(row, $"{sum.Matches:N0}", Kit.Text), Small);
        row.AddChild(new Control { CustomMinimumSize = new Vector2(Before, 0), MouseFilter = MouseFilterEnum.Ignore });
        row.AddChild(new Share(sum) { CustomMinimumSize = new Vector2(Bar, 12) });
        Right(Menu.Words(row, sum.Won + sum.Lost == 0 ? "–" : $"{sum.Percent}%", Kit.Text, Kit.Rest, Look.Strong), Part);
        Right(Menu.Words(row, sum.Fastest == null ? "–" : Records.Time(sum.Fastest.Seconds), Kit.Text, sum.Fastest == null ? Kit.Quiet : Kit.Rest, Look.Strong), Long);
        Right(Menu.Words(row, Records.Time(sum.Longest!.Seconds), Kit.Text), Long);
        return (field, picture);
    }

    private static string[] KeysOf(int group) => group switch
    {
        0 => [.. Nation.All.Select(n => n.Id)],
        1 => Enum.GetNames<BotLevel>(),
        2 => [PlayedMatch.NewCoast, PlayedMatch.OwnCoast, .. MatchChoice.Maps.Select(m => m.Title)],
        _ => [nameof(MatchMode.Bases), PlayedMatch.Harbour, nameof(MatchMode.Vents), PlayedMatch.Survival, PlayedMatch.Isle],
    };

    /// <summary>The name of a country, level, map or kind of match. What this version does not know is named as it is saved.</summary>
    internal static string NameOf(int group, string key) => (group, key) switch
    {
        (0, "") => T("No country"),
        (0, _) => Nation.Find(key)?.Name ?? CultureInfo.InvariantCulture.TextInfo.ToTitleCase(key.Replace('-', ' ')),
        (1, "") => T("No computer"),
        (2, "") => T("No name"),
        (2, PlayedMatch.NewCoast) => T("New coast"),
        (2, PlayedMatch.OwnCoast) => T("Own coast"),
        (3, nameof(MatchMode.Bases)) => T("With bases"),
        (3, nameof(MatchMode.Vents)) => T("Vents only"),
        (3, "Mission") => T("Mission"), // no text
        (3, PlayedMatch.Harbour) => T("King of the harbour"),
        (3, PlayedMatch.Survival) => T("Survival"),
        (3, PlayedMatch.Isle) => T("The walking island"),
        _ => key,
    };

    // ---- The last matches ----

    private void AddLast(VBoxContainer into, IReadOnlyList<PlayedMatch> matches)
    {
        if (matches.Count > MostShown) Menu.Words(into, T($"The newest {MostShown} of {matches.Count:N0}"), Kit.Small, Kit.Quiet);
        (ScrollContainer scroll, VBoxContainer list) = Scroll(into, 4);
        // The rows are as high as it takes to show whole ones.
        scroll.Resized += () =>
        {
            float room = scroll.Size.Y + 4, high = Mathf.Floor(room / Math.Max(1, Mathf.Floor(room / (Kit.High + 8)))) - 4;
            foreach (Control row in list.GetChildren().OfType<Control>()) row.CustomMinimumSize = new Vector2(0, high);
        };
        foreach (PlayedMatch match in matches.OrderByDescending(m => m.Ended).Take(MostShown))
        {
            HBoxContainer row = Menu.Row(Menu.Field(list, 12, 2), 12);
            row.CustomMinimumSize = new Vector2(0, Kit.High);
            Menu.Tag(row, match.Won ? T("Won", "match") : match.Lost ? T("Lost", "match") : T("Done"), match.Won ? Kit.Ally : match.Lost ? Kit.Warning : Kit.Quiet, Kit.Text).CustomMinimumSize = new Vector2(96, 0);
            PlayedPlace? enemy = match.Enemies.FirstOrDefault();
            row.AddChild(new Sign(0, match.Own.Country ?? "") { CustomMinimumSize = new Vector2(60, 40) });
            row.AddChild(enemy != null ? new Sign(0, enemy.Country ?? "") { CustomMinimumSize = new Vector2(60, 40) } : new Control { CustomMinimumSize = new Vector2(60, 40), MouseFilter = MouseFilterEnum.Ignore });
            // Two flags say who they were. The names are for what has no flag.
            bool flags = Nation.Find(match.Own.Country) != null && Nation.Find(enemy?.Country) != null;
            int friends = match.Players.Length - match.Enemies.Count() - 1, others = match.Enemies.Count() - 1;
            string place = NameOf(2, match.Map), who = enemy == null ? Side(match.Own, friends) : Language.IsEnglish ? T($"{Side(match.Own, friends)} vs {Side(enemy, others)}") : T($"Against {Side(enemy, others)}");
            Cut(Menu.Words(row, flags ? place : Menu.Facts(place, who), Kit.Text, Kit.Rest, Look.Strong));
            Cut(Menu.Words(row, Menu.Facts(match.Kind == PlayedMatch.Survival ? P(match.Waves ?? 0, $"{match.Waves} wave", $"{match.Waves} waves") : match.Players.Length > 2 ? match.Sides : "", NameOf(1, match.Level)), Kit.Text, Kit.Quiet)).SizeFlagsStretchRatio = 0.6f;
            Right(Menu.Words(row, Records.Time(match.Seconds), Kit.Text, Kit.Rest, Look.Strong), 130);
            Right(Menu.Words(row, Records.Moment(match.Ended), Kit.Text, Kit.Quiet), _tight ? 190 : 220);
        }

        static string Side(PlayedPlace place, int more) => NameOf(0, place.Country ?? "") is var name && more > 0 ? P(more, $"{name} and {more} more", $"{name} and {more} more") : Shown(name);
    }

    // ---- The question ----

    /// <summary>Nothing is deleted without this question.</summary>
    public void Ask()
    {
        if (_question != null || medals || Records.Book.Matches.Count == 0) return;
        Sum all = Records.Book.Tally.All;
        int won = Records.Book.Medals.Count(m => m.Won != null);
        (_question, VBoxContainer body) = Menu.Question(this, T("Delete the record?"), 760, Keep);
        string gone = Menu.Facts(P(all.Matches, $"{all.Matches:N0} match", $"{all.Matches:N0} matches"), P(all.Won, $"{all.Won:N0} win", $"{all.Won:N0} wins"), won == 0 ? "" : P(won, $"{won:N0} medal", $"{won:N0} medals"));
        Menu.Words(body, T($"{gone} and all best times will be gone for ever."), Kit.Text, wrap: Language.IsEnglish ? 0 : 690);
        Menu.Line(body);
        HBoxContainer row = Menu.Row(body, 14);
        Menu.Key(row, T("Delete"), Delete, 280, Kit.High, Menu.Kind.Danger, Kit.Text);
        Menu.Gap(row);
        Menu.Key(row, T("Keep it"), Keep, 280, Kit.High, Menu.Kind.Main, Kit.Title);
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

    /// <param name="rows">All rows are equally high, and the list ends below a whole one: half a line of text looks like a mistake.</param>
    internal static (ScrollContainer Scroll, VBoxContainer List) Scroll(VBoxContainer into, int gap, bool rows = false)
    {
        var scroll = new ScrollContainer { SizeFlagsVertical = SizeFlags.ExpandFill, HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled, FocusMode = FocusModeEnum.None };
        VBoxContainer list;
        if (!rows)
        {
            into.AddChild(scroll);
            list = Menu.Column(scroll, gap, true);
            return (scroll, list);
        }
        var room = new MarginContainer { SizeFlagsVertical = SizeFlags.ExpandFill, MouseFilter = MouseFilterEnum.Ignore };
        into.AddChild(room);
        room.AddChild(scroll);
        list = Menu.Column(scroll, gap, true);
        room.Resized += () => Callable.From(Cut).CallDeferred();
        list.Resized += () => Callable.From(Cut).CallDeferred();
        return (scroll, list);

        void Cut()
        {
            if (!IsInstanceValid(room) || !IsInstanceValid(list) || list.GetChildCount() < 2 || list.GetChild(0) is not Control { Size.Y: > 1 } row) return;
            float step = list.GetChild<Control>(1).Position.Y - row.Position.Y, end = row.Position.Y + row.Size.Y; // the next one begins a little above its own box
            if (step < row.Size.Y || room.Size.Y < end) return;
            int left = list.GetCombinedMinimumSize().Y <= room.Size.Y ? 0 : Mathf.CeilToInt((room.Size.Y - end) % step) + 1;
            if (room.GetThemeConstant("margin_bottom") != left) room.AddThemeConstantOverride("margin_bottom", left);
        }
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
            DrawRect(new Rect2(box.Position, wide, 10), new Color(Kit.Ally, 0.7f));
            DrawRect(new Rect2(wide, box.Position.Y, box.Size.X - wide, 10), new Color(Kit.Enemy, 0.45f));
            if (wide > 0 && wide < box.Size.X) DrawRect(new Rect2(wide - 1, box.Position.Y - 2, 2, 14), Kit.Rest);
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
            Look.Plain(this, new Vector2(12, 28), T("Wins minus losses").Caps(), Kit.Text, Kit.Rest, font: Look.Title);
            var box = new Rect2(0, head, Size.X, Size.Y - head - foot);
            DrawRect(box, new Color(0, 0, 0, 0.30f));
            float most = Math.Max(1, _lead.Max()), least = Math.Min(0, _lead.Min()), part = (box.Size.Y - 28) / (most - least);
            float Height(float lead) => box.Position.Y + 14 + (most - lead) * part;
            Vector2[] line = [.. _lead.Select((lead, n) => new Vector2(22 + (box.Size.X - 86) * n / (_lead.Length - 1), Height(lead)))];
            // Green above the middle and red below it, each step for itself.
            for (int n = 1; n < line.Length; n++)
            {
                float middle = (_lead[n - 1] + _lead[n]) / 2f, top = Height(middle), zero = Height(0);
                DrawRect(new Rect2(line[n - 1].X, Mathf.Min(top, zero), line[n].X - line[n - 1].X, Mathf.Abs(zero - top)), new Color(middle >= 0 ? Kit.Ally : Kit.Enemy, 0.20f));
            }
            DrawRect(new Rect2(0, Mathf.Floor(Height(0)), box.Size.X, 1), new Color(1, 1, 1, 0.35f));
            Look.Plain(this, new Vector2(6, Mathf.Clamp(Height(0) - 5, box.Position.Y + 18, box.End.Y - 5)), "0", Kit.Small, Kit.Quiet);
            DrawPolyline(line, new Color(Menu.Dark, 0.8f), 6, true);
            DrawPolyline(line, Kit.Chosen, 3, true);
            DrawCircle(line[^1], 6, Menu.Dark, true, -1, true);
            DrawCircle(line[^1], 4.5f, Kit.Rest, true, -1, true);
            Look.Plain(this, new Vector2(box.End.X - 10, Mathf.Clamp(line[^1].Y + 8, box.Position.Y + 24, box.End.Y - 8)), $"{_lead[^1]:+#,0;-#,0;0}", Kit.Text, _lead[^1] < 0 ? Kit.Warning : _lead[^1] > 0 ? Kit.Ally : Kit.Rest, HorizontalAlignment.Right, Look.Title);
            DrawRect(box, new Color(0.55f, 0.75f, 0.84f, 0.3f), false, 1);
            Look.Plain(this, new Vector2(2, Size.Y - 6), _from, Kit.Small, Kit.Quiet);
            Look.Plain(this, new Vector2(Size.X - 2, Size.Y - 6), _to, Kit.Small, Kit.Quiet, HorizontalAlignment.Right);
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
            if (group == 2 && MatchChoice.Maps.FirstOrDefault(m => m.Title == key) is { } plan) (_coast, _picture) = (plan.Id, MapCard.Tile(plan.Id));
            SetProcess(_coast != null && _picture == null);
        }

        private string? _coast;
        public override void _Process(double delta) { if ((_picture = MapCard.Tile(_coast!)) == null) return; SetProcess(false); QueueRedraw(); }

        public override void _Draw()
        {
            var box = new Rect2(Vector2.Zero, Size);
            if (group == 0 && _picture != null) { SetupScreen.DrawFlag(this, _picture, box); return; }
            if (group == 2 && key is PlayedMatch.NewCoast or PlayedMatch.OwnCoast) { CoastSign.Chart(this, box, null); return; }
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
                    DrawRect(new Rect2(start + n * wide * 1.5f, foot - high, wide, high), n <= rank ? Kit.Rest : new Color(1, 1, 1, 0.13f));
                }
            }
            else Look.Icon(this, group switch { 0 => "flag", 1 => "person", 2 => "wave", _ => key == nameof(MatchMode.Bases) ? "base" : key == nameof(MatchMode.Vents) ? "vent" : key == PlayedMatch.Survival ? "shield" : key == PlayedMatch.Harbour ? "anchor" : key == PlayedMatch.Isle ? "legs" : "attack" }, box.GetCenter(), Size.Y * 0.68f, Kit.Quiet);
            DrawRect(box, new Color(0.55f, 0.75f, 0.84f, 0.35f), false, 1);
        }
    }
}
