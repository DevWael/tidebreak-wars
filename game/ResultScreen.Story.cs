using Godot;
using TidebreakWars.Film;
using TidebreakWars.Record;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

// The table at the end tells the story of the match and little else: the word, one line over the whole time with the few moments that turned it,
// and the coast on which the whole match runs by once. A press on that opens its page: StoryPage.cs, docs/story.md. It lies over the field as the match has left it: Battle.Finale.cs. See docs/first-last.md.
public sealed partial class ResultScreen
{
    /// <summary>The field behind the table when its battle is gone, after a film or a replay.</summary>
    public Texture2D? Still { get; init; }
    /// <summary>The story of the match, or null for one of which there is no tape. It may still be told while the table is there.</summary>
    public Story? Story { get; init; }
    /// <summary>Whether all of the story is known.</summary>
    public Func<bool>? Told { get; init; }
    /// <summary>The player wants to see a moment again: a tick, and the place in mm.</summary>
    public event Action<Turn>? Replayed;
    internal const int WideTable = 1440;
    internal static int Above => Menu.Tight ? 20 : 34;

    /// <summary>What lies behind it all: the living field, its picture, or the painting of old.</summary>
    private Control Behind(bool won)
    {
        bool field = IsInstanceValid(battle) && battle.Ending != null;
        if (!field && Still == null) return Menu.Ground(won ? "victory" : "defeat", false, won ? 0.10f : 0.16f); // no text
        Control root = Menu.Ground("", true, 0);
        if (!field)
        {
            var picture = new TextureRect { Texture = Still, ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize, StretchMode = TextureRect.StretchModeEnum.KeepAspectCovered, MouseFilter = MouseFilterEnum.Ignore };
            picture.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
            root.AddChild(picture);
        }
        return root;
    }

    /// <summary>The page: the word at the top, the table at the foot, and nothing in the middle, where the field is.</summary>
    private VBoxContainer Page(Control root, bool tight)
    {
        var edges = new MarginContainer { MouseFilter = MouseFilterEnum.Ignore };
        edges.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        foreach ((string side, int wide) in (ReadOnlySpan<(string, int)>)[("left", 40), ("right", 40), ("top", Above), ("bottom", tight ? 18 : 30)]) edges.AddThemeConstantOverride("margin_" + side, wide);
        root.AddChild(edges);
        var centre = new HBoxContainer { Alignment = BoxContainer.AlignmentMode.Center, MouseFilter = MouseFilterEnum.Ignore };
        edges.AddChild(centre);
        VBoxContainer all = Menu.Column(centre, tight ? 10 : 14);
        all.CustomMinimumSize = new Vector2(WideTable, 0);
        return all;
    }

    /// <summary>The table comes up out of the field.</summary>
    private void ComeUp(Control part, float late)
    {
        if (!IsInstanceValid(battle) || battle.Ending == null || battle.EndedFor <= 0) return;
        part.Modulate = new Color(1, 1, 1, 0);
        Tween comes = part.CreateTween();
        comes.TweenInterval(late);
        comes.TweenProperty(part, "modulate:a", 1f, 0.55).SetTrans(Tween.TransitionType.Sine); // no text
    }

