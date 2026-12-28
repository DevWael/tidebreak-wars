using Godot;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

/// <summary>
/// The match set-up. Large is what everybody chooses: the own country, the shore, and how well the computer plays. The country
/// of the computer and the rules of the match show what is set now, and open when somebody wants to change them. Every choice is saved at once.
/// </summary>
public sealed partial class SetupScreen : Control
{
    public event Action? Start, Back;

    // Everything must fit when text and panels are at their largest: 1600 x 900 of these units.
    private bool _tight;
    private int PanelEdge => _tight ? 14 : 22;

    private readonly Dictionary<string, FlagKey> _own = [], _other = [];
    private CountryCard _card = null!;
    private OpponentKey _opponent = null!;
    private Label _computers = null!;
    private Button _more = null!;
    private Button[] _levels = [];
    private readonly List<Label> _rules = [];
    private (Control Line, Control Rule) _hour;
    private Control? _window;
    private Action? _leave; // what Esc does in the window, when it is not just to close it

    public override void _Ready()
    {
        MatchChoice.Load();
        SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        Build();
        Resized += () => { if (_tight != Menu.Tight) Callable.From(Build).CallDeferred(); };
    }

    // Again when the window or the size of the text changes so much that everything has to move closer together.
    private void Build()
    {
        string focused = Focused;
        foreach (Node old in GetChildren()) { RemoveChild(old); old.QueueFree(); }
        (_window, _leave, _list) = (null, null, null);
        _tight = Menu.Tight;
        _own.Clear();
        _shores.Clear();
        _rules.Clear();
        _sea = -1;
        (Control root, VBoxContainer body) = Menu.Screen("ebb", T("Match set-up"), dark: 0.52f);
        AddChild(root);
        HBoxContainer both = Menu.Row(body, 18);
        both.SizeFlagsVertical = SizeFlags.ExpandFill;
        AddCountry(both);
        VBoxContainer right = Menu.Column(both, _tight ? 10 : 16);
        right.CustomMinimumSize = new Vector2(_tight ? 660 : 790, 0);
        AddShore(right);
        AddOpponent(right);
        AddRules(body);
        HBoxContainer foot = Menu.Row(body, 14);
        Menu.Key(foot, T("Back"), () => Back?.Invoke(), 170, 56, size: 22, icon: "back");
        Menu.Gap(foot);
        Menu.Key(foot, T("START"), () => { TakeNumber(); Start?.Invoke(); }, 330, 64, Menu.Kind.Main, 36).Name = "Go";
        Refresh();
        Reach(this);
        FocusOn(focused);
    }

    // ---- The own country ----

    private void AddCountry(HBoxContainer into)
    {
        VBoxContainer panel = Menu.Panel(into, _tight ? 8 : 12, 0, true, 24, PanelEdge);
        HBoxContainer head = Menu.Row(panel, 14);
        _country = Menu.Heading(head, T("Your country"), 28);
        Menu.Gap(head);
        AddColours(head);
        AddFlags(panel, _own, id => { MatchChoice.SetCountry(id); Refresh(); }, _tight ? 72 : 84, true);
        Menu.Line(panel);
        panel.AddChild(_card = new CountryCard { SizeFlagsVertical = SizeFlags.ExpandFill });
    }

    private readonly List<ColourKey> _colours = [];
    private Label _colour = null!, _country = null!;

    /// <summary>The own colour with one press. What a computer has cannot be taken.</summary>
    private void AddColours(HBoxContainer into)
    {
        _colours.Clear();
        _colour = Menu.Words(into, "", 19, Menu.Ink, Look.Strong);
        HBoxContainer row = Menu.Row(into, 5);
        for (int n = 0; n < Sides.Colours; n++)
        {
            int colour = n;
            var key = new ColourKey(n) { Name = $"Own{n}", CustomMinimumSize = new Vector2(36, 34), SizeFlagsVertical = SizeFlags.ShrinkCenter };
            key.Pressed += () => { Main.Click(); MatchChoice.SetColour(0, colour); Refresh(); };
            row.AddChild(key);
            _colours.Add(key);
        }
    }

    /// <summary>A colour to choose for yourself. A cross says that a computer has it.</summary>
    private sealed partial class ColourKey(int colour) : Tile
    {
        public void Mark() { (Chosen, Disabled) = (MatchChoice.Colour == colour, MatchChoice.HolderOfColour(colour) > 0); QueueRedraw(); }

        public override void _Draw()
        {
            var box = new Rect2(3, 3, Size.X - 6, Size.Y - 6);
            DrawRect(box.Grow(3), Chosen ? Colors.White : IsHovered() && !Disabled ? Menu.Sea : Menu.Dark);
            if (Chosen) DrawRect(box.Grow(0.5f), Menu.Dark);
            DrawRect(Chosen ? box.Grow(-1.5f) : box, new Color(Sides.Shade(colour), Disabled ? 0.35f : 1));
            if (Disabled) Look.Icon(this, "lost", box.GetCenter(), 20, Menu.Ink);
        }

        protected override void Paint() { }
    }

