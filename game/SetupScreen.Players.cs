using Godot;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

// Who plays: how well the computers play, the usual matches with one press, and a band for each computer. docs/teams.md, "The choice before the match".
public sealed partial class SetupScreen
{
    private protected override void FillSides()
    {
        Sides.Choose(MatchChoice.Setup(1)); // the signs are those of the match
        if (MatchChoice.Survival) FillWaves(); else if (MatchChoice.Isle) FillIsle(); else FillComputers();
    }

    private void Change(Func<string> change)
    {
        _note = change();
        // The button that was pressed goes away, so not before its signal is over.
        Callable.From(() => { Refresh(); Fill(); }).CallDeferred();
    }

    private void FillComputers()
    {
        Seat[] seats = MatchChoice.Seats;
        Seat[] open = [.. seats.Where(s => s.Level != null)];

        // A new player has keys, everybody else fields above the coast.
        BotLevel?[] plays = [.. open.Select(s => s.Level).Distinct()];
        BotLevel? level = plays.Length == 1 ? plays[0] : null;
        (string Name, int[] Teams)[] forms = [.. Forms()];
        Seat[] first = [.. seats.TakeWhile(s => s.Level != null)];
        int form = first.Length != open.Length ? -1 : Array.FindIndex(forms, f => first.Select(s => s.Team).SequenceEqual(f.Teams));
        if (!_short)
        {
            FormField(form < 0 ? MatchChoice.Line : forms[form].Name, form);
            if (open.Length > 1) LevelField(level, TakeLevel); // that of a single one stands in his band
        }

        // ---- A band for each who plays, the player first, below the names of the sides ----
        int[] used = [0, .. open.Select(s => s.Team)];
        bool begins = true, nobody = open.Length > 1 && open.All(s => Nation.Find(s.Country) == null); // then the word stands once
        foreach (Group group in GroupsOf(used, 0))
        {
            Heading(group.Own, group.Name, group.Own || begins, nobody && !group.Own && begins ? T("Surprise") : "");
            if (group.Own) AddPlayer();
            else begins = false;
            for (int n = 0; n < seats.Length; n++) if (seats[n].Level != null && group.Teams.Contains(seats[n].Team)) AddComputer(n, seats[n], nobody);
        }
        if (!_short)
        {
            if (Array.FindIndex(seats, s => s.Level == null) is >= 0 and var free) AddMore(("AddComputer", T("One more computer"), () => Change(() => MatchChoice.SetSeat(free, seats[free] with { Level = MatchChoice.Level })))); // no text
            return;
        }

        VBoxContainer keys = Column(false, 12);
        LevelKeys(keys, "All", level, l => TakeLevel(l)); // no text
        var usual = new GridContainer { Columns = 2 };
        foreach (string gap in (ReadOnlySpan<string>)["h_separation", "v_separation"]) usual.AddThemeConstantOverride(gap, 8); // no text
        keys.AddChild(usual);
        for (int n = 0; n < forms.Length; n++)
        {
            (string name, int[] teams) = forms[n];
            Button key = Menu.Key(usual, name, () => TakeForm(teams), (Room - 56) / 2, Kit.Low, size: Kit.Text, option: true);
            (key.Name, key.SizeFlagsHorizontal) = (IdOf(teams), SizeFlags.ExpandFill);
            key.SetPressedNoSignal(n == form);
        }
    }

    /// <summary>Who plays: the usual matches, and survival, where all others are waves.</summary>
    /// <param name="now">Which of the usual ones it is, or -1.</param>
    private void FormField(string called, int now)
    {
        (string Name, int[] Teams)[] forms = [.. Forms()];
        (string Id, string Name, bool Now, Action Take)[] all = [.. forms.Select((f, n) => (IdOf(f.Teams), f.Name, n == now, (Action)(() => TakeForm(f.Teams)))), ("TeamSurvival", T("Survival"), MatchChoice.Survival, () => Change(() => { MatchChoice.SetSurvival(true); return ""; }))]; // no text
        SetField("TeamForm", "", called, under => OpenList(under, T("Who plays"), 1, // no text
            [.. all.Select(f => (f.Id, f.Name, "", true, f.Now, (Action<CanvasItem, Rect2>?)null, (Action)(() => { CloseList(); f.Take(); })))]))
            .SetMeta(Lists, all.Select(f => f.Name).ToArray());
    }

