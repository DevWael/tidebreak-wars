using Godot;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

// The plan that friends make together: a key is held, and the mouse draws on the ground or on the small map. What the shape says: Chalk.cs.
// A finished drawing is an order; the line under the hand is only shown, here and to the friends (Chalk letters in Together). docs/war-plan.md
public partial class Battle
{
    /// <summary>One line on the ground, whoever has drawn it and however far it is.</summary>
    internal sealed class Sketch
    {
        public int Player, Number = -1, Seed;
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

    private const double SecondStroke = 0.75, SecondByPad = 1.6;    // so long after a stroke a second one can make a cross of it
    private const double FadesIn = 0.7, WaitsForMatch = 6;

    /// <summary>Everything that is drawn now, for the ground and for the small map.</summary>
    internal IReadOnlyList<Sketch> Sketches => _sketches;
    private readonly List<Sketch> _sketches = [];
    private readonly List<List<Vector2>> _strokes = [];             // of the hand: at most the two that can become a cross
    private readonly List<Sketch> _underHand = [];
    private bool _pen, _byButton;
    private double _lifted;
    private int _sketched;
    private Node3D? _chalk;

    /// <summary>Somebody is there to see a plan, and the match goes on.</summary>
    public bool CanDraw => !Watching && !_led && !_demo && Now.Winner < 0 && Match.CanPlan(Player);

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
        else if (_pen && _strokes[^1] is var line && line[^1].DistanceTo(place) > Math.Max(0.6f, _zoom * 0.006f)) line.Add(place); else return;
        SketchHand();
        TellHand();
    }

    internal void PenUp()
    {
        if (!_pen) return;
        (_pen, _lifted) = (false, _time);
        // A quick click says nothing.
        if (LengthOf(_strokes[^1]) < Chalk.Shortest / 2000f) _strokes.RemoveAt(_strokes.Count - 1);
        else if (_strokes.Count == 2 || Reads() is { Kind: not PlanKind.Go }) FinishDrawing(); // it can be nothing else any more
        SketchHand();
    }

    /// <summary>Takes back what is under the mouse, or else the last one. Only the own ones.</summary>
    internal void WipeAt(Vector2? place, float near)
    {
        if (_strokes.Count > 0) { DropHand(); return; }
        Sketch? best = null;
        float least = near;
        foreach (Sketch s in _sketches)
            if (s.Player == Player && s.Number >= 0 && s.Gone == null && place is { } at && FarFrom(s, at) is var far && far < least) (best, least) = (s, far);
        best ??= _sketches.LastOrDefault(s => s.Player == Player && s.Number >= 0 && s.Gone == null);
        if (best == null) return;
        best.Gone = _time;
        _orders.Add(Match.Wipe(Player, best.Number));
        _sounds.Play("chalk-off"); // no text
    }

    private static float FarFrom(Sketch s, Vector2 at)
    {
        float least = float.MaxValue;
        for (int n = 1; n < s.Points.Length; n++) if (s.Kind != PlanKind.Avoid || n != 2) least = Math.Min(least, Geometry2D.GetClosestPointToSegment(at, s.Points[n - 1], s.Points[n]).DistanceTo(at));
        return s.Kind == PlanKind.Hold && Geometry2D.IsPointInPolygon(at, s.Points) ? least / 4 : least;
    }

    private static float LengthOf(IReadOnlyList<Vector2> line) { float sum = 0; for (int n = 1; n < line.Count; n++) sum += line[n].DistanceTo(line[n - 1]); return sum; }

    private (PlanKind Kind, (int X, int Y)[] Points)? Reads() => Chalk.Read([.. _strokes.Select(s => (IReadOnlyList<(int, int)>)[.. s.Select(p => ((int)(p.X * 1000), (int)(p.Y * 1000)))])]);

    private void FinishDrawing()
    {
        if (Reads() is { } said) LayPlan(said.Kind, [.. said.Points.Select(p => CellAt(new Vector3(p.X / 1000f, 0, p.Y / 1000f)))]);
        DropHand();
        _byButton = false;
    }

    /// <summary>The drawing is an order from here on. Until the match has it, the screen shows it as if it had.</summary>
    internal void LayPlan(PlanKind kind, int[] cells)
    {
        if (!CanDraw) return;
        _orders.Add(Match.Draw(Player, kind, cells));
        _sketches.Add(new Sketch { Player = Player, Kind = kind, Cells = cells, Points = PointsOf(cells), Born = _time - 9, Seed = ++_sketched, Changed = true });
        _sounds.Play(kind == PlanKind.Avoid ? "chalk-cross" : "chalk"); // no text
    }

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
        if (_sketches.Count == 0 && Now.Plans.Count == 0) return;
        foreach (PlanView plan in Now.Plans)
        {
            Sketch? sketch = _sketches.Find(s => s.Number == plan.Number) ?? _sketches.Find(s => s.Number < 0 && s.Player == plan.Player && s.Kind == plan.Kind && s.Cells.AsSpan().SequenceEqual(plan.Cells));
            if (sketch == null) _sketches.Add(sketch = new Sketch { Player = plan.Player, Kind = plan.Kind, Cells = plan.Cells, Points = PointsOf(plan.Cells), Born = Now.Tick - plan.Since > 40 ? _time - 9 : _time, Seed = ++_sketched, Changed = true });
            (sketch.Number, sketch.View) = (plan.Number, plan);
        }
        float wide = Math.Max(0.9f, _zoom * 0.0115f);
        for (int n = _sketches.Count - 1; n >= 0; n--)
        {
            Sketch s = _sketches[n];
            if (s.Kind != null && s.Gone == null && (s.Number >= 0 ? !Now.Plans.Exists(p => p.Number == s.Number) : _time - s.Born - 9 > WaitsForMatch && !Frozen)) s.Gone = _time;
            if (s.Gone is { } since && _time - since > FadesIn) { Forget(s); continue; }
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
    internal static Color ChalkOf(int player) => AllyMarks.ColourOf(player);

    internal float StrengthOf(Sketch s)
    {
        float strength = s.Gone is { } since ? 1 - (float)((_time - since) / FadesIn) : 1;
        if (s.View is { } view) strength *= Mathf.Clamp((view.Until - Now.Tick) / (float)Match.PlanFades, 0, 1);
        return Mathf.Clamp(strength, 0, 1);
    }
    /// <summary>One that comes from elsewhere at once draws itself, as quickly as a hand would.</summary>
    internal float GrownOf(Sketch s) => (float)Math.Clamp((_time - s.Born) / 0.55, 0, 1.1);
    internal bool Waits(Sketch s) => s.View is { Tidal: true } view && Now.Tick < view.Due;
    internal float FillOf(Sketch s) => s.View is { } view && view.Due > view.Since ? Mathf.Clamp((Now.Tick - view.Since) / (float)(view.Due - view.Since), 0, 1) : 1;
    private float BeatOf(Sketch s) => s.View is { Tidal: true } view && Now.Tick >= view.Due && Now.Tick < view.Due + 60 ? 0.5f + 0.5f * Mathf.Sin((Now.Tick - view.Due) * 0.5f) : 0;

    // ---- What friends see while the hand still draws ----

    private void TellHand() { }
    private void HearChalk() { }
}
