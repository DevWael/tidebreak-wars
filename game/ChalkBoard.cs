using Godot;
using TidebreakWars.Rules;
using TidebreakWars.Together;

namespace TidebreakWars.Game;

/// <summary>
/// What is drawn before the match, on the picture of its coast: at the table, on the set-up, and while the world is built. Everybody keeps his own,
/// sees those of his side, and gives his own as orders when the match begins. Then they lie on the ground. docs/war-plan.md
/// </summary>
internal static class EarlyPlan
{
    /// <param name="Points">In m.</param>
    internal sealed record Drawn(int Who, PlanKind Kind, Vector2[] Points);

    private static string _map = "";
    public static readonly List<Drawn> Mine = [], Theirs = [];

    /// <summary>The coast that is shown now. On another one the drawings would lie anywhere.</summary>
    /// <returns>Whether it is another one than before.</returns>
    public static bool For(string map)
    {
        if (map == _map) return false;
        Mine.Clear();
        Theirs.Clear();
        _map = map;
        return true;
    }

    public static void Forget() { Mine.Clear(); Theirs.Clear(); }

    /// <summary>The match begins: what was drawn for it lies on its ground.</summary>
    public static void Give(Battle battle)
    {
        if (battle.Match.Setup.Map == _map)
            foreach (Drawn one in Mine.TakeLast(Match.MostPlans)) battle.LayPlan(one.Kind, [.. one.Points.Select(battle.CellUnder)], quiet: true);
        Forget();
    }

    public static void Add(Drawn one, bool mine)
    {
        List<Drawn> all = mine ? Mine : Theirs;
        all.Add(one);
        if (all.Count(d => d.Who == one.Who) > Match.MostPlans) all.Remove(all.First(d => d.Who == one.Who));
    }
}

/// <summary>The picture of a coast as something to draw on: left draws, right takes back. It lies on a picture that fills it.</summary>
/// <param name="map">Its title.</param>
/// <param name="metres">How large the coast is.</param>
/// <param name="colour">Of a player, or of a chair at the table.</param>
/// <param name="lies">Where a place of the coast, in m, is seen on it, and the other way: for land that is seen from the side.</param>
/// <param name="company">Who sits there with whom. When it changes everybody shows his own again to those who are on his side now.</param>
internal sealed partial class ChalkBoard(Func<string> map, Func<Vector2> metres, Func<bool> can, Func<int> me, Func<int, Color> colour, Session? session = null, Func<string>? company = null, (Func<Vector2, Vector2> On, Func<Vector2, Vector2> Under)? lies = null) : Control
{
    private readonly List<List<Vector2>> _strokes = [];
    private readonly Dictionary<int, List<List<Vector2>>> _hands = []; // of the friends, while they draw
    private bool _pen, _could;
    private double _clock, _lifted, _told;
    private int _toldPoints;
    private bool _atTable;
    private string? _company;

    public override void _Ready()
    {
        SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        MouseFilter = MouseFilterEnum.Stop;
        FocusMode = FocusModeEnum.None;
        _atTable = session is { Stage: Together.Stage.Table };
    }

    /// <summary>For the self-test: where a place of the coast lies on the screen.</summary>
    internal Vector2 On(Vector2 place) => lies is { } seen ? seen.On(place) : place * Scale1;
    private Vector2 Scale1 => metres() is { X: > 0 } all ? Size / all : Vector2.One;
    private Vector2 Place(Vector2 at) => lies is { } seen ? seen.Under(at.Clamp(Vector2.Zero, Size - Vector2.One)) : at.Clamp(Vector2.Zero, Size - Vector2.One) / Scale1;

