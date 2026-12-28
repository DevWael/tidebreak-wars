using Godot;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

// The page of the sharp battles, beside the campaigns: twelve pictures with their stars, and for the chosen one the picture, the place,
// one sentence, the aim as a sign with a number, and what the three stars are for.
public sealed partial class MissionScreen
{
    private Control _tiles = null!;
    private Label _total = null!;

    private void SharpKey(HBoxContainer head, ButtonGroup group)
    {
        if (MissionPlan.Sharp.Length == 0) return;
        Button key = Menu.Key(head, Campaign.NameOf("sharp"), () => Show(Campaign.NextSharp), 208, 56, size: 23, option: true);
        (key.Name, key.ButtonGroup) = ("Campaign sharp", group); // no text
        key.SetPressedNoSignal(Chosen.IsSharp);
    }

    /// <summary>One of the two lists is seen: that of a campaign, or the twelve.</summary>
    private void Turn(bool sharp)
    {
        _tiles.Visible = sharp;
        _list.GetParentOrNull<Control>()!.Visible = !sharp;
        if (!sharp) return;
        foreach (Tile tile in _tiles.FindChildren("*", owned: false).OfType<Tile>()) if (tile.Battle == Chosen) tile.SetPressedNoSignal(true); // no text
    }

    private Control SharpList(HBoxContainer into)
    {
        VBoxContainer panel = Menu.Panel(into, 10, 700, sides: 16, above: 14);
        var grid = new GridContainer { Columns = 3, SizeFlagsVertical = SizeFlags.ExpandFill, SizeFlagsHorizontal = SizeFlags.ExpandFill, MouseFilter = MouseFilterEnum.Ignore };
        grid.AddThemeConstantOverride("h_separation", 10);
        grid.AddThemeConstantOverride("v_separation", 10);
        panel.AddChild(grid);
        var group = new ButtonGroup();
        foreach (MissionPlan battle in MissionPlan.Sharp)
        {
            var tile = new Tile(battle) { ButtonGroup = group, SizeFlagsHorizontal = SizeFlags.ExpandFill, SizeFlagsVertical = SizeFlags.ExpandFill, Name = $"Sharp{battle.Number}" }; // no text
            tile.Pressed += () => Show(battle);
            grid.AddChild(tile);
        }
        return panel.GetParent<Control>();
    }

    private void ShowSharp(MissionPlan battle)
    {
        bool tight = Menu.Tight;
        HBoxContainer head = Menu.Row(_briefing, 16);
        Menu.Heading(head, battle.Title, tight ? 40 : 46).SizeFlagsHorizontal = SizeFlags.ExpandFill;
        Menu.Sign(head, "star", 30, Menu.Gold); // no text
        _total = Menu.Words(head, AsIs($"{Campaign.Stars} / {3 * MissionPlan.Sharp.Length}"), 25, Menu.Gold, Look.Strong);
        _total.Name = "Stars"; // no text

        // The place lies in a corner of the picture.
        TextureRect picture = Menu.Picture(_briefing, GD.Load<Texture2D>($"res://assets/menu/{PictureOf(battle)}.webp"), 0, 0, true);
        (picture.SizeFlagsHorizontal, picture.SizeFlagsVertical) = (SizeFlags.ExpandFill, SizeFlags.ExpandFill);
        Edge(picture);
        var map = new MissionMap(battle) { CustomMinimumSize = new Vector2(230, 190) };
        picture.AddChild(map);
        map.SetAnchorsAndOffsetsPreset(LayoutPreset.TopRight, LayoutPresetMode.Minsize, 12);
        var name = new ColorRect { Color = new Color(0.012f, 0.035f, 0.055f, 0.82f), MouseFilter = MouseFilterEnum.Ignore };
        map.AddChild(name);
        name.SetAnchorsAndOffsetsPreset(LayoutPreset.BottomWide, LayoutPresetMode.Minsize, 2);
        name.OffsetTop = -30;
        Label where = Menu.Words(name, T(battle.Map), 18, Menu.Ink, Look.Strong);
        where.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        (where.HorizontalAlignment, where.VerticalAlignment) = (HorizontalAlignment.Center, VerticalAlignment.Center);

        VBoxContainer said = Menu.Column(_briefing, 0);
        var line = new Speaks(battle.Briefing[0], $"m_{battle.Id}_briefing0", 1, 0, 59) { Above = true }; // no text
        _lines.Add(line);
        said.AddChild(line);

        HBoxContainer foot = Menu.Row(_briefing, 12);
        foot.AddChild(new StarPlate(battle, 0, (Campaign.StarsOf(battle) & 1) != 0) { SizeFlagsHorizontal = SizeFlags.ExpandFill, SizeFlagsStretchRatio = 1.15f });
        for (int n = 1; n < 3; n++) foot.AddChild(new StarPlate(battle, n, (Campaign.StarsOf(battle) >> n & 1) != 0) { SizeFlagsHorizontal = SizeFlags.ExpandFill });

        Menu.Line(_briefing);
        HBoxContainer last = Menu.Row(_briefing, 14);
        Menu.Sign(last, "clock", 25, Menu.Gold); // no text
        Menu.Words(last, Campaign.Won(battle) is { } won ? Records.Time(won.Seconds) : AsIs($"≈ {battle.Minutes}:00"), 22, Menu.Gold, Look.Strong);
        Menu.Gap(last);
        Menu.Key(last, T("Start battle"), () => Start?.Invoke(Chosen, BotLevel.Medium), tight ? 330 : 380, 62, Menu.Kind.Main, 27, "play").Name = "Start"; // no text
    }

