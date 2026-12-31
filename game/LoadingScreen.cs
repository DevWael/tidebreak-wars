using Godot;
using TidebreakWars.Commanders;
using TidebreakWars.Record;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

/// <summary>Who plays against whom and where, while the world is built, and how far it is.</summary>
/// <param name="plans">Those on the same side can draw their plan meanwhile.</param>
/// <param name="begins">A new match: then a rival who has met the player says so.</param>
public sealed partial class LoadingScreen(MatchSetup setup, bool begins = false, bool plans = false, Together.Session? session = null) : Control
{
    private readonly (int Player, Rivalry Rivalry, string Says)? _rival = begins ? RivalTalk.Speaker(setup) : null;
    private readonly ProgressTide _bar = new() { CustomMinimumSize = new Vector2(0, 40) };
    public const string Picture = "res://assets/menu/loading.webp";

    private static readonly Func<string>[] Tips =
    [
        () => T($"Hold {Keys.Name(Act.TidePreview)} to see what floods next."),
        () => T($"Sea coming? Press {Keys.Name(Act.Retreat)}: units go to safe ground."),
        () => T("Ships see further in high water."),
        () => T("Hovercraft drive on land and on water."),
        () => T("Build an extractor on every vent you hold."),
        () => T("Hold Shift to give several orders."),
        () => T("Buildings on low ground need sea legs."),
        () => T($"Press {Keys.Name(Act.Patrol)} and click: a patrol."),
        () => T("Right-click a friendly unit to protect it."),
        () => T("Stand beside a wreck to get money."),
    ];
    private static readonly int[] AboutTheMouse = [5, 8]; // of no use with a controller
    private static readonly int[] AboutTheTide = [0, 1, 2, 5, 6]; // of no use when the sea stands still
    private static int _tip = -1;
    /// <summary>The last battle of the war for the coast: then that is the large word, and the coast stands above it.</summary>
    private bool IsLast => session == null && Conquests.IsLast(setup.War);
    private ChalkBoard? _board; // there is a coast to draw on
    /// <summary>The last line counts too.</summary>
    internal void EndPlan() => _board?.End();
    /// <summary>In the order of <see cref="Game.Sign"/>.</summary>
    private static readonly string[] SignNames = [N("Circle"), N("Diamond"), N("Triangle"), N("Star"), N("Cross"), N("Square"), N("Hexagon"), N("Bars")];

