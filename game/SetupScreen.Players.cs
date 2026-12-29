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
        ClearSides();
        foreach (Node old in _fields.GetChildren()) { _fields.RemoveChild(old); old.QueueFree(); }
        Sides.Choose(MatchChoice.Setup(1)); // the signs are those of the match
        if (MatchChoice.Survival) FillWaves(); else if (MatchChoice.Isle) FillIsle(); else FillComputers();
        Arrange();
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
        Seat[] open = [.. seats.Where(s => s.Level != null)];

        // A new player has keys, everybody else two fields above the coast.
        BotLevel?[] plays = [.. open.Select(s => s.Level).Distinct()];
        BotLevel? level = plays.Length == 1 ? plays[0] : null;
        (string Name, int[] Teams)[] forms = [.. Forms()];
        Seat[] first = [.. seats.TakeWhile(s => s.Level != null)];
        int form = first.Length != open.Length ? -1 : Array.FindIndex(forms, f => first.Select(s => s.Team).SequenceEqual(f.Teams));
        if (!_short)
        {
            Button teams = SetField("TeamForm", "", form < 0 ? MatchChoice.Line : forms[form].Name, [.. forms.Select(f => f.Name), MatchChoice.Line], under => OpenList(under, T("Who plays"), 1, // no text
                [.. forms.Select((f, n) => (IdOf(f.Teams), f.Name, "", true, n == form, (Action<CanvasItem, Rect2>?)null, (Action)(() => TakeForm(f.Teams))))]));
            teams.SetMeta(Lists, forms.Select(f => f.Name).ToArray());
            string[] names = [.. MatchChoice.LevelNames.Select(n => T(n))];
            SetField("LevelOfAll", T("Level"), level is { } same ? T(MatchChoice.NameOf(same)) : T("Mixed", "levels"), [.. names, T("Mixed", "levels")], under => OpenList(under, T("Level"), 1, // no text
                [.. Enum.GetValues<BotLevel>().Select(l => ($"All{l}", T(MatchChoice.NameOf(l)), "", true, l == level, (Action<CanvasItem, Rect2>?)null, (Action)(() => TakeLevel(l))))])) // no text
                .SetMeta(Lists, names);
        }

        // ---- A band for each who plays, the player first, below the names of the sides ----
        int[] used = [0, .. open.Select(s => s.Team)];
        bool begins = true, nobody = open.Length > 1 && open.All(s => Nation.Find(s.Country) == null); // then the word stands once
        foreach (Group group in GroupsOf(used, 0))
        {
            HBoxContainer head = Heading(group.Own, group.Name, group.Own || begins, nobody && !group.Own && begins ? T("Surprise") : "");
            if (group.Own) AddPlayer();
            else if (begins) { begins = false; if (!_short) AddMore(head); }
            for (int n = 0; n < seats.Length; n++) if (seats[n].Level != null && group.Teams.Contains(seats[n].Team)) AddComputer(n, seats[n], used, nobody);
        }
        if (!_short) return;

        VBoxContainer keys = Under(false, new VBoxContainer { MouseFilter = MouseFilterEnum.Ignore });
        keys.AddThemeConstantOverride("separation", 12); // no text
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

    /// <summary>The levels as keys beside each other, for a page or a kind of match that has no field for them.</summary>
    private void LevelKeys(Container into, string id, BotLevel? now, Action<BotLevel> take)
    {
        int size = LevelNamesIn((Room - 72) / 4 - 32, _tight ? Kit.Small : Kit.Text), across = size < Kit.Small ? 2 : 4; // long words stand in two rows
        if (across == 2) size = Kit.Text;
        var levels = new GridContainer { Columns = across };
        foreach (string gap in (ReadOnlySpan<string>)["h_separation", "v_separation"]) levels.AddThemeConstantOverride(gap, 8); // no text
        into.AddChild(levels);
        var group = new ButtonGroup();
        foreach (BotLevel level in Enum.GetValues<BotLevel>())
        {
            Button key = Menu.Key(levels, T(MatchChoice.NameOf(level)), () => take(level), (Room - 48 - 8 * (across - 1)) / across, across == 2 ? Kit.Low : Kit.High, size: size, option: true);
            (key.Name, key.ButtonGroup) = ($"{id}{level}", group); // no text
            key.SetPressedNoSignal(level == now);
        }
    }

    /// <summary>One size of letters for all levels, however long one of them is.</summary>
    private static int LevelNamesIn(float room, int size) => MatchChoice.LevelNames.Min(n => Menu.Letters(T(n), size, room, Look.Strong));

    /// <summary>A firm field above the coast. Where its value does not say what it sets, a word stands before it.</summary>
    /// <param name="all">What can stand in it: it is as wide as the longest of them.</param>
    private Button SetField(string id, string sets, string word, string[] all, Action<Control> open)
    {
        float most = (Size.X - 2 * (Room + Slant) - 60) / 2, before = sets == "" ? 0 : Look.Wide(Shown(sets), Kit.Text, Look.Letters) + 12;
        float wide = Math.Clamp(all.Max(w => Look.Wide(Shown(w), Kit.Title, Look.Strong)) + before + 56, 180, most);
        return Field(_fields, id, wide, true, (on, room) =>
        {
            if (sets != "") Look.Plain(on, new Vector2(room.Position.X + 12, room.GetCenter().Y + Kit.Text * 0.36f), sets, Kit.Text, Kit.Quiet);
            float left = room.Position.X + 12 + before;
            int size = Menu.Letters(word, Kit.Title, room.End.X - left - 4, Look.Strong, true);
            Look.Plain(on, new Vector2(left, room.GetCenter().Y + size * 0.36f), word, size, Kit.Rest, font: Look.Strong);
        }, open, firm: true);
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
    private void AddMore(HBoxContainer head)
    {
        Seat[] seats = MatchChoice.Seats;
        if (Array.FindIndex(seats, s => s.Level == null) is not (>= 0 and var free)) return;
        float room = Room - 72 - Look.Wide(head.GetChild<Label>(0).Text, Kit.Title, Look.Title) - (head.GetChildCount() > 1 ? Look.Wide(head.GetChild<Label>(1).Text, Kit.Text, Look.Strong) + 12 : 0);
        string words = T("One more computer");
        Button key = Menu.Key(head, words, () => Change(() => MatchChoice.SetSeat(free, seats[free] with { Level = MatchChoice.Level })), Math.Min(room, Look.Wide(Shown(words).Caps(), Kit.Small, Look.Title) + 72), Kit.Low, size: Kit.Small, icon: "plus");
        (key.Name, key.SizeFlagsVertical) = ("Add", SizeFlags.ShrinkCenter); // no text
    }

    /// <summary>The player himself: his country, his colour and place.</summary>
    private void AddPlayer()
    {
        Nation own = Nation.Find(MatchChoice.Country)!;
        var band = new Band(own, Shown(own.Name), T("You"), Held, PickOwn) { Mine = true };
        AddBand(true, band);
        band.AddKey("OwnCountry"); // no text
        if (!_short) Wishes(band, 0);
    }

    private void AddBand(bool own, Band band)
    {
        (own ? _own : _foes).AddChild(band);
        (own ? _ownParts : _foeParts).Add((band, -1));
    }

    private void AddComputer(int at, Seat seat, int[] used, bool nobody)
    {
        bool many = MatchChoice.Many;
        string id = $"Country{at + 1}"; // no text
        Nation? nation = Nation.Find(seat.Country);
        void Country()
        {
            _row = id;
            if (!many) PickCountry(T("Who plays against you?"), true, MatchChoice.Enemy, id => { MatchChoice.SetEnemy(id); Close(); });
            else PickCountry(MatchChoice.NameOf(at + 1), true, seat.Country, id => { MatchChoice.SetSeat(at, MatchChoice.Seats[at] with { Country = id }); Close(); });
        }
        var band = new Band(nation, nation == null ? nobody ? "" : T("Surprise") : Shown(nation.Name), null, Held, _short ? null : Country) { Which = at };
        AddBand(seat.Team == 0, band);
        if (_short) return;
        band.AddKey(id);
        string plays = T(MatchChoice.NameOf((BotLevel)seat.Level!));
        int letters = LevelNamesIn(Level - 40, Kit.Text);
        Field(band, $"Level{at + 1}", 0, true, (on, room) => PaintLevel(on, room, plays, letters, band.Ends), under => OpenList(under, MatchChoice.NameOf(at + 1), 2, // no text
            [.. Enum.GetValues<BotLevel>().Select(l => ($"Level{at + 1}{l}", T(MatchChoice.NameOf(l)), "", true, seat.Level == l, (Action<CanvasItem, Rect2>?)null, (Action)(() => { if (many) Change(() => MatchChoice.SetSeat(at, seat with { Level = l })); else TakeLevel(l); })))])); // no text
        band.Line(Level);
        Wishes(band, at + 1);
        if (!many) return; // somebody has to play against him
        SideField(band, $"TeamOf{at + 1}", $"Team{at + 1}", true, MatchChoice.NameOf(at + 1), seat.Team, 0, used, MatchChoice.Teams, _ => "", t => Change(() => MatchChoice.SetSeat(at, seat with { Team = t }))); // no text
        band.Line(Kit.Low);
        AwayKey(band, $"Level{at + 1}Closed", () => Change(() => MatchChoice.SetSeat(at, seat with { Level = null }))); // no text
        band.Line(Cross);
    }

    private static void PaintLevel(CanvasItem on, Rect2 room, string word, int letters, bool ends) =>
        Look.Plain(on, new Vector2(ends ? room.End.X - 9 : room.Position.X + 8, room.GetCenter().Y + letters * 0.36f), word, letters, Kit.Rest, ends ? HorizontalAlignment.Right : HorizontalAlignment.Left, Look.Strong);

    private float Level => _tight ? 116 : 122;

    /// <summary>The field for the colour and the start place of a computer, or of the player: then the colour is not left to chance.</summary>
    private void Wishes(Band band, int player)
    {
        bool mine = player == 0, plain = mine && Settings.Has(Habit.PlainSides); // while every side has its fixed colour nobody can choose his own
        DiscField(band, $"Colour{player}", Spot, true, mine ? T("You") : MatchChoice.NameOf(player), mine ? MatchChoice.Colour : MatchChoice.ColourOf(player), MatchChoice.StartOf(player), MatchChoice.CanPlace ? MatchChoice.Plan.Starts.Length : 0, !mine, // no text
            c => MatchChoice.HolderOfColour(c) is >= 0 and var h && h != player ? (MatchChoice.NameOf(h), false) : ("", !plain),
            p => MatchChoice.HolderOfStart(p) is >= 0 and var h && h != player ? (MatchChoice.NameOf(h), true, MatchChoice.ColourOf(h)) : ("", true, null), Colour, Start, mine, 24);
        band.Disc();

        void Colour(int? to) => Change(() => { MatchChoice.SetColour(player, to); return ""; });
        void Start(int? to) => Change(() => MatchChoice.SetStart(player, to));
    }
}
