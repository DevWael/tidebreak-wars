using Godot;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

// Who plays: how well the computers play, the usual matches with one press, and a row for each computer. docs/teams.md, "The choice before the match".
public sealed partial class SetupScreen
{
    private string _note = ""; // what the player should know about his last press

    private void FillPlayers()
    {
        if (_window != null) return; // what is behind a window is filled when it closes
        CloseList(); // its field has the focus again
        string focused = _row != "" ? _row : Focused;
        _row = "";
        foreach (Node old in _players.GetChildren()) { _players.RemoveChild(old); old.QueueFree(); }
        Sides.Choose(MatchChoice.Setup(1)); // the signs are those of the match
        if (MatchChoice.Survival) FillWaves(); else FillComputers();
        Reach(this);
        // Who sent a computer away, or filled the last place, goes on at the key for one more, or at the last row.
        if (focused != "" && FindChild(focused, true, false) == null) focused = FindChild("Add", true, false)?.Name ?? $"Country{Array.FindLastIndex(MatchChoice.Seats, s => s.Level != null) + 1}"; // no text
        FocusOn(focused);
    }

    private void Change(Func<string> change)
    {
        _note = change();
        // The button that was pressed goes away, so not before its signal is over.
        Callable.From(() => { Refresh(); FillPlayers(); }).CallDeferred();
    }

    private void FillComputers()
    {
        Seat[] seats = MatchChoice.Seats;
        bool many = MatchChoice.Many;
        Seat[] open = [.. seats.Where(s => s.Level != null)];
        Menu.Heading(_players, open.Length > 1 ? T("THE COMPUTERS") : T("THE COMPUTER"), 28);

        // One level for all. When they differ none of these is down.
        BotLevel?[] plays = [.. open.Select(s => s.Level).Distinct()];
        Button[] levels = Menu.Choice(_players, [.. MatchChoice.LevelNames.Select(n => T(n))], plays.Length == 1 ? (int)plays[0]! : -1, level => Change(() => { MatchChoice.SetLevel((BotLevel)level); return ""; }), high: _short ? 62 : _tight ? 44 : 50, size: 21);
        for (int n = 0; n < levels.Length; n++) levels[n].Name = $"All{(BotLevel)n}"; // no text

        // ---- The usual matches ----
        if (_short) _players.AddChild(new Control { CustomMinimumSize = new Vector2(0, 14) });
        var usual = new GridContainer { Columns = 3 };
        foreach (string gap in (ReadOnlySpan<string>)["h_separation", "v_separation"]) usual.AddThemeConstantOverride(gap, 6);
        _players.AddChild(usual);
        bool shared = MatchChoice.Teams == 2, named = false;
        int others = MatchChoice.Room - 1;
        int[] Parted(int teams) => [.. Enumerable.Range(1, others).Select(n => n * teams / (others + 1))];
        Usual(T("One against one"), 1);
        if (shared) Usual(T("You against two"), 1, 1);
        if (others >= 3) Usual(T("2 against 2"), 0, 1, 1);
        if (others >= 7) Usual(T("4 against 4"), 0, 0, 0, 1, 1, 1, 1);
        if (!shared) Usual(T("All against all"), [.. Enumerable.Range(1, others)]);
        if (!shared && others >= 3 && others < 7) Usual(P(others, $"You against {others}", $"You against {others}"), [.. Enumerable.Repeat(1, others)]);
        if (others >= 7) Usual(T("You against all"), [.. Enumerable.Repeat(1, others)]);
        if (others >= 7) Usual(T("Four teams of 2"), Parted(4));

        void Usual(string name, params int[] teams)
        {
            Button key = Menu.Key(usual, name, () => Change(() => { MatchChoice.Arrange(teams); return ""; }), 0, _short ? 58 : _tight ? 38 : 42, size: _tight ? 17 : _short ? 20 : 18, option: true);
            (key.Name, key.SizeFlagsHorizontal) = ($"Usual{string.Concat(teams)}", SizeFlags.ExpandFill); // no text
            Seat[] first = [.. seats.TakeWhile(s => s.Level != null)];
            bool pressed = first.Length == open.Length && first.Select(s => s.Team).SequenceEqual(teams);
            key.SetPressedNoSignal(pressed);
            named |= pressed;
        }

        // ---- A row for each computer ----
        VBoxContainer rows = Menu.Column(_players, _tight ? 4 : 6);
        for (int n = 0; n < seats.Length && many && !_short; n++) if (seats[n].Level != null) AddComputer(rows, n, seats[n]);
        if (many && !_short) AddMore(rows);

        int[] door = MatchChoice.AtTheDoor();
        string says = _note != "" ? _note
            : door.Length == 1 ? T($"{MatchChoice.NameOf(door[0])} starts very near to you")
            : door.Length > 1 ? T($"{door.Select(n => MatchChoice.NameOf(n)).Aggregate((some, one) => T($"{some} and {one}"))} start very near to you")
            : !named && many ? MatchChoice.Line : "";
        if (says != "") Menu.Words(_players, says, 18, _note != "" || door.Length > 0 ? new Color("ff9a86") : Menu.Gold, Look.Strong, wrap: 300);
        // Several have their faces in their rows. One is worth a large picture, which is his key.
        if (many && !_short) return;
        if (!_short) AddSingle(Array.FindIndex(seats, s => s.Level != null), seats);
        else _players.AddChild(new Rivals([.. open.Select(s => (Nation.Find(s.Country), ShadeOf(Array.IndexOf(seats, s) + 1)))]) { SizeFlagsVertical = SizeFlags.ExpandFill });
    }

