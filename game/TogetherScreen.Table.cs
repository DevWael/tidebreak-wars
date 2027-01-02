using Godot;
using TidebreakWars.Rules;
using TidebreakWars.Together;
using Phase = TidebreakWars.Together.Stage; // the game has a stage of its own

namespace TidebreakWars.Game;

// The table: the page of the set-up, on which everybody takes a country, a colour, a team and a place, and says ready. The host chooses the map, the rules and who may sit here.
public sealed partial class TogetherScreen
{
    private Table? _shown;
    private bool _stands;       // the page of the table is there
    private Button? _go;
    private Label? _goAbout;
    /// <summary>For the self-test and for pictures.</summary>
    internal Session? Session => _session;

    private Chair Mine => _shown!.Chairs[_session!.Chair];
    private bool IsHost => _session!.IsHost;

    // ---- What the page asks ----

    // Behind a window the page still shows the table as it was, but the coast is always the one that counts.
    private protected override MatchSetup Frame => (_session?.Table ?? _shown!).Frame;
    private protected override string MapNow => SharpNow?.Map ?? Frame.Map;
    private protected override SeaSpeed SeaNow => SharpNow?.Sea ?? Frame.Sea;
    private protected override bool Many => _shown!.Chairs.Count(c => c.Plays) > 2;
    private protected override int? OwnColour => Mine.Colour < 0 ? null : Mine.Colour;
    private protected override int? EnemyColour => _shown!.Chairs.Where(c => c.Plays && c.Team != Mine.Team).ToArray() is [{ Colour: >= 0 and var only }] ? only : null;

    private protected override Holder? HolderOf(int start)
    {
        Chair[] all = _shown!.Chairs;
        int who = Array.FindIndex(all, c => c.Plays && c.Start == start);
        // Nobody takes the place of another person.
        return who < 0 ? null : new Holder(NameOf(all, who), all[who].Colour < 0 ? null : all[who].Colour, who == _session!.Chair, all[who].Team == Mine.Team, who != _session.Chair && all[who].Kind == ChairKind.Person);
    }

    private protected override void TakePlace(int start) => Wish(_session!.Mine with { Start = _session.Mine.Start == start ? -1 : start });

    private protected override (string, bool) Title => (SharpNow?.Title ?? _shown!.Story?.Plan.Title) is { } tale ? (T(tale), IsHost && !RaceGoes) : (IsHost ? Shown(MapNow) : MapName.Full(MapNow), IsHost && !Frame.Isle);
    private protected override ChalkBoard Board() => new(() => _shown?.Frame.Map ?? "", () => Metres, () => CoastWork.IsReady(MapNow) && _session is { } at && _shown is { Story: null } table && HasPartner(table, at.Chair),
        () => _session?.Chair ?? 0, chair => _shown is { } sits && chair < sits.Chairs.Length ? ShadeOf(sits.Chairs[chair].Colour is >= 0 and var c ? c : null) : Open, _session,
        () => _shown is { } sits ? $"{_session?.Chair} {string.Join(' ', sits.Chairs.Select(c => $"{c.Kind}{c.Team}{c.Name}"))}" : "") { Name = "Chalk" }; // no text
    /// <summary>Whether somebody plays on the side of a chair, so that a plan has a reader.</summary>
    private static bool HasPartner(Table table, int me) => table.Race == null && table.Running == null && table.Chairs.Where((c, n) => n != me && c.Plays && (table.Waves != null || c.Team == table.Chairs[me].Team)).Any();
    private protected override void OpenAll() { if (SharpNow != null) OpenBattles(); else if (_shown!.Story != null) OpenTales(); else OpenCoasts(); }

    // ---- The choices of the host are those of the set-up ----

    private (bool Bases, bool Survival, bool Harbour, bool Isle)? _kind;

