using Godot;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

// Turns what the player wants into orders for the rules.
public partial class Battle
{
    /// <summary>The order that waits for a click, after A, D or G.</summary>
    public OrderKind? Pending { get; private set; }
    public bool Planning { get; private set; }
    public Command? LastOrder { get; private set; }
    public int OrdersGiven { get; private set; }
    public double LongestWait { get; private set; }
    private readonly List<Command> _orders = [];
    private readonly List<Command> _planned = [];

    /// <summary>Another unit can have the slot of a lost one some seconds later, so groups and plans must drop it before that.</summary>
    private void ForgetTheLost()
    {
        if (!Now.Events.Any(e => e.Kind is EventKind.Destroyed or EventKind.Drowned)) return;
        foreach (HashSet<int>? group in _groups) group?.RemoveWhere(i => !Now.Alive[i]);
        for (int n = 0; n < _planned.Count; n++) _planned[n] = _planned[n] with { Units = [.. _planned[n].Units.Where(i => Now.Alive[i])] };
        _planned.RemoveAll(order => order.Target >= 0 && !Now.Alive[order.Target]);
    }

    private static readonly string[] StanceText =
        ["Guard: fight what comes near, then return", "Aggressive: chase enemies on sight", "Hold Ground: never move, not even for the tide", "Hold Fire: do not shoot"];

    private void Say(string text) => Announce(text, new Color("dce7ec"));

    private void Await(OrderKind kind) => Pending = Selected.Count > 0 ? kind : null;

    private void UseAbility()
    {
        if (Selected.Count == 0) return;
        if (Subgroup == Mover.Ship) { _sounds.Play("deny"); Say("The Lamplighter's Flare blinds base defences, which come in the next stage"); return; }
        int[] units = [.. Selected.Where(i => Now.Kind[i] == Subgroup).Order()];
        if (units.Length > 0) Submit(new Command(Player, OrderKind.Ability, -1, -1, units));
    }

    /// <summary>Lets the selected units of one type use their ability when they see fit, or takes that away again.</summary>
    private void ToggleAuto()
    {
        int[] units = [.. Selected.Where(i => Now.Kind[i] == Subgroup).Order()];
        if (units.Length == 0 || Subgroup == Mover.Ship) return;
        bool on = !Now.Auto[units[0]];
        Submit(new Command(Player, OrderKind.SetAuto, on ? 1 : 0, -1, units));
        Say(on ? "They use their ability when they see fit" : "They use their ability only when you say so");
    }

    /// <summary>In planning mode orders pile up, and all units start together when it ends.</summary>
    private void TogglePlanning()
    {
        Planning = !Planning;
        Say(Planning ? "Planning mode: give orders, then press Ctrl-Z again to start them all" : "Go!");
        if (Planning) return;
        _orders.AddRange(_planned);
        _planned.Clear();
    }

    private void OrderTo(Vector2 screen, bool force, bool waypoint)
    {
        if (Selected.Count == 0) return;
        OrderKind? pending = Pending;
        Pending = null;
        int unit = UnitAt(screen, force ? null : 1 - Player);
        if (unit >= 0 && pending == null) { Give(OrderKind.Attack, -1, unit, waypoint); Mark(Now.Place[unit], new Color("ff6a50")); return; }
        if (GroundUnder(screen) is not { } place) return;
        OrderKind kind = force ? OrderKind.ForceFire : pending ?? OrderKind.Move;
        Give(kind, CellAt(place), -1, waypoint);
        Mark(place, kind switch { OrderKind.AttackMove => new Color("ff9a4d"), OrderKind.ForceFire => new Color("ff6a50"), _ => new Color("8ff0a8") });
    }

    private static int CellAt(Vector3 place) => Map.CellAt((int)(place.X * 1000), (int)(place.Z * 1000));

    /// <summary>An order given on the minimap.</summary>
    public void OrderToPlace(Vector3 place, bool waypoint)
    {
        if (Selected.Count == 0) return;
        Give(Pending ?? OrderKind.Move, CellAt(place), -1, waypoint);
        Pending = null;
    }

    private void OrderFormation(Vector3 start, Vector3 end)
    {
        if ((end - start).Length() < 6) { Give(OrderKind.Move, CellAt(start), -1); return; }
        Submit(new Command(Player, OrderKind.Move, CellAt(start), -1, [.. Selected.Order()], CellEnd: CellAt(end)));
    }

    private void Give(OrderKind kind, int cell, int target, bool queue = false)
    {
        if (Selected.Count > 0) Submit(new Command(Player, kind, cell, target, [.. Selected.Order()], Queue: queue || Planning && kind is not (OrderKind.SetStance or OrderKind.None)));
    }

    private void Submit(Command order)
    {
        if (_demo) return;
        (Planning && order.Kind is not (OrderKind.SetStance or OrderKind.SetAuto or OrderKind.None) ? _planned : _orders).Add(order);
        LastOrder = order;
        _lastOrder = Now.Tick * TickLength;
        OrdersGiven++;
        int[] ready = order.Kind == OrderKind.Ability ? [.. order.Units.Where(i => Now.AbilityReady[i] <= Now.Tick)] : [];
        if (order.Kind == OrderKind.Ability && ready.Length == 0) { if (!Planning) _sounds.Play("deny"); return; }
        _sounds.Play(order.Kind is OrderKind.Attack or OrderKind.AttackMove or OrderKind.ForceFire ? "attack" : "order");
        string? answer = order.Kind switch
        {
            OrderKind.Attack or OrderKind.AttackMove or OrderKind.ForceFire => "attack",
            OrderKind.Move or OrderKind.Scatter => "move",
            OrderKind.Retreat or OrderKind.Reverse => "retreat",
            // Tanks that are locked down drive off again, so they answer as if told to move.
            OrderKind.Ability => Now.Locked[ready[0]] ? "move" : "ability",
            _ => null,
        };
        if (answer != null) _sounds.Voices.Answer(Subgroup, answer);
        if (order.Kind == OrderKind.Ability) _sounds.PlayAt(Subgroup == Mover.Tank ? "lock" : "boost", Now.Place[order.Units[0]]);
    }

    private void Mark(Vector3 place, Color colour) { _mark = place; _markColour = colour; _markTime = _clock; }
}
