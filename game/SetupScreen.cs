using Godot;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

/// <summary>
/// The match set-up: who plays for which country, on which map and by which rules. Each player has a seat, a panel with
/// his country; today there are two. Every choice is saved at once.
/// </summary>
public sealed partial class SetupScreen : Control
{
    public event Action? Start, Back;

    // Everything must fit when text and panels are at their largest: 1600 x 900 of these units.
    private bool _tight;
    private int FlagHigh => _tight ? 34 : 43;
    private int MapHigh => _tight ? 198 : 240;
    private int PanelEdge => _tight ? 10 : 16;

    private readonly Dictionary<string, FlagKey> _own = [], _other = [];
    private CountryCard _ownCard = null!, _otherCard = null!;
    private Label _alliance = null!, _about = null!, _kind = null!, _land = null!, _weapons = null!;

    // What the computer does better at each level. In a match with bases it has the money, prices and army limit of the player.
    private static readonly string[] WithBases =
    [
        "Builds slowly, with long rests. One factory, small attacks.",
        "Builds steadily, with two factories and four extractors.",
        "Builds without a rest and attacks with larger armies.",
        "Like Hard, with more factories, extractors and scouts.",
    ];
    private static readonly string[] ForVents =
    [
        "Slow, forgets the tide. A tank less in each wave, at most 30 units.",
        "Knows the tide and sends hurt units home. Same units as you.",
        "Quick, looks far ahead and learns your habits. Same units as you.",
        "Like Hard, but one extra unit in each wave, at most 42.",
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
        foreach (Node old in GetChildren()) { RemoveChild(old); old.QueueFree(); }
        _tight = Menu.Tight;
        _own.Clear();
        _other.Clear();
        _shores.Clear();
        _sea = -1;
        (Control root, VBoxContainer body) = Menu.Screen("ebb", "Match set-up", "2035. The Soviet Union never fell, and both unions want the same shore.", dark: 0.52f);
        AddChild(root);
        HBoxContainer seats = Menu.Row(body, 18);
        seats.SizeFlagsVertical = SizeFlags.ExpandFill;
        _ownCard = AddSeat(seats, "You", _own, MatchChoice.SetCountry, false);
        _otherCard = AddSeat(seats, "The computer", _other, MatchChoice.SetEnemy, true);
        AddRules(body);
        HBoxContainer foot = Menu.Row(body, 14);
        Menu.Key(foot, "Back", () => Back?.Invoke(), 170, 56, size: 22, icon: "back");
        Menu.Gap(foot);
        _alliance = Menu.Words(foot, "", 20, Menu.Ink, Look.Strong);
        foot.AddChild(new Control { CustomMinimumSize = new Vector2(12, 0) });
        Menu.Key(foot, "START", () => Start?.Invoke(), 330, 64, Menu.Kind.Main, 36);
        Refresh();
    }

    // ---- The seats ----

    private CountryCard AddSeat(HBoxContainer into, string who, Dictionary<string, FlagKey> keys, Action<string> choose, bool enemy)
    {
        VBoxContainer seat = Menu.Panel(into, _tight ? 6 : 10, 700, true, 24, PanelEdge);
        HBoxContainer head = Menu.Row(seat, 14);
        Menu.Heading(head, who, 28, enemy ? Look.TeamColour[1] : Look.TeamColour[0]);
        Label rule = Menu.Words(head, enemy ? "Any country can be your opponent, also one of your own union" : "Every country has its own bonus, unit and weapon", 17, new Color("bccfd8"));
        rule.SizeFlagsVertical = SizeFlags.ShrinkCenter;
        HBoxContainer grid = Menu.Row(seat, 7);
        VBoxContainer rows = Menu.Column(grid, _tight ? 6 : 8, true);
        foreach (Union union in Enum.GetValues<Union>())
        {
            VBoxContainer part = Menu.Column(rows, 1);
            Menu.Named(part, Nation.NameOf(union), enemy ? "" : union == Union.Nato ? "Fewer and better: aircraft, sensors, shields" : "More and tougher: armour, rockets, fortresses", new Color("c3d5de"));
            HBoxContainer row = Menu.Row(part, 7);
            foreach (Nation nation in Nation.All.Where(n => n.Union == union)) keys[nation.Id] = AddFlag(row, nation, new Vector2(96, FlagHigh + 28));
        }
        if (enemy)
        {
            VBoxContainer last = Menu.Column(grid, 1);
            last.AddChild(new Control { CustomMinimumSize = new Vector2(0, 26), MouseFilter = MouseFilterEnum.Ignore });
            FlagKey any = keys[MatchChoice.Any] = AddFlag(last, null, new Vector2(116, 0));
            any.SizeFlagsVertical = SizeFlags.ExpandFill;
        }
        Menu.Line(seat);
        var card = new CountryCard { CustomMinimumSize = new Vector2(0, _tight ? 146 : 160), SizeFlagsVertical = SizeFlags.ExpandFill };
        seat.AddChild(card);
        if (enemy)
        {
            Menu.Line(seat);
            VBoxContainer level = Menu.Column(seat, 4);
            _about = Menu.Named(level, "How well it plays");
            Menu.Choice(level, Enum.GetNames<BotLevel>(), (int)MatchChoice.Level, n => { MatchChoice.SetLevel((BotLevel)n); Refresh(); }, high: _tight ? 36 : 40);
        }
        return card;

        FlagKey AddFlag(Container row, Nation? nation, Vector2 size)
        {
            var key = new FlagKey(nation) { CustomMinimumSize = size, SizeFlagsHorizontal = SizeFlags.ExpandFill, TooltipText = nation?.Name ?? "Chance picks a country of the other union" };
            key.Pressed += () => { Main.Click(); choose(nation?.Id ?? MatchChoice.Any); Refresh(); };
            row.AddChild(key);
            return key;
        }
    }

