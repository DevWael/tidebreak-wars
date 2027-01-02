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
        if (!Battle.Paused && Battle.Draws && (!Battle.PointerOnScreen || Hud.Part<Minimap>().PlaceAt(Hud.Mouse) != null)) shape = Cursors.Shape.Chalk;
        else if (Battle.Paused || Battle.PointerOnScreen || Battle.DragBox != null) { }
        else if (Battle.Turning) shape = Cursors.Shape.Turn;
        else if (Battle.Asking != Battle.Nobody) shape = Battle.HoverUnit >= 0 && Battle.IsEnemy(Battle.HoverUnit) ? Cursors.Shape.Attack : Cursors.Shape.Place;
        else if (Battle.Tool != Tool.None) shape = Battle.Tool switch { Tool.Sell => Cursors.Shape.Sell, Tool.Repair => Cursors.Shape.Repair, _ => Battle.WallProblem == Site.Fine ? Cursors.Shape.Wall : Cursors.Shape.Blocked };
        else if (Battle.Placing >= 0) shape = Battle.PlaceState == Site.Fine ? Cursors.Shape.Place : Cursors.Shape.Blocked;
        else if (cell < 0) shape = Battle.HoverUnit >= 0 && now.Team[Battle.HoverUnit] == Sides.Own ? Cursors.Shape.Unit : Cursors.Shape.Arrow;
        else
        {
            shape = kind switch
            {
                OrderKind.Attack or OrderKind.ForceFire => Cursors.Shape.Attack, OrderKind.AttackMove => Cursors.Shape.AttackMove,
                OrderKind.Harvest or OrderKind.LayMines => Cursors.Shape.Place, OrderKind.Enter => (Battle.BoardAdvice() ?? Battle.HouseAdvice())?.Can == false ? Cursors.Shape.Blocked : Cursors.Shape.Place, OrderKind.Reverse => Cursors.Shape.Reverse, OrderKind.Repair => Cursors.Shape.Repair,
                OrderKind.Patrol => Battle.ClosesHere ? Cursors.Shape.Circle : Cursors.Shape.Patrol, OrderKind.Escort => Battle.CanEscort(Battle.HoverUnit) ? Cursors.Shape.Escort : Cursors.Shape.Blocked, _ => Battle.Pending != null ? Cursors.Shape.Place : Cursors.Shape.Move,
            };
            PointerRoute[] routes = [.. Battle.Routes.Pointers];
            if (kind == OrderKind.ForceFire && Battle.HoverWall >= 0) { } // they stop where their guns reach it
            else if (kind == OrderKind.Enter && Battle.HoverUnit >= 0 && Battle.BoardAdvice() != null) { } // it comes to them
            else if (routes.Length > 0 && routes.All(r => !r.Leg.Found || StopsShort(r, now))) shape = Cursors.Shape.Blocked;
            else if (kind is not (OrderKind.Attack or OrderKind.Patrol or OrderKind.Escort or OrderKind.Harvest or OrderKind.LayMines or OrderKind.Enter) && routes.FirstOrDefault(r => r.Leg.Risk != Risk.None) is { } wet) shape = wet.Type.Mover == Mover.Ship ? Cursors.Shape.Dries : Cursors.Shape.Floods;
        }
        Cursors.Show(shape, later && cell >= 0);
    }

    private void DrawAdvice(Snapshot now)
    {
        Said = "";
        if (Battle.Draws) return;
        (OrderKind kind, int cell, bool later) = Battle.Intent();
        if (cell < 0 || kind == OrderKind.ForceFire && Battle.HoverWall >= 0) return;
        Vector2 at = GetViewport().GetMousePosition() + new Vector2(26, 34);
        if ((StandingAdvice(now) ?? LiftAdvice(now) ?? TakingAdvice(now) ?? GoldAdvice(now) ?? ((Battle.BoardAdvice() ?? Battle.HouseAdvice()) is { } house ? (house.Text, house.Can ? Good : Bad) : ((string Text, Color Colour)?)null)) is { } taking)
        {
            Said = taking.Text;
            if (Said == "") return;
            at = Inside(at, Wide(taking.Text, Kit.Mark, Strong));
            Part(this, new Rect2(at + new Vector2(-6, -17), new Vector2(Wide(taking.Text, Kit.Mark, Strong) + 14, 24)), new Color(Dark, 0.86f));
            Plain(this, at, taking.Text, Kit.Mark, taking.Colour, font: Strong);
            return;
        }
        // Losses each have their line. Of the others one is enough for vehicles and one for ships: when the last of them is there.
        (PointerRoute Route, string Text, Color Colour)[] said = [.. Battle.Routes.Pointers.Select(r => (r, Said: Advice(r, now, later || Battle.ShowsPlans))).Where(l => l.Said.Item1 != "").Select(l => (l.r, l.Said.Item1, l.Said.Item2))];
        (UnitType Type, string Text, Color Colour, string Wait)[] lines = [.. said.Where(l => l.Colour == Bad).Concat(said.Where(l => l.Colour != Bad).GroupBy(l => l.Route.Type.Mover == Mover.Ship).Select(g => g.MaxBy(l => l.Route.Leg.Arrive))).Select(l => (l.Route.Type, l.Text, l.Colour, l.Text == Minutes(Math.Max(0, l.Route.Leg.Arrive - now.Tick)) ? Minutes(l.Route.Leg.Wait) : ""))]; // the bare time has the wait beside it
        if (!Hud.Points && !later && !Battle.ShowsPlans) lines = [.. lines.Where(l => l.Colour == Bad)]; // only a loss goes on calling
        if (lines.Length > 0)
        {
            // Beside the mouse where it hides the least: neither the plate of a vent nor the bars of the units.
            Vector2 mouse = GetViewport().GetMousePosition(), room = new(lines.Max(l => Wide(l.Text, Kit.Small, Strong) + (l.Wait == "" ? 0 : Wide(l.Wait, Kit.Small, Strong) + 40)) + 50, lines.Length * 32);
            Rect2[] taken = [.. Hud.Part<VentLabels>().Boxes.Select(b => b.Grow(8)), .. Hud.Part<PlaceLabels>().Plates.Values.Select(p => p.Box.Grow(8)), .. Hud.Part<UnitBars>().Boxes, .. Hud.Part<UnitBars>().Signs];
            Vector2[] places = [mouse + new Vector2(24, 20), mouse + new Vector2(24, -room.Y - 16), mouse + new Vector2(-room.X - 20, 20), mouse + new Vector2(-room.X - 20, -room.Y - 16), mouse + new Vector2(24, 56), mouse + new Vector2(-room.X / 2, -room.Y - 60), mouse + new Vector2(-room.X / 2, 84), mouse + new Vector2(60, -room.Y / 2), mouse + new Vector2(-room.X - 60, -room.Y / 2), mouse + new Vector2(24, -room.Y - 56), mouse + new Vector2(-room.X - 20, 56)];
            at = places.MinBy(p => taken.Sum(t => t.Intersection(new Rect2(p, room)).Area) + (Hud.IsUnderPanel(new Rect2(p, room)) ? 1e6f : 0));
        }
        foreach ((UnitType type, string text, Color colour, string wait) in lines)
        {
            Said += (wait == "" ? text : $"{text} ~ {wait}") + "\n"; // no text
            // A loss to come is a red plate with white letters, everything else a quiet line.
            bool bad = colour == Bad;
            float tail = wait == "" ? 0 : Wide(wait, Kit.Small, Strong) + 40;
            var plate = new Rect2(at, new Vector2(Wide(text, Kit.Small, Strong) + 46 + tail, 29));
            Part(this, plate, bad ? Kit.Alarm : new Color(Dark, 0.88f), bad ? Kit.Warning : null, 1.5f);
            Icon(this, bad && type.Mover == Mover.Land ? "drowns" : bad && type.Mover == Mover.Ship ? "anchor" : Icons.Of(type), at + new Vector2(18, 14.5f), 21, bad ? Colors.White : colour);
            Plain(this, at + new Vector2(35, 21), text, Kit.Small, bad ? Colors.White : colour, font: Strong);
            if (wait != "")
            {
                // How long of that it stands before the sea.
                Icon(this, "wave", at + new Vector2(plate.Size.X - tail + 8, 14.5f), 19, Sea);
                Plain(this, at + new Vector2(plate.Size.X - tail + 23, 21), wait, Kit.Small, Sea, font: Strong);
            }
            at.Y += 32;
        }
        // What this kind of ground does to units, once the mouse rests on it for a moment.
        if (cell != _restsOn) (_restsOn, _since) = (cell, Clock);
        if (Clock - _since < 1.4 || Said != "" || !now.Knows(cell)) return;
        Map map = Battle.Match.World.Map;
        int bridge = map.BridgeAt(cell);
        string rule = map.CraneAt(cell) >= 0 ? "" : bridge < 0 || bridge >= now.BridgeStands.Length ? RuleOf(map, cell) : now.BridgeStands[bridge] ? T($"{map.Bridges[bridge].Name} {Mathf.CeilToInt(now.BridgeHealth[bridge] * 100)}%: you can destroy it")
            : T($"{map.Bridges[bridge].Name}: broken. Engineers repair it");
        if (RuleOfGold(now, cell) is { Length: > 0 } gold) rule = gold;
        if (rule == "") return;
        Said += rule + "\n";
        at = Inside(at, Wide(rule, Kit.Mark));
        Part(this, new Rect2(at + new Vector2(-6, -15), new Vector2(Wide(rule, Kit.Mark) + 14, 21)), new Color(Dark, 0.80f));
        Plain(this, at, rule, Kit.Mark, Quiet);
    }

    // A line that would leave the picture or go under a panel at the right begins further left.
    private Vector2 Inside(Vector2 at, float wide)
    {
        if (at.X + wide + 16 > Size.X || Hud.IsUnderPanel(new Rect2(at + new Vector2(-6, -17), new Vector2(wide + 14, 24)))) at.X -= wide + 60;
        return at with { X = Math.Max(12, at.X) };
    }

    /// <summary>What the kind of ground does. Where that comes from the tide, it is something else when the sea stands still.</summary>
    private static string RuleOf(Map map, int cell) => (map.KindAt(cell).Id, map.Clock.Speed) switch
    {
        ("ice", SeaSpeed.LowWater) => T("Ice: no ships"),
        ("ice", SeaSpeed.HighWater) => "",
        ("farm", SeaSpeed.LowWater or SeaSpeed.HighWater) => "",
        ("mud", _) when !map.EverOpen(Mover.Land, cell) => "", // the floor of a channel: no tank ever comes there
        ("reef", SeaSpeed.LowWater) => T("Reef: slow, no ships"),
        ("reef", SeaSpeed.HighWater) => "",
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
            return now.Hacks.FirstOrDefault(h => h.Building == unit && h.Done) is { Done: true } held ? (T($"hacked for {Seconds(held.Ticks)} s more"), Good) : now.Sealed[unit] ? (T("a jammer keeps hackers out"), Bad)
                : now.Passwords[unit] > 0 ? (T($"again in {Seconds(now.Passwords[unit])} s"), Gold)
                : (Battle.Match.World.Types[now.Type[unit]].Income > 0 ? T($"hack it: stops for {Seconds(World.HackTicks)} s and pays you") : T($"hack it: stops for {Seconds(World.HackTicks)} s"), Good);
        }
        if (Battle.SubgroupType.Robs && (now.Alive[unit] || now.Remembered[unit])) // one he only remembers is robbed as well: that is what he is sent for
        {
            Loot loot = now.Alive[unit] ? Battle.Match.World.LootAt(unit) : Match.LootOf(Battle.Match.World.Types[now.Type[unit]]);
            if (loot == Loot.Money && Battle.Match.Setup.UnlimitedMoney) loot = Loot.None;
            return loot == Loot.None ? (T("nothing to rob here"), Bad) : now.Alive[unit] && now.Locks[unit] > 0 ? (T($"again in {(now.Locks[unit] + Tide.TicksPerSecond - 1) / Tide.TicksPerSecond} s"), Gold) : (Battle.PromiseOf(loot), Good);
        }
        if (!Battle.SubgroupType.Repairs) return null;
        UnitType type = Battle.Match.World.Types[now.Type[unit]];
        if (type.IsOfPlace) return (T("take the fort to get it"), Gold);
        int below = type.Role == Role.Command ? World.CaptureCommandBelow : World.CaptureBelow;
        return now.Health[unit] * 100 < below ? (T($"take it: {World.CaptureTicks / Tide.TicksPerSecond} s"), Good) : (T($"damage it first: below {below}%"), Gold);
    }

    /// <summary>Somebody who takes others over, and an enemy under the mouse: whether that works, and what he has to do for it.</summary>
    private (string Text, Color Colour)? CharmAdvice(Snapshot now, int unit)
    {
        UnitType who = Battle.SubgroupType, prey = Battle.Match.World.Types[now.Type[unit]];
        if (!World.IsCharmable(who, prey)) return who.Damage > 0 ? null : (prey.IsBuilding ? T("not on buildings") : T("not on this unit"), Bad);
        if (now.Charms.Any(c => c.Unit == unit && c.Done)) return (T("taken by an enemy: shoot him"), Bad);
        if (now.CharmRest[unit] > 0) return (T($"free since a moment: again in {(now.CharmRest[unit] + Tide.TicksPerSecond - 1) / Tide.TicksPerSecond} s"), Gold);
        return (T("take it over: 3 s"), Good);
    }

    /// <summary>The selected units that move in one way: "9 Halberds", or "12 vehicles" when they are mixed.</summary>
    private string Who(Snapshot now, Mover mover)
    {
        int[] units = [.. Battle.Selected.Where(i => now.Kind[i] == mover)];
        if (units.Select(i => now.Type[i]).Distinct().Count() != 1) return mover == Mover.Ship ? P(units.Length, $"{units.Length} ship", $"{units.Length} ships") : P(units.Length, $"{units.Length} vehicle", $"{units.Length} vehicles");
        return Alerts.Several(units.Length, Battle.Match.World.Types[now.Type[units[0]]].Name);
    }

    private const float NearEnough = 14; // m: whoever is sent onto a rock or a house stands beside it
    private const float BesideBase = 45; // m: ground that is open but taken, such as by a large building that he has not seen yet. "No way there" stood on the enemy base (docs/second-stranger.md).

    /// <summary>He is sent to where he can never stand, such as a tank into the deep channel: he only goes to the nearest shore, and without a word that looks as if he did not obey.</summary>
    private bool StopsShort(PointerRoute route, Snapshot now)
    {
        RouteLeg leg = route.Leg;
        return leg is { Kind: OrderKind.Move or OrderKind.AttackMove or OrderKind.Reverse, Found: true, Blind: false, Points.Count: > 0, Risk: not Risk.NoWayBack } && route.Cell >= 0 && now.Knows(route.Cell)
            && Battle.GroundOf(leg.Points[^1].Cell) is var end && Battle.GroundOf(route.Cell) is var wish && new Vector2(end.X - wish.X, end.Z - wish.Z).Length() > (Battle.Match.World.Map.EverOpen(route.Type.Mover, route.Cell) ? BesideBase : NearEnough);
    }

    private const int LongWait = 15 * Tide.TicksPerSecond;

    private (string, Color) Advice(PointerRoute route, Snapshot now, bool details)
    {
        RouteLeg leg = route.Leg;
        Mover mover = route.Type.Mover;
        if (leg.Blind) return (now.Knows(leg.Goal) ? T("the way there is not explored") : T("not explored yet"), Quiet);
        if (!leg.Found || StopsShort(route, now)) return (T("no way there"), Quiet);
        Map map = Battle.Match.World.Map;
        string time = Minutes(Math.Max(0, leg.Arrive - now.Tick));
        int end = leg.Points.Count > 0 ? leg.Points[^1].Cell : route.Cell;
        // A submarine wants to know whether it can hide there.
        if (route.Type.Dives > 0 && leg.Risk == Risk.None && now.Knows(end))
        {
            World world = Battle.Match.World;
            if (!world.IsDeep(end, leg.Arrive)) return (T($"there in {time}, too shallow to hide"), Gold);
            for (int later = 0; later < (Battle.Tides.Still ? 0 : Battle.Tides.Cycle); later += Tide.TicksPerSecond) if (!world.IsDeep(end, leg.Arrive + later)) return (T($"there in {time}, hides there for {Minutes(later)}"), Ink);
            return (Battle.Tides.Still ? T($"there in {time}, hides there") : T($"there in {time}, hides there at every tide"), Good);
        }
        if (map.NeverCloses(mover, end)) return leg.Wait > (details ? 0 : LongWait) ? (time, Gold) : (details ? T($"there in {time}") : "", Ink);
        bool ice = map.IsIce(end), ship = mover == Mover.Ship;
        string who = Who(now, mover), after = Minutes(map.UntilClosed(mover, end, leg.Arrive));
        // That the sea takes the place much later is no news. With Shift, or among the plans, it is told all the same.
        bool soon = map.UntilClosed(mover, end, leg.Arrive) < 60 * Tide.TicksPerSecond;
        if (leg.Risk is not (Risk.SeaFirst or Risk.NoWayBack) && !soon && !details) return ("", Ink);
        return leg.Risk switch
        {
            Risk.SeaFirst when leg.Wait > 0 => (ice ? ship ? T($"{who} would wait for open water, there in {time}") : T($"{who} would wait for firm ice, there in {time}")
                : ship ? T($"{who} would wait for deep water, there in {time}") : T($"{who} would wait for dry ground, there in {time}"), Gold), // nobody is lost: red is for losses
            Risk.SeaFirst => (T($"{who}: too late"), Bad),
            Risk.NoWayBack => (ship ? T($"{who} would run aground here") : T($"{who} would drown here"), Bad),
            _ => (ice ? ship ? T($"there in {time}, freezes {after} later") : T($"there in {time}, the ice breaks {after} later") : ship ? T($"there in {time}, dries out {after} later") : T($"there in {time}, floods {after} later"), soon ? Gold : Ink),
        };
    }
}
