using Godot;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

/// <summary>
/// The match set-up, all of it in one view: at the left the own country and colour, in the middle the map with the start places, at the
/// right who plays (SetupScreen.Players.cs). The kind of match stands above, and the rules that few people change behind one key.
/// Every choice is saved at once.
/// </summary>
public sealed partial class SetupScreen : ChoiceScreen
{
    public event Action? Start, Back;

    private bool _short; // only what most matches need: see Newcomer

    private int PanelEdge => _tight ? 14 : 20;

    private OwnPicture _picture = null!;
    private VBoxContainer _facts = null!, _players = null!;
    private HBoxContainer _changed = null!;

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
        (_window, _leave, _list, _note) = (null, null, null, "");
        _tight = Menu.Tight;
        (_short, _marks) = (Newcomer.HasShortSetup, null);
        _own = null;
        _shores.Clear();
        _sea = -1;
        (Control root, VBoxContainer body) = Menu.Screen("ebb", T("Match set-up"), dark: 0.52f);
        AddChild(root);
        HBoxContainer head = Menu.Head(body);
        if (!_short) AddKinds(head);
        HBoxContainer three = Menu.Row(body, _tight ? 12 : 16);
        three.SizeFlagsVertical = SizeFlags.ExpandFill;
        AddCountry(three);
        AddShore(three);
        _players = Menu.Panel(three, _tight ? 7 : 10, _tight ? 530 : 620, sides: PanelEdge, above: PanelEdge);