    /// <summary>The button of a country, for the self-test.</summary>
    public Button KeyOf(string country, bool enemy) => (enemy ? _other : _own)[country];

    // ---- The shore and the rules of the match ----

    private void AddRules(VBoxContainer into)
    {
        VBoxContainer panel = Menu.Panel(into, 0, 0, false, 20, PanelEdge);
        HBoxContainer row = Menu.Row(panel, 22);
        AddMap(row);
        row.AddChild(new ColorRect { Color = new Color(0.55f, 0.75f, 0.84f, 0.22f), CustomMinimumSize = new Vector2(1, 0) });
        VBoxContainer rules = Menu.Column(row, _tight ? 5 : 13, true);
        rules.SizeFlagsVertical = SizeFlags.ShrinkCenter;
        _kind = Rule(rules, "Kind of match", ["With bases", "Vents only"], MatchChoice.Bases ? 0 : 1, n => { MatchChoice.SetBases(n == 0); _marks.QueueRedraw(); });
        _land = Rule(rules, "The land", ["Hidden", "Known"], MatchChoice.MapKnown ? 1 : 0, n => MatchChoice.SetMapKnown(n == 1));
        // Only what is fair can be chosen: "no nuclear missiles" makes sense when every country has a weapon of its own.
        bool national = Nation.All.All(n => n.Armed);
        MassWeapons[] choices = national ? [MassWeapons.All, MassWeapons.National, MassWeapons.None] : [MassWeapons.All, MassWeapons.None];
        _weapons = Rule(rules, "Weapons of mass destruction", national ? ["All", "No nuclear missiles", "None"] : ["Allowed", "None"], Math.Max(0, Array.IndexOf(choices, MatchChoice.Weapons)), n => MatchChoice.SetWeapons(choices[n]));
    }

    /// <summary>A name with a line that explains the choice, and below them the buttons of which one is down.</summary>
    private Label Rule(VBoxContainer into, string name, string[] options, int chosen, Action<int> choose)
    {
        VBoxContainer part = Menu.Column(into, 4);
        Label note = Menu.Named(part, name);
        Menu.Choice(part, options, chosen, n => { choose(n); Refresh(); }, high: _tight ? 33 : 38);
        return note;
    }

    // ---- The map ----

    private TextureRect _map = null!;
    private MapMarks _marks = null!;
    private readonly ImageTexture _mapPicture = new();
    private readonly List<ShoreKey> _shores = [];
    private Label _mapName = null!, _mapAbout = null!, _tide = null!;
    private float _sea = -1;
    private double _tideClock;

