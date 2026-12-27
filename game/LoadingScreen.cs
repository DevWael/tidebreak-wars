using Godot;
using TidebreakWars.Commanders;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

/// <summary>Who plays against whom and where, while the world is built, and how far it is.</summary>
public sealed partial class LoadingScreen(MatchSetup setup) : Control
{
    private readonly ProgressTide _bar = new() { CustomMinimumSize = new Vector2(0, 40) };
    private Label _step = null!;

    private static readonly string[] Tips =
    [
        "Hold {0} to see what floods next, and what dries.",
        "A tank on the sand at Flood is lost. {1} sends the selected units to safe ground.",
        "At Flood ships look over the cliffs. At Ebb nobody does.",
        "Hovercraft go over land and sea, but they are fragile.",
        "Put an extractor on every vent you hold. Each one pays for a tank every minute or two.",
        "Hold Shift to give several orders. The way turns red where the sea gets there first.",
        "On the flats a building stops at Flood, unless it stands on sea legs: long stilts.",
        "{2} and a click make a patrol, there and back. Hold Shift for more points, and click the start to make it a circle.",
        "Right-click a friend, and the selected units escort him: they go at his speed and guard him.",
        "Wrecks hold brine-fire, also a ship that sank. Whoever stands beside one gets it.",
    ];
    private static readonly int[] AboutTheTide = [0, 1, 2, 5, 6]; // of no use when the sea stands still
    private static int _tip = -1;

    public override void _Ready()
    {
        SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        Control root = Menu.Ground("loading", dark: 0.10f);
        AddChild(root);
        var edges = new MarginContainer { MouseFilter = MouseFilterEnum.Ignore };
        edges.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        foreach ((string side, int wide) in (ReadOnlySpan<(string, int)>)[("left", 72), ("right", 72), ("top", 56), ("bottom", 44)]) edges.AddThemeConstantOverride("margin_" + side, wide);
        root.AddChild(edges);
        VBoxContainer all = Menu.Column(edges, 16);

        HBoxContainer top = Menu.Row(all);
        VBoxContainer place = Menu.Panel(top, 2, sides: 30, above: 16);
        Menu.Tag(place, setup.Survival ? $"Survival, {Survival.Goal} waves" : setup.Mode == MatchMode.Bases ? "Match with bases" : "Match for the vents", Menu.Gold);
        Menu.Heading(place, setup.Map, 54);
        Menu.Words(place, $"{(setup.Sea switch { SeaSpeed.LowWater => "The sea stands still at low water.", SeaSpeed.HighWater => "The sea stands still at high water.", _ => "The match starts at Ebb." })} {(setup.MapKnown ? "The land is known." : "Clouds lie over the land.")}", 18, new Color("c9dae2"));
        Menu.Gap(all);

        if (setup.Players.Length > 2) AddTeams(all);
        else if (Nation.Find(setup.Players[Battle.Player].Country) is { } own && Nation.Find(setup.Players[1].Country) is { } enemy)
        {
            HBoxContainer row = Menu.Row(all, 26);
            Sides.Choose(setup);
            AddSide(row, own, false, "You", Sides.Ink(Sides.Colour(Sides.Own)));
            Label versus = Menu.Heading(row, "VS", 60, Menu.Gold);
            versus.AddThemeColorOverride("font_outline_color", Menu.Dark);
            versus.AddThemeConstantOverride("outline_size", 14);
            AddSide(row, enemy, true, $"The {(setup.Survival ? "waves" : "computer")}, {setup.Players[1].Computer}", Sides.Ink(Sides.Colour(1 - Sides.Own)));
        }
        VBoxContainer low = Menu.Panel(all, 10, sides: 26, above: 16);
        HBoxContainer tip = Menu.Row(low, 14);
        _tip = _tip < 0 ? 0 : (_tip + 1) % Tips.Length;
        while (setup.Sea >= SeaSpeed.LowWater && AboutTheTide.Contains(_tip)) _tip = (_tip + 1) % Tips.Length;
        Menu.Heading(tip, "Tip", 22, Menu.Gold);
        Menu.Words(tip, string.Format(Tips[_tip], Keys.Name(Act.TidePreview), Keys.Name(Act.Retreat), Keys.Name(Act.Patrol)), 19);
        Menu.Gap(tip);
        _step = Menu.Words(tip, "", 18, Menu.Sea);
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
        foreach (int side in Enumerable.Range(0, Sides.Count).OrderBy(s => s == Sides.Own ? 0 : 1))
        {
            VBoxContainer card = Menu.Panel(grid, 8, fills: true, sides: 18, above: 14);
            HBoxContainer head = Menu.Row(card, 10);
            head.AddChild(new SignMark(side, 10));
            int[] players = [.. Enumerable.Range(0, setup.Players.Length).Where(p => setup.Players[p].Side == side)];
            Menu.Tag(head, side == Sides.Own ? players.Length > 1 ? "Your team" : "You" : $"Team {Sides.SignOf(side)}", Sides.Ink(Sides.Colour(side)), 21);
            var list = new GridContainer { Columns = players.Length > 4 ? 2 : 1, MouseFilter = MouseFilterEnum.Ignore };
            list.AddThemeConstantOverride("h_separation", 22);
            card.AddChild(list);
            foreach (int p in players)
            {
                HBoxContainer line = Menu.Row(list, 10);
                if (Sides.NationOf(p) is { } nation) line.AddChild(new PauseScreen.FlagFrame(nation) { CustomMinimumSize = new Vector2(48, 31) });
                line.AddChild(new ColorRect { Color = Sides.ColourOf(p), CustomMinimumSize = new Vector2(6, 31), SizeFlagsVertical = SizeFlags.ShrinkCenter, MouseFilter = MouseFilterEnum.Ignore });
                VBoxContainer words = Menu.Column(line, -4, true);
                Menu.Words(words, Sides.NationOf(p)?.Name ?? $"Player {p + 1}", 21, Menu.Ink, Look.Strong);
                // Every enemy has his commander. With few of them there is room to say how he plays.
                Commander? leads = side != Sides.Own && Settings.CommanderTalk != CommanderTalk.Off ? Commander.Of(setup.Players[p].Country) : null;
                Menu.Words(words, setup.Players[p].Computer is { } level ? $"{leads?.Name ?? "The computer"}, {level}" : "You", 17, new Color("c3d5de"));
                if (leads != null && setup.Players.Length <= 4) Menu.Words(list, leads.Plays, 17, new Color("e6dcc6"), wrap: 290);
            }
        }
    }

