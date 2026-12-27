using Godot;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

// The window with a place for each player: country, how well the computer plays and the team. docs/teams.md, "The choice before the match".
public sealed partial class SetupScreen
{
    private int _placing; // whose start place a click on the map chooses

    public void OpenPlayers() { _placing = 0; OpenPlayers(""); }

    /// <param name="note">What the player should know about his last press.</param>
    private void OpenPlayers(string note)
    {
        NoteOpener();
        string focused = _row != "" ? _row : Focused;
        _row = "";
        _window?.QueueFree();
        (_leave, _list) = (null, null);
        bool shared = MatchChoice.Teams == 2, places = MatchChoice.CanPlace;
        float nameWide = _tight ? 134 : 150, countryWide = _tight ? 196 : 226, levelWide = _tight ? 74 : 84, fieldWide = _tight ? 78 : 84;
        const float gap = 12, sign = 24;
        Seat[] seats = MatchChoice.Seats;
        if (_placing > seats.Length || _placing > 0 && seats[_placing - 1].Level == null) _placing = 0;
        (_window, VBoxContainer body) = Menu.Window(this, "Who plays, and where?", shared ? $"{MatchChoice.Map} has two sides, with room for two players on each. Allies see and win together" : $"{MatchChoice.Map} has room for {MatchChoice.Room} players. Allies see and win together", !places ? 1240 : _tight ? 1530 : 1740, Close);

        // ---- The usual matches ----
        HBoxContainer usual = Menu.Row(body, 8);
        int others = MatchChoice.Room - 1;
        int[] Parted(int teams) => [.. Enumerable.Range(1, others).Select(n => n * teams / (others + 1))];
        Usual("One against one", 1);
        if (!shared) Usual("All against all", [.. Enumerable.Range(1, others)]);
        if (shared) Usual("You against two", 1, 1);
        if (others >= 3) Usual("2 against 2", 0, 1, 1);
        if (others >= 7) Usual("4 against 4", 0, 0, 0, 1, 1, 1, 1);
        if (!shared && others >= 3 && others < 7) Usual($"You against {others}", [.. Enumerable.Repeat(1, others)]);
        if (others >= 7) Usual("You against all", [.. Enumerable.Repeat(1, others)]);
        if (others >= 7) Usual("Four teams of 2", Parted(4));

        void Usual(string name, params int[] teams)
        {
            Button key = Menu.Key(usual, name, () => Change(() => { MatchChoice.Arrange(teams); return ""; }), 0, 44, size: 19, option: true);
            key.SizeFlagsHorizontal = SizeFlags.ExpandFill;
            Seat[] open = [.. seats.TakeWhile(s => s.Level != null)];
            key.SetPressedNoSignal(open.Length == seats.Count(s => s.Level != null) && open.Select(s => s.Team).SequenceEqual(teams));
        }

        // ---- A row for each player, and the map beside them ----
        HBoxContainer both = Menu.Row(body, 24);
        VBoxContainer rows = Menu.Column(both, _tight ? 5 : 8);
        HBoxContainer names = Menu.Row(rows, (int)gap);
        foreach ((string name, float wide) in (ReadOnlySpan<(string, float)>)[("Player", nameWide + sign + gap), ("Country", countryWide), ("Colour", fieldWide), .. places ? [("Place", fieldWide)] : Array.Empty<(string, float)>(), ("How it plays", levelWide * 5 + 24), ("Team", fieldWide)])
            Menu.Tag(names, name).CustomMinimumSize = new Vector2(wide, 0);
        Sides.Choose(MatchChoice.Setup(1)); // the signs are those of the match
        HBoxContainer you = Place(0, 0, true);
        Country(you, "Country0", MatchChoice.Country, () => PickCountry("Your country", "Each one has its own strength, unit and weapon", "", MatchChoice.Country, id => { MatchChoice.SetCountry(id); OpenPlayers(""); }));
        Wishes(you, 0, true);
        Menu.Words(you, "You give the orders", 19, new Color("d3e2ea")).CustomMinimumSize = new Vector2(levelWide * 5 + 24, 0);
        Label first = Menu.Words(you, "1", 22, Menu.Ink, Look.Strong);
        (first.CustomMinimumSize, first.HorizontalAlignment) = (new Vector2(fieldWide - 24, 0), HorizontalAlignment.Center);
        int side = 0;
        var sides = new Dictionary<int, int> { [0] = 0 };
        for (int n = 0; n < seats.Length; n++)
        {
            int at = n;
            Seat seat = seats[n];
            bool plays = seat.Level != null;
            if (plays && !sides.ContainsKey(seat.Team)) sides[seat.Team] = ++side;
            HBoxContainer row = Place(n + 1, plays ? sides[seat.Team] : -1, plays);
            Country(row, $"Country{n + 1}", seat.Country, () => PickCountry($"The country of computer {at + 1}", "More than one player may have the same", "One that nobody else has, an enemy most likely of the other union", seat.Country, id => { MatchChoice.SetSeat(at, seat with { Country = id }); OpenPlayers(""); }), plays);
            Wishes(row, n + 1, plays);
            Button[] levels = Menu.Choice(row, ["Closed", .. Enum.GetNames<BotLevel>()], plays ? (int)seat.Level! + 1 : 0, level => Change(() => MatchChoice.SetSeat(at, seat with { Level = level == 0 ? null : (BotLevel)(level - 1) })), levelWide, 42, _tight ? 16 : 17);
            for (int k = 0; k < levels.Length; k++)
            {
                levels[k].Name = $"Level{n + 1}{(k == 0 ? "Closed" : (BotLevel)(k - 1))}";
                foreach (string state in (ReadOnlySpan<string>)["normal", "hover", "pressed", "hover_pressed"]) (levels[k].GetThemeStylebox(state).ContentMarginLeft, levels[k].GetThemeStylebox(state).ContentMarginRight) = (4, 4);
            }
            Field(row, $"TeamOf{n + 1}", fieldWide, plays, (on, room) => PaintNumber(on, room, seat.Team + 1), key => OpenList(key, $"Team of computer {at + 1}", 2,
                [.. Enumerable.Range(0, MatchChoice.Teams).Select(t => ($"Team{at + 1}{t + 1}", $"Team {t + 1}", t == 0 ? "With you" : "", true, seat.Team == t, (Action<CanvasItem, Rect2>)((on, room) => PaintNumber(on, room, t + 1)), (Action)(() => Change(() => MatchChoice.SetSeat(at, seat with { Team = t })))))]));
        }
        _seats = null;
        if (places) AddPlaces(both);
        HBoxContainer foot = Menu.Row(body, 14);
        foot.CustomMinimumSize = new Vector2(0, 28);
        Menu.Words(foot, $"{MatchChoice.Line}.", 20, Menu.Gold, Look.Strong);
        int[] door = MatchChoice.AtTheDoor();
        string says = note != "" ? note
            : door.Length > 0 ? $"{string.Join(" and ", door.Select(MatchChoice.NameOf))} {(door.Length == 1 ? "starts" : "start")} next to you: tanks need about two minutes from there"
            : Settings.Has(Habit.PlainSides) ? "The settings show you in blue, allies in green and enemies in red, whatever is chosen here"
            : shared ? "" : "Team 1 is yours. What is left to chance is decided when the match starts";
        Menu.Words(foot, says, 19, note != "" || door.Length > 0 ? new Color("ff9a86") : new Color("d3e2ea"));
        Reach(_window);
        FocusOn(focused);

        void Change(Func<string> change)
        {
            string said = change();
            // The button that was pressed goes away with the window, so not before its signal is over. After a list its field has the focus again.
            Callable.From(() => { CloseList(); OpenPlayers(said); }).CallDeferred();
        }

        HBoxContainer Place(int player, int team, bool plays)
        {
            HBoxContainer row = Menu.Row(rows, (int)gap);
            row.CustomMinimumSize = new Vector2(0, 42);
            Control mark = team >= 0 ? new SignMark(team, colour: ShadeOf(player)) : new Control();
            mark.CustomMinimumSize = new Vector2(sign, sign);
            row.AddChild(mark);
            if (places)
            {
                // A press says whose place the next click on the map is.
                Button who = Menu.Key(row, MatchChoice.NameOf(player), () => Change(() => { _placing = player; return ""; }), nameWide, 42, size: 19, option: true);
                (who.Name, who.Alignment, who.Disabled) = ($"Who{player}", HorizontalAlignment.Left, !plays);
                who.SetPressedNoSignal(player == _placing);
            }
            else Menu.Words(row, MatchChoice.NameOf(player), 20, plays ? Menu.Ink : Menu.Quiet, Look.Strong).CustomMinimumSize = new Vector2(nameWide, 0);
            return row;
        }

        // The fields for the colour and the start place.
        void Wishes(HBoxContainer row, int player, bool plays)
        {
            int? colour = MatchChoice.ColourOf(player), start = MatchChoice.StartOf(player);
            Field(row, $"Colour{player}", fieldWide, plays, (on, room) => PaintColour(on, room, colour), key => OpenList(key, $"Colour: {MatchChoice.NameOf(player)}", 3,
            [
                .. player == 0 ? [] : new[] { ("PickRandom", "Random", "", true, colour == null, (Action<CanvasItem, Rect2>)((on, room) => PaintColour(on, room, null)), (Action)(() => Colour(null))) },
                .. Enumerable.Range(0, Sides.Colours).Select(c => (c, Holder: MatchChoice.HolderOfColour(c))).Select(o => ($"Pick{o.c}", Sides.ColourNames[o.c], o.Holder < 0 || o.Holder == player ? "" : MatchChoice.NameOf(o.Holder), o.Holder < 0 || o.Holder == player, colour == o.c, (Action<CanvasItem, Rect2>)((on, room) => PaintColour(on, room, o.c)), (Action)(() => Colour(o.c)))),
            ]));
            if (places) Field(row, $"Place{player}", fieldWide, plays, (on, room) => PaintNumber(on, room, start + 1), key => OpenList(key, $"Start place: {MatchChoice.NameOf(player)}", 3,
            [
                ("PickRandom", "Random", "", true, start == null, (on, room) => PaintNumber(on, room, null), () => Start(null)),
                .. Enumerable.Range(0, MatchChoice.Plan.Starts.Length).Select(p => (p, Holder: MatchChoice.HolderOfStart(p))).Select(o => ($"Pick{o.p + 1}", $"Place {o.p + 1}", o.Holder < 0 || o.Holder == player ? "" : MatchChoice.NameOf(o.Holder), true, start == o.p, (Action<CanvasItem, Rect2>)((on, room) => PaintNumber(on, room, o.p + 1)), (Action)(() => Start(o.p)))),
            ]));

            void Colour(int? to) => Change(() => { MatchChoice.SetColour(player, to); return ""; });
            void Start(int? to) => Change(() => { _placing = player; return MatchChoice.SetStart(player, to); });
        }

        void AddPlaces(HBoxContainer into)
        {
            VBoxContainer column = Menu.Column(into, 6, true);
            HBoxContainer head = Menu.Row(column, 8);
            Menu.Tag(head, "Start place of");
            Menu.Words(head, _placing == 0 ? "You" : MatchChoice.NameOf(_placing), 20, Sides.Ink(ShadeOf(_placing)), Look.Strong);
            var map = new TextureRect { Texture = _mapPicture, ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize, StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered, TextureFilter = TextureFilterEnum.Linear, CustomMinimumSize = new Vector2(300, 300), SizeFlagsVertical = SizeFlags.ExpandFill };
            column.AddChild(map);
            map.AddChild(_seats = new MapMarks(_mapPicture, true, start => Change(() => MatchChoice.SetStart(_placing, MatchChoice.StartOf(_placing) == start ? null : start))));
            Menu.Words(column, "Click a place, and again for chance. A press on a name says whose it is. Dashed: near, two minutes for a tank.", 17, new Color("d3e2ea"), wrap: 300).SizeFlagsHorizontal = SizeFlags.ExpandFill;
        }

        void Country(HBoxContainer row, string name, string country, Action change, bool plays = true)
        {
            var key = new CountryKey(Nation.Find(country), plays) { Name = name, CustomMinimumSize = new Vector2(countryWide, 42), Disabled = !plays };
            key.Pressed += () => { Main.Click(); _row = name; _window?.QueueFree(); change(); };
            row.AddChild(key);
        }
    }

    /// <summary>The country of a place in one line.</summary>
    private sealed partial class CountryKey(Nation? nation, bool plays) : Tile
    {
        protected override void Paint()
        {
            var frame = new Rect2(6, 5, (Size.Y - 10) * 1.6f, Size.Y - 10);
            Color ink = plays ? Menu.Ink : new Color(Menu.Quiet, 0.5f);
            if (nation == null) Look.Icon(this, "chance", frame.GetCenter(), Size.Y - 14, ink);
            else if (plays) DrawFlag(this, nation.Flag, frame);
            (string name, int letters) = Look.Fit(Size.X - 30 - frame.End.X - 10, 19, nation?.Name ?? "Surprise");
            if (plays) Look.Plain(this, new Vector2(frame.End.X + 10, Size.Y / 2 + 7), name, letters, ink, font: Look.Strong);
            if (plays) Look.Icon(this, "right", new Vector2(Size.X - 16, Size.Y / 2), 18, IsHovered() ? Colors.White : Menu.Sea);
        }
    }
}
