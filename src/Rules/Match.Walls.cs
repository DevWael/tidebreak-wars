namespace TidebreakWars.Rules;

// Building walls: where a line may stand, what it costs, and the orders for it. A line needs no place in a queue: it is
// paid at once and comes up by itself. What cannot stand is left out, so a line may run up to a cliff or a building. When
// the line would shut somebody in, it gets a gate by itself, and without a place for one nothing is built.
public sealed partial class Match
{
    private const int WallAway = 4;                 // cells between a wall and a building where units come and go
    private const int GateTries = 14;
    private readonly List<int> _solid = [];
    private readonly List<(int X, int Y, int Reach)> _circles = [];
    private readonly List<int> _theirs = [];          // the cells under enemies near the line

    /// <summary>What a line of wall from one place to another would be for a player now. Ask it between two ticks.</summary>
    /// <param name="gate">Asks for a gate also where nobody would be shut in. The computers do.</param>
    /// <param name="money">What it may cost. Left out: what the player has. A longer line ends where the money ends.</param>
    public WallPlan PlanWall(int player, int from, int to, bool gate = false, int? money = null) => PlanWall(player, from, to, gate, money, certain: false);

    /// <param name="certain">For the order itself: enemies that nobody sees stand in the way too. Before, the plan must not betray them.</param>
    private WallPlan PlanWall(int player, int from, int to, bool gate, int? money, bool certain)
    {
        if (!HasBases || !Map.InGrid(from) || !Map.InGrid(to)) return new WallPlan([], 0, 0, Site.Uneven);
        byte side = Setup.Players[player].Side;
        List<int> line = Wall.Between(Map.Width, from, to);
        LookAround(side, line, certain);
        var pieces = new WallPiece[line.Count];
        int left = money ?? Players[player].Money, count = 0;
        Site first = Site.Fine;
        for (int n = 0; n < line.Count; n++)
        {
            bool there = Map.WallAt(line[n]) is >= 0 and var number && World.Walls[number].Player == player;
            Site site = there ? Site.Fine : WallSite(side, line[n]);
            if (site == Site.Fine && !there && (count + 1) * Wall.Price > left) site = Site.NoMoney;
            if (site == Site.Fine && !there) count++; else if (site != Site.Fine && first == Site.Fine) first = site;
            pieces[n] = new WallPiece(line[n], site, false, there);
        }
        if (count == 0) return new WallPlan(pieces, 0, 0, first == Site.Fine ? Site.Taken : first);
        if (gate || Cuts(side, pieces))
        {
            // The last pieces make room for the price of the gate.
            for (int n = pieces.Length - 1; n >= 0 && count * Wall.Price + Wall.GatePrice > left; n--)
                if (IsNew(pieces[n])) { pieces[n] = pieces[n] with { Site = Site.NoMoney }; count--; }
            if ((gate || Cuts(side, pieces)) && !PutGate(side, pieces)) return new WallPlan([.. pieces.Select(p => IsNew(p) ? p with { Site = Site.ShutsIn } : p)], 0, 0, Site.ShutsIn);
        }
        if (count == 0) return new WallPlan(pieces, 0, 0, Site.NoMoney);
        return new WallPlan(pieces, count * Wall.Price + (pieces.Any(p => p.Gate) ? Wall.GatePrice : 0), count * Wall.Wide * Map.CellSize / 1000, Site.Fine);
    }

    private static bool IsNew(WallPiece piece) => piece.Site == Site.Fine && !piece.There;

    private bool Cuts(byte side, WallPiece[] pieces)
    {
        _solid.Clear();
        foreach (WallPiece piece in pieces) if (IsNew(piece) && !piece.Gate) _solid.Add(piece.Cell);
        return World.Map.CutsWalls(side, _solid);
    }

    /// <summary>Makes some pieces a gate, as near to the middle of the line as it helps. Where there is no room for a whole one, a narrower one has to do.</summary>
    private bool PutGate(byte side, WallPiece[] pieces)
    {
        int tries = 0;
        for (int wide = Wall.GateWide; wide >= 2; wide--)
            for (int away = 0, last = pieces.Length - wide; away <= last && tries < GateTries; away++)
                for (int n = (last - away) / 2; (last - away) % 2 == 0 && n <= (last + away) / 2; n += Math.Max(1, away))
                {
                    if (!Fits(n, wide)) continue;
                    Set(n, wide, true);
                    if (!Cuts(side, pieces)) return true;
                    Set(n, wide, false);
                    if (++tries >= GateTries) break;
                }
        return false;

        void Set(int n, int wide, bool gate) { for (int k = n; k < n + wide; k++) pieces[k] = pieces[k] with { Gate = gate }; }
        // New pieces in a straight line, and no corner beside them.
        bool Fits(int n, int wide)
        {
            int way = pieces[n + 1].Cell - pieces[n].Cell;
            for (int k = n; k < n + wide; k++) if (!IsNew(pieces[k])) return false;
            for (int k = Math.Max(1, n); k <= Math.Min(pieces.Length - 1, n + wide); k++) if (pieces[k].Cell - pieces[k - 1].Cell != way) return false;
            return true;
        }
    }

