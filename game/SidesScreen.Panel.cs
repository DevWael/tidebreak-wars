using Godot;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

// One who plays, opened: a press on his band shows all that can be chosen for him in one panel beside it. Each choice is one press, and the panel stays until somebody presses elsewhere.
public abstract partial class SidesScreen
{
    private protected string _about = ""; // the band whose panel is open

    private protected readonly record struct Choice(string Id, string Name, bool Now, Action Take);

    /// <summary>What can be chosen for one of them. What is not there cannot be chosen.</summary>
    private protected sealed record About
    {
        /// <summary>The country, whether chance may pick it, and what a press does.</summary>
        public (string Now, bool Chance, Action<string> Take)? Country { get; init; }
        /// <summary>His own: with its army large above the flags.</summary>
        public bool Facts { get; init; }
        /// <summary>Whether somebody else has a country, so that he cannot take it: nobody fights himself.</summary>
        public Predicate<string>? Has { get; init; }
        public Choice[] Levels { get; init; } = [];
        public (int? Now, bool Random, Func<int, (string Who, bool On)> Has, Action<int?> Take)? Colour { get; init; }
        public (int? Now, Func<int, (string Who, bool On, int? Colour)> Has, Action<int?> Take)? Place { get; init; }
        public Choice[] Sides { get; init; } = [];
        /// <summary>More income for a person, so that friends of unequal skill have a fair match.</summary>
        public Choice[] Extra { get; init; } = [];
        public (string Name, Action Do)? Away { get; init; }
    }

    /// <summary>For the band of this name, or nothing when there is nothing to choose.</summary>
    private protected abstract About? AboutOf(string band);

    private protected void Press(string band)
    {
        (_about, _stood) = (_about == band ? "" : band, null);
        ShowPanel();
        Reach((Control?)_panel ?? this);
        if (_byKeys && _panel == null) FocusOn(band);
    }

    /// <returns>Whether one was open.</returns>
    private protected bool Shut()
    {
        if (_about == "") return false;
        Press(_about);
        return true;
    }

    private protected override bool LeaveField() => _head is { } head && IsInstanceValid(head) && head.LeaveField() || Shut();

    private (Vector2 At, Vector2 Page, Vector2 Size)? _stood; // where the open panel stands

    /// <summary>The panel as it has to be now: open, anew, or gone.</summary>
    private void ShowPanel()
    {
        string focused = _panel != null ? Focused : "";
        if (_panel != null) { RemoveChild(_panel); _panel.QueueFree(); _panel = null; }
        Band? band = _about == "" ? null : FindChildren(_about, "Button", true, false).OfType<Band>().FirstOrDefault(); // no text
        About? about = band == null || band.Disabled ? null : AboutOf(_about);
        if (about == null) _about = "";
        foreach (Band one in FindChildren("*", "Button", true, false).OfType<Band>()) one.Open = one == band && about != null; // no text
        if (band == null || about == null) return;

        // A press beside it closes it, and counts for what it meets.
        AddChild(_panel = new Control { Theme = Menu.Theme, MouseFilter = MouseFilterEnum.Stop });
        _panel.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        _panel.GuiInput += input => { if (input is InputEventMouseButton { Pressed: true } press) Callable.From(() => Elsewhere(press.GlobalPosition)).CallDeferred(); };
        if (about.Facts && about.Country is { } own) { ShowHall(about, own, focused); return; }
        // The frame lets a little through, and below it are words.
        var ground = new PanelContainer();
        ground.AddThemeStyleboxOverride("panel", new StyleBoxFlat { BgColor = Menu.Dark }); // no text
        _panel.AddChild(ground);
        var frame = new PanelContainer();
        frame.AddThemeStyleboxOverride("panel", Menu.Frame(20, 16)); // no text
        ground.AddChild(frame);
        VBoxContainer body = Menu.Column(frame, _tight ? 8 : 12);
        Rect2 of = new(band.GlobalPosition - GlobalPosition, band.Size);
        bool left = of.GetCenter().X < Size.X / 2;
        float inner = Room + 12, wide = _tight ? 560 : 640;
        body.CustomMinimumSize = new Vector2(wide, 0);
        if (about.Country is { } country) AddCountries(body, country, about.Has, wide);
        if (about.Levels.Length > 0) AddChoices(body, T("Level"), about.Levels, about.Levels.Length > 4 ? 3 : 4, wide);
        AddDiscs(about, body, body);
        if (about.Sides.Length > 0) AddChoices(body, T("Team"), about.Sides, about.Sides.Length > 4 ? 4 : about.Sides.Length == 3 ? 3 : 2, wide);
        if (about.Extra.Length > 0) AddChoices(body, T("More money"), about.Extra, about.Extra.Length, wide);
        if (about.Away is { } away)
        {
            Button key = Menu.Key(body, away.Name, () => { away.Do(); }, 0, Kit.Low, Menu.Kind.Danger, Kit.Small, "lost");
            (key.Name, key.SizeFlagsHorizontal) = ("Away", SizeFlags.ShrinkEnd); // no text
        }

        // Beside the band, over the coast.
        Vector2 size = ground.GetCombinedMinimumSize();
        ground.Size = size; // first: from right to left it would grow to the other side
        ground.Position = new Vector2(left ? inner : Size.X - inner - size.X, Math.Clamp(of.GetCenter().Y - size.Y / 2, 12, Math.Max(12, FootTop - size.Y - 8)));
        // After a choice the page is built anew and the band has no place yet: the panel stays where it was, or the next flag is no longer under the mouse.
        if (_stood is var (at, page, big) && page == Size && big == size) ground.Position = at;
        _stood = (ground.Position, Size, size);
        Reach(_panel);
        if (_byKeys) FocusOn(focused != "" ? focused : _panel.FindChildren("*", "Button", true, false).OfType<Button>().FirstOrDefault(b => b.FocusMode == FocusModeEnum.All)?.Name ?? ""); // no text
    }

