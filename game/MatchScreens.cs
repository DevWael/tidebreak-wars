using Godot;
using TidebreakWars.Record;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

/// <summary>A match that stands still: what to do now, and how it stands.</summary>
public sealed partial class PauseScreen(Battle battle) : Control
{
    public event Action? Resume, Save, Load, Restart, Options, Help, Keys, Leave, Finish;

    public override void _Ready()
    {
        SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        Control root = Menu.Ground("", true, Menu.OverBattle);
        AddChild(root);
        var centre = new CenterContainer { MouseFilter = MouseFilterEnum.Ignore };
        centre.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        root.AddChild(centre);
        HBoxContainer both = Menu.Row(centre, 18);

        VBoxContainer left = Menu.Panel(both, 12, sides: 34, above: 28);
        HBoxContainer head = Menu.Row(left, 16);
        head.AddChild(new Emblem { CustomMinimumSize = new Vector2(66, 66) });
        VBoxContainer words = Menu.Column(head, -4);
        words.SizeFlagsVertical = SizeFlags.ShrinkCenter;
        Menu.Heading(words, T("Paused"), 50);
        left.AddChild(new Control { CustomMinimumSize = new Vector2(0, 2) });
        Entry(T("Resume"), T("Esc"), () => Resume?.Invoke(), Menu.Kind.Main, "play");
        Entry(T("Save"), "", () => Save?.Invoke(), Menu.Kind.Plain, "disk");
        Entry(T("Load"), "", () => Load?.Invoke(), Menu.Kind.Plain, "folder");
        Entry(T("Settings"), "", () => Options?.Invoke(), Menu.Kind.Plain, "gear");
        Entry(T("How to play"), "", () => Help?.Invoke(), Menu.Kind.Plain, "book");
        Entry(T("All keys"), "", () => Keys?.Invoke(), Menu.Kind.Plain, "menu");
        Menu.Gap(left);
        Menu.Words(left, battle.WorthSaving ? T("This match is saved first.") : "", 19, new Color("f0c3b9"));
        if (battle.Now.Wave is { Won: true }) Entry(T("Stop as the winner"), P(battle.Now.Wave.Survived, $"{battle.Now.Wave.Survived} waves", $"{battle.Now.Wave.Survived} waves"), () => Finish?.Invoke(), Menu.Kind.Plain, "best");
        Entry(T("Restart match"), "", () => Restart?.Invoke(), Menu.Kind.Danger, "again");
        Entry(T("Leave the match"), T("To the main menu"), () => Leave?.Invoke(), Menu.Kind.Danger, "door");

        Snapshot now = battle.Now;
        VBoxContainer right = Menu.Panel(both, Menu.Tight ? 9 : 12, 620, sides: 34, above: 28);
        HBoxContainer title = Menu.Row(right, 16);
        Menu.Heading(title, battle.Match.Setup.Map, 38).SizeFlagsHorizontal = SizeFlags.ExpandFill;
        Menu.Words(title, battle.Now.Wave != null ? T("Survival") : battle.Base != null ? T("With bases") : T("Vents only"), 20, Menu.Gold);
        if (Sides.Many || battle.Match.Players.Length > 2) TeamList.Add(right, battle, 3);
        else if (battle.Nation is { } own && battle.EnemyNation is { } enemy)
        {
            HBoxContainer sides = Menu.Row(right, 14);
            Side(sides, own, Sides.Ink(Sides.Colour(Sides.Own)));
            Menu.Heading(sides, T("vs"), 22, Menu.Quiet);
            Side(sides, enemy, Sides.Ink(Sides.Colour(1 - Sides.Own)));
        }
        Menu.Line(right);
        Fact("clock", T("Time"), $"{Look.Minutes(now.Tick)}");
        int ours = now.Owner.Count(o => o == Sides.Own), free = now.Owner.Count(o => o < 0), theirs = now.Owner.Length - ours - free;
        HBoxContainer vents = Fact("vent", T("Vents"), Sides.Many ? T($"{ours} yours, {theirs} of the others, {free} free") : T($"{ours} yours, {theirs} the enemy's, {free} free"));
        if (now.Owner.Length <= 9) foreach (int owner in now.Owner.OrderBy(o => o == Sides.Own ? 0 : o < 0 ? 1 : 2 + o)) // more have no room, and nobody counts them
            vents.AddChild(new ColorRect { Color = owner >= 0 ? Sides.Colour(owner) : new Color(1, 1, 1, 0.25f), CustomMinimumSize = new Vector2(11, 18), SizeFlagsVertical = SizeFlags.ShrinkCenter, MouseFilter = MouseFilterEnum.Ignore });
        int best = Enumerable.Range(0, now.Score.Length).Where(side => side != Sides.Own).MaxBy(side => now.Score[side]), others = now.Out.Where((o, side) => !o && side != Sides.Own).Count();
        if (battle.Base is { } mine) Fact("tank", T("Army"), battle.Watching ? T("None. You are watching") : $"{mine.Supply:N0}");
        else Fact("flag", T("Points"), T($"You {now.Score[Sides.Own]:N0}, {Sides.TheEnemy(best)} {now.Score[best]:N0}. {battle.Match.PointsToWin:N0} win"));
        Fact("person", T("Enemy"), now.Wave is { } wave ? T($"Wave {wave.Wave}, {wave.Survived} survived, {battle.Levels}") : Sides.Many ? P(others, $"{others} teams, the computer, {battle.Levels}", $"{others} teams, the computer, {battle.Levels}") : T($"The computer, {battle.Levels}"));
        Fact("attack", T("Your goal"), now.Wave != null ? now.Wave.Won ? T("Hold out as long as you can") : P(Survival.Goal, $"Hold out against {Survival.Goal} waves", $"Hold out against {Survival.Goal} waves") : battle.Base != null ? Sides.Many ? T("Destroy all other teams") : T("Destroy the enemy base") : P(battle.Match.PointsToWin, $"Hold vents: {battle.Match.PointsToWin:N0} points win", $"Hold vents: {battle.Match.PointsToWin:N0} points win"));
        // The sea now, as it looks in this phase, and what to do about it.
        SeaClock clock = battle.Tides;
        TidePhase phase = clock.Phase(now.Tick);
        string left2 = Look.Minutes(clock.TicksToNextPhase(now.Tick) + Tide.TicksPerSecond - 1);
        TextureRect sea = Menu.Picture(right, GD.Load<Texture2D>($"res://assets/menu/tide-{phase.ToString().ToLower()}.webp"), 0, Menu.Tight ? 150 : 190, true);
        sea.SizeFlagsVertical = SizeFlags.ExpandFill;
        sea.AddChild(clock.Still ? new SeaNow(MatchChoice.NameOf(clock.Speed), T("The sea stands still"), phase == TidePhase.Ebb ? T("Tanks can cross all the time.") : T("Ships can cross all the time.")) : new SeaNow(TideClock.NameOf(phase), phase switch { TidePhase.Ebb => T($"The sea returns in {left2}"), TidePhase.Rising => T($"High water in {left2}"), TidePhase.Flood => T($"The sea leaves in {left2}"), _ => T($"Low water in {left2}") }, phase switch
        {
            TidePhase.Ebb => T("Tanks can cross."),
            TidePhase.Rising => T("Tanks: go back."),
            TidePhase.Flood => T("Ships can cross."),
            _ => T("Ships: go back."),
        }));

        void Entry(string name, string about, Action press, Menu.Kind kind, string icon)
        {
            Button key = Menu.Key(left, name, press, 420, Menu.Tight ? 50 : 56, kind, 25, icon);
            key.Alignment = HorizontalAlignment.Left;
            if (about == "") return;
            Label label = Menu.Words(key, about, 18, kind switch { Menu.Kind.Main => new Color("4a3205"), Menu.Kind.Danger => new Color("f0c3b9"), _ => new Color("d3e2ea") }, kind == Menu.Kind.Plain ? null : Look.Strong);
            label.HorizontalAlignment = HorizontalAlignment.Right;
            label.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
            label.OffsetRight = -18;
        }

        HBoxContainer Fact(string icon, string name, string text)
        {
            HBoxContainer line = Menu.Row(right, 12);
            Menu.Sign(line, icon, 22, Menu.Sea);
            Label label = Menu.Tag(line, name);
            label.CustomMinimumSize = new Vector2(92, 0);
            Menu.Words(line, text, 20);
            return line;
        }
    }

