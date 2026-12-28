using Godot;
using TidebreakWars.Commanders;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

/// <summary>
/// The page of the missions, and the briefing in one: the missions at the left, and for the chosen one a picture, a map on
/// which the sea comes and goes, three sentences, the level and the button to begin.
/// </summary>
public sealed partial class MissionScreen(string? wanted = null) : Control
{
    public event Action? Closed;
    public event Action<MissionPlan, BotLevel>? Start;

    public MissionPlan Chosen { get; private set; } = MissionPlan.Find(wanted) is { } plan && Campaign.IsOpen(plan) ? plan : Campaign.Next;
    private VBoxContainer _briefing = null!;
    private VBoxContainer _list = null!;
    private readonly CommanderVoice _voice = new();
    private readonly List<Speaks> _lines = [];
    private int _line = -1;
    private double _rest;

    public override void _Ready()
    {
        SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        AddChild(_voice);
        (Control root, VBoxContainer body) = Menu.Screen("above", T("Missions"));
        AddChild(root);
        HBoxContainer both = Menu.Row(body, 18);
        both.SizeFlagsVertical = SizeFlags.ExpandFill;

        _list = Menu.Panel(both, 10, 400, sides: 22, above: 18);
        List();

        _briefing = Menu.Panel(both, Menu.Tight ? 10 : 14, 0, true, 26, Menu.Tight ? 18 : 24);
        Menu.Key(Menu.Row(body, 14), T("Back"), () => Closed?.Invoke(), 170, 56, size: 22, icon: "back").Name = "Back"; // no text
        Show(Chosen);
    }

    /// <summary>The campaign of the chosen mission with its missions. Each other one is a button with its picture.</summary>
    private void List()
    {
        VBoxContainer left = _list;
        foreach (Node old in left.GetChildren()) { left.RemoveChild(old); old.QueueFree(); }
        var group = new ButtonGroup();
        foreach (IGrouping<string, MissionPlan> campaign in MissionPlan.All.GroupBy(m => m.Campaign))
        {
            if (campaign.Key != Chosen.Campaign)
            {
                Menu.Key(left, Campaign.NameOf(campaign.Key), () => { Show(campaign.FirstOrDefault(m => Campaign.IsOpen(m) && Campaign.Won(m) == null) ?? campaign.First()); List(); }, 0, Menu.Tight ? 60 : 104, size: 26).Name = $"Campaign {campaign.Key}"; // no text
                Cover(left.GetChild<Button>(left.GetChildCount() - 1), campaign.Key);
                continue;
            }
            Menu.Heading(left, Campaign.NameOf(campaign.Key), 30, Menu.Gold);
            foreach (MissionPlan mission in campaign) Entry(left, mission, group);
        }
    }

