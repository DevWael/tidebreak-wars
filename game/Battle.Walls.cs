using Godot;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

// Walls and the mouse: a line is drawn with the button held, a click on a wall makes a gate, and the tools to sell and repair take a whole line.
public partial class Battle
{
    /// <summary>What the rules say about the line under the mouse. Before the button is pressed it is a single piece.</summary>
    public WallPlan? WallLine { get; private set; }
    /// <summary>The north-west cell of the wall under the mouse, or -1. The mouse can be on its side or its top.</summary>
    public int HoverWall { get; private set; } = -1;
    /// <summary>With the wall tool on an own wall: the cells of the pieces that a click would change. None: it is a corner.</summary>
    public int[]? GateHere { get; private set; }
    /// <summary>With the tools to sell and repair on an own wall: what the whole line brings and what its repair costs.</summary>
    public (int Sells, int Mends, int Pieces)? WallWorth { get; private set; }
    /// <summary>The button is held and a line follows the mouse.</summary>
    public bool DrawsLine => _lineFrom >= 0;
    /// <summary>Why a click would build nothing. Fine: it does something.</summary>
    public Site WallProblem => GateHere is { } gate ? gate.Length == 0 ? Site.Taken : Site.Fine : WallLine?.Problem ?? Site.Fine;

    private WallModels _walls = null!;
    public WallModels Walls => _walls;
    private int _lineFrom = -1, _lineTo = -1, _lineTick;
    private (Tool Tool, int From, int To) _lineAsked = (Tool.None, -1, -1);
    private (int Cell, int Tick) _gateAsked = (-1, 0);
    private readonly List<WallModels.Ghost> _ghosts = [];
    private readonly List<(Command Order, WallPlan Plan, int Tick)> _laid = []; // lines that are ordered and do not stand yet

    private const int AskAgain = 20; // ticks: money comes in, and somebody can drive away

    /// <summary>The north-west cell of the piece of wall that is drawn at a place of the screen, or -1.</summary>
    public int WallUnder(Vector2 screen)
    {
        if (Now.Walls.Count == 0 || GroundUnder(screen) is not { } ground) return -1;
        Vector3 way = Camera.ProjectRayNormal(screen);
        // From the ground back towards the eye as far as a wall is high: the last one on the way stands in front.
        int found = Now.WallAt(CellAt(ground)) is { } under ? under.Cell : -1;
        for (float t = 0; t < WallModels.Top / Math.Max(0.2f, -way.Y); t += 0.4f)
            if (_walls.Under(ground - way * t) is >= 0 and var cell) found = cell;
        return found;
    }

    /// <summary>The piece of wall that a click there would mean: an own wall that is drawn there goes before the ground behind it.</summary>
    private int PieceAt(Vector2 screen) => WallUnder(screen) is >= 0 and var wall && Now.WallAt(wall)?.Player == Player ? wall
        : GroundUnder(screen) is { } place ? Wall.Corner(Map.Width, Map.CellAt((int)(place.X * 1000), (int)(place.Z * 1000))) : -1;

    private bool CanShootWall(int cell) => cell >= 0 && Now.WallAt(cell) is { } wall && wall.Side != Side && Selected.Any(i => Now.Kind[i] != Mover.Fixed && Match.World.Types[Now.Type[i]].Guns.Length > 0);

    /// <summary>Asks the rules about what is under the mouse, once for each piece that it comes to.</summary>
    private void FindLine(bool atOnce = false)
    {
        if (_gateAsked.Cell >= 0 && Now.Tick > _gateAsked.Tick + 2)
        {
            if (Now.WallAt(_gateAsked.Cell) is { Gate: true }) { Say(T("Without this gate somebody is shut in")); _sounds.Play("deny"); }
            _gateAsked = (-1, 0);
        }
        if (Tool == Tool.None || Base == null) { Forget(); return; }
        int to = PointerOnScreen ? _lineFrom >= 0 ? _lineTo : -1 : Tool == Tool.Wall ? PieceAt(GetViewport().GetMousePosition()) : Now.WallAt(HoverWall)?.Player == Player ? HoverWall : -1;
        if (to < 0 && _lineFrom >= 0) to = _lineTo; // the mouse is off the map
        if (to < 0) { Forget(); return; }
        _lineTo = to;
        Ask(to, atOnce);

        void Forget() { (WallLine, GateHere, WallWorth) = (null, null, null); _lineAsked = (Tool.None, -1, -1); }
    }

    private void Ask(int to, bool atOnce)
    {
        int from = _lineFrom >= 0 ? _lineFrom : to;
        if (_lineAsked == (Tool, from, to) && Now.Tick - _lineTick < AskAgain && !atOnce) return;
        // The rules may only be asked between two ticks: see FindPlace.
        if (!_step.IsCompleted) { if (Speed <= 2 && !atOnce) return; _step.Wait(); }
        (_lineAsked, _lineTick) = ((Tool, from, to), Now.Tick);
        (WallLine, GateHere, WallWorth) = (null, null, null);
        int number = Map.WallAt(to);
        bool own = number >= 0 && Match.World.Walls[number].Player == Player;
        if (Tool != Tool.Wall) { if (own) WallWorth = Match.LineOf(number); }
        else if (from == to && own) GateHere = [.. Match.GatePieces(number).Select(n => Match.World.Walls[n].Cell)];
        else WallLine = Match.PlanWall(Player, from, to);
    }

    /// <summary>Lets the line go that is being drawn. Tells whether there was one.</summary>
    private bool DropLine()
    {
        if (_lineFrom < 0) return false;
        _lineFrom = -1;
        return true;
    }

