using Godot;
using TidebreakWars.Rules;
using TidebreakWars.Together;

namespace TidebreakWars.Game;

// Open matches: those of strangers below the matches of the house, and the third choice of who may join my own. docs/open-matches.md
public sealed partial class TogetherScreen
{
    // ---- The list ----

    private OpenSearch? _open;
    private IReadOnlyList<OpenMatch>? _pretendedOpen;
    private bool _openChanged, _openLooked, _openSilent;

    /// <summary>For pictures and tests: these stand in the list, and nobody is looked for.</summary>
    internal void PretendOpen(params OpenMatch[] all) { _pretendedOpen = all; if (IsInsideTree()) ShowOpen(); }
    internal IReadOnlyList<OpenMatch> OpenOnes => _pretendedOpen ?? _open?.Found ?? [];

    internal OpenSearch? Search => _open;

    // Who looks writes himself down too, so nobody is looked for before the player knows what that means.
    private void LookForOpen()
    {
        if (_pretendedOpen != null || !FarDoor.Agreed || !FarDoor.CanLook) return;
        if (_open == null)
            try { _open = new OpenSearch(new UdpCarrier(), Pack.Rules, Main.HandClock); }
            catch (System.Net.Sockets.SocketException) { return; }
        _openChanged |= _open.Look() | _openLooked != _open.HasLooked | _openSilent != _open.IsSilent;
        (_openLooked, _openSilent) = (_open.HasLooked, _open.IsSilent);
        // Not under a finger.
        if (!_openChanged || Input.IsMouseButtonPressed(MouseButton.Left)) return;
        _openChanged = false;
        ShowOpen();
    }

    private void EndOpen() { _open?.Dispose(); _open = null; }

    private void AddOpen(VBoxContainer list)
    {
        if (_choices.Length > 0) return;
        bool agreed = FarDoor.Agreed || _pretendedOpen != null;
        var head = new OpenHead(this) { Name = "OpenHead", CustomMinimumSize = new Vector2(0, Strip), MouseFilter = MouseFilterEnum.Ignore }; // no text
        list.AddChild(head);
        if (!agreed)
        {
            var show = new HouseKey("", T("Open matches"), "", T("Show"), this) { Name = "ShowOpen", SizeFlagsHorizontal = SizeFlags.ExpandFill, Disabled = _session != null }; // no text
            show.SetMeta(Says, T("Open matches"));
            show.Pressed += () => { Main.Click(); AgreeFirst(() => { ShowHouses(Houses); FocusOn("OpenMatch"); }); }; // no text
            list.AddChild(show);
            head.Visible = false;
            return;
        }
        FillOpen(list, head);
    }

    // Cards come all the time. The rows that are there stay, and only what is new is made: nothing jumps away from a pointer.
    private void ShowOpen()
    {
        if (_choices.Length == 0 && _houses?.FindChildren("OpenHead", "Control", true, false).OfType<OpenHead>().FirstOrDefault(h => h.Visible) is { } head && head.GetParent() is VBoxContainer list) // no text
        {
            string focused = Focused;
            if (!FillOpen(list, head)) return;
            SizeHouses();
            if (_letters == null) Reach(_window ?? this);
            if (focused != Focused) FocusOn(focused);
        }
        else ShowHouses(Houses);
    }

    private readonly Dictionary<ulong, HouseKey> _openRows = [];

    /// <returns>Whether a row has come or gone.</returns>
    private bool FillOpen(VBoxContainer list, OpenHead head)
    {
        IReadOnlyList<OpenMatch> all = OpenOnes;
        bool other = false;
        foreach ((ulong id, HouseKey key) in _openRows.ToArray())
        {
            bool here = IsInstanceValid(key) && key.GetParent() == list;
            if (here && all.Any(o => o.Id == id)) continue;
            _openRows.Remove(id);
            if (!here) continue;
            list.RemoveChild(key);
            key.QueueFree();
            other = true;
        }
        string none = all.Count > 0 ? "" : _openSilent ? T("No internet") : _openLooked ? T("No matches now") : "";
        // Where nothing else stands on this page the sea says it, and once is enough.
        bool alone = _shore is { Looks: true };
        _shore?.None = alone ? none : "";
        head.Now = alone || all.Count > 0 ? "" : none != "" ? none : T("Looking");
        foreach (OpenMatch one in all)
        {
            OpenCard card = one.Card;
            string people = P(card.People, $"{card.People} player", $"{card.People} players"), computers = card.Computers == 0 ? "" : P(card.Computers, $"{card.Computers} computer", $"{card.Computers} computers");
            string about = Menu.Facts([.. new[] { card.Map == "" ? "" : MapName.Full(card.Map), people, computers, card.Minutes > 0 ? P(card.Minutes, $"{card.Minutes} minute", $"{card.Minutes} minutes") : "" }.Where(f => f != "")]);
            bool mine = FarDoor.LastOpen == one.Id;
            string state = mine ? T("COME BACK") : T("JOIN");
            if (!_openRows.TryGetValue(one.Id, out HouseKey? key))
            {
                key = _openRows[one.Id] = new HouseKey(card.Map, Full(card.Host), about, state, this) { Name = $"Open{one.Id}", SizeFlagsHorizontal = SizeFlags.ExpandFill }; // no text
                key.Pressed += () => { Main.Click(); if (OpenOnes.FirstOrDefault(o => o.Id == one.Id) is { } now) JoinOpen(now); };
                list.AddChild(key);
                other = true;
            }
            key.SetMeta(Says, Full(card.Host));
            key.Disabled = _session != null;
            key.Tell(Full(card.Host), about, state, one.Way);
        }
        return other;
    }

