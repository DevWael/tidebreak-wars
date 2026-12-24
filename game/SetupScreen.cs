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
    private int FlagHigh => _tight ? 38 : 48;
    private int MapHigh => _tight ? 189 : 243;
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
        _dots.Clear();
        _sea = -1;
        (Control root, VBoxContainer body) = Menu.Screen("ebb", "Match set-up", "Choose your country, the shore and the rules", dark: 0.52f);
        AddChild(root);
        HBoxContainer seats = Menu.Row(body, 18);
        seats.SizeFlagsVertical = SizeFlags.ExpandFill;
        _ownCard = AddSeat(seats, "You", _own, MatchChoice.SetCountry, false);
        _otherCard = AddSeat(seats, "The computer", _other, MatchChoice.SetEnemy, true);
        AddRules(body);
        HBoxContainer foot = Menu.Row(body, 14);
        Menu.Key(foot, "Back", () => Back?.Invoke(), 170, 56, size: 22, icon: "back");
        Menu.Gap(foot);
        _alliance = Menu.Words(foot, "", 18, new Color("d3e2ea"));
        foot.AddChild(new Control { CustomMinimumSize = new Vector2(12, 0) });
        Menu.Key(foot, "START", () => Start?.Invoke(), 330, 64, Menu.Kind.Main, 36);
        Refresh();
    }

    // ---- The seats ----

    private CountryCard AddSeat(HBoxContainer into, string who, Dictionary<string, FlagKey> keys, Action<string> choose, bool enemy)
    {
        VBoxContainer seat = Menu.Panel(into, _tight ? 7 : 9, 700, true, 24, PanelEdge);
        HBoxContainer head = Menu.Row(seat, 10);
        head.CustomMinimumSize = new Vector2(0, 36);
        Menu.Heading(head, who, 28, enemy ? Look.TeamColour[1] : Look.TeamColour[0]);
        Menu.Gap(head);
        if (enemy) keys[MatchChoice.Any] = AddFlag(head, null, new Vector2(232, 36));
        foreach (Union union in Enum.GetValues<Union>())
        {
            HBoxContainer row = Menu.Row(seat, 7);
            Label name = Menu.Tag(row, union == Union.Nato ? "NATO" : "SOVIET\nUNION");
            name.AddThemeConstantOverride("line_spacing", -2);
            name.CustomMinimumSize = new Vector2(58, 0);
            foreach (Nation nation in Nation.All.Where(n => n.Union == union)) keys[nation.Id] = AddFlag(row, nation, new Vector2(110, FlagHigh + 28));
        }
        Menu.Line(seat);
        var card = new CountryCard { CustomMinimumSize = new Vector2(0, _tight ? 168 : 176), SizeFlagsVertical = SizeFlags.ExpandFill };
        seat.AddChild(card);
        if (enemy)
        {
            Menu.Line(seat);
            HBoxContainer level = Menu.Row(seat, 12);
            Menu.Tag(level, "How well\nit plays").AddThemeConstantOverride("line_spacing", -2);
            VBoxContainer right = Menu.Column(level, 4, true);
            Menu.Choice(right, Enum.GetNames<BotLevel>(), (int)MatchChoice.Level, n => { MatchChoice.SetLevel((BotLevel)n); Refresh(); }, high: 36);
            _about = Menu.Words(right, "", 16, Menu.Quiet);
        }
        else
        {
            Menu.Line(seat);
            HBoxContainer kind = Menu.Row(seat, 12);
            Menu.Tag(kind, "Kind of\nmatch").AddThemeConstantOverride("line_spacing", -2);
            VBoxContainer right = Menu.Column(kind, 4, true);
            Menu.Choice(right, ["With bases", "Vents only"], MatchChoice.Bases ? 0 : 1, n => { MatchChoice.SetBases(n == 0); Refresh(); }, high: 36);
            _kind = Menu.Words(right, "", 16, Menu.Quiet);
        }
        return card;

        FlagKey AddFlag(Container row, Nation? nation, Vector2 size)
        {
            var key = new FlagKey(nation) { CustomMinimumSize = size, SizeFlagsHorizontal = nation == null ? SizeFlags.ShrinkEnd : SizeFlags.ExpandFill, Text = nation == null ? "Surprise me" : "", TooltipText = nation?.Name ?? "Chance picks a country of the other union" };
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
        HBoxContainer row = Menu.Row(panel, 24);
        AddMap(row);
        row.AddChild(new ColorRect { Color = new Color(0.55f, 0.75f, 0.84f, 0.22f), CustomMinimumSize = new Vector2(1, 0) });
        VBoxContainer rules = Menu.Column(row, _tight ? 6 : 14, true);
        rules.SizeFlagsVertical = SizeFlags.ShrinkCenter;
        _land = Rule(rules, "The land", ["Hidden", "Known"], MatchChoice.MapKnown ? 1 : 0, n => MatchChoice.SetMapKnown(n == 1));
        // Only what is fair can be chosen: "no nuclear missiles" makes sense when every country has a weapon of its own.
        bool national = Nation.All.All(n => n.Armed);
        MassWeapons[] choices = national ? [MassWeapons.All, MassWeapons.National, MassWeapons.None] : [MassWeapons.All, MassWeapons.None];
        _weapons = Rule(rules, "Weapons of mass\ndestruction", national ? ["All", "No nuclear missiles", "None"] : ["Allowed", "None"], Math.Max(0, Array.IndexOf(choices, MatchChoice.Weapons)), n => MatchChoice.SetWeapons(choices[n]));
    }

    /// <summary>A name, the buttons of which one is down, and a line that explains the choice.</summary>
    private Label Rule(VBoxContainer into, string name, string[] options, int chosen, Action<int> choose)
    {
        HBoxContainer row = Menu.Row(into, 14);
        Label title = Menu.Tag(row, name, Menu.Ink);
        title.AddThemeFontSizeOverride("font_size", 19);
        title.AddThemeConstantOverride("line_spacing", -2);
        title.CustomMinimumSize = new Vector2(138, 0);
        VBoxContainer right = Menu.Column(row, 6, true);
        Menu.Choice(right, options, chosen, n => { choose(n); Refresh(); }, high: _tight ? 36 : 40);
        Label note = Menu.Words(right, "", 17, Menu.Quiet, wrap: 300);
        note.CustomMinimumSize = new Vector2(300, _tight ? 42 : 46);
        return note;
    }

    // ---- The map ----

    private TextureRect _map = null!;
    private readonly ImageTexture _mapPicture = new();
    private readonly List<ColorRect> _dots = [];
    private Label _mapName = null!, _mapAbout = null!, _tide = null!;
    private float _sea = -1;
    private double _tideClock;

    /// <summary>The land from above, with a sea that comes and goes, so that the player sees what he will fight over.</summary>
    private void AddMap(HBoxContainer row)
    {
        _map = new TextureRect { ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize, StretchMode = TextureRect.StretchModeEnum.Scale, CustomMinimumSize = new Vector2(MapHigh * 10 / 9, MapHigh), SizeFlagsVertical = SizeFlags.ShrinkCenter };
        row.AddChild(_map);
        _map.Texture = _mapPicture;
        var edge = new ReferenceRect { EditorOnly = false, BorderColor = new Color("587382"), BorderWidth = 2, MouseFilter = MouseFilterEnum.Ignore };
        edge.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        _map.AddChild(edge);
        _tide = Menu.Words(_map, "", 19, Menu.Ink, Look.Title);
        _tide.AddThemeColorOverride("font_outline_color", new Color(0, 0, 0, 0.85f));
        _tide.AddThemeConstantOverride("outline_size", 8);
        _tide.Position = new Vector2(12, 6);
        VBoxContainer words = Menu.Column(row, 8);
        words.CustomMinimumSize = new Vector2(420, 0);
        words.SizeFlagsVertical = SizeFlags.ShrinkCenter;
        Menu.Tag(words, "The shore");
        HBoxContainer name = Menu.Row(words, 10);
        bool several = MatchChoice.Maps.Length > 1;
        if (several) Menu.Key(name, "", () => NextMap(-1), 44, 44, icon: "left");
        _mapName = Menu.Heading(name, "", 28);
        _mapName.CustomMinimumSize = new Vector2(270, 0);
        _mapName.HorizontalAlignment = HorizontalAlignment.Center;
        if (several) Menu.Key(name, "", () => NextMap(1), 44, 44, icon: "right");
        HBoxContainer dots = Menu.Row(words, 8);
        dots.Alignment = BoxContainer.AlignmentMode.Center;
        foreach (MapPlan _ in MatchChoice.Maps)
        {
            var dot = new ColorRect { CustomMinimumSize = new Vector2(26, 4), MouseFilter = MouseFilterEnum.Ignore };
            dots.AddChild(dot);
            _dots.Add(dot);
        }
        _mapAbout = Menu.Words(words, "", 17, Menu.Quiet, wrap: 420);
        _mapAbout.CustomMinimumSize = new Vector2(420, _tight ? 72 : 96);
    }

    private void NextMap(int step)
    {
        int now = Array.FindIndex(MatchChoice.Maps, m => m.Title == MatchChoice.Map);
        MatchChoice.SetMap(MatchChoice.Maps[(now + step + MatchChoice.Maps.Length) % MatchChoice.Maps.Length].Title);
        _sea = -1;
        Refresh();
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
        foreach ((string id, FlagKey key) in _own) key.Mark(id == MatchChoice.Country, Look.TeamColour[0]);
        foreach ((string id, FlagKey key) in _other) key.Mark(id == MatchChoice.Enemy, Look.TeamColour[1]);
        Nation own = Nation.Find(MatchChoice.Country)!;
        Nation? enemy = Nation.Find(MatchChoice.Enemy);
        _ownCard.Show(own, MatchChoice.Bases, MatchChoice.Weapons);
        _otherCard.Show(enemy, MatchChoice.Bases, MatchChoice.Weapons);
        _alliance.Text = $"{own.Name} against {(enemy == null ? $"a country of {(own.Union == Union.Nato ? "the Soviet Union" : "NATO")}" : enemy == own ? "itself: an exercise at home" : enemy.Union == own.Union ? $"{enemy.Name}: an exercise between friends" : enemy.Name)}";
        _mapName.Text = MatchChoice.Map.ToUpper();
        _mapAbout.Text = MatchChoice.Maps.FirstOrDefault(m => m.Title == MatchChoice.Map)?.About ?? "";
        for (int n = 0; n < _dots.Count; n++) _dots[n].Color = MatchChoice.Maps[n].Title == MatchChoice.Map ? Menu.Sea : new Color(Menu.Quiet, 0.3f);
        _about.Text = (MatchChoice.Bases ? WithBases : ForVents)[(int)MatchChoice.Level];
        _kind.Text = MatchChoice.Bases ? "Build a base and an army, destroy the enemy's. 20 to 25 minutes." : "Free units. Hold vents for points, 1,000 win. 8 to 10 minutes.";
        _land.Text = MatchChoice.MapKnown ? "You see the land from the start, but not the enemy." : "Clouds lie over the land until your units have been there.";
        _weapons.Text = !MatchChoice.Bases ? "They need a base, so there are none in this kind of match." : MatchChoice.Weapons switch
        {
            MassWeapons.All => "Both sides can build a missile silo. Everybody sees it, and its countdown.",
            MassWeapons.National => "Only the weapon of each country. Nobody can build a missile silo.",
            _ => "Nobody can build any, the computer included.",
        };
    }

    // ---- Building blocks ----

    /// <summary>A button with a flag and the name of the country, or with words for "anybody".</summary>
    private sealed partial class FlagKey(Nation? nation) : Button
    {
        private bool _chosen;
        private Color _mark;

        public override void _Ready()
        {
            FocusMode = FocusModeEnum.None;
            MouseDefaultCursorShape = CursorShape.PointingHand;
            AddThemeFontOverride("font", Look.Strong);
            AddThemeFontSizeOverride("font_size", 17);
            foreach (string state in (ReadOnlySpan<string>)["normal", "hover", "pressed"]) AddThemeStyleboxOverride(state, new StyleBoxEmpty());
        }

        public void Mark(bool chosen, Color colour) { (_chosen, _mark) = (chosen, colour); QueueRedraw(); }

        public override void _Draw()
        {
            bool hot = IsHovered();
            var box = new Rect2(Vector2.Zero, Size);
            Look.Part(this, box, _chosen ? new Color(_mark, 0.30f) : new Color(0.55f, 0.78f, 0.90f, hot ? 0.18f : 0.07f), _chosen ? _mark : new Color(0.55f, 0.75f, 0.84f, hot ? 0.8f : 0.22f), _chosen ? 3 : 1);
            if (nation == null) return;
            DrawFlag(this, nation.Flag, new Rect2(6, 6, Size.X - 12, Size.Y - 32));
            int size = 16;
            while (size > 12 && Look.Wide(nation.Name, size, Look.Strong) > Size.X - 6) size--;
            Look.Plain(this, new Vector2(Size.X / 2, Size.Y - 9), nation.Name, size, _chosen ? Colors.White : new Color("c9dae2"), HorizontalAlignment.Center, Look.Strong);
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

    /// <summary>The chosen country: its flag large, and what makes it special, each line with a name.</summary>
    private sealed partial class CountryCard : Control
    {
        private Nation? _nation;
        private bool _gifts, _armed;

        public override void _Ready() => TextureFilter = TextureFilterEnum.LinearWithMipmaps;

        public void Show(Nation? nation, bool gifts, MassWeapons weapons) { (_nation, _gifts, _armed) = (nation, gifts, gifts && weapons != MassWeapons.None && nation?.Armed == true); QueueRedraw(); }

        public override void _Draw()
        {
            const float x = 214;
            float top = Math.Max(0, (Size.Y - 176) / 2);
            if (_nation is not { } nation)
            {
                Look.Part(this, new Rect2(0, top + 12, 192, 128), new Color(0, 0, 0, 0.25f), new Color(0.55f, 0.75f, 0.84f, 0.3f), 1);
                Look.Icon(this, "chance", new Vector2(96, top + 76), 74, new Color(Look.TeamColour[1], 0.9f));
                Look.Plain(this, new Vector2(x, top + 36), "SURPRISE", 32, Look.Ink, font: Look.Title);
                Look.Plain(this, new Vector2(x, top + 64), "Chance picks a country of the other union.", 18, Menu.Quiet);
                Look.Plain(this, new Vector2(x, top + 88), "You learn which one when the match loads.", 18, Menu.Quiet);
                return;
            }
            DrawFlag(this, nation.Flag, new Rect2(0, top + 8, 192, 132));
            Look.Plain(this, new Vector2(x, top + 30), nation.Name.ToUpper(), 32, Look.Ink, font: Look.Title);
            Look.Plain(this, new Vector2(x + Look.Wide(nation.Name.ToUpper(), 32, Look.Title) + 14, top + 30), nation.Specialty, 19, Look.Gold, font: Look.Strong);
            Look.Plain(this, new Vector2(x, top + 54), nation.About, 17, Menu.Quiet);
            string[] parts = nation.Shines.Split(". ");
            float y = top + 80;
            Line("shield", "Strength", _gifts ? nation.Gift : "Same units as everybody in this kind of match");
            if (_gifts && nation.OwnUnit != "") Line("tank", "Own unit", nation.OwnUnit);
            if (_armed) Line("nuclear", "Weapon", nation.Weapon);
            Line("wave", "Likes", parts[0]["Likes ".Length..]);
            if (parts.Length > 1) Line("warning", "Careful", parts[1].TrimEnd('.')["Careful ".Length..]);

            // Smaller letters when it is too long.
            void Line(string icon, string name, string text)
            {
                int letters = 17;
                const float start = x + 104;
                while (letters > 12 && Look.Wide(text, letters) > Size.X - start) letters--;
                Look.Icon(this, icon, new Vector2(x + 9, y - 6), 18, Menu.Sea);
                Look.Plain(this, new Vector2(x + 26, y), name.ToUpper(), 16, Menu.Quiet, font: Look.Title);
                Look.Plain(this, new Vector2(start, y), text[..1].ToUpper() + text[1..], letters, Look.Ink);
                y += 24;
            }
        }
    }
}
