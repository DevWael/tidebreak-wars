using System.Net;
using Godot;
using TidebreakWars.Together;
using Phase = TidebreakWars.Together.Stage; // the game has a stage of its own

namespace TidebreakWars.Game;

/// <summary>
/// The way into a match with others. First the matches of the house, an address to type, and the key to open one: TogetherScreen.Door.cs.
/// Then the table where everybody takes a place, on the page of the set-up: TogetherScreen.Table.cs. docs/together.md
/// </summary>
public sealed partial class TogetherScreen : SidesScreen
{
    public event Action? Back;
    /// <summary>Somebody goes home after an evening. The others play on.</summary>
    public event Action<Evening>? Parts;
    /// <summary>The match begins: the session goes on with whoever builds its world.</summary>
    public event Action<Session>? Begins;

    private Session? _session;
    private HouseSearch? _search;
    private HouseDoor? _door;
    private IReadOnlyList<Invitation>? _pretended;
    private string _said = "";
    private bool _sat, _handed, _late; // I had a place at a table; the session is somebody else's now; the table has changed behind an open window
    private string _hostName = "";
    private LineEdit? _address;
    private VBoxContainer? _houses;
    private Shore? _shore;
    private Label? _message;
    private readonly List<Button> _ways = []; // what cannot be pressed while I knock somewhere

    /// <param name="said">Why the last match came to nothing.</param>
    /// <param name="session">A table that stands already, for pictures.</param>
    public TogetherScreen(string said = "", Session? session = null) => (_said, _session) = (said, session);

    /// <summary>For pictures: these matches stand in the list, and nobody is looked for.</summary>
    internal void Pretend(params Invitation[]? all) { _pretended = all; if (IsInsideTree()) ShowHouses(Houses); }

    public override void _Ready()
    {
        MatchChoice.Load();
        FarDoor.Warm();
        TakeKind();
        TakeTable();
        SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        Rebuild();
        Resized += () => { if (_draws != null) return; if (_tight != Menu.Tight) Callable.From(Rebuild).CallDeferred(); else if (_stands) { Arrange(); _late = true; } else ArrangeDoor(); };
    }

    public override void _ExitTree()
    {
        EndOpen();
        _search?.Dispose();
        _door?.Dispose();
        if (!_handed) _session?.Dispose();
        GiveKindBack();
    }

    private protected override void Rebuild()
    {
        string focused = Focused, typed = _address?.Text ?? "";
        LeaveCoasts();
        foreach (Node old in GetChildren()) { RemoveChild(old); old.QueueFree(); }
        (_window, _letters, _leave, _list, _address, _houses, _shore, _message, _late, _stands) = (null, null, null, null, null, null, null, null, false, false);
        _ways.Clear();
        _tight = Menu.Tight;
        _warMap = null;
        if (AtWar) { BuildCoast(); return; }
        if (AtTable) BuildTable();
        else
        {
            BuildDoor(typed);
            Reach(this);
        }
        FocusOn(focused);
    }

    private bool AtTable => _session is { Table: not null, Stage: Phase.Table };

    // ---- In and out ----

    private bool _finds;

    private async void JoinTyped()
    {
        string text = _address?.Text.Trim() ?? "";
        if (text == "" || _session != null || _finds) return;
        (_finds, _said) = (true, "");
        ShowFoot();
        TableCode? code = TableCode.Read(text);
        if (code == null && !TableCode.IsMeant(text))
        {
            // As it was before there were codes: the address of a computer in the house or in a private network. It tells its code.
            IPEndPoint? at = await HouseCall.Find(text);
            code = at == null ? null : await HouseCall.AskCode(at);
            if (!IsInstanceValid(this) || !IsInsideTree() || !_finds) return;
            _finds = false;
            if (at == null) { _said = T("No such address"); ShowFoot(); return; }
            Join(() => code == null ? Session.Join(new UdpCarrier(), at, Identity.Passport, clock: Main.HandClock, version: Main.Version) : FarDoor.Join(FarDoor.To(code, at)), "");
            return;
        }
        _finds = false;
        if (code == null) { _said = T("No code has these digits"); ShowFoot(); return; }
        Join(() => FarDoor.Join(FarDoor.To(code)), "");
    }

    private async void JoinHouse(Invitation match)
    {
        if (_session != null || _finds) return;
        // Without this the host would say the same, a moment later.
        if (match.Rules != Pack.Rules) { _said = Say(Refusal.OtherVersion, match.Version); ShowFoot(); return; }
        EndOpen();
        (_finds, _said) = (true, "");
        ShowFoot();
        Session session;
        try { session = await FarDoor.Join(match); }
        catch (System.Net.Sockets.SocketException) { _finds = false; _said = T("No network"); ShowFoot(); return; }
        if (!IsInstanceValid(this) || !IsInsideTree() || !_finds) { session.Dispose(); return; }
        _finds = false;
        Join(() => session, match.Host);
    }