    // The picture of a campaign lies over its button, with its name on it.
    private static void Cover(Button key, string campaign)
    {
        var picture = new TextureRect { Texture = GD.Load<Texture2D>($"res://assets/menu/{(campaign == "xi" ? "campaign-xi" : $"mission-{campaign}1")}.webp"), ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize, StretchMode = TextureRect.StretchModeEnum.KeepAspectCovered, ClipContents = true, MouseFilter = MouseFilterEnum.Ignore };
        picture.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect, LayoutPresetMode.Minsize, 3);
        key.AddChild(picture);
        void Shade() => picture.Modulate = key.IsHovered() || key.HasFocus() ? Colors.White : new Color(0.72f, 0.74f, 0.78f);
        foreach (StringName signal in (ReadOnlySpan<StringName>)[Control.SignalName.MouseEntered, Control.SignalName.MouseExited, Control.SignalName.FocusEntered, Control.SignalName.FocusExited]) key.Connect(signal, Callable.From(Shade));
        Shade();
        Label name = Menu.Heading(key, Campaign.NameOf(campaign), 28, Menu.Gold);
        name.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        (name.OffsetLeft, name.OffsetRight, name.OffsetBottom, name.VerticalAlignment) = (18, -18, Menu.Tight ? 0 : -8, Menu.Tight ? VerticalAlignment.Center : VerticalAlignment.Bottom);
        name.AddThemeConstantOverride("outline_size", 9);
        name.AddThemeColorOverride("font_outline_color", new Color(0.02f, 0.05f, 0.08f, 0.85f));
    }

    private void Entry(VBoxContainer into, MissionPlan mission, ButtonGroup group)
    {
        bool open = Campaign.IsOpen(mission);
        Button key = Menu.Key(into, $"{mission.Number}   {T(mission.Title)}", () => Show(mission), 0, Menu.Tight ? 50 : 58, size: 24, option: true);
        (key.Name, key.Alignment, key.ButtonGroup, key.Disabled) = (mission.Campaign == MissionPlan.All[0].Campaign ? $"Mission{mission.Number}" : mission.Id, HorizontalAlignment.Left, group, !open); // no text
        key.SetPressedNoSignal(mission == Chosen);
        if (!open)
        {
            key.AddThemeColorOverride("font_disabled_color", new Color(Menu.Quiet, 0.8f));
            var room = new MarginContainer { MouseFilter = MouseFilterEnum.Ignore };
            key.AddChild(room);
            room.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
            room.AddThemeConstantOverride("margin_right", 16); // no text
            Menu.Sign(room, "lock", 22, new Color(Menu.Quiet, 0.8f)).SizeFlagsHorizontal = SizeFlags.ShrinkEnd; // no text
        }
        string about = Campaign.Won(mission) is { } won ? Menu.Facts(MatchChoice.NameOf(won.Level), Records.Time(won.Seconds)) : "";
        if (about == "") return;
        Label words = Menu.Words(key, about, 17, Menu.Gold, Look.Strong);
        words.HorizontalAlignment = HorizontalAlignment.Right;
        words.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        words.OffsetRight = -16;
        // A long title becomes smaller before it runs into the level and the time.
        float told = Look.Wide(about, 17, Look.Strong) + 16 + 16 + 10;
        key.Resized += () => key.AddThemeFontSizeOverride("font_size", Menu.Letters(key.Text, 24, key.Size.X - told, Look.Strong));
    }

    private void Show(MissionPlan mission)
    {
        Chosen = mission;
        foreach (Node old in _briefing.GetChildren()) { _briefing.RemoveChild(old); old.QueueFree(); }
        _lines.Clear();
        _voice.Stop();
        (_line, _rest) = (-1, 0.6);
        bool tight = Menu.Tight;

        HBoxContainer head = Menu.Row(_briefing, 16);
        Menu.Heading(head, mission.Title, tight ? 40 : 46).SizeFlagsHorizontal = SizeFlags.ExpandFill;
        Menu.Words(head, Menu.Facts(T(mission.Map), T($"About {mission.Minutes} minutes")), 20, Menu.Gold, Look.Strong);

        HBoxContainer pictures = Menu.Row(_briefing, 16);
        pictures.SizeFlagsVertical = SizeFlags.ExpandFill;
        TextureRect picture = Menu.Picture(pictures, GD.Load<Texture2D>($"res://assets/menu/{PictureOf(mission)}.webp"), 0, 0, true);
        (picture.SizeFlagsHorizontal, picture.SizeFlagsVertical, picture.SizeFlagsStretchRatio) = (SizeFlags.ExpandFill, SizeFlags.ExpandFill, 1.55f);
        Edge(picture);
        var map = new MissionMap(mission) { SizeFlagsHorizontal = SizeFlags.ExpandFill, SizeFlagsVertical = SizeFlags.ExpandFill };
        pictures.AddChild(map);

        int between = tight ? 6 : 8;
        VBoxContainer said = Menu.Column(_briefing, between);
        // Who says several sentences has a face as high as all of them.
        int[] runs = [.. mission.Briefing.Select((l, n) => mission.Briefing.Skip(n).TakeWhile(o => o.Who == l.Who).Count())];
        float face = Speaks.WideOf(runs.Max(), between);
        for (int n = 0; n < mission.Briefing.Length; n++)
        {
            var line = new Speaks(mission.Briefing[n], $"m_{mission.Id}_briefing{n}", n > 0 && mission.Briefing[n - 1].Who == mission.Briefing[n].Who ? 0 : runs[n], between, face);
            if (n > 0 && mission.Briefing[n - 1].Who == mission.Briefing[n].Who) line.Before = _lines[^1].Before ?? _lines[^1];
            _lines.Add(line);
            said.AddChild(line);
        }

        Menu.Line(_briefing);
        HBoxContainer foot = Menu.Row(_briefing, 14);
        BotLevel[] levels = Enum.GetValues<BotLevel>();
        Button[] choice = Menu.Choice(foot, [.. levels.Select(MatchChoice.NameOf)], (int)Campaign.Level, n => Campaign.Level = levels[n], 132, 58, 21);
        for (int n = 0; n < choice.Length; n++) choice[n].Name = $"Level{n}"; // no text
        Menu.Gap(foot);
        Button start = Menu.Key(foot, T("Start mission"), () => Start?.Invoke(Chosen, Campaign.Level), tight ? 330 : 380, 62, Menu.Kind.Main, 27, "play");
        start.Name = "Start";
    }

    /// <summary>The name of its picture in assets/menu. tools/menu_art.sh makes them.</summary>
    internal static string PictureOf(MissionPlan mission) => ResourceLoader.Exists($"res://assets/menu/mission-{mission.Id}.webp") ? $"mission-{mission.Id}" : "loading";

    private static void Edge(Control picture)
    {
        var edge = new ReferenceRect { EditorOnly = false, BorderColor = new Color("8c7440"), BorderWidth = 2, MouseFilter = MouseFilterEnum.Ignore };
        edge.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        picture.AddChild(edge);
    }

    // The sentences are spoken one after the other where there are voices. They can all be read at once.
    public override void _Process(double delta)
    {
        _voice.Follow(false, false, (float)delta);
        if (_voice.Speaks != "" || _line >= _lines.Count || (_rest -= delta) > 0) return;
        if (_line >= 0) _lines[_line].Heard = false;
        if (++_line >= _lines.Count) return;
        _rest = 0.35;
        if (Settings.CommanderTalk == CommanderTalk.Voice && _voice.Say(_lines[_line].Voice) > 0) _lines[_line].Heard = true;
    }

    /// <summary>One sentence of the briefing, with the face of who says it.</summary>
    private sealed partial class Speaks(MissionLine line, string voice, int run, int between, float face) : Control
    {
        public string Voice => voice;
        public bool Heard { get; set { field = value; if (value) (Before ?? this)._now = line; QueueRedraw(); } }
        /// <summary>Whose face speaks these words: the first sentence of the same person, or null when it is this one.</summary>
        public Speaks? Before { get; set; }
        private MissionLine _now = line;    // what the face says now or has said last
        private FaceMood _mood = FaceArt.MoodOf(line.Mood);
        private float _much = 1;
        private const float High = 46;
        private float Indent => face + 18;
        private static float HighOf(int run, int between) => run * High + (run - 1) * between;
        /// <summary>How wide the face is of somebody who says so many sentences.</summary>
        public static float WideOf(int run, int between) => Math.Min(118, HighOf(run, between) * 0.95f);

        public override void _Process(double delta)
        {
            if (run == 0) return;
            // From one mood to another a face goes through the calm one.
            FaceMood wanted = FaceArt.MoodOf(_now.Mood);
            _much = Mathf.MoveToward(_much, _mood == wanted ? 1 : 0, (float)delta * 3.5f);
            if (_much == 0) _mood = wanted;
            QueueRedraw();
        }

        private bool Speaking => Heard || GetParent().GetChildren().OfType<Speaks>().Any(s => s.Before == this && s.Heard);

        public override void _Ready() => (MouseFilter, TextureFilter, CustomMinimumSize) = (MouseFilterEnum.Ignore, TextureFilterEnum.LinearWithMipmaps, new Vector2(0, High));

        public override void _Draw()
        {
            Look.Turn(this);
            if (run > 0) CommanderFace.Draw(this, Nation.Find(line.Who), new Rect2(0, 0, WideOf(run, between), HighOf(run, between)), young: line.Who == "ten", look: new(_mood, _much, Speaking), light: line.Who == "eleven"); // no text
            string text = Language.Said(voice) ?? T(line.Text), name = run > 0 ? T((Commander.Of(line.Who) ?? Machines.Of(line.Who)).Name) : "";
            float right = name == "" ? 0 : Look.Wide(name, 18, Look.Strong) + 20; // the name follows the first sentence, near the face
            int letters = Menu.Letters(text, 24, Size.X - Indent - right, Look.Strong);
            Look.Plain(this, new Vector2(Indent, 31), text, letters, Heard ? Menu.Gold : Menu.Ink, font: Look.Strong);
            if (name != "") Look.Plain(this, new Vector2(Indent + Look.Wide(text, letters, Look.Strong) + 20, 30), name, 18, Menu.Gold, font: Look.Strong);
        }
    }
}

