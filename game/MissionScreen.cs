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

    public MissionPlan Chosen { get; private set; } = MissionPlan.Find(wanted) is { Order: null } plan && Campaign.IsOpen(plan) ? plan : Campaign.Next;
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
        HBoxContainer both = _both = Menu.Row(body, 18);
        both.SizeFlagsVertical = SizeFlags.ExpandFill;

        _list = Menu.Panel(both, 8, 440, sides: 16, above: 16);
        List();

        _briefing = Menu.Panel(both, Menu.Tight ? 10 : 14, 0, true, 26, Menu.Tight ? 18 : 24);
        SlabFoot steel = SlabFoot.Under(body, () => Closed?.Invoke());
        HBoxContainer foot = steel.Keys;
        Total(foot);
        OrderFoot(foot);
        _start = steel.Begin(T("START"), () => { if (_table!.Visible) { if (Order is { } order) Start?.Invoke(order, new OrderCode(0, order.Order!.Hard).Level); } else Start?.Invoke(Chosen, Chosen.IsSharp ? BotLevel.Medium : Campaign.Level); });
        _start.Name = "Start"; // no text
        LayTable(body);
        Show(Chosen);
        if (wanted == Orders) ShowOrders();
    }

    /// <summary>The missions of the open campaign, or the sharp battles. The campaigns stand in the head, as the pages of every screen, and never move.</summary>
    private void List()
    {
        HideOrders();
        foreach (Node old in _list.GetChildren()) { _list.RemoveChild(old); old.QueueFree(); }
        var group = new ButtonGroup();
        foreach (MissionPlan mission in Chosen.IsSharp ? MissionPlan.Sharp : MissionPlan.All.Where(m => m.Campaign == Chosen.Campaign)) Entry(_list, mission, group);
        if (_total != null) _total.Visible = Chosen.IsSharp;
    }

    private void Campaigns(HBoxContainer head)
    {
        var group = new ButtonGroup();
        OrderKey(head, group);
        SharpKey(head, group); // first: each is short, and somebody who looked for them did not find them behind the campaigns
        foreach (IGrouping<string, MissionPlan> campaign in MissionPlan.All.GroupBy(m => m.Campaign))
        {
            Button key = Menu.Key(head, Campaign.NameOf(campaign.Key), () => { Show(campaign.FirstOrDefault(m => Campaign.IsOpen(m) && Campaign.Won(m) == null) ?? campaign.First()); List(); }, Wide, Kit.Low, size: Kit.Text, option: true);
            (key.Name, key.ButtonGroup) = ($"Campaign {campaign.Key}", group); // no text
            key.SetPressedNoSignal(campaign.Key == Chosen.Campaign && wanted != Orders);
        }
    }

    /// <summary>One line of the list: number and name, and what became of it. Its picture is the large one beside the list, and only there.</summary>
    private void Entry(VBoxContainer into, MissionPlan mission, ButtonGroup group)
    {
        bool open = Campaign.IsOpen(mission);
        Button key = Menu.Key(into, "", () => Show(mission), 0, mission.IsSharp ? Kit.Low : Kit.Tall, option: true);
        (key.Name, key.ButtonGroup, key.Disabled) = (mission.IsSharp ? $"Sharp{mission.Number}" : mission.Campaign == MissionPlan.All[0].Campaign ? $"Mission{mission.Number}" : mission.Id, group, !open); // no text
        key.SetPressedNoSignal(mission == Chosen);
        if (mission.IsSharp) key.SizeFlagsVertical = SizeFlags.ExpandFill; // twelve of them share the height
        var edges = new MarginContainer { MouseFilter = MouseFilterEnum.Ignore };
        edges.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        foreach (string side in (ReadOnlySpan<string>)["margin_left", "margin_right"]) edges.AddThemeConstantOverride(side, 16); // no text
        key.AddChild(edges);
        HBoxContainer row = Menu.Row(edges, 12);
        Color ink = open ? Kit.Rest : Kit.Quiet;
        Menu.Words(row, AsIs($"{mission.Number}"), Kit.Text, ink, Look.Strong).CustomMinimumSize = new Vector2(28, 0);
        Menu.Fitted(Menu.Words(row, T(mission.Title), Kit.Text, ink, Look.Strong), Kit.Text, Look.Strong);
        if (mission.IsSharp) row.AddChild(new Stars(mission) { CustomMinimumSize = new Vector2(78, 0) });
        else if (!open) Menu.Sign(row, "lock", 24, Kit.Quiet);
        else if (Campaign.Won(mission) is { } won) Menu.Words(row, Menu.Facts(MatchChoice.NameOf(won.Level), Records.Time(won.Seconds)), Kit.Small, Kit.Ally, Look.Strong);
    }

    private void Show(MissionPlan mission)
    {
        Chosen = mission;
        foreach (Node old in _briefing.GetChildren()) { _briefing.RemoveChild(old); old.QueueFree(); }
        _lines.Clear();
        _voice.Stop();
        (_line, _rest) = (-1, 0.6);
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
        Button[] choice = Menu.Choice(foot, [.. levels.Select(MatchChoice.NameOf)], (int)Campaign.Level, n => Campaign.Level = levels[n], 132, Kit.High, Kit.Text);
        for (int n = 0; n < choice.Length; n++) choice[n].Name = $"Level{n}"; // no text
    }

    /// <summary>Its picture beside the map, and above them the place and how long it takes. The lit line of the list says its name.</summary>
    private void Scene(MissionPlan mission)
    {
        HBoxContainer head = Menu.Row(_briefing, 16);
        Menu.Heading(head, mission.Map, Kit.Title).SizeFlagsHorizontal = SizeFlags.ExpandFill;
        HBoxContainer lasts = Menu.Row(head, 8);
        Menu.Sign(lasts, "clock", 25, Kit.Quiet); // no text
        Menu.Words(lasts, mission.IsSharp && Campaign.Won(mission) is { } won ? Records.Time(won.Seconds) : About(mission.Minutes), Kit.Text, Kit.Rest, Look.Strong);

        HBoxContainer pictures = Menu.Row(_briefing, 16);
        pictures.SizeFlagsVertical = SizeFlags.ExpandFill;
        TextureRect picture = Menu.Picture(pictures, Handed.Picture(PictureOf(mission)), 0, 0, true);
        (picture.SizeFlagsHorizontal, picture.SizeFlagsVertical, picture.SizeFlagsStretchRatio) = (SizeFlags.ExpandFill, SizeFlags.ExpandFill, 1.12f); // so the map beside it is about as high
        Edge(picture);
        pictures.AddChild(new MissionMap(mission) { SizeFlagsHorizontal = SizeFlags.ExpandFill, SizeFlagsVertical = SizeFlags.ExpandFill });
    }

    /// <summary>The name of its picture in assets/menu. tools/menu_art.sh makes them.</summary>
    /// <summary>A sharp battle shows only the situation. Who has found out how it goes sees that from then on.</summary>
    internal static string PictureOf(MissionPlan mission) => mission.Of is { } one ? $"mission-{one}" : mission.IsSharp && (Campaign.StarsOf(mission) & 4) != 0 && ResourceLoader.Exists($"res://assets/menu/mission-{mission.Id}-won.webp") ? $"mission-{mission.Id}-won" : ResourceLoader.Exists($"res://assets/menu/mission-{mission.Id}.webp") ? $"mission-{mission.Id}" : "loading";

    private static void Edge(Control picture)
    {
        var edge = new ReferenceRect { EditorOnly = false, BorderColor = Kit.Corner, BorderWidth = 2, MouseFilter = MouseFilterEnum.Ignore };
        edge.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        picture.AddChild(edge);
    }

    // The sentences are spoken one after the other where there are voices. They can all be read at once.
    public override void _Process(double delta)
    {
        _voice.Follow(false, false, (float)delta);
        FollowOrders(delta);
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
            if (run > 0) CommanderFace.Draw(this, Nation.Find(line.Who), Above ? new Rect2(0, 0, 59, 62) : new Rect2(0, 0, WideOf(run, between), HighOf(run, between)), young: line.Who == "ten", look: new(_mood, _much, Speaking), light: line.Who == "eleven", who: line.Who); // no text
            string text = Language.Said(voice) ?? T(line.Text), name = run > 0 ? T((Commander.Of(line.Who) ?? Machines.Of(line.Who)).Name) : "";
            if (Above)
            {
                Look.Plain(this, new Vector2(Indent, 19), name, Kit.Small, Kit.Quiet, font: Look.Strong);
                Look.Plain(this, new Vector2(Indent, 51), text, Menu.Letters(text, Kit.Title, Size.X - Indent, Look.Strong, true), Heard ? Kit.Chosen : Kit.Rest, font: Look.Strong);
                return;
            }
            float right = name == "" ? 0 : Look.Wide(name, Kit.Text, Look.Strong) + 20; // the name follows the first sentence, near the face
            int letters = Menu.Letters(text, Kit.Title, Size.X - Indent - right, Look.Strong, true);
            Look.Plain(this, new Vector2(Indent, 31), text, letters, Heard ? Kit.Chosen : Kit.Rest, font: Look.Strong);
            if (name != "") Look.Plain(this, new Vector2(Indent + Look.Wide(text, letters, Look.Strong) + 20, 31), name, Kit.Text, Kit.Quiet, font: Look.Strong);
        }
    }
}

