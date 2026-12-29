using Godot;
using TidebreakWars.Rules;
using TidebreakWars.Together;

namespace TidebreakWars.Game;

// The rows of the table: one for each person, computer and free place.
public sealed partial class TogetherScreen
{
    private static Color ShadeOf(Chair chair) => chair.Colour >= 0 ? Sides.Shade(chair.Colour) : Open;

    /// <summary>A person has the name that he typed, a computer that of its country.</summary>
    private static string NameOf(Chair[] all, int chair) =>
        all[chair].Kind == ChairKind.Person ? all[chair].Name : Nation.Find(all[chair].Country) is { } nation ? Shown(nation.Name) : T($"Computer {all.Take(chair + 1).Count(c => c.Kind == ChairKind.Computer)}");

    private void FillChairs()
    {
        CloseList();
        string focused = _row != "" ? _row : Focused;
        _row = "";
        foreach (Node old in _rows!.GetChildren()) { _rows.RemoveChild(old); old.QueueFree(); }
        Chair[] chairs = _shown!.Chairs;
        AddKinds();
        HBoxContainer top = Menu.Row(_rows, 12);
        top.CustomMinimumSize = new Vector2(0, Kit.Low);
        Menu.Heading(top, T("Who plays"), Kit.Title).SizeFlagsHorizontal = SizeFlags.ExpandFill;
        // The cups stand in the rows. Which match gave them is behind this key.
        if (IsHost) AddQuiet(top, chairs);
        if (_session!.Evening is { IsEmpty: false }) Menu.Key(top, T("Last matches"), OpenCups, 0, Kit.Low, size: Kit.Small, icon: "best").Name = "Cups"; // no text
        VBoxContainer list = Menu.Column(_rows, _tight ? 4 : 8);
        int[] shown = ChairsShown(chairs);
        bool plan = _shown.Race == null && _shown.Tourney != null; // it needs room below
        _high = plan ? _tight ? Kit.Low : Kit.High : _shown.Story != null ? Kit.Tall : RowHigh(shown.Length);
        _grouped = _shown.Race == null && _shown.Story == null && !plan;
        int[] used = [.. shown.Select(n => chairs[n].Team)];
        // When nobody knows any of the computers the word stands once, beside the name of a side.
        Chair[] computers = [.. shown.Select(n => chairs[n]).Where(c => c.Kind == ChairKind.Computer)];
        _nobody = _grouped && computers.Length > 1 && computers.All(c => Nation.Find(c.Country) == null);
        bool told = !_nobody;
        if (_grouped)
            foreach (Group group in GroupsOf(used, Mine.Team))
            {
                bool tells = !told && computers.Any(c => group.Teams.Contains(c.Team));
                told |= tells;
                SideHead(list, group.Name, group.Own, tells ? T("Surprise") : "");
                foreach (int n in shown) if (group.Teams.Contains(chairs[n].Team)) AddChair(list, n, chairs[n]);
            }
        else foreach (int n in shown) AddChair(list, n, chairs[n]);
        if (_shown.Waves != null) SideHead(list, T("Enemies"), false);
        AddAway(_rows);
        if (IsHost && Array.FindIndex(chairs, c => c.Kind == ChairKind.Closed) is >= 0 and var free)
        {
            HBoxContainer more = Menu.Row(_rows, 8);
            More("AddPerson", T("One more person"), new Chair(ChairKind.Open, TeamFor(chairs)));
            if (_shown.Race == null) More("AddComputer", T("One more computer"), new Chair(ChairKind.Computer, TeamFor(chairs), Level: LevelNow(chairs))); // it would only look on at a race
            void More(string id, string name, Chair chair) => MoreKey(more, id, name, () => _session!.SetChair(free, chair));
        }
        if (_shown.Story is { } tale) AddBriefing(tale);
        AddPlan();
        if (_shown.Story == null && !plan) Share(list, Beside());
        Reach(this);
        FocusOn(focused);
    }