    /// <summary>All ten countries in two rows, one for each union.</summary>
    private static void AddFlags(VBoxContainer into, Dictionary<string, FlagKey> keys, Action<string> choose, float high, bool about)
    {
        foreach (Union union in Enum.GetValues<Union>())
        {
            VBoxContainer part = Menu.Column(into, 3);
            Menu.Named(part, Nation.NameOf(union));
            HBoxContainer row = Menu.Row(part, 8);
            foreach (Nation nation in Nation.All.Where(n => n.Union == union))
            {
                var key = keys[nation.Id] = new FlagKey(nation) { CustomMinimumSize = new Vector2(120, high), SizeFlagsHorizontal = SizeFlags.ExpandFill };
                key.Pressed += () => { Main.Click(); choose(nation.Id); };
                row.AddChild(key);
            }
        }
    }

    /// <summary>The button of a country, for the self-test. Those of the opponent are only there while their window is open.</summary>
    public Button KeyOf(string country, bool enemy) => (enemy ? _other : _own)[country];

    /// <summary>What stands under the name of the opponent, for the self-test: with several computers who plays with whom.</summary>
    public string OpponentAbout => _opponent.About;

    // ---- The opponent ----

    private void AddOpponent(VBoxContainer into)
    {
        VBoxContainer panel = Menu.Panel(into, _tight ? 7 : 10, 0, true, 24, PanelEdge);
        HBoxContainer head = Menu.Row(panel, 12);
        _computers = Menu.Heading(head, "", 28);
        Menu.Gap(head);
        _survival = Menu.Key(head, T("Survival"), () => { MatchChoice.SetSurvival(!MatchChoice.Survival); Callable.From(Build).CallDeferred(); }, 0, 38, size: 19, icon: "shield", option: true);
        _survival.Name = "Survival";
        _more = Menu.Key(head, T("Players, places"), () => { if (MatchChoice.Survival) OpenFriend(); else OpenPlayers(); }, 0, 38, size: 19, icon: "plus");
        _more.Name = "Players";
        _opponent = new OpponentKey { CustomMinimumSize = new Vector2(0, _tight ? 62 : 72), Name = "Opponent" };
        _opponent.Pressed += () => { Main.Click(); if (MatchChoice.Many) OpenPlayers(); else ChooseOpponent(); };
        panel.AddChild(_opponent);
        var levels = new GridContainer { Columns = 2 };
        levels.AddThemeConstantOverride("h_separation", 8);
        levels.AddThemeConstantOverride("v_separation", 8);
        panel.AddChild(levels);
        // Of several computers each may have its own level. Then none of these is down.
        var group = new ButtonGroup { AllowUnpress = true };
        _levels = [.. Enum.GetValues<BotLevel>().Select(level => Menu.Option(levels, MatchChoice.NameOf(level), MatchChoice.Survival ? WavesAt(level) : "", false, group, () => { MatchChoice.SetLevel(level); Refresh(); }, 62))];
    }

    public void ChooseOpponent()
    {
        PickCountry(T("Who plays against you?"), true, MatchChoice.Enemy, id => { MatchChoice.SetEnemy(id); Close(); });
    }

    /// <summary>The window with all ten countries.</summary>
    /// <param name="chance">Whether chance may pick it.</param>
    private void PickCountry(string title, bool chance, string now, Action<string> choose)
    {
        NoteOpener();
        _other.Clear();
        (_window, VBoxContainer body) = Menu.Window(this, title, _tight ? 1120 : 1240, _leave = () => { _window?.QueueFree(); choose(now); });
        AddFlags(body, _other, Take, 104, false);
        if (chance)
        {
            var any = _other[MatchChoice.Any] = new FlagKey(null) { CustomMinimumSize = new Vector2(0, 76) };
            any.Pressed += () => { Main.Click(); Take(MatchChoice.Any); };
            body.AddChild(new Control { CustomMinimumSize = new Vector2(0, 4) });
            body.AddChild(any);
        }
        foreach ((string id, FlagKey key) in _other) key.Mark(id == now);
        Reach(_window);

        void Take(string id) { _window?.QueueFree(); choose(id); }
    }

    private void Close()
    {
        _window?.QueueFree();
        (_window, _leave, _list) = (null, null, null);
        Refresh();
        FocusOn(_opener);
    }

    // ---- The rules of the match ----

    private void AddRules(VBoxContainer into)
    {
        VBoxContainer panel = Menu.Panel(into, 0, 0, false, 24, _tight ? 9 : 13);
        HBoxContainer row = Menu.Row(panel, _tight ? 11 : 20);
        Menu.Heading(row, T("Rules"), 28, Menu.Gold).CustomMinimumSize = new Vector2(84, 0);
        foreach (string icon in (ReadOnlySpan<string>)["base", "wave", "w-rain", "vent", "fog", "nuclear", "moon"])
        {
            row.AddChild(new ColorRect { Color = new Color(0.55f, 0.75f, 0.84f, 0.22f), CustomMinimumSize = new Vector2(1, 0) });
            HBoxContainer rule = Menu.Row(row, _tight ? 7 : 12);
            rule.SizeFlagsHorizontal = SizeFlags.ExpandFill;
            Menu.Sign(rule, icon, _tight ? 22 : 26, Menu.Sea);
            _rules.Add(Menu.Words(rule, "", _tight ? 18 : 20, Menu.Ink, Look.Strong));
            if (icon == "moon") _hour = (row.GetChild<Control>(row.GetChildCount() - 2), rule); // only there when it is not by day
        }
        Menu.Key(row, T("Change rules"), OpenRules, 0, 46, size: 21, icon: "gear").Name = "Rules";
    }