    /// <summary>His colour and his place: each has a disc of one size. Under the mouse stands its name, and who has it.</summary>
    private void AddDiscs(About about, VBoxContainer first, VBoxContainer second)
    {
        if (about.Colour is { } colour)
        {
            Action<int?, string> say = Discs(first, colour.Now, colour.Random ? "PickRandom" : "", n => $"Pick{n}", Sides.Colours, c => T($"Colour: {(c is { } n ? Sides.ColourNames[n] : T("Random"))}"), // no text
                colour.Has, (n, on, room) => PaintDisc(on, room, n, null, most: 20), colour.Take);
            say(colour.Now, "");
        }
        if (about.Place is { } place)
        {
            string Called(int? p) => p is { } n ? T($"Place {n + 1}") : $"{T("Start place")}: {T("Random", "place")}"; // no text
            Action<int?, string> say = Discs(second, place.Now, "SpotRandom", n => $"Spot{n + 1}", MapFile.PlacesOf(MapNow), Called, p => (place.Has(p).Who, place.Has(p).On), // no text
                (n, on, room) => PaintDisc(on, room, n is not { } p ? about.Colour?.Now : place.Now == p ? about.Colour?.Now : place.Has(p).Colour, n, most: 20, chance: true), place.Take);
            say(place.Now, "");
        }
    }

