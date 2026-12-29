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

    private HBoxContainer _kinds = null!;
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
        _shores.Clear();
        _sea = -1;
        (Control root, VBoxContainer body) = Menu.Screen("ebb", T("Match set-up"), dark: 0.52f);
        AddChild(root);
        HBoxContainer head = Menu.Head(body);
        if (!_short) AddKinds(_kinds = head);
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
        _changed.AddThemeConstantOverride("separation", _tight ? 12 : 24);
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
        bool plain = MatchChoice.Bases && !MatchChoice.Survival && !MatchChoice.Harbour && !MatchChoice.Isle;
        FillKinds(row, T("Match set-up"),
            [Of("KindBases", T("With bases"), plain, () => MatchChoice.SetBases(true)), Of("KindHarbour", T("King of the harbour"), MatchChoice.Harbour, MatchChoice.SetHarbour), Of("Survival", T("Survival"), MatchChoice.Survival, () => MatchChoice.SetSurvival(true)), // no text
             Of("KindIsle", T("The walking island"), MatchChoice.Isle, MatchChoice.SetIsle), Of("KindVents", T("Vents only"), !MatchChoice.Bases, () => MatchChoice.SetBases(false))]); // no text

        Kind Of(string id, string name, bool now, Action choose) => new(id, name, now, () =>
        {
            choose();
            _note = "";
            Callable.From(() => { if (_kinds.HasNode(Kinds)) AddKinds(_kinds); FillPlayers(); Refresh(); }).CallDeferred();
        });
    }

    // ---- The own country ----

    private void AddCountry(HBoxContainer into)
    {
        VBoxContainer panel = Menu.Panel(into, _tight ? 9 : 14, _tight ? 430 : 520, sides: PanelEdge, above: PanelEdge);
        // The picture is the key: the countries are behind it. Their flags lie below.
        var country = new Button { Name = "OwnCountry", SizeFlagsVertical = SizeFlags.ExpandFill, CustomMinimumSize = new Vector2(0, 360), FocusMode = FocusModeEnum.None, MouseDefaultCursorShape = CursorShape.PointingHand }; // no text
        foreach (string state in (ReadOnlySpan<string>)["normal", "hover", "pressed"]) country.AddThemeStyleboxOverride(state, new StyleBoxEmpty()); // no text
        country.Pressed += () => { Main.Click(); PickOwn(); };
        panel.AddChild(country);
        country.AddChild(_picture = new OwnPicture { Key = country });
        country.GuiInput += input => { if (input is InputEventMouse mouse) _picture.Mouse = mouse.Position; };
        country.MouseExited += () => _picture.Mouse = null;
        _picture.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        _facts = Menu.Column(panel, _tight ? 3 : 7);
        if (!_short) _facts.CustomMinimumSize = new Vector2(0, _tight ? 96 : 112); // so that nothing jumps from country to country
    }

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
        (_window, VBoxContainer body) = Menu.Window(this, T("Rules of the match"), _tight ? 1380 : 1440, () => { Close(); Callable.From(Build).CallDeferred(); });
        FillRules(body);
        Reach(_window);
    }

    /// <summary>The rules as they were chosen, each with its keys. A match together has the same.</summary>
    internal static void FillRules(VBoxContainer body)
    {
        foreach (Node old in body.GetChildren()) { body.RemoveChild(old); old.QueueFree(); }
        bool bases = MatchChoice.Bases, room = MatchChoice.HasPlaces;
        string away = T("Not in this match"), battle = bases ? "" : away;
        bool one = MatchChoice.Isle || MatchChoice.Survival;
        HBoxContainer both = Menu.Row(body, 16), foot = Menu.Foot(body);
        VBoxContainer land = Half(), war = Half();
        // The coast: what the sea, the sky and the land do.
        var seas = MatchChoice.Seas;
        Menu.Rule(land, "RuleSea", T("Speed of the sea"), [.. seas.Select(s => s.About == "" ? T(s.Name) : Menu.Facts(T(s.Name), T(s.About)))], Array.FindIndex(seas, s => s.Speed == MatchChoice.Sea), Array.FindIndex(seas, s => s.Speed == MatchChoice.UsualSea),
            n => View(seas[n].Speed switch { SeaSpeed.LowWater => "low", SeaSpeed.HighWater => "high", SeaSpeed.Normal => "tide-4", SeaSpeed.Slow => "tide-3", _ => "tide" }), n => { MatchChoice.SetSea(seas[n].Speed); Seen(); }, MatchChoice.Isle ? away : ""); // no text
        Menu.Rule(land, "RuleWeather", T("Weather"), [.. Enum.GetValues<WeatherChoice>().Select(WordOf)], (int)MatchChoice.Weather, (int)WeatherChoice.Sometimes, n => View(n == 0 ? "known" : n == 1 ? "rain" : "storm"), n => { MatchChoice.SetWeather((WeatherChoice)n); Seen(); }); // no text
        Menu.Rule(land, "RuleDay", T("Time of day"), [.. Enum.GetValues<DayChoice>().Select(d => DaySign.NameOf(d))], (int)MatchChoice.Day, (int)DayChoice.Day, n => View((DayChoice)n switch { DayChoice.Night => "night", DayChoice.Dusk => "dusk", DayChoice.Changing => "changing", _ => "day" }), n => { MatchChoice.SetDay((DayChoice)n); Seen(); }); // no text
        Menu.Rule(land, "RuleMap", T("Map open"), ["", ""], MatchChoice.MapKnown ? 1 : 0, 0, n => View(n == 0 ? "hidden" : "known"), n => { MatchChoice.SetMapKnown(n == 1); Seen(); }); // no text
        Menu.Rule(land, "RuleWild", T("Wild land"), ["", ""], MatchChoice.Wild ? 1 : 0, 1, _ => View("wild"), n => { MatchChoice.SetWild(n == 1); Seen(); }, MatchChoice.HasWild ? "" : one ? away : bases ? T("Not on this map") : T("Only with bases")); // no text
        // The war: what everybody can build and use.
        Menu.Rule(war, "RuleMoney", T("Unlimited money"), ["", ""], MatchChoice.UnlimitedMoney ? 1 : 0, 0, _ => View("gold"), n => { MatchChoice.SetUnlimitedMoney(n == 1); Seen(); }, battle); // no text
        // Only what is fair can be chosen: "no nuclear missiles" makes sense when every country has a weapon of its own.
        MassWeapons[] arms = Nation.All.All(n => n.Armed) ? [MassWeapons.All, MassWeapons.National, MassWeapons.None] : [MassWeapons.All, MassWeapons.None];
        Menu.Rule(war, "RuleWeapons", T("Big weapons"), [.. arms.Select(a => a switch { MassWeapons.All => arms.Length > 2 ? T("All", "weapons") : T("Allowed"), MassWeapons.National => T("No nuclear missiles"), _ => T("None", "weapons") })], Math.Max(0, Array.IndexOf(arms, MatchChoice.Weapons)), 0,
            n => View(arms[n] == MassWeapons.National ? "beam" : "weapons"), n => { MatchChoice.SetWeapons(arms[n]); Seen(); }, battle); // no text
        Menu.Rule(war, "RulePowers", T("Powers"), ["", ""], MatchChoice.Boons ? 1 : 0, 1, _ => BoonArt.Of(BoonKind.Drop), n => { MatchChoice.SetBoons(n == 1); Seen(); }, battle); // no text
        Menu.Rule(war, "RuleGiants", T("Giants"), ["", ""], MatchChoice.Giants ? 1 : 0, 1, _ => View("giants"), n => { MatchChoice.SetGiants(n == 1); Seen(); }, battle); // no text
        Menu.Rule(war, "RulePlaces", T("Places to capture"), ["", ""], MatchChoice.Places ? 1 : 0, 1, _ => View("places"), n => { MatchChoice.SetPlaces(n == 1); Seen(); }, room ? "" : MatchChoice.Isle ? away : bases ? T("Only on the large maps") : T("Only with bases")); // no text

        if (!foot.HasNode("Normal")) // no text
        {
            Menu.BackToNormal(foot, () => { MatchChoice.SetUsualRules(); FillRules(body); });
            foot.MoveChild(foot.GetNode("Normal"), 0); // no text
        }
        Seen();

        // Only what can be seen here as changed can be turned back.
        void Seen() => foot.GetNode<Button>("Normal").Visible = MatchChoice.Sea != MatchChoice.UsualSea && !MatchChoice.Isle || MatchChoice.Weather != WeatherChoice.Sometimes || MatchChoice.Day != DayChoice.Day || MatchChoice.MapKnown || MatchChoice.HasWild && !MatchChoice.Wild // no text
            || bases && (MatchChoice.UnlimitedMoney || MatchChoice.Weapons != MassWeapons.All || !MatchChoice.Boons || !MatchChoice.Giants) || room && !MatchChoice.Places;

        VBoxContainer Half() { VBoxContainer half = Menu.Column(both, 8, true); half.CustomMinimumSize = new Vector2(100, 0); return half; }
        static Texture2D View(string name) => GD.Load<Texture2D>($"res://assets/menu/rule-{name}.webp");
    }

    // ---- The map ----

    private TextureRect _map = null!;
    private MapMarks? _marks; // not on the short page
    private readonly ImageTexture _mapPicture = new();
    private readonly List<ShoreKey> _shores = [];
    private GridContainer _shoreKeys = null!;
    /// <summary>For the self-test: every map can be read in the row of maps.</summary>
    internal bool MapNamesFit => _shores.Count > 0 && _shores.All(k => k.Fits);
    private float _sea = -1;
    private double _tideClock;

    /// <summary>The chosen map large, with a sea that comes and goes and a key on each start place, and all maps small below it.</summary>
    private void AddShore(HBoxContainer into)
    {
        VBoxContainer panel = Menu.Panel(into, _tight ? 7 : 11, 0, true, PanelEdge, PanelEdge);
        AddMapHead(panel);
        var room = new MapRoom(_mapPicture);
        panel.AddChild(room);
        _map = room.Map;
        _map.AddChild(_drawing = new CoastSign { Visible = false });
        if (!_short) _map.AddChild(new ChalkBoard(() => MatchChoice.Map, () => _mapPicture.GetSize() * (MatchChoice.Plan.Practice ? PlainLand.CardStep : 1) * Map.CellSize / 1000, () => !_drawing!.Visible && MatchChoice.HasAlly, () => 0, _ => ShadeOf(0)) { Name = "Chalk" }); // no text
        if (!_short) _map.AddChild(_marks = new MapMarks(_mapPicture, start => { _note = MatchChoice.SetStart(0, MatchChoice.Start == start ? null : start); Refresh(); Callable.From(FillPlayers).CallDeferred(); }));
        // Two rows, and so high that a square map fills the room above them from edge to edge.
        const float high = 92;
        var shores = new GridContainer { Columns = (MatchChoice.Open.Length + 3) / 2 };
        foreach (string gap in (ReadOnlySpan<string>)["h_separation", "v_separation"]) shores.AddThemeConstantOverride(gap, 8);
        panel.AddChild(shores);
        _shoreKeys = shores;
        Shore(null, () => { if (!MatchChoice.OnCoast) MatchChoice.ChooseCoast(); }).Name = "NewCoast"; // no text
        AddOwn(shores, _map, high);
        foreach (MapPlan plan in MatchChoice.Open) Shore(plan, () => MatchChoice.SetMap(plan.Title));

        ShoreKey Shore(MapPlan? plan, Action choose)
        {
            var key = new ShoreKey(plan) { CustomMinimumSize = new Vector2(0, high), SizeFlagsHorizontal = SizeFlags.ExpandFill };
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
        _picture.Show(own);
        _picture.Key!.TooltipText = MatchChoice.Bases ? own.OwnUnit : ""; // no text
        ShowFacts(own);
        ShowCoast();
        _shoreKeys.Visible = !MatchChoice.Isle; // it has a coast of its own
        Ahead.Want(MatchChoice.Map, MatchChoice.Sea, race: !MatchChoice.Bases);
        _marks?.Show();
        ShowChanged();
        if (_window == null) Reach(this); // a larger map has new buttons, and a colour can be free again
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
            Label label = Menu.Words(line, text[..1].Caps() + text[1..], Kit.Small, font: Look.Strong, wrap: _tight ? 255 : 330); // about its real room, or the page would twitch once while the lines settle
            label.SizeFlagsHorizontal = SizeFlags.ExpandFill;
            label.AddThemeConstantOverride("line_spacing", 0);
        }
    }

    /// <summary>Beside the key of the rules stands what is not as usual, and nothing else.</summary>
    private void ShowChanged()
    {
        foreach (Node old in _changed.GetChildren()) { _changed.RemoveChild(old); old.QueueFree(); }
        if (MatchChoice.Sea != MatchChoice.UsualSea && !MatchChoice.Isle) Say("wave", WordOf(MatchChoice.Sea));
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
            bool hot = IsHovered() && !Disabled;
            var box = new Rect2(Vector2.Zero, Size);
            // On a plate only what the mouse is on has a ground of its own.
            if (Plate == null || hot) Look.Part(this, box, Chosen ? Lit : new Color(0.55f, 0.78f, 0.90f, hot ? 0.20f : Disabled ? 0.04f : 0.08f), Chosen ? Kit.Chosen : new Color(0.55f, 0.75f, 0.84f, hot ? 0.8f : Disabled ? 0.12f : 0.24f), Chosen ? 3 : 1);
            Paint();
            if (Chosen) Tick(this, Size.X);
            Look.Straight(this);
        }

        /// <summary>The row of which it is a part, or nothing.</summary>
        protected RowPlate? Plate => GetParent() as RowPlate;
        /// <summary>Nobody points at its row: what can be done with it is not shown.</summary>
        protected bool Rests => Plate is { Hot: false };

        /// <summary>The ground of what is chosen.</summary>
        internal static readonly Color Lit = new("1f5f86");

        internal static void Tick(CanvasItem on, float wide)
        {
            var corner = new Vector2(wide - 14, 14);
            on.DrawCircle(corner, 11, Kit.Ground, true, -1, true);
            on.DrawCircle(corner, 9.5f, Kit.Chosen, true, -1, true);
            Look.Icon(on, "check", corner, 14, Kit.Ground);
        }

        protected abstract void Paint();

        /// <summary>Two lines as equally long as the words allow. Japanese and Chinese have no spaces: there the line ends after "of", or in the middle.</summary>
        internal static string[] InTwo(string name, float room)
        {
            float Wide(string line) => Look.Wide(line, Look.Least, Look.Strong);
            int[] gaps = [.. Enumerable.Range(1, Math.Max(0, name.Length - 2)).Where(n => name[n] == ' ')];
            if (gaps.Length > 0) return gaps.Select(n => new[] { name[..n], name[(n + 1)..] }).MinBy(l => l.Max(Wide))!;
            if (name.Length < 4 || name[0] < 0x2E80 || Wide(name) <= room) return [name];
            int cut = name.IndexOf('の') is > 0 and var of && of < name.Length - 1 ? of + 1 : name.Length / 2; // no text
            return [name[..cut], name[cut..]];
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
                string[] lines = Look.Wide(name, Kit.Small, Look.Strong) > Size.X - 12 ? InTwo(name, Size.X - 12) : [name];
                float high = Size.Y - (lines.Length > 1 ? 52 : 38);
                DrawFlag(this, nation.Flag, new Rect2(Size.X / 2 - high * 0.8f, 8, high * 1.6f, high));
                for (int n = 0; n < lines.Length; n++) Look.Plain(this, new Vector2(Size.X / 2, Size.Y - 9 - (lines.Length - 1 - n) * Kit.Small), lines[n], Menu.Letters(lines[n], Kit.Small, Size.X - 12, Look.Strong, true), Kit.Rest, HorizontalAlignment.Center, Look.Strong);
                return;
            }
            Look.Icon(this, "chance", new Vector2(48, Size.Y / 2), 52, Kit.Rest);
            Look.Plain(this, new Vector2(92, Size.Y / 2 + 10), T("SURPRISE ME"), Kit.Title, Kit.Rest, font: Look.Title);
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

        private static string CalledOf(MapPlan? plan) => plan == null ? T("New coast") : plan.Practice ? T("Plain") : Game.Language.IsEnglish ? plan.Title.Replace("Strait of ", "").Replace("Bay of the ", "The ") : Shown(plan.Title); // no text
        /// <summary>For the self-test: the name of the coast when it is the chosen one, and whether the name stays inside the key.</summary>
        public string Told => Chosen ? CalledOf(plan) : "";
        public bool Fits => LinesOf(CalledOf(plan), Size.X).All(l => Look.Wide(l, LettersIn(Size.X), Look.Strong) <= Size.X - Edge);

        private const float Edge = 12;
        private static string[] LinesOf(string name, float wide) => Look.Wide(name, Kit.Small, Look.Strong) > wide - Edge ? InTwo(name, wide - Edge) : [name];

        /// <summary>One size for the names of all coasts, also when only one of them is too long for it.</summary>
        private static int LettersIn(float wide)
        {
            string[] lines = [.. MatchChoice.Open.Select(CalledOf).Append(T("New coast")).Append(T("Own coast")).SelectMany(name => LinesOf(name, wide))];
            int size = Kit.Small;
            while (size > Look.Least && lines.Any(l => Look.Wide(l, size, Look.Strong) > wide - Edge)) size--;
            return size;
        }

        /// <summary>A picture that fills its tile, and the name on the shade that rises from its foot.</summary>
        /// <param name="picture">Nothing for a chart with a sign on it.</param>
        internal static void PaintCoast(CanvasItem on, Rect2 box, Texture2D? picture, string sign, string name, bool lit)
        {
            string[] lines = LinesOf(name, box.Size.X);
            PaintPicture(on, box, picture, sign, lines, lines.Min(l => Menu.Letters(l, LettersIn(box.Size.X), box.Size.X - Edge, Look.Strong, true)), lit);
        }

        internal static void PaintPicture(CanvasItem on, Rect2 box, Texture2D? picture, string sign, string[] lines, int letters, bool lit)
        {
            bool locked = on is BaseButton { Disabled: true }, hot = !locked && on is BaseButton key && key.IsHovered();
            Rect2 room = box.Grow(lit ? -3 : -1);
            float line = letters + 2, words = lines.Length * line + 8, rise = Math.Min(24, room.Size.Y - words);
            float left = room.Position.X, right = room.End.X, top = room.End.Y - words;
            if (picture != null) Cover(on, picture, room, locked ? new Color(0.35f, 0.4f, 0.45f) : lit || hot ? Colors.White : new Color(0.84f, 0.86f, 0.88f));
            else CoastSign.Chart(on, room, null);
            Color ground = new(lit ? Lit : Kit.Ground, 0.88f), clear = new(ground, 0);
            on.DrawPolygon([new(left, top - rise), new(right, top - rise), new(right, top), new(left, top)], [clear, clear, ground, ground]);
            on.DrawRect(new Rect2(left, top, room.Size.X, words), ground);
            if (picture == null && sign != "") Look.Icon(on, sign, new Vector2(box.GetCenter().X, (top + 6) / 2), Math.Min(top - 4, 38), locked ? Kit.Quiet : Colors.White);
            for (int n = 0; n < lines.Length; n++) Look.Plain(on, new Vector2(box.GetCenter().X, box.End.Y - 9 - (lines.Length - 1 - n) * line), lines[n], letters, locked ? Kit.Quiet : Kit.Rest, HorizontalAlignment.Center, Look.Strong);
        }

        protected override void Paint() => PaintCoast(this, new Rect2(Vector2.Zero, Size), _picture, "chance", CalledOf(plan), Chosen);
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
        /// <summary>The key that it lies on, or nothing.</summary>
        public Button? Key { get; init; }

        public override void _Ready() => (MouseFilter, TextureFilter, ClipContents) = (MouseFilterEnum.Ignore, TextureFilterEnum.LinearWithMipmaps, true);
        public override void _Process(double delta) => QueueRedraw(); // the commander breathes

        // ---- The ten flags with their names under the picture, in two rows ----

        private const float Gap = 6, Names = 2 * Kit.Small + 8; // a long name has two lines
        private Vector2 Cell => new((Size.X - 4 * Gap) / 5, MathF.Round((Size.X - 4 * Gap) / 5 / 1.7f) + Names);
        private float Foot => Key == null ? Size.Y : Size.Y - 2 * Cell.Y - 2 * Gap;

        private Rect2 FlagAt(int n) => new(new Vector2(n % 5 * (Cell.X + Gap), Foot + Gap + n / 5 * (Cell.Y + Gap)), Cell);

        /// <summary>Where the mouse is on the picture, or nothing: a controller presses the picture itself.</summary>
        public Vector2? Mouse { get; set; }

        /// <summary>The small flag that the mouse is on.</summary>
        public Nation? UnderMouse
        {
            get
            {
                if (Mouse is not { } at) return null;
                if (Language.Rtl) at.X = Size.X - at.X;
                int n = Array.FindIndex([.. Enumerable.Range(0, Nation.All.Length)], n => FlagAt(n).HasPoint(at));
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
            string[][] names = [.. Nation.All.Select(n => Shown(n.Name)).Select(n => Look.Wide(n, Kit.Small, Look.Strong) > Cell.X - 6 ? Tile.InTwo(n, Cell.X - 6) : [n])];
            int letters = names.SelectMany(n => n).Min(l => Menu.Letters(l, Kit.Small, Cell.X - 6, Look.Strong, true));
            Nation? near = UnderMouse;
            for (int n = 0; n < Nation.All.Length; n++)
            {
                Nation one = Nation.All[n];
                Rect2 at = FlagAt(n);
                bool own = one == _nation;
                if (own || one == near) Look.Part(this, at, own ? Tile.Lit : new Color(0.55f, 0.78f, 0.90f, 0.20f), own ? Kit.Chosen : new Color(0.55f, 0.75f, 0.84f, 0.8f), own ? 3 : 1);
                DrawFlag(this, one.Flag, new Rect2(at.Position + new Vector2(4, 4), new Vector2(at.Size.X - 8, at.Size.Y - Names - 4)));
                float middle = at.End.Y - Names / 2 + 1;
                for (int l = 0; l < names[n].Length; l++) Look.Plain(this, new Vector2(at.GetCenter().X, middle + letters * (0.36f + 1.15f * (l - (names[n].Length - 1) * 0.5f))), names[n][l], letters, Kit.Rest, HorizontalAlignment.Center, Look.Strong);
            }
        }

        public void Show(Nation nation)
        {
            _nation = nation;
            _unit = nation.Own != null ? GD.Load<Texture2D>($"res://assets/menu/own-{nation.Id}.webp") : null;
        }

        public override void _Draw()
        {
            if (_nation is not { } nation) return;
            float foot = Foot;
            var box = new Rect2(0, 0, Size.X, foot);
            Look.Turn(this);
            if (_unit != null)
            {
                Vector2 size = _unit.GetSize(), part = box.Size / Math.Max(box.Size.X / size.X, box.Size.Y / size.Y);
                Look.Unmirrored(this, _unit, box, Colors.White, new Rect2((size - part) * new Vector2(0.5f, 0.6f), part));
            }
            Color deep = new(Menu.Dark, 0.92f), clear = new(Menu.Dark, 0);
            DrawPolygon([new(0, foot - 120), new(Size.X, foot - 120), new(Size.X, foot), new(0, foot)], [clear, clear, deep, deep]);
            float high = Math.Min(150, foot * 0.62f), wide = high * 0.86f;
            CommanderFace.Draw(this, nation, new Rect2(Size.X - wide - 10, foot - high - 10, wide, high));
            float room = Size.X - wide - 34;
            DrawFlag(this, nation.Flag, new Rect2(14, foot - 58, 70, 44));
            Look.Plain(this, new Vector2(96, foot - 39), Shown(nation.Name).Caps(), Menu.Letters(Shown(nation.Name).Caps(), Kit.Page, room - 86, Look.Title, true), Kit.Rest, font: Look.Title);
            Look.Plain(this, new Vector2(96, foot - 13), nation.Specialty, Menu.Letters(nation.Specialty, Kit.Small, room - 86, Look.Strong), Kit.Quiet, font: Look.Strong);
            if (Key != null) DrawFlags();
            bool hot = Key?.IsHovered() == true && UnderMouse == null || Key?.HasFocus() == true;
            DrawRect(box, hot ? Kit.Rest : Kit.Corner, false, hot ? 3 : 2);
            Look.Straight(this);
        }
    }
}