    /// <summary>What a line has to know of the match: the circles of the bases, and enemies who stand there.</summary>
    private void LookAround(byte side, List<int> line, bool certain)
    {
        _circles.Clear();
        _theirs.Clear();
        int left = int.MaxValue, top = int.MaxValue, right = 0, bottom = 0;
        foreach (int cell in line) (left, top, right, bottom) = (Math.Min(left, cell % Map.Width), Math.Min(top, cell / Map.Width), Math.Max(right, cell % Map.Width + 1), Math.Max(bottom, cell / Map.Width + 1));
        for (int i = 0; i < World.Count; i++)
        {
            if (!World.Alive[i]) continue;
            UnitType type = TypeAt(i);
            if (type.IsBuilding)
            {
                if (World.Team[i] == side && type.BuildRange > 0 && !type.IsOfPlace && !World.IsFolding(i)) _circles.Add((World.X[i], World.Y[i], type.BuildRange));
                continue;
            }
            if (World.Team[i] == side || World.Kind[i] is Mover.Air || World.IsAboard(i) || World.CellOf(i) is var cell && (cell % Map.Width < left || cell % Map.Width > right || cell / Map.Width < top || cell / Map.Width > bottom)) continue;
            if (!certain && World.Views.Count > 0 && !World.Views[side].CanSee(i)) continue;
            _theirs.Add(Wall.Corner(Map.Width, cell));
        }
    }

    /// <summary>Whether one piece may stand somewhere: the rules for buildings, but on slopes and ramps too.</summary>
    private Site WallSite(byte side, int corner)
    {
        if (corner % Map.Width + 1 >= Map.Width || corner / Map.Width + 1 >= Map.Height) return Site.Uneven;
        int x = Map.CentreX(corner) + Map.CellSize / 2, y = Map.CentreY(corner) + Map.CellSize / 2;
        bool near = false;
        foreach ((int cx, int cy, int reach) in _circles) near |= (long)(cx - x) * (cx - x) + (long)(cy - y) * (cy - y) <= (long)reach * reach;
        if (!near) return Site.TooFar;
        for (int n = 0; n < 4; n++)
        {
            int cell = corner + n / 2 * Map.Width + n % 2;
            if (World.Views.Count > 0 && !World.Views[side].Sees(cell)) return Site.Unseen;
            if (World.Map.WallGround(cell) is not Site.Fine and var ground) return ground;
        }
        if (World.Map.WallAt(corner) >= 0 || _theirs.Contains(corner)) return Site.Taken;
        foreach (Vent vent in World.Map.Vents) if (IsWithin(vent.X, vent.Y, VentRadius)) return Site.NearVent;
        foreach (Landmark place in Landmarks)
        {
            if (IsWithin(Map.CentreX(place.Cell), Map.CentreY(place.Cell), LandmarkRadius)) return Site.NearPlace;
            foreach (int post in place.Posts) if (IsWithin(Map.CentreX(post), Map.CentreY(post), 4000)) return Site.NearPlace;
        }
        foreach (GoldField field in Gold) if (!field.Asleep && IsWithin(field.X, field.Y, field.Radius + 4000)) return Site.OnGold;
        // Factories and refineries keep room in front of their doors.
        for (int i = 0; i < World.Count; i++)
        {
            if (!World.Alive[i] || World.Kind[i] != Mover.Fixed || TypeAt(i) is not { } type || !type.IsCore && type.Role != Role.GoldRefinery) continue;
            if (Math.Abs(World.X[i] - x) < (type.Wide / 2 + WallAway) * Map.CellSize && Math.Abs(World.Y[i] - y) < (type.Deep / 2 + WallAway) * Map.CellSize) return Site.Taken;
        }
        return Site.Fine;

        bool IsWithin(int cx, int cy, int room) => Math.Abs(cx - x) < room + Map.CellSize && Math.Abs(cy - y) < room + Map.CellSize;
    }

    // ---- Orders ----