/// <summary>The map of a mission from above. The sea comes and goes on it, and the mark of the first goal stands where it will stand in the battle.</summary>
public sealed partial class MissionMap(MissionPlan mission, float near = 1) : Control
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
        Vector2 whole = sea.GetSize(), size = whole * Math.Max(Size.X / whole.X, Size.Y / whole.Y) * near;
        (int wide, _) = _size ??= SizeOf(id);
        float scale = size.X / (wide * Map.CellSize / 1000f);
        // It fills its frame, which is the same for every mission. What does not fit is cut where nothing is marked.
        Vector2[] marks = [.. Marks().Select(m => m * scale)];
        Vector2 middle = marks.Length == 0 ? size / 2 : (marks.Aggregate(Vector2.Zero, (a, b) => a + b) / marks.Length).Lerp(size / 2, near > 1 ? 0 : 0.35f);
        var box = new Rect2((Size / 2 - middle).Clamp((Size - size).Min(Vector2.Zero), Vector2.Zero), size);
        DrawTextureRect(sea, box, false);
        DrawRect(new Rect2(Vector2.One, Size - Vector2.One * 2), Kit.Corner, false, 2);
        Vector2 At(int[] place) => box.Position + new Vector2(place[0], place[1]) * scale;
        for (int p = 0; p < mission.Players.Length; p++) if (mission.IsPerson(p) && !mission.Players[p].Base && mission.Units?.FirstOrDefault(u => u.Player == p) is { } camp) Home(At(mission.Places[camp.At]), p);
        for (int p = 0; p < mission.Players.Length; p++)
            if (mission.Players[p] is { Base: true, Start: { } start } && MapFile.Plan(mission.Map).Starts[start].Land is var land) Home(At([land[0] / 1000, land[1] / 1000]), p);
        // In a field order the enemy stands on it too: everybody knows from where he comes.
        if (mission.Order != null && mission.Groups.FirstOrDefault(g => g.Player == 2 && mission.Places.ContainsKey(g.At)) is { } foe) Home(At(mission.Places[foe.At]), 2);
        // Where somebody stands already his flag says enough.
        foreach (int[] goal in Goals()) if (mission.Order == null || Camps().All(m => m.DistanceTo(new(goal[0], goal[1])) > 45)) GoalPanel.Mark(this, At(goal), 22, _clock);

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
    private IEnumerable<Vector2> Marks() => Camps().Concat(Goals().Select(g => new Vector2(g[0], g[1])));

    private IEnumerable<Vector2> Camps()
    {
        for (int p = 0; p < mission.Players.Length; p++) if (mission.IsPerson(p) && !mission.Players[p].Base && mission.Units?.FirstOrDefault(u => u.Player == p) is { } camp) yield return new(mission.Places[camp.At][0], mission.Places[camp.At][1]);
        foreach (MissionPlayer player in mission.Players) if (player is { Base: true, Start: { } start } && MapFile.Plan(mission.Map).Starts[start].Land is var land) yield return new(land[0] / 1000f, land[1] / 1000f);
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