    // How it was decided. Only what the figures say.
    internal static string Reason(Battle battle)
    {
        Snapshot now = battle.Now;
        bool won = battle.Won;
        if (battle.Mission is { } mission) return won ? Menu.Facts(T(mission.Title), mission.IsSharp ? "" : MatchChoice.NameOf(battle.Match.MissionLevel), Look.Minutes(now.Tick)) : battle.WhyLost;
        if (now.Wave is { } wave) return ReasonOf(wave);
        if (now.Isle is { } isle) return won ? T("The island lies in the sea") : P(isle.Gone, $"It walked over your bases. {isle.Gone} part destroyed", $"It walked over your bases. {isle.Gone} parts destroyed");
        if (now.Harbour is { } harbour && harbour.Held[now.Winner] >= Harbour.Goal) return ReasonOf(battle, won);
        string who = Sides.Many || battle.Together != null ? Sides.FullName(now.Winner) : T("The enemy");
        int points = battle.Match.PointsToWin, others = Sides.Count - 1;
        if (Sides.Many && !won)
        {
            string place = Place(Array.IndexOf(battle.Course.Ranking(battle.Match), Sides.Own));
            return battle.Base != null ? T($"{who} is the last team that still stands. You came {place} of {Sides.Count}")
                : P(points, $"{who} was the first to {points:N0} points. You came {place} of {Sides.Count}", $"{who} was the first to {points:N0} points. You came {place} of {Sides.Count}");
        }
        if (Sides.Many && battle.Base != null) return P(others, $"You outlived {others} other teams", $"You outlived {others} other teams");
        if (battle.Together != null && (!won || battle.Verdict != null)) return battle.Base != null ? T($"{who} destroyed the base") : T($"{who} was the first to {points:N0} points");
        return battle.Base != null
            ? won ? T("You destroyed the enemy base") : T("The enemy destroyed your base")
            : won ? P(points, $"You were the first to {points:N0} points", $"You were the first to {points:N0} points") : P(points, $"The enemy was the first to {points:N0} points", $"The enemy was the first to {points:N0} points");
    }

    // ---- The two sides ----

    /// <summary>What counts in this kind of match, in one number for each side, and what it is called.</summary>
    private (string Tag, Func<int, string> Of) Count(Snapshot now)
    {
        if (now.Harbour is { } held) return (T("Time in the harbour"), side => Look.Minutes(held.Held[side]));
        if (battle.Base == null) return (T("Points"), side => $"{now.Score[side]:N0}");
        return (T("Lost", "units"), side => $"{now.LostInBattle[side] + now.LostToWater[side]:N0}");
    }

    private void AddSides(VBoxContainer into, Snapshot now)
    {
        HBoxContainer row = Menu.Row(into, 14);
        (string tag, Func<int, string> of) = Count(now);
        int me = Sides.Own, other = 1 - me;
        bool teams = battle.Match.Players.Length > 2;
        Named(me, teams ? Sides.Name(me) : battle.Nation?.Name ?? T("You"), false);
        if (now.Wave == null) Number(of(me));
        Menu.Gap(row);
        if (now.Wave is { } wave) AddWaves(row, wave); else Menu.Tag(row, tag, Menu.Quiet, 19);
        Menu.Gap(row);
        if (now.Wave == null) Number(of(other));
        Named(other, teams ? T("The enemy") : battle.EnemyNation?.Name ?? T("The enemy"), true);

        void Number(string text) => Menu.Words(row, text, 32, Menu.Ink, Look.Title);

        void Named(int side, string name, bool last)
        {
            Nation[] nations = Sides.NationsOf(side);
            if (!last) Flags(); // the flag stands at the edge
            Menu.Heading(row, name, 24, Sides.Ink(Sides.Colour(side)));
            if (last) Flags();
            void Flags() { foreach (Nation nation in nations) row.AddChild(new PauseScreen.FlagFrame(nation) { CustomMinimumSize = nations.Length > 1 ? new Vector2(40, 26) : new Vector2(60, 39) }); }
        }
    }

    /// <summary>The table: both sides in one line, the story below it, and the living map at its end.</summary>
    private void AddStory(VBoxContainer panel, Snapshot now, bool tight)
    {
        HBoxContainer both = Menu.Row(panel, 30);
        VBoxContainer left = Sides.Many ? Menu.Column(both, tight ? 4 : 8) : Menu.Column(both, tight ? 6 : 10, true);
        if (Sides.Many) Ranks(left, now, tight); else AddSides(left, now);
        if (now.Wave?.Shared is { } shared) AddShares(left, shared, tight);
        else if (battle.Together?.Setup is { War: not 0 }) AddDeeds(left, tight);
        var line = new StoryLine(battle, Story, Told, Saga, Replayed) { CustomMinimumSize = new Vector2(360, tight ? 138 : 176), SizeFlagsHorizontal = SizeFlags.ExpandFill, SizeFlagsVertical = SizeFlags.ExpandFill };
        (Sides.Many ? (Container)both : left).AddChild(line);
        AddMap(both, tight);
    }