    /// <summary>The chosen shore large, with a sea that comes and goes, and all shores small beside it.</summary>
    private void AddMap(HBoxContainer row)
    {
        _map = new TextureRect { ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize, StretchMode = TextureRect.StretchModeEnum.Scale, CustomMinimumSize = new Vector2(MapHigh * 10 / 9, MapHigh), SizeFlagsVertical = SizeFlags.ShrinkCenter };
        row.AddChild(_map);
        _map.Texture = _mapPicture;
        _map.AddChild(_marks = new MapMarks());
        var edge = new ReferenceRect { EditorOnly = false, BorderColor = new Color("8c7440"), BorderWidth = 2, MouseFilter = MouseFilterEnum.Ignore };
        edge.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        _map.AddChild(edge);
        _tide = Menu.Words(_map, "", 20, Menu.Ink, Look.Title);
        _tide.AddThemeColorOverride("font_outline_color", new Color(0, 0, 0, 0.85f));
        _tide.AddThemeConstantOverride("outline_size", 8);
        _tide.Position = new Vector2(12, 4);
        VBoxContainer words = Menu.Column(row, _tight ? 2 : 6);
        words.CustomMinimumSize = new Vector2(500, 0);
        _mapName = Menu.Heading(words, "", 28);
        _mapAbout = Menu.Words(words, "", 17, new Color("bccfd8"), wrap: 500);
        _mapAbout.SizeFlagsVertical = SizeFlags.ExpandFill;
        HBoxContainer shores = Menu.Row(words, 6);
        foreach (MapPlan plan in MatchChoice.Maps)
        {
            var key = new ShoreKey(plan) { CustomMinimumSize = new Vector2(0, _tight ? 80 : 98), SizeFlagsHorizontal = SizeFlags.ExpandFill, TooltipText = plan.Title };
            key.Pressed += () => { Main.Click(); MatchChoice.SetMap(plan.Title); _sea = -1; Refresh(); };
            shores.AddChild(key);
            _shores.Add(key);
        }
    }

    public override void _Process(double delta)
    {
        // One tide takes 12 seconds here instead of five minutes.
        _tideClock = (_tideClock + delta / 12 * Tide.Cycle) % Tide.Cycle;
        float sea = Mathf.Snapped(Tide.Level((int)_tideClock) / 1000f, 0.1f);
        if (Mathf.IsEqualApprox(sea, _sea)) return;
        _sea = sea;
        _tide.Text = $"{Tide.Phase((int)_tideClock)}".ToUpper();
        MapPlan? plan = MatchChoice.Maps.FirstOrDefault(m => m.Title == MatchChoice.Map);
        if (plan != null) _mapPicture.SetImage(MapCard.Paint(plan.Id, sea));
    }

    // ---- What changes ----

    private void Refresh()
    {
        foreach ((string id, FlagKey key) in _own) key.Mark(id == MatchChoice.Country);
        foreach ((string id, FlagKey key) in _other) key.Mark(id == MatchChoice.Enemy);
        foreach (ShoreKey key in _shores) key.Mark();
        Nation own = Nation.Find(MatchChoice.Country)!;
        Nation? enemy = Nation.Find(MatchChoice.Enemy);
        _ownCard.Show(own, MatchChoice.Bases, MatchChoice.Weapons);
        _otherCard.Show(enemy, MatchChoice.Bases, MatchChoice.Weapons);
        _alliance.Text = $"{own.Name} against {(enemy == null ? $"a country of {(own.Union == Union.Nato ? "the Soviet Union" : "NATO")}" : enemy == own ? "itself: an exercise at home" : enemy.Union == own.Union ? $"{enemy.Name}: an exercise between friends" : enemy.Name)}";
        _mapName.Text = MatchChoice.Map.ToUpper();
        _mapAbout.Text = MatchChoice.Maps.FirstOrDefault(m => m.Title == MatchChoice.Map)?.About ?? "";
        _marks.QueueRedraw();
        _about.Text = (MatchChoice.Bases ? WithBases : ForVents)[(int)MatchChoice.Level];
        _kind.Text = MatchChoice.Bases ? "Build a base, destroy the enemy's. 20 to 25 minutes." : "Free units. Hold vents, 1,000 points win. 8 to 10 minutes.";
        _land.Text = MatchChoice.MapKnown ? "You see the land from the start, but not the enemy." : "Clouds cover what your units have not seen.";
        _weapons.Text = !MatchChoice.Bases ? "They need a base: none in this kind of match." : MatchChoice.Weapons switch
        {
            MassWeapons.All => "Also nuclear missiles, from a silo that all see.",
            MassWeapons.National => "Only each country's own weapon. No silos.",
            _ => "Nobody can build any.",
        };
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
            bool hot = IsHovered();
            var box = new Rect2(Vector2.Zero, Size);
            Look.Part(this, box, Chosen ? new Color("1f5f86") : new Color(0.55f, 0.78f, 0.90f, hot ? 0.20f : 0.08f), Chosen ? Menu.Sea : new Color(0.55f, 0.75f, 0.84f, hot ? 0.8f : 0.24f), Chosen ? 3 : 1);
            Paint();
            if (!Chosen) return;
            var corner = new Vector2(Size.X - 13, 13);
            DrawCircle(corner, 11, Menu.Dark, true, -1, true);
            DrawCircle(corner, 9.5f, Menu.Sea, true, -1, true);
            Look.Icon(this, "check", corner, 14, Menu.Dark);
        }

