using Godot;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

/// <summary>
/// The match set-up, all of it in one view: the own side at one edge of the screen, the enemies at the other (SetupScreen.Players.cs), and
/// between them the coast with the start places (SetupScreen.Stage.cs). Countries, coasts and rules are each behind one key.
/// Every choice is saved at once.
/// </summary>
public sealed partial class SetupScreen : ChoiceScreen
{
    public event Action? Start, Back;

    private bool _short; // only what most matches need: see Newcomer

    private SlabFoot _foot = null!;
    private Button? _rules;
    private Label? _changed;

    public override void _Ready()
    {
        MatchChoice.Load();
        SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        Build();
        Resized += () => { if (_tight != Menu.Tight) Callable.From(Build).CallDeferred(); else Arrange(); };
    }

    // Again when the window or the size of the text changes so much that everything has to move closer together.
    private void Build()
    {
        string focused = Focused;
        LeaveCoasts();
        foreach (Node old in GetChildren()) { RemoveChild(old); old.QueueFree(); }
        (_window, _leave, _list, _note, _marks) = (null, null, null, "", null);
        _tight = Menu.Tight;
        _short = Newcomer.HasShortSetup;
        _sea = -1;
        var page = new Control { Theme = Menu.Theme, MouseFilter = MouseFilterEnum.Ignore, TextureFilter = TextureFilterEnum.LinearWithMipmaps };
        AddChild(page);
        page.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        AddSides(page);
        AddStage(page);
        _foot = SlabFoot.On(page);
        FillFoot();
        _foot.Begin(T("START"), () => Start?.Invoke()).Name = "Go"; // no text
        Refresh();
        FillPlayers();
        FocusOn(focused);
    }

    // ---- The foot: the way back, the rules, and the kind of match ----

    private void FillFoot()
    {
        foreach (Node old in _foot.Keys.GetChildren()) { _foot.Keys.RemoveChild(old); old.QueueFree(); }
        (_rules, _changed) = (null, null);
        Middle(Menu.Key(_foot.Keys, T("Back"), () => Back?.Invoke(), 170, Kit.High, size: Kit.Text, icon: "back"));
        if (_short) { Middle(Menu.Key(_foot.Keys, T("More"), () => { Newcomer.OpenSetup(); Callable.From(Build).CallDeferred(); }, 170, Kit.High, size: Kit.Text, icon: "plus")).Name = "More"; return; } // no text
        (_rules = Middle(Menu.Key(_foot.Keys, T("Rules"), OpenRules, 170, Kit.High, size: Kit.Text, icon: "gear"))).Name = "Rules"; // no text
        AddKind(_foot.Keys);

        static Button Middle(Button key) { key.SizeFlagsVertical = SizeFlags.ShrinkCenter; return key; }
    }

    private void AddKind(Control row)
    {
        bool plain = MatchChoice.Bases && !MatchChoice.Survival && !MatchChoice.Harbour && !MatchChoice.Isle;
        Kind[] all = [new("KindBases", T("With bases"), plain, () => MatchChoice.SetBases(true)), new("KindHarbour", T("King of the harbour"), MatchChoice.Harbour, MatchChoice.SetHarbour), new("Survival", T("Survival"), MatchChoice.Survival, () => MatchChoice.SetSurvival(true)), // no text
            new("KindIsle", T("The walking island"), MatchChoice.Isle, MatchChoice.SetIsle), new("KindVents", T("Vents only"), !MatchChoice.Bases, () => MatchChoice.SetBases(false))]; // no text
        float wide = Math.Min(_tight ? 300 : 360, all.Max(k => Look.Wide(k.Name, Kit.Text, Look.Strong)) + 56);
        Button field = WordField(row, Kinds, wide, true, all.First(k => k.Now).Name, under => OpenList(under, T("Match"), 1, // no text
            [.. all.Select(k => (k.Id, k.Name, "", true, k.Now, (Action<CanvasItem, Rect2>?)null, (Action)(() => { CloseList(); if (!k.Now) Take(k); })))]), firm: true);
        field.SizeFlagsVertical = SizeFlags.ShrinkCenter;
        field.SetMeta(Lists, all.Select(k => k.Name).ToArray());
        field.SetMeta(Stands, all.First(k => k.Now).Name);

        void Take(Kind kind)
        {
            kind.Take();
            _note = "";
            Callable.From(() => { FillFoot(); Refresh(); FillPlayers(); }).CallDeferred();
        }
    }