    // ---- The living map ----

    /// <summary>All that the living map shows, or null while it is not known yet.</summary>
    public Func<Saga?>? Saga { get; init; }
    /// <summary>The player wants to see the whole story, from this second of it on.</summary>
    public event Action<double>? Opened;

    /// <summary>The whole match runs by once on the coast, small. A press opens it: StoryPage.cs.</summary>
    private void AddMap(HBoxContainer into, bool tight)
    {
        if (Story == null || Saga == null || Opened == null) return;
        var key = new Button { Name = "Story", CustomMinimumSize = new Vector2(tight ? 236 : 292, tight ? 196 : 236), SizeFlagsVertical = SizeFlags.ExpandFill, FocusMode = FocusModeEnum.None, MouseDefaultCursorShape = CursorShape.PointingHand, Visible = false }; // no text
        foreach (string state in (ReadOnlySpan<string>)["normal", "hover", "pressed", "hover_pressed", "disabled"]) key.AddThemeStyleboxOverride(state, new StyleBoxEmpty()); // no text
        into.AddChild(key);
        Shows();

        // It is known when the whole tape has been played. That is mostly the case before the table comes.
        void Shows()
        {
            if (Saga() is not { } saga) { Wait(Shows); return; }
            Landscape land = Landscape.Of(battle.Match.Setup.Map);
            key.CustomMinimumSize = new Vector2(Math.Clamp(key.CustomMinimumSize.Y * land.MapWide / land.MapHigh, 180, 320), key.CustomMinimumSize.Y);
            var map = new StoryMap(saga, battle.Match.Setup.Map) { MouseFilter = MouseFilterEnum.Ignore };
            map.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
            key.AddChild(map);
            var edge = new MapEdge(key, map);
            key.AddChild(edge);
            key.Pressed += Main.Click;
            key.Pressed += () => Opened(map.Seconds >= StoryClock.Lasts - 0.1 ? 0 : map.Seconds);
            key.Visible = true;
        }
    }

    /// <summary>Lets the small map run, and puts a frame around it that shines under the mouse.</summary>
    private sealed partial class MapEdge(Button key, StoryMap map) : Control
    {
        public override void _Ready() { MouseFilter = MouseFilterEnum.Ignore; SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect); }
        public override void _Process(double delta) { map.Seconds = Math.Min(StoryClock.Lasts, map.Seconds + delta); QueueRedraw(); }
        public override void _Draw()
        {
            Rect2 sheet = map.Sheet;
            bool hot = key.IsHovered();
            DrawRect(sheet, hot ? Menu.Gold : new Color(Look.Brass, 0.75f), false, hot ? 4 : 2);
            if (!hot && map.Seconds < StoryClock.Lasts)
            {
                // While it runs, a small sign in the corner says that there is more behind it.
                Vector2 corner = sheet.End - new Vector2(18, 18);
                Look.Disc(this, corner, 17, new Color(0, 0, 0, 0.6f));
                Look.Icon(this, "play", corner + new Vector2(1, 0), 18, Menu.Ink);
                return;
            }
            Look.Disc(this, sheet.GetCenter(), 30, new Color(0, 0, 0, 0.6f));
            Look.Icon(this, "play", sheet.GetCenter() + new Vector2(2, 0), 34, hot ? Menu.Gold : Menu.Ink);
        }
    }

    private void Wait(Action again) { Tween later = CreateTween(); later.TweenInterval(0.25); later.TweenCallback(Callable.From(again)); }
}

/// <summary>The word and how it came to that, over the field. The same in the scene before the table, so that nothing moves when that comes.</summary>
public sealed partial class Headline(bool won, string reason, string? verdict = null) : Control
{
    /// <summary>From 0 to 1, while it comes.</summary>
    public float Strength { get; set; } = 1;

