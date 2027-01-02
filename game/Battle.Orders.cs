using Godot;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

// Turns what the player wants into orders for the rules.
public partial class Battle
{
    /// <summary>The order that waits for a click, after A, D, G, M or /.</summary>
    public OrderKind? Pending { get; private set; }
    public bool Planning { get; private set; }
    public Command? LastOrder { get; private set; }
    public int OrdersGiven { get; private set; }
    public double LongestWait { get; private set; }
    /// <summary>What every unit still has to do, as the player said it.</summary>
    public OrderBook Book { get; }
    public Routes Routes { get; }
    /// <summary>Show the plans of the selected units with all details: while Shift is held, while planning and while the match stands still.</summary>
    public bool ShowsPlans => Selected.Count > 0 && (Planning || Frozen || Input.IsKeyPressed(Key.Shift));
    /// <summary>Seconds since the player gave an order.</summary>
    public double SinceOrder => _time - _orderTime;
    private double _orderTime = -100;
    private bool _pendingStays; // Shift was held, so the next click is the same kind of order
    private readonly Dictionary<Command, Step> _notes = new(ReferenceEqualityComparer.Instance);
    private readonly List<Command> _orders = [];
    private readonly List<Command> _planned = [];

    /// <summary>Another unit can have the slot of a lost one some seconds later, so groups and plans must drop it before that.</summary>
    private void ForgetTheLost()
    {
        if (!Now.Events.Any(e => e.Kind is EventKind.Destroyed or EventKind.Drowned or EventKind.Sold or EventKind.Unfolds)) return;
        foreach (HashSet<int>? group in _groups) group?.RemoveWhere(i => !Now.Lent[i] && !Now.Aboard[i] && (!Now.Alive[i] || Now.Player[i] != Player)); // who is under a spell comes back
        Alerts.Forget(i => !Now.Alive[i]);
        TakeFromPlan(i => !Now.Alive[i]);
        foreach (Command order in _planned.ToArray())
        {
            if (order.Target < 0 || _notes.GetValueOrDefault(order) is not { TargetId: >= 0 } step || step.TargetId == Now.Id[order.Target]) continue;
            Book.Drop(step);
            _planned.Remove(order);
        }
    }

    /// <summary>Takes units out of all orders that wait for the end of the planning.</summary>
    private void TakeFromPlan(Func<int, bool> gone)
    {
        for (int n = 0; n < _planned.Count; n++)
        {
            Command old = _planned[n];
            if (!old.Units.Any(gone)) continue;
            _planned[n] = old with { Units = [.. old.Units.Where(i => !gone(i))] };
            if (_notes.Remove(old, out Step? step)) _notes[_planned[n]] = step;
        }
        _planned.RemoveAll(order => order.Units.Length == 0);
    }

    // While the match stands still its answer to a switch is not back yet, so the last order counts.
    public bool AutoOf(int unit) => Unheard.LastOrDefault(o => o.Kind == OrderKind.SetAuto && o.Units.Contains(unit)) is { } order ? order.Cell > 0 : Now.Auto[unit];
    public bool CaresOf(int unit) => Unheard.LastOrDefault(o => o.Kind == OrderKind.SetCare && o.Units.Contains(unit)) is { } order ? order.Cell > 0 : Now.Cares[unit];
    public Stance StanceOf(int unit) => Unheard.LastOrDefault(o => o.Kind == OrderKind.SetStance && o.Units.Contains(unit)) is { } order ? (Stance)order.Cell : Now.Stances[unit];

    private static readonly string[] StanceText =
        [N("Guard"), N("Aggressive"), N("Hold ground"), N("Hold fire")];

    private void SetStance(Stance stance)
    {
        if (Selected.Count == 0) return;
        Give(OrderKind.SetStance, (int)stance, -1);
        Say(StanceText[(int)stance]);
    }

    private void Say(string text) => Announce(text, new Color("dce7ec"));

    private void Await(OrderKind kind)
    {
        Pending = Selected.Count > 0 ? kind : null;
        (_pendingStays, Asking) = (false, Nobody);
        if (Pending == null) return;
        // The next click belongs to this order. A building that hung on the mouse stays ready and is taken up again with its picture.
        StopPlacing();
        StopAiming();
        Tool = Tool.None;
    }

    /// <summary>After Shift and a click the same kind of order can follow at once. It ends when Shift is let go.</summary>
    private void EndPending(bool queue) { if (queue || PendingKeyHeld) _pendingStays = true; else Pending = null; }