    /// <summary>A country with its flag, its own unit and what counts in this match.</summary>
    private void AddSide(HBoxContainer row, Nation nation, bool enemy, string who, Color colour)
    {
        VBoxContainer panel = Menu.Panel(row, 10, fills: true, sides: 22, above: 18);
        panel.GetParent<Control>().SizeFlagsVertical = SizeFlags.ShrinkEnd; // the lines of both sides stay level, also when a commander stands above them
        if (enemy && Settings.CommanderTalk != CommanderTalk.Off && Commander.Of(nation.Id) is { } commander)
        {
            HBoxContainer leads = Menu.Row(panel, 20);
            leads.AddChild(new CommanderFace(nation) { WithFlag = false, CustomMinimumSize = new Vector2(168, CommanderFace.Portrait(nation) == null ? 96 : 126) });
            VBoxContainer about = Menu.Column(leads, 0, true);
            about.SizeFlagsVertical = SizeFlags.ShrinkCenter;
            Menu.Tag(about, "Enemy commander", colour, 19);
            Menu.Heading(about, commander.Name, 28);
            Menu.Words(about, commander.Plays, 19, new Color("d3e2ea"), wrap: 300);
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
        }
        Menu.Line(panel);
        VBoxContainer lines = Menu.Column(panel, 5);
        if (bases)
        {
            Line("shield", "Strength", nation.Gift.Replace(", the stilts under buildings,", "")); // one line, and a tip says what they are
            if (nation.OwnUnit != "") Line("tank", "Own unit", nation.OwnUnit);
            if (setup.Weapons != MassWeapons.None && nation.Armed && !(enemy && setup.Survival)) Line("nuclear", enemy ? "Beware of" : "Weapon", nation.Weapon);
        }
        else Line("tank", "Units", "The same free units for both sides");
        Line("wave", "Strong at", nation.Strong);
        Line("warning", "Weak at", nation.Weak);

        void Line(string icon, string name, string text)
        {
            HBoxContainer line = Menu.Row(lines, 10);
            Menu.Sign(line, icon, 20, Menu.Sea);
            Menu.Tag(line, name, size: 19).CustomMinimumSize = new Vector2(92, 0);
            Label label = Menu.Words(line, text[..1].ToUpper() + text[1..], 19);
            (label.SizeFlagsHorizontal, label.ClipText, label.TextOverrunBehavior) = (SizeFlags.ExpandFill, true, TextServer.OverrunBehavior.TrimEllipsis);
        }
    }

    /// <param name="share">How much is done when this step is over, 0 to 1.</param>
    public void Show(string step, float share)
    {
        _step.Text = $"{step} ...";
        _bar.Aim(share);
    }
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