    public override void _Ready() => MouseFilter = MouseFilterEnum.Ignore;

    public override void _Draw() { DrawSetTransform(-GlobalPosition); Write(this, GetGlobalRect(), won, reason, Strength, verdict); }

    public static float High(bool tight) => tight ? 176 : 206;

    public static void Write(CanvasItem on, Rect2 box, bool won, string reason, float strength, string? verdict = null)
    {
        if (strength <= 0) return;
        // A veil over the sky, so that the word can be read before white clouds and pale sand.
        float left = -400, right = on.GetViewportRect().Size.X + 400, foot = box.End.Y + 30;
        Color veil = new(0.01f, 0.03f, 0.05f, 0.50f * strength), clear = new(veil, 0);
        on.DrawPolygon([new(left, -60), new(right, -60), new(right, box.GetCenter().Y), new(left, box.GetCenter().Y)], [veil, veil, new(veil, 0.40f * strength), new(veil, 0.40f * strength)]);
        on.DrawPolygon([new(left, box.GetCenter().Y), new(right, box.GetCenter().Y), new(right, foot), new(left, foot)], [new(veil, 0.40f * strength), new(veil, 0.40f * strength), clear, clear]);
        Color light = won ? new Color("ffc45a") : new Color("e4ebf0");
        float middle = box.GetCenter().X;
        string word = verdict ?? (won ? T("YOU ARE VICTORIOUS!") : T("YOU ARE DEFEATED"));
        int tall = (int)(box.Size.Y * 0.74f);
        tall = Math.Min(tall, (int)(tall * box.Size.X * 0.96f / Look.Wide(word, tall, Look.Title)));
        if (Language.Rtl) tall = tall * 3 / 4; // letters that go below the line need their place
        float line = box.Position.Y + box.Size.Y * (Language.Rtl ? 0.58f : 0.66f);
        foreach ((float down, float dark) in (ReadOnlySpan<(float, float)>)[(7, 0.30f), (4, 0.55f)]) Look.Plain(on, new Vector2(middle, line + down), word, tall, new Color(0, 0, 0, dark * strength), HorizontalAlignment.Center, Look.Title);
        Look.Plain(on, new Vector2(middle, line), word, tall, new Color(light, strength), HorizontalAlignment.Center, Look.Title);
        int letters = Menu.Letters(reason, 28, box.Size.X - 40, Look.Strong);
        var place = new Vector2(middle, box.End.Y - 14);
        // A soft dark of its own behind the sentence: what flies there may be as light as the letters.
        float half = Look.Wide(reason, letters, Look.Strong) / 2, soft = 90, mid = place.Y - 9;
        Color shade = new(0.01f, 0.03f, 0.05f, 0.62f * strength), none = new(shade, 0);
        foreach (float to in (ReadOnlySpan<float>)[-26, 26])
        {
            on.DrawPolygon([new(middle - half, mid + to), new(middle + half, mid + to), new(middle + half, mid), new(middle - half, mid)], [none, none, shade, shade]);
            foreach (int side in (ReadOnlySpan<int>)[-1, 1]) on.DrawPolygon([new(middle + side * half, mid + to), new(middle + side * (half + soft), mid), new(middle + side * half, mid)], [none, none, shade]);
        }
        foreach (Vector2 off in (ReadOnlySpan<Vector2>)[new(-2, 0), new(2, 0), new(0, -2), new(0, 2), new(-1.5f, 1.5f), new(1.5f, 1.5f), new(0, 4)]) Look.Plain(on, place + off, reason, letters, new Color(0.01f, 0.03f, 0.05f, 0.55f * strength), HorizontalAlignment.Center, Look.Strong);
        Look.Plain(on, place, reason, letters, new Color(Menu.Ink, strength), HorizontalAlignment.Center, Look.Strong);
    }
}