    private void Join(Func<Session> way, string host)
    {
        (_said, _sat, _hostName) = ("", false, host);
        try { TakeSession(way()); }
        catch (System.Net.Sockets.SocketException) { _said = T("No network"); }
        ShowFoot();
        ShowHouses(Houses);
    }

    /// <summary>Somebody goes back to his friends: he knocks at once.</summary>
    internal void GoTo(Func<Session> way)
    {
        _sat = false;
        try { TakeSession(way()); }
        catch (System.Net.Sockets.SocketException) { _said = T("No network"); }
        ShowFoot();
    }

    private void OpenMatch()
    {
        if (_session != null || _finds) return;
        (_said, _sat) = ("", true);
        EndOpen();
        try { TakeSession(Session.Host(FarDoor.Table(UdpCarrier.AtUsualPort()), Identity.Passport, FirstTable(), clock: Main.HandClock, version: Main.Version)); _session!.Count(Evenings.Now, Evenings.All.FirstOrDefault()); }
        catch (System.Net.Sockets.SocketException) { _said = T("No network"); ShowFoot(); return; }
        Callable.From(Rebuild).CallDeferred();
    }

    /// <summary>Esc and BACK: from the table to the matches of the house, and from there to the first screen.</summary>
    public void Leave()
    {
        _finds = false;
        if (_session == null) { Back?.Invoke(); return; }
        if (_session.Evening is { IsEmpty: false } evening) { _session.Dispose(); Parts?.Invoke(evening); return; }
        LeaveTable("");
    }

    private void LeaveTable(string said)
    {
        FarDoor.Write(_session);
        _session?.Dispose();
        _door?.Dispose();
        _search?.Dispose(); // it still knows my own table
        _search = null;
        (_session, _door, _said, _shown, _handed, _other) = (null, null, said, null, false, null);
        (_choices, _stoodAt) = ([], null);
        Callable.From(Rebuild).CallDeferred();
    }

    /// <summary>Why somebody is not let in, in a few words.</summary>
    internal static string Say(Refusal why, string other = "") => why switch
    {
        Refusal.None => "",
        Refusal.OtherVersion => other != "" && other != Main.Version ? T($"Other version: {other}. You have {Main.Version}") : T("Not the same version of the game"),
        Refusal.Full => T("No place is free"),
        Refusal.Running => T("The match has begun without you"),
        Refusal.SentAway => T("The host has sent you away"),
        Refusal.Nobody => T("Nobody is at this table"),
        Refusal.NoWay => T("No answer. If the table is open, try a phone as the network, or UPnP in the router"),
        Refusal.NotLetIn => T("The host did not let you in"),
        Refusal.Stood => T("You gave no orders for a long time"),
        Refusal.TooSlow => T("Your connection is too slow for this match"),
        Refusal.TooLate => T("The time to choose is over"),
        _ => T("No answer"),
    };

    public override void _Process(double delta)
    {
        FollowHost(delta);
        if (_handed) return;
        if (_session is { } session)
        {
            session.Look();
            FollowDoor(session);
            switch (session.Stage)
            {
                case Phase.Refused:
                    LeaveTable(_sat && session.Refusal == Refusal.NoAnswer ? T("The host has left") : Say(session.Refusal, session.OtherVersion));
                    return;
                case Phase.Loading or Phase.Playing:
                    _handed = true;
                    FarDoor.Write(session);
                    FarDoor.Keep(session.Code);                     // whoever falls out of it finds back
                    Begins?.Invoke(session);
                    return;
                case Phase.Table:
                    if (FollowRace(session)) return;
                    if (session.IsHost) { (_door ??= new HouseDoor(session)).Look(); LookBeside(session); FollowOpen(session); FollowBook(session); FollowCode(); }
                    if (!ReferenceEquals(session.Table, _shown)) TableChanged();
                    if (!_sat && !session.IsHost) FarDoor.Keep(session.Code);
                    _sat = true;
                    break;
            }
        }
        else if (_pretended == null)
        {
            _changed |= (_search ??= new HouseSearch(Identity.Passport)).Look();
            // Not under a finger: a new list between down and up would swallow the click.
            if (_changed && !Input.IsMouseButtonPressed(MouseButton.Left)) { _changed = false; ShowHouses(_search.Found); }
            LookForOpen();
        }
        _warMap?.FollowFriends(delta);
        FollowEvening();
        if (!_stands) return;
        if (_late && _window == null) ShowTable();
        MoveSea(delta);
    }
}