    /// <summary>The words over the picture of the sea.</summary>
    private sealed partial class SeaNow(string phase, string next, string advice) : Control
    {
        public override void _Ready() { MouseFilter = MouseFilterEnum.Ignore; SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect); }

        public override void _Draw()
        {
            Look.Turn(this);
            DrawRect(new Rect2(0, 0, Size.X, 40), new Color(Menu.Dark, 0.72f));
            DrawRect(new Rect2(0, Size.Y - 40, Size.X, 40), new Color(Menu.Dark, 0.82f));
            string name = Shown(phase).Caps();
            Look.Plain(this, new Vector2(16, 28), name, 26, Menu.Sea, font: Look.Title);
            Look.Plain(this, new Vector2(Size.X - 16, 27), next, Menu.Letters(next, 20, Size.X - 48 - Look.Wide(name, 26, Look.Title), Look.Strong), Menu.Ink, HorizontalAlignment.Right, Look.Strong);
            Look.Plain(this, new Vector2(16, Size.Y - 13), advice, 20, Menu.Ink, font: Look.Strong);
            DrawRect(new Rect2(Vector2.Zero, Size), new Color(Look.Brass, 0.8f), false, 2);
        }
    }

    /// <summary>A flag in a frame that has the same size for every country.</summary>
    internal sealed partial class FlagFrame(Nation nation) : Control
    {
        public override void _Ready() => (MouseFilter, TextureFilter, SizeFlagsVertical) = (MouseFilterEnum.Ignore, TextureFilterEnum.LinearWithMipmaps, SizeFlags.ShrinkCenter);
        public override void _Draw() => SetupScreen.DrawFlag(this, nation.Flag, new Rect2(Vector2.Zero, Size));
    }

    internal static void Side(HBoxContainer into, Nation nation, Color colour)
    {
        into.AddChild(new FlagFrame(nation) { CustomMinimumSize = new Vector2(68, 44) });
        Menu.Heading(into, nation.Name, 24, colour);
    }
}

/// <summary>All teams of a match with their signs and flags, for the menus.</summary>
public static class TeamList
{
    /// <param name="across">How many stand beside each other.</param>
    public static void Add(Container into, Battle battle, int across)
    {
        bool[] gone = battle.Now.Out;
        var grid = new GridContainer { Columns = across, MouseFilter = Control.MouseFilterEnum.Ignore };
        grid.AddThemeConstantOverride("h_separation", 14);
        grid.AddThemeConstantOverride("v_separation", 4);
        into.AddChild(grid);
        foreach (int side in Enumerable.Range(0, Sides.Count).OrderBy(s => s == Sides.Own ? 0 : 1))
        {
            HBoxContainer cell = Menu.Row(grid, 8);
            cell.Modulate = new Color(1, 1, 1, gone[side] ? 0.6f : 1);
            cell.AddChild(new SignMark(side, 8));
            Label name = Menu.Words(cell, gone[side] ? T($"{Sides.Name(side)}, out") : Sides.Name(side), 19, side == Sides.Own ? Menu.Ink : Sides.Colour(side).Lightened(0.35f), Look.Strong);
            (name.ClipText, name.TextOverrunBehavior, name.CustomMinimumSize) = (true, TextServer.OverrunBehavior.TrimEllipsis, new Vector2(148, 0));
        }
    }
}

/// <summary>The player has lost everything while others fight on: he can watch them, or leave.</summary>
public sealed partial class OutScreen(Battle battle) : Control
{
    public event Action? Watch, Leave;