    /// <summary>The own country in place of the coast: its army as large as the page allows, everything that only it has, and all ten, a row for each union. The mouse on one is enough to see its army.</summary>
    private void ShowHall(About about, (string Now, bool Chance, Action<string> Take) country, string focused)
    {
        var all = new PanelContainer { Name = "HallPage", MouseFilter = MouseFilterEnum.Stop }; // no text
        all.AddThemeStyleboxOverride("panel", new StyleBoxFlat { BgColor = new Color("08141c") }); // no text
        _panel!.AddChild(all);
        VBoxContainer page = Menu.Column(all, _tight ? 6 : 10);
        (all.Size, all.Position) = (StageSize, new Vector2(Game.Language.Rtl ? 0 : Room, 0));
        float wide = StageSize.X - 2 * Edge;
        _other.Clear();
        bool armed = Frame is { Mode: MatchMode.Bases, Weapons: not MassWeapons.None };
        var hall = new CountryHall { Name = "Hall", SizeFlagsVertical = SizeFlags.ExpandFill }; // no text
        page.AddChild(hall);
        var edges = new MarginContainer { MouseFilter = MouseFilterEnum.Ignore };
        foreach (string side in (ReadOnlySpan<string>)["left", "right"]) edges.AddThemeConstantOverride("margin_" + side, (int)Edge); // no text
        edges.AddThemeConstantOverride("margin_bottom", _tight ? 8 : 16); // no text
        page.AddChild(edges);
        VBoxContainer body = Menu.Column(edges, _tight ? 6 : 10);
        var own = new OwnThings { Name = "OwnThings", CustomMinimumSize = new Vector2(wide, _tight ? 100 : 124) }; // no text
        body.AddChild(own);
        foreach (Union union in Enum.GetValues<Union>())
        {
            VBoxContainer part = Menu.Column(body, 2);
            Menu.Tag(part, Nation.NameOf(union), Kit.Quiet);
            HBoxContainer flags = Menu.Row(part, 8);
            foreach (Nation nation in Nation.All.Where(n => n.Union == union))
            {
                var key = _other[nation.Id] = new SetupScreen.FlagKey(nation, true) { Name = $"Flag-{nation.Id}", Army = true, CustomMinimumSize = new Vector2(0, _tight ? 84 : 104), SizeFlagsHorizontal = SizeFlags.ExpandFill }; // no text
                key.Pressed += () => { Main.Click(); country.Take(nation.Id); };
                key.Mark(nation.Id == country.Now);
                key.MouseEntered += () => Show(nation.Id);
                key.FocusEntered += () => Show(nation.Id);
                key.MouseExited += () => Show(country.Now);
                flags.AddChild(key);
            }
        }
        if (about.Colour != null || about.Place != null)
        {
            HBoxContainer pair = Menu.Row(body, 32);
            VBoxContainer Half() { VBoxContainer half = Menu.Column(pair, 4); half.SizeFlagsHorizontal = SizeFlags.ExpandFill; return half; }
            AddDiscs(about, Half(), about.Place != null ? Half() : null!);
        }
        Show(country.Now);
        Reach(_panel);
        if (_byKeys) FocusOn(focused != "" ? focused : $"Flag-{country.Now}"); // no text

        void Show(string id)
        {
            if (Nation.Find(id) is not { } nation) return;
            hall.Show(nation);
            own.Show(nation, armed && nation.Armed);
        }
    }

    private void Elsewhere(Vector2 at)
    {
        string was = _about;
        if (was == "") return; // the second half of a double click: it is shut already
        Shut();
        PassOn(this, at, FindChild(was, true, false)); // no text
    }

    private static Label Says(VBoxContainer body, string words)
    {
        Label line = Menu.Words(body, words, Kit.Text, Kit.Rest, Look.Strong);
        line.ClipText = true;
        return line;
    }

    // ---- Its parts ----

    /// <summary>Ten flags, a row for each union, and chance at their end. The name of the one that is meant stands above them.</summary>
    private void AddCountries(VBoxContainer body, (string Now, bool Chance, Action<string> Take) country, Predicate<string>? has, float wide)
    {
        _other.Clear();
        Label name = Menu.Heading(body, "", Kit.Title);
        HBoxContainer all = Menu.Row(body, 8);
        var flags = new GridContainer { Columns = 5 };
        foreach (string gap in (ReadOnlySpan<string>)["h_separation", "v_separation"]) flags.AddThemeConstantOverride(gap, 8); // no text
        all.AddChild(flags);
        float each = (wide - (country.Chance ? 5 : 4) * 8) / (country.Chance ? 6 : 5), high = _tight ? 60 : 68;
        foreach (Union union in Enum.GetValues<Union>()) foreach (Nation nation in Nation.All.Where(n => n.Union == union)) Key(flags, nation.Id, new Vector2(each, high));
        if (country.Chance) Key(all, MatchChoice.Any, new Vector2(each, 2 * high + 8));
        Show(country.Now);

        void Key(Container into, string id, Vector2 size)
        {
            var key = _other[id] = new SetupScreen.FlagKey(Nation.Find(id), true) { Name = $"Flag-{id}", CustomMinimumSize = size, Disabled = has?.Invoke(id) == true }; // no text
            key.Pressed += () => { Main.Click(); country.Take(id); };
            if (key.Disabled) key.Modulate = new Color(1, 1, 1, 0.3f);
            key.Mark(id == country.Now);
            key.MouseEntered += () => Show(id);
            key.FocusEntered += () => Show(id);
            key.MouseExited += () => Show(country.Now);
            into.AddChild(key);
        }

        void Show(string id) => name.Text = Shown(Nation.Find(id)?.Name ?? T("Surprise")).Caps();
    }