    private void TakeLevel(BotLevel level) => Change(() => { MatchChoice.SetLevel(level); return ""; });
    private void TakeForm(int[] teams) => Change(() => { MatchChoice.SetSurvival(false); MatchChoice.Arrange(teams); return ""; });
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

    /// <summary>The player himself: his country, his colour and place.</summary>
    private void AddPlayer()
    {
        Nation own = Nation.Find(MatchChoice.Country)!;
        AddBand(true, new Band { Name = "OwnCountry", Nation = own, Called = Shown(own.Name), Says = [(T("You"), Kit.Chosen)], Mine = true, HasDisc = !_short, Colour = MatchChoice.Colour, Start = MatchChoice.Start, Places = CanPlace }); // no text
    }

    private void AddComputer(int at, Seat seat, bool nobody)
    {
        Nation? nation = Nation.Find(seat.Country);
        AddBand(seat.Team == 0, new Band
        {
            Name = $"Country{at + 1}", Nation = nation, Called = nation != null ? Shown(nation.Name) : nobody && seat.Team != 0 ? "" : T("Surprise"), Which = at, Disabled = _short, // no text
            HasDisc = !_short, Colour = seat.Colour, Start = MatchChoice.StartOf(at + 1), Places = CanPlace, Says = _short ? [] : [(T(MatchChoice.NameOf((BotLevel)seat.Level!)), Kit.Rest)],
        });
    }

    // ---- The panel of one of them ----

    private protected override About? AboutOf(string band)
    {
        if (band == "OwnCountry") return new() // no text
        {
            Country = (MatchChoice.Country, false, id => Change(() => { MatchChoice.SetCountry(id); return ""; })), Facts = true,
            Colour = _short ? null : ColourOf(0), Place = _short || !CanPlace ? null : PlaceOf(0),
        };
        if (MatchChoice.Survival) return new() { Has = IsMine, Country = (MatchChoice.Enemy, true, id => Change(() => { MatchChoice.SetEnemy(id); return ""; })) };
        if (!band.StartsWith("Country") || !int.TryParse(band[7..], out int player) || player > MatchChoice.Seats.Length || MatchChoice.Seats[player - 1] is not { Level: { } level } seat) return null; // no text
        int at = player - 1;
        // The only one: he can stand in any row, and with another country he moves to the first.
        if (!MatchChoice.Many) return new()
        {
            Has = IsMine,
            Country = (MatchChoice.Enemy, true, id => Change(() => { MatchChoice.SetEnemy(id); _about = "Country1"; return ""; })), Levels = LevelsOf(level, TakeLevel), Colour = ColourOf(player), Place = CanPlace ? PlaceOf(player) : null, // no text
        };
        int[] used = [0, .. MatchChoice.Seats.Where(s => s.Level != null).Select(s => s.Team)];
        return new()
        {
            Has = IsMine,
            Country = (seat.Country, true, id => Put(s => s with { Country = id })), Levels = LevelsOf(level, l => Put(s => s with { Level = l })), Colour = ColourOf(player), Place = CanPlace ? PlaceOf(player) : null,
            Sides = SidesOf(seat.Team, 0, used, MatchChoice.Teams, t => Put(s => s with { Team = t })), Away = (T("Send away"), () => Put(s => s with { Level = null })),
        };

        static bool IsMine(string country) => country == MatchChoice.Country;
        void Put(Func<Seat, Seat> change) => Change(() => MatchChoice.SetSeat(at, change(MatchChoice.Seats[at])));
    }

    private (int?, bool, Func<int, (string, bool)>, Action<int?>) ColourOf(int player)
    {
        bool plain = player == 0 && Settings.Has(Habit.PlainSides); // while every side has its fixed colour nobody can choose his own
        return (MatchChoice.ColourOf(player), player > 0, c => MatchChoice.HolderOfColour(c) is >= 0 and var h && h != player ? (MatchChoice.NameOf(h), false) : ("", !plain), to => Change(() => { MatchChoice.SetColour(player, to); return ""; }));
    }

    private (int?, Func<int, (string, bool, int?)>, Action<int?>) PlaceOf(int player) =>
        (MatchChoice.StartOf(player), p => MatchChoice.HolderOfStart(p) is >= 0 and var h && h != player ? (MatchChoice.NameOf(h), true, MatchChoice.ColourOf(h)) : ("", true, null), to => Change(() => MatchChoice.SetStart(player, to)));
}
