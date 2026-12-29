using Godot;
using TidebreakWars.Commanders;
using TidebreakWars.Record;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

/// <summary>Who plays against whom and where, while the world is built, and how far it is.</summary>
/// <param name="begins">A new match: then a rival who has met the player says so.</param>
public sealed partial class LoadingScreen(MatchSetup setup, bool begins = false) : Control
{
    private readonly (int Player, Rivalry Rivalry, string Says)? _rival = begins ? RivalTalk.Speaker(setup) : null;
    private readonly ProgressTide _bar = new() { CustomMinimumSize = new Vector2(0, 40) };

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
        Menu.Tag(place, mission != null ? Campaign.NameOf(mission.Campaign) : setup.Survival ? P(Survival.Goal, $"Survival, {Survival.Goal} waves", $"Survival, {Survival.Goal} waves") : MatchChoice.KindOf(setup), Menu.Gold);
        Menu.Heading(place, mission?.Title ?? setup.Map, 54);
        if (DailyFace.TwistsOf(setup) is not "" and var special) Menu.Words(place, special, 20, Menu.Gold);
        else if (setup.Sea is SeaSpeed.LowWater or SeaSpeed.HighWater) Menu.Words(place, setup.Sea == SeaSpeed.LowWater ? T("No tide: low water") : T("No tide: high water"), 18, new Color("c9dae2"));
        Menu.Gap(all);

