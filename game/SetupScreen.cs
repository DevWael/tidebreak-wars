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
    private Label _against = null!;
    private readonly List<Label> _rules = [];
    private Control? _window;
    private Action? _leave; // what Esc does in the window, when it is not just to close it

    // What the computer does better at each level. In a match with bases it has the money and prices of the player.
    private static readonly string[] WithBases =
    [
        "Small attacks, long rests",
        "Earns more, builds faster",
        "Takes a third less, hits harder",
        "Half the damage, builds faster",
    ];
    private static readonly string[] ForVents =
    [
        "Slow, and forgets the tide",
        "Knows the tide",
        "Learns, takes a third less",
        "Takes only half the damage",
    ];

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
        (Control root, VBoxContainer body) = Menu.Screen("ebb", "Match set-up", "2035. The Soviet Union never fell, and both unions want the same shore", dark: 0.52f);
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
        Menu.Key(foot, "Back", () => Back?.Invoke(), 170, 56, size: 22, icon: "back");
        Menu.Gap(foot);
        _against = Menu.Words(foot, "", 20, Menu.Ink, Look.Strong);
        foot.AddChild(new Control { CustomMinimumSize = new Vector2(12, 0) });
        Menu.Key(foot, "START", () => Start?.Invoke(), 330, 64, Menu.Kind.Main, 36).Name = "Go";
        Refresh();
        Reach(this);
        FocusOn(focused);
    }

    // ---- The own country ----

    private void AddCountry(HBoxContainer into)
    {
        VBoxContainer panel = Menu.Panel(into, _tight ? 8 : 12, 0, true, 24, PanelEdge);
        HBoxContainer head = Menu.Row(panel, 14);
        _country = Menu.Heading(head, "Your country", 28);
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
            Menu.Named(part, Nation.NameOf(union), !about ? "" : union == Union.Nato ? "Fewer and better: aircraft, sensors, shields" : "More and tougher: armour, rockets, fortresses");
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

    // ---- The opponent ----

    private void AddOpponent(VBoxContainer into)
    {
        VBoxContainer panel = Menu.Panel(into, _tight ? 7 : 10, 0, true, 24, PanelEdge);
        HBoxContainer head = Menu.Row(panel, 12);
        _computers = Menu.Heading(head, "", 28);
        Menu.Gap(head);
        _survival = Menu.Key(head, "Survival", () => { MatchChoice.SetSurvival(!MatchChoice.Survival); Callable.From(Build).CallDeferred(); }, 0, 38, size: 19, icon: "shield", option: true);
        _survival.Name = "Survival";
        _more = Menu.Key(head, "Players, places", () => { if (MatchChoice.Survival) OpenFriend(); else OpenPlayers(); }, 0, 38, size: 19, icon: "plus");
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
        _levels = [.. Enum.GetValues<BotLevel>().Select(level => Menu.Option(levels, level.ToString(), MatchChoice.Survival ? WavesAt(level) : (MatchChoice.Bases ? WithBases : ForVents)[(int)level], false, group, () => { MatchChoice.SetLevel(level); Refresh(); }, 62))];
    }

    public void ChooseOpponent()
    {
        string union = Nation.NameOf(Nation.Find(MatchChoice.Country)!.Union == Union.Nato ? Union.Soviet : Union.Nato);
        PickCountry("Who plays against you?", "One of these ten, also a friend of your own union. Or let chance decide.", $"A random country of {union}", MatchChoice.Enemy, id => { MatchChoice.SetEnemy(id); Close(); });
    }

    /// <summary>The window with all ten countries.</summary>
    /// <param name="chance">What chance would pick, or nothing when that is no choice.</param>
    private void PickCountry(string title, string line, string chance, string now, Action<string> choose)
    {
        NoteOpener();
        _other.Clear();
        (_window, VBoxContainer body) = Menu.Window(this, title, line, _tight ? 1120 : 1240, _leave = () => { _window?.QueueFree(); choose(now); });
        AddFlags(body, _other, Take, 104, false);
        if (chance != "")
        {
            var any = _other[MatchChoice.Any] = new FlagKey(null, chance) { CustomMinimumSize = new Vector2(0, 76) };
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
        Menu.Heading(row, "Rules", 28, Menu.Gold).CustomMinimumSize = new Vector2(84, 0);
        foreach (string icon in (ReadOnlySpan<string>)["base", "wave", "vent", "fog", "nuclear"])
        {
            row.AddChild(new ColorRect { Color = new Color(0.55f, 0.75f, 0.84f, 0.22f), CustomMinimumSize = new Vector2(1, 0) });
            HBoxContainer rule = Menu.Row(row, _tight ? 7 : 12);
            rule.SizeFlagsHorizontal = SizeFlags.ExpandFill;
            Menu.Sign(rule, icon, _tight ? 22 : 26, Menu.Sea);
            _rules.Add(Menu.Words(rule, "", _tight ? 18 : 20, Menu.Ink, Look.Strong));
        }
        Menu.Key(row, "Change rules", OpenRules, 0, 46, size: 21, icon: "gear").Name = "Rules";
    }

    public void OpenRules()
    {
        NoteOpener();
        _leave = null;
        (_window, VBoxContainer body) = Menu.Window(this, "Rules of the match", MatchChoice.Many || MatchChoice.Survival ? "They are the same for everybody" : "They are the same for both sides", _tight ? 1180 : 1280, () => { Close(); Callable.From(Build).CallDeferred(); });
        bool bases = MatchChoice.Bases, survival = MatchChoice.Survival;
        Rule(body, "Kind of match", "",
            [("With bases", $"Build a base and destroy the enemy's.{(MatchChoice.Many ? "" : " 20 to 25 minutes")}", bases && !MatchChoice.Survival, () => MatchChoice.SetBases(true)),
             ("Survival", "Build a base and hold it against 20 waves, and then as many as you can. About an hour", MatchChoice.Survival, () => MatchChoice.SetSurvival(true)),
             ("Vents only", $"You get free units. Hold vents: 1,000 points win.{(MatchChoice.Many ? "" : " 6 to 8 minutes")}", !bases, () => MatchChoice.SetBases(false))]);
        Rule(body, "Speed of the sea", "Also in Settings, page Gameplay",
            [.. MatchChoice.Seas.Select(s => (s.Name, s.About, s.Speed == MatchChoice.Sea, (Action)(() => MatchChoice.SetSea(s.Speed))))]);
        Rule(body, "Brine-fire, the money of the match", bases ? "" : "You need none for the vents: all units are free",
            [("Earned", "Extractors on vents and salvage bring it in", !MatchChoice.UnlimitedMoney, () => MatchChoice.SetUnlimitedMoney(false)),
             ("Unlimited money", "Nobody runs out, the computer included. Building still takes its time", MatchChoice.UnlimitedMoney, () => MatchChoice.SetUnlimitedMoney(true))], bases);
        HBoxContainer both = Menu.Row(body, 28);
        Rule(Half(both), "The land", "",
            [("Hidden", "Clouds cover what your units have not seen yet", !MatchChoice.MapKnown, () => MatchChoice.SetMapKnown(false)),
             ("Known", "You see the whole shore from the start, but not the enemy", MatchChoice.MapKnown, () => MatchChoice.SetMapKnown(true))]);
        bool room = MatchChoice.HasPlaces;
        Rule(Half(both), "Places to capture", room ? "" : bases ? "Only on the large maps" : "Only with bases",
            [("On", "Forts, oil rigs, a hospital and more. Soldiers take them", MatchChoice.Places, () => MatchChoice.SetPlaces(true)),
             ("Off", "Only vents and salvage lie between the bases", !MatchChoice.Places, () => MatchChoice.SetPlaces(false))], room);
        // Only what is fair can be chosen: "no nuclear missiles" makes sense when every country has a weapon of its own.
        bool national = Nation.All.All(n => n.Armed);
        (string, string, bool, Action) Weapon(string name, string about, MassWeapons which) => (name, about, MatchChoice.Weapons == which, () => MatchChoice.SetWeapons(which));
        (string, string, bool, Action) all = Weapon(national ? "All" : "Allowed", "Nuclear missiles too. Everyone can see the silo", MassWeapons.All), none = Weapon("None", "Nobody can build any", MassWeapons.None);
        Rule(body, "Weapons of mass destruction", bases ? "Late in the match. They need a base and much money" : "They need a base, so a match for the vents has none",
            national ? [all, Weapon("No nuclear missiles", "Only the weapon that each country has for itself", MassWeapons.National), none] : [all, none], bases);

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
                }, options.Length > 3 ? 106 : options.Length > 2 || into != body ? 88 : 68);
                (key.CustomMinimumSize, key.SizeFlagsStretchRatio, key.Disabled) = (new Vector2(200, key.CustomMinimumSize.Y), 1, !on);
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
        _map.AddChild(edge);
        _tide = Menu.Words(_map, "", 20, Menu.Ink, Look.Title);
        _tide.AddThemeColorOverride("font_outline_color", new Color(0, 0, 0, 0.85f));
        _tide.AddThemeConstantOverride("outline_size", 8);
        _tide.Position = new Vector2(12, 4);
        VBoxContainer words = Menu.Column(row, _tight ? 2 : 8, true);
        Menu.Heading(words, "The shore", 28, Menu.Gold);
        _mapName = Menu.Heading(words, "", 26);
        _mapAbout = Menu.Words(words, "", _tight ? 18 : 19, new Color("d3e2ea"), wrap: 340);
        _mapAbout.SizeFlagsVertical = SizeFlags.ExpandFill;
        _duel = [.. Legend("home", Look.TeamColour[0], "You"), .. Legend("attack", Look.TeamColour[1], "The computer")];
        _starts = Legend("home", Open, "");
        _vents = (Label)Legend("", Menu.Gold, "")[1];
        HBoxContainer shores = Menu.Row(panel, 8);
        foreach (MapPlan plan in MatchChoice.Open)
        {
            var key = new ShoreKey(plan) { CustomMinimumSize = new Vector2(0, _tight ? 84 : 106), SizeFlagsHorizontal = SizeFlags.ExpandFill };
            key.Pressed += () => { Main.Click(); MatchChoice.SetMap(plan.Title); _sea = -1; Refresh(); };
            shores.AddChild(key);
            _shores.Add(key);
        }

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
    private Control[] _duel = [], _starts = [];

    /// <summary>A mark of the map, beside what it means.</summary>
    private sealed partial class Mark(string icon, Color colour) : Control
    {
        public override void _Ready() => MouseFilter = MouseFilterEnum.Ignore;
        public override void _Draw() => Dot(this, Size / 2, icon, colour, 0.85f);
    }

    public override void _Process(double delta)
    {
        // One tide takes 12 seconds here. When the sea stands still in the match it does so here too.
        _tideClock = (_tideClock + delta / 12 * Tide.Cycle) % Tide.Cycle;
        int moment = MatchChoice.Sea switch { SeaSpeed.LowWater => 0, SeaSpeed.HighWater => Tide.FloodAt, _ => (int)_tideClock };
        float sea = Mathf.Snapped(Tide.Level(moment) / 1000f, 0.1f);
        if (Mathf.IsEqualApprox(sea, _sea)) return;
        _sea = sea;
        _tide.Text = (MatchChoice.Sea switch { SeaSpeed.LowWater => "Low water", SeaSpeed.HighWater => "High water", _ => $"{Tide.Phase(moment)}" }).ToUpper();
        MapPlan plan = MatchChoice.Plan;
        Vector2 before = _mapPicture.GetSize();
        _mapPicture.SetImage(MapCard.Paint(plan.Id, sea));
        if (_mapPicture.GetSize() == before) return;
        _marks.Arrange();
        if (IsInstanceValid(_seats)) _seats!.Arrange();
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
        string union = own.Union == Union.Nato ? "the Soviet Union" : "NATO";
        bool many = MatchChoice.Many;
        int computers = many ? MatchChoice.Seats.Count(s => s.Level != null) : 1;
        BotLevel?[] plays = many ? [.. MatchChoice.Seats.Select(s => s.Level).Where(l => l != null).Distinct()] : [MatchChoice.Level];
        for (int n = 0; n < _levels.Length; n++) _levels[n].SetPressedNoSignal(plays.Length == 1 && (int)plays[0]! == n);
        _computers.Text = many && computers > 1 ? "THE COMPUTERS" : "THE COMPUTER";
        _more.Text = "PLAYERS, PLACES";
        // Each heading has the colour of the match. With several computers, or one whose colour is left to chance, it is white.
        int lone = many || MatchChoice.Survival ? -1 : Array.FindIndex(MatchChoice.Seats, s => s.Level != null) + 1;
        _country.AddThemeColorOverride("font_color", Sides.Ink(ShadeOf(0)));
        _computers.AddThemeColorOverride("font_color", lone < 0 ? Menu.Ink : Sides.Ink(ShadeOf(lone)));
        _survival.SetPressedNoSignal(MatchChoice.Survival);
        if (many) _opponent.Show($"{computers + 1} players", MatchChoice.Line, [.. MatchChoice.Seats.Where(s => s.Level != null).Select(s => Nation.Find(s.Country))]);
        else _opponent.Show(enemy?.Name ?? "Surprise", enemy?.Specialty ?? $"A random country of {union}", [enemy]);
        _against.Text = many ? $"{own.Name}. {MatchChoice.Line}" : $"{own.Name} against {(enemy == null ? $"a country of {union}" : enemy == own ? "itself: an exercise at home" : enemy.Union == own.Union ? $"{enemy.Name}: an exercise between friends" : enemy.Name)}";
        if (MatchChoice.Survival) RefreshSurvival(own);
        _mapName.Text = MatchChoice.Map.ToUpper();
        _mapAbout.Text = MatchChoice.Plan.About;
        _vents.Text = !MatchChoice.Bases ? "New vents each time" : MatchChoice.Plan is var plan && plan.Vents.Sum(v => v.Places.Max(p => p.Length)) is var real && real < plan.Vents.Sum(v => v.Places.Sum(p => p.Length)) ? $"Vents, {real} in each match" : "Vents";
        int places = MatchChoice.Teams;
        foreach (Control part in _duel) part.Visible = places == 2;
        (((Label)_duel[1]).Text, ((Label)_duel[4]).Text) = many ? ("Your side", "The enemy") : ("You", "The computer");
        foreach (Control part in _starts) part.Visible = places > 2;
        ((Label)_starts[1]).Text = MatchChoice.Start is { } start ? $"You start at {start + 1}" : "Click a start place";
        _marks.Show();
        foreach (ColourKey key in _colours) key.Mark();
        _colour.Text = $"Your colour: {Sides.ColourNames[MatchChoice.Colour]}";
        _rules[0].Text = (MatchChoice.Bases ? "With bases" : "Vents only") + (_tight || many ? "" : MatchChoice.Bases ? ", 20 to 25 minutes" : ", 6 to 8 minutes");
        if (MatchChoice.Survival) _rules[0].Text = _tight ? "Survival" : "Survival, 20 waves";
        _rules[1].Text = MatchChoice.Sea switch { SeaSpeed.LowWater => "Low water, no tide", SeaSpeed.HighWater => "High water, no tide", _ => $"{MatchChoice.NameOf(MatchChoice.Sea)} sea" };
        _rules[2].Text = !MatchChoice.Bases ? "No money needed" : MatchChoice.UnlimitedMoney ? "Unlimited money" : MatchChoice.HasGold ? "Vents, gold and oil" : "Income from vents";
        _rules[3].Text = MatchChoice.MapKnown ? "The land is known" : "Clouds hide the land";
        _rules[4].Text = !MatchChoice.Bases || MatchChoice.Weapons == MassWeapons.None ? "No mass destruction" : MatchChoice.Weapons == MassWeapons.All ? "All weapons" : "No nuclear missiles";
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
    private sealed partial class FlagKey(Nation? nation, string about = "") : Tile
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
            Look.Plain(this, new Vector2(92, Size.Y / 2 - 4), "SURPRISE ME", 26, Menu.Ink, font: Look.Title);
            Look.Plain(this, new Vector2(92, Size.Y / 2 + 22), about, 19, new Color("d3e2ea"));
        }
    }

    /// <summary>Who the computer plays for, or how many there are. A click opens the choice.</summary>
    private sealed partial class OpponentKey : Tile
    {
        private Nation?[] _nations = [null];
        private string _name = "", _about = "";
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
            Look.Plain(this, new Vector2(x, middle - 3), _name.ToUpper(), 26, Menu.Ink, font: Look.Title);
            Look.Plain(this, new Vector2(x, middle + 21), _about, 18, new Color("d3e2ea"));
            Look.Plain(this, new Vector2(Size.X - 44, middle + 7), "CHANGE", 21, IsHovered() ? Colors.White : Menu.Sea, HorizontalAlignment.Right, Look.Title);
            Look.Icon(this, "right", new Vector2(Size.X - 24, middle), 24, IsHovered() ? Colors.White : Menu.Sea);
        }
    }

    /// <summary>A shore, small and at half tide, with its name.</summary>
    private sealed partial class ShoreKey(MapPlan plan) : Tile
    {
        private readonly Texture2D _picture = ImageTexture.CreateFromImage(MapCard.Paint(plan.Id, 1.2f));

        public void Mark() { Chosen = plan.Title == MatchChoice.Map; QueueRedraw(); }

        private string Called => plan.Practice ? "Plain" : plan.Title.Replace("Strait of ", "").Replace("Bay of the ", "The ");
        /// <summary>With many maps the keys are narrow, and a name of two words stands in two lines.</summary>
        private bool Narrow => Size.X < 100;
        private string[] Lines => Narrow ? Called.Split(' ', 2) : [Called];
        /// <summary>For the self-test: the name stays inside the key.</summary>
        public bool Fits => Lines.All(l => Look.Wide(l, Look.Least, Look.Strong) <= Size.X - 4);

        protected override void Paint()
        {
            var room = new Rect2(6, 6, Size.X - 12, Size.Y - (Narrow ? 42 : 37));
            Vector2 size = _picture.GetSize();
            Vector2 part = room.Size / Math.Max(room.Size.X / size.X, room.Size.Y / size.Y);
            Look.Unmirrored(this, _picture, room, Colors.White, new Rect2((size - part) / 2, part));
            if (!Narrow) Title(Called);
            else
            {
                string[] lines = Lines;
                int letters = 15;
                while (letters > Look.Least && lines.Any(l => Look.Wide(l, letters, Look.Strong) > Size.X - 6)) letters--;
                for (int n = 0; n < lines.Length; n++) Look.Plain(this, new Vector2(Size.X / 2, Size.Y - (lines.Length == 1 ? 14 : 22 - n * 15)), lines[n], letters, Chosen ? Colors.White : new Color("e2edf3"), HorizontalAlignment.Center, Look.Strong);
            }
            if (plan.Starts.Length == 2) return;
            // The others are for more than two teams.
            (string teams, int high) = Look.Fit(room.Size.X - 8, 16, $"{plan.Starts.Length} teams");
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
            Line("shield", "Strength", gifts ? nation.Gift : "Same units as everybody in this kind of match");
            if (gifts && weapons != MassWeapons.None && nation.Armed) Line("nuclear", "Weapon", nation.Weapon);
            Line("wave", "Strong at", nation.Strong);
            Line("warning", "Weak at", nation.Weak);

            void Line(string icon, string name, string text)
            {
                HBoxContainer line = Menu.Row(words, 10);
                Menu.Sign(line, icon, 22, Menu.Sea).SizeFlagsVertical = SizeFlags.ShrinkBegin;
                Label tag = Menu.Tag(line, name, size: 19);
                (tag.CustomMinimumSize, tag.SizeFlagsVertical) = (new Vector2(88, 0), SizeFlags.ShrinkBegin);
                Label label = Menu.Words(line, text[..1].ToUpper() + text[1..], 19, wrap: 200);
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
                    Look.Plain(this, new Vector2(16, Size.Y - 14), "OWN UNIT", 19, Menu.Gold, font: Look.Title);
                    Look.Plain(this, new Vector2(102, Size.Y - 14), name, 20, Menu.Ink, font: Look.Strong);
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
