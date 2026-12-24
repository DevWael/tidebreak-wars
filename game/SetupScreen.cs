using Godot;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

/// <summary>
/// The start screen: who plays for which country, on which map and by which rules. Each player has a seat, a panel with
/// his country; today there are two. Every choice is saved at once.
/// </summary>
public sealed partial class SetupScreen : ColorRect
{
    public event Action? Start, Help, Options, SpeedTest, Credits, Quit;

    // Everything must fit when text and panels are at their largest: 1600 x 900 of these units.
    private const int Wide = 1540, SeatWide = 760, FlagWide = 128, FlagHigh = 78;
    private static readonly Color Steel = new("a9bfca"), Panel = new("0d1c26"), Edge = new("2b4353");

    private readonly VBoxContainer _box = new();
    private readonly Dictionary<string, FlagKey> _own = [], _other = [];
    private CountryCard _ownCard = null!, _otherCard = null!;
    private Label _alliance = null!, _about = null!, _kind = null!, _weapons = null!;
    private CheckBox _unlimited = null!;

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
        Color = new Color("050d14");
        SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        var middle = new CenterContainer();
        middle.SetAnchorsPreset(LayoutPreset.FullRect);
        AddChild(middle);
        _box.CustomMinimumSize = new Vector2(Wide, 0);
        _box.AddThemeConstantOverride("separation", 14);
        middle.AddChild(_box);
        AddHead();
        AddSeats();
        AddRules();
        Refresh();
    }

    private void AddHead()
    {
        HBoxContainer head = Row(_box, 12);
        Label title = Main.Words(head, "TIDEBREAK WARS", 50);
        title.AddThemeFontOverride("font", Look.Title);
        Label line = Main.Words(head, "2035. The sea comes, the sea goes, and two unions want the same shore.", 18, new Color("f5b041"));
        line.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        line.HorizontalAlignment = HorizontalAlignment.Center;
        foreach ((string text, Action press) in (ReadOnlySpan<(string, Action)>)[("How to play", () => Help?.Invoke()), ("Settings", () => Options?.Invoke()), ("Speed test", () => SpeedTest?.Invoke()), ("Sound credits", () => Credits?.Invoke()), ("Quit", () => Quit?.Invoke())])
            Small(Main.AddKey(head, text, press));
    }

    private static void Small(Button key, float wide = 0)
    {
        key.CustomMinimumSize = new Vector2(wide, 40);
        key.AddThemeFontSizeOverride("font_size", 17);
    }

    // ---- The seats ----

    private void AddSeats()
    {
        HBoxContainer seats = Row(_box, Wide - 2 * SeatWide);
        _ownCard = AddSeat(seats, "YOU", _own, MatchChoice.SetCountry, false);
        _otherCard = AddSeat(seats, "THE COMPUTER", _other, MatchChoice.SetEnemy, true);
        _alliance = Main.Words(_box, "", 17, Steel);
        _alliance.HorizontalAlignment = HorizontalAlignment.Center;
    }

    private CountryCard AddSeat(HBoxContainer into, string who, Dictionary<string, FlagKey> keys, Action<string> choose, bool enemy)
    {
        VBoxContainer seat = Framed(into, SeatWide);
        HBoxContainer head = Row(seat, 12);
        head.CustomMinimumSize = new Vector2(0, 40);
        Label title = Main.Words(head, who, 26, enemy ? Look.TeamColour[1] : Look.TeamColour[0]);
        title.AddThemeFontOverride("font", Look.Title);
        title.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        if (enemy) Small(keys[MatchChoice.Any] = AddFlag(head, null), 210);
        foreach (Union union in Enum.GetValues<Union>())
        {
            HBoxContainer row = Row(seat, 10);
            Label name = Main.Words(row, union == Union.Nato ? "NATO" : "SOVIET\nUNION", 17, Steel);
            name.AddThemeFontOverride("font", Look.Title);
            name.CustomMinimumSize = new Vector2(56, 0);
            foreach (Nation nation in Nation.All.Where(n => n.Union == union)) keys[nation.Id] = AddFlag(row, nation);
        }
        var card = new CountryCard { CustomMinimumSize = new Vector2(SeatWide - 32, 178) };
        seat.AddChild(card);
        return card;

        FlagKey AddFlag(Container row, Nation? nation)
        {
            var key = new FlagKey(nation) { CustomMinimumSize = new Vector2(FlagWide, FlagHigh + 26), Text = nation == null ? "Any of the other union" : "", TooltipText = nation?.Name ?? "" };
            key.Pressed += () => { Main.Click(); choose(nation?.Id ?? MatchChoice.Any); Refresh(); };
            row.AddChild(key);
            return key;
        }
    }

    /// <summary>The button of a country, for the self-test.</summary>
    public Button KeyOf(string country, bool enemy) => (enemy ? _other : _own)[country];

    // ---- The rules of the match ----

    private void AddRules()
    {
        VBoxContainer panel = Framed(_box, Wide);
        HBoxContainer row = Row(panel, 22);
        AddMap(row);
        VBoxContainer left = Column(row), middle = Column(row), right = Column(row);
        middle.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        Choices(left, "Match", ["With bases", "Vents only"], MatchChoice.Bases ? 0 : 1, n => MatchChoice.SetBases(n == 0));
        Choices(left, "Land", ["Hidden", "Known"], MatchChoice.MapKnown ? 1 : 0, n => MatchChoice.SetMapKnown(n == 1));
        _unlimited = new CheckBox { Text = "Unlimited money", TextureFilter = TextureFilterEnum.LinearWithMipmaps, ButtonPressed = MatchChoice.UnlimitedMoney, FocusMode = FocusModeEnum.None };
        _unlimited.AddThemeFontSizeOverride("font_size", 19);
        // The boxes of the engine cannot be seen on this dark ground.
        foreach ((string state, string fill, string line, float share) in (ReadOnlySpan<(string, string, string, float)>)[("unchecked", "1b303d", "a9bfca", 1), ("checked", "3f915c", "ffffff", 1), ("unchecked_disabled", "1b303d", "a9bfca", 0.4f), ("checked_disabled", "3f915c", "ffffff", 0.4f)])
            _unlimited.AddThemeIconOverride(state, Tick(state.StartsWith("checked"), fill, line, share));
        _unlimited.Toggled += on => { Main.Click(); MatchChoice.SetUnlimitedMoney(on); Refresh(); };
        left.AddChild(_unlimited);
        _kind = Note(left, 300);
        Choices(middle, "Computer", Enum.GetNames<BotLevel>(), (int)MatchChoice.Level, n => MatchChoice.SetLevel((BotLevel)n));
        _about = Note(middle, 460);
        _about.CustomMinimumSize = new Vector2(460, 26);
        // Only what is fair can be chosen: "no nuclear missiles" makes sense when every country has a weapon of its own.
        bool national = Nation.All.All(n => n.Armed);
        MassWeapons[] choices = national ? [MassWeapons.All, MassWeapons.National, MassWeapons.None] : [MassWeapons.All, MassWeapons.None];
        Main.Words(middle, "Weapons of mass destruction", 19);
        Choices(middle, "", national ? ["All", "No nuclear missiles", "None"] : ["Allowed", "None"], Math.Max(0, Array.IndexOf(choices, MatchChoice.Weapons)), n => MatchChoice.SetWeapons(choices[n]));
        _weapons = Note(middle, 460);
        _weapons.CustomMinimumSize = new Vector2(460, 26);
        Button start = Main.AddKey(right, "START", () => Start?.Invoke(), true);
        start.CustomMinimumSize = new Vector2(180, 92);
        start.AddThemeFontSizeOverride("font_size", 38);
        start.AddThemeFontOverride("font", Look.Title);
    }

    // ---- The map ----

    private const int MapWide = 190, MapHigh = 171;
    private readonly TextureRect _map = new() { ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize, StretchMode = TextureRect.StretchModeEnum.Scale, CustomMinimumSize = new Vector2(MapWide, MapHigh), TextureFilter = TextureFilterEnum.LinearWithMipmaps };
    private readonly ImageTexture _mapPicture = new();
    private Label _mapName = null!, _mapAbout = null!, _tide = null!;
    private float _sea = -1;
    private double _tideClock;

    /// <summary>The land from above, with a sea that comes and goes, so that the player sees what he will fight over.</summary>
    private void AddMap(HBoxContainer row)
    {
        var both = new HBoxContainer();
        both.AddThemeConstantOverride("separation", 14);
        row.AddChild(both);
        both.AddChild(_map);
        _map.Texture = _mapPicture;
        _tide = Main.Words(_map, "", 15);
        _tide.AddThemeColorOverride("font_outline_color", new Color(0, 0, 0, 0.8f));
        _tide.AddThemeConstantOverride("outline_size", 6);
        _tide.Position = new Vector2(8, 4);
        VBoxContainer words = Column(both);
        HBoxContainer name = Row(words, 6);
        if (MatchChoice.Maps.Length > 1) Small(Main.AddKey(name, "<", () => NextMap(-1)), 36);
        _mapName = Main.Words(name, "", 22);
        _mapName.AddThemeFontOverride("font", Look.Title);
        _mapName.CustomMinimumSize = new Vector2(110, 0);
        _mapName.HorizontalAlignment = HorizontalAlignment.Center;
        if (MatchChoice.Maps.Length > 1) Small(Main.AddKey(name, ">", () => NextMap(1)), 36);
        _mapAbout = Note(words, 200);
        _mapAbout.CustomMinimumSize = new Vector2(200, 110);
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
        // One tide takes 12 seconds here instead of eight minutes.
        _tideClock = (_tideClock + delta / 12 * Tide.Cycle) % Tide.Cycle;
        float sea = Mathf.Snapped(Tide.Level((int)_tideClock) / 1000f, 0.1f);
        if (Mathf.IsEqualApprox(sea, _sea)) return;
        _sea = sea;
        _tide.Text = $"{Tide.Phase((int)_tideClock)}";
        MapPlan? plan = MatchChoice.Maps.FirstOrDefault(m => m.Title == MatchChoice.Map);
        if (plan != null) _mapPicture.SetImage(MapCard.Paint(plan.Id, sea));
    }

    private static Label Note(Container into, float wide)
    {
        Label note = Main.Words(into, "", 16, Steel);
        note.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        note.CustomMinimumSize = new Vector2(wide, 46);
        note.VerticalAlignment = VerticalAlignment.Top;
        return note;
    }

    /// <summary>A name and the buttons of which one is down.</summary>
    private void Choices(Container into, string name, string[] options, int chosen, Action<int> choose)
    {
        HBoxContainer row = Row(into, 8);
        if (name != "") Main.Words(row, name, 19).CustomMinimumSize = new Vector2(82, 0);
        var group = new ButtonGroup();
        for (int n = 0; n < options.Length; n++)
        {
            int option = n;
            Button key = Main.AddKey(row, options[n], () => { choose(option); Refresh(); });
            Small(key, 94);
            foreach (string state in (ReadOnlySpan<string>)["normal", "hover", "pressed"]) if (key.GetThemeStylebox(state) is StyleBoxFlat style) (style.ContentMarginLeft, style.ContentMarginRight) = (8, 8);
            key.ToggleMode = true;
            key.ButtonGroup = group;
            key.SetPressedNoSignal(n == chosen);
        }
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
        _alliance.Text = enemy == null || enemy.Union != own.Union ? "Union against union" : enemy == own ? "A country against itself: an exercise at home" : "Two countries of one union: an exercise between friends";
        _mapName.Text = MatchChoice.Map;
        _mapAbout.Text = MatchChoice.Maps.FirstOrDefault(m => m.Title == MatchChoice.Map)?.About ?? "";
        _about.Text = (MatchChoice.Bases ? WithBases : ForVents)[(int)MatchChoice.Level];
        _weapons.Text = !MatchChoice.Bases ? "They need a base, so there are none in this kind of match." : MatchChoice.Weapons switch
        {
            MassWeapons.All => "Everybody can build a missile silo, the computer too. Everybody sees it and its countdown.",
            MassWeapons.National => "Only the weapon of each country. Nobody can build a missile silo.",
            _ => "Nobody can build any, the computer included.",
        };
        _unlimited.Disabled = !MatchChoice.Bases;
        _unlimited.TooltipText = MatchChoice.Bases ? "Nobody runs out of brine-fire, the computer included." : "There is no money in this kind of match.";
        _kind.Text = (MatchChoice.Bases ? "Build a base and an army, destroy the enemy's. " + (MatchChoice.UnlimitedMoney ? "Money never runs out, for the computer too." : "20 to 25 minutes.") : "Free units, and vents to hold: 1,000 points win. 8 to 10 minutes. Countries only look different.") +
            (MatchChoice.MapKnown ? " You see the land from the start, but not the enemy." : " You uncover the land with your units.");
    }

    // ---- Building blocks ----

    /// <summary>The box of a choice that is on or off, drawn finely enough for the largest text.</summary>
    private static ImageTexture Tick(bool on, string fill, string line, float share)
    {
        var image = new Image();
        image.LoadSvgFromString(FormattableString.Invariant($"<svg xmlns='http://www.w3.org/2000/svg' width='24' height='24' opacity='{share}'><rect x='2' y='2' width='20' height='20' rx='4' fill='#{fill}' stroke='#{line}' stroke-width='1.6'/>{(on ? $"<path d='M7 12.5l3.6 3.6L17.2 8.4' fill='none' stroke='#{line}' stroke-width='2.6' stroke-linecap='round' stroke-linejoin='round'/>" : "")}</svg>"), 3);
        image.GenerateMipmaps();
        ImageTexture box = ImageTexture.CreateFromImage(image);
        box.SetSizeOverride(new Vector2I(24, 24));
        return box;
    }

    private static HBoxContainer Row(Container into, int gap)
    {
        var row = new HBoxContainer();
        row.AddThemeConstantOverride("separation", gap);
        into.AddChild(row);
        return row;
    }

    private static VBoxContainer Column(Container into)
    {
        var column = new VBoxContainer { SizeFlagsVertical = SizeFlags.ShrinkCenter };
        column.AddThemeConstantOverride("separation", 10);
        into.AddChild(column);
        return column;
    }

    private static VBoxContainer Framed(Container into, float wide)
    {
        var frame = new PanelContainer { CustomMinimumSize = new Vector2(wide, 0) };
        var style = new StyleBoxFlat { BgColor = Panel, BorderColor = Edge, ContentMarginLeft = 16, ContentMarginRight = 16, ContentMarginTop = 12, ContentMarginBottom = 12 };
        style.SetCornerRadiusAll(8);
        style.SetBorderWidthAll(1);
        frame.AddThemeStyleboxOverride("panel", style);
        into.AddChild(frame);
        var inside = new VBoxContainer();
        inside.AddThemeConstantOverride("separation", 10);
        frame.AddChild(inside);
        return inside;
    }

    /// <summary>A button with a flag and the name of the country, or with words for "anybody".</summary>
    private sealed partial class FlagKey(Nation? nation) : Button
    {
        private bool _chosen;
        private Color _mark;

        public override void _Ready()
        {
            FocusMode = FocusModeEnum.None;
            TextureFilter = TextureFilterEnum.LinearWithMipmaps;
            foreach (string state in (ReadOnlySpan<string>)["normal", "hover", "pressed"]) AddThemeStyleboxOverride(state, new StyleBoxEmpty());
        }

        public void Mark(bool chosen, Color colour) { (_chosen, _mark) = (chosen, colour); QueueRedraw(); }

        public override void _Draw()
        {
            bool hot = IsHovered();
            var box = new Rect2(Vector2.Zero, Size);
            Look.Part(this, box, _chosen ? new Color(_mark, 0.24f) : new Color(1, 1, 1, hot ? 0.10f : 0.035f), _chosen ? _mark : new Color(Edge, hot ? 1 : 0.6f), _chosen ? 3 : 1);
            if (nation == null) return;
            DrawFlag(this, nation.Flag, new Rect2(7, 7, Size.X - 14, Size.Y - 34));
            int size = 16;
            while (size > 12 && Look.Wide(nation.Name, size, Look.Strong) > Size.X - 6) size--;
            Look.Plain(this, new Vector2(Size.X / 2, Size.Y - 9), nation.Name, size, _chosen ? Colors.White : Steel, HorizontalAlignment.Center, Look.Strong);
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

    /// <summary>The chosen country: its flag large, and what makes it special.</summary>
    private sealed partial class CountryCard : Control
    {
        private Nation? _nation;
        private bool _gifts, _armed;

        public override void _Ready() => TextureFilter = TextureFilterEnum.LinearWithMipmaps;

        public void Show(Nation? nation, bool gifts, MassWeapons weapons) { (_nation, _gifts, _armed) = (nation, gifts, gifts && weapons != MassWeapons.None && nation?.Armed == true); QueueRedraw(); }

        public override void _Draw()
        {
            DrawRect(new Rect2(0, 0, Size.X, 1), Edge);
            if (_nation is not { } nation)
            {
                Look.Plain(this, new Vector2(0, 44), "Anybody", 30, Look.Ink, font: Look.Title);
                Look.Plain(this, new Vector2(0, 76), "Chance picks a country of the other union.", 18, Steel);
                return;
            }
            DrawFlag(this, nation.Flag, new Rect2(0, 14, 236, 158));
            const float x = 256;
            Look.Plain(this, new Vector2(x, 42), nation.Name, 32, Look.Ink, font: Look.Title);
            Look.Plain(this, new Vector2(x + Look.Wide(nation.Name, 32, Look.Title) + 14, 42), nation.Specialty, 20, Look.Gold, font: Look.Strong);
            Look.Plain(this, new Vector2(x, 68), nation.About, 18, Steel);
            string gift = _gifts ? nation.Gift : "Same units as everybody in this kind of match";
            Line(gift, 96, _gifts ? Look.Good : Steel);
            if (_armed) Line(nation.Weapon, 121, new Color("ff8f70"));
            string[] parts = nation.Shines.Split(". ");
            Look.Plain(this, new Vector2(x, _armed ? 147 : 130), parts[0].TrimEnd('.'), 17, Look.Sea);
            if (parts.Length > 1) Look.Plain(this, new Vector2(x, _armed ? 170 : 156), parts[1].TrimEnd('.'), 17, new Color("ffb27a"));

            // Smaller letters when it is too long.
            void Line(string text, float y, Color colour)
            {
                int letters = 19;
                while (letters > 13 && Look.Wide(text, letters, Look.Strong) > Size.X - x) letters--;
                Look.Plain(this, new Vector2(x, y), text, letters, colour, font: Look.Strong);
            }
        }
    }
}
