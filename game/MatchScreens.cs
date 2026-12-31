using Godot;
using TidebreakWars.Record;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

/// <summary>A match that stands still: what to do now, and how it stands.</summary>
public sealed partial class PauseScreen(Battle battle) : Control
{
    public event Action? Resume, Save, Load, Restart, Options, Help, Leave, Finish, Photo, GiveUp;
    /// <summary>What the key to leave says and whether it is red, and whether the key to begin anew is, for the self-test.</summary>
    internal (string Says, bool Red, bool RestartRed) Ends { get; private set; }

    public override void _Ready()
    {
        SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        Control root = Menu.Ground("", true, Menu.OverBattle);
        AddChild(root);
        var centre = new CenterContainer { MouseFilter = MouseFilterEnum.Ignore };
        centre.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        root.AddChild(centre);
        // One window as in the menus: its name, what can be done and how it stands, and the foot with the golden key.
        VBoxContainer all = Menu.Panel(centre, 16, sides: 32, above: Menu.Tight ? 20 : 28);
        HBoxContainer head = Menu.Row(all, 16);
        head.AddChild(new Emblem { CustomMinimumSize = new Vector2(58, 58) });
        Menu.Heading(head, battle.Together != null ? T("Menu") : T("Paused"), Kit.Great).SizeFlagsHorizontal = SizeFlags.ExpandFill;
        if (battle.CanPhoto)
        {
            Button shot = Menu.Key(head, "", () => Photo?.Invoke(), Kit.High, Kit.High, icon: "camera");
            (shot.Name, shot.TooltipText, shot.SizeFlagsVertical) = ("Photo", $"{T("Photo mode")}  {Game.Keys.Name(Act.Photo)}", SizeFlags.ShrinkCenter); // no text
        }
        Menu.Line(all);
        HBoxContainer both = Menu.Row(all, 32);
        VBoxContainer left = Menu.Column(both, 12);
        if (battle.Race == null) Entry(left, T("Save"), "", () => Save?.Invoke(), Menu.Kind.Plain, "disk");
        if (battle.Together == null && battle.Race == null) Entry(left, T("Load"), "", () => Load?.Invoke(), Menu.Kind.Plain, "folder");
        if (battle.Together is { Watches: false } && battle.Race == null) _pause = Entry(left, Rests, Game.Keys.Short(Act.Freeze), battle.Freeze, Menu.Kind.Plain, "pause"); // the match goes on behind this window, unless somebody stops it for all
        Entry(left, T("Settings"), "", () => Options?.Invoke(), Menu.Kind.Plain, "gear");
        Entry(left, T("How to play"), "", () => Help?.Invoke(), Menu.Kind.Plain, "book");
        if (battle.Now.Wave is { Won: true }) Entry(left, T("Stop as the winner"), P(battle.Now.Wave.Survived, $"{battle.Now.Wave.Survived} waves", $"{battle.Now.Wave.Survived} waves"), () => Finish?.Invoke(), Menu.Kind.Plain, "best");

        Snapshot now = battle.Now;
        VBoxContainer right = Menu.Column(both, 12);
        right.CustomMinimumSize = new Vector2(660, 0);
        HBoxContainer title = Menu.Row(right, 16);
        Menu.Heading(title, battle.Mission?.Title ?? battle.Match.Setup.Map, Kit.Page).SizeFlagsHorizontal = SizeFlags.ExpandFill;
        Menu.Words(title, battle.Mission != null ? T("Mission") : MatchChoice.KindOf(battle.Match.Setup), Kit.Text, Kit.Quiet);
        if (DailyFace.TwistsOf(battle.Match.Setup) is not "" and var special) Menu.Words(right, special, Kit.Text, Kit.Changed);
        if (Sides.Many || battle.Match.Players.Length > 2) TeamList.Add(right, battle, 3);
        else if (battle.Nation is { } own && battle.EnemyNation is { } enemy)
        {
            HBoxContainer sides = Menu.Row(right, 14);
            Side(sides, own, Sides.Ink(Sides.Colour(Sides.Own)));
            Menu.Heading(sides, T("vs"), 22, Menu.Quiet);
            Side(sides, enemy, Sides.Ink(Sides.Colour(1 - Sides.Own)));
        }
        Menu.Line(right);
        Fact("attack", T("Your goal"), battle.Mission != null ? now.Duty is { } goal ? T(goal.Text) : "–" : now.Wave != null ? now.Wave.Won ? T("Hold out as long as you can") : P(Survival.Goal, $"Hold out against {Survival.Goal} waves", $"Hold out against {Survival.Goal} waves") : now.Harbour != null ? T("Hold the harbour for 10 minutes") : battle.Match.Setup.Leader is >= 0 and var leads && battle.Match.World.SideOf(leads) != Sides.Own ? T($"Destroy the base of {T(Commanders.Commander.Of(battle.Match.Setup.Players[leads].Country)!.Name)}: then all give up") : battle.Base != null ? Sides.Many ? T("Destroy all other teams") : T("Destroy the enemy base") : P(battle.Match.PointsToWin, $"Hold vents: {battle.Match.PointsToWin:N0} points win", $"Hold vents: {battle.Match.PointsToWin:N0} points win"));
        int ours = now.Owner.Count(o => o == Sides.Own), free = now.Owner.Count(o => o < 0), theirs = now.Owner.Length - ours - free;
        // Up to nine are one block each, in the colours of who has them. More are counted.
        HBoxContainer vents = Fact("vent", T("Vents"), now.Owner.Length <= 9 ? "" : Sides.Many ? T($"{ours} yours, {theirs} of the others, {free} free") : T($"{ours} yours, {theirs} the enemy's, {free} free"));
        if (now.Owner.Length <= 9) foreach (int owner in now.Owner.OrderBy(o => o == Sides.Own ? 0 : o < 0 ? 1 : 2 + o))
            vents.AddChild(new ColorRect { Color = owner >= 0 ? Sides.Colour(owner) : new Color(1, 1, 1, 0.25f), CustomMinimumSize = new Vector2(16, 20), SizeFlagsVertical = SizeFlags.ShrinkCenter, MouseFilter = MouseFilterEnum.Ignore });
        int best = Enumerable.Range(0, now.Score.Length).Where(side => side != Sides.Own).MaxBy(side => now.Score[side]), others = now.Out.Where((o, side) => !o && side != Sides.Own).Count();
        if (battle.Base == null) Fact("flag", T("Points"), T($"You {now.Score[Sides.Own]:N0}, {Sides.TheEnemy(best)} {now.Score[best]:N0}"));
        Fact("person", T("Enemy"), battle.Together != null ? battle.EnemyName : battle.Mission != null ? battle.Levels : now.Wave is { } wave ? T($"Wave {wave.Wave}, {wave.Survived} survived, {battle.Levels}") : Sides.Many ? P(others, $"{others} teams, the computer, {battle.Levels}", $"{others} teams, the computer, {battle.Levels}") : T($"The computer, {battle.Levels}"));
        _sea = Fact("wave", T("Sea"), SeaNow).GetChildren().OfType<Label>().Last();

        Menu.Line(all);
        HBoxContainer foot = Menu.Row(all, 12);
        // Red is only what is really lost. Of all else the key says before the press that it is saved: Main.SaveBeforeTheEnd does it, with friends too. A sharp battle begins anew without a save.
        string kept = battle.WorthSaving ? T("Saved by itself") : battle.IsLostWithoutSave ? T("This match is not saved") : "";
        Menu.Kind ends = battle.IsLostWithoutSave ? Menu.Kind.Danger : Menu.Kind.Plain;
        Ends = (kept, ends == Menu.Kind.Danger, battle.CanRetry || ends == Menu.Kind.Danger);
        if (battle.Together == null) Entry(foot, battle.Mission != null ? T("Restart mission") : T("Restart match"), battle.CanRetry ? Game.Keys.Short(Act.Support) : "", () => Restart?.Invoke(), battle.CanRetry ? Menu.Kind.Danger : ends, "again", battle.CanRetry ? "" : kept);
        if (battle.Together is { IsHost: true, Setup.War: not 0 }) Entry(foot, T("Give up"), "", () => GiveUp?.Invoke(), Menu.Kind.Danger, "flag").Name = "GiveUpRound"; // for all: they are on the map again
        Entry(foot, battle.Race != null ? T("Back to the table") : T("Leave the match"), "", () => Leave?.Invoke(), ends, "door", kept).Name = "Leave"; // no text
        Menu.Gap(foot);
        Entry(foot, T("Resume"), T("Esc"), () => Resume?.Invoke(), Menu.Kind.Main, "");

        Button Entry(Container into, string name, string about, Action press, Menu.Kind kind, string icon, string below = "")
        {
            bool main = kind == Menu.Kind.Main;
            Button key = Menu.Key(into, name, press, main ? 330 : into == left ? 380 : 310, main || below != "" ? Kit.Tall : Kit.High, kind, main ? Kit.Page : Kit.Text, icon);
            key.SizeFlagsVertical = SizeFlags.ShrinkCenter;
            if (!main) key.Alignment = HorizontalAlignment.Left;
            if (below != "")
            {
                foreach (string state in (ReadOnlySpan<string>)["normal", "hover", "pressed", "hover_pressed", "disabled"]) if (key.GetThemeStylebox(state) is var plate) (plate.ContentMarginTop, plate.ContentMarginBottom) = (0, 22); // no text
                Slab.Under(key, below, 16 + Kit.Letters(Kit.Text) * 1.15f + 10, 10, 5, kind == Menu.Kind.Danger ? Kit.Rest : Kit.Quiet, Look.Strong);
            }
            if (about == "") return key;
            Label label = Menu.Words(key, about, Kit.Small, main ? Kit.Ground : Kit.Quiet, kind == Menu.Kind.Plain ? null : Look.Strong);
            if (about == T("Esc")) Pad.Follow(label, about);
            label.HorizontalAlignment = HorizontalAlignment.Right;
            label.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
            label.OffsetRight = -18;
            return key;
        }

        HBoxContainer Fact(string icon, string name, string text)
        {
            HBoxContainer line = Menu.Row(right, 12);
            Menu.Sign(line, icon, 22, Menu.Sea);
            Label label = Menu.Tag(line, name);
            label.CustomMinimumSize = new Vector2(120, 0);
            if (text != "") Menu.Words(line, text, Kit.Text);
            return line;
        }
    }