    // Matches together are fought with bases, against each other or against waves. What he had chosen for himself comes back when he leaves.
    private void TakeKind()
    {
        _kind ??= (MatchChoice.Bases, MatchChoice.Survival, MatchChoice.Harbour, MatchChoice.Isle);
        if (TakeShortKind()) return;
        if (_session is { IsHost: true, Table: { Waves: not null } table }) { if (table.Frame.Isle) MatchChoice.SetIsle(); else MatchChoice.SetSurvival(true); } // back from a match of survival
        else if (!MatchChoice.Bases || MatchChoice.Survival || MatchChoice.Harbour || MatchChoice.Isle) MatchChoice.SetBases(true);
    }

    private MatchChoice.Wish? _wish;

    // The host has gone: what lies on the table stays, and is not what the next one had chosen for himself.
    private void TakeTable()
    {
        if (_session is not { IsHost: true, Evening.IsEmpty: false, Table: { Story: null, War: null, Frame: var frame } } || frame == FrameNow()) return;
        _wish ??= MatchChoice.Own;
        MatchChoice.Adopt(frame);
    }

    private void GiveKindBack()
    {
        if (_wish is { } wish) MatchChoice.GiveBack(wish);
        _wish = null;
        if (_kind is not { } kind) return;
        _kind = null;
        if (kind.Survival) MatchChoice.SetSurvival(true); else if (kind.Isle) MatchChoice.SetIsle(); else if (kind.Harbour) MatchChoice.SetHarbour(); else MatchChoice.SetBases(kind.Bases);
    }

    /// <summary>Everything but the players, from what was chosen on the set-up.</summary>
    internal static MatchSetup FrameNow() => MatchChoice.Setup(1, together: true) with { Players = [], Seed = 0 };

    /// <summary>What everybody plays against in survival: as it stands at the table, at first as on the set-up. Null in every other match.</summary>
    private WaveSide? WavesNow() => MatchChoice.Survival || MatchChoice.Isle ? _session?.Table?.Waves ?? new WaveSide(_session?.Table is { } table ? LevelNow(table.Chairs) : MatchChoice.Level, MatchChoice.Enemy) : null;

    internal static Table FirstTable()
    {
        int room = MatchChoice.Room;
        if (!MatchChoice.Survival && !MatchChoice.Isle && room > 2 && TableKept.Last is { Computers: > 0 } last)
            return new Table(FrameNow(), [.. Enumerable.Range(0, room).Select(n => n == 0 ? new Chair(ChairKind.Open, 0, MatchChoice.Country, MatchChoice.Colour, MatchChoice.Start ?? -1) : n == 1 ? new Chair(ChairKind.Open, 0) : n - 2 < last.Computers ? new Chair(ChairKind.Computer, 1, Level: last.Level) : new Chair(ChairKind.Closed, n))]);
        return new Table(FrameNow(),
            [.. Enumerable.Range(0, MatchChoice.Survival || MatchChoice.Isle ? Math.Min(Table.MostDefenders, room - 1) : room).Select(n => n == 0 ? new Chair(ChairKind.Open, 0, MatchChoice.Country, MatchChoice.Colour, MatchChoice.Start ?? -1) : new Chair(n == 1 ? ChairKind.Open : ChairKind.Closed, MatchChoice.Survival || MatchChoice.Isle ? 0 : Math.Min(n, MatchChoice.Teams - 1)))], MatchChoice.Survival || MatchChoice.Isle ? new WaveSide(MatchChoice.Level, MatchChoice.Enemy) : null);
    }

    // ---- The page ----

    private void BuildTable()
    {
        _shown = _session!.Table;
        _wasHost = IsHost;
        AddPage();
        _go = _foot.Begin(T("START"), Go);
        _go.Name = "Go"; // no text
        _goAbout = Slab.Under(_go, "", 16, 16, 10, font: Look.Strong);
        _goAbout.HorizontalAlignment = HorizontalAlignment.Center;
        _stands = true;
        ReturnToStory();
        ShowTable();
    }

    private protected override void FillFoot()
    {
        ClearFoot();
        _foot.Small(T("Back"), "back", Leave);
        AddRules(IsHost && !RaceGoes);
        AddCode();
    }

    // ---- The coasts that the game draws ----