        if (mission != null) Sides.Choose(setup);
        else if (setup.Players.Length > 2) AddTeams(all);
        else if (Nation.Find(setup.Players[Battle.Player].Country) is { } own && setup.Players[1 - Battle.Player] is var other && Nation.Find(other.Country) is { } enemy)
        {
            HBoxContainer row = Menu.Row(all, 26);
            Sides.Choose(setup);
            AddSide(row, own, false, T("You"), Sides.Ink(Sides.Colour(Sides.Own)));
            Label versus = Menu.Heading(row, T("vs"), 60, Menu.Gold);
            versus.AddThemeColorOverride("font_outline_color", Menu.Dark);
            versus.AddThemeConstantOverride("outline_size", 14);
            string level = other.Computer is { } plays ? MatchChoice.NameOf(plays) : "";
            AddSide(row, enemy, true, setup.Survival ? T($"The waves, {level}") : other.Computer == null ? Sides.PersonOf(1 - Battle.Player) ?? "" : T($"The computer, {level}"), Sides.Ink(Sides.Colour(1 - Sides.Own)));
        }
        VBoxContainer low = Menu.Panel(all, 10, sides: 26, above: 16);
        if (Newcomer.IsEased(setup) || setup.Mission == Newcomer.First && Campaign.Won(MissionPlan.Find(Newcomer.First)!) == null) { low.AddChild(_bar); return; } // nothing to read before one has seen anything
        HBoxContainer tip = Menu.Row(low, 14);
        _tip = _tip < 0 ? 0 : (_tip + 1) % Tips.Length;
        while (setup.Sea >= SeaSpeed.LowWater && AboutTheTide.Contains(_tip)) _tip = (_tip + 1) % Tips.Length;
        Menu.Heading(tip, T("Tip"), 22, Menu.Gold);
        while (Pad.InUse && AboutTheMouse.Contains(_tip)) _tip = (_tip + 1) % Tips.Length;
        Menu.Words(tip, Tips[_tip](), 19, font: Look.Letters);
        low.AddChild(_bar);
    }

    /// <summary>More than two players: a card for each team, with the flags of those who play in it.</summary>
    private void AddTeams(VBoxContainer into)
    {
        Sides.Choose(setup); // the signs and colours are those of the match that comes
        int across = Sides.Count <= 4 ? Sides.Count : (Sides.Count + 1) / 2;
        var grid = new GridContainer { Columns = across, MouseFilter = MouseFilterEnum.Ignore };
        grid.AddThemeConstantOverride("h_separation", 16);
        grid.AddThemeConstantOverride("v_separation", 14);
        into.AddChild(grid);
        // Of several enemies one speaks, above the cards of the teams.
        if (_rival is { } rival && Sides.NationOf(rival.Player) is { } his && Commander.Of(his.Id) is { } speaks && CommanderFace.Portrait(his) != null)
            AddChild(new CommanderPoster(his, speaks, Sides.Ink(Sides.ColourOf(rival.Player)), grid) { Name = "Poster", Rivalry = rival.Rivalry, Says = rival.Says }); // no text
        foreach (int side in Enumerable.Range(0, Sides.Count).OrderBy(s => s == Sides.Own ? 0 : 1))
        {
            VBoxContainer card = Menu.Panel(grid, 8, fills: true, sides: 18, above: 14);
            HBoxContainer head = Menu.Row(card, 10);
            head.AddChild(new SignMark(side, 10));
            int[] players = [.. Enumerable.Range(0, setup.Players.Length).Where(p => setup.Players[p].Side == side)];
            Menu.Tag(head, side == Sides.Own ? players.Length > 1 ? T("Your team") : T("You") : T($"Team {SignNames[(int)Sides.SignOf(side)]}"), Sides.Ink(Sides.Colour(side)), 21);
            var list = new GridContainer { Columns = players.Length > 4 ? 2 : 1, MouseFilter = MouseFilterEnum.Ignore };
            list.AddThemeConstantOverride("h_separation", 22);
            card.AddChild(list);
            foreach (int p in players)
            {
                HBoxContainer line = Menu.Row(list, 10);
                if (side != Sides.Own && Settings.CommanderTalk != CommanderTalk.Off && Sides.NationOf(p) is { } from && CommanderFace.Portrait(from) != null) line.AddChild(new CommanderFace(from) { CustomMinimumSize = new Vector2(58, 58), SizeFlagsVertical = SizeFlags.ShrinkCenter });
                bool narrow = Menu.Tight && Sides.Count > 4 && line.GetChildCount() > 0; // with the largest text a face takes the room of the flag, and the country is written
                if (!narrow && Sides.NationOf(p) is { } nation) line.AddChild(new PauseScreen.FlagFrame(nation) { CustomMinimumSize = new Vector2(48, 31) });
                line.AddChild(new ColorRect { Color = Sides.ColourOf(p), CustomMinimumSize = new Vector2(6, 31), SizeFlagsVertical = SizeFlags.ShrinkCenter, MouseFilter = MouseFilterEnum.Ignore });
                VBoxContainer words = Menu.Column(line, -4, true);
                Menu.Words(words, Sides.NationOf(p)?.Name ?? T($"Player {p + 1}"), 21, Menu.Ink, Look.Strong);
                // Every enemy has his commander.
                Commander? leads = side != Sides.Own && Settings.CommanderTalk != CommanderTalk.Off ? Commander.Of(setup.Players[p].Country) : null;
                Menu.Words(words, setup.Players[p].Computer is { } level ? Menu.Facts(leads?.Name ?? T("The computer"), MatchChoice.NameOf(level)) : p == Battle.Player ? T("You") : Sides.PersonOf(p) ?? "", 17, new Color("c3d5de"));
            }
        }
    }

    /// <summary>A country with its flag, its own unit and what counts in this match.</summary>
    private void AddSide(HBoxContainer row, Nation nation, bool enemy, string who, Color colour)
    {
        VBoxContainer panel = Menu.Panel(row, 10, fills: true, sides: 22, above: 18);
        panel.GetParent<Control>().SizeFlagsVertical = SizeFlags.ShrinkEnd; // the lines of both sides stay level, also when a commander stands above them
        if (enemy && Settings.CommanderTalk != CommanderTalk.Off && Commander.Of(nation.Id) is { } face && CommanderFace.Portrait(nation) != null)
        {
            // His picture stands on the corner of the card, as large as there is room.
            Control card = panel.GetParent<Control>();
            AddChild(new CommanderPoster(nation, face, colour, card) { Name = "Poster", Rivalry = _rival?.Rivalry, Says = _rival?.Says ?? "" });
        }
        else if (enemy && Settings.CommanderTalk != CommanderTalk.Off && Commander.Of(nation.Id) is { } commander)
        {
            HBoxContainer leads = Menu.Row(panel, 20);
            leads.AddChild(new CommanderFace(nation) { WithFlag = false, CustomMinimumSize = new Vector2(168, 96) });
            VBoxContainer about = Menu.Column(leads, 0, true);
            about.SizeFlagsVertical = SizeFlags.ShrinkCenter;
            Menu.Tag(about, CommanderPoster.Title(commander), colour, 19);
            Menu.Heading(about, commander.Name, 28);
            Menu.Line(panel);
        }
        HBoxContainer inside = Menu.Row(panel, 20);
        Menu.Picture(inside, nation.Flag, 168, 112);
        VBoxContainer words = Menu.Column(inside, 0, true);
        words.SizeFlagsVertical = SizeFlags.ShrinkCenter;
        Menu.Tag(words, who, colour, 19);
        Menu.Heading(words, nation.Name, 38);
        Menu.Words(words, nation.Specialty, 20, Menu.Gold, Look.Strong);
        bool bases = setup.Mode == MatchMode.Bases;
        if (bases && nation.Own is { } unit)
        {
            TextureRect picture = Menu.Unit(inside, GD.Load<Texture2D>($"res://assets/menu/own-{nation.Id}.webp"), 200, 136);
            var edge = new ReferenceRect { EditorOnly = false, BorderColor = new Color("8c7440"), BorderWidth = 2, MouseFilter = MouseFilterEnum.Ignore };
            edge.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
            picture.AddChild(edge);
            // The picture has the name on it, so no line below has to say it.
            Label called = Menu.Words(picture, nation.OwnUnit, Menu.Letters(nation.OwnUnit, 17, 190, Look.Strong), Menu.Ink, Look.Strong);
            called.SetAnchorsAndOffsetsPreset(LayoutPreset.BottomWide);
            (called.OffsetTop, called.OffsetBottom, called.OffsetLeft) = (-28, -3, 9);
            called.AddThemeColorOverride("font_outline_color", Menu.Dark);
            called.AddThemeConstantOverride("outline_size", 6);
        }
        if (Newcomer.IsEased(setup)) return;
        Menu.Line(panel);
        VBoxContainer lines = Menu.Column(panel, 5);
        if (bases)
        {
            Line("shield", T("Strength"), nation.Gift);
            if (setup.Weapons != MassWeapons.None && nation.Armed && !(enemy && setup.Survival)) Line("nuclear", T("Weapon"), nation.Weapon);
        }
        Line("wave", T("Strong at"), nation.Strong);
        Line("warning", T("Weak at"), nation.Weak);

        void Line(string icon, string name, string text)
        {
            HBoxContainer line = Menu.Row(lines, 10);
            Menu.Sign(line, icon, 20, Menu.Sea);
            Menu.Tag(line, name, size: 19).CustomMinimumSize = new Vector2(92, 0);
            text = Shown(text);
            Label label = Menu.Words(line, text[..1].Caps() + text[1..], 19);
            (label.SizeFlagsHorizontal, label.ClipText, label.TextOverrunBehavior) = (SizeFlags.ExpandFill, true, TextServer.OverrunBehavior.TrimEllipsis);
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
        Look.Part(this, box, new Color("06121a"), new Color("4d6472"), 1.5f);
        float wide = (box.Size.X - 6) * _share, top = box.Position.Y + 9;
        if (wide > 8)
        {
            int steps = Math.Max(4, (int)(wide / 9));
            var line = new Vector2[steps + 1];
            for (int n = 0; n <= steps; n++) line[n] = new Vector2(3 + wide * n / steps, top + 3.2f * Mathf.Sin(n * 0.62f - (float)_clock * 5) * Math.Min(1, (steps - n) / 4f));
            DrawColoredPolygon([.. line, new Vector2(3 + wide, box.End.Y - 3), new Vector2(3, box.End.Y - 3)], new Color("2583b8"));
            DrawPolyline(line, Menu.Sea, 2.5f, true);
            DrawRect(new Rect2(3 + wide - 2, box.Position.Y + 4, 3, box.Size.Y - 8), Menu.Gold);
        }
        for (int n = 1; n < 10; n++) DrawRect(new Rect2(box.Size.X * n / 10, box.End.Y - (n == 5 ? 13 : 8), 1, n == 5 ? 11 : 6), new Color(1, 1, 1, 0.35f));
        Look.Plain(this, new Vector2(Size.X - 14, Size.Y / 2 + 8), $"{_share * 100:F0}%", 20, Menu.Ink, HorizontalAlignment.Right, Look.Title);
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
        DrawArc(middle, reach, 0, Mathf.Tau, 40, new Color(Menu.Quiet, 0.25f), 4, true);
        DrawArc(middle, reach, turn, turn + 1.7f, 20, Menu.Sea, 4, true);
        DrawCircle(middle + Vector2.FromAngle(turn + 1.7f) * reach, 4, Menu.Gold, true, -1, true);
    }
}
