using Godot;
using static TidebreakWars.Game.Look;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

/// <summary>
/// Next to the mouse: when the selected units would arrive here, and what the sea does until then. It also sets the shape of the
/// pointer and draws the scroll line and the selection box.
/// </summary>
public sealed partial class PointerAdvice(Hud hud) : HudPart(hud)
{
    /// <summary>The last lines shown, for the self-test.</summary>
    public string Said { get; private set; } = "";

    protected override void Paint(Snapshot now)
    {
        ShapePointer(now);
        DrawAdvice(now);
        if (Battle.ScrollFrom is { } anchor)
        {
            Vector2 mouse = GetViewport().GetMousePosition();
            DrawArc(anchor, 14, 0, Mathf.Tau, 28, Ink, 3);
            DrawLine(anchor, mouse, new Color(Ink, 0.7f), 3);
            DrawCircle(mouse, 5, Ink);
        }
        if (Battle.DragBox is { } box) { DrawRect(box, new Color(Good, 0.12f)); DrawRect(box, Good, false, 2); }
    }

    public override void _ExitTree() => Cursors.Leave();

    private void ShapePointer(Snapshot now)
    {
        (OrderKind kind, int cell, bool later) = Battle.Intent();
        Cursors.Shape shape = Cursors.Shape.Arrow;
        if (Battle.Paused || Battle.PointerOnScreen || Battle.DragBox != null) { }
        else if (Battle.Turning) shape = Cursors.Shape.Turn;
        else if (Battle.Asking != Battle.Nobody) shape = Battle.HoverUnit >= 0 && Battle.IsEnemy(Battle.HoverUnit) ? Cursors.Shape.Attack : Cursors.Shape.Place;
        else if (Battle.Tool != Tool.None) shape = Battle.Tool == Tool.Sell ? Cursors.Shape.Sell : Cursors.Shape.Repair;
        else if (Battle.Placing >= 0) shape = Battle.PlaceState == Site.Fine ? Cursors.Shape.Place : Cursors.Shape.Blocked;
        else if (cell < 0) shape = Battle.HoverUnit >= 0 && now.Team[Battle.HoverUnit] == Sides.Own ? Cursors.Shape.Unit : Cursors.Shape.Arrow;
        else
        {
            shape = kind switch
            {
                OrderKind.Attack or OrderKind.ForceFire => Cursors.Shape.Attack, OrderKind.AttackMove => Cursors.Shape.AttackMove,
                OrderKind.Harvest => Cursors.Shape.Place, OrderKind.Reverse => Cursors.Shape.Reverse, OrderKind.Repair => Cursors.Shape.Repair,
                OrderKind.Patrol => Battle.ClosesHere ? Cursors.Shape.Circle : Cursors.Shape.Patrol, OrderKind.Escort => Battle.CanEscort(Battle.HoverUnit) ? Cursors.Shape.Escort : Cursors.Shape.Blocked, _ => Battle.Pending != null ? Cursors.Shape.Place : Cursors.Shape.Move,
            };
            PointerRoute[] routes = [.. Battle.Routes.Pointers];
            if (routes.Length > 0 && routes.All(r => !r.Leg.Found)) shape = Cursors.Shape.Blocked;
            else if (kind is not (OrderKind.Attack or OrderKind.Patrol or OrderKind.Escort or OrderKind.Harvest) && routes.FirstOrDefault(r => r.Leg.Risk != Risk.None) is { } wet) shape = wet.Type.Mover == Mover.Ship ? Cursors.Shape.Dries : Cursors.Shape.Floods;
        }
        Cursors.Show(shape, later && cell >= 0);
    }

