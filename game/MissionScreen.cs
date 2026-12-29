using Godot;
using TidebreakWars.Commanders;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

/// <summary>
/// The page of the missions, and the briefing in one: the campaigns in the head, their missions at the left, and for the chosen one a picture, a map on
/// which the sea comes and goes, three sentences and the level.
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
        Campaigns(Menu.Head(body));
        HBoxContainer both = Menu.Row(body, 18);
        both.SizeFlagsVertical = SizeFlags.ExpandFill;

        _list = Menu.Panel(both, 10, 400, sides: 18, above: 18);
        List();
        both.GetChild<Control>(0).Visible = !Chosen.IsSharp;
        _tiles = SharpList(both);

        _briefing = Menu.Panel(both, Menu.Tight ? 10 : 14, 0, true, 26, Menu.Tight ? 18 : 24);
        HBoxContainer foot = Menu.Row(body, 18);
        Button back = Menu.Key(foot, T("Back"), () => Closed?.Invoke(), 170, 56, size: 22, icon: "back");
        (back.Name, back.SizeFlagsVertical) = ("Back", SizeFlags.ShrinkCenter); // no text
        Total(foot);
        Menu.Gap(foot);
        Menu.Key(foot, T("START"), () => Start?.Invoke(Chosen, Chosen.IsSharp ? BotLevel.Medium : Campaign.Level), 330, 64, Menu.Kind.Main, 36).Name = "Start"; // no text
        Show(Chosen);
    }

    /// <summary>The missions of the open campaign, each as its picture. The campaigns stand in the head, as the pages of every screen, and never move.</summary>
    private void List()
    {
        foreach (Node old in _list.GetChildren()) { _list.RemoveChild(old); old.QueueFree(); }
        if (Chosen.IsSharp) return;
        var group = new ButtonGroup();
        foreach (MissionPlan mission in MissionPlan.All.Where(m => m.Campaign == Chosen.Campaign)) Entry(_list, mission, group);
    }

    private void Campaigns(HBoxContainer head)
    {
        var group = new ButtonGroup();
        foreach (IGrouping<string, MissionPlan> campaign in MissionPlan.All.GroupBy(m => m.Campaign))
        {
            Button key = Menu.Key(head, Campaign.NameOf(campaign.Key), () => { Show(campaign.FirstOrDefault(m => Campaign.IsOpen(m) && Campaign.Won(m) == null) ?? campaign.First()); List(); }, 208, 56, size: 23, option: true);
            (key.Name, key.ButtonGroup) = ($"Campaign {campaign.Key}", group); // no text
            key.SetPressedNoSignal(campaign.Key == Chosen.Campaign);
        }
        SharpKey(head, group);
    }

    private void Entry(VBoxContainer into, MissionPlan mission, ButtonGroup group)
    {
        bool open = Campaign.IsOpen(mission);
        const int large = 25;
        Button key = Menu.Key(into, $"{mission.Number}   {T(mission.Title)}", () => Show(mission), 0, Menu.Tight ? 50 : 58, size: large, option: true);
        (key.Name, key.Alignment, key.ButtonGroup, key.Disabled) = (mission.Campaign == MissionPlan.All[0].Campaign ? $"Mission{mission.Number}" : mission.Id, HorizontalAlignment.Left, group, !open); // no text
        key.SetPressedNoSignal(mission == Chosen);
        (key.SizeFlagsVertical, key.ClipContents) = (SizeFlags.ExpandFill, true);
        // The level and the time stand at the lower right, the name at the lower left, both on a dark foot over the picture.
        string about = Campaign.Won(mission) is { } won ? Menu.Facts(MatchChoice.NameOf(won.Level), Records.Time(won.Seconds)) : "";
        var picture = new TextureRect { Texture = GD.Load<Texture2D>($"res://assets/menu/{PictureOf(mission)}.webp"), ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize, StretchMode = TextureRect.StretchModeEnum.KeepAspectCovered, ClipContents = true, MouseFilter = MouseFilterEnum.Ignore };
        picture.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect, LayoutPresetMode.Minsize, 3);
        key.AddChild(picture);
        var foot = new ColorRect { MouseFilter = MouseFilterEnum.Ignore };
        foot.SetAnchorsAndOffsetsPreset(LayoutPreset.BottomWide, LayoutPresetMode.Minsize, 3);
        foot.OffsetTop = -43;
        key.AddChild(foot);
        Label name = Menu.Words(foot, key.Text, large, open ? Menu.Ink : Menu.Quiet, Look.Strong);
        name.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        (name.OffsetLeft, name.OffsetRight, name.VerticalAlignment) = (12, -12, VerticalAlignment.Center);
        if (!open)
        {
            var room = new MarginContainer { MouseFilter = MouseFilterEnum.Ignore };
            foot.AddChild(room);
            room.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
            room.AddThemeConstantOverride("margin_right", 12); // no text
            Menu.Sign(room, "lock", 24, Menu.Quiet).SizeFlagsHorizontal = SizeFlags.ShrinkEnd; // no text
        }
        void Shade()
        {
            picture.Modulate = !open ? new Color(0.52f, 0.57f, 0.63f) : key.ButtonPressed || key.IsHovered() || key.HasFocus() ? Colors.White : new Color(0.66f, 0.69f, 0.74f);
            foot.Color = key.ButtonPressed ? new Color("1f6c9c") : new Color(0.012f, 0.035f, 0.055f, 0.82f);
        }
        foreach (StringName signal in (ReadOnlySpan<StringName>)[Control.SignalName.MouseEntered, Control.SignalName.MouseExited, Control.SignalName.FocusEntered, Control.SignalName.FocusExited]) key.Connect(signal, Callable.From(Shade));
        key.Toggled += _ => Shade();
        Shade();
        if (about == "") return;
        Label words = Menu.Words(key, about, 18, Menu.Gold, Look.Strong);
        words.SetAnchorsAndOffsetsPreset(LayoutPreset.BottomWide);
        (words.OffsetTop, words.OffsetBottom, words.OffsetRight, words.HorizontalAlignment, words.VerticalAlignment) = (-43, -3, -15, HorizontalAlignment.Right, VerticalAlignment.Center);
        // A long title becomes smaller before it runs into the level and the time.
        float told = Look.Wide(about, 18, Look.Strong) + 16 + 16 + 10;
        key.Resized += () =>
        {
            int fits = Menu.Letters(key.Text, large, key.Size.X - told, Look.Strong);
            key.AddThemeFontSizeOverride("font_size", fits);
            name.AddThemeFontSizeOverride("font_size", fits);
        };
    }

    private void Show(MissionPlan mission)
    {
        Chosen = mission;
        foreach (Node old in _briefing.GetChildren()) { _briefing.RemoveChild(old); old.QueueFree(); }
        _lines.Clear();
        _voice.Stop();
        (_line, _rest) = (-1, 0.6);
        Turn(mission.IsSharp);
        if (mission.IsSharp) { ShowSharp(mission); return; }
        bool tight = Menu.Tight;

        Scene(mission);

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
    }

    /// <summary>Its name, the place and how long it takes, and below them its picture beside the map.</summary>
    private void Scene(MissionPlan mission)
    {
        HBoxContainer head = Menu.Row(_briefing, 16);
        Menu.Heading(head, mission.Title, Menu.Tight ? 40 : 46).SizeFlagsHorizontal = SizeFlags.ExpandFill;
        Menu.Words(head, T(mission.Map), 23, Menu.Ink, Look.Strong);
        HBoxContainer lasts = Menu.Row(head, 7);
        Menu.Sign(lasts, "clock", 25, Menu.Gold); // no text
        Menu.Words(lasts, mission.IsSharp && Campaign.Won(mission) is { } won ? Records.Time(won.Seconds) : AsIs($"≈ {mission.Minutes}:00"), 23, Menu.Gold, Look.Strong);

        HBoxContainer pictures = Menu.Row(_briefing, 16);
        pictures.SizeFlagsVertical = SizeFlags.ExpandFill;
        TextureRect picture = Menu.Picture(pictures, GD.Load<Texture2D>($"res://assets/menu/{PictureOf(mission)}.webp"), 0, 0, true);
        (picture.SizeFlagsHorizontal, picture.SizeFlagsVertical, picture.SizeFlagsStretchRatio) = (SizeFlags.ExpandFill, SizeFlags.ExpandFill, 1.12f); // so the map beside it is about as high
        Edge(picture);
        pictures.AddChild(new MissionMap(mission) { SizeFlagsHorizontal = SizeFlags.ExpandFill, SizeFlagsVertical = SizeFlags.ExpandFill });
    }

    /// <summary>The name of its picture in assets/menu. tools/menu_art.sh makes them.</summary>
    /// <summary>A sharp battle shows only the situation. Who has found out how it goes sees that from then on.</summary>
    internal static string PictureOf(MissionPlan mission) => mission.Of is { } one ? $"mission-{one}" : mission.IsSharp && (Campaign.StarsOf(mission) & 4) != 0 && ResourceLoader.Exists($"res://assets/menu/mission-{mission.Id}-won.webp") ? $"mission-{mission.Id}-won" : ResourceLoader.Exists($"res://assets/menu/mission-{mission.Id}.webp") ? $"mission-{mission.Id}" : "loading";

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
    internal sealed partial class Speaks(MissionLine line, string voice, int run, int between, float face) : Control
    {
        public string Voice => voice;
        public bool Heard { get; set { field = value; if (value) (Before ?? this)._now = line; QueueRedraw(); } }
        /// <summary>Whose face speaks these words: the first sentence of the same person, or null when it is this one.</summary>
        public Speaks? Before { get; set; }
        /// <summary>The name stands above the words, and these have the whole width.</summary>
        public bool Above { get; init; }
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

        public override void _Ready() => (MouseFilter, TextureFilter, CustomMinimumSize) = (MouseFilterEnum.Ignore, TextureFilterEnum.LinearWithMipmaps, new Vector2(0, Above ? 62 : High));

        public override void _Draw()
        {
            Look.Turn(this);
            if (run > 0) CommanderFace.Draw(this, Nation.Find(line.Who), Above ? new Rect2(0, 0, 59, 62) : new Rect2(0, 0, WideOf(run, between), HighOf(run, between)), young: line.Who == "ten", look: new(_mood, _much, Speaking), light: line.Who == "eleven"); // no text
            string text = Language.Said(voice) ?? T(line.Text), name = run > 0 ? T((Commander.Of(line.Who) ?? Machines.Of(line.Who)).Name) : "";
            if (Above)
            {
                Look.Plain(this, new Vector2(Indent, 19), name, 19, Menu.Gold, font: Look.Strong);
                Look.Plain(this, new Vector2(Indent, 51), text, Menu.Letters(text, 26, Size.X - Indent, Look.Strong, true), Heard ? Menu.Gold : Menu.Ink, font: Look.Strong);
                return;
            }
            float right = name == "" ? 0 : Look.Wide(name, 21, Look.Strong) + 20; // the name follows the first sentence, near the face
            int letters = Menu.Letters(text, 26, Size.X - Indent - right, Look.Strong);
            Look.Plain(this, new Vector2(Indent, 31), text, letters, Heard ? Menu.Gold : Menu.Ink, font: Look.Strong);
            if (name != "") Look.Plain(this, new Vector2(Indent + Look.Wide(text, letters, Look.Strong) + 20, 31), name, 21, Menu.Gold, font: Look.Strong);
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
        Vector2 whole = sea.GetSize(), size = whole * Math.Max(Size.X / whole.X, Size.Y / whole.Y);
        (int wide, _) = _size ??= SizeOf(id);
        float scale = size.X / (wide * Map.CellSize / 1000f);
        // It fills its frame, which is the same for every mission. What does not fit is cut where nothing is marked.
        Vector2[] marks = [.. Marks().Select(m => m * scale)];
        Vector2 middle = marks.Length == 0 ? size / 2 : (marks.Aggregate(Vector2.Zero, (a, b) => a + b) / marks.Length).Lerp(size / 2, 0.35f);
        var box = new Rect2((Size / 2 - middle).Clamp(Size - size, Vector2.Zero), size);
        DrawTextureRect(sea, box, false);
        DrawRect(new Rect2(Vector2.One, Size - Vector2.One * 2), new Color("8c7440"), false, 2);
        Vector2 At(int[] place) => box.Position + new Vector2(place[0], place[1]) * scale;
        for (int p = 0; p < mission.Players.Length; p++) if (mission.IsPerson(p) && !mission.Players[p].Base && mission.Units?.FirstOrDefault(u => u.Player == p) is { } camp) Home(At(mission.Places[camp.At]), p);
        for (int p = 0; p < mission.Players.Length; p++)
            if (mission.Players[p] is { Base: true, Start: { } start } && MapFile.Plan(mission.Map).Starts[start].Land is var land) Home(At([land[0] / 1000, land[1] / 1000]), p);
        foreach (int[] goal in Goals()) GoalPanel.Mark(this, At(goal), 22, _clock);

        void Home(Vector2 spot, int player = 0)
        {
            // The flag says whose it is. A dot in one colour or another did not.
            if (Nation.Find(mission.Players[player].Country) is { } nation)
            {
                var flag = new Rect2(spot - new Vector2(21, 14), 42, 28);
                DrawRect(flag.Grow(3), Menu.Dark);
                DrawRect(flag.Grow(2), Sides.Shade(mission.Players[player].Colour ?? player), false, 2);
                Look.Unmirrored(this, nation.Flag, flag, Colors.White);
                return;
            }
            DrawCircle(spot, 13, Menu.Dark, true, -1, true);
            DrawCircle(spot, 10, Sides.Shade(mission.Players[player].Colour ?? player), true, -1, true);
        }
    }

    /// <summary>Where something is marked, in m.</summary>
    private IEnumerable<Vector2> Marks()
    {
        for (int p = 0; p < mission.Players.Length; p++) if (mission.IsPerson(p) && !mission.Players[p].Base && mission.Units?.FirstOrDefault(u => u.Player == p) is { } camp) yield return new(mission.Places[camp.At][0], mission.Places[camp.At][1]);
        foreach (MissionPlayer player in mission.Players) if (player is { Base: true, Start: { } start } && MapFile.Plan(mission.Map).Starts[start].Land is var land) yield return new(land[0] / 1000f, land[1] / 1000f);
        foreach (int[] goal in Goals()) yield return new(goal[0], goal[1]);
    }

    // The first goal, or in a mission for two the first one of each.
    private IEnumerable<int[]> Goals()
    {
        IEnumerable<MissionGoal> first = mission.IsTwo ? mission.Events[0].Do.Where(d => d.Goal != null).Select(d => mission.Goals.First(g => g.Id == d.Goal)) : [mission.Goals[0]];
        foreach (MissionGoal one in first) if (one.At is { } at && mission.Places.TryGetValue(at, out int[]? goal)) yield return goal;
    }

    private (int Wide, int High)? _size;
    private static (int, int) SizeOf(string id) { (int wide, int high, _, _) = MapFile.Read(id); return (wide, high); }
}