    private static string WordOf(WeatherChoice weather) => weather switch { WeatherChoice.None => T("None", "weather"), WeatherChoice.Sometimes => T("Sometimes", "weather"), _ => T("Often", "weather") };

    public void OpenRules()
    {
        NoteOpener();
        _leave = null;
        (_window, VBoxContainer body) = Menu.Window(this, T("Rules of the match"), _tight ? 1180 : 1280, () => { Close(); Callable.From(Build).CallDeferred(); });
        bool bases = MatchChoice.Bases, survival = MatchChoice.Survival;
        Rule(body, T("Kind of match"), "",
            [(T("With bases"), MatchChoice.Many ? "" : T("20 to 25 minutes"), bases && !MatchChoice.Survival && !MatchChoice.Harbour, () => MatchChoice.SetBases(true)),
             (T("King of the harbour"), T("Hold it for 10 minutes"), MatchChoice.Harbour, MatchChoice.SetHarbour),
             (T("Survival"), T("20 waves, about 1 hour"), MatchChoice.Survival, () => MatchChoice.SetSurvival(true)),
             (T("Vents only"), MatchChoice.Many ? T("1,000 points") : T("1,000 points, 6 to 8 minutes"), !bases, () => MatchChoice.SetBases(false))]);
        Rule(body, T("Speed of the sea"), "",
            [.. MatchChoice.Seas.Select(s => (s.Name, s.About, s.Speed == MatchChoice.Sea, (Action)(() => MatchChoice.SetSea(s.Speed))))]);
        // Only what is fair can be chosen: "no nuclear missiles" makes sense when every country has a weapon of its own.
        bool national = Nation.All.All(n => n.Armed), room = MatchChoice.HasPlaces;
        (string, string, bool, Action) Weapon(string name, string about, MassWeapons which) => (name, about, MatchChoice.Weapons == which, () => MatchChoice.SetWeapons(which));
        (string, string, bool, Action) all = Weapon(national ? T("All", "weapons") : T("Allowed"), "", MassWeapons.All), none = Weapon(T("None", "weapons"), "", MassWeapons.None);
        HBoxContainer means = Menu.Row(body, 28), brief = Menu.Row(body, 28), sky = Menu.Row(body, 28);
        Rule(Half(means), T("Money"), bases ? "" : T("Not in this match"),
            [(T("Earned", "rule"), "", !MatchChoice.UnlimitedMoney, () => MatchChoice.SetUnlimitedMoney(false)),
             (T("Unlimited money"), "", MatchChoice.UnlimitedMoney, () => MatchChoice.SetUnlimitedMoney(true))], bases);
        Rule(Half(means), T("Big weapons"), bases ? "" : T("Not in this match"),
            national ? [all, Weapon(T("No nuclear missiles"), "", MassWeapons.National), none] : [all, none], bases);
        // The four with short answers share a row.
        Rule(Half(brief), T("Powers"), bases ? "" : T("Not in this match"),
            [(T("On", "powers"), "", MatchChoice.Boons, () => MatchChoice.SetBoons(true)),
             (T("Off", "powers"), "", !MatchChoice.Boons, () => MatchChoice.SetBoons(false))], bases);
        Rule(Half(brief), T("Giants"), bases ? "" : T("Not in this match"),
            [(T("On", "powers"), "", MatchChoice.Giants, () => MatchChoice.SetGiants(true)),
             (T("Off", "powers"), "", !MatchChoice.Giants, () => MatchChoice.SetGiants(false))], bases);
        Rule(Half(brief), T("Map"), "",
            [(T("Hidden"), "", !MatchChoice.MapKnown, () => MatchChoice.SetMapKnown(false)),
             (T("Known"), "", MatchChoice.MapKnown, () => MatchChoice.SetMapKnown(true))]);
        Rule(Half(brief), T("Places to capture"), room ? "" : bases ? T("Only on the large maps") : T("Only with bases"),
            [(T("On", "places"), "", MatchChoice.Places, () => MatchChoice.SetPlaces(true)),
             (T("Off", "places"), "", !MatchChoice.Places, () => MatchChoice.SetPlaces(false))], room);
        Rule(Half(sky), T("Weather"), "",
            [.. Enum.GetValues<WeatherChoice>().Select(w => (WordOf(w), "", w == MatchChoice.Weather, (Action)(() => MatchChoice.SetWeather(w))))]);
        Rule(Half(sky), T("Time of day"), "",
            [.. Enum.GetValues<DayChoice>().Select(d => (DaySign.NameOf(d), "", d == MatchChoice.Day, (Action)(() => MatchChoice.SetDay(d))))]);

        Reach(_window);

        static VBoxContainer Half(HBoxContainer row) { VBoxContainer half = Menu.Column(row, 0); (half.SizeFlagsHorizontal, half.SizeFlagsStretchRatio, half.CustomMinimumSize) = (SizeFlags.ExpandFill, 1, new Vector2(100, 0)); return half; }

        void Rule(VBoxContainer into, string name, string about, (string Name, string About, bool Chosen, Action Choose)[] options, bool on = true)
        {
            VBoxContainer part = Menu.Column(into, 6);
            Menu.Named(part, name, about);
            HBoxContainer row = Menu.Row(part, 10);
            var group = new ButtonGroup();
            foreach ((string option, string words, bool chosen, Action choose) in options)
            {
                Button key = Menu.Option(row, option, words, chosen && on, group, () =>
                {
                    choose();
                    // The kind of match decides whether there are weapons to choose from.
                    if (MatchChoice.Bases != bases || MatchChoice.Survival != survival) Callable.From(() => { Close(); OpenRules(); }).CallDeferred();
                }, options.All(o => o.About == "") ? 50 : 68);
                (key.CustomMinimumSize, key.SizeFlagsStretchRatio, key.Disabled) = (new Vector2(options.Length == 2 && into != body ? 105 : options.Length > 3 && into != body ? 90 : options.Length > 2 && into != body ? 130 : 200, key.CustomMinimumSize.Y), 1, !on);
            }
        }
    }