    // ---- A match together goes on behind the window ----

    private Label? _sea;
    private Button? _pause;
    private string Rests => battle.Together is { PausedBy: >= 0 } ? T("Go on") : T("Pause", "match");

    private string SeaNow
    {
        get
        {
            SeaClock clock = battle.Tides;
            int tick = battle.Now.Tick;
            string left = Look.Minutes(clock.TicksToNextPhase(tick) + Tide.TicksPerSecond - 1);
            return clock.Still ? T("No tide in this match") : clock.Phase(tick) switch { TidePhase.Ebb => T($"The sea returns in {left}"), TidePhase.Rising => T($"High water in {left}"), TidePhase.Flood => T($"The sea leaves in {left}"), _ => T($"Low water in {left}") };
        }
    }

    public override void _Process(double delta)
    {
        if (battle.Together == null || !IsInstanceValid(battle)) return;
        if (_sea != null && SeaNow is var sea && _sea.Text != sea) _sea.Text = sea;
        if (_pause != null && Shown(Rests).Caps() is var rests && _pause.Text != rests) _pause.Text = rests;
    }

    /// <summary>A flag in a frame that has the same size for every country.</summary>
    internal sealed partial class FlagFrame(Nation nation) : Control
    {
        public Nation Nation => nation;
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
        Menu.Heading(panel, T("You are out"), Kit.Great, Kit.Enemy);
        if (all) Menu.Words(panel, T($"You came {ResultScreen.Place(rank - 1)} of {Sides.Count}."), Kit.Text, wrap: 560);
        Menu.Line(panel);
        Menu.Tag(panel, all ? P(rank - 1, $"{rank - 1} teams fight on", $"{rank - 1} teams fight on") : T("Your allies fight on"), Kit.Rest, Kit.Text);
        TeamList.Add(panel, battle, 3);
        Menu.Line(panel);
        // A battle of a war is not lost by leaving: it stands open on the map, from the last save.
        if (battle.Match.Setup.War != 0 && battle.Together == null && Conquests.Current?.HasMark(battle.Match.Setup.War) == true) Menu.Words(panel, T("If you leave, this battle waits on the map"), Kit.Text, Kit.Quiet, wrap: 560).Name = "Waits";
        HBoxContainer row = Menu.Row(panel, 14);
        Menu.Key(row, T("Leave"), () => Leave?.Invoke(), 200, Kit.High, size: Kit.Text, icon: "door").SizeFlagsVertical = SizeFlags.ShrinkCenter;
        Menu.Gap(row);
        Menu.Key(row, T("Watch"), () => Watch?.Invoke(), 330, Kit.Tall, Menu.Kind.Main, Kit.Page);
    }
}