/// <summary>The map of a mission from above. The sea comes and goes on it, and the mark of the first goal stands where it will stand in the battle.</summary>
public sealed partial class MissionMap(MissionPlan mission) : Control
{
    private const int Steps = 12;
    private const double Beat = 9; // seconds for a whole tide
    private readonly Texture2D?[] _sea = new Texture2D?[Steps + 1];
    private double _clock;

    public override void _Ready() => (MouseFilter, TextureFilter, ClipContents) = (MouseFilterEnum.Ignore, TextureFilterEnum.LinearWithMipmaps, true);
    public override void _Process(double delta) { _clock += delta; QueueRedraw(); }

    public override void _Draw()
    {
        string id = MapFile.Plan(mission.Map).Id;
        double part = 0.5 - 0.5 * Math.Cos(_clock / Beat * Math.Tau);
        int step = (int)Math.Round(part * Steps);
        // One picture in a frame at most: each takes some ms.
        Texture2D sea = _sea[step] ??= Handed.Texture(MapCard.Paint(id, step * Tide.FloodLevel / 1000f / Steps));
        Vector2 whole = sea.GetSize(), size = whole * Math.Min(Size.X / whole.X, Size.Y / whole.Y);
        var box = new Rect2((Size - size) / 2, size);
        DrawTextureRect(sea, box, false);
        DrawRect(box, new Color("8c7440"), false, 2);
        (int wide, _) = _size ??= SizeOf(id);
        float scale = size.X / (wide * Map.CellSize / 1000f);
        Vector2 At(int[] place) => box.Position + new Vector2(place[0], place[1]) * scale;
        foreach (MissionGroup camp in (mission.Units ?? []).Where(u => u.Player == 0).Take(1)) Home(At(mission.Places[camp.At]));
        for (int p = 0; p < mission.Players.Length; p++)
            if (mission.Players[p] is { Base: true, Start: { } start } && MapFile.Plan(mission.Map).Starts[start].Land is var land) Home(At([land[0] / 1000, land[1] / 1000]), p);
        if (mission.Goals[0].At is { } at && mission.Places.TryGetValue(at, out int[]? goal)) GoalPanel.Mark(this, At(goal), 15, _clock);

        void Home(Vector2 spot, int player = 0)
        {
            DrawCircle(spot, 10, Menu.Dark, true, -1, true);
            DrawCircle(spot, 7.5f, Sides.Shade(mission.Players[player].Colour ?? player), true, -1, true);
        }
    }

    private (int Wide, int High)? _size;
    private static (int, int) SizeOf(string id) { (int wide, int high, _, _) = MapFile.Read(id); return (wide, high); }
}