        HBoxContainer foot = Menu.Row(body, 14);
        Menu.Key(foot, T("Back"), () => Back?.Invoke(), 170, 56, size: 22, icon: "back").SizeFlagsVertical = SizeFlags.ShrinkCenter;
        Button rules = _short ? Menu.Key(foot, T("More"), () => { Newcomer.OpenSetup(); Callable.From(Build).CallDeferred(); }, 170, 56, size: 22, icon: "plus") : Menu.Key(foot, T("Rules"), OpenRules, 170, 56, size: 22, icon: "gear");
        (rules.Name, rules.SizeFlagsVertical) = (_short ? "More" : "Rules", SizeFlags.ShrinkCenter); // no text
        // In a room of its own, so that many words never push START aside.
        var room = new Control { SizeFlagsHorizontal = SizeFlags.ExpandFill, ClipContents = true, MouseFilter = MouseFilterEnum.Ignore };
        foot.AddChild(room);
        room.AddChild(_changed = new HBoxContainer { MouseFilter = MouseFilterEnum.Ignore });
        _changed.AddThemeConstantOverride("separation", _tight ? 14 : 22);
        _changed.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        room.Resized += ShortenChanged;
        Menu.Key(foot, T("START"), () => { _head.TakeNumber(); Start?.Invoke(); }, 330, 64, Menu.Kind.Main, 36).Name = "Go";
        Refresh();
        FillPlayers();
        FocusOn(focused);
    }

    // ---- The kind of match ----

    private void AddKinds(HBoxContainer row)
    {
        var group = new ButtonGroup();
        foreach ((string name, string id, bool chosen, Action choose) in (ReadOnlySpan<(string, string, bool, Action)>)
            [(T("With bases"), "KindBases", MatchChoice.Bases && !MatchChoice.Survival && !MatchChoice.Harbour, () => MatchChoice.SetBases(true)), (T("King of the harbour"), "KindHarbour", MatchChoice.Harbour, MatchChoice.SetHarbour), // no text
             (T("Survival"), "Survival", MatchChoice.Survival, () => MatchChoice.SetSurvival(true)), (T("Vents only"), "KindVents", !MatchChoice.Bases, () => MatchChoice.SetBases(false))]) // no text
        {
            Button key = Menu.Key(row, name, () => { choose(); _note = ""; Callable.From(() => { FillPlayers(); Refresh(); }).CallDeferred(); }, 0, 48, size: _tight ? 19 : 21, option: true);
            (key.Name, key.ButtonGroup, key.SizeFlagsVertical) = (id, group, SizeFlags.ShrinkCenter);
            key.SetPressedNoSignal(chosen);
        }
    }

    // ---- The own country ----

    private void AddCountry(HBoxContainer into)
    {
        VBoxContainer panel = Menu.Panel(into, _tight ? 9 : 14, _tight ? 430 : 520, sides: PanelEdge, above: PanelEdge);
        // The picture is the key: the countries are behind it.
        var country = new Button { Name = "OwnCountry", SizeFlagsVertical = SizeFlags.ExpandFill, CustomMinimumSize = new Vector2(0, 130), FocusMode = FocusModeEnum.None, MouseDefaultCursorShape = CursorShape.PointingHand }; // no text
        foreach (string state in (ReadOnlySpan<string>)["normal", "hover", "pressed"]) country.AddThemeStyleboxOverride(state, new StyleBoxEmpty()); // no text
        country.Pressed += () => { Main.Click(); PickOwn(); };
        panel.AddChild(country);
        country.AddChild(_picture = new OwnPicture { Key = country });
        country.GuiInput += input => { if (input is InputEventMouse mouse) _picture.Mouse = mouse.Position; };
        country.MouseExited += () => _picture.Mouse = null;
        _picture.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        _facts = Menu.Column(panel, _tight ? 3 : 7);
        if (!_short) _facts.CustomMinimumSize = new Vector2(0, _tight ? 96 : 112); // so that nothing jumps from country to country
        if (_short) return;
        _own = Menu.Row(panel, 12);
    }

    private HBoxContainer? _own; // the own colour and start place

    /// <summary>All ten countries in two rows, one for each union.</summary>
    internal static void AddFlags(VBoxContainer into, Dictionary<string, FlagKey> keys, Action<string> choose, float high, int gap)
    {
        foreach (Union union in Enum.GetValues<Union>())
        {
            VBoxContainer part = Menu.Column(into, 2);
            Menu.Tag(part, Nation.NameOf(union), size: 17);
            HBoxContainer row = Menu.Row(part, gap);
            foreach (Nation nation in Nation.All.Where(n => n.Union == union))
            {
                var key = keys[nation.Id] = new FlagKey(nation) { Name = $"Flag-{nation.Id}", CustomMinimumSize = new Vector2(70, high), SizeFlagsHorizontal = SizeFlags.ExpandFill };
                key.Pressed += () => { Main.Click(); choose(nation.Id); };
                row.AddChild(key);
            }
        }
    }

    /// <summary>The button of a country in the window that is open, for the self-test.</summary>
    public Button KeyOf(string country) => _other[country];

    /// <summary>Who plays with whom, for the self-test.</summary>
    public string OpponentAbout => MatchChoice.Many ? MatchChoice.Line : "";

    /// <summary>For development pictures.</summary>
    public void ChooseOpponent() => PickCountry(T("Who plays against you?"), true, MatchChoice.Enemy, id => { MatchChoice.SetEnemy(id); Close(); });

    private protected override void Close()
    {
        _window?.QueueFree();
        (_window, _leave, _list, _note) = (null, null, null, "");
        Refresh();
        FillPlayers();
        FocusOn(_opener);
    }

    /// <summary>A press on one of the small flags takes that country at once. Everywhere else the picture opens the page with all ten.</summary>
    private void PickOwn()
    {
        if (_picture.UnderMouse is { } nation) { MatchChoice.SetCountry(nation.Id); Refresh(); FillPlayers(); }
        else PickCountry(T("Your country"), false, MatchChoice.Country, id => { MatchChoice.SetCountry(id); Close(); });
    }

    // ---- The rules of the match ----

    /// <summary>A sea that is not as usual.</summary>
    internal static string WordOf(SeaSpeed sea) => sea switch { SeaSpeed.LowWater => T("Low water, no tide"), SeaSpeed.HighWater => T("High water, no tide"), SeaSpeed.Normal => T("Normal sea"), _ => T("Very slow sea") };

    private static string WordOf(WeatherChoice weather) => weather switch { WeatherChoice.None => T("None", "weather"), WeatherChoice.Sometimes => T("Sometimes", "weather"), _ => T("Often", "weather") };

    public void OpenRules()
    {
        NoteOpener();
        _leave = null;
        (_window, VBoxContainer body) = Menu.Window(this, T("Rules of the match"), _tight ? 1180 : 1280, () => { Close(); Callable.From(Build).CallDeferred(); });
        FillRules(body);
        Reach(_window);
    }

    /// <summary>The rules as they were chosen, each with its keys. A match together has the same.</summary>
    internal static void FillRules(VBoxContainer body)
    {
        bool bases = MatchChoice.Bases;
        HashSet<Node> narrow = []; // rows with three or four rules
        Rule(body, T("Speed of the sea"), "",
            [.. MatchChoice.Seas.Select(s => (s.Name, s.About, s.Speed == MatchChoice.Sea, (Action)(() => MatchChoice.SetSea(s.Speed))))]);
        // Only what is fair can be chosen: "no nuclear missiles" makes sense when every country has a weapon of its own.
        bool national = Nation.All.All(n => n.Armed), room = MatchChoice.HasPlaces;
        (string, string, bool, Action) Weapon(string name, string about, MassWeapons which) => (name, about, MatchChoice.Weapons == which, () => MatchChoice.SetWeapons(which));
        (string, string, bool, Action) all = Weapon(national ? T("All", "weapons") : T("Allowed"), "", MassWeapons.All), none = Weapon(T("None", "weapons"), "", MassWeapons.None);
        HBoxContainer means = Menu.Row(body, 28), brief = Menu.Row(body, 28), sky = Menu.Row(body, 28);
        narrow.UnionWith([brief, sky]);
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
        Rule(Half(sky), T("Wild land"), MatchChoice.HasWild ? "" : bases ? T("Not on this map") : T("Only with bases"),
            [(T("On", "powers"), "", MatchChoice.Wild, () => MatchChoice.SetWild(true)),
             (T("Off", "powers"), "", !MatchChoice.Wild, () => MatchChoice.SetWild(false))], MatchChoice.HasWild);
        Rule(Half(sky), T("Time of day"), "",
            [.. Enum.GetValues<DayChoice>().Select(d => (DaySign.NameOf(d), "", d == MatchChoice.Day, (Action)(() => MatchChoice.SetDay(d))))]);

        static VBoxContainer Half(HBoxContainer row) { VBoxContainer half = Menu.Column(row, 0); (half.SizeFlagsHorizontal, half.SizeFlagsStretchRatio, half.CustomMinimumSize) = (SizeFlags.ExpandFill, 1, new Vector2(100, 0)); return half; }

        void Rule(VBoxContainer into, string name, string about, (string Name, string About, bool Chosen, Action Choose)[] options, bool on = true)
        {
            VBoxContainer part = Menu.Column(into, 6);
            if (!on && about != "" && narrow.Contains(into.GetParent()))
            {
                // Three or four share the row, and there is no room beside the name. Nobody can press the keys now, so the reason stands in their place.
                Menu.Named(part, name);
                Label why = Menu.Words(part, about, 20, Menu.Quiet);
                (why.AutowrapMode, why.CustomMinimumSize, why.SizeFlagsHorizontal) = (TextServer.AutowrapMode.WordSmart, new Vector2(190, 50), SizeFlags.ExpandFill);
                return;
            }
            Menu.Named(part, name, about);
            HBoxContainer row = Menu.Row(part, 10);
            var group = new ButtonGroup();
            foreach ((string option, string words, bool chosen, Action choose) in options)
            {
                Button key = Menu.Option(row, option, words, chosen && on, group, choose, options.All(o => o.About == "") ? 50 : 68);
                (key.CustomMinimumSize, key.SizeFlagsStretchRatio, key.Disabled) = (new Vector2(options.Length == 2 && into != body ? 105 : options.Length > 3 && into != body ? 90 : options.Length > 2 && into != body ? 130 : 200, key.CustomMinimumSize.Y), 1, !on);
            }
        }
    }

    // ---- The map ----

    private TextureRect _map = null!;
    private MapMarks? _marks; // not on the short page
    private readonly ImageTexture _mapPicture = new();
    private readonly List<ShoreKey> _shores = [];
    /// <summary>For the self-test: every map can be read in the row of maps.</summary>
    public bool MapNamesFit => _shores.Count > 0 && _shores.All(k => k.Fits);
    private float _sea = -1;
    private double _tideClock;

    /// <summary>The chosen map large, with a sea that comes and goes and a key on each start place, and all maps small below it.</summary>
    private void AddShore(HBoxContainer into)
    {
        VBoxContainer panel = Menu.Panel(into, _tight ? 7 : 11, 0, true, PanelEdge, PanelEdge);
        AddMapHead(panel);
        _map = new TextureRect { ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize, StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered, TextureFilter = TextureFilterEnum.Linear, SizeFlagsVertical = SizeFlags.ExpandFill, Texture = _mapPicture };
        panel.AddChild(_map);
        _map.AddChild(_drawing = new CoastSign { Visible = false });
        if (!_short) _map.AddChild(_marks = new MapMarks(_mapPicture, start => { _note = MatchChoice.SetStart(0, MatchChoice.Start == start ? null : start); Refresh(); Callable.From(FillPlayers).CallDeferred(); }));
        // Large letters, or more than seven maps, need two rows, or the names would not fit below their pictures.
        int maps = MatchChoice.Open.Length + 2;
        bool twice = _tight || maps > 7;
        var shores = new GridContainer { Columns = twice ? (maps + 1) / 2 : maps };
        foreach (string gap in (ReadOnlySpan<string>)["h_separation", "v_separation"]) shores.AddThemeConstantOverride(gap, 6);
        panel.AddChild(shores);
        Shore(null, () => { if (!MatchChoice.OnCoast) MatchChoice.ChooseCoast(); }).Name = "NewCoast"; // no text
        AddOwn(shores, twice ? 78 : 100);
        foreach (MapPlan plan in MatchChoice.Open) Shore(plan, () => MatchChoice.SetMap(plan.Title));

        ShoreKey Shore(MapPlan? plan, Action choose)
        {
            var key = new ShoreKey(plan) { CustomMinimumSize = new Vector2(0, twice ? 78 : 100), SizeFlagsHorizontal = SizeFlags.ExpandFill };
            key.Pressed += () => { Main.Click(); choose(); ShowMap(); };
            shores.AddChild(key);
            _shores.Add(key);
            return key;
        }
    }

    /// <summary>Another map was chosen. It can have more places, or fewer, so the computers are shown anew too.</summary>
    private void ShowMap()
    {
        (_sea, _note) = (-1, "");
        Refresh();
        Callable.From(FillPlayers).CallDeferred();
    }

    public override void _Process(double delta)
    {
        // A coast that is not drawn yet: its sign moves until the picture is there.
        if (!ReadyToShow()) return;
        // One tide takes 12 seconds here. When the sea stands still in the match it does so here too.
        _tideClock = (_tideClock + delta / 12 * Tide.Cycle) % Tide.Cycle;
        int moment = MatchChoice.Sea switch { SeaSpeed.LowWater => 0, SeaSpeed.HighWater => Tide.FloodAt, _ => (int)_tideClock };
        float sea = Mathf.Snapped(Tide.Level(moment) / 1000f, 0.1f);
        if (Mathf.IsEqualApprox(sea, _sea)) return;
        _sea = sea;
        Vector2 before = _mapPicture.GetSize();
        Handed.Over(_mapPicture, MapCard.Paint(MatchChoice.Plan.Id, sea));
        if (_mapPicture.GetSize() != before) _marks?.Arrange();
    }

    // ---- What changes ----

    private void Refresh()
    {
        foreach (ShoreKey key in _shores) key.Mark();
        MarkOwn();
        Nation own = Nation.Find(MatchChoice.Country)!;
        _picture.Show(own, MatchChoice.Bases);
        ShowFacts(own);
        ShowCoast();
        Ahead.Want(MatchChoice.Map, MatchChoice.Sea, race: !MatchChoice.Bases);
        _marks?.Show();
        ShowOwn();
        ShowChanged();
        if (_window == null) Reach(this); // a larger map has new buttons, and a colour can be free again
    }

    private void ShowOwn()
    {
        if (_own == null) return;
        bool focused = Focused == "Colour0"; // no text
        foreach (Node old in _own.GetChildren()) { _own.RemoveChild(old); old.QueueFree(); }
        Menu.Heading(_own, T("You"), 26);
        Menu.Gap(_own);
        Wishes(_own, 0, _tight ? 84 : 96);
        if (focused) Callable.From(() => FocusOn("Colour0")).CallDeferred(); // no text
    }

    /// <summary>What makes the own country special, each line with a name.</summary>
    private void ShowFacts(Nation nation)
    {
        foreach (Node old in _facts.GetChildren()) { _facts.RemoveChild(old); old.QueueFree(); }
        if (_short) { Line("wave", T("Strong at"), nation.Strong); return; }
        if (MatchChoice.Bases && MatchChoice.Weapons != MassWeapons.None && nation.Armed) Line("nuclear", T("Weapon"), nation.Weapon);
        Line("wave", T("Strong at"), nation.Strong);
        Line("warning", T("Weak at"), nation.Weak);

        void Line(string icon, string name, string text)
        {
            HBoxContainer line = Menu.Row(_facts, 10);
            Menu.Sign(line, icon, 22, Menu.Sea).SizeFlagsVertical = SizeFlags.ShrinkBegin;
            Label tag = Menu.Tag(line, name, size: 18);
            (tag.CustomMinimumSize, tag.SizeFlagsVertical) = (new Vector2(82, 0), SizeFlags.ShrinkBegin);
            text = Shown(text);
            Label label = Menu.Words(line, text[..1].Caps() + text[1..], _tight ? 17 : 19, wrap: _tight ? 255 : 330); // about its real room, or the page would twitch once while the lines settle
            label.SizeFlagsHorizontal = SizeFlags.ExpandFill;
            label.AddThemeConstantOverride("line_spacing", 0);
        }
    }

    /// <summary>Beside the key of the rules stands what is not as usual, and nothing else.</summary>
    private void ShowChanged()
    {
        foreach (Node old in _changed.GetChildren()) { _changed.RemoveChild(old); old.QueueFree(); }
        if (MatchChoice.Sea != MatchChoice.UsualSea) Say("wave", WordOf(MatchChoice.Sea));
        if (MatchChoice.Weather != WeatherChoice.Sometimes) Say("w-rain", MatchChoice.Weather == WeatherChoice.None ? T("No weather") : T("Weather often"));
        if (MatchChoice.Day != DayChoice.Day) Say("moon", DaySign.NameOf(MatchChoice.Day));
        if (MatchChoice.MapKnown) Say("eye", T("Map open"));
        if (!MatchChoice.Bases) { ShortenChanged(); return; }
        if (MatchChoice.UnlimitedMoney) Say("vent", T("Unlimited money"));
        if (MatchChoice.Weapons != MassWeapons.All) Say("nuclear", MatchChoice.Weapons == MassWeapons.None ? T("No big weapons") : T("No nuclear missiles"));
        if (!MatchChoice.Boons) Say("ability", $"{T("Powers")}: {T("Off", "powers")}"); // no text
        if (!MatchChoice.Giants) Say("fortress", $"{T("Giants")}: {T("Off", "powers")}"); // no text
        if (!MatchChoice.Places && MatchChoice.HasPlaces) Say("flag", $"{T("Places to capture")}: {T("Off", "places")}"); // no text
        if (!MatchChoice.Wild && MatchChoice.HasWild) Say("volcano", $"{T("Wild land")}: {T("Off", "powers")}"); // no text
        ShortenChanged();

        void Say(string icon, string words)
        {
            HBoxContainer one = Menu.Row(_changed, 7);
            Menu.Sign(one, icon, 24, Menu.Gold);
            Menu.Words(one, words, _tight ? 18 : 20, Menu.Ink, Look.Strong);
        }
    }

    /// <summary>When the words have no room beside START, only their signs stay.</summary>
    private void ShortenChanged()
    {
        Label[] words = [.. _changed.GetChildren().SelectMany(one => one.GetChildren()).OfType<Label>()];
        foreach (Label word in words) word.Visible = true;
        float room = _changed.GetParent<Control>().Size.X;
        if (room > 0 && _changed.GetCombinedMinimumSize().X > room) foreach (Label word in words) word.Visible = false;
    }

    // ---- Building blocks ----

    /// <summary>A tile of which one is chosen: the same frame, light and tick for flags, for chance and for shores.</summary>
    internal abstract partial class Tile : Button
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

        /// <summary>Two lines as equally long as the words allow. Japanese and Chinese have no spaces: there the line ends after "of", or in the middle.</summary>
        protected static string[] InTwo(string name, float room)
        {
            float Wide(string line) => Look.Wide(line, Look.Least, Look.Strong);
            int[] gaps = [.. Enumerable.Range(1, Math.Max(0, name.Length - 2)).Where(n => name[n] == ' ')];
            if (gaps.Length > 0) return gaps.Select(n => new[] { name[..n], name[(n + 1)..] }).MinBy(l => l.Max(Wide))!;
            if (name.Length < 4 || name[0] < 0x2E80 || Wide(name) <= room) return [name];
            int cut = name.IndexOf('の') is > 0 and var of && of < name.Length - 1 ? of + 1 : name.Length / 2; // no text
            return [name[..cut], name[cut..]];
        }

        protected void Title(string name)
        {
            bool narrow = Size.X < 110; // there all have the same small letters, and not only the long names
            int size = narrow ? 14 : 18;
            while (size > 12 && Look.Wide(name, size, Look.Strong) > Size.X - (narrow ? 5 : 14)) size--;
            Look.Plain(this, new Vector2(Size.X / 2, Size.Y - 9), name, size, Chosen ? Colors.White : new Color("e2edf3"), HorizontalAlignment.Center, Look.Strong);
        }
    }

    /// <summary>A flag and the name of the country, or a die for "anybody" with a line about it.</summary>
    internal sealed partial class FlagKey(Nation? nation) : Tile
    {
        public void Mark(bool chosen) { Chosen = chosen; QueueRedraw(); }

        protected override void Paint()
        {
            if (nation != null)
            {
                string name = Shown(nation.Name);
                string[] lines = Look.Wide(name, 12, Look.Strong) > Size.X - 5 ? InTwo(name, Size.X - 5) : [name];
                float high = Size.Y - (lines.Length > 1 ? 44 : 38);
                DrawFlag(this, nation.Flag, new Rect2(Size.X / 2 - high * 0.8f, lines.Length > 1 ? 5 : 8, high * 1.6f, high));
                if (lines.Length == 1) Title(nation.Name);
                else for (int n = 0; n < 2; n++) Look.Plain(this, new Vector2(Size.X / 2, Size.Y - 20 + n * 14), lines[n], 13, Chosen ? Colors.White : new Color("e2edf3"), HorizontalAlignment.Center, Look.Strong);
                return;
            }
            Look.Icon(this, "chance", new Vector2(48, Size.Y / 2), 52, Chosen ? Colors.White : new Color("c3d5de"));
            Look.Plain(this, new Vector2(92, Size.Y / 2 + 9), T("SURPRISE ME"), 26, Menu.Ink, font: Look.Title);
        }
    }

    /// <summary>A shore, small and at half tide, with its name.</summary>
    /// <param name="plan">Nothing for the coast that the game draws.</param>
    internal sealed partial class ShoreKey(MapPlan? plan) : Tile
    {
        private Texture2D? _picture = plan == null ? null : Handed.Texture(MapCard.Paint(plan.Id, 1.2f));
        private string _of = "";

        public void Mark()
        {
            Chosen = plan == null ? MatchChoice.OnCoast : plan.Title == MatchChoice.Map;
            string coast = NewCoast.Coast.TitleOf(MatchChoice.CoastNumber);
            if (plan == null && _of != coast) (_of, _picture) = CoastWork.IsReady(coast) ? (coast, Handed.Texture(MapCard.Paint(coast, 1.2f))) : ("", null);
            QueueRedraw();
        }

        private string Called => plan == null ? T("New coast") : plan.Practice ? T("Plain") : Game.Language.IsEnglish ? plan.Title.Replace("Strait of ", "").Replace("Bay of the ", "The ") : Shown(plan.Title); // no text
        /// <summary>With many maps the keys are narrow, and a name of two words stands in two lines.</summary>
        private bool Narrow => Size.X < 100 || Look.Wide(Called, Look.Least, Look.Strong) > Size.X - 6;
        private string[] Lines => Narrow ? InTwo(Called, Size.X - 6) : [Called];
        /// <summary>For the self-test: the name stays inside the key.</summary>
        public bool Fits => Lines.All(l => Look.Wide(l, Look.Least, Look.Strong) <= Size.X - 4);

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
                Look.Icon(this, "chance", room.GetCenter(), Math.Min(room.Size.Y * 0.6f, 34), Colors.White);
            }
            if (!Narrow) Title(Called);
            else
            {
                string[] lines = Lines;
                int letters = 15;
                while (letters > Look.Least && lines.Any(l => Look.Wide(l, letters, Look.Strong) > Size.X - 6)) letters--;
                for (int n = 0; n < lines.Length; n++) Look.Plain(this, new Vector2(Size.X / 2, Size.Y - (lines.Length == 1 ? 14 : 22 - n * 15)), lines[n], letters, Chosen ? Colors.White : new Color("e2edf3"), HorizontalAlignment.Center, Look.Strong);
            }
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

    /// <summary>The unit that only the own country has, its flag and name, and who leads its army.</summary>
    internal sealed partial class OwnPicture : Control
    {
        private Nation? _nation;
        private Texture2D? _unit;
        private string _name = "";
        /// <summary>The key that it lies on, or nothing.</summary>
        public Button? Key { get; init; }

        public override void _Ready() => (MouseFilter, TextureFilter, ClipContents) = (MouseFilterEnum.Ignore, TextureFilterEnum.LinearWithMipmaps, true);
        public override void _Process(double delta) => QueueRedraw(); // the commander breathes

        // ---- The ten small flags at the lower edge ----

        private const float Row = 46;

        private Rect2 FlagAt(int n)
        {
            float step = (Size.X - 16) / Nation.All.Length, wide = Math.Min(step - 6, 48);
            return new Rect2(8 + step * n + (step - wide) / 2, Size.Y - Row / 2 - wide / 3, wide, wide / 1.5f);
        }

        /// <summary>Where the mouse is on the picture, or nothing: a controller presses the picture itself.</summary>
        public Vector2? Mouse { get; set; }

        /// <summary>The small flag that the mouse is on.</summary>
        public Nation? UnderMouse
        {
            get
            {
                if (Mouse is not { } at) return null;
                if (Language.Rtl) at.X = Size.X - at.X;
                int n = Array.FindIndex([.. Enumerable.Range(0, Nation.All.Length)], n => FlagAt(n).Grow(4).HasPoint(at));
                return n < 0 ? null : Nation.All[n];
            }
        }

        /// <summary>For the self-test: where the flag of a country is on the screen.</summary>
        public Vector2 PlaceOf(string country)
        {
            Vector2 at = FlagAt(Array.FindIndex(Nation.All, n => n.Id == country)).GetCenter();
            return GetGlobalRect().Position + (Language.Rtl ? new Vector2(Size.X - at.X, at.Y) : at);
        }

        private void DrawFlags()
        {
            DrawRect(new Rect2(0, Size.Y - Row, Size.X, Row), new Color(Menu.Dark, 0.92f));
            Nation? near = UnderMouse;
            for (int n = 0; n < Nation.All.Length; n++)
            {
                Nation one = Nation.All[n];
                Rect2 at = FlagAt(n);
                bool own = one == _nation;
                Look.Unmirrored(this, one.Flag, at, own || one == near ? Colors.White : new Color(0.72f, 0.76f, 0.8f));
                if (own || one == near) DrawRect(at.Grow(2.5f), own ? Menu.Gold : Colors.White, false, 2.5f);
            }
        }

        public void Show(Nation nation, bool gifts)
        {
            _nation = nation;
            _unit = nation.Own != null ? GD.Load<Texture2D>($"res://assets/menu/own-{nation.Id}.webp") : null;
            _name = gifts ? nation.OwnUnit : "";
        }

        public override void _Draw()
        {
            if (_nation is not { } nation) return;
            var box = new Rect2(Vector2.Zero, Size);
            Look.Turn(this);
            if (_unit != null)
            {
                Vector2 size = _unit.GetSize(), part = Size / Math.Max(Size.X / size.X, Size.Y / size.Y);
                Look.Unmirrored(this, _unit, box, Colors.White, new Rect2((size - part) * new Vector2(0.5f, 0.6f), part));
            }
            float foot = Key == null ? Size.Y : Size.Y - Row;
            Color deep = new(Menu.Dark, 0.92f), clear = new(Menu.Dark, 0);
            DrawPolygon([new(0, foot - 120), new(Size.X, foot - 120), new(Size.X, foot), new(0, foot)], [clear, clear, deep, deep]);
            float high = Math.Min(150, foot * 0.62f), wide = high * 0.86f;
            CommanderFace.Draw(this, nation, new Rect2(Size.X - wide - 10, foot - high - 10, wide, high));
            float room = Size.X - wide - 34;
            DrawFlag(this, nation.Flag, new Rect2(14, foot - 58, 70, 44));
            Look.Plain(this, new Vector2(96, foot - 39), Shown(nation.Name).Caps(), Menu.Letters(Shown(nation.Name).Caps(), 34, room - 86, Look.Title), Menu.Ink, font: Look.Title);
            Look.Plain(this, new Vector2(96, foot - 13), nation.Specialty, Menu.Letters(nation.Specialty, 19, room - 86, Look.Strong), Menu.Gold, font: Look.Strong);
            if (Key != null) DrawFlags();
            if (_name != "") Look.Text(this, new Vector2(14, 30), _name, 19, Menu.Ink, font: Look.Strong);
            bool hot = Key?.IsHovered() == true || Key?.HasFocus() == true;
            DrawRect(box, hot ? Menu.Gold : new Color(Look.Brass, 0.8f), false, hot ? 4 : 2);
            if (Key != null)
            {
                // The same arrow as on the country of a computer.
                var at = new Vector2(Size.X - 26, 26);
                DrawCircle(at, 17, new Color(Menu.Dark, 0.8f), true, -1, true);
                Look.Icon(this, "right", at, 20, hot ? Colors.White : Menu.Sea);
            }
            Look.Straight(this);
        }
    }
}
