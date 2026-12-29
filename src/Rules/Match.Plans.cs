namespace TidebreakWars.Rules;

/// <summary>Something that somebody has drawn on the map for all of his side.</summary>
/// <param name="number">Counts up in a match.</param>
/// <param name="cells">The line. Of a cross the ends of its two strokes, one after the other.</param>
public sealed class WarPlan(int number, byte player, PlanKind kind, int[] cells, int since)
{
    public readonly int Number = number, Since = since;
    public readonly byte Player = player;
    public readonly PlanKind Kind = kind;
    public readonly int[] Cells = cells;
    /// <summary>The tick in which it is time to go. For an arrow over a flat the sea decides it.</summary>
    public int Due = since;
    /// <summary>The arrow waits, or has waited, for low water.</summary>
    public bool Tidal;
    /// <summary>The tick in which it has faded away.</summary>
    public int Until;
    /// <summary>What it is about: the tip of an arrow, or the middle of a ring or a cross.</summary>
    public int Middle;
    /// <summary>How far a ring or a cross reaches from its middle, in mm.</summary>
    public int Reach;
}

/// <summary>A drawing as one side sees it.</summary>
/// <param name="Coming">Who goes for it, a bit for each player.</param>
/// <param name="There">Who of them is there.</param>
public readonly record struct PlanView(int Number, byte Player, PlanKind Kind, int[] Cells, int Since, int Due, bool Tidal, int Until, int Coming, int There);

// The plan that friends make together: one draws on the map, all of his side see it, and computers do it (Builder.Plans.cs). A drawing is an
// order like every other, so it is in replays and saves, and all computers of a match together have the same. docs/war-plan.md
public sealed partial class Match
{
    /// <summary>So many drawings of one player lie there at once. One more takes the place of his oldest.</summary>
    public const int MostPlans = 8;
    /// <summary>So long a drawing takes to fade away at its end.</summary>
    public const int PlanFades = 4 * Tide.TicksPerSecond;
    private const int GoLasts = 3 * 60 * Tide.TicksPerSecond, HoldLasts = 8 * 60 * Tide.TicksPerSecond, LooksAgain = 12 * Tide.TicksPerSecond;
    private const int Marches = 325 * 4 / 5;        // mm a tick along the arrow: a tank, with some time for the turns
    private const long MostLength = 12_000_000;     // mm. Longer than any way on the largest map; what is longer says nothing, and would cost much
    private const long AtTip = 60_000L * 60_000;

    private readonly List<WarPlan> _plans = [];
    private readonly List<Command> _drawn = [];     // what comes in this tick
    private int _plansMade;

    /// <summary>What lies on the map now, of all sides.</summary>
    public IReadOnlyList<WarPlan> Plans => _plans;

    /// <summary>Whether somebody on his side can see what a player draws.</summary>
    public bool CanPlan(int player)
    {
        for (int p = 0; p < Players.Length; p++) if (IsAlly(player, p)) return true;
        return false;
    }

    /// <summary>The order for a drawing. The places are cells of the map.</summary>
    public static Command Draw(byte player, PlanKind kind, int[] cells) => new(player, OrderKind.Draw, -1, -1, cells, Type: (int)kind);
    /// <summary>The order that takes one back.</summary>
    public static Command Wipe(byte player, int number) => new(player, OrderKind.Draw, -1, number, []);

    private void RunPlans()
    {
        // Of what one player draws in one tick only the last ones can stay, so only these are worked out.
        for (int n = 0; n < _drawn.Count; n++)
        {
            int later = 0;
            for (int m = n + 1; m < _drawn.Count; m++) if (_drawn[m].Player == _drawn[n].Player && _drawn[m].Units.Length > 0) later++;
            if (_drawn[n].Units.Length == 0 || later < MostPlans) TakeDrawing(_drawn[n]);
        }
        _drawn.Clear();
        if (_plans.Count == 0) return;
        for (int n = _plans.Count - 1; n >= 0; n--) if (World.Tick >= _plans[n].Until || Players[_plans[n].Player].Out) _plans.RemoveAt(n);
        if (World.Tick % Tide.TicksPerSecond != 0) return;
        foreach (WarPlan plan in _plans)
        {
            if (plan.Kind != PlanKind.Go) continue;
            // Somebody may hold the sea meanwhile.
            if (plan.Until <= World.Tick + PlanFades) continue; // it goes already, or was taken back
            if (plan.Tidal && World.Tick < plan.Due) { plan.Due = Map.WhenDry(plan.Cells, World.Tick, Marches); plan.Until = plan.Due + GoLasts; }
            else if (World.Tick >= plan.Due + LooksAgain && IsDone(plan)) plan.Until = World.Tick + PlanFades;
        }
    }