    public override void _Ready()
    {
        SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        Control root = Menu.Ground("", true, Menu.OverBattle);
        AddChild(root);
        var centre = new CenterContainer { MouseFilter = MouseFilterEnum.Ignore };
        centre.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        root.AddChild(centre);
        VBoxContainer panel = Menu.Panel(centre, 14, 640, sides: 40, above: 30);
        Snapshot now = battle.Now;
        bool all = now.Out[Sides.Own];
        int rank = now.Out.Count(o => !o) + 1;
        Menu.Heading(panel, T("You are out"), 60, new Color("ff8a75"));
        Menu.Words(panel, all ? T($"You came {ResultScreen.Place(rank - 1)} of {Sides.Count}.") : T("Your base is gone. Your allies fight on."), 21, wrap: 560);
        Menu.Line(panel);
        Menu.Tag(panel, all ? P(rank - 1, $"{rank - 1} teams fight on", $"{rank - 1} teams fight on") : T("Your allies fight on"), Menu.Gold, 21);
        TeamList.Add(panel, battle, 3);
        Menu.Line(panel);
        HBoxContainer row = Menu.Row(panel, 14);
        Menu.Key(row, T("Watch"), () => Watch?.Invoke(), 270, 58, Menu.Kind.Main, 25, "play");
        Menu.Key(row, T("Leave"), () => Leave?.Invoke(), 270, 58, Menu.Kind.Plain, 25, "door");
    }
}

/// <summary>Who won, both sides next to each other, and one thing to do better.</summary>
/// <param name="news">What this match did better than all before it, or nothing.</param>
public sealed partial class ResultScreen(Battle battle, Best[] news, Medal[] medals) : Control
{
    public event Action? Again, Harder, Home, Change, Notes;

    public override void _Ready()
    {
        SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        Snapshot now = battle.Now;
        bool won = now.Winner == Sides.Own, tight = Menu.Tight;
        // The fleet at high water for the winner, a burning shore for the loser.
        Control root = Menu.Ground(won ? "victory" : "defeat", false, won ? 0.10f : 0.16f);
        AddChild(root);
        var centre = new CenterContainer { MouseFilter = MouseFilterEnum.Ignore };
        centre.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        root.AddChild(centre);
        VBoxContainer all = Menu.Column(centre, tight ? 8 : 14);
        if (battle.LastWord is { } word) root.AddChild(new LastWordCard(word));
        const int wide = 1440;
        all.AddChild(new Banner(won, battle.Nation, Sides.NationsOf(now.Winner).FirstOrDefault(), Reason(won, now)) { CustomMinimumSize = new Vector2(wide, tight ? 268 : 312) });

        if (medals.Length > 0) AddMedals(all, wide, tight);
        if (news.Length > 0) AddNews(all);

        VBoxContainer panel = Menu.Panel(all, tight ? 8 : 14, wide, sides: 36, above: tight ? 16 : 26);
        HBoxContainer both = Menu.Row(panel, 36);
        VBoxContainer table = Menu.Column(both, tight ? 4 : 10, true);
        both.AddChild(new ColorRect { Color = new Color(0.55f, 0.75f, 0.84f, 0.22f), CustomMinimumSize = new Vector2(1, 0) });
        VBoxContainer course = Menu.Column(both, 8);
        HBoxContainer head = Menu.Row(table, 18);
        if (Sides.Many) Ranks(table, now, tight);
        else if (battle.Nation is { } own && battle.EnemyNation is { } enemy)
        {
            PauseScreen.Side(head, own, Sides.Ink(Sides.Colour(Sides.Own)));
            Menu.Gap(head);
            Menu.Heading(head, enemy.Name, 24, Sides.Ink(Sides.Colour(1 - Sides.Own)));
            head.AddChild(new PauseScreen.FlagFrame(enemy) { CustomMinimumSize = new Vector2(68, 44) });
        }
        if (!Sides.Many)
        {
            int me = Sides.Own, other = 1 - me;
            if (now.Wave != null) AddWaves(table, now.Wave);
            if (now.Wave != null) Line(T("Money: you, enemy"), Course.WorthOf(battle.Match, me), Course.WorthOf(battle.Match, other), true);
            else Line(battle.Base == null ? T("Points") : T("Money earned"), Course.WorthOf(battle.Match, me), Course.WorthOf(battle.Match, other), true);
            if (now.Wave == null) Line(T("Vents captured"), now.VentsTaken[me], now.VentsTaken[other], true);
            if (now.Wave == null) Line(T("Most vents held at once"), battle.Course.MostVents(me), battle.Course.MostVents(other), true);
            Line(T("Units lost in battle"), now.LostInBattle[me], now.LostInBattle[other], false);
            Line(T("Units lost to the sea"), now.LostToWater[me], now.LostToWater[other], false);
        }

        HBoxContainer over = Menu.Row(course, 12);
        Menu.Tag(over, battle.Base == null ? T("Points over time") : T("Money over time"), Menu.Gold, 21).SizeFlagsHorizontal = SizeFlags.ExpandFill;
        Menu.Words(over, Menu.Facts(battle.Match.Setup.Map, T($"{Look.Minutes(now.Tick)} minutes"), battle.Levels), 18, new Color("d3e2ea"));
        course.AddChild(new Chart(battle.Course, battle.Tides) { CustomMinimumSize = new Vector2(Sides.Many ? 500 : tight ? 560 : 580, 170), SizeFlagsVertical = SizeFlags.ExpandFill });
        // With large text the news need the room of the tip.
        if (!tight || medals.Length == 0 || news.Length == 0 || Records.Book.Unsaved) AddTip();

        // After a win the next level is the better match, after a defeat the same one again.
        bool chance = MatchChoice.Enemy == MatchChoice.Any; // then every match draws another country
        bool teams = battle.Match.Players.Length > 2; // those come again as they were
        bool harder = won && battle.CanBeHarder, mixed = battle.Match.Setup.Players.Where(p => p.Side != battle.Side && p.Computer != null).Select(p => p.Computer).Distinct().Count() > 1;
        HBoxContainer row = Menu.Row(all, 14);
        row.Alignment = BoxContainer.AlignmentMode.Center;
        Next(T("Main menu"), "", () => Home?.Invoke(), 230, "back");
        Next(T("Change set-up"), "", () => Change?.Invoke(), 270, "gear");
        Next(T("Play again"), Menu.Facts(chance && !teams ? T("New opponent") : T("Same countries"), battle.Levels), () => Again?.Invoke(), 310, "again", !harder);
        if (harder) Next(mixed ? T("Play on, harder") : T($"Play on {MatchChoice.NameOf(battle.Level + 1)}"), mixed ? T("Every enemy one level better") : chance && !teams ? T("New opponent, plays better") : T("Same countries, plays better"), () => Harder?.Invoke(), 350, "attack", true);
        Next(T("Send feedback"), T("Answer three questions"), () => Notes?.Invoke(), 250, "person");

        void AddTip()
        {
            Menu.Line(panel);
            HBoxContainer tip = Menu.Row(panel, 14);
            bool unsaved = Records.Book.Unsaved; // more important than a tip: who quits now loses this match
            Menu.Heading(tip, unsaved ? T("Your record") : T("Next time"), 22, Menu.Gold).SizeFlagsVertical = SizeFlags.ShrinkBegin;
            Menu.Words(tip, unsaved ? Records.Trouble : Tip(won, now), 20, wrap: 1200);
        }

        // The name stands in the upper part of the button, what it does in the lower.
        void Next(string name, string about, Action press, float width, string icon, bool main = false)
        {
            const int high = 68;
            Button key = Menu.Key(row, name, press, width, high, main ? Menu.Kind.Main : Menu.Kind.Plain, 24, icon);
            foreach (string state in (ReadOnlySpan<string>)["normal", "hover", "pressed"]) key.GetThemeStylebox(state).ContentMarginBottom = 28;
            Label words = Menu.Words(key, about, 18, main ? new Color("3d2903") : new Color("d3e2ea"), main ? Look.Strong : null);
            words.HorizontalAlignment = HorizontalAlignment.Center;
            words.SetAnchorsAndOffsetsPreset(LayoutPreset.BottomWide);
            (words.OffsetTop, words.OffsetBottom) = (-32, -7);
        }

        // The better side is bright, and its bar is longer.
        void Line(string name, int mine, int theirs, bool more)
        {
            HBoxContainer line = Menu.Row(table, 12);
            bool first = more ? mine > theirs : mine < theirs, second = more ? theirs > mine : theirs < mine;
            Number(line, mine, first, HorizontalAlignment.Left);
            float most = Math.Max(1, Math.Max(mine, theirs));
            line.AddChild(new Share(mine / most, Sides.Colour(Sides.Own), true) { CustomMinimumSize = new Vector2(tight ? 140 : 150, 30) });
            HBoxContainer middle = Menu.Row(line, 8);
            (middle.SizeFlagsHorizontal, middle.Alignment) = (SizeFlags.ExpandFill, BoxContainer.AlignmentMode.Center);
            Menu.Tag(middle, name, Menu.Ink, 21);
            line.AddChild(new Share(theirs / most, Sides.Colour(1 - Sides.Own), false) { CustomMinimumSize = new Vector2(tight ? 140 : 150, 30) });
            Number(line, theirs, second, HorizontalAlignment.Right);
        }

        static void Number(HBoxContainer into, int value, bool better, HorizontalAlignment side)
        {
            Label label = Menu.Words(into, $"{value:N0}", 30, better ? Menu.Ink : Menu.Quiet, Look.Title);
            label.HorizontalAlignment = side;
            label.CustomMinimumSize = new Vector2(84, 0);
        }
    }

