using Godot;
using TidebreakWars.Commanders;
using TidebreakWars.Conquest;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

// The panels on the map: the powers at the lower left, a region at the right, how a war begins, and how it ends.
public sealed partial class CoastScreen
{
    private Control? _side, _question;
    private SlabFoot _steel = null!;
    private Label _round = null!;
    private TextureRect _hour = null!;

    /// <summary>What a region gives, in words and numbers. Match.Aids.cs has the rules.</summary>
    public static string NameOf(Aid aid) => aid switch
    {
        Aid.Ship => T("Warship"), Aid.Money => T("Money"), Aid.Walls => T("Walls and turrets"), Aid.Sight => T("Map open"), Aid.Aircraft => T("Aircraft"), _ => T("Tanks"),
    };

    private void AddFrame()
    {
        _signs.War = _war;
        _signs.State = n => _news != null || IsNew || _war.Over ? default : _war.Fight != null || _chosen is { } c && _war.FightFor(c) != null ? (false, false, n == _chosen || Falls(n)) : (_war.CanAttack(n), _war.CanDefend(n), n == _chosen);
        var head = new CoastHead { MouseFilter = MouseFilterEnum.Ignore };
        head.SetAnchorsAndOffsetsPreset(LayoutPreset.TopWide);
        head.OffsetBottom = Menu.HeadHigh;
        _panels.AddChild(head);
        var edges = new MarginContainer { MouseFilter = MouseFilterEnum.Ignore };
        edges.SetAnchorsAndOffsetsPreset(LayoutPreset.TopWide);
        foreach ((string side, int wide) in (ReadOnlySpan<(string, int)>)[("left", 60), ("right", 60), ("top", Menu.Tight ? 6 : 12)]) edges.AddThemeConstantOverride("margin_" + side, wide);
        _panels.AddChild(edges);
        HBoxContainer row = Menu.Row(edges, 16);
        row.CustomMinimumSize = new Vector2(0, Menu.Tight ? 62 : 88);
        row.AddChild(new Emblem { CustomMinimumSize = new Vector2(58, 58) });
        int large = Menu.Tight ? 38 : 44;
        Label title = Menu.Heading(row, T("Conquest"), large);
        Menu.Gap(row);
        if (!IsNew)
        {
            row.AddChild(new CoastPowers(_war, _view) { Friends = _friends, CustomMinimumSize = new Vector2(CoastPowers.Wide(_war), CoastPowers.High), SizeFlagsVertical = SizeFlags.ShrinkCenter });
            Menu.Gap(row);
            _hour = Menu.Sign(row, "sun", 34, Menu.Gold);
            _round = Menu.Heading(row, "", 28);
            ShowRound(_war.Round);
        }
        // Where the words are long the title gives way, or the round would stand outside.
        float over = row.GetCombinedMinimumSize().X + 120 - GetViewportRect().Size.X, room = title.GetCombinedMinimumSize().X - over;
        if (over > 0) title.AddThemeFontSizeOverride("font_size", Menu.Letters(title.Text, large, room, Look.Title));
        if (!IsNew && _war.News.Count > 0) ShowRound(_war.Round - 1);
        _steel = SlabFoot.On(_panels, () => Closed?.Invoke());
        if (_friends != null) { AddPlates(); return; }
        if (!IsNew && !_war.Over) _steel.Small(T("New war"), "again", AskForAnother).Name = "Other"; // no text
    }

    /// <summary>It falls along with the chosen one, so it is lit with it.</summary>
    private bool Falls(int region) => _chosen is { } c && c != region && _war.FightFor(c) != null && _war.FallAlong(c).Contains(region);

    private void ShowRound(int round)
    {
        _round.Text = T($"Round {round}").Caps();
        _hour.Texture = Icons.Get(War.HourOf(round) switch { DayChoice.Dusk => "dusk", DayChoice.Night => "moon", _ => "sun" }, 64);
        _hour.Modulate = War.HourOf(round) switch { DayChoice.Dusk => new Color("ff9d5c"), DayChoice.Night => new Color("b9cdf5"), _ => Menu.Gold };
    }