    private void DrawAdvice(Snapshot now)
    {
        Said = "";
        (_, int cell, bool later) = Battle.Intent();
        if (cell < 0) return;
        Vector2 at = GetViewport().GetMousePosition() + new Vector2(26, 34);
        if ((StandingAdvice(now) ?? TakingAdvice(now) ?? GoldAdvice(now)) is { } taking)
        {
            Said = taking.Text;
            Part(this, new Rect2(at + new Vector2(-6, -17), new Vector2(Wide(taking.Text, 17, Strong) + 14, 24)), new Color(Dark, 0.86f));
            Plain(this, at, taking.Text, 17, taking.Colour, font: Strong);
            return;
        }
        (UnitType Type, string Text, Color Colour)[] lines = [.. Battle.Routes.Pointers.Select(r => (r.Type, Said: Advice(r, now, later || Battle.ShowsPlans))).Where(l => l.Said.Item1 != "").Select(l => (l.Type, l.Said.Item1, l.Said.Item2))];
        if (lines.Length > 0)
        {
            // Beside the mouse where it hides the least: neither the plate of a vent nor the bars of the units.
            Vector2 mouse = GetViewport().GetMousePosition(), room = new(lines.Max(l => Wide(l.Text, 18, Strong)) + 50, lines.Length * 32);
            Rect2[] taken = [.. Hud.Part<VentLabels>().Boxes.Select(b => b.Grow(8)), .. Hud.Part<PlaceLabels>().Plates.Values.Select(p => p.Box.Grow(8)), .. Hud.Part<UnitBars>().Boxes];
            Vector2[] places = [mouse + new Vector2(24, 20), mouse + new Vector2(24, -room.Y - 16), mouse + new Vector2(-room.X - 20, 20), mouse + new Vector2(-room.X - 20, -room.Y - 16), mouse + new Vector2(24, 56), mouse + new Vector2(-room.X / 2, -room.Y - 60), mouse + new Vector2(-room.X / 2, 84)];
            at = places.MinBy(p => taken.Sum(t => t.Intersection(new Rect2(p, room)).Area) + (Hud.IsUnderPanel(new Rect2(p, room)) ? 1e6f : 0));
        }
        foreach ((UnitType type, string text, Color colour) in lines)
        {
            Said += text + "\n";
            // A loss to come is a red plate with white letters, everything else a quiet line.
            bool bad = colour == Bad;
            var plate = new Rect2(at, new Vector2(Wide(text, 18, Strong) + 46, 29));
            Part(this, plate, bad ? new Color("a81f14") : new Color(Dark, 0.88f), bad ? new Color("ffb3a6") : null, 1.5f);
            Icon(this, bad && type.Mover == Mover.Land ? "drowns" : bad && type.Mover == Mover.Ship ? "anchor" : Icons.Of(type), at + new Vector2(18, 14.5f), 21, bad ? Colors.White : colour);
            Plain(this, at + new Vector2(35, 21), text, 18, bad ? Colors.White : colour, font: Strong);
            at.Y += 32;
        }
        // What this kind of ground does to units, once the mouse rests on it for a moment.
        if (cell != _restsOn) (_restsOn, _since) = (cell, Clock);
        if (Clock - _since < 1.4 || Said != "" || !now.Knows(cell)) return;
        Map map = Battle.Match.World.Map;
        int bridge = map.BridgeAt(cell);
        string rule = bridge < 0 || bridge >= now.BridgeStands.Length ? RuleOf(map, cell) : now.BridgeStands[bridge] ? $"{map.Bridges[bridge].Name} {Mathf.CeilToInt(now.BridgeHealth[bridge] * 100)}%: carries tanks at every tide and stops ships. Fire at the ground breaks it"
            : $"{map.Bridges[bridge].Name} is broken: ships get through. Engineers beside it build it up again";
        if (RuleOfGold(now, cell) is { Length: > 0 } gold) rule = gold;
        if (rule == "") return;
        Said += rule + "\n";
        Part(this, new Rect2(at + new Vector2(-6, -15), new Vector2(Wide(rule, 15) + 14, 21)), new Color(Dark, 0.80f));
        Plain(this, at, rule, 15, Quiet);
    }

    /// <summary>What the kind of ground does. Where that comes from the tide, it is something else when the sea stands still.</summary>
    private static string RuleOf(Map map, int cell) => (map.KindAt(cell).Id, map.Clock.Speed) switch
    {
        ("ice", SeaSpeed.LowWater) => "Sea ice: carries everybody and never breaks in this match. No ship gets through",
        ("ice", SeaSpeed.HighWater) => "Drifting ice: open water for ships and hovercraft",
        ("farm", SeaSpeed.LowWater or SeaSpeed.HighWater) => map.IsClosed(Mover.Land, cell, 0) ? "" : "Farmland: open and easy to drive. Roads are faster",
        ("reef", SeaSpeed.LowWater) => "Reef: rough and slow. No ship passes in this match",
        ("reef", SeaSpeed.HighWater) => "Reef: the water over it carries ships",
        _ => map.KindAt(cell).Rule,
    };

    private int _restsOn = -1;
    private double _since;

    /// <summary>Engineers over an enemy building: whether they can take it.</summary>
    private (string Text, Color Colour)? TakingAdvice(Snapshot now)
    {
        int unit = Battle.HoverUnit;
        if (unit < 0 || now.Team[unit] == Sides.Own || Battle.Selected.Count == 0) return null;
        if (Battle.SubgroupType.Charms > 0 && now.Alive[unit] && CharmAdvice(now, unit) is { } charm) return charm;
        if (now.Kind[unit] != Mover.Fixed) return null;
        if (Battle.SubgroupType.Hacks > 0 && now.Alive[unit])
        {
            static int Seconds(int ticks) => (ticks + Tide.TicksPerSecond - 1) / Tide.TicksPerSecond;
            return now.Hacks.FirstOrDefault(h => h.Building == unit && h.Done) is { Done: true } held ? ($"hacked for {Seconds(held.Ticks)} s more", Good) : now.Sealed[unit] ? ("a jammer keeps hackers out", Bad)
                : now.Passwords[unit] > 0 ? ($"new passwords: again in {Seconds(now.Passwords[unit])} s", Gold)
                : ($"hack it: {Seconds(World.BreakInTicks)} s to break in, then it stands still for {Seconds(World.HackTicks)} s" + (Battle.Match.World.Types[now.Type[unit]].Income > 0 ? " and pays you" : ""), Good);
        }
        if (!Battle.SubgroupType.Repairs) return null;
        UnitType type = Battle.Match.World.Types[now.Type[unit]];
        if (type.IsOfPlace) return ("belongs to the fort: take that, and the gun is yours", Gold);
        int below = type.Role == Role.Command ? World.CaptureCommandBelow : World.CaptureBelow;
        return now.Health[unit] * 100 < below ? ($"take it: {World.CaptureTicks / Tide.TicksPerSecond} s, the crew stays inside", Good) : ($"too strong to take: shoot it below {below}% first", Gold);
    }