    // ---- The shore ----

    private TextureRect _map = null!;
    private MapMarks _marks = null!;
    private MapMarks? _seats; // in the window of the players
    private readonly ImageTexture _mapPicture = new();
    private readonly List<ShoreKey> _shores = [];
    /// <summary>For the self-test: every map can be read in the row of maps.</summary>
    public bool MapNamesFit => _shores.Count > 0 && _shores.All(k => k.Fits);
    private Label _mapName = null!, _mapAbout = null!, _tide = null!;
    private float _sea = -1;
    private double _tideClock;

    /// <summary>The chosen shore large, with a sea that comes and goes, and all shores small below it.</summary>
    private void AddShore(VBoxContainer into)
    {
        VBoxContainer panel = Menu.Panel(into, _tight ? 8 : 12, 0, true, 24, PanelEdge);
        panel.GetParent<Control>().SizeFlagsVertical = SizeFlags.ExpandFill;
        HBoxContainer row = Menu.Row(panel, 20);
        row.SizeFlagsVertical = SizeFlags.ExpandFill;
        _map = new TextureRect { ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize, StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered, TextureFilter = TextureFilterEnum.Linear, CustomMinimumSize = new Vector2(_tight ? 200 : 290, _tight ? 180 : 261), SizeFlagsVertical = SizeFlags.ShrinkCenter };
        row.AddChild(_map);
        _map.Texture = _mapPicture;
        _map.AddChild(_marks = new MapMarks(_mapPicture, false, start => { MatchChoice.SetStart(0, MatchChoice.Start == start ? null : start); Refresh(); }));
        var edge = new ReferenceRect { EditorOnly = false, BorderColor = new Color("8c7440"), BorderWidth = 2, MouseFilter = MouseFilterEnum.Ignore };
        edge.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        _map.AddChild(_drawing = new CoastSign());
        _map.AddChild(edge);
        _tide = Menu.Words(_map, "", 20, Menu.Ink, Look.Title);
        _tide.AddThemeColorOverride("font_outline_color", new Color(0, 0, 0, 0.85f));
        _tide.AddThemeConstantOverride("outline_size", 8);
        _tide.Position = new Vector2(12, 4);
        if (Language.Rtl)
        {
            _tide.SetAnchorsPreset(LayoutPreset.TopWide);
            (_tide.OffsetLeft, _tide.OffsetRight, _tide.OffsetTop) = (12, -12, 4);
        }
        VBoxContainer words = Menu.Column(row, _tight ? 2 : 8, true);
        Menu.Heading(words, T("Map"), 28, Menu.Gold);
        _mapName = Menu.Heading(words, "", 26);
        _mapAbout = Menu.Words(words, "", _tight ? 18 : 19, new Color("d3e2ea"), wrap: 340);
        _mapAbout.SizeFlagsVertical = SizeFlags.ExpandFill;
        AddCoast(words);
        _duel = [.. Legend("home", Look.TeamColour[0], T("You")), .. Legend("attack", Look.TeamColour[1], T("The computer"))];
        _starts = Legend("home", Open, "");
        Control[] vents = Legend("", Menu.Gold, "");
        (_ventMark, _vents) = (vents[0], (Label)vents[1]);
        HBoxContainer shores = Menu.Row(panel, _tight ? 5 : 8);
        foreach (MapPlan plan in MatchChoice.Open)
        {
            var key = new ShoreKey(plan) { CustomMinimumSize = new Vector2(0, _tight ? 84 : 106), SizeFlagsHorizontal = SizeFlags.ExpandFill };
            key.Pressed += () => { Main.Click(); MatchChoice.SetMap(plan.Title); _sea = -1; Refresh(); };
            shores.AddChild(key);
            _shores.Add(key);
        }
        var coast = new ShoreKey(null) { Name = "NewCoast", CustomMinimumSize = new Vector2(0, _tight ? 84 : 106), SizeFlagsHorizontal = SizeFlags.ExpandFill }; // no text
        coast.Pressed += () => { Main.Click(); if (!MatchChoice.OnCoast) MatchChoice.ChooseCoast(); _sea = -1; Refresh(); };
        shores.AddChild(coast);
        shores.MoveChild(coast, 0);
        _shores.Insert(0, coast);

        Control[] Legend(string icon, Color colour, string name)
        {
            if (words.GetNodeOrNull<HBoxContainer>("Legend") is not { } line) { line = Menu.Row(words, 8); line.Name = "Legend"; }
            var mark = new Mark(icon, colour) { CustomMinimumSize = new Vector2(22, 24), SizeFlagsVertical = SizeFlags.ShrinkCenter };
            var after = new Control { CustomMinimumSize = new Vector2(4, 0), Visible = icon != "" };
            line.AddChild(mark);
            Label label = Menu.Words(line, name, 18, new Color("d3e2ea"));
            line.AddChild(after);
            return [mark, label, after];
        }
    }