    /// <summary>Whether a panel lies over this.</summary>
    internal bool Covers(Rect2 what) => _side is { } side && IsInstanceValid(side) && side.GetChildCount() > 0 && side.GetChild<Control>(0).GetGlobalRect().Intersects(what);

    private void Clear()
    {
        _side?.QueueFree();
        _side = null;
        if (_giveUp != null) { _steel.Remove(_giveUp); _giveUp = null; }
        _steel.Rest();
    }
    private Button? _giveUp;

    /// <summary>A panel at the side of the screen, where the writing ends.</summary>
    private VBoxContainer Side(float wide)
    {
        Clear();
        var edges = new MarginContainer { MouseFilter = MouseFilterEnum.Ignore };
        edges.SetAnchorsAndOffsetsPreset(LayoutPreset.RightWide); // Godot turns it to the left for Arabic, but not the margins
        edges.OffsetLeft = -wide - 60;
        foreach ((string side, int room) in (ReadOnlySpan<(string, int)>)[("left", Language.Rtl ? 60 : 0), ("right", Language.Rtl ? 0 : 60), ("top", (int)Menu.HeadHigh + (Menu.Tight ? 8 : 12)), ("bottom", (int)SlabFoot.High + (Menu.Tight ? 8 : 12))]) edges.AddThemeConstantOverride("margin_" + side, room);
        _panels.AddChild(_side = edges);
        VBoxContainer body = Menu.Panel(edges, Menu.Tight ? 9 : 13, wide, sides: 26, above: 20);
        ((Control)body.GetParent()).SizeFlagsVertical = SizeFlags.ShrinkCenter;
        // It slides in.
        Control panel = (Control)body.GetParent();
        panel.Modulate = Colors.Transparent;
        panel.CreateTween().TweenProperty(panel, "modulate", Colors.White, 0.22); // no text
        return body;
    }

    /// <summary>The one thing that a panel is for, at the lower right as on every page. It goes with the panel.</summary>
    private void Golden(string called, string name, Action press)
    {
        Button key = _steel.Begin(name, press);
        key.Name = called;
        // Nobody is pulled into the next battle while he reads how the last one went.
        if (_friends is { } friends && called == "Fight") SlabFoot.Says(key, () => { bool away = friends.Away.Length > 0; key.Disabled = away; return away ? T($"At the result: {Menu.Facts(friends.Away)}") : ""; }); // no text
        PadHand.Show(key);
    }

    // ---- A region ----

    /// <summary>A commander looks the way the war goes for him.</summary>
    private FaceLook MoodOf(int power) => _war.MemoryOf(power) switch { Memory.Winning => new(FaceMood.Content, 1), Memory.LostTwice or Memory.Capital => new(FaceMood.Beaten, 1), _ => default };