    private void ObeyWall(Command order)
    {
        int player = order.Player;
        if (!Map.InGrid(order.Cell)) return;
        if (order.Kind == OrderKind.Wall)
        {
            WallPlan plan = PlanWall(player, order.Cell, order.CellEnd, order.Legs, null, certain: true);
            if (plan.Problem != Site.Fine) return;
            // Over a gap in an old line it belongs to that line.
            int line = plan.Pieces.FirstOrDefault(p => p.There, new WallPiece(-1, default, false, false)) is { Cell: >= 0 } old ? World.Walls[World.Map.WallAt(old.Cell)].Line : World.NextLine(), turn = 0;
            Spend(Players[player], plan.Price);
            foreach (WallPiece piece in plan.Pieces) if (IsNew(piece)) World.RaiseWall(piece.Cell, order.Player, line, piece.Gate, turn++);
            return;
        }
        int number = World.Map.WallAt(order.Cell);
        if (number < 0 || World.Walls[number].Player != player) return;
        Wall wall = World.Walls[number];
        switch (order.Kind)
        {
            case OrderKind.SellWall:
                for (int n = 0; n < World.Walls.Count; n++)
                {
                    if (!IsOfLine(World.Walls[n], wall)) continue;
                    Players[player].Money += SalePrice(World.Walls[n]);
                    World.RemoveWall(n, broken: false);
                }
                break;
            case OrderKind.MendWall:
                for (int n = 0; n < World.Walls.Count; n++)
                {
                    if (!IsOfLine(World.Walls[n], wall) || World.Walls[n].Rises > 0 || IsUnderFire(World.Walls[n])) continue;
                    int price = MendPrice(World.Walls[n]);
                    if (price == 0 || price > Players[player].Money) continue;
                    Spend(Players[player], price);
                    World.MendWall(n);
                }
                break;
            case OrderKind.Gate:
                List<int> both = GatePieces(number);
                if (both.Count == 0 || !wall.Gate && Players[player].Money < Wall.GatePrice || wall.Gate && World.Map.CutsWalls(wall.Side, [.. both.Select(n => World.Walls[n].Cell)])) break;
                if (!wall.Gate) Spend(Players[player], Wall.GatePrice);
                bool gate = !wall.Gate;
                foreach (int n in both) World.SetGate(n, gate);
                break;
        }
    }

    private static bool IsOfLine(Wall one, Wall other) => !one.Gone && one.Line == other.Line && one.Player == other.Player;

    private static int SalePrice(Wall wall) => wall.Cost * wall.Health / (Wall.Full * 200);
    private bool IsUnderFire(Wall wall) => World.Tick - wall.HitAt < 5 * Tide.TicksPerSecond;

    /// <summary>What it costs to repair a piece: half the price of what is missing.</summary>
    private static int MendPrice(Wall wall) => wall.Health >= Wall.Full * 100 ? 0 : (wall.Cost * (Wall.Full * 100 - wall.Health) + Wall.Full * 200 - 1) / (Wall.Full * 200);

    /// <summary>What the whole line of a piece brings when it is sold, what its repair costs now, and how many pieces it has. Mends is -1 when all that is hurt is under fire.</summary>
    public (int Sells, int Mends, int Pieces) LineOf(int number)
    {
        (int sells, int mends, int pieces, bool shot) = (0, 0, 0, false);
        foreach (Wall wall in World.Walls)
        {
            if (!IsOfLine(wall, World.Walls[number])) continue;
            (sells, pieces) = (sells + SalePrice(wall), pieces + 1);
            if (wall.Rises > 0 || MendPrice(wall) == 0) continue;
            if (IsUnderFire(wall)) shot = true; else mends += MendPrice(wall);
        }
        return (sells, mends == 0 && shot ? -1 : mends, pieces);
    }

    /// <summary>The pieces that would change together when a wall becomes a gate or a gate a wall. None: it is a corner.</summary>
    public List<int> GatePieces(int number)
    {
        Wall wall = World.Walls[number];
        bool across = Beside(number, 2) >= 0 || Beside(number, -2) >= 0, along = Beside(number, 2 * Map.Width) >= 0 || Beside(number, -2 * Map.Width) >= 0;
        if (across && along && !wall.Gate) return [];
        var both = new List<int> { number };
        foreach (int way in (ReadOnlySpan<int>)[across ? 2 : 2 * Map.Width, across ? -2 : -2 * Map.Width])
            for (int next = Beside(number, way); next >= 0 && World.Walls[next].Gate == wall.Gate && (wall.Gate || both.Count < Wall.GateWide); next = Beside(next, way))
            {
                if (!wall.Gate && (across ? Beside(next, 2 * Map.Width) >= 0 || Beside(next, -2 * Map.Width) >= 0 : Beside(next, 2) >= 0 || Beside(next, -2) >= 0)) break; // the corner
                both.Add(next);
            }
        return both;

        int Beside(int of, int way) => World.Walls[of].Cell + way is var cell && Map.InGrid(cell) && World.Map.WallAt(cell) is >= 0 and var other && World.Walls[other].Player == wall.Player ? other : -1;
    }
}
