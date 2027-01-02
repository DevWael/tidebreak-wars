using Godot;
using TidebreakWars.Rules;
using TidebreakWars.Together;

namespace TidebreakWars.Game;

// The plan that friends make together: a key is held, and the mouse draws on the ground or on the small map. What the shape says: Chalk.cs.
// A finished drawing is an order; the line under the hand is only shown, here and to the friends (Chalk letters in Together). docs/war-plan.md
public partial class Battle
{
    /// <summary>One line on the ground, whoever has drawn it and however far it is.</summary>
    internal sealed class Sketch
    {
        public int Player, Number = -1, Seed;
        public bool Unwanted;                       // taken back before the match had it
        public bool Hand;                           // the line under the hand of a friend
        public PlanKind? Kind;
        public Vector2[] Points = [];               // m
        public double Born;
        public double? Gone;                        // since when it fades
        public PlanView? View;
        public ChalkLine? Line;
        public int[] Cells = [];
        public bool Changed;
        public float Length;
    }

    internal const double SecondStroke = 0.75, SecondByPad = 1.6;    // so long after a stroke a second one can make a cross of it
    private const double FadesIn = 0.7, WaitsForMatch = 6;

    /// <summary>Everything that is drawn now, for the ground and for the small map.</summary>
    internal IReadOnlyList<Sketch> Sketches => _sketches;
    private readonly List<Sketch> _sketches = [];
    private readonly List<List<Vector2>> _strokes = [];             // of the hand: at most the two that can become a cross
    private readonly List<Sketch> _underHand = [];
    private bool _pen, _byButton;
    private double _lifted, _scratched;
    private int _sketched;
    private Node3D? _chalk;

    /// <summary>Somebody is there to see a plan, and the match goes on.</summary>
    public bool CanDraw => Together is not { Open: true } && !Watching && !_led && !_demo && Now.Winner < 0 && Match.CanPlan(Player);

    /// <summary>The mouse is a piece of chalk now.</summary>
    public bool Draws => CanDraw && !Paused && (_byButton || Keys.Holds(Act.Draw));
    /// <summary>The line under the hand is being drawn.</summary>
    public bool PenDown => _pen;

    /// <summary>The button on the screen, or a controller: the next drawing needs no key.</summary>
    public void TakeChalk() { bool same = _byButton; EndMode(); _byButton = !same && CanDraw; }

    internal void PenAt(Vector2 place, bool begins)
    {
        if (begins)
        {
            if (_strokes.Count > 1) _strokes.RemoveAt(0);
            _strokes.Add([place]);
            _pen = true;
        }
        else if (_pen && _strokes[^1] is { Count: < 2000 } line && line[^1].DistanceTo(place) > Math.Max(0.6f, _zoom * 0.006f)) { line.Add(place); if (_time - _scratched > 0.17) { _sounds.Play("chalk"); _scratched = _time; } } else return; // no text
        SketchHand();
        TellHand();
    }

    internal void PenUp()
    {
        if (!_pen) return;
        (_pen, _lifted) = (false, _time);
        // A quick click says nothing.
        if (LengthOf(_strokes[^1]) < Chalk.Shortest / 2000f) _strokes.RemoveAt(_strokes.Count - 1);
        else if (Reads() is { Kind: not PlanKind.Go } said && (_strokes.Count == 1 || said.Kind == PlanKind.Avoid)) FinishDrawing(); // it can be nothing else any more
        else if (_strokes.Count == 2) SetFirstApart();
        SketchHand();
    }

    /// <summary>Takes back what is under the mouse, or else the last one. Only the own ones.</summary>
    internal void WipeAt(Vector2? place, float near)
    {
        if (_strokes.Count > 0) { DropHand(); return; }
        Sketch? best = null;
        float least = near;
        foreach (Sketch s in _sketches)
            if (Mine(s) && place is { } at && FarFrom(s, at) is var far && far < least) (best, least) = (s, far);
        if (best == null && _byButton) { _byButton = false; return; } // he has thought better of it, as with every other button
        best ??= _sketches.LastOrDefault(Mine);
        if (best == null) return;
        best.Gone = _time;
        if (best.Number >= 0) _orders.Add(Match.Wipe(Player, best.Number));
        else if (_orders.RemoveAll(o => o.Kind == OrderKind.Draw && ReferenceEquals(o.Units, best.Cells)) == 0) best.Unwanted = true; // it is on its way
        _sounds.Play("chalkoff"); // no text
    }

    private static bool Mine(Sketch s) => s.Player == Player && s.Kind != null && !s.Hand && s.Gone == null;

    private static float FarFrom(Sketch s, Vector2 at)
    {
        float least = float.MaxValue;
        for (int n = 1; n < s.Points.Length; n++) if (s.Kind != PlanKind.Avoid || n != 2) least = Math.Min(least, Geometry2D.GetClosestPointToSegment(at, s.Points[n - 1], s.Points[n]).DistanceTo(at));
        return s.Kind == PlanKind.Hold && Geometry2D.IsPointInPolygon(at, s.Points) ? least / 4 : least;
    }