    private void TakeDrawing(Command order)
    {
        if (order.Player >= Players.Length || Players[order.Player].Out) return;
        if (order.Units.Length == 0) { foreach (WarPlan old in _plans) if (old.Player == order.Player && old.Number == order.Target) old.Until = Math.Min(old.Until, World.Tick + 6); return; }
        if (order.Type is < 0 or > (int)PlanKind.Avoid || order.Units.Length > Chalk.MostPoints || !CanPlan(order.Player)) return;
        var kind = (PlanKind)order.Type;
        int count = order.Units.Length;
        if (kind == PlanKind.Go && count < 2 || kind == PlanKind.Hold && count < 3 || kind == PlanKind.Avoid && count != 4) return;
        foreach (int cell in order.Units) if (!Map.InGrid(cell) || !Map.Has(cell)) return;
        long length = 0;
        for (int n = 1; n < count; n++) if ((length += Numbers.Sqrt(Map.Between(order.Units[n - 1], order.Units[n]))) > MostLength) return;
        var plan = new WarPlan(++_plansMade, order.Player, kind, [.. order.Units], World.Tick);
        if (kind == PlanKind.Go)
        {
            plan.Middle = plan.Cells[^1];
            plan.Tidal = Map.CrossesFlats(plan.Cells);
            plan.Due = plan.Tidal ? Map.WhenDry(plan.Cells, World.Tick, Marches) : World.Tick;
            plan.Tidal = plan.Due > World.Tick;
            plan.Until = plan.Due + GoLasts;
        }
        else
        {
            int left = int.MaxValue, right = 0, up = int.MaxValue, down = 0;
            foreach (int cell in plan.Cells) (left, right, up, down) = (Math.Min(left, Map.CentreX(cell)), Math.Max(right, Map.CentreX(cell)), Math.Min(up, Map.CentreY(cell)), Math.Max(down, Map.CentreY(cell)));
            plan.Middle = Map.CellAt((left + right) / 2, (up + down) / 2);
            plan.Reach = Math.Max(right - left, down - up) / 2;
            plan.Until = World.Tick + HoldLasts;
        }
        if (_plans.Count(p => p.Player == order.Player) >= MostPlans) _plans.RemoveAt(_plans.FindIndex(p => p.Player == order.Player));
        _plans.Add(plan);
    }

    /// <summary>Somebody who can fight stands at the tip of an arrow, and nobody is on his way there any more.</summary>
    private bool IsDone(WarPlan plan)
    {
        bool there = false;
        for (int i = 0; i < World.Count; i++)
        {
            if (!World.Alive[i] || World.Team[i] != Setup.Players[plan.Player].Side || World.TypeOf(i) is not { Damage: > 0, IsBuilding: false, Jet: false }) continue;
            if (Map.Between(World.CellOf(i), plan.Middle) < AtTip) there = true;
            else if (World.GoalOf(i) is >= 0 and var goal && Map.Between(goal, plan.Middle) < AtTip) return false;
        }
        return there;
    }

    /// <summary>What a side sees of all that is drawn: only its own. Below 0: everything, for whoever watches a replay with all eyes.</summary>
    public void ReadPlans(int side, List<PlanView> into)
    {
        into.Clear();
        foreach (WarPlan plan in _plans)
        {
            if (side >= 0 && Setup.Players[plan.Player].Side != side) continue;
            int coming = 0, there = 0;
            foreach (Builder builder in _builders) if (builder.Serves(plan.Number) is { } share) { coming |= 1 << builder.Who; if (share) there |= 1 << builder.Who; }
            into.Add(new PlanView(plan.Number, plan.Player, plan.Kind, plan.Cells, plan.Since, plan.Due, plan.Tidal, plan.Until, coming, there));
        }
        if (into.Count > 0 && side >= 0) AddPersons(side, into);
    }