    public override void _Ready()
    {
        SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        Control root = Menu.Ground(MissionPlan.Find(setup.Mission) is { } story ? MissionScreen.PictureOf(story) : "loading", dark: 0.10f);
        AddChild(root);
        var edges = new MarginContainer { MouseFilter = MouseFilterEnum.Ignore };
        edges.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        foreach ((string side, int wide) in (ReadOnlySpan<(string, int)>)[("left", 72), ("right", 72), ("top", 56), ("bottom", 44)]) edges.AddThemeConstantOverride("margin_" + side, wide);
        root.AddChild(edges);
        VBoxContainer all = Menu.Column(edges, 16);

        HBoxContainer top = Menu.Row(all);
        VBoxContainer place = Menu.Panel(top, 2, sides: 30, above: 16);
        MissionPlan? mission = MissionPlan.Find(setup.Mission);
        Menu.Tag(place, IsLast ? Shown(setup.Map) : mission != null ? Campaign.NameOf(mission.Campaign) : setup.Survival ? P(Survival.Goal, $"Survival, {Survival.Goal} waves", $"Survival, {Survival.Goal} waves") : MatchChoice.KindOf(setup), Kit.Quiet);
        Menu.Heading(place, IsLast ? T("The last battle") : mission?.Title ?? setup.Map, IsLast ? Kit.Vast : Kit.Great, IsLast ? Menu.Gold : null);
        if (DailyFace.TwistsOf(setup) is not "" and var special) Menu.Words(place, special, Kit.Text, Kit.Changed);
        else if (setup.Sea is SeaSpeed.LowWater or SeaSpeed.HighWater) Menu.Words(place, setup.Sea == SeaSpeed.LowWater ? T("No tide: low water") : T("No tide: high water"), Kit.Text, Kit.Changed);
        Menu.Gap(all);

        if (mission != null) Sides.Choose(setup);
        else if (setup.Players.Length > 2)
        {
            // Whoever has friends plans with them while the world is built.
            if (plans && setup.Mode == MatchMode.Bases && setup.Players.Where((p, n) => n != Battle.Player && p.Side == setup.Players[Battle.Player].Side).Any())
            {
                HBoxContainer both = Menu.Row(all, 16);
                AddTeams(Menu.Column(both, 0, true), 1);
                AddCoast(both);
            }
            else AddTeams(all);
        }
        else if (Nation.Find(setup.Players[Battle.Player].Country) is { } own && setup.Players[1 - Battle.Player] is var other && Nation.Find(other.Country) is { } enemy)
        {
            HBoxContainer row = Menu.Row(all, 26);
            Sides.Choose(setup);
            AddSide(row, own, false, Mine(Battle.Player), Sides.Ink(Sides.Colour(Sides.Own)));
            Label versus = Menu.Heading(row, T("vs"), Kit.Great);
            versus.AddThemeColorOverride("font_outline_color", Menu.Dark);
            versus.AddThemeConstantOverride("outline_size", 14);
            string level = other.Computer is { } plays ? MatchChoice.NameOf(plays) : "";
            AddSide(row, enemy, true, setup.Survival ? T($"The waves, {level}") : setup.Isle ? T($"The walking island, {level}") : other.Computer == null ? Sides.PersonOf(1 - Battle.Player) ?? "" : T($"The computer, {level}"), Sides.Ink(Sides.Colour(1 - Sides.Own)));
        }
        VBoxContainer low = Menu.Panel(all, 10, sides: 26, above: 16);
        if (Newcomer.IsEased(setup) || setup.Mission == Newcomer.First && Campaign.Won(MissionPlan.Find(Newcomer.First)!) == null) { low.AddChild(_bar); return; } // nothing to read before one has seen anything
        HBoxContainer tip = Menu.Row(low, 14);
        _tip = _tip < 0 ? 0 : (_tip + 1) % Tips.Length;
        while (setup.Sea >= SeaSpeed.LowWater && AboutTheTide.Contains(_tip)) _tip = (_tip + 1) % Tips.Length;
        Menu.Heading(tip, T("Tip"), Kit.Text);
        if (_board != null && !Pad.InUse && _tip % 4 == 0) { Menu.Words(tip, T("Draw your plan on the map. In the match, hold:"), Kit.Text, font: Look.Letters); tip.AddChild(new ChalkKey()); low.AddChild(_bar); return; }
        while (Pad.InUse && AboutTheMouse.Contains(_tip) || MouseWays.LeftGives && _tip == 8) _tip = (_tip + 1) % Tips.Length;
        Menu.Words(tip, Tips[_tip](), Kit.Text, font: Look.Letters);
        low.AddChild(_bar);
    }

    /// <summary>Who only watches plays on no side: the one whose eyes he gets has a name like the other one.</summary>
    private bool LooksOn => session is { Watches: true };
    private string Mine(int player) => LooksOn && Sides.PersonOf(player) is { } name ? name : T("You");