    /// <summary>The key for one more computer.</summary>
    private void AddMore(Container into)
    {
        Seat[] seats = MatchChoice.Seats;
        if (Array.FindIndex(seats, s => s.Level == null) is not (>= 0 and var free)) return;
        Button add = Menu.Key(into, T("One more"), () => Change(() => MatchChoice.SetSeat(free, seats[free] with { Level = MatchChoice.Level })), 0, _tight ? 38 : 42, size: 18, icon: "plus", option: true);
        (add.ToggleMode, add.Name, add.SizeFlagsHorizontal, add.SizeFlagsVertical) = (false, "Add", SizeFlags.ShrinkBegin, SizeFlags.ShrinkCenter); // no text
    }

    /// <summary>One enemy, as large as the own country at the other side of the page: a picture that opens the countries, and below it his colour and place.</summary>
    private void AddSingle(int at, Seat[] seats)
    {
        Seat seat = seats[at];
        var key = new Button { Name = $"Country{at + 1}", SizeFlagsVertical = SizeFlags.ExpandFill, CustomMinimumSize = new Vector2(0, 130), FocusMode = FocusModeEnum.None, MouseDefaultCursorShape = CursorShape.PointingHand }; // no text
        foreach (string state in (ReadOnlySpan<string>)["normal", "hover", "pressed"]) key.AddThemeStyleboxOverride(state, new StyleBoxEmpty()); // no text
        key.Pressed += () => { Main.Click(); _row = key.Name; PickCountry(T("Who plays against you?"), true, seat.Country, id => { MatchChoice.SetSeat(at, MatchChoice.Seats[at] with { Country = id }); Close(); }); };
        _players.AddChild(key);
        var picture = new Rivals([(Nation.Find(seat.Country), ShadeOf(at + 1))]) { Key = key };
        key.AddChild(picture);
        picture.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        HBoxContainer row = Menu.Row(_players, 12);
        AddMore(row);
        Menu.Gap(row);
        Wishes(row, at + 1, _tight ? 84 : 96);
    }