    internal static string Place(int rank) => Shown(Places[rank]);
    private static readonly string[] Places = [N("1st"), N("2nd"), N("3rd"), N("4th"), N("5th"), N("6th"), N("7th"), N("8th")];

    /// <summary>More than two teams: a row for each, the winner first and then in the order in which they fell.</summary>
    private void Ranks(VBoxContainer into, Snapshot now, bool tight)
    {
        bool bases = battle.Base != null;
        var grid = new GridContainer { Name = "Ranks", Columns = 9, MouseFilter = MouseFilterEnum.Ignore };
        grid.AddThemeConstantOverride("h_separation", 10);
        grid.AddThemeConstantOverride("v_separation", Sides.Count > 5 ? 1 : tight ? 5 : 9);
        into.AddChild(grid);
        string team = T("Team");
        foreach ((string text, float wide) in (ReadOnlySpan<(string, float)>)[("", 34), ("", 24), (team, 176), (bases ? T("Earned") : T("Points"), 76), (T("Vents"), 54), (T("At once"), 66), (T("Lost", "units"), 54), (T("To sea"), 58), (bases ? T("Until") : "", bases ? 58 : 8)])
        {
            Label label = Menu.Tag(grid, text, Menu.Quiet, 17);
            label.CustomMinimumSize = new Vector2(wide, 0);
            if (text != "" && text != team) label.HorizontalAlignment = HorizontalAlignment.Right;
        }
        int rank = 0;
        foreach (int side in battle.Course.Ranking(battle.Match))
        {
            Color ink = side == Sides.Own ? Menu.Ink : new Color("c3d5de");
            Menu.Words(grid, Place(rank++), 20, rank == 1 ? Menu.Gold : ink, Look.Title);
            grid.AddChild(new SignMark(side, 8));
            Label name = Menu.Words(grid, Sides.Name(side), 20, side == Sides.Own ? Menu.Ink : Sides.Colour(side).Lightened(0.35f), Look.Strong);
            (name.ClipText, name.TextOverrunBehavior, name.CustomMinimumSize) = (true, TextServer.OverrunBehavior.TrimEllipsis, new Vector2(176, 27));
            foreach (int value in (ReadOnlySpan<int>)[Course.WorthOf(battle.Match, side), now.VentsTaken[side], battle.Course.MostVents(side), now.LostInBattle[side], now.LostToWater[side]])
                Menu.Words(grid, $"{value:N0}", 20, ink, Look.Title).HorizontalAlignment = HorizontalAlignment.Right;
            int fell = battle.Course.FellAt[side];
            Menu.Words(grid, !bases ? "" : side == now.Winner ? T("won") : Look.Minutes(fell < 0 ? now.Tick : fell), 20, side == now.Winner ? Menu.Gold : ink, Look.Title).HorizontalAlignment = HorizontalAlignment.Right;
        }
    }