    /// <summary>The order that a click at the mouse would give, its place, and whether it would wait behind the others.</summary>
    public (OrderKind Kind, int Cell, bool Later) Intent()
    {
        if (Selected.Count == 0 || Paused || _done || PointerOnScreen || Asking != Nobody || Placing >= 0 || Tool != Tool.None || Selected.All(i => Now.Kind[i] == Mover.Fixed) || Pointer is not { } place) return (OrderKind.None, -1, false);
        bool later = Planning || Input.IsKeyPressed(Key.Shift) || Input.IsKeyPressed(Key.Alt);
        if (Input.IsKeyPressed(Key.Ctrl) || Input.IsKeyPressed(Key.Meta)) return (OrderKind.ForceFire, HoverWall >= 0 && HoverUnit < 0 ? HoverWall : CellAt(place), later);
        if (Pending != null) return (Pending.Value, Pending == OrderKind.Escort && Friend(HoverUnit) ? CellAt(Now.Place[HoverUnit]) : CellAt(place), later);
        if (!later && Fetchers(CellAt(place), HoverUnit).Length > 0) return (OrderKind.Harvest, HoverUnit >= 0 ? CellAt(Now.Place[HoverUnit]) : CellAt(place), false);
        if (HouseIntent() is { } inside) return (inside.Kind, inside.Cell, later);
        if (HoverUnit < 0 && CanShootWall(HoverWall)) return (OrderKind.ForceFire, HoverWall, later);
        if (HoverUnit < 0) return (OrderKind.Move, CellAt(place), later);
        if (BoardAdvice() != null) return (OrderKind.Enter, CellAt(Now.Place[HoverUnit]), later);
        if (Helpers(HoverUnit).Length > 0) return (OrderKind.Repair, CellAt(Now.Place[HoverUnit]), later);
        if (Lifters(HoverUnit).Length > 0) return (OrderKind.Repair, CellAt(Now.Place[HoverUnit]), later);
        if (MouseWays.LeftGives && Now.Player[HoverUnit] == Player) return (OrderKind.None, -1, false); // this click chooses it
        if (Followed(HoverUnit)) return (OrderKind.Escort, CellAt(Now.Place[HoverUnit]), later);
        return !IsEnemy(HoverUnit) ? (OrderKind.None, -1, false) : (OrderKind.Attack, CellAt(Now.Place[HoverUnit]), later);
    }

    /// <summary>The selected engineers, when something under the mouse is theirs to repair.</summary>
    private int[] Helpers(int unit) => unit < 0 || IsEnemy(unit) || !Now.Alive[unit] || Now.Kind[unit] == Mover.Foot || Now.Health[unit] >= 0.999f ? []
        : [.. Selected.Where(i => i != unit && Match.World.Types[Now.Type[i]].Repairs).Order()];

    /// <summary>The selected aircraft that could lift an own vehicle under the mouse.</summary>
    public int[] Lifters(int unit) => unit < 0 || !Now.Alive[unit] || Now.Player[unit] != Player || Now.CarriedBy[unit] >= 0 ? []
        : [.. Selected.Where(i => i != unit && Now.Alive[i] && Now.Slung[i] < 0 && World.IsLiftable(Match.World.Types[Now.Type[i]], Match.World.Types[Now.Type[unit]])).Order().Take(1)];

    /// <summary>The middle of a cell, on the ground as it is drawn.</summary>
    public Vector3 GroundOf(int cell) => Snapshot.OnGround(Match.World.Map, cell);

    private void UseAbility(bool queue)
    {
        if (Selected.Count == 0) return;
        if (UseBaseKey()) return;
        if (SubgroupType.Ability == Ability.None) { _sounds.Play("deny"); Say(T("No ability")); return; }
        int[] units = [.. Selected.Where(i => Now.Type[i] == Subgroup).Order()];
        if (SubgroupType.Ability.Holds && units.Length > 0 && units.All(i => Now.Within[i] >= 0)) { _sounds.Play("deny"); Say(T("Not inside a house")); return; }
        if (units.Length > 0) Submit(new Command(Player, OrderKind.Ability, -1, -1, units, Queue: queue || Planning));
    }

    /// <summary>Lets the selected units of one type use their ability when they see fit, or takes that away again.</summary>
    private void ToggleAuto()
    {
        int[] units = [.. Selected.Where(i => Now.Type[i] == Subgroup).Order()];
        if (units.Length == 0 || SubgroupType.Ability == Ability.None) return;
        bool on = !AutoOf(units[0]);
        Submit(new Command(Player, OrderKind.SetAuto, on ? 1 : 0, -1, units));
        Say(on ? T("Ability: automatic") : T("Ability: only on your order"));
    }

    /// <summary>Lets the selected units drive home when they are badly hurt, or takes that away again.</summary>
    private void ToggleCare()
    {
        int[] units = [.. Selected.Where(i => Now.Kind[i] != Mover.Fixed).Order()];
        if (units.Length == 0) return;
        bool on = !units.All(CaresOf);
        Submit(new Command(Player, OrderKind.SetCare, on ? 1 : 0, -1, units));
        Say(on ? T("Repairs: automatic") : T("Repairs: only on your order"));
    }