    private void AddComputer(VBoxContainer rows, int at, Seat seat)
    {
        const int gap = 6;
        float field = _tight ? 66 : 74, high = _tight ? 47 : 56;
        HBoxContainer row = Menu.Row(rows, gap);
        var key = new FaceKey(Nation.Find(seat.Country), MatchChoice.NameOf(at + 1)) { Name = $"Country{at + 1}", CustomMinimumSize = new Vector2(120, high), SizeFlagsHorizontal = SizeFlags.ExpandFill }; // no text
        key.Pressed += () =>
        {
            Main.Click();
            _row = key.Name;
            PickCountry(MatchChoice.NameOf(at + 1), true, seat.Country, id => { MatchChoice.SetSeat(at, MatchChoice.Seats[at] with { Country = id }); Close(); });
        };
        row.AddChild(key);
        Field(row, $"Level{at + 1}", _tight ? 108 : 118, true, (on, room) => Look.Plain(on, new Vector2(room.Position.X + 6, room.GetCenter().Y + 7), MatchChoice.NameOf((BotLevel)seat.Level!), Menu.Letters(T(MatchChoice.NameOf((BotLevel)seat.Level!)), 18, room.Size.X - 8, Look.Strong), Menu.Ink, font: Look.Strong), under => OpenList(under, MatchChoice.NameOf(at + 1), 2, // no text
            [.. Enum.GetValues<BotLevel>().Select(l => ($"Level{at + 1}{l}", T(MatchChoice.NameOf(l)), "", true, seat.Level == l, (Action<CanvasItem, Rect2>)((_, _) => { }), (Action)(() => Change(() => MatchChoice.SetSeat(at, seat with { Level = l })))))])); // no text
        Wishes(row, at + 1, field);
        Field(row, $"TeamOf{at + 1}", field, true, (on, room) => PaintNumber(on, room, seat.Team + 1, seat.Team == 0 ? Look.Good : Look.Bad), under => OpenList(under, MatchChoice.NameOf(at + 1), 2, // no text
            [.. Enumerable.Range(0, MatchChoice.Teams).Select(t => ($"Team{at + 1}{t + 1}", T($"Team {t + 1}"), t == 0 ? T("With you") : "", true, seat.Team == t, (Action<CanvasItem, Rect2>)((on, room) => PaintNumber(on, room, t + 1)), (Action)(() => Change(() => MatchChoice.SetSeat(at, seat with { Team = t })))))])); // no text
        Button away = Menu.Key(row, "", () => Change(() => MatchChoice.SetSeat(at, seat with { Level = null })), 36, high, icon: "lost");
        away.Name = $"Level{at + 1}Closed"; // no text
    }

    /// <summary>The field for the colour and the start place of a computer, or of the player: then the colour is not left to chance.</summary>
    private Button Wishes(HBoxContainer row, int player, float wide)
    {
        bool mine = player == 0, plain = mine && Settings.Has(Habit.PlainSides); // while every side has its fixed colour nobody can choose his own
        return DiscField(row, $"Colour{player}", wide, true, mine ? T("You") : MatchChoice.NameOf(player), mine ? MatchChoice.Colour : MatchChoice.ColourOf(player), MatchChoice.StartOf(player), MatchChoice.CanPlace ? MatchChoice.Plan.Starts.Length : 0, !mine, // no text
            c => MatchChoice.HolderOfColour(c) is >= 0 and var h && h != player ? (MatchChoice.NameOf(h), false) : ("", !plain),
            p => MatchChoice.HolderOfStart(p) is >= 0 and var h && h != player ? (MatchChoice.NameOf(h), true, MatchChoice.ColourOf(h)) : ("", true, null), Colour, Start, mine);

        void Colour(int? to) => Change(() => { MatchChoice.SetColour(player, to); return ""; });
        void Start(int? to) => Change(() => MatchChoice.SetStart(player, to));
    }

    /// <summary>A start place looks as on the map, so that nobody takes it for a team.</summary>
    internal static void PaintPlace(CanvasItem on, Rect2 room, int? start)
    {
        if (start is not { } n) { Look.Icon(on, "flag", room.GetCenter(), 22, new Color(Open, 0.75f)); return; }
        on.DrawCircle(room.GetCenter(), 14, Menu.Ink, true, -1, true);
        Look.Plain(on, room.GetCenter() + new Vector2(0, 7), $"{n + 1}", 19, Menu.Dark, HorizontalAlignment.Center, Look.Strong);
    }

    /// <summary>The commanders of all computers beside each other. Who is left to chance is a die.</summary>
    private sealed partial class Rivals((Nation? Nation, Color Colour)[] all) : Control
    {
        /// <summary>The key that it lies on, or nothing.</summary>
        public Button? Key { get; init; }

        public override void _Ready() => (MouseFilter, TextureFilter, ClipContents) = (MouseFilterEnum.Ignore, TextureFilterEnum.LinearWithMipmaps, true);
        public override void _Process(double delta) => QueueRedraw(); // they breathe

