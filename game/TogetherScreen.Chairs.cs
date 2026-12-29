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
        Menu.Heading(_rows, T("Who plays"), 28);
        if (IsHost) AddUsual(chairs);
        if (IsHost) AddKinds();
        if (IsHost && _shown.Waves is { } waves) AddWaves(waves);
        if (IsHost && _shown.Story is { } story) AddTale(story);
        VBoxContainer list = Menu.Column(_rows, IsCrowded ? 3 : _tight ? 5 : 7);
        foreach (int n in ChairsShown(chairs)) AddChair(list, n, chairs[n]);
        if (IsHost && Array.FindIndex(chairs, c => c.Kind == ChairKind.Closed) is >= 0 and var free)
        {
            HBoxContainer more = Menu.Row(list, 8);
            More("AddPerson", T("One more person"), new Chair(ChairKind.Open, TeamFor(chairs)));
            More("AddComputer", T("One more computer"), new Chair(ChairKind.Computer, TeamFor(chairs), Level: LevelNow(chairs)));
            void More(string id, string name, Chair chair) => Menu.Key(more, name, () => _session!.SetChair(free, chair), 0, _tight ? 40 : 44, size: 19, icon: "plus").Name = id;
        }
        if (_shown.Story is { } tale) AddBriefing(tale);
        // At a table with a score everybody stands on the line of the evening already.
        if (!AddPlan() && _strip == null) _rows.AddChild(new Faces([.. ChairsShown(chairs).Select(n => (Nation.Find(chairs[n].Country), ShadeOf(chairs[n]), chairs[n].Kind == ChairKind.Open ? null : chairs[n].Kind == ChairKind.Person ? chairs[n].Name : ""))]) { SizeFlagsVertical = SizeFlags.ExpandFill });
        Reach(this);
        FocusOn(focused);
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

    /// <summary>The usual matches with one press: against each other, or side by side against as many computers.</summary>
    private void AddUsual(Chair[] chairs)
    {
        int[] people = [.. Enumerable.Range(0, chairs.Length).Where(n => chairs[n].Kind is ChairKind.Person or ChairKind.Open)];
        bool computers = chairs.Any(c => c.Kind == ChairKind.Computer);
        int[] teams = [.. people.Select(n => chairs[n].Team)];
        bool apart = teams.Distinct().Count() == teams.Length, one = teams.Distinct().Count() == 1;
        HBoxContainer row = Menu.Row(_rows!, 8);
        bool isle = _shown!.Frame.Isle, survival = _shown.Waves != null && !isle, one_ = _shown.Waves != null, story = _shown.Story != null;
        Key("UsualApart", T("Against each other"), !one_ && !story && people.Length > 1 && apart && !computers, () => Arrange(n => n, 0));
        Key("UsualSide", T("Together against computers"), !one_ && !story && one && computers && chairs.Where(c => c.Kind == ChairKind.Computer).All(c => c.Team != teams[0]), () => Arrange(_ => 0, Math.Min(people.Length, chairs.Length - people.Length)));
        Key("UsualSurvival", T("Survival"), survival, () => { if (!survival) TakeSurvival(people.Length); }, chairs.Count(c => c.Kind == ChairKind.Person) <= Table.MostDefenders); // nobody is sent away by it
        Key("UsualIsle", T("The walking island"), isle, () => { if (!isle) TakeMap(MatchChoice.SetIsle); }, chairs.Count(c => c.Kind == ChairKind.Person) <= Table.MostDefenders);
        if (MissionPlan.Two.Length > 0) Key("UsualStory", T("Mission"), story, () => { if (!story) TakeStory(StoryNow()); }, chairs.Count(c => c.Kind == ChairKind.Person) <= 2); // nobody is sent away by it
        if (people.Length > 3) Key("UsualHalves", T("Two teams"), !one_ && !computers && teams.Distinct().Count() == 2, () => Arrange(n => n % 2, 0));

        // Six keys are much for one row in some languages: then all of them get smaller letters and less room beside them, so that the page stays on the screen.
        float room = GetViewportRect().Size.X - 2 * 62 - (_tight ? 12 + 640 : 16 + 800) - 2 * 22;
        for (int size = _tight ? 18 : 20; row.GetCombinedMinimumSize().X > room && size > Look.Least; ) { size--; foreach (Button key in row.GetChildren().OfType<Button>()) Menu.Dress(key, size: size, side: 9, option: true); }

        void Key(string id, string name, bool pressed, Action press, bool works = true)
        {
            // In a tournament the teams say nothing: none of these is chosen, and each of them ends it.
            bool tourney = _shown!.Running != null;
            Button key = Menu.Key(row, name, () => { if (tourney) _session!.SetTourney(false); press(); }, 0, _tight ? 42 : 46, size: _tight ? 18 : 20, option: true);
            (key.Name, key.SizeFlagsHorizontal) = (id, SizeFlags.ExpandFill);
            key.SetPressedNoSignal(pressed && !tourney);
            key.Disabled = !works;
        }

        void Arrange(Func<int, int> team, int against)
        {
            BotLevel level = LevelNow(chairs);
            if (_shown.Waves != null || story) {
                // There are more places again. The new table comes only with the next letter, so they are counted here.
                TakeMap(() => MatchChoice.SetBases(true));
                int room = MapFile.PlacesOf(MatchChoice.Map) is var starts && starts == 2 ? 4 : starts;
                if (against > 0 || computers) against = team(1) == 0 ? Math.Min(people.Length, room - people.Length) : 0;
                chairs = [.. chairs, .. Enumerable.Range(chairs.Length, Math.Max(0, room - chairs.Length)).Select(n => new Chair(ChairKind.Closed, n))];
            }
            for (int n = 0, person = 0; n < chairs.Length; n++)
                if (people.Contains(n)) _session!.SetChair(n, chairs[n] with { Team = team(person++) });
                else _session!.SetChair(n, against-- > 0 ? new Chair(ChairKind.Computer, 1, chairs[n].Kind == ChairKind.Computer ? chairs[n].Country : Table.Any, Level: level) : new Chair(ChairKind.Closed, n));
        }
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
        Menu.Tag(row, _shown!.Frame.Isle ? T("The walking island") : T("Waves"), size: 20);
        BotLevel[] all = Enum.GetValues<BotLevel>();
        Button[] keys = Menu.Choice(row, [.. all.Select(MatchChoice.NameOf)], (int)waves.Level, n => _session!.SetFrame(_session.Table!.Frame, waves with { Level = all[n] }), high: _tight ? 40 : 44);
        for (int n = 0; n < keys.Length; n++) keys[n].Name = $"Waves{all[n]}"; // no text
        if (!_shown.Frame.Isle && SharedBest.Of(_shown!.Frame.Map, waves.Level, _shown.Chairs.Count(c => c.Plays), _shown.Frame.UnlimitedMoney) is > 0 and var best) Menu.Words(row, T($"Best together: {best}"), 19, Menu.Quiet, Look.Strong);
    }

    /// <summary>Seven or eight at a table with a score, and the largest letters: lower rows, or the keys below go off the screen.</summary>
    private bool IsCrowded => _tight && _strip != null && ChairsShown(_shown!.Chairs).Count() > 6;

    private void AddChair(VBoxContainer into, int at, Chair chair)
    {
        float high = IsCrowded ? 38 : _tight ? 46 : 52, field = _tight ? 62 : 70;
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
        var key = open ? (Button)new OpenKey() : new SetupScreen.CountryKey(Nation.Find(chair.Country), person ? chair.Name : null) { Best = () => person && WonLast(at) };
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
        if (open) for (int n = places > 2 ? 2 : 1; n > 0; n--) row.AddChild(new Control { CustomMinimumSize = new Vector2(field, high) });
        else
        {
            Button colour = Field(row, $"Colour{at}", field, mayDress, (on, room) => PaintColour(on, room, chair.Colour < 0 ? null : chair.Colour), under => OpenList(under, T($"Colour: {whose}"), 3, // no text
            [
                .. me ? [] : new[] { ("PickRandom", T("Random"), "", true, chair.Colour < 0, (Action<CanvasItem, Rect2>)((on, room) => PaintColour(on, room, null)), (Action)(() => { CloseList(); Put(at, Now(at) with { Colour = -1 }); })) },
                .. Enumerable.Range(0, Sides.Colours).Select(c => (c, Holder: Holder(o => o.Colour == c))).Select(o => ($"Pick{o.c}", Sides.ColourNames[o.c], o.Holder < 0 || o.Holder == at ? "" : NameOf(_shown.Chairs, o.Holder), o.Holder < 0 || o.Holder == at, chair.Colour == o.c, // no text
                    (Action<CanvasItem, Rect2>)((on, room) => PaintColour(on, room, o.c)), (Action)(() => { CloseList(); Put(at, Now(at) with { Colour = o.c }); }))),
            ]));
            colour.CustomMinimumSize = new Vector2(field, high);
            if (places > 2 && !_shown!.Frame.Isle) // everybody has his place before the island
            {
                Button place = Field(row, $"Place{at}", field, mayDress, (on, room) => SetupScreen.PaintPlace(on, room, chair.Start < 0 ? null : chair.Start), under => OpenList(under, T($"Start place: {whose}"), 3, // no text
                [
                    ("PickRandom", T("Random"), "", true, chair.Start < 0, (on, room) => PaintNumber(on, room, null), () => { CloseList(); Put(at, Now(at) with { Start = -1 }); }), // no text
                    .. Enumerable.Range(0, places).Select(p => (p, Holder: Holder(o => o.Start == p))).Select(o => ($"Pick{o.p + 1}", T($"Place {o.p + 1}"), o.Holder < 0 || o.Holder == at ? "" : NameOf(_shown.Chairs, o.Holder), o.Holder < 0 || o.Holder == at || _shown.Chairs[o.Holder].Kind == ChairKind.Computer, chair.Start == o.p, // no text
                        (Action<CanvasItem, Rect2>)((on, room) => SetupScreen.PaintPlace(on, room, o.p)), (Action)(() => { CloseList(); Put(at, Now(at) with { Start = o.p }); }))),
                ]));
                place.CustomMinimumSize = new Vector2(field, high);
            }
        }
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

    /// <summary>The commanders of all beside each other, each over his colour, and the persons with their names.</summary>
    private sealed partial class Faces((Nation? Nation, Color Colour, string? Name)[] all) : Control
    {
        public override void _Ready() => (MouseFilter, TextureFilter, ClipContents) = (MouseFilterEnum.Ignore, TextureFilterEnum.LinearWithMipmaps, true);
        public override void _Process(double delta) => QueueRedraw(); // they breathe

        public override void _Draw()
        {
            const int gap = 8, plate = 30;
            float wide = Math.Min((Size.X - gap * (all.Length - 1)) / all.Length, Math.Min(Size.Y, 330) * 0.8f), high = Math.Min(Size.Y - 4, wide / 0.8f);
            if (high < 70) return;
            Look.Turn(this);
            float x = (Size.X - wide * all.Length - gap * (all.Length - 1)) / 2;
            foreach ((Nation? nation, Color colour, string? name) in all)
            {
                var box = new Rect2(x, Size.Y - high, wide, high);
                if (name == null)
                {
                    // Nobody sits here yet: an empty place that breathes.
                    float light = Breath;
                    DrawRect(box, new Color("0f2733") { A = 0.55f });
                    Dashes(this, box.Grow(-2), new Color(Menu.Gold, light));
                    Look.Icon(this, "person", box.GetCenter() - new Vector2(0, high * 0.06f), Math.Min(wide, high) * 0.45f, new Color(Menu.Gold, light * 0.6f));
                    string word = T("Waiting");
                    Look.Plain(this, new Vector2(x + wide / 2, box.End.Y - 14), word, Menu.Letters(word, 20, wide - 10, Look.Strong), new Color(Menu.Gold, light), HorizontalAlignment.Center, Look.Strong);
                    x += wide + gap;
                    continue;
                }
                if (nation != null) CommanderFace.Draw(this, nation, box);
                else
                {
                    DrawRect(box, new Color("0f2733"));
                    Look.Icon(this, "chance", box.GetCenter(), Math.Min(wide, high) * 0.5f, new Color("7fa3b5"));
                    DrawRect(box.Grow(-0.75f), new Color("8c7440"), false, 1.5f);
                }
                if (name != "")
                {
                    DrawRect(new Rect2(x + 1, box.End.Y - plate - 6, wide - 2, plate), new Color(Menu.Dark, 0.82f));
                    Look.Plain(this, new Vector2(x + wide / 2, box.End.Y - 14), name, Menu.Letters(name, 20, wide - 10, Look.Strong), Colors.White, HorizontalAlignment.Center, Look.Strong);
                }
                DrawRect(new Rect2(x, box.End.Y - 6, wide, 6), colour);
                x += wide + gap;
            }
            Look.Straight(this);
        }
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
            var frame = new Rect2(6, 5, (Size.Y - 10) * 1.6f, Size.Y - 10);
            float light = Breath;
            Dashes(this, new Rect2(2, 2, Size.X - 4, Size.Y - 4), new Color(Menu.Gold, light * 0.8f));
            Look.Icon(this, "person", frame.GetCenter(), Size.Y - 16, new Color(Menu.Gold, light));
            Look.Plain(this, new Vector2(frame.End.X + 10, Size.Y / 2 + 7), T("Waiting"), 19, Menu.Gold, font: Look.Strong);
        }
    }

    /// <summary>Whether a person is ready. The host is the one who starts.</summary>
    private sealed partial class ReadyMark(bool ready, bool host) : Control
    {
        public override void _Draw()
        {
            Look.Turn(this);
            string word = host ? T("Host") : ready ? T("Ready", "person") : T("Not ready");
            Color colour = host ? Menu.Gold : ready ? Look.Good : Menu.Quiet;
            Look.Icon(this, host ? "flag" : ready ? "check" : "wait", new Vector2(18, Size.Y / 2), 24, colour); // no text
            Look.Plain(this, new Vector2(36, Size.Y / 2 + 7), word, Menu.Letters(word, 19, Size.X - 38, Look.Strong), colour, font: Look.Strong);
            Look.Straight(this);
        }
    }
}