    /// <summary>Puts "wait for the sea" behind the other orders: tanks wait until it is out, ships until it is in.</summary>
    private void AwaitTide()
    {
        if (Selected.Count == 0) return;
        if (Tides.Still) { _sounds.Play("deny"); Say(T("No tide in this match")); return; }
        bool land = Selected.Any(i => Now.Kind[i] == Mover.Land), ships = Selected.Any(i => Now.Kind[i] == Mover.Ship);
        // Hovercraft go with the others. Alone they wait for the next great change.
        TidePhase hover = land ? TidePhase.Ebb : ships ? TidePhase.Flood : Tides.Phase(Now.Tick) is TidePhase.Flood or TidePhase.Falling ? TidePhase.Ebb : TidePhase.Flood;
        foreach (IGrouping<TidePhase, int> group in Selected.GroupBy(i => Now.Kind[i] switch { Mover.Land => TidePhase.Ebb, Mover.Ship => TidePhase.Flood, _ => hover }).OrderBy(g => g.Key))
            Submit(new Command(Player, OrderKind.AwaitTide, (int)group.Key, -1, [.. group.Order()], Queue: true));
        Say(land && ships ? T("Waiting for the sea") : hover == TidePhase.Ebb ? T("Waiting for low water") : T("Waiting for high water"));
    }

    /// <summary>In planning mode orders pile up, and all units start together when it ends.</summary>
    private void TogglePlanning()
    {
        Planning = !Planning;
        if (Planning) return;
        _orders.AddRange(_planned);
        _orderTime = _time;
        _planned.Clear();
    }

    private void OrderTo(Vector2 screen, bool force, bool queue)
    {
        if (Selected.Count == 0) return;
        OrderKind? pending = Pending;
        if (pending == OrderKind.Escort && !force) { EscortAt(UnitAt(screen, team => team == Side), queue); return; }
        EndPending(queue);
        int unit = UnitAt(screen, force ? null : team => team != Side);
        if (pending == null && !force && OrderAtHouse(screen, unit, queue)) return;
        if (unit >= 0 && pending == null) { OrderAttack(unit, queue); return; }
        if (pending == null && !force && Serve(screen, queue)) return;
        if (pending == null && !force && UnitAt(screen, team => team == Side) is var ally && Followed(ally)) { EscortAt(ally, queue); return; }
        if (unit < 0 && (pending == null || force) && WallUnder(screen) is >= 0 and var wall && (force || CanShootWall(wall)))
        {
            Give(OrderKind.ForceFire, wall, -1, queue);
            Mark(GroundOf(wall) + new Vector3(1, WallModels.Middle, 1), new Color("ff6a50"));
            return;
        }
        if (GroundUnder(screen) is not { } place) return;
        if (pending == OrderKind.Patrol && !force) { PatrolTo(place, queue); return; }
        if (pending == null && !force && SetRally(CellAt(place))) return;
        OrderKind kind = force ? OrderKind.ForceFire : pending ?? OrderKind.Move;
        Give(kind, CellAt(place), -1, queue);
        Mark(place, kind switch { OrderKind.AttackMove => new Color("ff9a4d"), OrderKind.ForceFire => new Color("ff6a50"), _ => new Color("8ff0a8") });
    }

    /// <summary>A click on something of the own side that means more than to stand there: fetch gold, go into a transport, repair, lift.</summary>
    private bool Serve(Vector2 screen, bool queue)
    {
        int own = UnitAt(screen, team => team == Side);
        if (_gold != null && (own >= 0 ? CellAt(Now.Place[own]) : GroundUnder(screen) is { } soil ? CellAt(soil) : -1) is >= 0 and var gold && FetchAt(gold, own, queue || Planning)) return true;
        if (own < 0) return false;
        if (OrderToTransport(own, queue)) return true;
        if ((Helpers(own) is { Length: > 0 } helpers ? helpers : Lifters(own)) is not { Length: > 0 } crews) return false;
        Submit(new Command(Player, OrderKind.Attack, CellAt(Now.Place[own]), own, crews, Queue: queue || Planning));
        Mark(Now.Place[own], new Color("7fd0ff"));
        return true;
    }

    /// <summary>The cell of a place on the ground.</summary>
    public int CellOf(Vector3 place) => CellAt(place);
    private int CellAt(Vector3 place) => BesidePlace(Map.CellAt((int)(place.X * 1000), (int)(place.Z * 1000)));