    private Label _vents = null!;
    private Control _ventMark = null!;
    private Control[] _duel = [], _starts = [];

    /// <summary>A mark of the map, beside what it means.</summary>
    private sealed partial class Mark(string icon, Color colour) : Control
    {
        public override void _Ready() => MouseFilter = MouseFilterEnum.Ignore;
        public override void _Draw() => Dot(this, Size / 2, icon, colour, 0.85f);
    }

    public override void _Process(double delta)
    {
        ReadNumber(delta);
        // A coast that is not drawn yet: its sign moves until the picture is there.
        if (!ReadyToShow()) return;
        // One tide takes 12 seconds here. When the sea stands still in the match it does so here too.
        _tideClock = (_tideClock + delta / 12 * Tide.Cycle) % Tide.Cycle;
        int moment = MatchChoice.Sea switch { SeaSpeed.LowWater => 0, SeaSpeed.HighWater => Tide.FloodAt, _ => (int)_tideClock };
        float sea = Mathf.Snapped(Tide.Level(moment) / 1000f, 0.1f);
        if (Mathf.IsEqualApprox(sea, _sea)) return;
        _sea = sea;
        _tide.Text = (MatchChoice.Sea switch { SeaSpeed.LowWater => T("Low water"), SeaSpeed.HighWater => T("High water"), _ => TideClock.NameOf(Tide.Phase(moment)) }).Caps();
        MapPlan plan = MatchChoice.Plan;
        Vector2 before = _mapPicture.GetSize();
        _mapPicture.SetImage(MapCard.Paint(plan.Id, sea));
        if (_mapPicture.GetSize() == before) return;
        ArrangeMarks();
    }

    // ---- What changes ----

    private void Refresh()
    {
        foreach ((string id, FlagKey key) in _own) key.Mark(id == MatchChoice.Country);
        foreach (ShoreKey key in _shores) key.Mark();
        if (MatchChoice.Survival) MarkBestWaves();
        Nation own = Nation.Find(MatchChoice.Country)!;
        Nation? enemy = Nation.Find(MatchChoice.Enemy);
        _card.Show(own, MatchChoice.Bases, MatchChoice.Weapons);
        bool many = MatchChoice.Many;
        int computers = many ? MatchChoice.Seats.Count(s => s.Level != null) : 1;
        BotLevel?[] plays = many ? [.. MatchChoice.Seats.Select(s => s.Level).Where(l => l != null).Distinct()] : [MatchChoice.Level];
        for (int n = 0; n < _levels.Length; n++) _levels[n].SetPressedNoSignal(plays.Length == 1 && (int)plays[0]! == n);
        _computers.Text = many && computers > 1 ? T("THE COMPUTERS") : T("THE COMPUTER");
        _more.Text = T("PLAYERS, PLACES");
        // Each heading has the colour of the match. With several computers, or one whose colour is left to chance, it is white.
        int lone = many || MatchChoice.Survival ? -1 : Array.FindIndex(MatchChoice.Seats, s => s.Level != null) + 1;
        _country.AddThemeColorOverride("font_color", Sides.Ink(ShadeOf(0)));
        _computers.AddThemeColorOverride("font_color", lone < 0 ? Menu.Ink : Sides.Ink(ShadeOf(lone)));
        _survival.SetPressedNoSignal(MatchChoice.Survival);
        if (many) _opponent.Show(P(computers + 1, $"{computers + 1} players", $"{computers + 1} players"), MatchChoice.Line, [.. MatchChoice.Seats.Where(s => s.Level != null).Select(s => Nation.Find(s.Country))]);
        else _opponent.Show(enemy?.Name ?? T("Surprise"), enemy?.Specialty ?? "", [enemy]);
        if (MatchChoice.Survival) RefreshSurvival();
        _mapName.Text = Shown(MatchChoice.Map).Caps();
        Ahead.Want(MatchChoice.Map, MatchChoice.Sea, race: !MatchChoice.Bases);
        _mapAbout.Text = Shown(MatchChoice.Plan.About);
        ShowCoast();
        _vents.Text = MatchChoice.Bases && MatchChoice.Plan is var plan && plan.Vents.Sum(v => v.Places.Max(p => p.Length)) is var real && real < plan.Vents.Sum(v => v.Places.Sum(p => p.Length)) ? P(real, $"Vents, {real} in each match", $"Vents, {real} in each match") : T("Vents");
        _vents.Visible = _ventMark.Visible = CoastWork.IsReady(MatchChoice.Map);
        int places = MatchChoice.Teams;
        foreach (Control part in _duel) part.Visible = places == 2;
        (((Label)_duel[1]).Text, ((Label)_duel[4]).Text) = many ? (T("Your side"), T("The enemy")) : (T("You"), T("The computer"));
        foreach (Control part in _starts) part.Visible = places > 2 && MatchChoice.Start != null;
        if (MatchChoice.Start is { } start) ((Label)_starts[1]).Text = T($"You start at {start + 1}");
        _marks.Show();
        foreach (ColourKey key in _colours) key.Mark();
        _colour.Text = T($"Your colour: {Sides.ColourNames[MatchChoice.Colour]}");
        _rules[0].Text = _tight || many || MatchChoice.Day != DayChoice.Day ? MatchChoice.Bases ? T("With bases") : T("Vents only") : MatchChoice.Bases ? T("With bases, 20 to 25 minutes") : T("Vents only, 6 to 8 minutes");
        if (MatchChoice.Harbour) _rules[0].Text = T("King of the harbour");
        if (MatchChoice.Survival) _rules[0].Text = _tight ? T("Survival") : T("Survival, 20 waves");
        _rules[1].Text = MatchChoice.Sea switch { SeaSpeed.LowWater => T("Low water, no tide"), SeaSpeed.HighWater => T("High water, no tide"), SeaSpeed.Normal => T("Normal sea"), SeaSpeed.Slow => T("Slow sea"), _ => T("Very slow sea") };
        _rules[2].Text = MatchChoice.Weather switch { WeatherChoice.None => T("No weather"), WeatherChoice.Sometimes => T("Weather sometimes"), _ => T("Weather often") };
        _rules[3].Text = !MatchChoice.Bases ? T("No money needed") : MatchChoice.UnlimitedMoney ? T("Unlimited money") : MatchChoice.HasGold ? T("Vents, gold and oil") : T("Money from vents");
        _rules[4].Text = MatchChoice.MapKnown ? T("Map open") : T("Map hidden");
        _rules[5].Text = !MatchChoice.Bases || MatchChoice.Weapons == MassWeapons.None ? T("No big weapons") : MatchChoice.Weapons == MassWeapons.All ? T("All weapons") : T("No nuclear missiles");
        _rules[6].Text = _tight ? "" : DaySign.NameOf(MatchChoice.Day); // with the largest letters there is only room for the sign
        _hour.Line.Visible = _hour.Rule.Visible = MatchChoice.Day != DayChoice.Day;
        if (_window == null) Reach(this); // a larger map has new buttons, and a colour can be free again
    }