    /// <summary>One line in gold with at most two pieces of news.</summary>
    private void AddNews(VBoxContainer into)
    {
        HBoxContainer line = Menu.Row(Plate(into, "News"), 14); // no text
        Menu.Sign(line, "best", 28, Menu.Gold);
        Menu.Heading(line, T("New record"), 28, Menu.Gold);
        foreach (Best best in news.Take(2))
        {
            line.AddChild(new ColorRect { Color = new Color(Menu.Gold, 0.45f), CustomMinimumSize = new Vector2(2, 0), MouseFilter = MouseFilterEnum.Ignore });
            Menu.Words(line, InWords(best), 21, Menu.Ink, Look.Strong);
        }
    }

    private static PanelContainer Plate(VBoxContainer into, string name)
    {
        var plate = new PanelContainer { Name = name, MouseFilter = MouseFilterEnum.Ignore, SizeFlagsHorizontal = SizeFlags.ShrinkCenter };
        var style = new StyleBoxFlat { BgColor = new Color("2b1f07", 0.94f), BorderColor = Menu.Gold, ContentMarginLeft = 22, ContentMarginRight = 24, ContentMarginTop = 6, ContentMarginBottom = 7 };
        style.SetCornerRadiusAll(4);
        style.SetBorderWidthAll(2);
        plate.AddThemeStyleboxOverride("panel", style);
        into.AddChild(plate);
        return plate;
    }

    /// <summary>The medals that this match has brought, the hardest first. Up to three say what they were given for.</summary>
    private void AddMedals(VBoxContainer into, float wide, bool tight)
    {
        const int gap = 18;
        Medal[] shown = [.. medals.OrderByDescending(m => m.Rank).Take(medals.Length > 5 ? 4 : 5)];
        int more = medals.Length - shown.Length;
        float side = tight ? 88 : shown.Length > 3 ? 96 : 108, head = 118, rest = more > 0 ? 92 : 0;
        // As wide as the words need, but all together never wider than the panel below.
        float room = Mathf.Min((wide - 46 - head - gap - (more > 0 ? rest + gap : 0)) / shown.Length - gap - 2 - gap, side + 14 + 420) - side - 14;
        bool about = shown.Length <= 3;
        HBoxContainer line = Menu.Row(Plate(into, "Medals"), gap); // no text
        Label title = Menu.Heading(line, P(medals.Length, $"New\nmedal", $"{medals.Length} new\nmedals"), 34, Menu.Gold);
        title.AddThemeConstantOverride("line_spacing", -6);
        title.CustomMinimumSize = new Vector2(head, 0);
        foreach (Medal medal in shown)
        {
            line.AddChild(new ColorRect { Color = new Color(Menu.Gold, 0.45f), CustomMinimumSize = new Vector2(2, 0), MouseFilter = MouseFilterEnum.Ignore });
            HBoxContainer one = Menu.Row(line, 14);
            one.AddChild(new MedalPicture(medal, true) { CustomMinimumSize = new Vector2(side, side) });
            VBoxContainer words = Menu.Column(one, 0);
            words.SizeFlagsVertical = SizeFlags.ShrinkCenter;
            Label name = Menu.Heading(words, medal.Name, about ? 28 : 23);
            // A name of several words may take two lines when there is little room.
            (name.AutowrapMode, name.CustomMinimumSize) = (TextServer.AutowrapMode.WordSmart, new Vector2(room, 0));
            name.AddThemeConstantOverride("line_spacing", -4);
            Menu.Tag(words, RecordScreen.RankNames[(int)medal.Rank], MedalArt.Light(medal.Rank), 18);
            if (!about) continue;
            Label what = Menu.Words(words, medal.About, 18, new Color("e6dcc6"), wrap: room);
            what.AddThemeConstantOverride("line_spacing", -1);
        }
        if (more == 0) return;
        line.AddChild(new ColorRect { Color = new Color(Menu.Gold, 0.45f), CustomMinimumSize = new Vector2(2, 0), MouseFilter = MouseFilterEnum.Ignore });
        Label others = Menu.Heading(line, P(more, $"and {more}\nmore", $"and {more}\nmore"), 26, Menu.Gold);
        others.AddThemeConstantOverride("line_spacing", -4);
        (others.HorizontalAlignment, others.CustomMinimumSize) = (HorizontalAlignment.Center, new Vector2(rest, 0));
    }

    // Of several enemies the best one, as the record counts it.
    private BotLevel? Level => battle.Match.Setup.Players.Where(p => p.Side != battle.Match.Setup.Players[Battle.Player].Side).Max(p => p.Computer);

    private string LevelName => Level is { } level ? MatchChoice.NameOf(level) : "";

    private string InWords(Best best) => best.Kind switch
    {
        BestKind.Waves => T($"Best wave on {LevelName} at {battle.Match.Setup.Map}: {best.Count}"),
        BestKind.FirstWin => T("Your first victory"),
        BestKind.FirstOnLevel => T($"Your first win on {LevelName}"),
        BestKind.Faster => T($"Fastest win on {LevelName} at {battle.Match.Setup.Map}: {Records.Time(battle.Now.Tick / (double)Tide.TicksPerSecond)} (old best {Records.Time(best.Before!.Seconds)})"),
        _ => P(best.Count, $"{best.Count:N0} wins in a row, your longest streak yet", $"{best.Count:N0} wins in a row, your longest streak yet"),
    };

