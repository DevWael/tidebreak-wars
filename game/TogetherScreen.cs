using System.Net;
using Godot;
using TidebreakWars.Together;
using Phase = TidebreakWars.Together.Stage; // the game has a stage of its own

namespace TidebreakWars.Game;

/// <summary>Who I am in a match with others: a name that I have typed, and a number drawn by chance that brings me back into a match that I have left. It is kept in together.cfg and never shown.</summary>
internal static class Identity
{
    private const string Path = "user://together.cfg";
    private static ulong _key;
    private static string? _name;
    /// <summary>Nothing about the person or the computer is taken for it.</summary>
    private static string First => T("Player");

    /// <summary>What stands in the field.</summary>
    public static string Name { get { Load(); return string.IsNullOrWhiteSpace(_name) ? First : _name!; } }
    /// <summary>The person has never typed a name.</summary>
    public static bool IsNew { get { Load(); return string.IsNullOrWhiteSpace(_name); } }

    public static Passport Passport { get { Load(); return new Passport(Name, _key, MatchChoice.Country); } }

    public static void SetName(string name)
    {
        Load();
        _name = name.Trim();
        Save();
    }

    private static void Load()
    {
        if (_key != 0) return;
        var file = new ConfigFile();
        if (file.LoadWhole(Path))
        {
            _name = file.GetValue("me", "name", "").AsString();
            if (_name.Length > Post.MostName) _name = _name[..Post.MostName];
            _ = ulong.TryParse(file.GetValue("me", "key", "").AsString(), System.Globalization.NumberStyles.HexNumber, null, out _key);
        }
        if (_key != 0) return;
        _key = Passport.New("").Key;
        Save();
    }

    private static void Save()
    {
        var file = new ConfigFile();
        file.SetValue("me", "name", _name ?? "");
        file.SetValue("me", "key", $"{_key:x16}"); // no text
        if (!file.SaveWhole(Path)) GD.PushWarning("The name for matches together could not be saved.");
    }
}

