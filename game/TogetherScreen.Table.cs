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
    private protected override int Unplaced => _shown!.Chairs.Count(c => c.Kind != ChairKind.Closed && c.Start < 0);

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
    private WaveSide? WavesNow() => MatchChoice.Survival || MatchChoice.Isle ? _session?.Table?.Waves ?? new WaveSide(MatchChoice.Level, MatchChoice.Enemy) : null;

    internal static Table FirstTable()
    {
        int room = MatchChoice.Room;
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
        if (_shown is { Story: null, Race: null }) AddRules(IsHost);
        AddKinds();
        if (IsHost) AddAddress();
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

    private string OwnAddress()
    {
        string address = _address4 ?? HouseCall.Own()?.ToString() ?? "";
        return address != "" && _session!.Port != UdpCarrier.UsualPort && _address4 == null ? $"{address}:{_session.Port}" : address; // no text
    }

    /// <summary>What a friend has to type when he is not in the same house, or is not found by himself.</summary>
    private void AddAddress()
    {
        string address = OwnAddress();
        if (address == "") return;
        // A field that shows the address, and a press copies it.
        Button copy = null!;
        copy = Menu.Quietly(_foot.Keys, $"{T("Address")}: {address}", () => // no text
        {
            DisplayServer.ClipboardSet(address);
            string said = copy.Text;
            (copy.CustomMinimumSize, copy.Text, copy.Disabled) = (copy.Size, T("Copied"), true);
            GetTree().CreateTimer(1.5).Timeout += () => { if (IsInstanceValid(copy)) (copy.Text, copy.Disabled) = (said, false); };
        }, "copy"); // no text
        (copy.Name, copy.SizeFlagsVertical) = ("Copy", SizeFlags.ShrinkCenter); // no text
    }

    private string? _address4;
    /// <summary>For pictures: they show no real address.</summary>
    internal void PretendAddress(string address) => _address4 = address;

    private protected override void Close()
    {
        LeaveCoasts();
        _window?.QueueFree();
        (_window, _leave, _list) = (null, null, null);
        EndDrawing();
        ShowTable();
        FocusOn(_opener);
    }

    private protected override void RulesDone() { if (_session?.Table?.Story == null) _session?.SetFrame(FrameNow(), WavesNow()); Close(); }

    private void Go()
    {
        if (GoRace()) return;
        if (IsHost) _session!.Start((ulong)Time.GetUnixTimeFromSystem());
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
                bool Free(int colour) => _shown.Chairs.All(c => !c.Plays || c.Colour != colour);
                Wish(_session!.Mine with { Colour = Free(MatchChoice.Colour) ? MatchChoice.Colour : Enumerable.Range(0, Sides.Colours).First(Free) });
            }
            Callable.From(Rebuild).CallDeferred();
            return;
        }
        if (_shown.Chairs.Count(c => c.Kind == ChairKind.Person) > before!.Chairs.Count(c => c.Kind == ChairKind.Person)) Main.Click(); // somebody has come
        // More players, or other teams: a coast that chance has drawn and that does not suit them gives way to another one.
        if (IsHost && _shown.Story == null && _shown.Race == null && _shown.Frame.Map == MatchChoice.Map && MatchChoice.SuitCoast(Teams)) { Callable.From(() => TakeMap(() => { })).CallDeferred(); return; }
        // What is behind a window or a list is shown when it closes: else it would close under the hand of the player.
        _late = true;
        if (_window != null) Callable.From(Refresh).CallDeferred();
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
        string enemy = _shown.Missing == "enemy" && _shown.Race != null || all.Length < 2 ? T("Nobody else is here") : _shown.Missing == "enemy" ? T("All are in one team") : other != null ? T($"{other.Name} has another coast") : ""; // no text
        string why = enemy != "" ? enemy : draws != null ? draws == Mine ? T("The coast is being drawn") : T($"{draws.Name} is still drawing the coast") : IsHost && _shown.Missing == "ready" ? $"{T("Not ready")}: {Menu.Facts(rest)}" : IsHost || !Mine.Ready || _shown.Missing != null ? "" : T($"{_shown.Chairs[0].Name} can start now");
        DressGo(IsHost ? _shown.Running != null ? T("NEXT MATCH") : _shown.Race == null && _session!.IsRevenge ? Again : T("START") : Mine.Ready ? T("NOT READY") : T("READY", "person"), IsHost || !Mine.Ready, IsHost && _shown.Missing != null, why);
    }

    /// <summary>The large key. One that cannot be pressed says in itself why. A guest, who can press his, has it below the word.</summary>
    private void DressGo(string says, bool main, bool locked, string why)
    {
        bool tells = locked && why != "";
        const float room = SlabFoot.Wide - 40;
        (_go!.Disabled, _go.Text) = (locked, tells ? why : Shown(says).Caps());
        Menu.Dress(_go, main ? Menu.Kind.Main : Menu.Kind.Plain, tells ? Kit.Title : Menu.Letters(Shown(says).Caps(), Kit.Vast, room, Look.Title));
        _go.AutowrapMode = tells ? TextServer.AutowrapMode.WordSmart : TextServer.AutowrapMode.Off;
        _go.ClipText = tells;
        if (tells)
        {
            // In two lines at most.
            _go.AddThemeFontOverride("font", Look.Strong); // no text
            _go.AddThemeFontSizeOverride("font_size", Look.Wide(why, Kit.Title, Look.Strong) > room ? Menu.Letters(why, Kit.Title, room * 1.75f, Look.Strong, true) : Kit.Title); // no text
            _go.AddThemeConstantOverride("line_spacing", 0); // no text
            _go.AddThemeColorOverride("font_disabled_color", Kit.Rest); // no text
        }
        _goAbout!.Text = locked ? "" : why;
        _goAbout.AddThemeColorOverride("font_color", main ? new Color(Kit.Ground, 0.9f) : Kit.Quiet); // no text
        if (_goAbout.Text != "") foreach (string state in (ReadOnlySpan<string>)["normal", "hover", "pressed", "hover_pressed"]) (_go.GetThemeStylebox(state).ContentMarginTop, _go.GetThemeStylebox(state).ContentMarginBottom) = (0, 24); // no text
    }
}