    private static float LengthOf(IReadOnlyList<Vector2> line) { float sum = 0; for (int n = 1; n < line.Count; n++) sum += line[n].DistanceTo(line[n - 1]); return sum; }

    private (PlanKind Kind, (int X, int Y)[] Points)? Reads() => Chalk.Read([.. _strokes.Select(s => (IReadOnlyList<(int, int)>)[.. s.Select(p => ((int)(p.X * 1000), (int)(p.Y * 1000)))])]);

    /// <summary>Two strokes that are no cross are two drawings, however quickly one came after the other.</summary>
    private void SetFirstApart()
    {
        List<Vector2> second = _strokes[1];
        _strokes.RemoveAt(1);
        Lay();
        _strokes[0] = second;
        SketchHand();
        if (Reads() is { Kind: not PlanKind.Go }) FinishDrawing();
    }

    private void Lay() { if (Reads() is { } said) LayPlan(said.Kind, [.. said.Points.Select(p => CellUnder(new Vector2(p.X, p.Y) / 1000))]); }

    private void FinishDrawing()
    {
        Lay();
        DropHand();
        _byButton = false;
    }

    /// <summary>The drawing is an order from here on. Until the match has it, the screen shows it as if it had.</summary>
    internal void LayPlan(PlanKind kind, int[] cells, bool quiet = false)
    {
        if (!CanDraw) return;
        _orders.Add(Match.Draw(Player, kind, cells));
        _sketches.Add(new Sketch { Player = Player, Kind = kind, Cells = cells, Points = PointsOf(cells), Born = _time - 9, Seed = ++_sketched, Changed = true });
        if (!quiet) _sounds.Play("chalk"); // no text
    }

    internal int CellUnder(Vector2 place) => Map.CellAt(Math.Clamp((int)(place.X * 1000), 0, Map.Wide * Map.CellSize - 1), Math.Clamp((int)(place.Y * 1000), 0, Map.High * Map.CellSize - 1));
    private Vector2[] PointsOf(int[] cells) => [.. cells.Select(c => new Vector2(Map.CentreX(c), Map.CentreY(c)) / 1000)];

    private void DropHand()
    {
        _strokes.Clear();
        _pen = false;
        SketchHand();
        TellHand();
    }

    private void SketchHand()
    {
        while (_underHand.Count > _strokes.Count) { Forget(_underHand[^1]); _underHand.RemoveAt(_underHand.Count - 1); }
        for (int n = 0; n < _strokes.Count; n++)
        {
            if (n == _underHand.Count) { var fresh = new Sketch { Player = Player, Born = _time - 9, Seed = ++_sketched }; _underHand.Add(fresh); _sketches.Add(fresh); }
            if (_underHand[n].Points.Length == _strokes[n].Count && n < _strokes.Count - 1) continue;
            (_underHand[n].Points, _underHand[n].Changed) = ([.. _strokes[n]], true);
        }
    }

    private void Forget(Sketch sketch) { sketch.Line?.QueueFree(); _sketches.Remove(sketch); }

    /// <summary>In every picture. Without a drawing it returns at once.</summary>
    private void DrawPlans(float level)
    {
        if (_strokes.Count > 0 && !_pen && (_time - _lifted > (_byButton ? SecondByPad : SecondStroke) || !Draws)) FinishDrawing();
        else if (_pen && !Draws) PenUp();
        HearChalk();
        if (Match.Survival != null || Match.Isle != null || _threats.Count > 0) DrawThreats(level);
        if (_sketches.Count == 0 && Now.Plans.Count == 0) return;
        foreach (PlanView plan in Now.Plans)
        {
            Sketch? sketch = _sketches.Find(s => s.Number == plan.Number) ?? _sketches.Find(s => !s.Hand && s.Number < 0 && s.Player == plan.Player && s.Kind == plan.Kind && s.Cells.AsSpan().SequenceEqual(plan.Cells));
            if (sketch == null) _sketches.Add(sketch = new Sketch { Player = plan.Player, Kind = plan.Kind, Cells = plan.Cells, Points = PointsOf(plan.Cells), Born = Now.Tick - plan.Since > 40 || _sketches.Exists(h => h.Hand && h.Player == plan.Player) ? _time - 9 : _time, Seed = ++_sketched, Changed = true });
            (sketch.Number, sketch.View) = (plan.Number, plan);
            if (sketch.Unwanted) { sketch.Unwanted = false; _orders.Add(Match.Wipe(Player, plan.Number)); }
        }
        float wide = Math.Max(0.9f, _zoom * 0.0115f);
        for (int n = _sketches.Count - 1; n >= 0; n--)
        {
            Sketch s = _sketches[n];
            if (s.Number < 0 && s.Kind != null && (Paused || Frozen)) s.Born = _time - 9; // the match has not come to it yet
            if (s.Kind != null && s.Gone == null && (s.Number >= 0 ? !Now.Plans.Exists(p => p.Number == s.Number) : _time - s.Born - 9 > WaitsForMatch && !Frozen && !Unheard.Any(o => ReferenceEquals(o.Units, s.Cells)))) s.Gone = _time;
            if (s.Gone is { } since && _time - since > (s.Unwanted ? WaitsForMatch : FadesIn)) { Forget(s); continue; }
            if (s.Changed)
            {
                s.Changed = false;
                if (_chalk == null) AddChild(_chalk = new Node3D());
                if (s.Line == null) _chalk.AddChild(s.Line = new ChalkLine(_terrain, s.Points, s.Kind, ChalkOf(s.Player), s.Seed)); else s.Line.Shape(s.Points, s.Kind);
                s.Length = LengthOf(s.Points);
            }
            s.Line!.Show(level, wide * (s.Kind == PlanKind.Go ? 1.25f : 1), StrengthOf(s), GrownOf(s), FillOf(s), Waits(s), BeatOf(s));
        }
    }