/// <summary>Who won, and how the match went. Most of it is in ResultScreen.Story.cs.</summary>
/// <param name="news">What this match did better than all before it, or nothing.</param>
public sealed partial class ResultScreen(Battle battle, Best[] news, Medal[] medals) : Control
{
    public event Action? Elsewhere, Again, Harder, Easier, Home, Change, Rivals, Calendar, Notes, Film;
    /// <summary>For pictures.</summary>
    internal void PressAgain() => Again?.Invoke();

    public override void _Ready()
    {
        SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        Snapshot now = battle.Now;
        bool won = battle.Won, tight = Menu.Tight;
        Control root = Behind(won);
        AddChild(root);
        VBoxContainer all = Page(root, tight);
        all.AddChild(new Headline(won, SaysItself(battle) ? "" : Reason(battle), battle.Verdict) { CustomMinimumSize = new Vector2(0, Headline.High(tight)) });
        Menu.Gap(all);
        if (battle.Mission is { } mission) { BuildMission(mission, won, root, all); return; }
        VBoxContainer panel = Table(all);
        ComeUp((Control)panel.GetParent(), 0);
        // One table for all of it, each fact once: how it stands, what is new, the whole match in one line, and last what he says.
        HBoxContainer story = AddPoints(panel, now, tight);
        AddNew(panel, tight);
        if (!Sides.Many) panel.MoveChild(story, -1);
        AddBane(panel, tight);
        if (battle.LastWord != null) AddLastWord(panel);
        // With large text the news need the room of the tip.
        if (Records.Book.Unsaved) AddTrouble(); // who quits now loses this match

        // After a win the next level is the better match, after a defeat the same one again. After the first one of a beginner it is a new coast on the same level.
        bool chance = MatchChoice.Enemy == MatchChoice.Any; // then every match draws another country
        bool teams = battle.Match.Players.Length > 2; // those come again as they were
        bool daily = battle.Match.Setup.Day != 0, coast = battle.Match.Setup.War != 0 && (battle.Together != null || Conquests.Current?.HasMark(battle.Match.Setup.War) == true), first = Newcomer.IsEased(battle.Match.Setup), harder = won && battle.CanBeHarder && !first && !daily && battle.Together == null, mixed = battle.Match.Setup.Players.Where(p => p.Side != battle.Side && p.Computer != null).Select(p => p.Computer).Distinct().Count() > 1;
        // At the left the way out and what few people need, at the right the next match.
        SlabFoot steel = Steel(root, T("Main menu"), 0.25f);
        if (Film != null && Opened == null) steel.Small(T("Film"), "film", () => Film!()); // else it is on the page of the story
        if (coast) { steel.Begin(T("To the map"), () => Onward?.Invoke()); return; } // the war goes on, whoever has won
        if (daily) { if (!won) steel.Small(T("Calendar"), "clock", () => Calendar?.Invoke()); } // a day is what it is
        else if (RivalMatch.Of(battle.Match.Setup) != null) steel.Small(T("Rivals"), "person", () => Rivals?.Invoke());
        else if (battle.Together == null && !first) steel.Small(T("Change set-up"), "gear", () => Change?.Invoke());
        if (!(first && won)) // there the next match is what counts
        {
            // In the upper corner, out of the way of the next match.
            var corner = new HBoxContainer();
            root.AddChild(corner);
            Button notes = Menu.Link(corner, T("Send feedback"), () => Notes?.Invoke());
            (notes.Name, notes.Icon) = ("Feedback", Icons.Get(Icons.Way("pen"), 48)); // no text
            notes.AddThemeConstantOverride("icon_max_width", 20);
            notes.AddThemeConstantOverride("h_separation", 8);
            notes.AddThemeColorOverride("icon_normal_color", Kit.Quiet);
            notes.CustomMinimumSize = new Vector2(0, Kit.Low);
            corner.SetAnchorsAndOffsetsPreset(LayoutPreset.TopRight, LayoutPresetMode.Minsize, 24);
        }
        Menu.Gap(steel.Keys);
        bool again = !harder && !(first && won) && !(daily && won); // a day that is won is done: the others wait in the calendar
        string anew = battle.Together != null ? T("To the table") : T("Play again");
        // Who has lost can take one level less. That is quiet: the same match again is what counts.
        if (!won && !first && !daily && battle.Together == null && !mixed && battle.Level > BotLevel.Easy) steel.Small(T($"Play on {MatchChoice.NameOf(battle.Level - 1)}"), "play", () => Easier?.Invoke()).Name = "Easier"; // no text
        if (again) steel.Begin(anew, () => Again?.Invoke()); else steel.Small(anew, battle.Together != null ? "person" : "again", () => Again?.Invoke());
        if (first && won) steel.Begin(T("New coast"), () => Elsewhere?.Invoke());
        if (daily && won) steel.Begin(T("Calendar"), () => Calendar?.Invoke());
        if (Follows is { } next && Commanders.Commander.Of(next.Country) is { } who) steel.Begin(T($"Next: {who.Name}"), () => NextRival?.Invoke(next));
        else if (harder) steel.Begin(mixed ? T("Play on, harder") : T($"Play on {MatchChoice.NameOf(battle.Level + 1)}"), () => Harder?.Invoke());

        void AddTrouble()
        {
            Menu.Line(panel);
            HBoxContainer tip = Menu.Row(panel, 14);
            Menu.Heading(tip, T("Your record"), 22, Menu.Gold).SizeFlagsVertical = SizeFlags.ShrinkBegin;
            Menu.Words(tip, Records.Trouble, 20, wrap: 1200);
        }
    }