        public override void _Draw()
        {
            const int gap = 8;
            float wide = Math.Min((Size.X - gap * (all.Length - 1)) / all.Length, Size.Y * 0.8f), high = Math.Min(Size.Y - 4, wide / 0.8f);
            if (high < 70) return;
            Look.Turn(this);
            float x = (Size.X - wide * all.Length - gap * (all.Length - 1)) / 2;
            foreach ((Nation? nation, Color colour) in all)
            {
                var box = new Rect2(x, Size.Y - high, wide, high);
                if (nation != null)
                {
                    CommanderFace.Draw(this, nation, box);
                    if (all.Length == 1) Named(nation, box);
                }
                else if (all.Length == 1)
                {
                    DrawRect(box, new Color("0f2733"));
                    Look.Icon(this, "chance", box.GetCenter() - new Vector2(0, 14), wide * 0.46f, new Color("7fa3b5"));
                    Look.Plain(this, new Vector2(box.GetCenter().X, box.End.Y - 34), T("Surprise").Caps(), 30, Menu.Ink, HorizontalAlignment.Center, Look.Title);
                    DrawRect(box.Grow(-0.75f), new Color("8c7440"), false, 1.5f);
                }
                else
                {
                    DrawRect(box, new Color("0f2733"));
                    Look.Icon(this, "chance", box.GetCenter(), Math.Min(wide, high) * 0.5f, new Color("7fa3b5"));
                    DrawRect(box.Grow(-0.75f), new Color("8c7440"), false, 1.5f);
                }
                DrawRect(new Rect2(box.Position.X, box.End.Y - 6, wide, 6), colour);
                if (Key != null)
                {
                    bool hot = Key.IsHovered() || Key.HasFocus();
                    DrawRect(box, hot ? Menu.Gold : new Color(Look.Brass, 0.8f), false, hot ? 4 : 2);
                    var at = new Vector2(box.End.X - 26, box.Position.Y + 26);
                    DrawCircle(at, 17, new Color(Menu.Dark, 0.8f), true, -1, true);
                    Look.Icon(this, "right", at, 20, hot ? Colors.White : Menu.Sea);
                }
                x += wide + gap;
            }
            Look.Straight(this);
        }

        // The flag and the name of the country, as on the picture of the own one.
        private void Named(Nation nation, Rect2 box)
        {
            Color deep = new(Menu.Dark, 0.92f), clear = new(Menu.Dark, 0);
            float from = box.End.Y - 120;
            DrawPolygon([new(box.Position.X, from), new(box.End.X, from), box.End, new(box.Position.X, box.End.Y)], [clear, clear, deep, deep]);
            DrawFlag(this, nation.Flag, new Rect2(box.Position.X + 14, box.End.Y - 64, 70, 44));
            string name = Shown(nation.Name).Caps();
            Look.Plain(this, new Vector2(box.Position.X + 96, box.End.Y - 30), name, Menu.Letters(name, 32, box.Size.X - 110, Look.Title, true), Menu.Ink, font: Look.Title);
        }
    }

    /// <summary>The country of a computer in one line.</summary>
    /// <param name="called">What the map and the notes call it, where there are several.</param>
    internal sealed partial class CountryKey(Nation? nation, string? called) : Tile
    {
        /// <summary>He has won the last evening with these friends.</summary>
        public Func<bool>? Best { get; init; }

        protected override void Paint()
        {
            var frame = new Rect2(6, 5, (Size.Y - 10) * 1.6f, Size.Y - 10);
            if (nation == null) Look.Icon(this, "chance", frame.GetCenter(), Size.Y - 14, Menu.Ink);
            else DrawFlag(this, nation.Flag, frame);
            // Where there is little room the arrow goes first, so that the name stays whole.
            bool narrow = Size.X < 200;
            bool best = Best?.Invoke() == true;
            float room = Size.X - (narrow ? 6 : 30) - (best ? 28 : 0) - frame.End.X - 9;
            if (best) Cups.Draw(this, new Vector2(Size.X - (narrow ? 18 : 42), Size.Y / 2), 24, Menu.Gold);
            string whole = Shown(called ?? nation?.Name ?? T("Surprise"));
            string[] lines = Look.Wide(whole, Look.Least, Look.Strong) > room ? InTwo(whole, room) : [whole];
            for (int n = 0; n < lines.Length && lines.Length > 1; n++) Look.Plain(this, new Vector2(frame.End.X + 10, Size.Y / 2 - 3 + n * 15), lines[n], Look.Least, Menu.Ink, font: Look.Strong);
            (string name, int letters) = lines.Length > 1 ? ("", 19) : Look.Fit(room, 19, whole);
            Look.Plain(this, new Vector2(frame.End.X + 10, Size.Y / 2 + 7), name, letters, Menu.Ink, font: Look.Strong);
            if (!narrow && !Disabled) Look.Icon(this, "right", new Vector2(Size.X - 16, Size.Y / 2), 18, IsHovered() ? Colors.White : Menu.Sea);
        }
    }
}