    // How it was decided, and what the sea had to do with it. Only what the figures say.
    private string Reason(bool won, Snapshot now)
    {
        if (now.Wave is { } wave) return ReasonOf(wave);
        string who = Sides.Many ? Sides.FullName(now.Winner) : T("The enemy");
        int points = battle.Match.PointsToWin, others = Sides.Count - 1;
        if (Sides.Many && !won)
        {
            string place = Place(Array.IndexOf(battle.Course.Ranking(battle.Match), Sides.Own));
            return battle.Base != null ? T($"{who} is the last team that still stands. You came {place} of {Sides.Count}")
                : P(points, $"{who} was the first to {points:N0} points. You came {place} of {Sides.Count}", $"{who} was the first to {points:N0} points. You came {place} of {Sides.Count}");
        }
        if (Sides.Many && battle.Base != null) return P(others, $"You outlived {others} other teams", $"You outlived {others} other teams");
        return battle.Base != null
            ? won ? T("You destroyed the enemy base") : T("The enemy destroyed your base")
            : won ? P(points, $"You were the first to {points:N0} points", $"You were the first to {points:N0} points") : P(points, $"The enemy was the first to {points:N0} points", $"The enemy was the first to {points:N0} points");
    }

    private string Tip(bool won, Snapshot now)
    {
        int me = Sides.Own;
        int Most(int[] of) => of.Where((_, side) => side != me).Max(); // of the others
        if (!battle.Tides.Still && now.LostToWater[me] > 0 && now.LostToWater[me] * 4 >= now.LostInBattle[me]) return P(now.LostToWater[me], $"The sea took {now.LostToWater[me]} units.", $"The sea took {now.LostToWater[me]} units.") + " " + T($"Press {Keys.Name(Act.Army)}, then {Keys.Name(Act.Retreat)}, when the sea comes.");
        if (now.Wave is { } wave) return TipOf(wave, now);
        if (battle.Base != null && Course.WorthOf(battle.Match, me) < Most([.. Enumerable.Range(0, Sides.Count).Select(side => Course.WorthOf(battle.Match, side))])) return T("You had less money. Take more vents early.");
        if (now.VentsTaken[me] < Most(now.VentsTaken)) return T("You had fewer vents. Send fast units to vents at the start.");
        if (now.LostInBattle[me] > Most(now.LostInBattle)) return T("You lost more units. Attack with bigger groups.");
        if (won && battle.Level < BotLevel.Admiral) return T($"Clear win. Try {MatchChoice.NameOf(battle.Level + 1)}.");
        return won ? T("Well done! Try another country.") : battle.Tides.Still ? T("Attack where the enemy is weak.") : T($"Hold {Keys.Name(Act.TidePreview)} to see what floods next.");
    }

    /// <summary>The flag of the winner over a wave, the word, and how it came to that.</summary>
    private sealed partial class Banner(bool won, Nation? own, Nation? victor, string reason) : Control
    {
        private double _clock;

        public override void _Ready() => (MouseFilter, TextureFilter) = (MouseFilterEnum.Ignore, TextureFilterEnum.LinearWithMipmaps);
        public override void _Process(double delta) { _clock += delta; QueueRedraw(); }

        public override void _Draw()
        {
            float middle = Size.X / 2, top = Size.Y - 268;
            Color light = won ? Menu.Gold : new Color("ff8a75"), dark = new(0.010f, 0.030f, 0.048f, 0.84f), clear = new(dark, 0);
            // A dark band over the whole width, which fades out at both sides.
            float left = -GlobalPosition.X, right = left + GetViewportRect().Size.X;
            DrawPolygon([new(left, top + 62), new(middle, top + 62), new(middle, Size.Y), new(left, Size.Y)], [clear, dark, dark, clear]);
            DrawPolygon([new(middle, top + 62), new(right, top + 62), new(right, Size.Y), new(middle, Size.Y)], [dark, clear, clear, dark]);
            foreach (float y in (ReadOnlySpan<float>)[top + 62, Size.Y - 1])
            {
                DrawPolygon([new(middle - 700, y), new(middle, y), new(middle, y + 2), new(middle - 700, y + 2)], [new Color(light, 0), light, light, new Color(light, 0)]);
                DrawPolygon([new(middle, y), new(middle + 700, y), new(middle + 700, y + 2), new(middle, y + 2)], [light, new Color(light, 0), new Color(light, 0), light]);
            }
            Wave(top + 74, 15, 2.2f, 0.55f);
            Wave(top + 88, 9, 1.6f, 0.30f);
            if ((won ? own : victor) is { } winner)
            {
                var room = new Rect2(middle - 98, top - 8, 196, 118);
                Vector2 size = winner.Flag.GetSize();
                size *= Math.Min(room.Size.X / size.X, room.Size.Y / size.Y);
                var flag = new Rect2(room.GetCenter() - size / 2, size);
                DrawRect(flag.Grow(9), new Color(0, 0, 0, 0.45f));
                DrawRect(flag.Grow(6), Menu.Dark);
                DrawTextureRect(winner.Flag, flag, false);
                DrawRect(flag.Grow(5), light, false, 3);
            }
            string word = won ? T("YOU ARE VICTORIOUS!") : T("YOU ARE DEFEATED");
            int tall = Math.Min(118, (int)(118 * Math.Min(Size.X, GetViewportRect().Size.X) * 0.9f / Look.Wide(word, 118, Look.Title)));
            if (Language.Rtl) tall = Math.Min(tall, 88); // letters that go below the line need their place
            int up = Language.Rtl ? 14 : 0;
            Look.Plain(this, new Vector2(middle, top + 219 - up), word, tall, new Color(0, 0, 0, 0.8f), HorizontalAlignment.Center, Look.Title);
            Look.Plain(this, new Vector2(middle, top + 215 - up), word, tall, light, HorizontalAlignment.Center, Look.Title);
            Look.Plain(this, new Vector2(middle, top + 252), reason, Menu.Letters(reason, 24, Size.X - 40, Look.Strong), Menu.Ink, HorizontalAlignment.Center, Look.Strong);

            // The tide runs in from both sides towards the flag.
            void Wave(float y, float high, float wide, float strength)
            {
                foreach (int side in (ReadOnlySpan<int>)[-1, 1])
                {
                    var line = new Vector2[61];
                    var colours = new Color[61];
                    for (int n = 0; n <= 60; n++)
                    {
                        float away = n / 60f;
                        line[n] = new Vector2(middle + side * (120 + away * 430), y + high * 0.5f * Mathf.Sin(away * 26 + (float)_clock * 2.4f) * (1 - away * 0.6f));
                        colours[n] = new Color(Menu.Sea, strength * (1 - away));
                    }
                    DrawPolylineColors(line, colours, wide * 1.6f, true);
                }
            }
        }
    }