    /// <summary>More than two players: a card for each team, with the flags of those who play in it.</summary>
    private void AddTeams(VBoxContainer into, int most = 8)
    {
        Sides.Choose(setup); // the signs and colours are those of the match that comes
        int across = Math.Min(most, 1) == 1 && most < 8 ? Sides.Count > 3 ? 2 : 1 : Sides.Count <= 4 ? Sides.Count : (Sides.Count + 1) / 2;
        var grid = new GridContainer { Columns = across, MouseFilter = MouseFilterEnum.Ignore };
        grid.AddThemeConstantOverride("h_separation", 16);
        grid.AddThemeConstantOverride("v_separation", 14);
        into.AddChild(grid);
        foreach (int side in Enumerable.Range(0, Sides.Count).OrderBy(s => s == Sides.Own ? 0 : 1))
        {
            VBoxContainer card = Menu.Panel(grid, 8, fills: true, sides: 18, above: 14);
            HBoxContainer head = Menu.Row(card, 10);
            head.AddChild(new SignMark(side, 10));
            int[] players = [.. Enumerable.Range(0, setup.Players.Length).Where(p => setup.Players[p].Side == side)];
            Menu.Tag(head, side == Sides.Own ? players.Length == 1 ? Mine(players[0]) : LooksOn ? T($"Team {SignNames[(int)Sides.SignOf(side)]}") : T("Your team") : T($"Team {SignNames[(int)Sides.SignOf(side)]}"), Sides.Ink(Sides.Colour(side)), Kit.Text);
            var list = new GridContainer { Columns = players.Length > 4 ? 2 : 1, MouseFilter = MouseFilterEnum.Ignore };
            list.AddThemeConstantOverride("h_separation", 22);
            card.AddChild(list);
            foreach (int p in players)
            {
                HBoxContainer line = Menu.Row(list, 10);
                if (Settings.CommanderTalk != CommanderTalk.Off && Sides.NationOf(p) is { } from && CommanderFace.Portrait(from) != null) line.AddChild(new CommanderFace(from) { CustomMinimumSize = new Vector2(58, 58), SizeFlagsVertical = SizeFlags.ShrinkCenter });
                bool narrow = Menu.Tight && Sides.Count > 4 && line.GetChildCount() > 0; // with the largest text a face takes the room of the flag, and the country is written
                if (!narrow && Sides.NationOf(p) is { } nation) line.AddChild(new PauseScreen.FlagFrame(nation) { CustomMinimumSize = new Vector2(48, 31) });
                line.AddChild(new ColorRect { Color = Sides.ColourOf(p), CustomMinimumSize = new Vector2(6, 31), SizeFlagsVertical = SizeFlags.ShrinkCenter, MouseFilter = MouseFilterEnum.Ignore });
                VBoxContainer words = Menu.Column(line, -4, true);
                Menu.Words(words, Sides.NationOf(p)?.Name ?? T($"Player {p + 1}"), Kit.Text, Kit.Rest, Look.Strong);
                // Every enemy has his commander.
                Commander? leads = (side != Sides.Own || IsLast && p != Battle.Player && setup.Players[p].Country != setup.Players[Battle.Player].Country) && Settings.CommanderTalk != CommanderTalk.Off ? Commander.Of(setup.Players[p].Country) : null;
                if (setup.Leader == p) Menu.Sign(line, "best", 34, Menu.Gold).SizeFlagsVertical = SizeFlags.ShrinkCenter; // no text. When he falls it is over
                Menu.Words(words, setup.Players[p].Computer is { } level ? Menu.Facts(leads?.Name ?? T("The computer"), MatchChoice.NameOf(level)) : p == Battle.Player ? Mine(p) : Sides.PersonOf(p) ?? "", Kit.Small, Kit.Quiet);
                // Of several enemies one speaks, in his own card.
                if (_rival is not { } rival || rival.Player != p) continue;
                if (rival.Rivalry.WantsRevenge) Menu.Tag(line, T("Revenge!"), RivalCard.Fire, Kit.Text);
                Menu.Words(line, RivalScore.Of(rival.Rivalry), Kit.Text, Kit.Rest, Look.Strong);
                if (rival.Says != "" && players.Length < 5) list.AddChild(new SpokenLine(rival.Says, 29));
            }
        }
    }