    /// <summary>Press, drag and let go: a line. The tool stays for the next one, and a right-click ends the line first and then the tool.</summary>
    private void ClickLine(InputEventMouseButton button)
    {
        if (button.ButtonIndex == MouseButton.Right) { if (button.Pressed && !DropLine()) Tool = Tool.None; return; }
        int cell = PointerOnScreen ? _lineTo : PieceAt(button.Position); // it can be let go over a panel
        if (button.Pressed) { (_lineFrom, _lineTo) = (cell, cell); FindLine(); return; }
        if (_lineFrom < 0) return;
        if (cell < 0) cell = _lineTo;
        Ask(cell, atOnce: true);
        int from = _lineFrom;
        _lineFrom = -1;
        if (GateHere is { } pieces) { ChangeGate(cell, pieces); return; }
        if (WallLine is not { } line) return;
        if (line.Problem != Site.Fine) { Refuse(PlacementView.WhyNoWall(line.Problem, this)); return; }
        var order = new Command(Player, OrderKind.Wall, from, -1, [], CellEnd: cell);
        _orders.Add(order);
        _laid.Add((order, line, Now.Tick));
        _lineAsked = (Tool.None, -1, -1);
        Count();
        _sounds.Play("order");
    }

    private void Refuse(string why) { Say(why); _sounds.Play("deny"); }

    private void ChangeGate(int cell, int[] pieces)
    {
        bool opens = Now.WallAt(cell) is { Gate: false };
        if (pieces.Length == 0) { Refuse(T("No gate at a corner")); return; }
        if (opens && Base!.Money < Wall.GatePrice) { Refuse(T("Not enough money")); return; }
        _orders.Add(new Command(Player, OrderKind.Gate, cell, -1, []));
        if (!opens) _gateAsked = (cell, Now.Tick); // the rules keep it when nobody could get out
        _lineAsked = (Tool.None, -1, -1);
        Count();
        _sounds.Play("order");
    }

    /// <summary>Sells or repairs the whole line that a piece belongs to.</summary>
    private void UseOnWall(Tool tool, int cell)
    {
        HoverWall = cell;
        Ask(cell, atOnce: true);
        if (WallWorth is not { } worth) return;
        if (tool == Tool.Repair && worth.Mends < 0) { Refuse(T("Wait until nobody shoots at it")); return; }
        if (tool == Tool.Repair && worth.Mends == 0) { Refuse(T("Nothing to repair here")); return; }
        if (tool == Tool.Repair && Base!.Money < Math.Min(worth.Mends, Wall.Price / 2)) { Refuse(T("Not enough money")); return; }
        _orders.Add(new Command(Player, tool == Tool.Sell ? OrderKind.SellWall : OrderKind.MendWall, cell, -1, []));
        if (tool == Tool.Sell) Floats.Add((GroundOf(cell) + Vector3.Up * WallModels.Top, $"+{worth.Sells:N0}", _clock));
        Count();
        _sounds.Play("order");
    }

    // ---- What is seen ----

    /// <summary>The line as it would stand there: good pieces green, left-out ones red. Also the whole line that would be sold or repaired.</summary>
    private void DrawLineGhost()
    {
        _ghosts.Clear();
        _laid.RemoveAll(l => !Unheard.Contains(l.Order) && Now.Tick > l.Tick + 2);
        for (int n = 0; n < _laid.Count; n++) if (Unheard.Contains(_laid[n].Order)) _laid[n] = _laid[n] with { Tick = Now.Tick };
        // An order that waits for the next tick, or for the end of a pause.
        foreach ((_, WallPlan plan, _) in _laid) Add(plan);
        if (WallLine is { } line) Add(line);
        if (GateHere is { Length: > 0 } gate)
        {
            bool closes = Now.WallAt(gate[0]) is { Gate: true };
            foreach (int cell in gate) _ghosts.Add(new WallModels.Ghost(cell, !closes, Gold, true));
        }
        if (WallWorth is not null && Now.WallAt(HoverWall) is { } under)
            foreach (WallView wall in Now.Walls) if (wall.Line == under.Line && wall.Player == Player) _ghosts.Add(new WallModels.Ghost(wall.Cell, wall.Gate, Tool == Tool.Sell ? Gold : BuildingModels.Dry, true));
        _walls.ShowGhosts(_ghosts, Now);

        void Add(WallPlan plan)
        {
            foreach (WallPiece piece in plan.Pieces)
                if (!piece.There && Now.WallAt(piece.Cell)?.Player != Player && !_ghosts.Any(g => g.Cell == piece.Cell)) _ghosts.Add(new WallModels.Ghost(piece.Cell, piece.Gate, piece.Site == Site.Fine ? BuildingModels.Dry : BuildingModels.Refused, false));
        }
    }

    private void ReactToWall(Event happened, Vector3 place)
    {
        place.Y = Math.Max(HeightAt(place.X, place.Z), happened.Kind == EventKind.WallUp ? -100 : WaterLevel - 1);
        switch (happened.Kind)
        {
            case EventKind.WallUp: _sounds.PlayAt("wall_up", place); break;
            case EventKind.WallSold: _effects.WallSinks(place); _sounds.PlayAt("wall_up", place); break;
            case EventKind.WallDown:
                _walls.Burst(place, happened.Other);
                _effects.WallFalls(place + Vector3.Up);
                if (HeightAt(place.X, place.Z) > WaterLevel - 0.3f) Scars.Burn(place, 3.2f, 120);
                _sounds.PlayAt("wall_down", place);
                if (place.Y > WaterLevel) _terrain.Trails.Stain(place, 3.4f, false, 190);
                if ((place - _focus).Length() < 170) _sounds.Excite(0.06f);
                break;
        }
    }
}
