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
        // The panel ends with what is in it, if nothing there fills its room.
        _players.GetParent<Control>().SizeFlagsVertical = _players.GetChildren().OfType<Control>().Any(c => !c.IsQueuedForDeletion() && (c.SizeFlagsVertical & SizeFlags.Expand) != 0) ? SizeFlags.Fill : SizeFlags.ShrinkBegin;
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
        Menu.Heading(_players, _short ? T("THE COMPUTER") : T("Who plays"), Kit.Title);

        // A new player has keys, everybody else two fields.
        BotLevel?[] plays = [.. open.Select(s => s.Level).Distinct()];
        BotLevel? level = plays.Length == 1 ? plays[0] : null;
        if (_short)
        {
            Button[] levels = Menu.Choice(_players, [.. MatchChoice.LevelNames.Select(n => T(n))], level is { } now ? (int)now : -1, n => TakeLevel((BotLevel)n), high: Kit.Tall, size: Kit.Text);
            for (int n = 0; n < levels.Length; n++) levels[n].Name = $"All{(BotLevel)n}"; // no text
        }

        // ---- The usual matches ----
        (string Name, int[] Teams)[] forms = [.. Forms()];
        Seat[] first = [.. seats.TakeWhile(s => s.Level != null)];
        int form = first.Length != open.Length ? -1 : Array.FindIndex(forms, f => first.Select(s => s.Team).SequenceEqual(f.Teams));
        if (_short)
        {
            _players.AddChild(new Control { CustomMinimumSize = new Vector2(0, 14) });
            var usual = new GridContainer { Columns = 3 };
            foreach (string gap in (ReadOnlySpan<string>)["h_separation", "v_separation"]) usual.AddThemeConstantOverride(gap, 8);
            _players.AddChild(usual);
            for (int n = 0; n < forms.Length; n++)
            {
                (string name, int[] teams) = forms[n];
                Button key = Menu.Key(usual, name, () => TakeForm(teams), 0, Kit.High, size: Kit.Small, option: true);
                (key.Name, key.SizeFlagsHorizontal) = (IdOf(teams), SizeFlags.ExpandFill);
                key.SetPressedNoSignal(n == form);
            }
        }
        else
        {
            HBoxContainer both = Menu.Row(_players, 8);
            Button teams = WordField(both, "TeamForm", 0, true, form < 0 ? MatchChoice.Line : forms[form].Name, under => OpenList(under, T("Who plays"), 1, // no text
                [.. forms.Select((f, n) => (IdOf(f.Teams), f.Name, "", true, n == form, (Action<CanvasItem, Rect2>?)null, (Action)(() => TakeForm(f.Teams))))]));
            teams.SizeFlagsHorizontal = SizeFlags.ExpandFill;
            teams.SetMeta(Lists, forms.Select(f => f.Name).ToArray());
            WordField(both, "LevelOfAll", _tight ? 180 : 200, true, level is { } same ? T(MatchChoice.NameOf(same)) : T("Mixed", "levels"), under => OpenList(under, T("Level"), 1, // no text
                [.. Enum.GetValues<BotLevel>().Select(l => ($"All{l}", T(MatchChoice.NameOf(l)), "", true, l == level, (Action<CanvasItem, Rect2>?)null, (Action)(() => TakeLevel(l))))])) // no text
                .SetMeta(Lists, MatchChoice.LevelNames.Select(n => T(n)).ToArray());
        }

        // ---- A row for each who plays, the player first ----
        if (!_short)
        {
            VBoxContainer rows = Menu.Column(_players, _tight ? 4 : 8);
            bool full = seats.Length == 7 && open.Length == 7; // eight rows fill the panel to its foot
            if (full) rows.SizeFlagsVertical = SizeFlags.ExpandFill;
            float high = full ? _tight ? Kit.High : Kit.Tall : _tight ? Kit.Tall : 74;
            int[] teams = [0, .. open.Select(s => s.Team)];
            AddPlayer(rows, high, teams, many);
            for (int n = 0; n < seats.Length; n++) if (seats[n].Level != null) AddComputer(rows, n, seats[n], high, teams, many);
            if (full) foreach (Control row in rows.GetChildren().OfType<Control>()) row.SizeFlagsVertical = SizeFlags.ExpandFill;
            AddMore(rows);
        }

        int[] door = MatchChoice.AtTheDoor();
        string says = _note != "" ? _note
            : door.Length == 1 ? T($"{MatchChoice.NameOf(door[0])} starts very near to you")
            : door.Length > 1 ? T($"{door.Select(n => MatchChoice.NameOf(n)).Aggregate((some, one) => T($"{some} and {one}"))} start very near to you")
            : _short && form < 0 ? MatchChoice.Line : "";
        if (says != "") Menu.Words(_players, says, Kit.Small, _note != "" || door.Length > 0 ? Kit.Warning : Kit.Quiet, Look.Strong, wrap: 300);
        // Several have their faces in their rows. One is worth a large picture.
        (Nation, Color)[] faces = [.. open.Where(s => Nation.Find(s.Country) != null).Select(s => (Nation.Find(s.Country)!, ShadeOf(Array.IndexOf(seats, s) + 1)))];
        if (faces.Length > 0 && (_short || !many)) _players.AddChild(new Rivals(faces, _short) { SizeFlagsVertical = SizeFlags.ExpandFill });
    }

    private void TakeLevel(BotLevel level) => Change(() => { MatchChoice.SetLevel(level); return ""; });
    private void TakeForm(int[] teams) => Change(() => { MatchChoice.Arrange(teams); return ""; });
    private static string IdOf(int[] teams) => $"Usual{string.Concat(teams)}"; // no text

    /// <summary>The usual matches on this map: a name, and the team of each computer.</summary>
    private static IEnumerable<(string Name, int[] Teams)> Forms()
    {
        bool shared = MatchChoice.Teams == 2;
        int others = MatchChoice.Room - 1;
        yield return (T("One against one"), [1]);
        if (shared) yield return (T("You against two"), [1, 1]);
        if (others >= 3) yield return (T("2 against 2"), [0, 1, 1]);
        if (others >= 7) yield return (T("4 against 4"), [0, 0, 0, 1, 1, 1, 1]);
        if (!shared) yield return (T("All against all"), [.. Enumerable.Range(1, others)]);
        if (!shared && others is >= 3 and < 7) yield return (P(others, $"You against {others}", $"You against {others}"), [.. Enumerable.Repeat(1, others)]);
        if (others < 7) yield break;
        yield return (T("You against all"), [.. Enumerable.Repeat(1, others)]);
        yield return (T("Four teams of 2"), [.. Enumerable.Range(1, others).Select(n => n * 4 / (others + 1))]);
    }

    /// <summary>The key for one more computer.</summary>
    private void AddMore(Container into)
    {
        Seat[] seats = MatchChoice.Seats;
        if (Array.FindIndex(seats, s => s.Level == null) is not (>= 0 and var free)) return;
        MoreKey(into, "Add", T("One more computer"), () => Change(() => MatchChoice.SetSeat(free, seats[free] with { Level = MatchChoice.Level }))); // no text
    }

    /// <summary>The player himself: his country, his colour and place, and his side.</summary>
    /// <param name="levels">Whether the others have a level of their own in their rows.</param>
    private void AddPlayer(Container rows, float high, int[] teams, bool levels)
    {
        RowPlate row = Plate(rows, high);
        var key = new FaceKey(Nation.Find(MatchChoice.Country), T("You")) { Name = "Self", Mine = true, CustomMinimumSize = new Vector2(120, 0), SizeFlagsHorizontal = SizeFlags.ExpandFill }; // no text
        key.Pressed += () => { Main.Click(); _row = key.Name; PickCountry(T("Your country"), false, MatchChoice.Country, id => { MatchChoice.SetCountry(id); Close(); }); };
        row.AddChild(key);
        if (levels) Blank(row, Level);
        Wishes(row, 0);
        Field(row, "TeamOf0", Team, false, (on, room) => PaintTeam(on, room, 0, 0, teams), _ => { }); // no text
        if (levels) Blank(row, Cross);
    }

    private const float Level = 114;

    private void AddComputer(Container rows, int at, Seat seat, float high, int[] teams, bool many)
    {
        RowPlate row = Plate(rows, high);
        var key = new FaceKey(Nation.Find(seat.Country), many && Nation.Find(seat.Country) != null ? MatchChoice.NameOf(at + 1) : null) { Name = $"Country{at + 1}", CustomMinimumSize = new Vector2(120, 0), SizeFlagsHorizontal = SizeFlags.ExpandFill }; // no text
        key.Pressed += () =>
        {
            Main.Click();
            _row = key.Name;
            PickCountry(many ? MatchChoice.NameOf(at + 1) : T("Who plays against you?"), true, seat.Country, id => { MatchChoice.SetSeat(at, MatchChoice.Seats[at] with { Country = id }); Close(); });
        };
        row.AddChild(key);
        // The level of a single one stands above.
        if (many) WordField(row, $"Level{at + 1}", Level, true, T(MatchChoice.NameOf((BotLevel)seat.Level!)), under => OpenList(under, MatchChoice.NameOf(at + 1), 2, // no text
            [.. Enum.GetValues<BotLevel>().Select(l => ($"Level{at + 1}{l}", T(MatchChoice.NameOf(l)), "", true, seat.Level == l, (Action<CanvasItem, Rect2>?)null, (Action)(() => Change(() => MatchChoice.SetSeat(at, seat with { Level = l })))))])); // no text
        Wishes(row, at + 1);
        Field(row, $"TeamOf{at + 1}", Team, many, (on, room) => PaintTeam(on, room, seat.Team, 0, teams), under => OpenList(under, MatchChoice.NameOf(at + 1), 2, // no text
            [.. Enumerable.Range(0, MatchChoice.Teams).Select(t => ($"Team{at + 1}{t + 1}", T($"Team {t + 1}"), t == 0 ? T("With you") : "", true, seat.Team == t, (Action<CanvasItem, Rect2>?)((on, room) => PaintTeam(on, room, t, 0, teams)), (Action)(() => Change(() => MatchChoice.SetSeat(at, seat with { Team = t })))))])); // no text
        if (many) AwayKey(row, $"Level{at + 1}Closed", () => Change(() => MatchChoice.SetSeat(at, seat with { Level = null }))); // no text
    }

    /// <summary>The field for the colour and the start place of a computer, or of the player: then the colour is not left to chance.</summary>
    private void Wishes(HBoxContainer row, int player)
    {
        bool mine = player == 0, plain = mine && Settings.Has(Habit.PlainSides); // while every side has its fixed colour nobody can choose his own
        DiscField(row, $"Colour{player}", Spot, true, mine ? T("You") : MatchChoice.NameOf(player), mine ? MatchChoice.Colour : MatchChoice.ColourOf(player), MatchChoice.StartOf(player), MatchChoice.CanPlace ? MatchChoice.Plan.Starts.Length : 0, !mine, // no text
            c => MatchChoice.HolderOfColour(c) is >= 0 and var h && h != player ? (MatchChoice.NameOf(h), false) : ("", !plain),
            p => MatchChoice.HolderOfStart(p) is >= 0 and var h && h != player ? (MatchChoice.NameOf(h), true, MatchChoice.ColourOf(h)) : ("", true, null), Colour, Start, mine);

        void Colour(int? to) => Change(() => { MatchChoice.SetColour(player, to); return ""; });
        void Start(int? to) => Change(() => MatchChoice.SetStart(player, to));
    }

    /// <summary>The commanders of all computers beside each other.</summary>
    /// <param name="named">A single one has his flag and the name of his country on it: no row says it.</param>
    private sealed partial class Rivals((Nation Nation, Color Colour)[] all, bool named) : Control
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
            foreach ((Nation nation, Color colour) in all)
            {
                var box = new Rect2(x, Size.Y - high, wide, high);
                CommanderFace.Draw(this, nation, box);
                if (named && all.Length == 1) Named(nation, box);
                DrawRect(new Rect2(box.Position.X, box.End.Y - 6, wide, 6), colour);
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
            Look.Plain(this, new Vector2(box.Position.X + 96, box.End.Y - 30), name, Menu.Letters(name, Kit.Page, box.Size.X - 110, Look.Title, true), Menu.Ink, font: Look.Title);
        }
    }
}