    /// <summary>The coast to draw the plan on. What is drawn lies on the ground when the match begins.</summary>
    private void AddCoast(HBoxContainer into)
    {
        VBoxContainer panel = Menu.Panel(into, 0, sides: 12, above: 12);
        MapPlan plan = MapFile.Plan(setup.Map);
        var picture = new ImageTexture();
        Handed.Over(picture, MapCard.Paint(plan.Id, setup.Sea == SeaSpeed.LowWater ? Tide.Level(0) / 1000f : 0));
        Vector2 size = picture.GetSize();
        float high = Menu.Tight ? 430 : 520;
        var map = new TextureRect { Texture = picture, ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize, StretchMode = TextureRect.StretchModeEnum.Scale, TextureFilter = TextureFilterEnum.Linear, CustomMinimumSize = size * high / Math.Max(size.X, size.Y) };
        panel.AddChild(map);
        map.AddChild(_board = new ChalkBoard(() => setup.Map, () => size * (plan.Practice ? PlainLand.CardStep : 1) * Map.CellSize / 1000, () => true, () => Battle.Player, Sides.ColourOf, session) { Name = "Chalk" }); // no text
        map.AddChild(new StartSigns(setup, plan, size));
    }

    /// <summary>Who begins where, as far as that is not left to chance.</summary>
    private sealed partial class StartSigns(MatchSetup setup, MapPlan plan, Vector2 cells) : Control
    {
        public override void _Ready() { MouseFilter = MouseFilterEnum.Ignore; SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect); }

        public override void _Draw()
        {
            int[]? seats = Seating.Deal(setup, plan);
            for (int p = 0; p < setup.Players.Length; p++)
            {
                if (setup.Players[p].Side != setup.Players[Battle.Player].Side) continue; // where the others begin is for the scouts to find
                int[] land = plan.Starts[seats?[p] ?? setup.Players[p].Side].Land;
                Vector2 at = new Vector2(land[0], land[1]) / (Map.CellSize * (plan.Practice ? PlainLand.CardStep : 1)) / cells * Size;
                DrawCircle(at, 12, Menu.Dark, true, -1, true);
                DrawCircle(at, 9.500f, Sides.ColourOf(p), true, -1, true);
                if (p == Battle.Player) DrawArc(at, 15, 0, Mathf.Tau, 40, Colors.White, 2.500f, true);
            }
        }
    }

    /// <summary>One panel for a side: the portrait of who leads it at the outer edge, the country, and what counts in this match.</summary>
    private void AddSide(HBoxContainer row, Nation nation, bool enemy, string who, Color colour)
    {
        VBoxContainer panel = Menu.Panel(row, 0, fills: true, sides: 20, above: 18);
        HBoxContainer inside = Menu.Row(panel, 24);
        VBoxContainer words = Menu.Column(inside, 8, true);
        if (Settings.CommanderTalk != CommanderTalk.Off && Commander.Of(nation.Id) is { } leads && CommanderFace.Portrait(nation) != null)
        {
            float high = Newcomer.IsEased(setup) ? 200 : 264;
            var face = new CommanderPoster(nation, leads, this) { Name = enemy ? "Poster" : "OwnPoster", Rivalry = enemy ? _rival?.Rivalry : null, Says = enemy ? _rival?.Says ?? "" : "", CustomMinimumSize = new Vector2(high * CommanderPoster.Ratio, high), SizeFlagsVertical = SizeFlags.ShrinkCenter }; // no text
            inside.AddChild(face);
            if (!enemy) inside.MoveChild(face, 0);
        }
        Menu.Tag(words, who, colour, Kit.Text);
        HBoxContainer country = Menu.Row(words, 16);
        country.AddChild(new PauseScreen.FlagFrame(nation) { CustomMinimumSize = new Vector2(84, 54) });
        Menu.Fitted(Menu.Heading(country, nation.Name, Kit.Great), Kit.Great, Look.Title);
        if (Newcomer.IsEased(setup) || setup.Mode != MatchMode.Bases) return;
        Menu.Line(words);
        if (setup.Weapons != MassWeapons.None && nation.Armed && !(enemy && setup.AgainstOne)) Fact("nuclear", T("Weapon"), nation.Weapon); // no text
        Fact("shield", T("Strength"), nation.Gift); // no text

        void Fact(string icon, string name, string text)
        {
            HBoxContainer line = Menu.Row(words, 12);
            Menu.Sign(line, icon, 24, Kit.Quiet).SizeFlagsVertical = SizeFlags.ShrinkBegin;
            Label called = Menu.Tag(line, name, Kit.Quiet, Kit.Text);
            (called.CustomMinimumSize, called.SizeFlagsVertical) = (new Vector2(112, 0), SizeFlags.ShrinkBegin);
            text = Shown(text);
            Menu.Words(line, text[..1].Caps() + text[1..], Kit.Text, wrap: 120).SizeFlagsHorizontal = SizeFlags.ExpandFill;
        }
    }

    /// <param name="share">How much is done when this step is over, 0 to 1.</param>
    public void Show(float share) => _bar.Aim(share);
}