    // ---- Building blocks ----

    /// <summary>A tile of which one is chosen: the same frame, light and tick for flags, for chance and for shores.</summary>
    private abstract partial class Tile : Button
    {
        protected bool Chosen { get; set; }
        protected Tile() => (FocusMode, MouseDefaultCursorShape, TextureFilter) = (FocusModeEnum.None, CursorShape.PointingHand, TextureFilterEnum.LinearWithMipmaps);

        public override void _Ready()
        {
            foreach (string state in (ReadOnlySpan<string>)["normal", "hover", "pressed"]) AddThemeStyleboxOverride(state, new StyleBoxEmpty());
        }

        public override void _Draw()
        {
            Look.Turn(this);
            bool hot = IsHovered();
            var box = new Rect2(Vector2.Zero, Size);
            Look.Part(this, box, Chosen ? new Color("1f5f86") : new Color(0.55f, 0.78f, 0.90f, hot ? 0.20f : 0.08f), Chosen ? Menu.Sea : new Color(0.55f, 0.75f, 0.84f, hot ? 0.8f : 0.24f), Chosen ? 3 : 1);
            Paint();
            if (!Chosen) return;
            var corner = new Vector2(Size.X - 14, 14);
            DrawCircle(corner, 11, Menu.Dark, true, -1, true);
            DrawCircle(corner, 9.5f, Menu.Sea, true, -1, true);
            Look.Icon(this, "check", corner, 14, Menu.Dark);
        }

        protected abstract void Paint();

        protected void Title(string name)
        {
            int size = 18;
            while (size > 13 && Look.Wide(name, size, Look.Strong) > Size.X - 14) size--;
            Look.Plain(this, new Vector2(Size.X / 2, Size.Y - 9), name, size, Chosen ? Colors.White : new Color("e2edf3"), HorizontalAlignment.Center, Look.Strong);
        }
    }

    /// <summary>A flag and the name of the country, or a die for "anybody" with a line about it.</summary>
    private sealed partial class FlagKey(Nation? nation) : Tile
    {
        public void Mark(bool chosen) { Chosen = chosen; QueueRedraw(); }

        protected override void Paint()
        {
            if (nation != null)
            {
                float high = Size.Y - 38;
                DrawFlag(this, nation.Flag, new Rect2(Size.X / 2 - high * 0.8f, 8, high * 1.6f, high));
                Title(nation.Name);
                return;
            }
            Look.Icon(this, "chance", new Vector2(48, Size.Y / 2), 52, Chosen ? Colors.White : new Color("c3d5de"));
            Look.Plain(this, new Vector2(92, Size.Y / 2 + 9), T("SURPRISE ME"), 26, Menu.Ink, font: Look.Title);
        }
    }

    /// <summary>Who the computer plays for, or how many there are. A click opens the choice.</summary>
    private sealed partial class OpponentKey : Tile
    {
        private Nation?[] _nations = [null];
        private string _name = "", _about = "";
        public string About => _about;
        /// <param name="nations">Nothing stands for chance.</param>
        public void Show(string name, string about, Nation?[] nations) { (_name, _about, _nations) = (name, about, nations); QueueRedraw(); }