    private float _high; // of a row
    private bool _nobody; // of the computers is known
    private bool _grouped; // the rows stand below the names of the sides

    /// <summary>What is seen below few rows: who comes for all of them, the enemies, the others in a race, or while nobody is there yet the own army.</summary>
    private Control Beside()
    {
        if (_shown!.Frame.Isle) return new IslePicture();
        if (_shown.Waves is { } waves) return new Rivals([(Nation.Find(waves.Country), null)]);
        (Nation?, Color?)[] others = [.. _shown.Chairs.Where((c, n) => c.Plays && n != _session!.Chair && (_shown.Race != null ? c.Kind == ChairKind.Person : c.Team != Mine.Team)).Select(c => (Nation.Find(c.Country), c.Colour >= 0 ? ShadeOf(c) : (Color?)null))];
        if (others.Length > 0) return new Rivals(others);
        var own = new SetupScreen.OwnPicture();
        own.Show(Nation.Find(Mine.Country) ?? Nation.Find(MatchChoice.Country)!);
        return own;
    }

    // A new one goes to the team with the fewest, but to a team of his own while nobody shares one.
    private int TeamFor(Chair[] chairs)
    {
        int teams = MapFile.PlacesOf(_shown!.Frame.Map);
        int[] sizes = [.. Enumerable.Range(0, teams).Select(t => chairs.Count(c => c.Kind != ChairKind.Closed && c.Team == t))];
        bool shares = sizes.Any(s => s > 1);
        return Enumerable.Range(0, teams).Where(t => !shares || sizes[t] > 0).MinBy(t => sizes[t]);
    }

    private static BotLevel LevelNow(Chair[] chairs) => chairs.FirstOrDefault(c => c.Kind == ChairKind.Computer)?.Level ?? MatchChoice.Level;

    /// <summary>What the kind of match asks: the teams in a field beside the heading, or in a row under it how strong the enemy is, or what is played in the tournament.</summary>
    private void AddQuiet(HBoxContainer top, Chair[] chairs)
    {
        if (_shown!.Waves is { } waves) AddWaves(waves);
        else if (_shown.Story is { } story) AddTale(story);
        else if (_shown.Running != null) AddDuels();
        else if (_shown.Race == null) AddTeams(top, chairs);
    }

    /// <summary>The usual teams with one press: against each other, or side by side against as many computers.</summary>
    private void AddTeams(HBoxContainer top, Chair[] chairs)
    {
        int[] people = Seats(chairs), teams = [.. people.Select(n => chairs[n].Team)], all = [.. chairs.Where(c => c.Kind != ChairKind.Closed).Select(c => c.Team)];
        int sides = all.Distinct().Count();
        bool computers = chairs.Any(c => c.Kind == ChairKind.Computer);
        var forms = new List<(string Id, string Name, bool Chosen, Action Press)>();
        Form("UsualApart", T("Against each other"), people.Length > 1 && sides == all.Length, () => Arrange(n => n, 0));
        Form("UsualSide", T("Together against computers"), computers && teams.Distinct().Count() == 1 && chairs.All(c => c.Kind != ChairKind.Computer || c.Team != teams[0]), () => Arrange(_ => 0, Math.Min(people.Length, chairs.Length - people.Length)));
        if (people.Length > 3) Form("UsualHalves", T("Two teams"), sides == 2 && teams.Distinct().Count() == 2, () => Arrange(n => n % 2, 0));
        if (_session!.Evening is { IsEmpty: false } && sides > 1 && chairs.Count(c => c.Kind == ChairKind.Person) > 2) Form("NextTeams", T("Mix the teams"), false, MixTeams);
        // Other teams than the usual ones are said by their sizes, as on the set-up.
        string now = forms.FirstOrDefault(f => f.Chosen).Name ?? (sides == 1 ? T("All are in one team") : all.GroupBy(t => t).OrderBy(t => t.Key != Mine.Team).Select(t => $"{t.Count()}").Aggregate((some, team) => T($"{some} against {team}")));
        WordField(top, "TeamForm", _tight ? 270 : 320, true, now, under => OpenList(under, T("Who plays"), 1, // no text
            [.. forms.Select(f => (f.Id, f.Name, "", true, f.Chosen, (Action<CanvasItem, Rect2>?)null, (Action)(() => { CloseList(); if (!f.Chosen) f.Press(); })))]));

        void Form(string id, string name, bool chosen, Action press) => forms.Add((id, name, chosen, press));
    }