    /// <summary>Somebody who takes others over, and an enemy under the mouse: whether that works, and what he has to do for it.</summary>
    private (string Text, Color Colour)? CharmAdvice(Snapshot now, int unit)
    {
        UnitType who = Battle.SubgroupType, prey = Battle.Match.World.Types[now.Type[unit]];
        if (!World.IsCharmable(who, prey)) return who.Damage > 0 ? null : (prey.IsBuilding ? "only a crew can be led, no building" : prey.Loyal ? "nobody can lead this one" : "nobody is in there who could look at him", Bad);
        if (now.Charms.Any(c => c.Unit == unit && c.Done)) return ("led by an enemy: hit the one who leads it", Bad);
        if (now.CharmRest[unit] > 0) return ($"free since a moment: again in {(now.CharmRest[unit] + Tide.TicksPerSecond - 1) / Tide.TicksPerSecond} s", Gold);
        return ($"take it over: 3 s in sight within {who.Charms / 1000} m. It is yours as long as {(who.Calls ? "the falconer" : "he")} lives and stays near", Good);
    }

    /// <summary>The selected units that move in one way: "9 Halberds", or "12 vehicles" when they are mixed.</summary>
    private string Who(Snapshot now, Mover mover)
    {
        int[] units = [.. Battle.Selected.Where(i => now.Kind[i] == mover)];
        if (units.Select(i => now.Type[i]).Distinct().Count() != 1) return $"{units.Length} {(mover == Mover.Ship ? "ships" : "vehicles")}";
        string name = Battle.Match.World.Types[now.Type[units[0]]].Name;
        return units.Length == 1 ? name : $"{units.Length} {Alerts.Many(name)}";
    }

    private (string, Color) Advice(PointerRoute route, Snapshot now, bool details)
    {
        RouteLeg leg = route.Leg;
        Mover mover = route.Type.Mover;
        if (leg.Blind) return (now.Knows(leg.Goal) ? "the way there is not explored" : "not explored yet", Quiet);
        if (!leg.Found) return ("no way there", Quiet);
        Map map = Battle.Match.World.Map;
        string arrives = $"there in {Minutes(Math.Max(0, leg.Arrive - now.Tick))}";
        int end = leg.Points.Count > 0 ? leg.Points[^1].Cell : route.Cell;
        // A submarine wants to know whether it can hide there.
        if (route.Type.Dives > 0 && leg.Risk == Risk.None && now.Knows(end))
        {
            World world = Battle.Match.World;
            if (!world.IsDeep(end, leg.Arrive)) return ($"{arrives}, too shallow to hide", Gold);
            for (int later = 0; later < (Battle.Tides.Still ? 0 : Battle.Tides.Cycle); later += Tide.TicksPerSecond) if (!world.IsDeep(end, leg.Arrive + later)) return ($"{arrives}, hides there for {Minutes(later)}", Ink);
            return ($"{arrives}, hides there{(Battle.Tides.Still ? "" : " at every tide")}", Good);
        }
        if (map.NeverCloses(mover, end)) return leg.Wait > 0 ? ($"{arrives}, waits {Minutes(leg.Wait)} for the sea", Gold) : (details ? arrives : "", Ink);
        string closes = map.IsIce(end) ? mover == Mover.Ship ? "freezes" : "the ice breaks" : mover == Mover.Ship ? "dries out" : "floods";
        string after = $"{closes} {Minutes(map.UntilClosed(mover, end, leg.Arrive))} later";
        return leg.Risk switch
        {
            Risk.SeaFirst when leg.Wait > 0 => ($"{Who(now, mover)} would wait for {(map.IsIce(end) ? mover == Mover.Ship ? "open water" : "firm ice" : mover == Mover.Ship ? "deep water" : "dry ground")}, {arrives}", Bad),
            Risk.SeaFirst => ($"{Who(now, mover)} would come too late here", Bad),
            Risk.NoWayBack => ($"{Who(now, mover)} would {(mover == Mover.Ship ? "run aground" : "drown")} here", Bad),
            _ => ($"{arrives}, {after}", Ink),
        };
    }
}
