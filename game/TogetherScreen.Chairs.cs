using Godot;
using TidebreakWars.Rules;
using TidebreakWars.Together;

namespace TidebreakWars.Game;

// The bands of the table: one for each person, computer and free place.
public sealed partial class TogetherScreen
{
    /// <summary>A person has the name that he typed, a computer that of its country.</summary>
    private static string NameOf(Chair[] all, int chair) =>
        all[chair].Kind == ChairKind.Person ? all[chair].Name : Nation.Find(all[chair].Country) is { } nation ? Shown(nation.Name) : T($"Computer {all.Take(chair + 1).Count(c => c.Kind == ChairKind.Computer)}");

    private protected override void FillSides()
    {
        Chair[] chairs = _shown!.Chairs;
        int[] shown = [.. ChairsShown(chairs)];
        bool plan = _shown is { Race: null, Tourney: not null };
        if (_shown.Race == null && !plan) shown = [.. shown.OrderBy(n => n != _session!.Chair)]; // the own face is the first of its side
        if (_shown.Race != null || plan)
        {
            // Everybody for himself: here all of them, there what is played.
            AllAlike();
            Cups(Heading(true, T("Who plays"), true));
            foreach (int n in shown) AddChair(true, n, chairs[n]);
            if (plan) AddPlan(); else AddBattle();
        }
        else if (_shown.Story is { } story)
        {
            AddSwap(Heading(true, T("Your team"), true));
            foreach (int n in shown) AddChair(true, n, chairs[n]);
            AddTale(story);
        }
        else
        {
            int[] used = [.. shown.Select(n => chairs[n].Team)];
            // When nobody knows any of the computers the word stands once, beside the name of a side.
            Chair[] computers = [.. shown.Select(n => chairs[n]).Where(c => c.Kind == ChairKind.Computer)];
            _nobody = computers.Length > 1 && computers.All(c => c.Team != Mine.Team && Nation.Find(c.Country) == null);
            bool begins = true;
            foreach (Group group in GroupsOf(used, Mine.Team))
            {
                HBoxContainer head = Heading(group.Own, group.Name, group.Own || begins, _nobody && !group.Own && begins ? T("Surprise") : "");
                if (group.Own) Cups(head); else begins = false;
                foreach (int n in shown) if (group.Teams.Contains(chairs[n].Team)) AddChair(group.Own, n, chairs[n]);
            }
            _nobody = false;
            if (!_shown.Frame.Isle) AddTeams(chairs);
            if (_shown.Waves is { } waves) AddWaves(waves);
            else if (begins) Heading(false, T("Enemies"), true); // all are on one side
        }
        AddAway();
        if (!IsHost || Array.FindIndex(chairs, c => c.Kind == ChairKind.Closed) is not (>= 0 and var free)) return;
        (string, string, Action) person = ("AddPerson", T("One more person"), () => _session!.SetChair(free, new Chair(ChairKind.Open, TeamFor(chairs)))); // no text
        if (_shown.Race != null) AddMore(person); // a computer would only look on at a race
        else AddMore(person, ("AddComputer", T("One more computer"), () => _session!.SetChair(free, new Chair(ChairKind.Computer, TeamFor(chairs, true), Level: LevelNow(chairs))))); // no text
    }

    private bool _nobody; // of the computers is known

    // A new one goes to the team with the fewest, but to a team of his own while nobody shares one.
    /// <param name="computer">Beside two who fight each other it goes to the friend, on whose side of the page the key stands: a third enemy for both is what nobody meant.</param>
    private int TeamFor(Chair[] chairs, bool computer = false)
    {
        int teams = MapFile.PlacesOf(_shown!.Frame.Map);
        if (computer && _shown.Race == null && chairs.Where(c => c.Plays).ToArray() is [{ Kind: ChairKind.Person }, { Kind: ChairKind.Person }] two && two[0].Team != two[1].Team) return two[0] == Mine ? two[1].Team : two[0].Team;
        int[] sizes = [.. Enumerable.Range(0, teams).Select(t => chairs.Count(c => c.Kind != ChairKind.Closed && c.Team == t))];
        bool shares = sizes.Any(s => s > 1);
        return Enumerable.Range(0, teams).Where(t => !shares || sizes[t] > 0).MinBy(t => sizes[t]);
    }

    // That of the enemies of the host, before that of a computer on his side.
    private static BotLevel LevelNow(Chair[] chairs) => chairs.Where(c => c.Kind == ChairKind.Computer).OrderBy(c => c.Team == chairs[0].Team ? 1 : 0).FirstOrDefault()?.Level ?? MatchChoice.Level;