    private static void AddChoices(VBoxContainer body, string title, Choice[] all, int across, float wide)
    {
        Says(body, title).AddThemeColorOverride("font_color", Kit.Quiet); // no text
        var grid = new GridContainer { Columns = Math.Min(across, all.Length) };
        foreach (string gap in (ReadOnlySpan<string>)["h_separation", "v_separation"]) grid.AddThemeConstantOverride(gap, 8); // no text
        body.AddChild(grid);
        float each = (wide - 8 * (grid.Columns - 1)) / grid.Columns;
        int size = all.Min(c => Menu.Letters(c.Name, Kit.Text, each - 32, Look.Strong));
        var group = new ButtonGroup();
        foreach (Choice one in all)
        {
            Button key = Menu.Key(grid, one.Name, one.Take, each, Kit.Low, size: size, option: true);
            (key.Name, key.ButtonGroup) = (one.Id, group);
            key.SetPressedNoSignal(one.Now);
        }
    }

    /// <summary>A line of discs of which one is chosen.</summary>
    /// <returns>What says above them which one is meant, and who has it.</returns>
    private static Action<int?, string> Discs(VBoxContainer body, int? now, string random, Func<int, string> id, int count, Func<int?, string> called, Func<int, (string Who, bool On)> has, Action<int?, CanvasItem, Rect2> paint, Action<int?> take)
    {
        Label title = Says(body, "");
        HBoxContainer row = Menu.Row(body, 4);
        if (random != "") Add(null, random, "", true);
        for (int n = 0; n < count; n++) { (string who, bool on) = has(n); Add(n, id(n), who, on); }
        return Say;

        void Say(int? n, string who) => title.Text = who == "" ? called(n) : Menu.Facts(called(n), who);

        void Add(int? n, string name, string who, bool on)
        {
            var key = new DiscKey((disc, room) => paint(n, disc, room), n == now) { Name = name, CustomMinimumSize = new Vector2(0, 52), SizeFlagsHorizontal = SizeFlags.ExpandFill, Disabled = !on };
            key.Pressed += () => { Main.Click(); take(n); };
            key.MouseEntered += () => Say(n, who);
            key.FocusEntered += () => Say(n, who);
            key.MouseExited += () => Say(now, "");
            row.AddChild(key);
        }
    }

    private sealed partial class DiscKey : SetupScreen.Tile
    {
        private readonly Action<CanvasItem, Rect2> _paint;
        public DiscKey(Action<CanvasItem, Rect2> paint, bool chosen) => (_paint, Chosen) = (paint, chosen);

        protected override void Paint()
        {
            _paint(this, new Rect2(Vector2.Zero, Size));
            if (Disabled) DrawRect(new Rect2(Vector2.One, Size - 2 * Vector2.One), new Color("0b1a23", 0.72f)); // somebody else has it
        }
    }

    /// <summary>The sides that are there, and one more if the map has room for it.</summary>
    private protected static Choice[] SidesOf(int team, int own, int[] used, int teams, Action<int> take)
    {
        int[] there = [own, .. used.Distinct().Where(t => t != own).Order()];
        int[] more = there.Length < teams && !(there.Length > 1 && team != own && used.Count(t => t == team) == 1) ? [Enumerable.Range(0, teams).First(t => !there.Contains(t))] : [];
        string Called(int t) => t == own ? T("Your team") : there.Length + more.Length == 2 || there.Length == 2 && there.Contains(t) ? T("Enemies") : T($"Team {t + 1}");
        return [.. there.Concat(more).Select(t => new Choice($"Team{t + 1}", Called(t), t == team, () => { if (t != team) take(t); }))]; // no text
    }

    private protected static Choice[] LevelsOf(BotLevel? now, Action<BotLevel> take) => [.. Enum.GetValues<BotLevel>().Select(l => new Choice($"Level{l}", T(MatchChoice.NameOf(l)), l == now, () => take(l)))]; // no text
}