/// <summary>
/// One line over the whole match: how much of all strength was whose. The colour below it is the own one, so it goes up when things go well. Signs
/// stand where it turned, and a click on one shows that moment again. With more than two teams there is a line between each two of them.
/// </summary>
public sealed partial class StoryLine(Battle battle, Story? story, Func<bool>? told, Func<Saga?>? saga, Action<Turn>? replay) : Control
{
    private long[][] _strength = [];
    private Turn[] _turns = [];
    private int _turned = -1; // the tick of the turning point
    private double _age, _asked = -1;
    private bool _whole;
    private readonly List<(Vector2 Place, Turn Turn)> _signs = [];
    private const float Foot = 26, Sign = 17;

    /// <summary>For the self-test: where the signs are, on the screen.</summary>
    public IReadOnlyList<(Vector2 Place, Turn Turn)> Signs => [.. _signs.Select(s => (GlobalPosition + s.Place, s.Turn))];

    public override void _Ready() => MouseFilter = replay == null ? MouseFilterEnum.Ignore : MouseFilterEnum.Stop;

    public override void _Process(double delta)
    {
        _age += delta;
        if (!_whole && _age > _asked + 0.3) Ask();
        MouseDefaultCursorShape = Under(GetLocalMousePosition()) != null ? CursorShape.PointingHand : CursorShape.Arrow;
        QueueRedraw();
    }

    private void Ask()
    {
        _asked = _age;
        if (story == null)
        {
            // Without a tape: what each side has earned, or its points.
            _strength = [.. battle.Course.Moments.Select(m => m.Worth.Select(w => (long)w).ToArray())];
            _whole = true;
            return;
        }
        _whole = told?.Invoke() ?? true;
        _strength = saga?.Invoke()?.Strength ?? story.Strength; // points in a match about vents only
        if (!_whole) return;
        if (saga == null) { _turns = story.Turns(); return; }
        if (saga() is not { } all) { _whole = false; return; }
        (_turns, _turned) = (all.Signs, all.Turned?.Tick ?? -1);
    }

    private Turn? Under(Vector2 mouse) => _signs.Where(s => s.Place.DistanceTo(mouse) < Sign + 7).OrderBy(s => s.Place.DistanceTo(mouse)).Select(s => (Turn?)s.Turn).FirstOrDefault();

