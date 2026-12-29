using Godot;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

// Survival and the walking island: where the next danger comes from lies there already as a faint line in its own colour, so that friends can draw
// their answer beside it. It is hollow, and fills until the wave starts. The ways are asked of the rules beside the drawing. docs/war-plan.md
public partial class Battle
{
    /// <summary>The ways of what comes: hollow lines, drawn like a plan and much fainter.</summary>
    internal IReadOnlyList<Sketch> Threats => _threats;
    private readonly List<Sketch> _threats = [];
    private Task<Vector2[][]>? _threatWork;
    private string _threatAsked = "";
    private int _threatSince;
    private float _threatFill;
    internal float ThreatFill => _threatFill;
    internal const float ThreatStrength = 0.5f;

    private void DrawThreats(float level)
    {
        string wanted = "";
        if (Now.Winner < 0 && Photo == null && !Filmed)
        {
            if (Now.Wave is { Fights: false, Groups.Length: > 0 } wave) wanted = $"{wave.Wave} {string.Join(' ', wave.Groups.Select(g => $"{g.From}.{g.Against}"))}"; // no text
            else if (Now.Isle is { State: IsleState.Walks } isle && isle.Goal.DistanceTo(isle.Place) > 60) wanted = $"i{(int)isle.Goal.X / 8} {(int)isle.Goal.Y / 8}"; // no text
        }
        if (wanted != _threatAsked && _threatWork is null or { IsCompleted: true })
        {
            (_threatAsked, _threatSince, _threatWork) = (wanted, Now.Tick, null);
            foreach (Sketch old in _threats) old.Gone ??= _time;
            if (Now.Isle is { } walks && wanted != "") _threatWork = Task.FromResult<Vector2[][]>([[walks.Place, walks.Goal]]);
            else if (Now.Wave is { } comes && wanted != "") _threatWork = AskWays(comes.Groups);
        }
        if (_threatWork is { IsCompleted: true } done)
        {
            _threatWork = null;
            if (done.IsCompletedSuccessfully)
                foreach (Vector2[] way in done.Result) if (way.Length > 1) _threats.Add(new Sketch { Player = (Match.Players.Length - 1), Kind = PlanKind.Go, Points = way, Born = _time, Seed = ++_sketched, Changed = true, Length = LengthOf(way) });
        }
        if (_threats.Count == 0) return;
        _threatFill = Now.Wave is { Fights: false } next ? Mathf.Clamp((Now.Tick - _threatSince) / (float)Math.Max(1, Now.Tick - _threatSince + next.Ticks), 0, 1)
            : Now.Isle is { } walker && _threats[^1].Points is [var began, .., var goal] ? Mathf.Clamp(1 - walker.Goal.DistanceTo(walker.Place) / Math.Max(1, began.DistanceTo(goal)), 0, 1) : 0; // so far it has come
        for (int n = _threats.Count - 1; n >= 0; n--)
        {
            Sketch s = _threats[n];
            float strength = s.Gone is { } since ? 1 - (float)((_time - since) / 2) : 1;
            if (strength <= 0) { s.Line?.QueueFree(); _threats.RemoveAt(n); continue; }
            if (s.Changed)
            {
                s.Changed = false;
                if (_chalk == null) AddChild(_chalk = new Node3D());
                _chalk.AddChild(s.Line = new ChalkLine(_terrain, s.Points, s.Kind, ChalkOf(s.Player), s.Seed));
            }
            s.Line!.Show(level, Math.Max(0.8f, _zoom * 0.0095f), ThreatStrength * strength, GrownOf(s), s.Gone == null ? _threatFill : 1, true);
        }
    }

    /// <summary>For each part of the wave the way to the base that it goes for: over land or sea as its units go, and through the air in one line.</summary>
    private Task<Vector2[][]> AskWays(WaveGroup[] groups)
    {
        World world = Match.World;
        var forecast = new RouteForecast(world, Player);
        int tick = Now.Tick + (Now.Wave?.Ticks ?? 0);
        (WaveGroup Group, UnitType Type, int Goal)[] all = [.. groups.Where(g => g.Units.Length > 0).Select(g => (g, world.Types[g.Units[0].Type], Map.Home(world.StartOf(g.Against), world.Types[g.Units[0].Type].Mover)))];
        return Beside.Run(() => all.Select(one =>
        {
            Vector2 At(int cell) => new Vector2(Map.CentreX(cell), Map.CentreY(cell)) / 1000;
            Vector2[] straight = [At(one.Group.From), At(one.Goal)];
            if (one.Type.Mover == Mover.Air) return straight;
            List<RouteLeg> legs = forecast.Plan(world.SideOf((Match.Players.Length - 1)), one.Type, one.Group.Units[0].From, tick, [(OrderKind.Move, one.Goal)]);
            Vector2[] way = [At(one.Group.From), .. legs.Where(l => l.Found).SelectMany(l => l.Points).Select(p => At(p.Cell))];
            if (way.Length < 3) return straight;
            // Few places are enough, and the line gets round between them.
            return [.. Chalk.Fewer([.. way.Select(p => ((int)(p.X * 1000), (int)(p.Y * 1000)))], 24).Select(p => new Vector2(p.X, p.Y) / 1000)];
        }).ToArray());
    }
}