    /// <summary>The usual teams with one press: against each other, or side by side against as many computers.</summary>
    private void AddTeams(Chair[] chairs)
    {
        int[] people = Seats(chairs), teams = [.. people.Select(n => chairs[n].Team)], all = [.. chairs.Where(c => c.Kind != ChairKind.Closed).Select(c => c.Team)];
        int sides = all.Distinct().Count();
        bool computers = chairs.Any(c => c.Kind == ChairKind.Computer);
        var forms = new List<(string Id, string Name, bool Chosen, Action Press)>();
        Form("UsualApart", T("Against each other"), _shown!.Waves == null && people.Length > 1 && sides == all.Length, () => Arrange(n => n, 0));
        Form("UsualSide", T("Together against computers"), _shown.Waves == null && computers && teams.Distinct().Count() == 1 && chairs.All(c => c.Kind != ChairKind.Computer || c.Team != teams[0]), () => Arrange(_ => 0, Math.Min(people.Length, chairs.Length - people.Length)));
        if (_shown.Waves != null || people.Length <= Table.MostDefenders && _shown.Running == null) Form("UsualSurvival", T("Survival"), _shown.Waves != null, () => TakeSurvival(people.Length));
        if (people.Length > 3) Form("UsualHalves", T("Two teams"), sides == 2 && teams.Distinct().Count() == 2, () => Arrange(n => n % 2, 0));
        if (_session!.Evening is { IsEmpty: false } && sides > 1 && chairs.Count(c => c.Kind == ChairKind.Person) > 2) Form("NextTeams", T("Mix the teams"), false, MixTeams);
        // Other teams than the usual ones are said by their sizes, as on the set-up.
        string now = forms.FirstOrDefault(f => f.Chosen).Name ?? (sides == 1 ? T("All are in one team") : all.GroupBy(t => t).OrderBy(t => t.Key != Mine.Team).Select(t => $"{t.Count()}").Aggregate((some, team) => T($"{some} against {team}")));
        SetField("TeamForm", "", now, under => OpenList(under, T("Who plays"), 1, // no text
            [.. forms.Select(f => (f.Id, f.Name, "", true, f.Chosen, (Action<CanvasItem, Rect2>?)null, (Action)(() => { CloseList(); if (!f.Chosen) f.Press(); })))]), IsHost);
        if (_shown.Waves != null) return; // its level stands beside it: AddWaves
        if (CanChangeSides) AddNextSides();
        else if (chairs.Count(c => c.Kind == ChairKind.Computer) > 1) // that of a single one stands in his band
        {
            BotLevel[] plays = [.. chairs.Where(c => c.Kind == ChairKind.Computer).Select(c => c.Level).Distinct()];
            LevelField(plays.Length == 1 ? plays[0] : null, l => { for (int n = 0; n < chairs.Length; n++) if (Now(n).Kind == ChairKind.Computer) _session.SetChair(n, Now(n) with { Level = l }); }, IsHost);
        }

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
        BotLevel level = _shown.Waves?.Level ?? LevelNow(chairs);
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

    /// <summary>Who comes, and how strong: the waves, or the island.</summary>
    private void AddWaves(WaveSide waves)
    {
        MatchSetup frame = _shown!.Frame;
        int best = frame.Isle ? 0 : SharedBest.Of(frame.Map, waves.Level, _shown.Chairs.Count(c => c.Plays), frame.UnlimitedMoney);
        Heading(false, T("Enemies"), true, best > 0 ? T($"Best together: {best}") : "");
        if (frame.Isle) AddIsle();
        else AddBand(false, new Band { Name = "Waves", Nation = Nation.Find(waves.Country), Called = Nation.Find(waves.Country) is { } nation ? Shown(nation.Name) : T("Surprise"), Disabled = !IsHost }); // no text
        LevelField(waves.Level, l => _session!.SetFrame(_session.Table!.Frame, waves with { Level = l }), IsHost);
    }

    private void AddChair(bool own, int at, Chair chair)
    {
        bool me = at == _session!.Chair, person = chair.Kind == ChairKind.Person, open = chair.Kind == ChairKind.Open, dressed = _shown!.Story == null && _shown.Race == null && !open;
        string id = $"Country{at}"; // no text
        var says = new List<(string, Color)>();
        if (me) says.Add((T("You"), Kit.Chosen));
        if (person) says.Add(chair.Away ? (T("At the result"), Kit.Rest) : at == 0 ? (T("Host"), Kit.Quiet) : chair.Ready ? (T("Ready", "person"), Kit.Ally) : (T("Not ready"), Kit.Rest));
        if (person && chair.Extra > 0 && _shown.Story == null && _shown.Race == null && _shown.Running == null && _shown.Frame.Mode == MatchMode.Bases && !_shown.Frame.UnlimitedMoney) says.Add((T($"+{chair.Extra}% money"), Kit.Chosen));
        else if (!person && !open) says.Add((T(MatchChoice.NameOf(chair.Level)), Kit.Rest));
        AddBand(own, new Band
        {
            Name = id, Nation = Nation.Find(chair.Country), Called = person ? chair.Name : open ? T("Waiting") : Nation.Find(chair.Country) is { } nation ? Shown(nation.Name) : _nobody ? "" : T("Surprise"), Says = [.. says], Part = _shown.Story is { } story ? T(story.Plan.Parts![story.PlayerOf(at) == 0 ? 0 : 1]) : "", Which = at, Mine = me, Awaits = open,
            HasDisc = dressed, Colour = chair.Colour < 0 ? null : chair.Colour, Start = chair.Start < 0 || !CanPlace ? null : chair.Start, Places = CanPlace, Person = person, Holds = person && at > 0 && !chair.Ready,
            Won = person ? () => CupsOf(at) : null, Also = person && _shown.Race != null && RaceHere != null ? RacerOf(chair) : null, Disabled = AboutOf(id) == null,
        });
    }

    // ---- The panel of one of them ----

    private protected override About? AboutOf(string band)
    {
        Table table = _shown!;
        if (band == "Waves") return new() { Has = IsPersons, Country = (table.Waves!.Country, true, id => _session!.SetFrame(_session.Table!.Frame, _session.Table.Waves! with { Country = id })) }; // no text
        if (table.Story != null || !int.TryParse(band[7..], out int at) || at >= table.Chairs.Length || table.Chairs[at] is not { Kind: not ChairKind.Closed } chair) return null; // no text
        bool me = at == _session!.Chair, person = chair.Kind == ChairKind.Person, open = chair.Kind == ChairKind.Open, race = table.Race != null, dress = me || IsHost && chair.Kind == ChairKind.Computer;
        if (!me && !IsHost) return null;
        Chair[] all = table.Chairs;
        return new()
        {
            Country = dress ? (chair.Country, !me, id => { Put(at, Now(at) with { Country = id }); if (me) MatchChoice.SetCountry(id); }) : null, Facts = me, Has = person ? null : IsPersons,
            Levels = !IsHost || person || race ? [] : [new Choice("Person", T("Person"), open, () => Put(at, new Chair(ChairKind.Open, Now(at).Team))), .. LevelsOf(open ? null : chair.Level, l => Put(at, Now(at) with { Kind = ChairKind.Computer, Level = l }))], // no text
            Colour = dress && !race ? (chair.Colour < 0 ? null : chair.Colour, !me, c => Holder(o => o.Colour == c) is >= 0 and var has && has != at ? (NameOf(all, has), false) : ("", true), c => { if (me) _dealt = false; Put(at, Now(at) with { Colour = c ?? -1 }); }) : null,
            Place = dress && !race && CanPlace ? (chair.Start < 0 ? null : chair.Start, p => Holder(o => o.Start == p) is >= 0 and var has && has != at ? (NameOf(all, has), all[has].Kind == ChairKind.Computer, all[has].Colour is >= 0 and var shade ? shade : null) : ("", true, null), p => Put(at, Now(at) with { Start = p ?? -1 })) : null,
            // Against waves all are on one side, and in a tournament or a race there are none.
            Sides = race || table.Waves != null || table.Running != null ? [] : SidesOf(chair.Team, Mine.Team, [.. all.Where(c => c.Kind != ChairKind.Closed).Select(c => c.Team)], MapFile.PlacesOf(table.Frame.Map), t => Put(at, Now(at) with { Team = t })),
            Extra = !IsHost || !person || race || table.Running != null || table.Frame.Mode != MatchMode.Bases || table.Frame.UnlimitedMoney ? [] : [.. ((int[])[0, 25, 50, 100]).Select(e => new Choice($"Extra{e}", e == 0 ? "0%" : $"+{e}%", chair.Extra == e, () => _session.SetChair(at, _session.Table!.Chairs[at] with { Extra = e })))], // no text
            Away = !IsHost || at == 0 ? null : (T("Send away"), () => { if (person) AskToSendAway(at, chair.Name); else _session.SetChair(at, new Chair(ChairKind.Closed, chair.Team)); }),
        };

        bool IsPersons(string country) => table.Chairs.Any(c => c.Kind == ChairKind.Person && c.Country == country);
        int Holder(Predicate<Chair> has) => Array.FindIndex(all, c => c.Plays && has(c));
    }

    // Others may have changed the table since the list was opened.
    private Chair Now(int at) => at == _session!.Chair ? _session.Mine : _session.Table!.Chairs[at];

    private void Put(int at, Chair chair)
    {
        if (at == _session!.Chair) Wish(chair); else _session.SetChair(at, chair);
    }

    private void AskToSendAway(int at, string name)
    {
        Shut();
        NoteOpener();
        (_window, VBoxContainer body) = Menu.Question(this, T($"Send {name} away?"), 620, Close);
        HBoxContainer keys = Menu.Row(body, 14);
        Menu.Key(keys, T("No"), Close, 200, 56, size: 24).SizeFlagsHorizontal = SizeFlags.ExpandFill;
        Button yes = Menu.Key(keys, T("Send away"), () => { if (Now(at) is { Kind: ChairKind.Person } now && now.Name == name) _session!.SetChair(at, new Chair(ChairKind.Open, now.Team)); Close(); }, 260, 56, Menu.Kind.Danger, 24);
        (yes.Name, yes.SizeFlagsHorizontal) = ("SendAway", SizeFlags.ExpandFill); // no text
        Reach(_window);
    }
}