        protected abstract void Paint();

        protected void Title(string name)
        {
            int size = 17;
            while (size > 13 && Look.Wide(name, size, Look.Strong) > Size.X - 6) size--;
            Look.Plain(this, new Vector2(Size.X / 2, Size.Y - 8), name, size, Chosen ? Colors.White : new Color("d3e2ea"), HorizontalAlignment.Center, Look.Strong);
        }
    }

    /// <summary>A flag and the name of the country, or a die for "anybody".</summary>
    private sealed partial class FlagKey(Nation? nation) : Tile
    {
        public void Mark(bool chosen) { Chosen = chosen; QueueRedraw(); }

        protected override void Paint()
        {
            if (nation == null) Look.Icon(this, "chance", new Vector2(Size.X / 2, Size.Y / 2 - 12), 62, Chosen ? Colors.White : new Color("c3d5de"));
            else DrawFlag(this, nation.Flag, new Rect2(6, 7, Size.X - 12, Size.Y - 33));
            Title(nation?.Name ?? "Surprise me");
        }
    }

    /// <summary>A shore, small and at half tide, with its name.</summary>
    private sealed partial class ShoreKey(MapPlan plan) : Tile
    {
        private readonly Texture2D _picture = ImageTexture.CreateFromImage(MapCard.Paint(plan.Id, 1.2f));

        public void Mark() { Chosen = plan.Title == MatchChoice.Map; QueueRedraw(); }

        protected override void Paint()
        {
            var room = new Rect2(5, 5, Size.X - 10, Size.Y - 31);
            Vector2 size = _picture.GetSize();
            float high = size.X * room.Size.Y / room.Size.X;
            DrawTextureRectRegion(_picture, room, new Rect2(0, (size.Y - high) / 2, size.X, high));
            Title(plan.Title.Replace("Strait of ", "").Replace("Bay of the ", "The "));
        }
    }

    /// <summary>Where both sides start and where the vents are.</summary>
    private sealed partial class MapMarks : Control
    {
        public override void _Ready() { MouseFilter = MouseFilterEnum.Ignore; SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect); }

        public override void _Draw()
        {
            if (MatchChoice.Maps.FirstOrDefault(m => m.Title == MatchChoice.Map) is not { } plan) return;
            Vector2 On(int[] place) => new Vector2(place[0] / (float)(Map.Width * Map.CellSize), place[1] / (float)(Map.Height * Map.CellSize)) * Size;
            // In a match for the vents their places are new each time.
            if (MatchChoice.Bases)
                foreach (int[] place in plan.Vents.SelectMany(v => v.Places).SelectMany(p => p))
                {
                    DrawCircle(On(place), 7, new Color(Menu.Dark, 0.85f), true, -1, true);
                    DrawCircle(On(place), 4.5f, Menu.Gold, true, -1, true);
                }
            for (int side = 0; side < 2; side++)
            {
                Vector2 at = On(plan.Starts[side].Land);
                DrawCircle(at, 14, Menu.Dark, true, -1, true);
                DrawCircle(at, 12, Look.TeamColour[side], true, -1, true);
                Look.Icon(this, side == 0 ? "home" : "attack", at, 17, Menu.Dark);
            }
            string key = MatchChoice.Bases ? "Possible vents" : "Vents: new places each time";
            float wide = Look.Wide(key, 15, Look.Strong) + (MatchChoice.Bases ? 34 : 18);
            DrawRect(new Rect2(3, Size.Y - 27, wide, 24), new Color(Menu.Dark, 0.78f));
            if (MatchChoice.Bases) DrawCircle(new Vector2(15, Size.Y - 15), 4.5f, Menu.Gold, true, -1, true);
            Look.Plain(this, new Vector2(MatchChoice.Bases ? 26 : 11, Size.Y - 10), key, 15, Menu.Ink, font: Look.Strong);
        }
    }

    /// <summary>Draws a flag as large as fits, in its own proportions, with a thin edge so that white and black stripes end somewhere.</summary>
    public static void DrawFlag(CanvasItem on, Texture2D flag, Rect2 room)
    {
        Vector2 size = flag.GetSize();
        size *= Math.Min(room.Size.X / size.X, room.Size.Y / size.Y);
        var place = new Rect2(room.GetCenter() - size / 2, size);
        on.DrawTextureRect(flag, place, false);
        on.DrawRect(place, new Color(0, 0, 0, 0.55f), false, 1);
    }

    /// <summary>The chosen country: its own unit as a picture, its flag, and what makes it special, each line with a name.</summary>
    private sealed partial class CountryCard : Control
    {
        private Nation? _nation;
        private bool _gifts, _armed;
        private TextureRect _photo = null!;

        public override void _Ready()
        {
            TextureFilter = TextureFilterEnum.LinearWithMipmaps;
            _photo = Menu.Unit(this, null);
            _photo.Visible = false;
            Resized += Place;
        }

        public void Show(Nation? nation, bool gifts, MassWeapons weapons)
        {
            (_nation, _gifts, _armed) = (nation, gifts, gifts && weapons != MassWeapons.None && nation?.Armed == true);
            _photo.Texture = nation == null ? null : Picture(nation);
            Place();
            QueueRedraw();
        }

        private float High => Math.Min(Size.Y - 4, 236);
        private float Photo => Math.Min(High * 1.2f, 270);
        private Texture2D? Picture(Nation nation) => _gifts && nation.Own is { } unit ? Look.Portrait(unit) : null;

        private void Place()
        {
            _photo.Visible = _photo.Texture != null;
            (_photo.Position, _photo.Size) = (new Vector2(2, (Size.Y - High) / 2 + 2), new Vector2(Photo - 4, High - 4));
        }

        public override void _Draw()
        {
            float x = Photo + 20;
            float top = (Size.Y - High) / 2;
            var frame = new Rect2(0, top, Photo, High);
            Look.Part(this, frame, new Color(0, 0, 0, 0.35f), new Color(Look.Brass, 0.7f), 2);
            if (_nation is not { } nation)
            {
                Look.Icon(this, "chance", frame.GetCenter(), 88, new Color("c3d5de"));
                Look.Plain(this, new Vector2(x, top + 30), "SURPRISE", 32, Look.Ink, font: Look.Title);
                Look.Plain(this, new Vector2(x, top + 56), "Chance picks one of these five from the other union.", 18, new Color("c9dae2"));
                Look.Plain(this, new Vector2(x, top + 80), "You learn which one when the match loads.", 18, new Color("c9dae2"));
                Union other = Nation.Find(MatchChoice.Country)!.Union == Union.Nato ? Union.Soviet : Union.Nato;
                float each = Math.Min(84, (Size.X - x) / 5);
                int place = 0;
                foreach (Nation one in Nation.All.Where(n => n.Union == other)) DrawFlag(this, one.Flag, new Rect2(x + each * place++, top + High - 58, each - 10, 48));
                return;
            }
            if (!_photo.Visible) DrawFlag(this, nation.Flag, frame.Grow(-10));
            else DrawFlag(this, nation.Flag, new Rect2(x, top, 58, 36));
            float name = _photo.Visible ? x + 70 : x;
            Look.Plain(this, new Vector2(name, top + 30), nation.Name.ToUpper(), 32, Look.Ink, font: Look.Title);
            Look.Plain(this, new Vector2(name + Look.Wide(nation.Name.ToUpper(), 32, Look.Title) + 14, top + 30), nation.Specialty, 19, Look.Gold, font: Look.Strong);
            string[] parts = nation.Shines.Split(". ");
            int lines = 2 + (_gifts && nation.OwnUnit != "" ? 1 : 0) + (_armed ? 1 : 0) + (parts.Length > 1 ? 1 : 0);
            float step = Math.Min(30, (High - 46) / lines), y = top + 46 + step * 0.72f;
            Line("shield", "Strength", _gifts ? nation.Gift : "Same units as everybody in this kind of match");
            if (_gifts && nation.OwnUnit != "") Line("tank", "Own unit", nation.OwnUnit);
            if (_armed) Line("nuclear", "Weapon", nation.Weapon);
            Line("wave", "Likes", parts[0]["Likes ".Length..]);
            if (parts.Length > 1) Line("warning", "Careful", parts[1].TrimEnd('.')["Careful ".Length..]);

            // Smaller letters when it is too long.
            void Line(string icon, string name, string text)
            {
                int letters = 19;
                float start = x + 106;
                while (letters > 14 && Look.Wide(text, letters) > Size.X - start) letters--;
                Look.Icon(this, icon, new Vector2(x + 9, y - 6), 19, Menu.Sea);
                Look.Plain(this, new Vector2(x + 26, y), name.ToUpper(), 18, new Color("c3d5de"), font: Look.Title);
                Look.Plain(this, new Vector2(start, y), text[..1].ToUpper() + text[1..], letters, Look.Ink);
                y += step;
            }
        }
    }
}
