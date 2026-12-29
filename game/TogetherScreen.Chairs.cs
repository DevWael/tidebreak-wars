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
        Menu.Heading(top, T("Who plays"), 28).SizeFlagsHorizontal = SizeFlags.ExpandFill;
        // The cups stand in the rows. Which match gave them is behind this key.
        if (_session!.Evening is { IsEmpty: false }) Menu.Key(top, T("Last matches"), OpenCups, 0, 38, size: 18, icon: "best", option: true).Name = "Cups"; // no text
        if (IsHost) AddQuiet(chairs);
        VBoxContainer list = Menu.Column(_rows, IsCrowded ? 3 : _tight ? 5 : 7);
        int[] shown = ChairsShown(chairs);
        _high = IsCrowded ? 38 : _shown.Race == null && _shown.Tourney != null || shown.Length > 6 ? _tight ? 46 : 62 : shown.Length > 4 || _shown.Story != null ? _tight ? 54 : 74 : _tight ? 64 : 86;
        foreach (int n in shown) AddChair(list, n, chairs[n]);
        AddAway(list);
        if (IsHost && Array.FindIndex(chairs, c => c.Kind == ChairKind.Closed) is >= 0 and var free)
        {
            HBoxContainer more = Menu.Row(list, 8);
            More("AddPerson", T("One more person"), new Chair(ChairKind.Open, TeamFor(chairs)));
            if (_shown.Race == null) More("AddComputer", T("One more computer"), new Chair(ChairKind.Computer, TeamFor(chairs), Level: LevelNow(chairs))); // it would only look on at a race
            void More(string id, string name, Chair chair) => Menu.Key(more, name, () => _session!.SetChair(free, chair), 0, _tight ? 40 : 44, size: 19, icon: "plus").Name = id;
        }
        if (_shown.Story is { } tale) AddBriefing(tale);
        AddPlan();
        Reach(this);
        FocusOn(focused);
    }

    private float _high; // of a row: few people have large ones

    // A new one goes to the team with the fewest, but to a team of his own while nobody shares one.
    private int TeamFor(Chair[] chairs)
    {
        int teams = MapFile.PlacesOf(_shown!.Frame.Map);
        int[] sizes = [.. Enumerable.Range(0, teams).Select(t => chairs.Count(c => c.Kind != ChairKind.Closed && c.Team == t))];
        bool shares = sizes.Any(s => s > 1);
        return Enumerable.Range(0, teams).Where(t => !shares || sizes[t] > 0).MinBy(t => sizes[t]);
    }

    private static BotLevel LevelNow(Chair[] chairs) => chairs.FirstOrDefault(c => c.Kind == ChairKind.Computer)?.Level ?? MatchChoice.Level;

    /// <summary>One row under the heading, with what the kind of match asks: the teams, how strong the enemy is, or what is played in the tournament.</summary>
    private void AddQuiet(Chair[] chairs)
    {
        if (_shown!.Waves is { } waves) AddWaves(waves);
        else if (_shown.Story is { } story) AddTale(story);
        else if (_shown.Running != null) AddDuels();
        else if (_shown.Race == null) AddTeams(chairs);
    }

    /// <summary>The usual teams with one press: against each other, or side by side against as many computers.</summary>
    private void AddTeams(Chair[] chairs)
    {
        int[] people = Seats(chairs), teams = [.. people.Select(n => chairs[n].Team)], all = [.. chairs.Where(c => c.Kind != ChairKind.Closed).Select(c => c.Team)];
        int sides = all.Distinct().Count();
        bool computers = chairs.Any(c => c.Kind == ChairKind.Computer);
        HBoxContainer row = Menu.Row(_rows!, 6);
        var group = new ButtonGroup();
        Key("UsualApart", T("Against each other"), people.Length > 1 && sides == all.Length, () => Arrange(n => n, 0));
        Key("UsualSide", T("Together against computers"), computers && teams.Distinct().Count() == 1 && chairs.All(c => c.Kind != ChairKind.Computer || c.Team != teams[0]), () => Arrange(_ => 0, Math.Min(people.Length, chairs.Length - people.Length)));
        if (people.Length > 3) Key("UsualHalves", T("Two teams"), sides == 2 && teams.Distinct().Count() == 2, () => Arrange(n => n % 2, 0));
        if (_session!.Evening is { IsEmpty: false } && sides > 1 && chairs.Count(c => c.Kind == ChairKind.Person) > 2) Key("NextTeams", T("Mix the teams"), false, MixTeams).ToggleMode = false;

        Button Key(string id, string name, bool chosen, Action press)
        {
            Button key = Menu.Key(row, name, () => { if (!chosen) press(); }, 0, _tight ? 38 : 42, size: _tight ? 17 : 18, option: true);
            (key.Name, key.SizeFlagsHorizontal, key.ButtonGroup) = (id, SizeFlags.ExpandFill, id == "NextTeams" ? null : group);
            key.SetPressedNoSignal(chosen);
            return key;
        }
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
        if (_shown.Waves != null || _shown.Story != null)
        {
            // There are more places again. The new table comes only with the next letter, so they are counted here.
            TakeMap(kind ?? (() => MatchChoice.SetBases(true)));
            int room = MapFile.PlacesOf(_shown.Frame.Map) is var starts && starts == 2 ? 4 : starts;
            chairs = [.. chairs, .. Enumerable.Range(chairs.Length, Math.Max(0, room - chairs.Length)).Select(n => new Chair(ChairKind.Closed, n))];
        }
        for (int n = 0, person = 0; n < chairs.Length; n++)
            if (people.Contains(n)) _session!.SetChair(n, chairs[n] with { Team = team(person++) });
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
        Menu.Tag(row, T("Waves"), size: 20);
        BotLevel[] all = Enum.GetValues<BotLevel>();
        Button[] keys = Menu.Choice(row, [.. all.Select(MatchChoice.NameOf)], (int)waves.Level, n => _session!.SetFrame(_session.Table!.Frame, waves with { Level = all[n] }), high: _tight ? 40 : 44);
        for (int n = 0; n < keys.Length; n++) keys[n].Name = $"Waves{all[n]}"; // no text
        if (SharedBest.Of(_shown!.Frame.Map, waves.Level, _shown.Chairs.Count(c => c.Plays), _shown.Frame.UnlimitedMoney) is > 0 and var best) Menu.Words(row, T($"Best together: {best}"), 19, Menu.Quiet, Look.Strong);
    }

    /// <summary>Seven or eight at a table with a score, and the largest letters: lower rows, or the keys below go off the screen.</summary>
    private bool IsCrowded => _tight && _session!.Evening is { IsEmpty: false } && ChairsShown(_shown!.Chairs).Count() > 6;

    private void AddChair(VBoxContainer into, int at, Chair chair)
    {
        float high = _high, field = _tight ? 66 : 74;
        bool me = at == _session!.Chair, person = chair.Kind == ChairKind.Person, open = chair.Kind == ChairKind.Open, story = _shown!.Story != null, mayDress = !story && (me || IsHost && chair.Kind == ChairKind.Computer), mayTeam = me || IsHost;
        var plate = new PanelContainer();
        // My own row has the light of the sea around it.
        var ground = new StyleBoxFlat { BgColor = me ? new Color(0.12f, 0.37f, 0.53f, 0.55f) : new Color(0, 0, 0, 0), BorderColor = Menu.Sea };
        ground.SetBorderWidthAll(me ? 2 : 0);
        ground.SetCornerRadiusAll(4);
        ground.SetContentMarginAll(4);
        plate.AddThemeStyleboxOverride("panel", ground);
        into.AddChild(plate);
        HBoxContainer row = Menu.Row(plate, 6);
        var key = open ? (Button)new OpenKey() : new FaceKey(Nation.Find(chair.Country), person ? chair.Name : null) { Won = () => person ? CupsOf(at) : default };
        (key.Name, key.CustomMinimumSize, key.SizeFlagsHorizontal, key.Disabled) = ($"Country{at}", new Vector2(150, high), SizeFlags.ExpandFill, !mayDress || open); // no text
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
        float wide = _tight ? 124 : 136;
        if (person) row.AddChild(new ReadyMark(chair.Ready, at == 0) { CustomMinimumSize = new Vector2(wide, high) });
        else
        {
            Button who = Field(row, $"Who{at}", wide, IsHost && !story && _shown.Race == null, (on, room) => { string word = open ? T("Person") : T(MatchChoice.NameOf(chair.Level)); Look.Plain(on, new Vector2(room.Position.X + 6, room.GetCenter().Y + 7), word, Menu.Letters(word, 18, room.Size.X - 8, Look.Strong), Menu.Ink, font: Look.Strong); }, // no text
                under => OpenList(under, T("Who plays"), 1,
                [
                    ("PickPerson", T("Person"), "", true, open, (on, room) => Look.Icon(on, "person", room.GetCenter(), 24, Open), () => { CloseList(); Put(at, new Chair(ChairKind.Open, Now(at).Team)); }), // no text
                    .. Enum.GetValues<BotLevel>().Select(l => ($"Pick{l}", T(MatchChoice.NameOf(l)), "", true, !open && chair.Level == l, (Action<CanvasItem, Rect2>)((on, room) => Look.Icon(on, "gear", room.GetCenter(), 24, Open)), (Action)(() => { CloseList(); Put(at, Now(at) with { Kind = ChairKind.Computer, Level = l }); }))), // no text
                ]));
            who.CustomMinimumSize = new Vector2(wide, high);
        }

        if (story) { AddPart(row, at, high); return; }
        if (_shown.Race != null) { AddRacer(row, at, chair, high); return; }

        int places = MapFile.PlacesOf(_shown!.Frame.Map);
        string whose = open ? T("Person") : NameOf(_shown.Chairs, at);
        if (open) row.AddChild(new Control { CustomMinimumSize = new Vector2(field, high) });
        else DiscField(row, $"Colour{at}", field, mayDress, whose, chair.Colour < 0 ? null : chair.Colour, chair.Start < 0 ? null : chair.Start, places > 2 ? places : 0, !me, // no text
            c => Holder(o => o.Colour == c) is >= 0 and var has && has != at ? (NameOf(_shown.Chairs, has), false) : ("", true),
            p => Holder(o => o.Start == p) is >= 0 and var has && has != at ? (NameOf(_shown.Chairs, has), _shown.Chairs[has].Kind == ChairKind.Computer, _shown.Chairs[has].Colour is >= 0 and var shade ? shade : null) : ("", true, null),
            c => Put(at, Now(at) with { Colour = c ?? -1 }), p => Put(at, Now(at) with { Start = p ?? -1 }), me).CustomMinimumSize = new Vector2(field, high);
        // Against waves all are on one side.
        if (_shown.Waves == null) Field(row, $"TeamOf{at}", field, mayTeam, (on, room) => PaintNumber(on, room, chair.Team + 1, chair.Team == Mine.Team ? Look.Good : Look.Bad), under => OpenList(under, whose, 2, // no text
            [.. Enumerable.Range(0, places).Select(t => ($"Team{t + 1}", T($"Team {t + 1}"), string.Join(", ", Enumerable.Range(0, _shown.Chairs.Length).Where(n => n != at && _shown.Chairs[n].Plays && _shown.Chairs[n].Team == t).Select(n => NameOf(_shown.Chairs, n))), true, chair.Team == t, // no text
                (Action<CanvasItem, Rect2>)((on, room) => PaintNumber(on, room, t + 1)), (Action)(() => { CloseList(); Put(at, Now(at) with { Team = t }); })))])).CustomMinimumSize = new Vector2(field, high);
        if (!IsHost) return;
        if (at == 0) { row.AddChild(new Control { CustomMinimumSize = new Vector2(42, high) }); return; }
        Menu.Key(row, "", () => { if (person) AskToSendAway(at, chair.Name); else _session.SetChair(at, new Chair(ChairKind.Closed, chair.Team)); }, 42, high, icon: "lost").Name = $"Close{at}"; // no text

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

    private static void Dashes(CanvasItem on, Rect2 box, Color colour)
    {
        Vector2 right = new(box.End.X, box.Position.Y), low = new(box.Position.X, box.End.Y);
        foreach ((Vector2 from, Vector2 to) in (ReadOnlySpan<(Vector2, Vector2)>)[(box.Position, right), (right, box.End), (low, box.End), (box.Position, low)]) on.DrawDashedLine(from, to, colour, 2, 9);
    }

    /// <summary>A place that waits for a person.</summary>
    private sealed partial class OpenKey : SetupScreen.Tile
    {
        public override void _Process(double delta) => QueueRedraw();

        protected override void Paint()
        {
            float light = Breath;
            Dashes(this, new Rect2(2, 2, Size.X - 4, Size.Y - 4), new Color(Menu.Gold, light * 0.8f));
            Look.Icon(this, "person", new Vector2(Size.Y / 2 + 2, Size.Y / 2), Size.Y - 16, new Color(Menu.Gold, light));
            Look.Plain(this, new Vector2(Size.Y + 26, Size.Y / 2 + 7), T("Waiting"), 20, Menu.Gold, font: Look.Strong);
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
            Color colour = host ? Menu.Quiet : ready ? Look.Good : Menu.Gold;
            Look.Icon(this, host ? "flag" : ready ? "check" : "wait", new Vector2(18, Size.Y / 2), 24, colour); // no text
            Look.Plain(this, new Vector2(36, Size.Y / 2 + 7), word, Menu.Letters(word, 19, Size.X - 38, Look.Strong), colour, font: Look.Strong);
            Look.Straight(this);
        }
    }
}