/// <summary>
/// The way into a match with others. First the matches of the house, an address to type, and the key to open one: this file.
/// Then the table where everybody takes a place: TogetherScreen.Table.cs. docs/together.md
/// </summary>
public sealed partial class TogetherScreen : ChoiceScreen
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
    private Label? _foot;
    private readonly List<Button> _ways = []; // what cannot be pressed while I knock somewhere

    /// <param name="said">Why the last match came to nothing.</param>
    /// <param name="session">A table that stands already, for pictures.</param>
    public TogetherScreen(string said = "", Session? session = null) => (_said, _session) = (said, session);

    /// <summary>For pictures: these matches stand in the list, and nobody is looked for.</summary>
    internal void Pretend(params Invitation[] all) { _pretended = all; if (IsInsideTree()) ShowHouses(all); }

    public override void _Ready()
    {
        MatchChoice.Load();
        TakeKind();
        TakeTable();
        SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        Build();
        Resized += () => { if (_tight != Menu.Tight) Callable.From(Build).CallDeferred(); };
    }

    public override void _ExitTree()
    {
        _search?.Dispose();
        _door?.Dispose();
        if (!_handed) _session?.Dispose();
        GiveKindBack();
    }

    private void Build()
    {
        string focused = Focused, typed = _address?.Text ?? "";
        foreach (Node old in GetChildren()) { RemoveChild(old); old.QueueFree(); }
        (_window, _leave, _list, _address, _houses, _foot, _rows, _late) = (null, null, null, null, null, null, null, false);
        _ways.Clear();
        _tight = Menu.Tight;
        _warMap = null;
        if (AtWar) { BuildCoast(); return; }
        (Control root, VBoxContainer body) = Menu.Screen("ebb", T("Play together"), dark: 0.52f);
        AddChild(root);
        if (AtTable) BuildTable(body); else BuildDoor(body, typed);
        Reach(this);
        FocusOn(focused);
    }

    private bool AtTable => _session is { Table: not null, Stage: Phase.Table };

    // ---- The matches of the house ----

    private void BuildDoor(VBoxContainer body, string typed)
    {
        HBoxContainer two = Menu.Row(body, _tight ? 12 : 16);
        two.SizeFlagsVertical = SizeFlags.ExpandFill;
        VBoxContainer left = Menu.Panel(two, 12, 0, true, 24, 20);
        Menu.Heading(left, T("Matches near you"), 30);
        _houses = Menu.Column(left, 8);
        _houses.SizeFlagsVertical = SizeFlags.ExpandFill;
        ShowHouses(Houses);

        VBoxContainer right = Menu.Panel(two, 12, _tight ? 480 : 560, sides: 24, above: 20);
        var picture = new SetupScreen.OwnPicture { SizeFlagsVertical = SizeFlags.ExpandFill, CustomMinimumSize = new Vector2(0, 200) };
        right.AddChild(picture);
        picture.Show(Nation.Find(MatchChoice.Country)!, true);
        Menu.Heading(right, T("Your name"), 30);
        LineEdit name = Letters(right, "NameField", Identity.IsNew ? "" : Identity.Name, Post.MostName, Identity.Name);
        name.TextChanged += Identity.SetName;
        Menu.Line(right);
        Menu.Heading(right, T("Address"), 30);
        HBoxContainer row = Menu.Row(right, 10);
        _address = Letters(row, "AddressField", typed, 60, "192.168.1.20"); // no text
        _address.TextSubmitted += _ => JoinTyped();
        Button join = Menu.Key(row, T("JOIN"), JoinTyped, 150, 52, size: 24);
        (join.Name, join.Disabled) = ("JoinTyped", typed.Trim() == ""); // no text
        _address.TextChanged += text => join.Disabled = text.Trim() == "" || _session != null;

        HBoxContainer foot = Menu.Row(body, 14);
        Menu.Key(foot, T("Back"), Leave, 170, 56, size: 22, icon: "back").SizeFlagsVertical = SizeFlags.ShrinkCenter;
        _foot = Menu.Words(foot, "", 22, font: Look.Strong);
        (_foot.SizeFlagsHorizontal, _foot.ClipText, _foot.TextOverrunBehavior) = (SizeFlags.ExpandFill, true, TextServer.OverrunBehavior.TrimEllipsis);
        Conquest.Alliance? war = Wars.Newest;
        Button coast = Menu.Key(foot, war == null ? T("CONQUEST") : Menu.Facts(T("CONQUEST"), T($"Round {war.War.Round}")), OpenWar, _tight ? 330 : 370, 64, war == null ? Menu.Kind.Plain : Menu.Kind.Main, 30, "flag");
        coast.Name = "OpenWar"; // no text
        _ways.Add(coast);
        Button open = Menu.Key(foot, T("OPEN A MATCH"), OpenMatch, _tight ? 380 : 420, 64, war == null ? Menu.Kind.Main : Menu.Kind.Plain, 34, "plus");
        open.Name = "OpenMatch"; // no text
        _ways.Add(join);
        _ways.Add(open);
        ShowFoot();
    }

    private static LineEdit Letters(Container into, string name, string text, int most, string empty)
    {
        var field = new LineEdit { Name = name, Text = text, MaxLength = most, PlaceholderText = empty, CustomMinimumSize = new Vector2(200, 52), SizeFlagsHorizontal = SizeFlags.ExpandFill, CaretBlink = true, SelectAllOnFocus = true };
        var ground = new StyleBoxFlat { BgColor = new Color("06121a"), BorderColor = new Color("4d6472"), ContentMarginLeft = 14, ContentMarginRight = 14 };
        ground.SetBorderWidthAll(1);
        ground.SetCornerRadiusAll(3);
        var lit = (StyleBoxFlat)ground.Duplicate();
        lit.BorderColor = Menu.Sea;
        field.AddThemeStyleboxOverride("normal", ground);
        field.AddThemeStyleboxOverride("focus", lit);
        field.AddThemeFontOverride("font", Look.Strong);
        field.AddThemeFontSizeOverride("font_size", 24);
        field.AddThemeColorOverride("font_color", Menu.Ink);
        field.AddThemeColorOverride("font_placeholder_color", new Color(Menu.Quiet, 0.45f));
        field.AddThemeColorOverride("caret_color", Menu.Gold);
        field.AddThemeColorOverride("selection_color", new Color("1f6f9c"));
        into.AddChild(field);
        return field;
    }

    internal IReadOnlyList<Invitation> Houses => _pretended ?? _search?.Found ?? [];
    private bool _changed;          // the list of the house is not the one on the screen

    private void ShowHouses(IReadOnlyList<Invitation> all)
    {
        if (_houses == null) return;
        string focused = Focused;
        foreach (Node old in _houses.GetChildren()) { if (old is Button key) _ways.Remove(key); _houses.RemoveChild(old); old.QueueFree(); }
        if (all.Count == 0) { _houses.AddChild(new Waves { SizeFlagsVertical = SizeFlags.ExpandFill, SizeFlagsHorizontal = SizeFlags.ExpandFill }); return; }
        (_, VBoxContainer list) = RecordScreen.Scroll(_houses, 8);
        foreach (Invitation one in all)
        {
            var key = new HouseKey(one) { Name = $"House{one.Id}", CustomMinimumSize = new Vector2(0, _tight ? 118 : 132), SizeFlagsHorizontal = SizeFlags.ExpandFill, Disabled = one.Runs && !one.Mine && !CanWatch(one) || !one.Runs && one.People >= one.Places || _session != null }; // no text
            key.Pressed += () => { Main.Click(); JoinHouse(one); };
            list.AddChild(key);
        }
        Reach(_window ?? this);
        FocusOn(focused);
    }

    /// <summary>A match that somebody in the house has opened: its map, who opened it, and how many places are taken.</summary>
    private sealed partial class HouseKey(Invitation match) : SetupScreen.Tile
    {
        private readonly int _round = match.Map.StartsWith(HouseCall.Coast) && int.TryParse(match.Map[HouseCall.Coast.Length..], out int round) ? round : 0;
        private readonly Texture2D? _picture = match.Map.StartsWith(HouseCall.Coast) ? GD.Load<Texture2D>("res://assets/menu/coast.webp") : Rules.MapFile.All.FirstOrDefault(m => m.Title == match.Map) is { } plan ? Handed.Texture(MapCard.Paint(plan.Id, 1.2f)) : null;

        protected override void Paint()
        {
            float dim = Disabled ? 0.5f : 1;
            var photo = new Rect2(8, 8, (Size.Y - 16) * 1.7f, Size.Y - 16);
            if (_picture != null)
            {
                Vector2 size = _picture.GetSize(), part = photo.Size / Math.Max(photo.Size.X / size.X, photo.Size.Y / size.Y);
                Look.Unmirrored(this, _picture, photo, new Color(1, 1, 1, dim), new Rect2((size - part) / 2, part));
            }
            else CoastSign.Chart(this, photo, null); // nobody draws a coast only for this list
            string state = match.Mine ? T("COME BACK") : match.Runs ? CanWatch(match) ? T("WATCH") : T("Has begun") : match.People >= match.Places ? T("Full") : T("JOIN");
            const float side = 210;
            float x = photo.End.X + 22, room = Size.X - x - side - 20;
            Look.Plain(this, new Vector2(x, Size.Y / 2 - 6), match.Host, Menu.Letters(match.Host, 32, room, Look.Title), new Color(Menu.Ink, dim), font: Look.Title);
            string about = Menu.Facts(_round > 0 ? Menu.Facts(T("Conquest"), T($"Round {_round}")) : MapName.Full(match.Map), P(match.Places, $"{match.People} of {match.Places} player", $"{match.People} of {match.Places} players"));
            Look.Plain(this, new Vector2(x, Size.Y / 2 + 28), about, Menu.Letters(about, 21, room, Look.Letters), new Color(Menu.Quiet, dim));
            var door = new Rect2(Size.X - side - 14, Size.Y / 2 - 27, side, 54);
            if (!Disabled) Look.Part(this, door, IsHovered() ? new Color("ffc861") : Menu.Gold, Menu.Dark, 2);
            Look.Plain(this, door.GetCenter() + new Vector2(0, 9), state, Menu.Letters(state, 26, side - 16, Look.Title), Disabled ? Menu.Quiet : new Color("2a1c02"), HorizontalAlignment.Center, Look.Title);
        }
    }

    /// <summary>Nobody was found yet: a call goes over the water again and again.</summary>
    private sealed partial class Waves : Control
    {
        public override void _Ready() => MouseFilter = MouseFilterEnum.Ignore;
        public override void _Process(double delta) => QueueRedraw();

        public override void _Draw()
        {
            Vector2 middle = Size / 2 - new Vector2(0, 20);
            double clock = Time.GetTicksMsec() / 1000.0;
            for (int n = 0; n < 4; n++)
            {
                float far = (float)((clock / 4 + n / 4.0) % 1);
                DrawArc(middle, 34 + far * Math.Min(190, Size.Y / 2 - 60), 0, Mathf.Tau, 96, new Color(Menu.Sea, 0.55f * (1 - far)), 2.5f, true);
            }
            DrawCircle(middle, 36, new Color(Menu.Dark, 0.9f), true, -1, true);
            Look.Icon(this, "lighthouse", middle, 48, Menu.Ink);
            Look.Plain(this, new Vector2(middle.X, Size.Y - 26), T("Looking for matches"), 24, Menu.Quiet, HorizontalAlignment.Center, Look.Strong);
        }
    }

    private void ShowFoot()
    {
        bool knocks = _session is { Stage: Phase.Knocking };
        foreach (Button way in _ways.Where(IsInstanceValid)) way.Disabled = knocks || _finds || way.Name == "JoinTyped" && _address?.Text.Trim() == ""; // no text
        if (_foot == null) return;
        _foot.Text = knocks || _finds ? T("Connecting") : _said;
        _foot.AddThemeColorOverride("font_color", knocks || _finds ? Menu.Gold : new Color("ff9a86"));
    }

    // ---- In and out ----

    private bool _finds;

    private async void JoinTyped()
    {
        string text = _address?.Text.Trim() ?? "";
        if (text == "" || _session != null || _finds) return;
        (_finds, _said) = (true, "");
        ShowFoot();
        IPEndPoint? at = await HouseCall.Find(text);
        if (!IsInstanceValid(this) || !IsInsideTree() || !_finds) return;
        _finds = false;
        if (at == null) { _said = T("No such address"); ShowFoot(); return; }
        Join(at, "");
    }

    private void JoinHouse(Invitation match)
    {
        if (_session != null || _finds) return;
        // Without this the host would say the same, a moment later.
        if (match.Rules != Pack.Rules) { _said = Say(Refusal.OtherVersion, match.Version); ShowFoot(); return; }
        Join(match.At, match.Host);
    }

    private void Join(IPEndPoint at, string host)
    {
        (_said, _sat, _hostName) = ("", false, host);
        try { TakeSession(Session.Join(new UdpCarrier(), at, Identity.Passport, version: Main.Version)); }
        catch (System.Net.Sockets.SocketException) { _said = T("No network"); }
        ShowFoot();
        ShowHouses(Houses);
    }

    private void OpenMatch()
    {
        if (_session != null || _finds) return;
        (_said, _sat) = ("", true);
        try { TakeSession(Session.Host(UdpCarrier.AtUsualPort(), Identity.Passport, FirstTable(), version: Main.Version)); _session!.Count(Evenings.Now, Evenings.All.FirstOrDefault()); }
        catch (System.Net.Sockets.SocketException) { _said = T("No network"); ShowFoot(); return; }
        Callable.From(Build).CallDeferred();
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
        _session?.Dispose();
        _door?.Dispose();
        (_session, _door, _said, _shown, _handed) = (null, null, said, null, false);
        Callable.From(Build).CallDeferred();
    }

    /// <summary>Why somebody is not let in, in a few words.</summary>
    internal static string Say(Refusal why, string other = "") => why switch
    {
        Refusal.None => "",
        Refusal.OtherVersion => other != "" && other != Main.Version ? T($"Other version: {other}. You have {Main.Version}") : T("Not the same version of the game"),
        Refusal.Full => T("No place is free"),
        Refusal.Running => T("The match has begun without you"),
        Refusal.SentAway => T("The host has sent you away"),
        _ => T("No answer"),
    };

    public override void _Process(double delta)
    {
        if (_handed) return;
        if (_session is { } session)
        {
            session.Look();
            switch (session.Stage)
            {
                case Phase.Refused:
                    LeaveTable(_sat && session.Refusal == Refusal.NoAnswer ? T("The host has left") : Say(session.Refusal, session.OtherVersion));
                    return;
                case Phase.Loading or Phase.Playing:
                    _handed = true;
                    Begins?.Invoke(session);
                    return;
                case Phase.Table:
                    if (FollowRace(session)) return;
                    if (session.IsHost) (_door ??= new HouseDoor(session)).Look();
                    if (!ReferenceEquals(session.Table, _shown)) TableChanged();
                    _sat = true;
                    break;
            }
        }
        else if (_pretended == null)
        {
            _changed |= (_search ??= new HouseSearch(Identity.Passport)).Look();
            // Not under a finger: a new list between down and up would swallow the click.
            if (_changed && !Input.IsMouseButtonPressed(MouseButton.Left)) { _changed = false; ShowHouses(_search.Found); }
        }
        _warMap?.FollowFriends(delta);
        FollowEvening();
        MoveSea(delta);
    }
}
