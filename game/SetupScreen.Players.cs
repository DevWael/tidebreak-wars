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
        if (MatchChoice.Survival) FillWaves(); else if (MatchChoice.Isle) FillIsle(); else FillComputers();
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
        for (int n = 0; n < seats.Length && !_short; n++) if (seats[n].Level != null) AddComputer(rows, n, seats[n], many);
        if (!_short && Array.FindIndex(seats, s => s.Level == null) is >= 0 and var free)
        {
            Button add = Menu.Key(rows, T("One more"), () => Change(() => MatchChoice.SetSeat(free, seats[free] with { Level = MatchChoice.Level })), 0, _tight ? 36 : 40, size: 18, icon: "plus", option: true);
            (add.ToggleMode, add.Name, add.SizeFlagsHorizontal) = (false, "Add", SizeFlags.ShrinkBegin); // no text
        }

        int[] door = MatchChoice.AtTheDoor();
        string says = _note != "" ? _note
            : door.Length == 1 ? T($"{MatchChoice.NameOf(door[0])} starts very near to you")
            : door.Length > 1 ? T($"{door.Select(n => MatchChoice.NameOf(n)).Aggregate((some, one) => T($"{some} and {one}"))} start very near to you")
            : !named && many ? MatchChoice.Line : "";
        if (says != "") Menu.Words(_players, says, 18, _note != "" || door.Length > 0 ? new Color("ff9a86") : Menu.Gold, Look.Strong, wrap: 300);
        _players.AddChild(new Rivals([.. open.Select(s => (Nation.Find(s.Country), ShadeOf(Array.IndexOf(seats, s) + 1)))], _short) { SizeFlagsVertical = SizeFlags.ExpandFill });
    }

    private void AddComputer(VBoxContainer rows, int at, Seat seat, bool many)
    {
        const int gap = 6;
        float field = _tight ? 56 : 62, high = _tight ? 38 : 42;
        HBoxContainer row = Menu.Row(rows, gap);
        var key = new CountryKey(Nation.Find(seat.Country), many ? MatchChoice.NameOf(at + 1) : null) { Name = $"Country{at + 1}", CustomMinimumSize = new Vector2(120, high), SizeFlagsHorizontal = SizeFlags.ExpandFill }; // no text
        key.Pressed += () =>
        {
            Main.Click();
            _row = key.Name;
            PickCountry(MatchChoice.NameOf(at + 1), true, seat.Country, id => { MatchChoice.SetSeat(at, MatchChoice.Seats[at] with { Country = id }); Close(); });
        };
        row.AddChild(key);
        if (many) Field(row, $"Level{at + 1}", _tight ? 108 : 118, true, (on, room) => Look.Plain(on, new Vector2(room.Position.X + 6, room.GetCenter().Y + 7), MatchChoice.NameOf((BotLevel)seat.Level!), Menu.Letters(T(MatchChoice.NameOf((BotLevel)seat.Level!)), 18, room.Size.X - 8, Look.Strong), Menu.Ink, font: Look.Strong), under => OpenList(under, MatchChoice.NameOf(at + 1), 2, // no text
            [.. Enum.GetValues<BotLevel>().Select(l => ($"Level{at + 1}{l}", T(MatchChoice.NameOf(l)), "", true, seat.Level == l, (Action<CanvasItem, Rect2>)((_, _) => { }), (Action)(() => Change(() => MatchChoice.SetSeat(at, seat with { Level = l })))))])); // no text
        Wishes(row, at + 1, field);
        if (!many) return;
        Field(row, $"TeamOf{at + 1}", field, true, (on, room) => PaintNumber(on, room, seat.Team + 1, seat.Team == 0 ? Look.Good : Look.Bad), under => OpenList(under, MatchChoice.NameOf(at + 1), 2, // no text
            [.. Enumerable.Range(0, MatchChoice.Teams).Select(t => ($"Team{at + 1}{t + 1}", T($"Team {t + 1}"), t == 0 ? T("With you") : "", true, seat.Team == t, (Action<CanvasItem, Rect2>)((on, room) => PaintNumber(on, room, t + 1)), (Action)(() => Change(() => MatchChoice.SetSeat(at, seat with { Team = t })))))])); // no text
        Button away = Menu.Key(row, "", () => Change(() => MatchChoice.SetSeat(at, seat with { Level = null })), 36, high, icon: "lost");
        away.Name = $"Level{at + 1}Closed"; // no text
    }

    /// <summary>The fields for the colour and the start place of a computer.</summary>
    private void Wishes(HBoxContainer row, int player, float wide)
    {
        int? colour = MatchChoice.ColourOf(player), start = MatchChoice.StartOf(player);
        Field(row, $"Colour{player}", wide, true, (on, room) => PaintColour(on, room, colour), under => OpenList(under, T($"Colour: {MatchChoice.NameOf(player)}"), 3, // no text
        [
            ("PickRandom", T("Random"), "", true, colour == null, (on, room) => PaintColour(on, room, null), () => Colour(null)),
            .. Enumerable.Range(0, Sides.Colours).Select(c => (c, Holder: MatchChoice.HolderOfColour(c))).Select(o => ($"Pick{o.c}", Sides.ColourNames[o.c], o.Holder < 0 || o.Holder == player ? "" : MatchChoice.NameOf(o.Holder), o.Holder < 0 || o.Holder == player, colour == o.c, (Action<CanvasItem, Rect2>)((on, room) => PaintColour(on, room, o.c)), (Action)(() => Colour(o.c)))), // no text
        ]));
        if (MatchChoice.CanPlace) Field(row, $"Place{player}", wide, true, (on, room) => PaintPlace(on, room, start), under => OpenList(under, T($"Start place: {MatchChoice.NameOf(player)}"), 3, // no text
        [
            ("PickRandom", T("Random"), "", true, start == null, (on, room) => PaintNumber(on, room, null), () => Start(null)),
            .. Enumerable.Range(0, MatchChoice.Plan.Starts.Length).Select(p => (p, Holder: MatchChoice.HolderOfStart(p))).Select(o => ($"Pick{o.p + 1}", T($"Place {o.p + 1}"), o.Holder < 0 || o.Holder == player ? "" : MatchChoice.NameOf(o.Holder), true, start == o.p, (Action<CanvasItem, Rect2>)((on, room) => PaintNumber(on, room, o.p + 1)), (Action)(() => Start(o.p)))), // no text
        ]));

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
    private sealed partial class Rivals((Nation? Nation, Color Colour)[] all, bool named = false) : Control
    {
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
                if (nation != null) CommanderFace.Draw(this, nation, box);
                else if (all.Length == 1)
                {
                    // It will be one of these: they come one after the other, and a die says why.
                    Nation[] others = [.. Nation.All.Where(n => n.Union != Nation.Find(MatchChoice.Country)!.Union)];
                    double clock = Time.GetTicksMsec() / 3500.0;
                    int now = (int)(clock % others.Length);
                    CommanderFace.Draw(this, others[now], box);
                    float next = Mathf.SmoothStep(0.8f, 1, (float)(clock % 1));
                    if (next > 0) CommanderFace.Draw(this, others[(now + 1) % others.Length], box, next);
                    var corner = new Vector2(box.End.X - 44, box.End.Y - 50);
                    DrawCircle(corner, 32, new Color(Menu.Dark, 0.9f), true, -1, true);
                    Look.Icon(this, "chance", corner, 42, Menu.Ink);
                    if (named) Look.Text(this, new Vector2(box.Position.X + 16, box.End.Y - 22), T("Surprise"), 24, Menu.Ink, font: Look.Strong);
                }
                else
                {
                    DrawRect(box, new Color("0f2733"));
                    Look.Icon(this, "chance", box.GetCenter(), Math.Min(wide, high) * 0.5f, new Color("7fa3b5"));
                    DrawRect(box.Grow(-0.75f), new Color("8c7440"), false, 1.5f);
                }
                DrawRect(new Rect2(box.Position.X, box.End.Y - 6, wide, 6), colour);
                x += wide + gap;
            }
            Look.Straight(this);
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