    /// <summary>The foot: first the way out, then what few people need, and the next match as the golden key.</summary>
    private SlabFoot Steel(Control root, string home, float late)
    {
        SlabFoot steel = SlabFoot.On(root);
        ComeUp(steel, late);
        steel.Small(home, "back", () => Home?.Invoke()).Name = "Home"; // no text
        return steel;
    }

    /// <summary>A quiet line between two blocks of one strip.</summary>
    private static ColorRect Rule() => new() { Color = Look.Line, CustomMinimumSize = new Vector2(2, 0), MouseFilter = MouseFilterEnum.Ignore };

    /// <summary>The panel of the column.</summary>
    private static VBoxContainer Table(Container into) => Menu.Panel(into, Menu.Tight ? 8 : 12, WideTable, sides: Edge, above: Menu.Tight ? 16 : 20);
    private const int Edge = 32;

    private void AddLastWord(Container into)
    {
        if (battle.LastWord is { } word) into.AddChild(new LastWordCard(word, battle.Commanders) { InWar = WarWord(word), Rival = RivalTalk.After(battle, word.Player) });
    }

    /// <summary>What this match has brought: the medal is the one large thing of the table, and the record one line below it.</summary>
    private void AddNew(VBoxContainer panel, bool tight)
    {
        if (medals.Length > 0) AddMedals(panel, WideTable - 2 * Edge, tight);
        if (news.Length > 0) AddNews(panel);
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
            Color ink = side == Sides.Own ? Menu.Ink : Kit.Quiet;
            Menu.Words(grid, Place(rank++), 20, rank == 1 ? Kit.Rest : ink, Look.Title);
            grid.AddChild(new SignMark(side, 8));
            Label name = Menu.Words(grid, Sides.Name(side), 20, side == Sides.Own ? Menu.Ink : Sides.Colour(side).Lightened(0.35f), Look.Strong);
            (name.ClipText, name.TextOverrunBehavior, name.CustomMinimumSize) = (true, TextServer.OverrunBehavior.TrimEllipsis, new Vector2(176, 27));
            foreach (int value in (ReadOnlySpan<int>)[Course.WorthOf(battle.Match, side), now.VentsTaken[side], battle.Course.MostVents(side), now.LostInBattle[side], now.LostToWater[side]])
                Menu.Words(grid, $"{value:N0}", 20, ink, Look.Title).HorizontalAlignment = HorizontalAlignment.Right;
            int fell = battle.Course.FellAt[side];
            Menu.Words(grid, !bases ? "" : side == now.Winner ? T("won") : Look.Minutes(fell < 0 ? now.Tick : fell), 20, side == now.Winner ? Kit.Rest : ink, Look.Title).HorizontalAlignment = HorizontalAlignment.Right;
        }
    }

    /// <summary>At most two pieces of news, in one line.</summary>
    private void AddNews(BoxContainer into)
    {
        HBoxContainer line = Menu.Row(into, 16);
        line.Name = "News"; // no text
        Label head = Menu.Heading(line, T("New record"), Kit.Text, Kit.Quiet);
        string[] all = [.. news.Take(2).Select(InWords)];
        // Both have letters of one size, the largest that lets them stand beside each other.
        float room = WideTable - 2 * Edge - Look.Wide(head.Text, Kit.Text, Look.Title) - 16 - (all.Length - 1) * 34;
        int size = Kit.Text;
        while (size > Kit.Small && all.Sum(w => Look.Wide(w, size, Look.Strong)) > room) size--;
        for (int n = 0; n < all.Length; n++)
        {
            if (n > 0) line.AddChild(Rule());
            Label words = Menu.Words(line, all[n], Kit.Text, font: Look.Strong);
            words.AddThemeFontSizeOverride("font_size", size); // no text
            words.SetMeta("fitted", true); // no text
        }
    }

    /// <summary>The medals that this match has brought, the hardest first. Up to three say what they were given for.</summary>
    private void AddMedals(BoxContainer into, float wide, bool tight)
    {
        const int gap = 16;
        Medal[] shown = [.. medals.OrderByDescending(m => m.Rank).Take(medals.Length > 5 ? 4 : 5)];
        int more = medals.Length - shown.Length;
        bool alone = shown.Length == 1;
        float side = alone ? tight ? 116 : 144 : tight ? 72 : 84, rest = more > 0 ? 92 : 0;
        // As wide as the words need, but all together never wider than the panel.
        float room = Mathf.Min((wide - (more > 0 ? rest + 2 * gap : 0)) / shown.Length - 2 * gap - 2, side + gap + 540) - side - gap;
        bool about = shown.Length <= 3;
        HBoxContainer line = Menu.Row(into, gap);
        line.Name = "Medals"; // no text
        VBoxContainer all = Menu.Column(line, 4);
        string called = P(medals.Length, $"New\nmedal", $"{medals.Length} new\nmedals").Replace('\n', ' ');
        if (!alone) Menu.Heading(all, called, Kit.Title);
        HBoxContainer row = Menu.Row(all, gap);
        foreach (Medal medal in shown)
        {
            if (row.GetChildCount() > 0) row.AddChild(Rule());
            HBoxContainer one = Menu.Row(row, gap);
            one.AddChild(new MedalPicture(medal, true) { CustomMinimumSize = new Vector2(side, side) });
            VBoxContainer words = Menu.Column(one, 0);
            words.SizeFlagsVertical = SizeFlags.ShrinkCenter;
            // A single one says in one line that it is new, and of what it is made.
            if (alone) Menu.Tag(words, Menu.Facts(called, RecordScreen.RankNames[(int)medal.Rank]), Kit.Quiet, Kit.Text);
            Label name = Menu.Heading(words, medal.Name, alone ? Kit.Great : Kit.Text);
            // A name of several words may take two lines when there is little room.
            (name.AutowrapMode, name.CustomMinimumSize) = (TextServer.AutowrapMode.WordSmart, new Vector2(room, 0));
            name.AddThemeConstantOverride("line_spacing", -4);
            if (!alone) Menu.Tag(words, RecordScreen.RankNames[(int)medal.Rank], Kit.Quiet, Kit.Text);
            if (about) Menu.Words(words, medal.About, alone ? Kit.Text : Kit.Small, Kit.Rest, wrap: room).AddThemeConstantOverride("line_spacing", -1);
        }
        if (more == 0) return;
        row.AddChild(Rule());
        Label others = Menu.Heading(row, P(more, $"and {more}\nmore", $"and {more}\nmore"), Kit.Title);
        others.AddThemeConstantOverride("line_spacing", -4);
        (others.HorizontalAlignment, others.CustomMinimumSize) = (HorizontalAlignment.Center, new Vector2(rest, 0));
    }

    // Of several enemies the best one, as the record counts it.
    private BotLevel? Level => battle.Match.Setup.Players.Where(p => p.Side != battle.Match.Setup.Players[Battle.Player].Side).Max(p => p.Computer);

    private string LevelName => Level is { } level ? MatchChoice.NameOf(level) : "";

    private string InWords(Best best) => best.Kind switch
    {
        BestKind.Waves => T($"Best wave on {LevelName} at {MapName.InRecord(battle.Match.Setup.Map)}: {best.Count}"),
        BestKind.FirstWin => T("Your first victory"),
        BestKind.FirstOnLevel => T($"Your first win on {LevelName}"),
        BestKind.Faster => T($"Fastest win on {LevelName} at {battle.Match.Setup.Map}: {Records.Time(battle.Now.Tick / (double)Tide.TicksPerSecond)} (old best {Records.Time(best.Before!.Seconds)})"),
        _ => P(best.Count, $"{best.Count:N0} wins in a row, your longest streak yet", $"{best.Count:N0} wins in a row, your longest streak yet"),
    };
}