        protected override void Paint()
        {
            // One flag is large. Several stand in two rows, small.
            bool one = _nations.Length == 1;
            float middle = Size.Y / 2, high = one ? Size.Y - 16 : (Size.Y - 20) / 2, x = 10;
            for (int n = 0; n < _nations.Length; n++)
            {
                int across = _nations.Length > 3 ? (_nations.Length + 1) / 2 : _nations.Length;
                var frame = new Rect2(10 + n % across * (high * 1.6f + 4), _nations.Length > 3 ? 8 + n / across * (high + 4) : middle - high / 2, high * 1.6f, high);
                if (_nations[n] is { } nation) DrawFlag(this, nation.Flag, frame);
                else Look.Icon(this, "chance", frame.GetCenter(), high * 0.95f, new Color("e2edf3"));
                x = Math.Max(x, frame.End.X);
            }
            x += 18;
            string name = Shown(_name).Caps();
            float room = Size.X - 54 - Look.Wide(T("CHANGE"), 21, Look.Title) - x;
            Look.Plain(this, new Vector2(x, _about == "" ? middle + 9 : middle - 3), name, Menu.Letters(name, 26, room, Look.Title), Menu.Ink, font: Look.Title);
            Look.Plain(this, new Vector2(x, middle + 21), _about, Menu.Letters(_about, 18, room, Look.Letters), new Color("d3e2ea"));
            Look.Plain(this, new Vector2(Size.X - 44, middle + 7), T("CHANGE"), 21, IsHovered() ? Colors.White : Menu.Sea, HorizontalAlignment.Right, Look.Title);
            Look.Icon(this, "right", new Vector2(Size.X - 24, middle), 24, IsHovered() ? Colors.White : Menu.Sea);
        }
    }

    /// <summary>A shore, small and at half tide, with its name.</summary>
    /// <param name="plan">Nothing for the coast that the game draws.</param>
    private sealed partial class ShoreKey(MapPlan? plan) : Tile
    {
        private Texture2D? _picture = plan == null ? null : ImageTexture.CreateFromImage(MapCard.Paint(plan.Id, 1.2f));
        private string _of = "";
        /// <summary>With the largest letters everything is larger, so these are still as large as the smallest elsewhere.</summary>
        private static int Smallest => Menu.Tight ? Look.Least - 2 : Look.Least;

        public void Mark()
        {
            Chosen = plan == null ? MatchChoice.OnCoast : plan.Title == MatchChoice.Map;
            string coast = NewCoast.Coast.TitleOf(MatchChoice.CoastNumber);
            if (plan == null && _of != coast) (_of, _picture) = CoastWork.IsReady(coast) ? (coast, ImageTexture.CreateFromImage(MapCard.Paint(coast, 1.2f))) : ("", null);
            QueueRedraw();
        }

        private string Called => plan == null ? T("New coast") : plan.Practice ? T("Plain") : Game.Language.IsEnglish ? plan.Title.Replace("Strait of ", "").Replace("Bay of the ", "The ") : Shown(plan.Title); // no text
        /// <summary>With many maps the keys are narrow, and a name of two words stands in two lines.</summary>
        private bool Narrow => Size.X < 100 || Look.Wide(Called, Smallest, Look.Strong) > Size.X - 6;
        private string[] Lines => Narrow ? InTwo(Called) : [Called];
        /// <summary>Two lines as equally long as the words allow. Japanese and Chinese have no spaces: there the line ends after "of", or in the middle.</summary>
        private string[] InTwo(string name)
        {
            float Wide(string line) => Look.Wide(line, Smallest, Look.Strong);
            int[] gaps = [.. Enumerable.Range(1, Math.Max(0, name.Length - 2)).Where(n => name[n] == ' ')];
            if (gaps.Length > 0) return gaps.Select(n => new[] { name[..n], name[(n + 1)..] }).MinBy(l => l.Max(Wide))!;
            if (name.Length < 4 || name[0] < 0x2E80 || Wide(name) <= Size.X - 6) return [name];
            int cut = name.IndexOf('の') is > 0 and var of && of < name.Length - 1 ? of + 1 : name.Length / 2; // no text
            return [name[..cut], name[cut..]];
        }
        /// <summary>For the self-test: the name stays inside the key.</summary>
        public bool Fits => Lines.All(l => Look.Wide(l, Smallest, Look.Strong) <= Size.X - 4);

        protected override void Paint()
        {
            var room = new Rect2(6, 6, Size.X - 12, Size.Y - (Narrow ? 42 : 37));
            if (_picture != null)
            {
                Vector2 size = _picture.GetSize();
                Vector2 part = room.Size / Math.Max(room.Size.X / size.X, room.Size.Y / size.Y);
                Look.Unmirrored(this, _picture, room, Colors.White, new Rect2((size - part) / 2, part));
            }
            else
            {
                CoastSign.Chart(this, room, null);
                Look.Icon(this, "chance", room.GetCenter(), Math.Min(room.Size.Y * 0.5f, 34), Colors.White);
            }
            if (!Narrow) Title(Called);
            else
            {
                string[] lines = Lines;
                int letters = 15;
                while (letters > Smallest && lines.Any(l => Look.Wide(l, letters, Look.Strong) > Size.X - 6)) letters--;
                for (int n = 0; n < lines.Length; n++) Look.Plain(this, new Vector2(Size.X / 2, Size.Y - (lines.Length == 1 ? 14 : 22 - n * 15)), lines[n], letters, Chosen ? Colors.White : new Color("e2edf3"), HorizontalAlignment.Center, Look.Strong);
            }
            // How many teams there are changes from coast to coast.
            if (plan == null || plan.Starts.Length == 2) return;
            // The others are for more than two teams.
            string teams = P(plan.Starts.Length, $"{plan.Starts.Length} teams", $"{plan.Starts.Length} teams");
            int high = 16;
            while (high > Smallest && Look.Wide(teams, high, Look.Strong) > room.Size.X - 8) high--;
            DrawRect(new Rect2(room.Position, new Vector2(Look.Wide(teams, high, Look.Strong) + 8, 22)), new Color(Menu.Dark, 0.82f));
            Look.Plain(this, room.Position + new Vector2(4, 17), teams, high, Menu.Gold, font: Look.Strong);
        }
    }

