using Godot;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

// The window with a place for each player: country, how well the computer plays and the team. docs/teams.md, "The choice before the match".
public sealed partial class SetupScreen
{
    private const float NameWide = 128, CountryWide = 226, LevelWide = 84, TeamWide = 38;

    /// <param name="note">What the player should know about his last press.</param>
    public void OpenPlayers() => OpenPlayers("");

    private void OpenPlayers(string note)
    {
        _window?.QueueFree();
        _leave = null;
        bool shared = MatchChoice.Teams == 2;
        Seat[] seats = MatchChoice.Seats;
        (_window, VBoxContainer body) = Menu.Window(this, "Who plays?", shared ? $"{MatchChoice.Map} has two sides, with room for two bases on each. Allies see and win together" : $"{MatchChoice.Map} has room for {MatchChoice.Room} players. Allies see and win together", 1330, Close);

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
            Button key = Menu.Key(usual, name, () => Change(() => { MatchChoice.Arrange(teams); return true; }), 0, 44, size: 19, option: true);
            key.SizeFlagsHorizontal = SizeFlags.ExpandFill;
            Seat[] open = [.. seats.TakeWhile(s => s.Level != null)];
            key.SetPressedNoSignal(open.Length == seats.Count(s => s.Level != null) && open.Select(s => s.Team).SequenceEqual(teams));
        }

        // ---- A row for each place ----
        VBoxContainer rows = Menu.Column(body, _tight ? 5 : 8);
        HBoxContainer names = Menu.Row(rows, 14);
        foreach ((string name, float wide) in (ReadOnlySpan<(string, float)>)[("Player", NameWide + 30), ("Country", CountryWide), ("How it plays", LevelWide * 5 + 24), ("Team", 0)])
            Menu.Tag(names, name).CustomMinimumSize = new Vector2(wide, 0);
        Sides.Choose(MatchChoice.Setup(1)); // the signs and colours are those of the match
        HBoxContainer you = Place(0, "You", 0, true);
        Country(you, "Country0", MatchChoice.Country, () => PickCountry("Your country", "Each one has its own strength, unit and weapon", "", MatchChoice.Country, id => { MatchChoice.SetCountry(id); OpenPlayers(); }));
        Menu.Words(you, "You give the orders. Your team is always blue on the screen, and allies are in other blues", 18, new Color("d3e2ea"));
        int side = 0, player = 0;
        var sides = new Dictionary<int, int> { [0] = 0 };
        for (int n = 0; n < seats.Length; n++)
        {
            int at = n;
            Seat seat = seats[n];
            bool plays = seat.Level != null;
            if (plays) player++;
            if (plays && !sides.ContainsKey(seat.Team)) sides[seat.Team] = ++side;
            HBoxContainer row = Place(player, $"Computer {n + 1}", plays ? sides[seat.Team] : -1, plays);
            Country(row, $"Country{n + 1}", seat.Country, () => PickCountry($"The country of computer {at + 1}", "More than one player may have the same", "One that nobody else has, an enemy most likely of the other union", seat.Country, id => { MatchChoice.SetSeat(at, seat with { Country = id }); OpenPlayers(); }), plays);
            Button[] levels = Menu.Choice(row, ["Closed", .. Enum.GetNames<BotLevel>()], plays ? (int)seat.Level! + 1 : 0, level => Change(() => MatchChoice.SetSeat(at, seat with { Level = level == 0 ? null : (BotLevel)(level - 1) })), LevelWide, 42, 17);
            for (int k = 0; k < levels.Length; k++) levels[k].Name = $"Level{n + 1}{(k == 0 ? "Closed" : (BotLevel)(k - 1))}";
            Button[] teams = Menu.Choice(row, [.. Enumerable.Range(1, MatchChoice.Teams).Select(t => $"{t}")], plays ? seat.Team : -1, team => Change(() => MatchChoice.SetSeat(at, seat with { Team = team })), TeamWide, 42, 17);
            for (int k = 0; k < teams.Length; k++) (teams[k].Name, teams[k].Disabled) = ($"Team{n + 1}{k + 1}", !plays);
        }
        HBoxContainer foot = Menu.Row(body, 14);
        foot.CustomMinimumSize = new Vector2(0, 28);
        Menu.Words(foot, $"{MatchChoice.Line}.", 20, Menu.Gold, Look.Strong);
        Menu.Words(foot, note != "" ? note : shared ? "" : "Team 1 is yours. Allies start beside each other", 19, note != "" ? new Color("ff9a86") : new Color("d3e2ea"));

        void Change(Func<bool> change)
        {
            bool done = change();
            // The button that was pressed goes away with the window, so not before its signal is over.
            Callable.From(() => OpenPlayers(done ? "" : "Somebody has to play against you")).CallDeferred();
        }

        HBoxContainer Place(int of, string name, int team, bool plays)
        {
            HBoxContainer row = Menu.Row(rows, 14);
            row.CustomMinimumSize = new Vector2(0, 42);
            Control sign = team >= 0 ? new SignMark(team) : new Control();
            sign.CustomMinimumSize = new Vector2(24, 24);
            row.AddChild(sign);
            Label label = Menu.Words(row, name, 20, plays ? team == 0 ? Sides.ColourOf(of).Lightened(0.15f) : Menu.Ink : Menu.Quiet, Look.Strong);
            label.CustomMinimumSize = new Vector2(NameWide - 8, 0);
            return row;
        }

        void Country(HBoxContainer row, string name, string country, Action change, bool plays = true)
        {
            var key = new CountryKey(Nation.Find(country), plays) { Name = name, CustomMinimumSize = new Vector2(CountryWide, 42), Disabled = !plays };
            key.Pressed += () => { Main.Click(); _window?.QueueFree(); change(); };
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
            Look.Plain(this, new Vector2(frame.End.X + 10, Size.Y / 2 + 7), plays ? nation?.Name ?? "Surprise" : "", 19, ink, font: Look.Strong);
            if (plays) Look.Icon(this, "right", new Vector2(Size.X - 16, Size.Y / 2), 18, IsHovered() ? Colors.White : Menu.Sea);
        }
    }
}