    // ---- The countries ----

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
        LeaveCoasts();
        _window?.QueueFree();
        (_window, _leave, _list) = (null, null, null);
        Refresh();
        FillPlayers();
        FocusOn(_opener);
    }

    private void PickOwn()
    {
        _row = "OwnCountry"; // no text
        PickCountry(T("Your country"), false, MatchChoice.Country, id => { MatchChoice.SetCountry(id); Close(); });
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

    // ---- What changes ----

    private void Refresh()
    {
        _shores.RemoveAll(k => !IsInstanceValid(k)); // another window can have taken the place of theirs
        _drawing.RemoveAll(d => !IsInstanceValid(d));
        foreach (ShoreKey key in _shores) key.Mark();
        MarkOwn();
        ShowCoast();
        Ahead.Want(MatchChoice.Map, MatchChoice.Sea, race: !MatchChoice.Bases);
        _marks?.Show();
        ShowChanged();
        Arrange();
        if (_window == null) Reach(this); // a larger map has new buttons, and a colour can be free again
    }

    /// <summary>The window of the countries says what makes each of them special.</summary>
    private protected override Action<string>? Facts(VBoxContainer body, string now)
    {
        HBoxContainer row = Menu.Row(body, 24);
        row.CustomMinimumSize = new Vector2(0, _tight ? 210 : 260); // so that nothing jumps from country to country
        var picture = new OwnPicture { CustomMinimumSize = new Vector2(_tight ? 470 : 540, 0) };
        row.AddChild(picture);
        VBoxContainer facts = Menu.Column(row, 12, true);
        facts.Alignment = BoxContainer.AlignmentMode.Center;
        Show(now);
        return Show;

        void Show(string id)
        {
            foreach (Node old in facts.GetChildren()) { facts.RemoveChild(old); old.QueueFree(); }
            Nation? nation = Nation.Find(id);
            picture.Show(nation);
            if (nation == null) return;
            if (MatchChoice.Bases && MatchChoice.Weapons != MassWeapons.None && nation.Armed) Line("nuclear", T("Weapon"), nation.Weapon); // no text
            Line("wave", T("Strong at"), nation.Strong); // no text
            Line("warning", T("Weak at"), nation.Weak); // no text
        }

        void Line(string icon, string name, string text)
        {
            HBoxContainer line = Menu.Row(facts, 12);
            Menu.Sign(line, icon, 26, Kit.Chosen).SizeFlagsVertical = SizeFlags.ShrinkBegin;
            Label tag = Menu.Tag(line, name, size: Kit.Text);
            (tag.CustomMinimumSize, tag.SizeFlagsVertical) = (new Vector2(110, 0), SizeFlags.ShrinkBegin);
            text = Shown(text);
            Menu.Words(line, text[..1].Caps() + text[1..], Kit.Text, font: Look.Strong, wrap: 300).SizeFlagsHorizontal = SizeFlags.ExpandFill;
        }
    }

    /// <summary>Below the name of the key of the rules stands what is not as usual. What has no room there is counted.</summary>
    private void ShowChanged()
    {
        if (_rules == null) return;
        var all = new List<string>();
        if (MatchChoice.Sea != MatchChoice.UsualSea && !MatchChoice.Isle) all.Add(WordOf(MatchChoice.Sea));
        if (MatchChoice.Weather != WeatherChoice.Sometimes) all.Add(MatchChoice.Weather == WeatherChoice.None ? T("No weather") : T("Weather often"));
        if (MatchChoice.Day != DayChoice.Day) all.Add(DaySign.NameOf(MatchChoice.Day));
        if (MatchChoice.MapKnown) all.Add(T("Map open"));
        if (MatchChoice.Bases)
        {
            if (MatchChoice.UnlimitedMoney) all.Add(T("Unlimited money"));
            if (MatchChoice.Weapons != MassWeapons.All) all.Add(MatchChoice.Weapons == MassWeapons.None ? T("No big weapons") : T("No nuclear missiles"));
            if (!MatchChoice.Boons) all.Add($"{T("Powers")}: {T("Off", "powers")}"); // no text
            if (!MatchChoice.Giants) all.Add($"{T("Giants")}: {T("Off", "powers")}"); // no text
            if (!MatchChoice.Places && MatchChoice.HasPlaces) all.Add($"{T("Places to capture")}: {T("Off", "places")}"); // no text
            if (!MatchChoice.Wild && MatchChoice.HasWild) all.Add($"{T("Wild land")}: {T("Off", "powers")}"); // no text
        }
        float room = _tight ? 250 : 360;
        int said = all.Count;
        while (said > 1 && Look.Wide(Words(), Kit.Small, Look.Strong) > room) said--;
        string words = all.Count == 0 ? "" : Words();
        if (_changed == null)
        {
            _changed = Menu.Words(_rules, "", Kit.Small, Kit.Changed, Look.Strong);
            _changed.HorizontalAlignment = HorizontalAlignment.Center;
            _changed.SetAnchorsAndOffsetsPreset(LayoutPreset.BottomWide);
            (_changed.OffsetTop, _changed.OffsetBottom, _changed.OffsetLeft, _changed.OffsetRight) = (-31, -6, 14, -14);
        }
        (_changed.Text, _changed.Visible) = (words, words != "");
        int size = Menu.Letters(words, Kit.Small, room, Look.Strong, true);
        _changed.AddThemeFontSizeOverride("font_size", size); // no text
        // The name stands in the upper part, so that there is room for the words below.
        foreach (string state in (ReadOnlySpan<string>)["normal", "hover", "pressed", "disabled"]) _rules.GetThemeStylebox(state).ContentMarginBottom = words == "" ? 4 : 28; // no text
        _rules.CustomMinimumSize = new Vector2(Math.Max(170, words == "" ? 0 : Look.Wide(words, size, Look.Strong) + 32), words == "" ? Kit.High : Kit.Tall);

        string Words() => Menu.Facts([.. all.Take(said)]) + (said < all.Count ? $"  +{all.Count - said}" : "");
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
            if (!Bare || hot) Look.Part(this, box, Chosen ? Lit : new Color(0.55f, 0.78f, 0.90f, hot ? 0.20f : Disabled ? 0.04f : 0.08f), Chosen ? Kit.Chosen : new Color(0.55f, 0.75f, 0.84f, hot ? 0.8f : Disabled ? 0.12f : 0.24f), Chosen ? 3 : 1);
            Paint();
            if (Chosen) Tick(this, Size.X);
            Look.Straight(this);
        }

        /// <summary>On a plate only what the mouse is on has a ground of its own.</summary>
        protected virtual bool Bare => Plate != null;
        /// <summary>The row of which it is a part, or nothing.</summary>
        protected IRow? Plate => GetParent() as IRow;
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

        public override void _Ready() => (MouseFilter, TextureFilter, ClipContents) = (MouseFilterEnum.Ignore, TextureFilterEnum.LinearWithMipmaps, true);
        public override void _Process(double delta) => QueueRedraw(); // the commander breathes

        public void Show(Nation? nation)
        {
            _nation = nation;
            _unit = nation?.Own != null ? GD.Load<Texture2D>($"res://assets/menu/own-{nation!.Id}.webp") : null;
        }

        public override void _Draw()
        {
            if (_nation is not { } nation)
            {
                Look.Part(this, new Rect2(Vector2.Zero, Size), new Color(0.55f, 0.78f, 0.90f, 0.05f));
                Look.Icon(this, "chance", Size / 2, Size.Y * 0.4f, new Color(Kit.Quiet, 0.4f)); // no text
                return;
            }
            float foot = Size.Y;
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
            DrawRect(box, Kit.Corner, false, 2);
            Look.Straight(this);
        }
    }
}