    /// <summary>Draws a flag as large as fits, in its own proportions, on a dark ground of one size: flags have many shapes, their frames have one.</summary>
    public static void DrawFlag(CanvasItem on, Texture2D flag, Rect2 frame)
    {
        on.DrawRect(frame, new Color(0.006f, 0.022f, 0.034f));
        on.DrawRect(frame, new Color(0.55f, 0.75f, 0.84f, 0.35f), false, 1);
        Rect2 room = frame.Grow(-3);
        Vector2 size = flag.GetSize();
        size *= Math.Min(room.Size.X / size.X, room.Size.Y / size.Y);
        Look.Unmirrored(on, flag, new Rect2(room.GetCenter() - size / 2, size), Colors.White);
    }

    /// <summary>The chosen country: its own unit as a picture, its flag, and what makes it special, each line with a name.</summary>
    private sealed partial class CountryCard : HBoxContainer
    {
        private Nation? _nation;
        private bool _gifts;

        public override void _Ready()
        {
            TextureFilter = TextureFilterEnum.LinearWithMipmaps;
            AddThemeConstantOverride("separation", 24);
        }

        public void Show(Nation nation, bool gifts, MassWeapons weapons)
        {
            foreach (Node old in GetChildren()) { RemoveChild(old); old.QueueFree(); }
            (_nation, _gifts) = (nation, gifts);
            Control picture;
            if (gifts && nation.Own != null)
            {
                TextureRect unit = Menu.Unit(this, GD.Load<Texture2D>($"res://assets/menu/own-{nation.Id}.webp"));
                picture = unit;
            }
            else AddChild(picture = new Banner(nation));
            // Without words of its own the picture takes what the words leave.
            picture.CustomMinimumSize = new Vector2(Menu.Tight ? 350 : 450, 0);
            picture.SizeFlagsVertical = SizeFlags.ExpandFill;
            picture.AddChild(new Caption(gifts && nation.OwnUnit != "" ? nation.OwnUnit : ""));

            VBoxContainer words = Menu.Column(this, Menu.Tight ? 7 : 12, true);
            words.SizeFlagsVertical = SizeFlags.ShrinkCenter;
            VBoxContainer name = Menu.Column(words, 0);
            Menu.Heading(name, nation.Name, 40);
            Menu.Words(name, nation.Specialty, 22, Menu.Gold, Look.Strong);
            if (gifts) Line("shield", T("Strength"), nation.Gift);
            if (gifts && weapons != MassWeapons.None && nation.Armed) Line("nuclear", T("Weapon"), nation.Weapon);
            Line("wave", T("Strong at"), nation.Strong);
            Line("warning", T("Weak at"), nation.Weak);

            void Line(string icon, string name, string text)
            {
                HBoxContainer line = Menu.Row(words, 10);
                Menu.Sign(line, icon, 22, Menu.Sea).SizeFlagsVertical = SizeFlags.ShrinkBegin;
                Label tag = Menu.Tag(line, name, size: 19);
                (tag.CustomMinimumSize, tag.SizeFlagsVertical) = (new Vector2(88, 0), SizeFlags.ShrinkBegin);
                text = Shown(text);
                Label label = Menu.Words(line, text[..1].Caps() + text[1..], 19, wrap: 200);
                label.SizeFlagsHorizontal = SizeFlags.ExpandFill;
            }
        }

        /// <summary>A frame around the picture, and in it the name of the unit that only this country has.</summary>
        private sealed partial class Caption(string name) : Control
        {
            public override void _Ready() { MouseFilter = MouseFilterEnum.Ignore; SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect); }

            public override void _Draw()
            {
                Look.Turn(this);
                if (name != "")
                {
                    DrawRect(new Rect2(0, Size.Y - 42, Size.X, 42), new Color(Menu.Dark, 0.82f));
                    Look.Plain(this, new Vector2(16, Size.Y - 14), T("OWN UNIT"), 19, Menu.Gold, font: Look.Title);
                    float after = 34 + Look.Wide(T("OWN UNIT"), 19, Look.Title);
                    Look.Plain(this, new Vector2(after, Size.Y - 14), name, Menu.Letters(name, 20, Size.X - after - 10, Look.Strong), Menu.Ink, font: Look.Strong);
                }
                DrawRect(new Rect2(Vector2.Zero, Size), new Color(Look.Brass, 0.8f), false, 2);
            }
        }

        private sealed partial class Banner(Nation nation) : Control
        {
            public override void _Ready() => (MouseFilter, TextureFilter) = (MouseFilterEnum.Ignore, TextureFilterEnum.LinearWithMipmaps);
            public override void _Draw() => DrawFlag(this, nation.Flag, new Rect2(Vector2.Zero, Size));
        }
    }
}