    /// <summary>One battle in the list: its picture, its name and its stars.</summary>
    public sealed partial class Tile(MissionPlan battle) : Button
    {
        public MissionPlan Battle => battle;
        private readonly Texture2D _picture = GD.Load<Texture2D>($"res://assets/menu/{PictureOf(battle)}.webp");

        public override void _Ready()
        {
            (ToggleMode, ClipContents, TextureFilter, FocusMode) = (true, true, TextureFilterEnum.LinearWithMipmaps, FocusModeEnum.All);
            CustomMinimumSize = new Vector2(0, 110);
            foreach (string part in (ReadOnlySpan<string>)["normal", "hover", "pressed", "hover_pressed", "focus", "disabled"]) AddThemeStyleboxOverride(part, new StyleBoxEmpty()); // no text
            foreach (StringName signal in (ReadOnlySpan<StringName>)[SignalName.MouseEntered, SignalName.MouseExited, SignalName.FocusEntered, SignalName.FocusExited]) Connect(signal, Callable.From(QueueRedraw));
            Toggled += _ => QueueRedraw();
        }

        public override void _Draw()
        {
            bool near = IsHovered() || HasFocus();
            var box = new Rect2(Vector2.Zero, Size);
            Vector2 size = _picture.GetSize();
            float scale = Math.Max(box.Size.X / size.X, box.Size.Y / size.Y);
            Vector2 part = box.Size / scale;
            DrawTextureRectRegion(_picture, box, new Rect2((size - part) / 2, part), ButtonPressed || near ? Colors.White : new Color(0.70f, 0.73f, 0.78f));
            var foot = new Rect2(0, Size.Y - 36, Size.X, 36);
            DrawRect(foot, ButtonPressed ? new Color("1f6c9c") : new Color(0.012f, 0.035f, 0.055f, 0.82f));
            Look.Turn(this);
            string name = AsIs($"{battle.Number}   {T(battle.Title)}");
            Look.Plain(this, new Vector2(10, Size.Y - 11), name, Menu.Letters(name, 21, Size.X - 20, Look.Strong), Menu.Ink, font: Look.Strong);
            DrawRect(new Rect2(Size.X - 92, 0, 92, 34), new Color(0.012f, 0.035f, 0.055f, 0.72f));
            SharpStars.Row(this, new Vector2(Size.X - 16, 17), Campaign.StarsOf(battle), 23);
            Look.Straight(this);
            DrawRect(box.Grow(-1), ButtonPressed ? Look.Sea : near ? Menu.Gold : new Color("3c5563"), false, ButtonPressed || near ? 3 : 2);
        }
    }

    /// <summary>What a star is for: a sign and a word or two. The first one is for the aim, with its number.</summary>
    /// <param name="large">On the result: the star stands large above the words.</param>
    /// <param name="old">Won once, but not in this try.</param>
    /// <param name="order">A new star flies in, as the first (0), the second or the third. -1 for one that is just there.</param>
    internal sealed partial class StarPlate(MissionPlan battle, int star, bool won, int order = -1, bool large = false, int old = 0) : Control
    {
        private double _time;

        public override void _Ready()
        {
            (CustomMinimumSize, MouseFilter) = (new Vector2(0, large ? 176 : 84), MouseFilterEnum.Ignore);
            SetProcess(order >= 0);
        }

        public override void _Process(double delta)
        {
            _time += delta;
            QueueRedraw();
            if (_time > 3) SetProcess(false);
        }

        public override void _Draw()
        {
            float come = order < 0 ? 1 : Math.Clamp((float)(_time - 0.35 - order * 0.45) / 0.3f, 0, 1);
            if (star > 0) SharpStars.Plate(this, battle.Stars![star - 1].Sign, "", T(battle.Stars[star - 1].Text), won, false, come, order >= 0, large, old != 0);
            else
            {
                MissionAim aim = battle.Aim!;
                string number = aim.Time ? Look.Minutes(aim.Number * Tide.TicksPerSecond) : aim.Number > 0 ? AsIs($"{aim.Number}") : "";
                SharpStars.Plate(this, aim.Sign, number, T(aim.Text), won, true, come, order >= 0, large, old != 0);
            }
        }
    }
}