    // A friend who sends his own units there comes along too, and he does not have to say so.
    private void AddPersons(int side, List<PlanView> into)
    {
        Span<int> sent = stackalloc int[into.Count * Players.Length], there = stackalloc int[into.Count * Players.Length];
        sent.Clear();
        there.Clear();
        for (int i = 0; i < World.Count; i++)
        {
            if (!World.Alive[i] || World.Team[i] != side || Setup.Players[World.Player[i]].Computer != null || World.TypeOf(i) is not { Damage: > 0, IsBuilding: false }) continue;
            int goal = World.GoalOf(i), here = World.CellOf(i);
            for (int n = 0; n < into.Count; n++)
            {
                PlanView plan = into[n];
                if (plan.Kind == PlanKind.Avoid || plan.Player == World.Player[i] || Of(plan.Number) is not { } drawn) continue;
                long reach = plan.Kind == PlanKind.Go ? AtTip : (long)drawn.Reach * drawn.Reach;
                if (Map.Between(here, drawn.Middle) < reach) { there[n * Players.Length + World.Player[i]]++; sent[n * Players.Length + World.Player[i]]++; }
                else if (goal >= 0 && Map.Between(goal, drawn.Middle) < reach) sent[n * Players.Length + World.Player[i]]++;
            }
        }
        for (int n = 0; n < into.Count; n++)
            for (int p = 0; p < Players.Length; p++)
                if (sent[n * Players.Length + p] >= 2) into[n] = into[n] with { Coming = into[n].Coming | 1 << p, There = into[n].There | (there[n * Players.Length + p] >= 2 ? 1 << p : 0) };
    }

    internal WarPlan? Of(int number) { foreach (WarPlan plan in _plans) if (plan.Number == number) return plan; return null; }

    // A match in which nobody draws keeps the fingerprint that it always had.
    private void AddPlans(ref Hash hash)
    {
        foreach (WarPlan plan in _plans) { hash.Add(plan.Number); hash.Add(plan.Player << 8 | (int)plan.Kind); hash.Add(plan.Due); hash.Add(plan.Until); foreach (int cell in plan.Cells) hash.Add(cell); }
    }
}

public sealed partial class Map
{
    private const int Between2 = 4_000;             // mm between two places of a line that are looked at

    /// <summary>The cells under a line, one after another.</summary>
    internal IEnumerable<int> Under(int[] line)
    {
        for (int n = 1; n < line.Length; n++)
        {
            (int x, int y) = (CentreX(line[n - 1]), CentreY(line[n - 1]));
            int steps = Math.Max(1, Numbers.Sqrt(Between(line[n - 1], line[n])) / Between2), dx = CentreX(line[n]) - x, dy = CentreY(line[n]) - y;
            for (int s = 0; s < steps; s++) yield return CellAt(x + (int)((long)dx * s / steps), y + (int)((long)dy * s / steps));
        }
        yield return line[^1];
    }

    /// <summary>For pictures: whether the straight line between two places goes over flats.</summary>
    public bool CrossesFlatsFrom(int from, int to) => CrossesFlats([from, to]);

    /// <summary>Whether a line goes over ground that tanks can only use at low water, and not mainly over deep water where they never come.</summary>
    internal bool CrossesFlats(int[] line)
    {
        if (Clock.Still) return false;
        int flats = 0, deep = 0, all = 0;
        foreach (int cell in Under(line)) { all++; if (!EverOpen(Mover.Land, cell)) deep++; else if (!NeverCloses(Mover.Land, cell)) flats++; }
        return flats > 0 && deep * 6 <= all;
    }

    /// <summary>The first tick in which all of a line is dry, and stays so until somebody with this speed has come along it. When it is too long for one low water, the tick in which it opens.</summary>
    internal int WhenDry(int[] line, int tick, int speed)
    {
        var flats = new List<int>();
        int length = 0;
        foreach (int cell in Under(line)) { length += Between2; if (EverOpen(Mover.Land, cell) && !NeverCloses(Mover.Land, cell)) flats.Add(cell); }
        int needs = length / speed, at = tick, opened = tick;
        for (int turn = 0; turn < 6; turn++)
        {
            int closed = 0, left = int.MaxValue;
            foreach (int cell in flats) if (IsClosed(Mover.Land, cell, at)) closed = Math.Max(closed, UntilOpen(Mover.Land, cell, at)); else left = Math.Min(left, UntilClosed(Mover.Land, cell, at));
            if (closed >= SeaClock.Never / 2) return tick;
            if (closed > 0) { opened = at += closed; continue; }
            if (left >= needs) return at;
            if (turn > 0 && at == opened) return at; // no low water is long enough
            at += left + 1;
        }
        return opened;
    }
}