    public override void _GuiInput(InputEvent input)
    {
        if (input is not InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.Left } press || Under(press.Position) is not { } turn) return;
        Main.Click();
        AcceptEvent();
        replay?.Invoke(turn);
    }

    public override void _Draw()
    {
        Turn? hot = replay == null ? null : Under(GetLocalMousePosition());
        _signs.Clear();
        Look.Turn(this); // from right to left the match begins at the right, as in a replay
        var box = new Rect2(0, 6, Size.X, Size.Y - Foot - 6);
        DrawRect(box, new Color(0.02f, 0.05f, 0.075f, 0.8f));
        int count = _strength.Length;
        if (count < 2 || box.Size.Y < 20) return;
        int ends = Math.Max(1, battle.Match.World.Tick), sides = _strength[0].Length;
        // It runs in from the start of the match to its end.
        float shown = Mathf.SmoothStep(0, 1, (float)Math.Min(1, _age / 1.8)), known = story == null ? 1 : Math.Min(1, story.Ticks / (float)ends);
        int[] order = [.. Enumerable.Range(0, sides).OrderBy(s => s == Sides.Own ? 0 : 1).ThenBy(s => s)];
        int points = Math.Clamp((int)(box.Size.X / 5), 2, 400);
        var edges = new float[sides + 1][];
        for (int e = 0; e <= sides; e++) edges[e] = new float[points + 1];
        for (int p = 0; p <= points; p++)
        {
            double at = p / (double)points * (count - 1);
            long[] now = Mean(at, Math.Max(1, count / 90));
            double all = now.Sum(), so = 0;
            for (int e = 0; e < sides; e++) edges[e + 1][p] = (float)(all <= 0 ? (e + 1.0) / sides : (so += now[order[e]]) / all); // nobody has anything yet: all are equal
        }
        float right = box.Position.X + box.Size.X * Math.Min(shown, known);
        for (int e = 0; e < sides; e++)
        {
            var under = new List<Vector2>();
            var over = new List<Vector2>();
            for (int p = 0; p <= points; p++)
            {
                float x = X(p / (float)points * known);
                if (p > 0 && X((p - 1) / (float)points * known) > right) break;
                x = Math.Min(x, right);
                under.Add(new Vector2(x, box.End.Y - box.Size.Y * edges[e][p]));
                over.Add(new Vector2(x, box.End.Y - box.Size.Y * edges[e + 1][p]));
            }
            if (under.Count < 2) continue;
            Color colour = Sides.Colour(order[e]);
            for (int p = 1; p < under.Count; p++) DrawPrimitive([under[p - 1], over[p - 1], over[p], under[p]], [new(colour, 0.55f), new(colour, 0.80f), new(colour, 0.80f), new(colour, 0.55f)], []);
            if (e < sides - 1) { DrawPolyline([.. over], new Color(Menu.Dark, 0.7f), 7, true); DrawPolyline([.. over], Menu.Ink, 3.2f, true); }
        }
        DrawRect(new Rect2(box.Position.X, box.GetCenter().Y - 0.5f, box.Size.X, 1), new Color(1, 1, 1, 0.16f));
        DrawRect(box, new Color(0.55f, 0.75f, 0.84f, 0.35f), false, 1);
        foreach (Turn turn in _turns)
        {
            float part = Math.Min(1, turn.Tick / (float)ends), x = Math.Clamp(X(part), Sign + 4, Size.X - Sign - 4), y = Math.Clamp(box.End.Y - box.Size.Y * edges[1][(int)Math.Round(part * points)], box.Position.Y + Sign + 3, box.End.Y - Sign - 3);
            float grows = Mathf.SmoothStep(0, 0.35f, (float)_age - 0.25f - 1.6f * part), size = Sign * (hot?.Tick == turn.Tick ? 1.22f : 1) * (turn.Tick == _turned ? 1.25f : 1) * grows;
            if (grows <= 0) continue;
            var place = new Vector2(x, y);
            _signs.Add((Language.Rtl ? new Vector2(Size.X - x, y) : place, turn));
            Color colour = turn.Kind == TurnKind.End ? Menu.Gold : turn.Side >= 0 ? Sides.Colour(turn.Side) : Menu.Ink;
            DrawCircle(place, size + 3, new Color(0, 0, 0, 0.55f), true, -1, true);
            bool turned = turn.Tick == _turned, under = hot?.Tick == turn.Tick;
            DrawCircle(place, size, turned ? Menu.Gold : Menu.Dark, true, -1, true);
            DrawArc(place, size, 0, Mathf.Tau, 40, turned ? Colors.White : colour, 2.6f, true);
            Look.Icon(this, under ? "play" : SignOf(turn.Kind), place, size * 1.2f, turned ? Menu.Dark : under ? Menu.Gold : Menu.Ink);
            string time = Look.Minutes(turn.Tick);
            Look.Plain(this, new Vector2(Math.Clamp(x, 26, Size.X - 26), Size.Y - 5), time, 18, hot?.Tick == turn.Tick ? Menu.Gold : new Color("d3e2ea"), HorizontalAlignment.Center, Look.Strong);
        }

        float X(float part) => box.Position.X + box.Size.X * part;
    }

    // Over some seconds, so that the line is calm.
    private long[] Mean(double at, int reach)
    {
        var sum = new long[_strength[0].Length];
        for (int n = Math.Max(0, (int)at - reach); n <= Math.Min(_strength.Length - 1, (int)at + reach); n++) for (int s = 0; s < sum.Length; s++) sum[s] += _strength[n][s];
        return sum;
    }

    internal static string SignOf(TurnKind kind) => kind switch
    {
        TurnKind.FirstFight or TurnKind.Battle => "attack", TurnKind.Strike => "nuclear", TurnKind.MainLost => "base", TurnKind.GiantFalls => "lost", TurnKind.Out => "lost", TurnKind.Vent => "vent", _ => "flag",
    };
}