    /// <summary>Points or brine-fire of all teams from the start to the end, and behind them the sea: it shows at which tide somebody got ahead.</summary>
    private sealed partial class Chart(Course course, SeaClock tides) : Control
    {
        public override void _Ready() => MouseFilter = MouseFilterEnum.Ignore;

        public override void _Draw()
        {
            Look.Turn(this);
            if (course.Moments.Count < 2) return;
            const float foot = 24;
            var box = new Rect2(0, 0, Size.X, Size.Y - foot);
            float end = course.Moments[^1].Tick, most = Math.Max(1, course.Moments.Max(m => m.Worth.Max())) * 1.12f;
            DrawRect(box, new Color(0, 0, 0, 0.30f));
            // The tide, one wave for every cycle. High water has its name.
            var sea = new List<Vector2>();
            for (int n = 0; n <= 160; n++) sea.Add(new Vector2(box.Size.X * n / 160, box.End.Y - 2 - (box.Size.Y - 30) * tides.Level((int)(end * n / 160)) / Tide.FloodLevel));
            DrawColoredPolygon([.. sea, box.End, new Vector2(0, box.End.Y)], new Color("2e9be0", 0.17f));
            DrawPolyline([.. sea], new Color(Menu.Sea, 0.35f), 1.5f, true);
            for (int from = Tide.FloodAt * tides.Slower; !tides.Still && from < end; from += tides.Cycle)
            {
                float middle = (from + Math.Min(end, from + (Tide.FallingAt - Tide.FloodAt) * tides.Slower)) / 2 / end * box.Size.X;
                if (middle > 30 && middle < box.Size.X - 30) Look.Plain(this, new Vector2(middle, 21), T("HIGH WATER"), 17, new Color(Menu.Sea, 0.8f), HorizontalAlignment.Center, Look.Title);
            }
            // Minutes along the foot.
            int step = end > 12 * 60 * Tide.TicksPerSecond ? 5 : 2;
            for (int minute = step; minute * 60 * Tide.TicksPerSecond < end * 0.97f; minute += step)
            {
                float x = minute * 60 * Tide.TicksPerSecond / end * box.Size.X;
                DrawRect(new Rect2(x, 0, 1, box.Size.Y), new Color(1, 1, 1, 0.09f));
                Look.Plain(this, new Vector2(x, Size.Y - 5), T($"{minute} min"), 17, new Color("d3e2ea"), HorizontalAlignment.Center);
            }
            foreach (int side in Enumerable.Range(0, Sides.Count).OrderBy(s => s == Sides.Own ? 1 : 0).ThenByDescending(s => s))
            {
                int until = course.FellAt[side] < 0 ? int.MaxValue : course.FellAt[side]; // who is out has no line any more
                Vector2[] line = [.. course.Moments.Where((m, n) => n < 2 || m.Tick <= until).Select(m => new Vector2(m.Tick / end * (box.Size.X - 8), box.End.Y - 3 - (box.Size.Y - 6) * m.Worth[side] / most))];
                DrawPolyline(line, new Color(Menu.Dark, 0.8f), Sides.Many ? 5 : 7, true);
                DrawPolyline(line, Sides.Colour(side), Sides.Many ? 2.8f : 3.5f, true);
                if (Sides.Many) { Sides.Draw(this, line[^1], 6.5f, side); continue; }
                DrawCircle(line[^1], 6, Menu.Dark, true, -1, true);
                DrawCircle(line[^1], 4.5f, Sides.Colour(side), true, -1, true);
            }
            DrawRect(box, new Color(0.55f, 0.75f, 0.84f, 0.3f), false, 1);
        }
    }

    private sealed partial class Share(float share, Color colour, bool fromRight) : Control
    {
        public override void _Draw()
        {
            Look.Turn(this);
            var box = new Rect2(0, Size.Y / 2 - 5, Size.X, 10);
            DrawRect(box, new Color(1, 1, 1, 0.08f));
            float wide = box.Size.X * share;
            DrawRect(new Rect2(fromRight ? box.End.X - wide : box.Position.X, box.Position.Y, wide, box.Size.Y), colour);
        }
    }
}

/// <summary>For the people who test the game: three questions, and everything about the match as a text to send.</summary>
public sealed partial class NotesScreen(string facts, int number) : Control
{
    public event Action? Closed;
    private readonly Dictionary<string, string> _chosen = [];

    public override void _Ready()
    {
        SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        (Control root, VBoxContainer body) = Menu.Screen("", T("Send feedback"), T("Three questions"), true, 0.86f);
        AddChild(root);
        VBoxContainer panel = Menu.Panel(body, 16);
        panel.GetParent<Control>().SizeFlagsHorizontal = SizeFlags.ShrinkBegin;
        Menu.Words(panel, facts, 19, new Color("d3e2ea"));
        Menu.Line(panel);
        Ask(T("Was the moving sea fun?"), [T("1 annoying"), "2", "3", "4", T("5 great")]);
        Ask(T("Were you ever just waiting?"), [T("Often"), T("Sometimes"), T("Rarely"), T("Never")]);
        Ask(T("Do you want to play again now?"), [T("Yes"), T("Maybe later"), T("No")]);
        HBoxContainer row = Menu.Row(body);
        Menu.Key(row, T("Back"), () => Closed?.Invoke(), 170, 56, size: 22, icon: "back");
        Button copy = null!;
        copy = Menu.Key(row, T("Copy"), () =>
        {
            DisplayServer.ClipboardSet(T($"Tidebreak Wars tide test, match {number}") + $"\n{facts}\n{string.Join("\n", _chosen.Select(a => $"{a.Key} {a.Value}"))}");
            copy.Text = T("COPIED");
        }, 220, 56, Menu.Kind.Main, 24);

        void Ask(string question, string[] answers)
        {
            _chosen[question] = T("(no answer)");
            HBoxContainer line = Menu.Row(panel, 16);
            Menu.Words(line, question, 19).CustomMinimumSize = new Vector2(330, 0);
            Menu.Choice(line, answers, -1, n => _chosen[question] = answers[n], 124);
        }
    }
}