    /// <summary>The chairs of the people, also of those who are still awaited.</summary>
    private static int[] Seats(Chair[] chairs) => [.. Enumerable.Range(0, chairs.Length).Where(n => chairs[n].Kind is ChairKind.Person or ChairKind.Open)];

    /// <param name="team">The team of the first person, the second, and so on.</param>
    /// <param name="against">So many computers play against them.</param>
    /// <param name="kind">What is played after survival or a mission, when it is not a match with bases.</param>
    private void Arrange(Func<int, int> team, int against, Action? kind = null)
    {
        Chair[] chairs = _shown!.Chairs;
        int[] people = Seats(chairs);
        BotLevel level = LevelNow(chairs);
        bool story = _shown.Story != null;
        if (_shown.Waves != null || story)
        {
            // There are more places again. The new table comes only with the next letter, so they are counted here.
            TakeMap(kind ?? (() => MatchChoice.SetBases(true)));
            int room = MapFile.PlacesOf(MatchChoice.Map) is var starts && starts == 2 ? 4 : starts;
            chairs = [.. chairs, .. Enumerable.Range(chairs.Length, Math.Max(0, room - chairs.Length)).Select(n => new Chair(ChairKind.Closed, n))];
        }
        for (int n = 0, person = 0; n < chairs.Length; n++)
            if (people.Contains(n)) _session!.SetChair(n, (story && chairs[n].Kind == ChairKind.Open ? new Chair(ChairKind.Open, 0) : chairs[n]) with { Team = team(person++) }); // nobody waits for the country of a mission any more
            else _session!.SetChair(n, against-- > 0 ? new Chair(ChairKind.Computer, 1, chairs[n].Kind == ChairKind.Computer ? chairs[n].Country : Table.Any, Level: level) : new Chair(ChairKind.Closed, n));
    }

    /// <summary>The waves need a start place too: a coast with too few gives way to the one beside it, or somebody would lose his chair.</summary>
    private void TakeSurvival(int seats)
    {
        int wanted = Math.Min(seats, Table.MostDefenders) + 1;
        TakeMap(() =>
        {
            MatchChoice.SetSurvival(true);
            if (NewCoast.Coast.NumberOf(MatchChoice.Map) is { } number && MapFile.PlacesOf(MatchChoice.Map) < wanted) MatchChoice.SetCoast(NewCoast.Coast.Suited(number, wanted, alone: false));
        });
    }

    /// <summary>How strong the waves are, and whose colours they have.</summary>
    private void AddWaves(WaveSide waves)
    {
        HBoxContainer row = Menu.Row(_rows!, 8);
        BotLevel[] all = Enum.GetValues<BotLevel>();
        Button[] keys = Menu.Choice(row, [.. all.Select(MatchChoice.NameOf)], (int)waves.Level, n => _session!.SetFrame(_session.Table!.Frame, waves with { Level = all[n] }), high: Kit.Low, size: Kit.Text);
        keys[0].GetParent<Control>().SizeFlagsHorizontal = SizeFlags.ExpandFill;
        for (int n = 0; n < keys.Length; n++) keys[n].Name = $"Waves{all[n]}"; // no text
        if (!_shown!.Frame.Isle && SharedBest.Of(_shown.Frame.Map, waves.Level, _shown.Chairs.Count(c => c.Plays), _shown.Frame.UnlimitedMoney) is > 0 and var best) Menu.Words(row, T($"Best together: {best}"), Kit.Small, Kit.Quiet, Look.Strong);
    }