/// <summary>How far something is, as water that rises along a gauge. It keeps moving a little, so that nobody thinks the game stands still.</summary>
public sealed partial class ProgressTide : Control
{
    private float _share, _aim;
    private double _clock;

    public void Aim(float share) { _share = Math.Max(_share, _aim); _aim = share; QueueRedraw(); }

    public override void _Ready() => MouseFilter = MouseFilterEnum.Ignore;

    public override void _Process(double delta)
    {
        _clock += delta;
        _share = Mathf.MoveToward(_share, _aim, (float)delta * (0.05f + 1.5f * Math.Abs(_aim - _share)));
        QueueRedraw();
    }

    public override void _Draw()
    {
        Look.Turn(this);
        var box = new Rect2(0, 2, Size.X, Size.Y - 4);
        Look.Part(this, box, Look.Dark, new Color(Kit.Chosen, 0.35f), 1.5f);
        float wide = (box.Size.X - 6) * _share, top = box.Position.Y + 9;
        if (wide > 8)
        {
            int steps = Math.Max(4, (int)(wide / 9));
            var line = new Vector2[steps + 1];
            for (int n = 0; n <= steps; n++) line[n] = new Vector2(3 + wide * n / steps, top + 3.2f * Mathf.Sin(n * 0.62f - (float)_clock * 5) * Math.Min(1, (steps - n) / 4f));
            DrawColoredPolygon([.. line, new Vector2(3 + wide, box.End.Y - 3), new Vector2(3, box.End.Y - 3)], new Color(Kit.Chosen, 0.45f));
            DrawPolyline(line, Kit.Chosen, 2.5f, true);
            DrawRect(new Rect2(3 + wide - 2, box.Position.Y + 4, 3, box.Size.Y - 8), Kit.Rest);
        }
        for (int n = 1; n < 10; n++) DrawRect(new Rect2(box.Size.X * n / 10, box.End.Y - (n == 5 ? 13 : 8), 1, n == 5 ? 11 : 6), new Color(1, 1, 1, 0.35f));
        Look.Plain(this, new Vector2(Size.X - 14, Size.Y / 2 + 8), $"{_share * 100:F0}%", Kit.Text, Kit.Rest, HorizontalAlignment.Right, Look.Title);
    }
}

/// <summary>A small sign that something is at work: the needle of the emblem goes round.</summary>
public sealed partial class Spinner : Control
{
    private double _clock;

    public override void _Ready() => MouseFilter = MouseFilterEnum.Ignore;
    public override void _Process(double delta) { _clock += delta; QueueRedraw(); }

    public override void _Draw()
    {
        Vector2 middle = Size / 2;
        float reach = Math.Min(Size.X, Size.Y) / 2 - 3, turn = (float)_clock * 4;
        DrawArc(middle, reach, 0, Mathf.Tau, 40, new Color(Kit.Quiet, 0.25f), 4, true);
        DrawArc(middle, reach, turn, turn + 1.7f, 20, Kit.Chosen, 4, true);
        DrawCircle(middle + Vector2.FromAngle(turn + 1.7f) * reach, 4, Kit.Rest, true, -1, true);
    }
}