    /// <summary>The team of everybody at the table, also of those who are still awaited.</summary>
    private int[] Teams => TeamsOf(_session!.Table!);
    // The waves need a place on the map too, although they have no chair.
    private static int[] TeamsOf(Table table) => [.. table.Chairs.Where(c => c.Kind != ChairKind.Closed).Select(c => c.Team), .. table.Waves != null ? [1] : Array.Empty<int>()];

    private void TakeMap(Action choose)
    {
        if (_session is not { IsHost: true, Stage: Phase.Table }) return;
        choose();
        _session.SetFrame(FrameNow(), WavesNow());
    }

    // Whoever types a number gets this coast. Only when it has too little room for the persons at the table it is the one beside it: nobody is sent away by a number.
    private protected override void TypeCoast(int number)
    {
        int persons = _session!.Table!.Chairs.Count(c => c.Kind == ChairKind.Person) + (_session.Table.Waves != null ? 1 : 0);
        MatchChoice.SetCoast(NewCoast.Coast.Suited(Math.Clamp(number, 1, NewCoast.Coast.MostNumber), persons, alone: false));
    }

    private protected override void DrawCoast() => AnotherCoast();
    private protected override void ChooseCoast() => MatchChoice.ChooseCoast(Teams);
    private protected override bool OffersAnother => _shown!.Running == null && _session!.Evening is { IsEmpty: false };
    private protected override void ShowMap() { TakeMap(() => { }); Refresh(); }

    /// <summary>The code that a friend types, wherever he is. A press copies it. Under the mouse stands the address of this computer, for a house without internet.</summary>
    private void AddCode()
    {
        if (CodeShown is not { Length: > 0 } shown) return;
        Button copy = null!;
        copy = _foot.Small(shown, "copy", () => FarDoor.Copy(copy, shown)); // no text
        (copy.Name, copy.TextDirection) = ("Copy", TextDirection.Ltr); // no text
        foreach (string part in (ReadOnlySpan<string>)["font_color", "icon_normal_color"]) copy.AddThemeColorOverride(part, Kit.Chosen); // it is what a friend needs // no text
        if (_code4 == null && HouseCall.Own() is { } own && IsHost) copy.TooltipText = $"{T("Address")}: {own}{(_session!.Port == UdpCarrier.UsualPort ? "" : $":{_session.Port}")}"; // no text
        if (!IsHost) return;
        // Who may come in. One press changes it, and it stays for the next table.
        bool near = _session!.Near;
        Button who = SlabFoot.ShrinksToSign(_foot.Small(near ? T("Everybody near me") : T("Only with the code"), near ? "home" : "lock", () =>
        {
            FarDoor.Near = _session.Near = !_session.Near;
            ShowTable();
        }));
        (who.Name, who.TooltipText) = ("Who", T("Who may join")); // no text
    }

    private bool _onlyHouse;    // the phone book is silent, so nobody far away finds this table
    private void FollowBook(Session session)
    {
        if (session.OnlyHouse == _onlyHouse) return;
        _onlyHouse = !_onlyHouse;
        if (_stands && _window == null) ShowGo();
    }

    private string CodeShown => _code4 ?? _session?.Code?.Text ?? "";
    private string? _code4;
    /// <summary>For pictures: they show no real code.</summary>
    internal void PretendCode(string code) => _code4 = code;

    private protected override void Close()
    {
        LeaveCoasts();
        _window?.QueueFree();
        (_window, _leave, _list) = (null, null, null);
        EndDrawing();
        ShowTable();
        FocusOn(_opener);
    }

    private protected override bool HasRules => _shown is { Story: null, Race: null };
    private protected override void TakeRules() { if (_session is { Table: { Story: null, Race: null } }) _session.SetFrame(FrameNow(), WavesNow()); }
    private protected override void RulesDone() { if (_ruled) TakeRules(); Close(); }

    private void Go()
    {
        if (GoRace()) return;
        if (_other is { } other) { LeaveTable(""); Callable.From(() => JoinHouse(other)).CallDeferred(); return; }
        if (IsHost) { TableKept.Keep(_session!.Table!); _session.Start((ulong)Time.GetUnixTimeFromSystem()); }
        else Wish(_session!.Mine with { Ready = !_session.Mine.Ready });
    }