    public override void _GuiInput(InputEvent input)
    {
        if (!can()) return;
        switch (input)
        {
            case InputEventMouseButton { ButtonIndex: MouseButton.Left, Pressed: true } press:
                if (_strokes.Count > 1) _strokes.RemoveAt(0);
                _strokes.Add([Place(press.Position)]);
                (_pen, _toldPoints) = (true, 0);
                break;
            case InputEventMouseButton { ButtonIndex: MouseButton.Left, Pressed: false } when _pen: Lift(); break;
            case InputEventMouseMotion motion when _pen: if (Place(motion.Position) is var at && On(at).DistanceTo(On(_strokes[^1][^1])) > 1.5f) _strokes[^1].Add(at); break;
            case InputEventMouseButton { ButtonIndex: MouseButton.Right, Pressed: true }: Wipe(); break;
            default: return;
        }
        AcceptEvent();
        QueueRedraw();
    }

    private void Wipe()
    {
        if (_strokes.Count > 0) { _strokes.Clear(); _pen = false; Say(HandAct.Lift, []); }
        else if (EarlyPlan.Mine.Count > 0)
        {
            EarlyPlan.Mine.RemoveAt(EarlyPlan.Mine.Count - 1);
            Say(HandAct.Clear, []);
            foreach (EarlyPlan.Drawn one in EarlyPlan.Mine) Tell(one);
        }
    }

    private void Lift()
    {
        (_pen, _lifted) = (false, _clock);
        if (_strokes.Count == 2 && Read() is not { Kind: PlanKind.Avoid })
        {
            // No cross: two drawings, however quickly one came after the other.
            List<Vector2> second = _strokes[1];
            _strokes.RemoveAt(1);
            Finish();
            _strokes.Add(second);
        }
        if (Read() is { Kind: not PlanKind.Go }) Finish();
    }

    private (PlanKind Kind, (int X, int Y)[] Points)? Read() => Chalk.Read([.. _strokes.Select(s => (IReadOnlyList<(int, int)>)[.. s.Select(p => ((int)(p.X * 1000), (int)(p.Y * 1000)))])]);

    private void Finish()
    {
        if (Read() is { } said)
        {
            var one = new EarlyPlan.Drawn(me(), said.Kind, [.. said.Points.Select(p => new Vector2(p.X, p.Y) / 1000)]);
            EarlyPlan.Add(one, true);
            Tell(one);
        }
        else Say(HandAct.Lift, []);
        _strokes.Clear();
        _pen = false;
        QueueRedraw();
    }

    /// <summary>The match begins while he still draws: what is there counts.</summary>
    public void End()
    {
        if (_strokes.Count == 2 && Read() is not { Kind: PlanKind.Avoid }) Lift();
        if (_strokes.Count > 0) Finish();
    }

    public override void _ExitTree() => End();

    private void Say(HandAct act, IReadOnlyList<Vector2> points, PlanKind kind = PlanKind.Go) => session?.ShowHand(act, kind, [.. points.Select(p => ((int)(p.X * 10), (int)(p.Y * 10)))]);
    private void Tell(EarlyPlan.Drawn one) => Say(HandAct.Lay, one.Points, one.Kind);

    public override void _Process(double delta)
    {
        _clock += delta;
        if (map() == "") return; // nobody sits at this table yet, or no more
        bool may = can();
        if (may && !_could) Cursors.TakeChalk(); // the only word about it: over the coast the pointer is a piece of chalk
        if (EarlyPlan.For(map()) || may != _could) { (_could, _pen) = (may, false); _strokes.Clear(); QueueRedraw(); }
        if ((company?.Invoke() ?? "") is var now && now != _company) // no text
        {
            _company = now;
            EarlyPlan.Theirs.Clear();
            _hands.Clear();
            for (int n = 0; n < EarlyPlan.Mine.Count; n++) EarlyPlan.Mine[n] = EarlyPlan.Mine[n] with { Who = me() }; // at the table he had the number of his chair
            Say(HandAct.Clear, []);
            foreach (EarlyPlan.Drawn one in EarlyPlan.Mine) Tell(one);
            QueueRedraw();
        }
        MouseDefaultCursorShape = may ? CursorShape.Cross : CursorShape.Arrow;
        if (_strokes.Count > 0 && !_pen && _clock - _lifted > (Pad.InUse ? Battle.SecondByPad : Battle.SecondStroke)) Finish();
        if (_pen && _clock - _told > 0.07 && _strokes[^1].Count > _toldPoints)
        {
            Say(_toldPoints == 0 ? HandAct.Begin : HandAct.More, _strokes[^1].GetRange(_toldPoints, _strokes[^1].Count - _toldPoints));
            (_told, _toldPoints) = (_clock, _strokes[^1].Count);
        }
        while (session?.NextHand(_atTable) is { } note) { Hear(note); QueueRedraw(); }
    }