    private void ShowRegion(int region, Fight? fight)
    {
        Region place = Coast.Regions[region];
        int owner = _war.Posts[region].Owner;
        if (fight == null)
        {
            // Nothing to do there: whose it is, and what it gives.
            VBoxContainer small = Side(400);
            Menu.Heading(small, place.Name, 34, Sides.Ink(Sides.Colour(owner)));
            HBoxContainer who = Menu.Row(small, 12);
            if (Nation.Find(_war.Powers[owner].Country) is { } nation) who.AddChild(new PauseScreen.FlagFrame(nation) { CustomMinimumSize = new Vector2(48, 31) });
            Menu.Words(who, owner == War.Player ? _friends != null ? T("Us") : T("You") : T(Commander.Of(_war.Powers[owner].Country)!.Name), 21, font: Look.Strong);
            Gives(small, place.Aid);
            if (owner == War.Player) AddOwner(small, region);
            return;
        }
        Force enemy = _war.Powers[fight.Enemy];
        Nation flag = Nation.Find(enemy.Country)!;
        Color ink = Sides.Ink(Sides.Colour(fight.Enemy));
        VBoxContainer body = Side(540);
        HBoxContainer head = Menu.Row(body, 12);
        Menu.Heading(head, place.Name, 40).SizeFlagsHorizontal = SizeFlags.ExpandFill;
        if (_war.IsCapital(fight.Attack ? region : fight.From)) Menu.Sign(head, "best", 34, Menu.Gold);

        // Who stands there, and what he thinks of you.
        HBoxContainer leads = Menu.Row(body, 16);
        leads.AddChild(new CommanderFace(flag) { Look = MoodOf(fight.Enemy), CustomMinimumSize = Menu.Tight ? new Vector2(86, 98) : new Vector2(104, 118), Name = "Face" });
        VBoxContainer about = Menu.Column(leads, 2, true);
        about.SizeFlagsVertical = SizeFlags.ShrinkCenter;
        Menu.Heading(about, T(Commander.Of(enemy.Country)!.Name), 27, ink);
        Menu.Words(about, Menu.Facts(flag.Name, MatchChoice.NameOf(_war.LevelOf(fight))), 21, Menu.Quiet);
        Menu.Words(about, T(Words.Of(enemy.Country, _war.MemoryOf(fight.Enemy))), 22, Menu.Ink, wrap: 356);
        Menu.Line(body);

        // Where: a wide picture of the land. On its foot stands only what is not as always; the hour stands beside the round at the top.
        string land = _friends != null ? place.Map : _war.GroundOf(region);
        var where = new MapPicture(land, CoastWork.Page.Day, 1.2f) { CustomMinimumSize = new Vector2(0, Menu.Tight ? 84 : 116), StretchMode = TextureRect.StretchModeEnum.KeepAspectCovered, ClipContents = true, Name = "Land" }; // no text
        body.AddChild(where);
        if (_friends == null) Ahead.Want(land, place.Sea);
        var plate = new PanelContainer { MouseFilter = MouseFilterEnum.Ignore };
        plate.AddThemeStyleboxOverride("panel", new StyleBoxFlat { BgColor = new Color("05090c", 0.8f), ContentMarginLeft = 12, ContentMarginRight = 12, ContentMarginTop = 2, ContentMarginBottom = 2 }); // no text
        var facts = new HFlowContainer { MouseFilter = MouseFilterEnum.Ignore }; // long words take a second row
        facts.AddThemeConstantOverride("h_separation", 18); // no text
        facts.AddThemeConstantOverride("v_separation", 0); // no text
        plate.AddChild(facts);
        if (land == place.Map) Menu.Words(facts, T(place.Map), 22, font: Look.Strong); // land of its own has the name of the region
        if (place.Sea != SeaSpeed.Normal) Fact("wave", T("Slow sea"));
        if (_war.InStorm(region)) Fact(place.Land switch { "snow" => "w-snow", "desert" => "w-sand", _ => "w-rain" }, T("Bad weather"), new Color("ffcf8a"));
        if (facts.GetChildCount() > 0)
        {
            where.AddChild(plate);
            plate.SetAnchorsAndOffsetsPreset(LayoutPreset.BottomWide, LayoutPresetMode.Minsize);
            plate.GrowVertical = GrowDirection.Begin;
        }
        else plate.QueueFree();

        // What both bring: a column for each kind, so that the numbers stand under each other.
        Aid[] mine = _war.AidsOf(War.Player, region), theirs = _war.EnemyAids(fight);
        Aid[] kinds = [.. Enum.GetValues<Aid>().Where(a => mine.Contains(a) || theirs.Contains(a))];
        if (_friends != null) { Kinds(body, kinds); BringTogether(body, fight, kinds, ink); }
        else Gifts(body, mine, theirs, Sides.Ink(Sides.Colour(War.Player)), ink);
        Menu.Line(body);

        // What is won.
        int[] along = _war.FallAlong(region);
        Menu.Tag(body, _friends != null ? T("If we win") : T("If you win"), Menu.Gold, 20);
        List<Aid> have = [.. Coast.Regions.Where(r => _war.Posts[r.Number].Owner == War.Player).Select(r => r.Aid)];
        if (_friends != null) Prizes(body, fight.Attack ? [region, .. along] : along);
        else foreach (int won in fight.Attack ? [region, .. along] : along) Prize(body, won, have);

        // And what it costs: the region he defends, or the one that he leaves alone meanwhile.
        if (!fight.Attack && _war.Holds(War.Player) > 1) { Menu.Tag(body, _friends != null ? T("If we lose") : T("If you lose"), Look.Bad, 20); Cost(body, region, false); }
        else if (_war.Undefended(region) is { } left) { Menu.Tag(body, T("Attacked meanwhile"), left.Holds ? Menu.Quiet : Look.Bad, 20); Cost(body, left.Region, left.Holds); }

        if (_friends is { IsHost: false }) AwaitHost(Menu.Row(body, 12));
        else
        {
            if (_war.Fight != null) (_giveUp = _steel.Small(T("Give up"), "lost", AskToGiveUp, ends: true)).Name = "GiveUp"; // no text
            Golden("Fight", _war.Fight != null ? Conquests.SaveOf(_war) != null ? T("Continue") : T("Start") : fight.Attack ? T("Attack") : T("Defend"), Begin); // no text
        }
        Callable.From(() => Squeeze(body)).CallDeferred();

        void Fact(string icon, string text, Color? colour = null)
        {
            HBoxContainer line = Menu.Row(facts, 9);
            Menu.Sign(line, icon, 24, colour ?? Menu.Sea);
            Menu.Words(line, text, 21, colour);
        }
    }