    private void AddChair(VBoxContainer into, int at, Chair chair)
    {
        bool me = at == _session!.Chair, person = chair.Kind == ChairKind.Person, open = chair.Kind == ChairKind.Open, story = _shown!.Story != null, mayDress = !story && (me || IsHost && chair.Kind == ChairKind.Computer), mayTeam = me || IsHost;
        RowPlate row = Plate(into, _high, !_grouped ? null : chair.Team == Mine.Team ? Kit.Ally : Kit.Enemy);
        var key = open ? (Button)new OpenKey() : new FaceKey(Nation.Find(chair.Country), person ? chair.Name : _nobody && chair.Kind == ChairKind.Computer ? "" : null) { Which = at, Mine = me, Won = () => person ? CupsOf(at) : default };
        (key.Name, key.CustomMinimumSize, key.SizeFlagsHorizontal, key.Disabled) = ($"Country{at}", new Vector2(150, 0), SizeFlags.ExpandFill, !mayDress || open); // no text
        key.Pressed += () =>
        {
            Main.Click();
            _row = key.Name;
            PickCountry(person ? chair.Name : NameOf(_shown!.Chairs, at), true, Now(at).Country, id =>
            {
                if (id != Now(at).Country) { Put(at, Now(at) with { Country = id }); if (me && id != Table.Any) MatchChoice.SetCountry(id); }
                Close();
            });
        };
        row.AddChild(key);

        // Who sits here: for the host a list, for a person how far away he is.
        const float wide = 152;
        if (person) row.AddChild(new ReadyMark(chair.Ready, at == 0) { CustomMinimumSize = new Vector2(wide, 0) });
        else WordField(row, $"Who{at}", wide, IsHost && !story && _shown.Race == null, open ? T("Person") : T(MatchChoice.NameOf(chair.Level)), // no text
                under => OpenList(under, T("Who plays"), 1,
                [
                    ("PickPerson", T("Person"), "", true, open, (Action<CanvasItem, Rect2>?)((on, room) => Look.Icon(on, "person", room.GetCenter(), 24, Open)), () => { CloseList(); Put(at, new Chair(ChairKind.Open, Now(at).Team)); }), // no text
                    .. Enum.GetValues<BotLevel>().Select(l => ($"Pick{l}", T(MatchChoice.NameOf(l)), "", true, !open && chair.Level == l, (Action<CanvasItem, Rect2>?)((on, room) => Look.Icon(on, "gear", room.GetCenter(), 24, Open)), (Action)(() => { CloseList(); Put(at, Now(at) with { Kind = ChairKind.Computer, Level = l }); }))), // no text
                ]), open ? "person" : "gear"); // no text

        if (story) { AddPart(row, at); return; }
        if (_shown.Race != null) { AddRacer(row, at, chair); return; }

        int places = MapFile.PlacesOf(_shown!.Frame.Map);
        string whose = open ? T("Person") : NameOf(_shown.Chairs, at);
        if (open) Blank(row, Spot);
        else DiscField(row, $"Colour{at}", Spot, mayDress, whose, chair.Colour < 0 ? null : chair.Colour, chair.Start < 0 || _shown.Frame.Isle ? null : chair.Start, places > 2 && !_shown.Frame.Isle ? places : 0, !me, // no text
            c => Holder(o => o.Colour == c) is >= 0 and var has && has != at ? (NameOf(_shown.Chairs, has), false) : ("", true),
            p => Holder(o => o.Start == p) is >= 0 and var has && has != at ? (NameOf(_shown.Chairs, has), _shown.Chairs[has].Kind == ChairKind.Computer, _shown.Chairs[has].Colour is >= 0 and var shade ? shade : null) : ("", true, null),
            c => Put(at, Now(at) with { Colour = c ?? -1 }), p => Put(at, Now(at) with { Start = p ?? -1 }), me);
        // Against waves all are on one side.
        int[] used = [.. _shown.Chairs.Where(c => c.Kind != ChairKind.Closed).Select(c => c.Team)];
        if (_shown.Waves == null) SideField(row, $"TeamOf{at}", "Team", mayTeam, whose, chair.Team, Mine.Team, used, places, // no text
            t => string.Join(", ", Enumerable.Range(0, _shown.Chairs.Length).Where(n => n != at && _shown.Chairs[n].Plays && _shown.Chairs[n].Team == t).Select(n => NameOf(_shown.Chairs, n))), t => { CloseList(); Put(at, Now(at) with { Team = t }); });
        else Blank(row, Team);
        if (!IsHost) return;
        if (at == 0) { Blank(row, Cross); return; }
        AwayKey(row, $"Close{at}", () => { if (person) AskToSendAway(at, chair.Name); else _session.SetChair(at, new Chair(ChairKind.Closed, chair.Team)); }); // no text

        int Holder(Predicate<Chair> has) => Array.FindIndex(_shown!.Chairs, c => c.Plays && has(c));
    }