/// <summary>The game, and the people behind its music, sounds, voices and letters.</summary>
public sealed partial class CreditsScreen : Control
{
    public event Action? Closed;

    public override void _Ready()
    {
        SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        (Control root, VBoxContainer body) = Menu.Screen("flood", T("Credits"), "", dark: 0.62f);
        AddChild(root);
        // The words of the file stay as they are: the licences ask for them. Only the list of tracks is taken apart.
        string[] texts = Godot.FileAccess.GetFileAsString("res://sounds/credits.txt").Trim().Split("\n\n");
        HBoxContainer both = Menu.Row(body, 18);
        both.SizeFlagsVertical = SizeFlags.ExpandFill;

        // The game itself, in the middle of its panel like a title page.
        VBoxContainer left = Menu.Panel(both, 6, Menu.Tight ? 520 : 600, sides: 34, above: 28);
        Menu.Gap(left);
        left.AddChild(new Emblem { CustomMinimumSize = new Vector2(190, 190), SizeFlagsHorizontal = SizeFlags.ShrinkCenter });
        Middle(Menu.Heading(left, T("Tidebreak"), 78));
        Middle(Menu.Heading(left, T("W A R S"), 38, Menu.Gold));
        Middle(Menu.Words(left, T($"Version {Main.Version}"), 20, new Color("d3e2ea")));
        Middle(Menu.Words(left, "github.com/DevWael/tidebreak-wars", 20, new Color("d3e2ea")));
        Menu.Gap(left);
        Menu.Line(left);
        left.AddChild(new Control { CustomMinimumSize = new Vector2(0, 8) });
        Middle(Menu.Tag(left, T("Made with"), Menu.Gold, 20));
        Middle(Menu.Heading(left, "Godot Engine", 30)); // no text
        Middle(Menu.Words(left, "godotengine.org", 18, new Color("d3e2ea")));

        VBoxContainer right = Menu.Panel(both, 4, 0, true, 44, Menu.Tight ? 14 : 30);
        string[] music = texts[0].Trim().Split('\n');
        Part("note", T("Music"), "Kevin MacLeod"); // no text
        foreach (string line in music)
        {
            if (!line.StartsWith('"')) { Text(line); continue; }
            var tracks = new GridContainer { Columns = 3, MouseFilter = MouseFilterEnum.Ignore };
            tracks.AddThemeConstantOverride("h_separation", 20);
            tracks.AddThemeConstantOverride("v_separation", Menu.Tight ? 2 : 8);
            Inset(Menu.Tight ? 6 : 12).AddChild(tracks);
            foreach (string track in line.Split("\", \"").Select(t => t.Trim('"'))) Menu.Words(tracks, track, 22, Menu.Ink, Look.Strong).SizeFlagsHorizontal = SizeFlags.ExpandFill;
        }
        (string Icon, string Part, string Name)[] parts = [("attack", T("Sound effects"), "OpenAI, Sonniss"), ("person", T("Voices"), "OpenAI, Kokoro-82M")]; // no text
        for (int n = 1; n < texts.Length; n++)
        {
            Between();
            Part(n <= parts.Length ? parts[n - 1].Icon : "flag", n <= parts.Length ? parts[n - 1].Part : T("Also"), n <= parts.Length ? parts[n - 1].Name : "");
            Text(texts[n].Trim());
        }
        Between();
        Part("book", T("Typeface"), "Barlow"); // no text
        Text(Language.Now.Fonts is { } letters ? $"Barlow: The Barlow Project Authors. {(letters == "NotoSansSC" ? "Noto Sans SC: Adobe" : $"{letters}: The {letters} Project Authors")}. SIL Open Font License 1.1." : "By The Barlow Project Authors (SIL Open Font License 1.1)."); // no text
        Between();
        Part("flag", T("Flags"), "Wikimedia Commons"); // no text
        Text(T("Drawings in the public domain."));
        HBoxContainer foot = Menu.Row(body);
        Menu.Key(foot, T("Back"), () => Closed?.Invoke(), 170, 56, size: 22, icon: "back");

        static void Middle(Label label) => label.HorizontalAlignment = HorizontalAlignment.Center;

        // The parts share the height of the panel evenly.
        void Between() { Menu.Gap(right); Menu.Line(right); Menu.Gap(right); }

        void Part(string icon, string part, string name)
        {
            HBoxContainer row = Menu.Row(right, 16);
            Menu.Sign(row, icon, 30, Menu.Sea);
            Label tag = Menu.Tag(row, part, Menu.Gold, 21);
            tag.CustomMinimumSize = new Vector2(150, 0);
            Menu.Heading(row, name, Menu.Tight && !Language.IsEnglish ? 23 : 30);
        }

        MarginContainer Inset(int above)
        {
            bool close = Menu.Tight && !Language.IsEnglish; // the letters of other languages are higher
            var edges = new MarginContainer { MouseFilter = MouseFilterEnum.Ignore };
            foreach ((string side, int wide) in (ReadOnlySpan<(string, int)>)[(Language.Rtl ? "right" : "left", close ? 60 : 212), ("top", above), ("bottom", above)]) edges.AddThemeConstantOverride("margin_" + side, wide);
            right.AddChild(edges);
            return edges;
        }

        void Text(string text) => Menu.Words(Inset(0), text, 18, new Color("d3e2ea"), wrap: 400).AddThemeConstantOverride("line_spacing", Menu.Tight && !Language.IsEnglish ? 0 : 5);
    }
}