    /// <summary>With large letters and much to win the card would reach over the golden key: it stands closer then, and the picture of the land goes. All words stay.</summary>
    private void Squeeze(VBoxContainer body)
    {
        if (!IsInstanceValid(body) || !body.IsInsideTree()) return;
        float room = GetViewportRect().Size.Y - Menu.HeadHigh - SlabFoot.High - 2 * (Menu.Tight ? 8 : 12);
        bool Fits() => body.GetParent<Control>().GetCombinedMinimumSize().Y <= room;
        if (Fits()) return;
        body.AddThemeConstantOverride("separation", 5); // no text
        if (!Fits() && body.FindChild("Land", true, false) is Control land) land.Hide(); // no text
        if (!Fits()) foreach (Node one in body.GetChildren()) if (one is HSeparator or ColorRect) ((Control)one).Hide(); // the thin lines
        if (!Fits() && body.FindChild("Triumph", true, false) is Control photo) photo.CustomMinimumSize = new Vector2(0, Math.Max(96, photo.CustomMinimumSize.Y - (body.GetParent<Control>().GetCombinedMinimumSize().Y - room))); // no text
        if (!Fits() && body.FindChild("Beaten", true, false) is Control beaten) beaten.AddThemeConstantOverride("separation", 0); // no text. The rows stand closer
        if (!Fits() && body.FindChild("Triumph", true, false) is Control small) small.Hide(); // no text. What they say counts more than a picture without its flag
        if (!Fits() && body.FindChild("Face", true, false) is Control face) face.CustomMinimumSize = new Vector2(60, 68); // no text
        if (!Fits()) body.AddThemeConstantOverride("separation", 1); // no text. Five commanders with two lines each, in German with the largest letters
    }

    private static void Gives(Container into, Aid aid)
    {
        HBoxContainer line = Menu.Row(into, 10);
        Menu.Sign(line, CoastSigns.IconOf(aid), 28, Menu.Gold);
        Menu.Words(line, NameOf(aid), 22, Menu.Gold, Look.Strong);
    }