    private void Hear(HandNote note)
    {
        Vector2[] points = [.. note.Points.Select(p => new Vector2(p.X, p.Y) / 10)];
        if (!_hands.TryGetValue(note.Who, out List<List<Vector2>>? hand)) _hands[note.Who] = hand = [];
        switch (note.Act)
        {
            case HandAct.Begin: if (hand.Count > 1) hand.RemoveAt(0); hand.Add([.. points]); break;
            case HandAct.More: if (hand.Count > 0 && hand[^1].Count < 2000) hand[^1].AddRange(points); break;
            case HandAct.Lift: hand.Clear(); break;
            case HandAct.Clear: EarlyPlan.Theirs.RemoveAll(d => d.Who == note.Who); break;
            case HandAct.Lay: hand.Clear(); EarlyPlan.Add(new EarlyPlan.Drawn(note.Who, note.Kind, points), false); break;
        }
    }

    public override void _Draw()
    {
        if (!can()) return;
        foreach (EarlyPlan.Drawn one in EarlyPlan.Theirs.Concat(EarlyPlan.Mine))
        {
            Vector2[] line = one.Kind is PlanKind.Avoid ? one.Points : ChalkLine.Smooth(one.Points, one.Kind == PlanKind.Hold);
            ChalkMap.Paint(this, [.. line.Select(On)], one.Kind, colour(one.Who), 1, 1, 6);
        }
        foreach ((int who, List<List<Vector2>> hand) in _hands) foreach (List<Vector2> line in hand) if (line.Count > 1) ChalkMap.Paint(this, [.. line.Select(On)], null, colour(who), 1, 1, 6);
        foreach (List<Vector2> line in _strokes) if (line.Count > 1) ChalkMap.Paint(this, [.. line.Select(On)], null, colour(me()), 1, 1, 6);
    }
}

/// <summary>Which key draws. Its sign is a small dot on most keyboards, so it stands under Esc as it does there.</summary>
internal sealed partial class ChalkKey : Control
{
    public override void _Ready()
    {
        MouseFilter = MouseFilterEnum.Ignore;
        CustomMinimumSize = new Vector2(96, 54);
    }

    public override void _Draw()
    {
        bool usual = Keys.Get(Act.Draw).Code == Key.Quoteleft;
        float middle = Size.Y / 2;
        if (!usual) { Look.Cap(this, new Vector2(0, middle - 14), Keys.Name(Act.Draw), 18); return; }
        Keycap(new Rect2(0, middle - 27, 40, 24), "Esc", 14, 0.45f); // no text
        Keycap(new Rect2(0, middle - 1, 40, 28), Keys.Short(Act.Draw), 22, 1);
        Look.Icon(this, "chalk", new Vector2(62, middle + 13), 24, Look.Ink);
    }

    private void Keycap(Rect2 at, string text, int size, float strong)
    {
        DrawStyleBox(new StyleBoxFlat { BgColor = new Color(Menu.Dark, 0.9f), BorderColor = strong == 1 ? Menu.Gold : new Color(Look.Quiet, strong), BorderWidthBottom = 3, BorderWidthLeft = 2, BorderWidthRight = 2, BorderWidthTop = 2, CornerRadiusBottomLeft = 5, CornerRadiusBottomRight = 5, CornerRadiusTopLeft = 5, CornerRadiusTopRight = 5 }, at);
        Look.Plain(this, new Vector2(at.GetCenter().X - Look.Wide(text, size, Look.Strong) / 2, at.GetCenter().Y + size * 0.36f), text, size, new Color(Look.Ink, strong), font: Look.Strong);
    }
}