    /// <summary>An order given on the minimap.</summary>
    /// <param name="near">So near to the mark of the goal, in m, the enemy who has it is meant.</param>
    public void OrderToPlace(Vector3 place, bool queue, float near = 0)
    {
        if (Selected.Count == 0 || Pending == null && (SetRally(CellAt(place)) || FetchAt(CellAt(place), -1, queue || Planning))) return;
        if (Pending == null && MarkedFoe(place, near) is >= 0 and var foe) { OrderAttack(foe, queue); return; }
        // Beside the mark of the goal the goal is meant: a step on the small map is twenty on the ground.
        if (Pending is null or OrderKind.AttackMove && near > 0 && Now.Duty is { Place: { } mark } && IsNear(mark, place, near) && Selected.Any(i => Match.World.Types[Now.Type[i]].Seats == 0)) place = mark;
        if (Pending == OrderKind.Escort) { EscortAt(-1, queue); return; } // a dot there can be ten units
        if (Pending == OrderKind.LayMines) { LayMines(place, place, false, queue); return; }
        if (Pending == OrderKind.Patrol) PatrolTo(place, queue); else Give(Pending ?? OrderKind.Move, CellAt(place), -1, queue);
        EndPending(queue);
    }

    /// <summary>The enemy whom the goal marks, when a place on the minimap is at his mark and he could be clicked on the ground too, or -1. Transports alone go there as before.</summary>
    private int MarkedFoe(Vector3 place, float near) => near > 0 && Now.Duty is { Foe: >= 0 and var foe, Place: { } mark } && IsNear(mark, place, near)
        && (Now.Alive[foe] || Now.Remembered[foe]) && !Now.IsInside(foe) && Selected.Any(i => Match.World.Types[Now.Type[i]].Seats == 0) ? foe : -1;

    private static bool IsNear(Vector3 mark, Vector3 place, float near) => new Vector2(mark.X - place.X, mark.Z - place.Z).Length() <= near;

    private void OrderAttack(int unit, bool queue)
    {
        Give(OrderKind.Attack, CellAt(Now.Place[unit]), unit, queue);
        Mark(Now.Place[unit], new Color("ff6a50"));
    }

    private void OrderFormation(Vector3 start, Vector3 end, bool queue)
    {
        if ((end - start).Length() < 6) { Give(OrderKind.Move, CellAt(start), -1, queue); return; }
        Submit(new Command(Player, OrderKind.Move, CellAt(start), -1, [.. Selected.Order()], CellEnd: CellAt(end), Queue: queue || Planning));
    }

    public void Give(OrderKind kind, int cell, int target, bool queue = false)
    {
        if (Selected.Count > 0) Submit(new Command(Player, kind, cell, target, [.. Selected.Order()], Queue: queue || Planning && kind is not (OrderKind.SetStance or OrderKind.None)));
    }

    public void Submit(Command order)
    {
        if (_demo || Watching) return;
        (Planning && order.Kind is not (OrderKind.SetStance or OrderKind.SetAuto or OrderKind.SetCare or OrderKind.None) ? _planned : _orders).Add(order);
        LastOrder = order;
        if (Planning && order.Kind == OrderKind.None) TakeFromPlan(order.Units.Contains); // Stop takes back the plan too
        if (Book.Note(order) is { } step) { _notes[order] = step; if (order.Kind == OrderKind.Escort) step.TargetId = Now.Id[order.Target]; }
        _orderTime = _time;
        _lastOrder = Now.Tick * TickLength;
        OrdersGiven++;
        int[] ready = order.Kind == OrderKind.Ability && !order.Queue ? [.. order.Units.Where(i => Now.AbilityReady[i] <= Now.Tick && !Now.AbilityWasted[i])] : [];
        if (order.Kind == OrderKind.Ability && !order.Queue && ready.Length == 0) { if (!Planning) _sounds.Play("deny"); return; }
        _sounds.Play(order.Kind is OrderKind.Attack or OrderKind.AttackMove or OrderKind.ForceFire ? "attack" : "order");
        string? answer = order.Kind switch
        {
            OrderKind.Attack or OrderKind.AttackMove or OrderKind.ForceFire => "attack",
            OrderKind.Move or OrderKind.Scatter or OrderKind.Patrol or OrderKind.Escort or OrderKind.Harvest or OrderKind.LayMines or OrderKind.Enter or OrderKind.Leave => "move",
            OrderKind.Retreat or OrderKind.Reverse => "retreat",
            // Tanks that are locked down drive off again, so they answer as if told to move.
            OrderKind.Ability => order.Queue || Now.Locked[ready[0]] ? "move" : "ability",
            _ => null,
        };
        if (answer != null) _sounds.Voices.Answer(SubgroupType, answer);
        if (order.Kind == OrderKind.Ability && !order.Queue) _sounds.PlayAt(SubgroupType.Ability.Holds ? "lock" : "boost", Now.Place[order.Units[0]]);
    }

    private void Mark(Vector3 place, Color colour) { _mark = place; _markColour = colour; _markTime = _time; }
}