    /// <summary>What one more region of a kind adds: the second one gives less than the first. Match.Aids.cs has the amounts.</summary>
    private string MoreOf(Aid aid, List<Aid> have)
    {
        int before = have.Count(a => a == aid);
        have.Add(aid);
        if (before >= Match.MostAids) return $"{T("Money")} +{Match.AidLeft:N0}"; // no text
        Union union = Country.Find(_war.Powers[War.Player].Country)!.Union;
        int more = aid switch { Aid.Money => Match.AidMoney(before + 1) - Match.AidMoney(before), Aid.Tanks => Match.AidTanks(before + 1) - Match.AidTanks(before),
            Aid.Aircraft => Match.AidAircraft(before + 1, union) - Match.AidAircraft(before, union), _ => 0 };
        return more == 0 ? NameOf(aid) : $"{NameOf(aid)} +{more:N0}"; // no text
    }

    private void Prize(Container into, int region, List<Aid> have)
    {
        HBoxContainer line = Menu.Row(into, 10);
        Menu.Sign(line, CoastSigns.IconOf(Coast.Regions[region].Aid), 28, Menu.Gold);
        Menu.Words(line, Coast.Regions[region].Name, 24, font: Look.Strong).SizeFlagsHorizontal = SizeFlags.ExpandFill;
        Menu.Words(line, MoreOf(Coast.Regions[region].Aid, have), 21, Menu.Gold);
    }

    private static void Cost(Container into, int region, bool holds)
    {
        HBoxContainer line = Menu.Row(into, 10);
        line.Name = "Cost"; // no text
        Color ink = holds ? Menu.Ink : Look.Bad;
        Menu.Sign(line, CoastSigns.IconOf(Coast.Regions[region].Aid), 28, ink);
        Menu.Words(line, Coast.Regions[region].Name, 24, font: Look.Strong).SizeFlagsHorizontal = SizeFlags.ExpandFill;
        Menu.Words(line, holds ? T("Holds", "region") : T("Lost", "if we stay away"), 21, ink);
    }

    /// <summary>What both bring: a cell for each kind of gift, with its name, and how many he and the enemy have of it. The colours say whose number it is.</summary>
    private static void Gifts(Container into, Aid[] mine, Aid[] theirs, Color own, Color ink)
    {
        HBoxContainer head = Menu.Row(into, 10);
        Menu.Tag(head, T("You"), own, 20);
        Menu.Heading(head, ":", 22, Menu.Quiet); // no text
        Menu.Tag(head, T("Enemy"), ink, 20);
        var grid = new GridContainer { Columns = 2, MouseFilter = MouseFilterEnum.Ignore, Name = "Gifts" }; // no text
        grid.AddThemeConstantOverride("h_separation", 26);
        grid.AddThemeConstantOverride("v_separation", 0);
        into.AddChild(grid);
        foreach (Aid kind in Enum.GetValues<Aid>())
        {
            (int one, int other) = (mine.Count(a => a == kind), theirs.Count(a => a == kind));
            if (one + other == 0) continue;
            HBoxContainer cell = Menu.Row(grid, 8);
            cell.CustomMinimumSize = new Vector2(230, Menu.Tight ? 30 : 36);
            Menu.Sign(cell, CoastSigns.IconOf(kind), 28, Menu.Ink);
            Label name = Menu.Words(cell, NameOf(kind), 20);
            (name.SizeFlagsHorizontal, name.ClipText, name.CustomMinimumSize) = (SizeFlags.ExpandFill, false, new Vector2(120, 0));
            name.AddThemeFontSizeOverride("font_size", Menu.Letters(name.Text, 20, 132, Look.Letters)); // no text
            Number(one, own);
            Menu.Heading(cell, ":", 22, Menu.Quiet); // no text
            Number(other, ink);

            void Number(int count, Color colour) => Menu.Heading(cell, $"{count}", 27, count == 0 ? new Color(Menu.Quiet, 0.45f) : colour); // no text
        }
    }

    private const int First = 104, Each = 62; // the width of the names and of a column