/// <summary>For the people who test the game: three questions, and everything about the match as a text to send.</summary>
public sealed partial class NotesScreen(string facts, int number) : Control
{
    public event Action? Closed;
    private readonly Dictionary<string, string> _chosen = [];

    public override void _Ready()
    {
        SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        (Control root, VBoxContainer body) = Menu.Screen("", T("Send feedback"), true, 0.86f);
        AddChild(root);
        VBoxContainer panel = Menu.Panel(body, 16);
        panel.GetParent<Control>().SizeFlagsHorizontal = SizeFlags.ShrinkBegin;
        Menu.Words(panel, facts, 19, Kit.Quiet);
        Menu.Line(panel);
        Ask(T("Was the moving sea fun?"), [T("1 annoying"), "2", "3", "4", T("5 great")]);
        Ask(T("Were you ever just waiting?"), [T("Often"), T("Sometimes"), T("Rarely"), T("Never")]);
        Ask(T("Do you want to play again now?"), [T("Yes"), T("Maybe later"), T("No")]);
        SlabFoot steel = SlabFoot.Under(body, () => Closed?.Invoke());
        Button copy = null!;
        copy = steel.Begin(T("Copy"), () =>
        {
            DisplayServer.ClipboardSet(T($"Tidebreak Wars tide test, match {number}") + $"\n{facts}\n{string.Join("\n", _chosen.Select(a => $"{a.Key} {a.Value}"))}");
            copy.Text = T("COPIED");
        });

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
        (Control root, VBoxContainer body) = Menu.Screen("flood", T("Credits"), dark: 0.62f);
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
        Middle(Menu.Heading(left, T("W A R S"), Kit.Page, Menu.Gold));
        Middle(Menu.Words(left, T($"Version {Main.Version}"), 20, Kit.Quiet));
        Middle(Menu.Words(left, "github.com/DevWael/tidebreak-wars", 20, Kit.Quiet));
        Menu.Gap(left);
        Menu.Line(left);
        left.AddChild(new Control { CustomMinimumSize = new Vector2(0, 8) });
        Middle(Menu.Tag(left, T("Made with"), Kit.Quiet));
        Middle(Menu.Heading(left, "Godot Engine", 30)); // no text
        Middle(Menu.Words(left, "godotengine.org", 18, Kit.Quiet));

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
            foreach (string track in line.Split("\", \"").Select(t => t.Trim('"'))) Menu.Words(tracks, track, 22, Kit.Rest, Look.Strong).SizeFlagsHorizontal = SizeFlags.ExpandFill;
        }
        (string Icon, string Part, string Name)[] parts = [("attack", T("Sound effects"), "OpenAI, Tidebreak Wars"), ("person", T("Voices"), "OpenAI, Kokoro-82M")]; // no text
        for (int n = 1; n < texts.Length; n++)
        {
            Between();
            Part(n <= parts.Length ? parts[n - 1].Icon : "flag", n <= parts.Length ? parts[n - 1].Part : T("Also"), n <= parts.Length ? parts[n - 1].Name : "");
            Text(texts[n].Trim());
        }
        Between();
        Part("book", T("Typeface"), "Barlow"); // no text
        Text(Language.Now.Fonts is { } letters ? $"Barlow: The Barlow Project Authors. {(letters.StartsWith("NotoSans") ? $"Noto Sans {letters[8..]}: Adobe" : letters == "SofiaSans" ? "Sofia Sans: The Sofia Sans Project Authors" : $"{letters}: The {letters} Project Authors")}. SIL Open Font License 1.1." : "By The Barlow Project Authors (SIL Open Font License 1.1)."); // no text
        Between();
        Part("flag", T("Flags"), "Wikimedia Commons"); // no text
        Text(T("Drawings in the public domain."));
        SlabFoot.Under(body, () => Closed?.Invoke());

        static void Middle(Label label) => label.HorizontalAlignment = HorizontalAlignment.Center;

        // The parts share the height of the panel evenly.
        void Between() { Menu.Gap(right); Menu.Line(right); Menu.Gap(right); }

        void Part(string icon, string part, string name)
        {
            HBoxContainer row = Menu.Row(right, 16);
            Menu.Sign(row, icon, 30, Kit.Quiet);
            Label tag = Menu.Tag(row, part, Kit.Quiet);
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

        void Text(string text) => Menu.Words(Inset(0), text, 18, Kit.Quiet, wrap: 400).AddThemeConstantOverride("line_spacing", Menu.Tight && !Language.IsEnglish ? 0 : 5);
    }
}