    /// <summary>The colour of a player as chalk: light enough for dark water, and never white.</summary>
    internal static Color ChalkOf(int player) => Sides.ColourOf(player) is var colour && colour.Luminance < 0.42f ? colour.Lightened(0.30f) : colour;

    internal float StrengthOf(Sketch s)
    {
        float strength = s.Gone is { } since ? 1 - (float)((_time - since) / FadesIn) : 1;
        if (s.View is { } view) strength *= Mathf.Clamp((view.Until - Now.Tick) / (float)Match.PlanFades, 0, 1);
        // Many plans at once must not cover the ground: only the newest are quite clear. One that waits for the sea stays easy to see.
        int newer = 0;
        if (s.Number >= 0) foreach (Sketch other in _sketches) if (other.Number > s.Number && other.Gone == null) newer++;
        if (newer > 2) strength *= Math.Max(Waits(s) ? 0.75f : 0.42f, 1 - 0.14f * (newer - 2));
        return Mathf.Clamp(strength, 0, 1);
    }
    /// <summary>One that comes from elsewhere at once draws itself, as quickly as a hand would.</summary>
    internal float GrownOf(Sketch s) => (float)Math.Clamp((_time - s.Born) / 0.55, 0, 1.1);
    internal bool Waits(Sketch s) => s.View is { Tidal: true } view && Now.Tick < view.Due;
    internal float FillOf(Sketch s) => s.View is { } view && view.Due > view.Since ? Mathf.Clamp((Now.Tick - view.Since) / (float)(view.Due - view.Since), 0, 1) : 1;
    /// <summary>The sea has gone: from 0 to 1, for three seconds.</summary>
    private float BeatOf(Sketch s) => s.View is { Tidal: true } view && Now.Tick - view.Due is >= 0 and < 60 and var since ? (since + 1) / 60f : 0;

    // ---- What friends see while the hand still draws ----

    private double _handTold;
    private int _handPoints, _handStrokes;

    private void TellHand()
    {
        if (Together is not { HasFriend: true }) return;
        if (_strokes.Count == 0) { if (_handStrokes > 0) Together.ShowHand(HandAct.Lift, PlanKind.Go, []); (_handStrokes, _handPoints) = (0, 0); return; }
        List<Vector2> line = _strokes[^1];
        if (_strokes.Count != _handStrokes) (_handStrokes, _handPoints) = (_strokes.Count, 0);
        else if (_time - _handTold < 0.07 && _pen) return;
        if (line.Count <= _handPoints) return;
        Together.ShowHand(_handPoints == 0 ? HandAct.Begin : HandAct.More, PlanKind.Go, [.. line.Skip(_handPoints).Select(p => ((int)(p.X * 10), (int)(p.Y * 10)))]);
        (_handPoints, _handTold) = (line.Count, _time);
    }

    private void HearChalk()
    {
        while (Together?.NextHand() is { } note)
        {
            if (note.AtTable || note.Act is HandAct.Lay or HandAct.Clear) continue; // from before the match: these come as orders
            List<Sketch> hand = _sketches.FindAll(s => s.Hand && s.Player == note.Who);
            Vector2[] points = [.. note.Points.Select(p => new Vector2(p.X, p.Y) / 10)];
            switch (note.Act)
            {
                case HandAct.Begin:
                    if (hand.Count > 1) Forget(hand[0]);
                    _sketches.Add(new Sketch { Player = note.Who, Hand = true, Points = points, Born = _time - 9, Seed = ++_sketched, Changed = true });
                    break;
                case HandAct.More when hand.Count > 0 && hand[^1].Points.Length < 3000: (hand[^1].Points, hand[^1].Changed, hand[^1].Born) = ([.. hand[^1].Points, .. points], true, _time - 9); break;
                case HandAct.Lift: foreach (Sketch s in hand) s.Gone ??= _time; break;
            }
        }
        // A friend whose last word was lost, or who is gone.
        foreach (Sketch s in _sketches) if (s.Hand && s.Gone == null && _time - s.Born > 9 + WaitsForMatch) s.Gone = _time;
    }
}