    /// <summary>The head of the table: one sign for each kind of help.</summary>
    private static void Kinds(Container into, Aid[] kinds)
    {
        HBoxContainer line = Menu.Row(into, 0);
        line.AddChild(new Control { CustomMinimumSize = new Vector2(First, 0), MouseFilter = MouseFilterEnum.Ignore });
        foreach (Aid kind in kinds)
        {
            HBoxContainer one = Menu.Row(line, 0);
            (one.TooltipText, one.MouseFilter, one.CustomMinimumSize, one.Alignment) = (NameOf(kind), MouseFilterEnum.Stop, new Vector2(Each, 38), BoxContainer.AlignmentMode.Center);
            Menu.Sign(one, CoastSigns.IconOf(kind), 32, Menu.Ink);
        }
    }

    /// <summary>How many of each kind one side has.</summary>
    private static void Brings(Container into, string who, Aid[] aids, Aid[] kinds, Color colour)
    {
        HBoxContainer line = Menu.Row(into, 0);
        Menu.Tag(line, who, colour, 21).CustomMinimumSize = new Vector2(First, 0);
        foreach (Aid kind in kinds)
        {
            int count = aids.Count(a => a == kind);
            Label number = Menu.Heading(line, $"{count}", 28, count == 0 ? new Color(Menu.Quiet, 0.45f) : colour); // no text
            (number.CustomMinimumSize, number.HorizontalAlignment) = (new Vector2(Each, 0), HorizontalAlignment.Center);
        }
    }

    // ---- Giving up ----

    private void Ask(string title, string yes, Action done)
    {
        CloseQuestion();
        (Control root, VBoxContainer body) = Menu.Question(this, title, 620, CloseQuestion);
        _question = root;
        HBoxContainer row = Menu.Row(body, 14);
        Menu.Key(row, yes, () => { CloseQuestion(); done(); }, 260, 58, Menu.Kind.Danger, 24).Name = "Yes"; // no text
        Menu.Gap(row);
        Menu.Key(row, T("Back"), CloseQuestion, 260, 58, Menu.Kind.Main, 24, "back").Name = "No";
    }

    private void CloseQuestion() { _question?.QueueFree(); _question = null; }

    private void AskForAnother() => Ask(T("This war ends"), T("New war"), () => { Conquests.Set(null); Changed?.Invoke(); });

    private void AskToGiveUp() => Ask(T("This battle counts as lost"), T("Give up"), () =>
    {
        Conquests.End(_war, false);
        Changed?.Invoke();
    });

    // ---- How it begins ----