    // Others may have changed the table since the list was opened.
    private Chair Now(int at) => _session!.Table!.Chairs[at];

    private void Put(int at, Chair chair)
    {
        if (at == _session!.Chair) Wish(chair); else _session.SetChair(at, chair);
    }

    private void AskToSendAway(int at, string name)
    {
        NoteOpener();
        (_window, VBoxContainer body) = Menu.Question(this, T($"Send {name} away?"), 620, Close);
        HBoxContainer keys = Menu.Row(body, 14);
        Menu.Key(keys, T("No"), Close, 200, 56, size: 24).SizeFlagsHorizontal = SizeFlags.ExpandFill;
        Button yes = Menu.Key(keys, T("Send away"), () => { if (Now(at) is { Kind: ChairKind.Person } now && now.Name == name) _session!.SetChair(at, new Chair(ChairKind.Open, now.Team)); Close(); }, 260, 56, Menu.Kind.Danger, 24);
        (yes.Name, yes.SizeFlagsHorizontal) = ("SendAway", SizeFlags.ExpandFill); // no text
        Reach(_window);
    }

    private static float Breath => 0.6f + 0.3f * Mathf.Sin(Time.GetTicksMsec() / 500f);

    /// <summary>A place that waits for a person.</summary>
    private sealed partial class OpenKey : SetupScreen.Tile
    {
        public override void _Process(double delta) => QueueRedraw();

        protected override void Paint()
        {
            float light = Breath;
            Look.Icon(this, "person", new Vector2(Size.Y / 2 + 2, Size.Y / 2), Size.Y - 20, new Color(Kit.Quiet, light));
            Look.Plain(this, new Vector2((Size.Y - 6) * 1.05f + 33, Size.Y / 2 + 8), T("Waiting"), Kit.Text, Kit.Quiet, font: Look.Strong);
        }
    }

    /// <summary>Whether a person is ready. The host is the one who starts.</summary>
    internal sealed partial class ReadyMark(bool ready, bool host) : Control
    {
        /// <summary>For the self-test: everybody waits for him.</summary>
        public bool Waits => !host && !ready;

        public override void _Draw()
        {
            Look.Turn(this);
            string word = host ? T("Host") : ready ? T("Ready", "person") : T("Not ready");
            Color colour = host ? Kit.Quiet : ready ? Kit.Ally : Kit.Rest;
            PaintWord(this, new Rect2(4, 0, Size.X - 4, Size.Y), host ? "flag" : ready ? "check" : "wait", word, colour); // no text
            Look.Straight(this);
        }
    }
}