    private void Wish(Chair wish) => _session!.Wish(wish);

    // ---- What changes ----

    private void TableChanged()
    {
        if (FollowWar()) return;
        bool first = _shown == null || !_stands;
        Table? before = _shown;
        _shown = _session!.Table!;
        if (first)
        {
            // The colour that I had last, or the first that is free: everybody sees from the start who is who.
            if (Mine.Colour < 0)
            {
                if (Free(MatchChoice.Colour)) Wish(_session!.Mine with { Colour = MatchChoice.Colour }); else { _dealt = true; DealColour(); }
            }
            Callable.From(Rebuild).CallDeferred();
            return;
        }
        if (_dealt) DealColour();
        if (_shown.Chairs.Count(c => c.Kind == ChairKind.Person) > before!.Chairs.Count(c => c.Kind == ChairKind.Person)) Main.Click(); // somebody has come
        // More players, or other teams: a coast that chance has drawn and that does not suit them gives way to another one.
        if (IsHost && _shown.Story == null && _shown.Race == null && _shown.Frame.Map == MatchChoice.Map && MatchChoice.SuitCoast(Teams)) { Callable.From(() => TakeMap(() => { })).CallDeferred(); return; }
        // What is behind a window or a list is shown when it closes: else it would close under the hand of the player.
        _late = true;
        if (_window != null) Callable.From(() => { Refresh(); RenewRules(); }).CallDeferred();
    }

    private static bool _dealt; // I have a colour that I did not choose, because mine was taken. The page is built anew after each match, and this stays as long as the session
    // Red is for enemies: beside a friend, everybody who is red would look like one.
    private const int Red = 1;
    private static readonly int[] _beside = [4, 5, 0, 3, 6, 7, 2, 1];

    private bool Free(int colour) => _shown!.Chairs.Where((c, n) => n != _session!.Chair && c.Plays).All(c => c.Colour != colour);

    private void DealColour()
    {
        if (_shown is not { Story: null, War: null, Race: null }) return;
        bool beside = _shown.Waves != null || _shown.Chairs.Where((c, n) => n != _session!.Chair && c.Kind == ChairKind.Person).Any(c => c.Team == Mine.Team);
        int colour = (beside ? _beside : Enumerable.Range(0, Sides.Colours)).First(Free);
        int mine = _session!.Mine.Colour;
        if (mine != colour && !(beside && mine >= 0 && mine != Red && Free(mine))) Wish(_session.Mine with { Colour = colour });
    }

    // ---- Two in one house who have both opened a match ----

    /// <summary>Many self-tests run beside each other on one computer: only the one about it looks for others.</summary>
    internal static bool Meets { get; set; } = true;

    private Invitation? _other; // I am alone at my table, and somebody else at another one

    /// <summary>I am the first here, and a chair waits for a friend. Computers may sit there already, as at the last table: START rests all the same, or one press too early would begin without him. Whoever wants no friend closes the chair.</summary>
    private static bool AwaitsSomebody(Session session, Table table) => table is { War: null, Race: null, Running: null } && table.Chairs.Count(c => c.Kind == ChairKind.Person) == 1 && table.Chairs.Any(c => c.Kind == ChairKind.Open) && session.Evening is not { IsEmpty: false };

    /// <summary>Who is alone at the own table goes to the other one. When both are alone, only one of them is asked to go.</summary>
    private void LookBeside(Session session)
    {
        bool alone = Meets && session.Near && session.Table is { } table && AwaitsSomebody(session, table);
        Invitation? other = null;
        if (alone)
        {
            (_search ??= new HouseSearch(Identity.Passport)).Look();
            other = _search.Found.FirstOrDefault(i => i.Id != _door!.Id && i.Rules == Pack.Rules && (i.Mine || !i.Runs && i.People < i.Places && !i.Map.StartsWith(HouseCall.Coast) && (i.People > 1 || i.Id < _door.Id)));
        }
        if (other?.Id == _other?.Id || Input.IsMouseButtonPressed(MouseButton.Left)) return; // the key does not change under a finger
        _other = other;
        if (_stands && _window == null) ShowGo();
    }