    private void ShowStart()
    {
        VBoxContainer body = Side(520);
        // The goal stands beside the heading: with the largest letters there is no row left below it.
        HBoxContainer head = Menu.Row(body, 14);
        Menu.Heading(head, T("New war"), 40, Menu.Gold).SizeFlagsHorizontal = SizeFlags.ExpandFill;
        var goal = new VBoxContainer { MouseFilter = MouseFilterEnum.Ignore, SizeFlagsVertical = SizeFlags.ShrinkCenter };
        goal.AddThemeConstantOverride("separation", 0);
        head.AddChild(goal);
        Menu.Tag(goal, T("Your goal"));
        Menu.Words(goal, T("The whole coast"), 22, Menu.Gold, Look.Strong);
        Menu.Tag(body, T("Your country"));
        var flags = new GridContainer { Columns = 5, MouseFilter = MouseFilterEnum.Ignore };
        foreach (string gap in (ReadOnlySpan<string>)["h_separation", "v_separation"]) flags.AddThemeConstantOverride(gap, 8);
        body.AddChild(flags);
        var group = new ButtonGroup();
        Label name = null!;
        foreach (Nation nation in Nation.All)
        {
            var key = new Button { Name = $"Country-{nation.Id}", CustomMinimumSize = new Vector2(86, 60), ToggleMode = true, ButtonGroup = group, ButtonPressed = nation.Id == MatchChoice.Country, MouseFilter = MouseFilterEnum.Stop }; // no text
            Menu.Dress(key, option: true, side: 8);
            var flag = new PauseScreen.FlagFrame(nation) { CustomMinimumSize = new Vector2(62, 40) };
            key.AddChild(flag);
            if (Victories.Best(nation.Id) is { } won) key.AddChild(new WonStar((int)won)); // the coast was his with this flag
            flag.SetAnchorsAndOffsetsPreset(LayoutPreset.Center, LayoutPresetMode.Minsize); // a fixed place would be counted from the other side in Arabic
            key.Pressed += () => { Main.Click(); MatchChoice.SetCountry(nation.Id); Changed?.Invoke(); };
            flags.AddChild(key);
        }
        name = Menu.Words(body, Menu.Facts(Nation.Find(MatchChoice.Country)!.Name, Nation.Find(MatchChoice.Country)!.Specialty), 22, font: Look.Strong);
        name.CustomMinimumSize = new Vector2(0, 30);
        Menu.Tag(body, T("Level"));
        BotLevel[] levels = Enum.GetValues<BotLevel>();
        Button[] choice = Menu.Choice(body, [.. levels.Select(MatchChoice.NameOf)], (int)MatchChoice.Level, n => { MatchChoice.SetLevel(levels[n]); }, 0, 52, 21);
        for (int n = 0; n < choice.Length; n++) choice[n].Name = $"Level{n}"; // no text
        Menu.Line(body);
        Menu.Tag(body, T("Enemies"));
        for (int n = 1; n < _war.Powers.Length; n++)
        {
            Nation nation = Nation.Find(_war.Powers[n].Country)!;
            HBoxContainer line = Menu.Row(body, 12);
            line.AddChild(new ColorRect { Color = Sides.Colour(n), CustomMinimumSize = new Vector2(8, Menu.Tight ? 46 : 54), SizeFlagsVertical = SizeFlags.ShrinkCenter, MouseFilter = MouseFilterEnum.Ignore });
            line.AddChild(new CommanderFace(nation) { CustomMinimumSize = FaceSide });
            line.AddChild(new PauseScreen.FlagFrame(nation) { CustomMinimumSize = new Vector2(50, 33) });
            Menu.Words(line, T(Commander.Of(nation.Id)!.Name), 22, font: Look.Strong);
        }
        // Another country brings other enemies, and more or fewer of them. The panel keeps its place, or the next press on a level would hit nothing.
        for (int n = _war.Powers.Length; n <= War.MostEnemies; n++) Menu.Row(body, 12).CustomMinimumSize = new Vector2(0, FaceSide.Y);
        Golden("Begin", T("Start"), () => // no text
        {
            // The same coast as on the map behind this panel, at the level that is chosen now.
            Conquests.Set(War.Begin(_war.Seed, MatchChoice.Country, MatchChoice.Level, MatchChoice.Colour));
            Changed?.Invoke();
        });
        _view.Look(null, Language.Rtl ? -0.27f : 0.27f, true);
    }
}

/// <summary>The dark band at the top that carries the name, with a thin line of steel.</summary>
public sealed partial class CoastHead : Control
{
    public override void _Draw()
    {
        Color deep = new(0.012f, 0.035f, 0.055f, 0.97f);
        DrawPolygon([Vector2.Zero, new(Size.X, 0), new(Size.X, Size.Y), new(0, Size.Y)], [deep, deep, new Color(deep, 0.92f), new Color(deep, 0.92f)]);
        DrawRect(new Rect2(0, Size.Y - 1, Size.X, 1), Kit.Corner);
    }
}

/// <summary>Everybody who fights for the coast, in the band at the top: colour, flag, how many regions, and a bar with a part for each. Who has fallen is grey.</summary>
public sealed partial class CoastPowers(War war, CoastView view) : Control
{
    private const float Each = 186;
    public const float High = 64;
    public static float Wide(War war) => war.Powers.Length * Each - 10;
    private readonly float[] _shown = new float[war.Powers.Length];
    /// <summary>In a war together: whose flags the first power has.</summary>
    internal CoastFriends? Friends { get; init; }