    private void JoinOpen(OpenMatch match)
    {
        if (_session != null || _finds || _open is not { } search) return;
        _open = null;                                               // its way goes with the session
        FarDoor.LastOpen = match.Id;
        Join(() => Session.Join(search, match, Identity.Passport, clock: Main.HandClock, version: Main.Version), match.Card.Host);
    }

    /// <summary>The name of this part of the list, and what happens in it.</summary>
    private sealed partial class OpenHead(TogetherScreen page) : Control
    {
        public string Now { get; set { field = value; QueueRedraw(); } } = "";
        public override void _Draw()
        {
            Look.Turn(this);
            float from = page.Slant * (1 - (GlobalPosition.Y - page.GlobalPosition.Y) / page.FootTop);
            DrawColoredPolygon([new(from, 0), new(Size.X, 0), new(Size.X, Size.Y), new(from - page.Slant * Size.Y / page.FootTop, Size.Y)], new Color(Kit.Ground, 0.94f));
            string name = T("Open matches").Caps();
            Look.Plain(this, new Vector2(page.Slant + 24, Size.Y / 2 + Kit.Title * 0.36f), name, Kit.Title, Kit.Rest, font: Look.Title);
            if (Now != "") Look.Plain(this, new Vector2(Size.X - 24, Size.Y / 2 + Kit.Text * 0.36f), Now, Kit.Text, Kit.Quiet, HorizontalAlignment.Right, Look.Strong);
            Look.Straight(this);
        }
    }

    /// <summary>How quick the way is: three strokes, two or one.</summary>
    internal static void DrawWay(CanvasItem on, Vector2 foot, WayKind way, float dim)
    {
        int strokes = 3 - (int)way;
        Color colour = way switch { WayKind.Good => Kit.Chosen, WayKind.Fair => Kit.Rest, _ => Kit.Warning };
        for (int n = 0; n < 3; n++) on.DrawRect(new Rect2(foot + new Vector2(n * 9, -8 - 7 * n), new Vector2(6, 8 + 7 * n)), n < strokes ? new Color(colour, dim) : new Color(Kit.Quiet, 0.3f * dim));
    }

    // ---- Before the first time ----

    /// <summary>Who plays with strangers is asked once. Two keys.</summary>
    private void AgreeFirst(Action then)
    {
        if (FarDoor.Agreed) { then(); return; }
        Control root = null!;
        (root, VBoxContainer body) = Menu.Question(this, T("Strangers will see your internet address"), 860, Close);
        root.Name = "Agree"; // no text
        root.AddChild(new LanguageWindow.OnEsc(Close));
        HBoxContainer row = Menu.Row(body, 14);
        Menu.Key(row, T("Back"), Close, 300, 58, Menu.Kind.Plain, 24, "back").Name = "NotAgreed"; // no text
        Menu.Gap(row);
        Button yes = Menu.Key(row, T("OK"), () => { FarDoor.Agreed = true; Close(); then(); }, 300, 58, Menu.Kind.Main, 24);
        yes.Name = "Agreed"; // no text
        Reach(root);
        yes.GrabFocus();
        _letters = root;                                            // nothing of the page hears a key meanwhile

        void Close()
        {
            if (_letters != root) return;
            _letters = null;
            root.QueueFree();
            Reach(this);
        }
    }

    // ---- Who may join my own ----

    /// <summary>Near me, only with the code, everybody: one press goes on to the next.</summary>
    private void NextWho()
    {
        if (_session!.OnlyKnown && !_session.Open) { _session.OpenAgain(); ShowTable(); return; }
        if (_session.Open) { Take(true, false); return; }
        if (_session.Near) { Take(false, false); return; }
        if (!_session.CanBeOpen) { Take(true, false); return; }
        AgreeFirst(() => { Take(false, true); });

        void Take(bool near, bool open)
        {
            (FarDoor.Near, FarDoor.Everybody) = (near || open, open);
            _session.Near = near || open;
            _session.SetOpen(open, FarDoor.MayWatch);
            ShowTable();
            FocusOn("Who"); // no text
        }
    }

    private bool _openAtFirst;
    /// <summary>The choice of the last table holds for this one too, as soon as it can. A mission or an own coast is for friends.</summary>
    private void FollowOpen(Session session)
    {
        bool wants = FarDoor.Everybody && FarDoor.Agreed && session.CanBeOpen;
        if (session.Open == wants) return;
        session.SetOpen(wants, FarDoor.MayWatch);
        if (_openAtFirst || _stands) ShowTable();
        _openAtFirst = true;
    }

    /// <summary>In an open match computers take the chairs that are still free, and whoever comes later takes their armies.</summary>
    private void FillOpenChairs()
    {
        if (_session is not { Open: true, Table: { } table }) return;
        for (int n = 0; n < table.Chairs.Length; n++) if (table.Chairs[n].Kind == ChairKind.Open) _session.SetChair(n, table.Chairs[n] with { Kind = ChairKind.Computer, Level = LevelNow(table.Chairs) });
    }

    private string? MissingNow => _session is { Open: true } ? _shown!.Filled(BotLevel.Medium).Missing : _shown!.Missing;
}