    /// <summary>All of the page as it is now. An open panel stays, but nothing changes under a finger.</summary>
    private void ShowTable()
    {
        if (!_stands || !AtTable || _window != null) return;
        if (_list != null || Input.IsMouseButtonPressed(MouseButton.Left)) { _late = true; return; }
        _late = false;
        _shown = _session!.Table!;
        string focused = Focused;
        ShowEvening();
        FillFoot();
        ShowScene(SharpNow ?? _shown.Story?.Plan);
        Refresh();
        Fill();
        ShowGo();
        Ahead.Want(MapNow, SeaNow, race: false);
        Reach((Control?)_panel ?? this);
        FocusOn(focused);
    }

    private void ShowGo()
    {
        Chair[] all = [.. _shown!.Chairs.Where(c => c.Plays)];
        if (RaceGoes) { DressGo(T("JOIN"), true, _session!.RaceLeft <= 0, ""); return; }
        // Everybody's computer draws the coast for itself, and compares it with that of the host.
        Chair? other = all.FirstOrDefault(c => c.Land == LandState.Other), draws = all.FirstOrDefault(c => c.Land == LandState.Waits);
        string[] rest = [.. all.Where(c => c is { Kind: ChairKind.Person, Ready: false }).Select(c => c.Name)];
        bool waits = IsHost && AwaitsSomebody(_session!, _shown);
        string enemy = waits ? _onlyHouse ? T("No internet: only friends near you") : T("Nobody else is here") : _shown.Missing == "enemy" && _shown.Race != null || all.Length < 2 ? T("Nobody else is here") : _shown.Missing == "enemy" ? T("All are in one team") : other != null ? T($"{other.Name} has another coast") : ""; // no text
        // They still read how the last match went. Nobody begins without them.
        string[] away = [.. _shown.Chairs.Where(c => c is { Kind: ChairKind.Person, Away: true } && c != Mine).Select(c => c.Name)];
        string why = away.Length > 0 ? T($"At the result: {Menu.Facts(away)}") : enemy != "" ? enemy : draws != null ? draws == Mine ? T("The coast is being drawn") : T($"{draws.Name} is still drawing the coast") : (IsHost || Mine.Ready) && _shown.Missing == "ready" ? $"{T("Not ready")}: {Menu.Facts(rest)}" : IsHost || !Mine.Ready || _shown.Missing != null ? "" : T($"{_shown.Chairs[0].Name} can start now");
        if (_other is { } match) { DressGo(T("JOIN"), true, false, T($"{match.Host} has a match open too")); return; }
        DressGo(IsHost ? _shown.Running != null ? T("NEXT MATCH") : _shown.Race == null && _session!.IsRevenge ? Again : T("START") : Mine.Ready ? T("WAIT FOR ME") : T("READY", "person"), IsHost || !Mine.Ready, IsHost && (waits || _shown.Missing != null), why);
    }

    /// <summary>The large key always says what it does, and small below it why it rests or what is missing.</summary>
    private void DressGo(string says, bool main, bool locked, string why)
    {
        const float room = SlabFoot.Wide - 40;
        (_go!.Disabled, _go.Text) = (locked, Shown(says).Caps());
        Menu.Dress(_go, main ? Menu.Kind.Main : Menu.Kind.Plain, Menu.Letters(_go.Text, Language.Rtl && why != "" ? Kit.Great : Kit.Vast, room, Look.Title)); // Arabic letters reach down into the small line
        _goAbout!.Text = why;
        _goAbout.AddThemeColorOverride("font_color", locked ? Kit.Rest : main ? new Color(Kit.Ground, 0.9f) : Kit.Quiet); // no text
        _goAbout.AddThemeFontSizeOverride("font_size", Menu.Letters(why, Kit.Text, room, Look.Strong, true)); // no text
        if (why != "") foreach (string state in (ReadOnlySpan<string>)["normal", "hover", "pressed", "hover_pressed", "disabled"]) (_go.GetThemeStylebox(state).ContentMarginTop, _go.GetThemeStylebox(state).ContentMarginBottom) = (0, 26); // no text
    }
}