    public override void _Ready()
    {
        (MouseFilter, TextureFilter) = (MouseFilterEnum.Ignore, TextureFilterEnum.LinearWithMipmaps);
        for (int n = 0; n < _shown.Length; n++) _shown[n] = Held(n);
    }

    private int Held(int power) => Coast.Regions.Count(r => view.OwnerOf(r.Number) == power);

    public override void _Process(double delta)
    {
        for (int n = 0; n < _shown.Length; n++) _shown[n] = Mathf.MoveToward(_shown[n], Held(n), (float)delta * 3);
        QueueRedraw();
    }

    public override void _Draw()
    {
        Look.Turn(this);
        for (int n = 0; n < war.Powers.Length; n++)
        {
            Nation nation = Nation.Find(war.Powers[n].Country)!;
            float left = n * Each;
            bool lives = Held(n) > 0;
            Color colour = Sides.Colour(n), ink = !lives ? new Color(Menu.Quiet, 0.45f) : n == War.Player ? Menu.Gold : Menu.Ink;
            DrawRect(new Rect2(left, 0, Each - 10, High), new Color(colour.Darkened(0.55f), lives ? 0.55f : 0.12f));
            DrawRect(new Rect2(left, 0, 6, High), new Color(colour, lives ? 1 : 0.3f));
            // Whoever is changing glows for a moment.
            if (Mathf.Abs(_shown[n] - Held(n)) > 0.02f) DrawRect(new Rect2(left, 0, Each - 10, High), new Color(colour, 0.35f));
            if (n == War.Player && Friends is { } friends) friends.PaintFlags(this, new Rect2(left + 15, 10, 51, 34));
            else Look.Unmirrored(this, nation.Flag, new Rect2(left + 15, 10, 51, 34), new Color(1, 1, 1, lives ? 1 : 0.35f));
            if (lives) Look.Plain(this, new Vector2(left + 76, 40), $"{Held(n)}", 36, ink, font: Look.Title); // no text
            else Look.Icon(this, "lost", new Vector2(left + 90, 28), 24, ink); // no text
            string us = Friends != null ? T("Us") : T("You");
            if (n == War.Player) Look.Plain(this, new Vector2(left + Each - 18, 36), us, Menu.Letters(us, 20, 58, Look.Strong), ink, HorizontalAlignment.Right, Look.Strong);
            // A bar with a part for each region.
            const float part = 158f / 18;
            // His own bar shows also what is still to be won: all of the coast.
            for (int r = 0; r < Coast.Regions.Length; r++)
            {
                if (n == War.Player) DrawRect(new Rect2(left + 15 + r * part, 52, part - 2, 6), new Color(1, 1, 1, 0.22f));
                if (Mathf.Clamp(_shown[n] - r, 0, 1) is > 0 and var full) DrawRect(new Rect2(left + 15 + r * part, 52, (part - 2) * full, 6), Sides.Ink(colour));
            }
            // So far it goes until the last battle.
            if (n == War.Player && war.Ends && !war.Over) Look.Relief(this, "best", new Vector2(left + 14 + War.Decided * part, 55), 19, Menu.Gold); // no text
        }
        Look.Straight(this);
    }
}

/// <summary>A golden star on the flag of a country with which the coast was won, with a point below it for each level above Easy.</summary>
public sealed partial class WonStar(int level) : Control
{
    public override void _Ready() { SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect); MouseFilter = MouseFilterEnum.Ignore; Name = "Won"; } // no text

    public override void _Draw()
    {
        var at = new Vector2(Size.X - 14, 14);
        DrawCircle(at, 14, new Color("05090c"), true, -1, true);
        Look.Icon(this, "best", at, 23, Menu.Gold); // no text
        for (int n = 0; n < level; n++) { var point = new Vector2(at.X - (level - 1) * 5 + n * 10, 33); DrawCircle(point, 5, new Color("05090c"), true, -1, true); DrawCircle(point, 3.4f, Menu.Gold, true, -1, true); }
    }
}
