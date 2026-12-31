namespace TidebreakWars.Rules;

// The giants: how they walk, how they lose their parts, what the sea does to them, and how they fall. docs/giants.md has it all
// in words. A giant steps over everything, so it goes in a straight line, or around the buildings of its own side, and can
// never get stuck. Its feet are real: each one stands somewhere, and whatever is there when it comes down is crushed.
public sealed partial class World
{
    /// <summary>Ticks from the dock to the first step, and from the last hit to the end of its fall. In the tick of Impact it hits the ground.</summary>
    public const int Wakes = 9 * Tide.TicksPerSecond, Topples = 10 * Tide.TicksPerSecond, HitsGround = 8 * Tide.TicksPerSecond;
    private const int GiantEvery = 10;              // ticks between two thoughts
    private const int FootReach = 5000;             // mm: what is this near to a foot that comes down is crushed
    private const int FootMayMove = 9000;           // mm: so far a foot goes aside for a building of its own side
    private const int WreckCover = 35;              // percent less for soldiers behind a wreck
    private const int MostOfGiant = 35;             // percent of its health that one blow of a big weapon takes at most
    private const int Limps = 55, Drowned = 65;     // percent of its speed, with a leg less or with its fire out
    private const int ShieldRests = 5 * Tide.TicksPerSecond; // after a hit

    /// <summary>Those that walk now, and those that lie there.</summary>
    public readonly List<Giant> Giants = [];
    public readonly List<GiantWreck> GiantWrecks = [];
    /// <summary>What fell to the ground in this step and is worth money: for the match.</summary>
    internal readonly List<(int Type, int X, int Y, bool Whole)> Scrap = [];

    private bool IsGiant(int i) => TypeOf(i).IsGiant;

    /// <summary>What a giant has besides what every unit has.</summary>
    public Giant GiantOf(int i)
    {
        int id = IdOf(i);
        foreach (Giant giant in Giants) if (giant.Unit == id) return giant;
        throw new KeyNotFoundException($"{TypeOf(i).Name} in slot {i} is no giant");
    }

    /// <summary>It does not walk or fight: it still wakes, or falls.</summary>
    public bool IsHelpless(int i) => IsGiant(i) && GiantOf(i) is var giant && (giant.Falls || Tick < giant.WakesAt);
    /// <summary>It has had its last hit. Nobody shoots at it any more, and it obeys nobody.</summary>
    public bool IsFalling(int i) => Giants.Count > 0 && IsGiant(i) && Alive[i] && GiantOf(i).Falls;
    /// <summary>Deep water around its legs: good for the one and bad for the other.</summary>
    public bool StandsInSea(int i) => Map.IsClosed(Mover.Land, CellOf(i), Tick);
    /// <summary>A Domna whose fire the sea has put out.</summary>
    public bool IsCold(int i) => IsGiant(i) && TypeOf(i).Ability.Effect == Effect.Eruption && StandsInSea(i);

    private void BeginGiant(int i)
    {
        UnitType type = TypeOf(i);
        GiantPlan plan = GiantPlan.Of(type);
        var giant = new Giant { Unit = IdOf(i), WakesAt = Tick + Wakes, Shield = plan.Shield * 100 };
        for (int n = 0; n < giant.Parts.Length; n++) giant.Parts[n] = type.Health * plan.Parts[n];
        for (int n = 0; n < plan.Feet.Length; n++)
        {
            (int x, int y) = RestOf(i, plan.Feet[n], X[i], Y[i]);
            (giant.FootX[n], giant.FootY[n]) = (giant.FromX[n], giant.FromY[n]) = (x, y);
        }
        Giants.Add(giant);
        Note(EventKind.GiantWakes, i, Type[i]);
    }

    /// <summary>One that sat there asleep stands up.</summary>
    internal void Rouse(int i)
    {
        GiantOf(i).WakesAt = Tick + Wakes;
        Note(EventKind.GiantWakes, i, Type[i]);
    }

    /// <summary>Once in every tick, before anybody moves.</summary>
    private void RunGiants()
    {
        for (int n = Giants.Count - 1; n >= 0; n--)
        {
            Giant giant = Giants[n];
            int i = SlotOf(giant.Unit);
            if (i < 0) { Giants.RemoveAt(n); continue; }
            if (giant.Falls) { Topple(i, giant); continue; }
            FeelSea(i, giant);
            if (Tick < giant.WakesAt || _stunned[i]) continue;
            if ((Tick + _beat[i]) % GiantEvery == 0) Ponder(i, giant);
            UseSides(i, giant);
            if (IsActive(i)) RunMight(i, giant);
        }
    }

    // ---- What the sea does ----

    private void FeelSea(int i, Giant giant)
    {
        GiantPlan plan = GiantPlan.Of(TypeOf(i));
        if (plan.Shield == 0 || !giant.Has(GiantPart.Side)) return;
        // The sea feeds the shield. On dry ground it fades.
        if (!StandsInSea(i)) giant.Shield = Math.Max(0, giant.Shield - plan.Shield * 100 / (30 * Tide.TicksPerSecond));
        else if (Tick - giant.ShieldHit > ShieldRests) giant.Shield = Math.Min(plan.Shield * 100, giant.Shield + plan.Refill * 100 / Tide.TicksPerSecond);
    }

    // ---- Hits ----

    /// <summary>
    /// What a hit does to a giant: first the shield takes it, then the part at which it was aimed, and with it the whole.
    /// Returns what is left for the whole.
    /// </summary>
    /// <param name="from">The slot of who shot, or -1.</param>
    private int Batter(int i, int from, long harm)
    {
        Giant giant = GiantOf(i);
        if (giant.Falls) return 0;
        if (giant.Shield > 0)
        {
            giant.ShieldHit = Tick;
            int taken = (int)Math.Min(giant.Shield, harm);
            giant.Shield -= taken;
            harm -= taken;
            if (giant.Shield == 0) Note(EventKind.DomeDown, i, -1);
            if (harm <= 0) return 0;
        }
        if (IsCold(i)) harm = harm * 5 / 4;
        int part = PartFor(giant, from);
        if (part >= 0)
        {
            giant.Parts[part] = (int)Math.Max(0, giant.Parts[part] - harm);
            if (giant.Parts[part] == 0) LosePart(i, giant, (GiantPart)part, from);
        }
        return (int)Math.Min(int.MaxValue, harm);
    }

    /// <summary>Which part somebody shoots at: soldiers and ships at a leg, aircraft at the back, guns that reach far at the great weapon, everybody else at the side. When that is gone, at the next one.</summary>
    private int PartFor(Giant giant, int from)
    {
        if (from < 0) return -1;
        int first = (int)AimsAt(TypeOf(from));
        for (int n = 0; n < 4; n++) if (giant.Parts[(first + n) % 4] > 0) return (first + n) % 4;
        return -1;
    }

    public static GiantPart AimsAt(UnitType type) => type.IsGiant ? GiantPart.Side : type.Mover is Mover.Foot or Mover.Ship ? GiantPart.Leg : type.Mover == Mover.Air ? GiantPart.Back : type.Range >= 80_000 ? GiantPart.Main : GiantPart.Side;

    private void LosePart(int i, Giant giant, GiantPart part, int from)
    {
        if (part == GiantPart.Side) giant.Shield = 0;
        if (part == GiantPart.Leg) giant.LostLeg = NearestFoot(i, giant, from);
        // It comes down between its legs, on the side from which it was hit.
        long dx = from < 0 ? -FaceX[i] : X[from] - X[i], dy = from < 0 ? -FaceY[i] : Y[from] - Y[i], far = Math.Max(1, Numbers.Sqrt(dx * dx + dy * dy));
        int x = InMap(X[i] + (int)(dx * 14_000 / far), Map.Wide), y = InMap(Y[i] + (int)(dy * 14_000 / far), Map.High);
        Scrap.Add((Type[i], x, y, false));
        Note(EventKind.GiantPart, i, (int)part);
    }

    private int NearestFoot(int i, Giant giant, int from)
    {
        int best = 0;
        long nearest = long.MaxValue;
        for (int n = 0; from >= 0 && n < GiantPlan.Of(TypeOf(i)).Feet.Length; n++)
            if (Square((long)giant.FootX[n] - X[from]) + Square((long)giant.FootY[n] - Y[from]) is var far && far < nearest) (nearest, best) = (far, n);
        return best;
    }

    private static int InMap(int at, int cells) => Math.Clamp(at, 2 * Map.CellSize, (cells - 2) * Map.CellSize);

    private int InsideMap(int cell) => cell < 0 ? cell : Map.CellAt(InMap(Map.CentreX(cell), Map.Wide), InMap(Map.CentreY(cell), Map.High));

    // ---- The fall ----

    /// <summary>Its last hit. It takes ten seconds until it lies there.</summary>
    private void Fell(int i, int from, int by)
    {
        Giant giant = GiantOf(i);
        if (giant.Falls) return;
        Health[i] = 100;
        Halt(i);
        Release(i);
        _plan[i].Clear();
        EndStanding(i);
        Aim[i] = -1;
        _boostUntil[i] = 0;
        // Away from whoever felled it, or on its face.
        long dx = from < 0 ? FaceX[i] : X[i] - X[from], dy = from < 0 ? FaceY[i] : Y[i] - Y[from], far = Numbers.Sqrt(dx * dx + dy * dy);
        (giant.FellAt, giant.FelledBy) = (Math.Max(1, Tick), by);
        (giant.FallX, giant.FallY) = far == 0 ? (FaceX[i], FaceY[i]) : ((int)(dx * 1000 / far), (int)(dy * 1000 / far));
        Note(EventKind.GiantFalls, i, by);
    }

    private void Topple(int i, Giant giant)
    {
        int since = Tick - giant.FellAt;
        if (since == HitsGround) CrushBelow(i, giant);
        if (since < Topples) return;
        int left = 0;
        for (int n = 0; n < 4; n++) if (giant.Parts[n] > 0) left |= 1 << n;
        GiantWrecks.Add(new GiantWreck(Type[i], Player[i], X[i], Y[i], FaceX[i], FaceY[i], giant.FallX, giant.FallY, left, giant.LostLeg, Tick));
        for (int n = 0, all = GiantPlan.Of(TypeOf(i)).Long; n < 4; n++) Scrap.Add((Type[i], InMap(X[i] + (int)((long)giant.FallX * all * n / 4000), Map.Wide), InMap(Y[i] + (int)((long)giant.FallY * all * n / 4000), Map.High), true));
        CountLoss(LostInBattle, i);
        Destroy(i, EventKind.Destroyed, giant.FelledBy);
    }

    /// <summary>It hits the ground, and nothing that lay below it stands up again: friends neither.</summary>
    private void CrushBelow(int i, Giant giant)
    {
        const int wide = 9000;
        int all = GiantPlan.Of(TypeOf(i)).Long;
        for (int other = 0; other < Count; other++)
        {
            if (!Alive[other] || other == i || IsUp(other) || IsGiant(other) || TypeOf(other).IsOfPlace) continue;
            if (Along(X[other] - X[i], Y[other] - Y[i]) > wide + (Kind[other] == Mover.Fixed ? Math.Min(TypeOf(other).Reach, 9000) : TypeOf(other).Radius)) continue;
            Harm(other, Kind[other] == Mover.Fixed ? 250_000 : 400_000, giant.FelledBy >= 0 ? giant.FelledBy : Player[i]);
        }
        for (int far = 0; far <= all; far += 8000)
        {
            int x = X[i] + (int)((long)giant.FallX * far / 1000), y = Y[i] + (int)((long)giant.FallY * far / 1000);
            HurtWalls(x, y, wide, _ => 1_000_000);
            HurtHouses(x, y, away => away < wide ? 1500 : 0, 100, giant.FelledBy);
        }
        Note(EventKind.GiantDown, i, giant.FelledBy);

        // How far a place is from the line on which it lies.
        int Along(long dx, long dy)
        {
            long along = Math.Clamp((dx * giant.FallX + dy * giant.FallY) / 1000, 0, all), px = dx - giant.FallX * along / 1000, py = dy - giant.FallY * along / 1000;
            return Numbers.Sqrt(px * px + py * py);
        }
    }

    /// <summary>Whether soldiers have a fallen giant between them and the world.</summary>
    private bool IsBehindWreck(int i)
    {
        foreach (GiantWreck wreck in GiantWrecks)
        {
            long dx = X[i] - wreck.X, dy = Y[i] - wreck.Y, along = (dx * wreck.FallX + dy * wreck.FallY) / 1000, across = (dx * wreck.FallY - dy * wreck.FallX) / 1000;
            if (along > -14_000 && along < GiantPlan.Of(Types[wreck.Type]).Long + 5000 && Math.Abs(across) < 14_000) return true;
        }
        return false;
    }

    // ---- Walking ----

    /// <summary>One tick of a giant on its way, in place of what other units do.</summary>
    private void Stride(int i)
    {
        UnitTicks++;
        Giant giant = GiantOf(i);
        int oldX = X[i], oldY = Y[i];
        if (!giant.Falls && Tick >= giant.WakesAt && !_stunned[i])
        {
            bool strides = false;
            if (IsMoving(i) && !StandsToFight(i, giant))
            {
                int to = Prey(giant) is >= 0 and var prey ? CellUnder(prey) : _path[i][_next[i]].Cell;
                if (giant.Prey == 0 && Near(i, to, 2500)) { if (_next[i] == _path[i].Count - 1) Arrive(i); else _next[i]++; }
                else { Drive(i, to, PaceOf(i, giant), out int dx, out int dy); (X[i], Y[i]) = (InMap(X[i] + dx, Map.Wide), InMap(Y[i] + dy, Map.High)); strides = true; }
            }
            if (!strides && Aim[i] >= 0) FaceTowards(i, X[Aim[i]] - X[i], Y[Aim[i]] - Y[i]);
        }
        (_wayX[i], _wayY[i]) = (X[i] - oldX, Y[i] - oldY);
        _moved[i] = _wayX[i] != 0 || _wayY[i] != 0;
        if (!giant.Falls && Tick >= giant.WakesAt) SetFeet(i, giant);
    }

    private int PaceOf(int i, Giant giant)
    {
        int speed = SpeedOf(i);
        if (!giant.Has(GiantPart.Leg)) speed = speed * Limps / 100;
        if (IsCold(i)) speed = speed * Drowned / 100;
        if (_pace[i] > 0) speed = Math.Min(speed, Math.Max(_pace[i], speed / 2));
        return speed;
    }

    /// <summary>Where a foot belongs when the body is at a place.</summary>
    private (int X, int Y) RestOf(int i, (int Side, int Ahead) foot, int x, int y) =>
        (x + (int)(((long)FaceX[i] * foot.Ahead + (long)FaceY[i] * foot.Side) / 1000), y + (int)(((long)FaceY[i] * foot.Ahead - (long)FaceX[i] * foot.Side) / 1000));

    private void SetFeet(int i, Giant giant)
    {
        GiantPlan plan = GiantPlan.Of(TypeOf(i));
        for (int n = 0; n < plan.Feet.Length; n++)
            if (giant.Lifted[n] > 0 && Tick - giant.Lifted[n] >= plan.Lift)
            {
                giant.Lifted[n] = 0;
                if (n != giant.LostLeg) Stomp(i, giant, n);
            }
        if (Tick < giant.NextStep) return;
        bool lifts = false;
        int lead = plan.Lift + plan.Groups.Length * plan.Pause / 2;
        foreach (int n in plan.Groups[giant.Turn])
        {
            if (n == giant.LostLeg) continue;
            // It comes down where the leg will be right in the middle of the time that it stands there.
            (int x, int y) = RestOf(i, plan.Feet[n], X[i] + _wayX[i] * lead, Y[i] + _wayY[i] * lead);
            if (Square((long)x - giant.FootX[n]) + Square((long)y - giant.FootY[n]) < 2500L * 2500) continue;
            (x, y) = BesideOwn(i, InMap(x, Map.Wide), InMap(y, Map.High));
            (giant.FromX[n], giant.FromY[n], giant.FootX[n], giant.FootY[n], giant.Lifted[n]) = (giant.FootX[n], giant.FootY[n], x, y, Math.Max(1, Tick));
            lifts = true;
        }
        giant.Turn = (giant.Turn + 1) % plan.Groups.Length;
        if (lifts) giant.NextStep = Tick + plan.Pause;
    }

    /// <summary>The nearest place for a foot that is not on a building of its own side.</summary>
    private (int X, int Y) BesideOwn(int i, int x, int y)
    {
        if (!IsOwnRoof(i, x, y)) return (x, y);
        for (int far = 2000; far <= FootMayMove; far += 1000)
            for (int way = 0; way < 16; way++)
            {
                int turn = IsTurned(i) ? way + 8 & 15 : way, nx = InMap(x + WayX[turn] * (far / 1000), Map.Wide), ny = InMap(y + WayY[turn] * (far / 1000), Map.High);
                if (!IsOwnRoof(i, nx, ny)) return (nx, ny);
            }
        return (x, y);
    }

    private bool IsOwnRoof(int i, int x, int y)
    {
        if (!Map.IsBlocked(Map.CellAt(x, y))) return false;
        for (int other = 0; other < Count; other++) if (Alive[other] && Kind[other] == Mover.Fixed && Team[other] == Team[i] && DistanceTo(other, x, y) < 2500) return true;
        return false;
    }

    /// <summary>A foot comes down. It spares friends.</summary>
    private void Stomp(int i, Giant giant, int foot)
    {
        int x = giant.FootX[foot], y = giant.FootY[foot], bx = x / BucketSize, by = y / BucketSize, owner = Player[i];
        for (int cy = Math.Max(0, by - 1); cy <= Math.Min(BucketsY - 1, by + 1); cy++)
            for (int cx = Math.Max(0, bx - 1); cx <= Math.Min(BucketsX - 1, bx + 1); cx++)
                for (int other = _bucketHead[cy * BucketsX + cx], next; other >= 0; other = next)
                {
                    next = _bucketNext[other];
                    if (!Alive[other] || Team[other] == Team[i] || Kind[other] == Mover.Fixed || IsUp(other) || IsGiant(other) || _within[other] != 0 || FarFrom(other, x, y, FootReach) >= FootReach) continue;
                    Harm(other, Kind[other] == Mover.Foot ? TypeOf(other).Health * 100 : 70_000, owner);
                }
        if (Map.IsBlocked(Map.CellAt(x, y)))
            for (int other = 0; other < Count; other++)
                if (Alive[other] && Kind[other] == Mover.Fixed && Team[other] != Team[i] && DistanceTo(other, x, y) < 2000) Harm(other, 40_000, owner);
        HurtWalls(x, y, FootReach, _ => Wall.Full * 100);
        if (Houses.Length > 0 && Map.HouseAt(Map.CellAt(x, y)) is >= 0 and var house && !IsRuin(house)) HurtHouse(house, Map.Houses[house].Health * 40, owner);
        Note(EventKind.GiantStep, i, foot);
    }

    // ---- The way ----

    private const int Coarse = 4;                   // cells to one square of its way: 8 m

    /// <summary>
    /// The way of a giant: straight on, unless large buildings of its own side stand there. It is looked for on squares of 8 m, and
    /// there always is one, because nothing is closed to it.
    /// </summary>
    private void WayOfGiant(int i)
    {
        List<PathFinder.Stop> path = _path[i];
        path.Clear();
        _next[i] = 0;
        int goal = _goal[i] <= PathFinder.Safety ? HomeOf(i) : _goal[i];
        if (goal < 0) return;
        int wide = (Map.Wide + Coarse - 1) / Coarse, high = (Map.High + Coarse - 1) / Coarse, start = Square_(CellOf(i)), end = Square_(goal);
        bool[]? roofs = Roofs(i, wide, high);
        if (roofs != null && start != end && Hits(start, end)) FindAround();
        path.Add(new PathFinder.Stop(goal, 0));

        int Square_(int cell) => Math.Min(cell / Map.Width / Coarse, high - 1) * wide + Math.Min(cell % Map.Width / Coarse, wide - 1);
        int CellOfSquare(int at) => Math.Min(at / wide * Coarse + Coarse / 2, Map.High - 2) * Map.Width + Math.Min(at % wide * Coarse + Coarse / 2, Map.Wide - 2);

        // Whether the straight line between two squares touches a roof, apart from those under its feet now.
        bool Hits(int a, int b)
        {
            int ax = a % wide, ay = a / wide, dx = b % wide - ax, dy = b / wide - ay, steps = Math.Max(Math.Abs(dx), Math.Abs(dy)) * 2;
            for (int n = 0; n <= steps; n++)
            {
                int x = ax + (dx * n + Math.Sign(dx) * steps / 2) / steps, y = ay + (dy * n + Math.Sign(dy) * steps / 2) / steps;
                if (roofs![y * wide + x] && Math.Max(Math.Abs(x - ax), Math.Abs(y - ay)) > 2) return true;
            }
            return false;
        }

        void FindAround()
        {
            var cost = new int[wide * high];
            var from = new int[wide * high];
            Array.Fill(cost, int.MaxValue);
            var open = new PriorityQueue<int, (int, int)>();
            cost[start] = 0;
            open.Enqueue(start, (0, start));
            while (open.TryDequeue(out int at, out _))
            {
                if (at == end) break;
                int x = at % wide, y = at / wide;
                for (int dy = -1; dy <= 1; dy++)
                    for (int dx = -1; dx <= 1; dx++)
                    {
                        int nx = x + dx, ny = y + dy, next = ny * wide + nx;
                        if ((dx | dy) == 0 || (uint)nx >= wide || (uint)ny >= high) continue;
                        int there = cost[at] + (dx == 0 || dy == 0 ? 10 : 14) + (roofs![next] ? 50 : 0);
                        if (there >= cost[next]) continue;
                        (cost[next], from[next]) = (there, at);
                        int ex = Math.Abs(nx - end % wide), ey = Math.Abs(ny - end / wide);
                        open.Enqueue(next, (there + 10 * Math.Max(ex, ey) + 4 * Math.Min(ex, ey), next));
                    }
            }
            var squares = new List<int>();
            for (int at = end; at != start; at = from[at]) squares.Add(at);
            squares.Add(start);
            squares.Reverse();
            // Only the corners: from each one straight on as far as nothing is in the way.
            for (int n = 0; n < squares.Count - 1;)
            {
                int far = squares.Count - 1;
                while (far > n + 1 && Hits(squares[n], squares[far])) far--;
                n = far;
                if (n < squares.Count - 1) path.Add(new PathFinder.Stop(CellOfSquare(squares[n]), 0));
            }
        }
    }

    /// <summary>The squares above which its body would touch a building of its own side. Null: there are none.</summary>
    private bool[]? Roofs(int i, int wide, int high)
    {
        bool[]? roofs = null;
        for (int other = 0; other < Count; other++)
        {
            if (!Alive[other] || Kind[other] != Mover.Fixed || Team[other] != Team[i] || TypeOf(other) is not { Wide: >= 8 } type || type.Role == Role.GiantDock) continue;
            roofs ??= new bool[wide * high];
            const int beside = 5000;
            int side = Coarse * Map.CellSize, halfX = type.Wide * Map.CellSize / 2 + beside, halfY = type.Deep * Map.CellSize / 2 + beside;
            for (int y = Math.Max(0, (Y[other] - halfY) / side); y <= Math.Min(high - 1, (Y[other] + halfY) / side); y++)
                for (int x = Math.Max(0, (X[other] - halfX) / side); x <= Math.Min(wide - 1, (X[other] + halfX) / side); x++) roofs[y * wide + x] = true;
        }
        return roofs;
    }

    // ---- What it does by itself ----

    /// <summary>The slot of what it walks up to, or -1.</summary>
    private int Prey(Giant giant) => giant.Prey > 0 ? SlotOf(giant.Prey - 1) : -1;

    /// <summary>
    /// An attack-move is a march: it shoots while it walks, and only stops at what it can break: a building or another giant.
    /// Two giants that see each other meet, whatever else there is.
    /// </summary>
    private void Ponder(int i, Giant giant)
    {
        if (TypeOf(i).Ability is { Use: AbilityUse.Burst } && Auto[i] && Tick >= AbilityReady[i] && WantsMight(i)) UseAbility(i);
        bool free = Order[i] == OrderKind.AttackMove || Order[i] == OrderKind.None && Stances[i] is Stance.Guard or Stance.Aggressive;
        int old = giant.Prey;
        giant.Prey = 0;
        if (!free) return;
        int best = -1;
        long nearest = long.MaxValue;
        foreach (int enemy in InSight(Team[i]))
        {
            if (!Alive[enemy] || IsFalling(enemy)) continue;
            bool giants = IsGiant(enemy);
            if (!giants && (!CanBreak(giant, TypeOf(i), i) || Order[i] == OrderKind.None || Kind[enemy] != Mover.Fixed || TypeOf(enemy).IsOfPlace)) continue;
            long far = Numbers.Sqrt(DistanceBetween(i, enemy));
            if (far > (giants ? Order[i] == OrderKind.None ? 120_000 : 160_000 : RangeOf(i))) continue;
            if (giants) far /= 3;
            if (IdOf(enemy) + 1 == old) far = far * 3 / 4; // it does not change its mind all the time
            if (far < nearest) (nearest, best) = (far, enemy);
        }
        // A building near it is shot at: it goes to whoever does that, as the others do (World.Answer.cs), and no further.
        if (best < 0 && Order[i] == OrderKind.None && !HasStanding(i) && Has(i, Wit.HelpsFar) && CanBreak(giant, TypeOf(i), i)) best = Calls(i).Enemy;
        if (best < 0) return;
        giant.Prey = IdOf(best) + 1;
        if (!IsMoving(i) && Order[i] == OrderKind.None) { _guard[i] = -1; _path[i].Clear(); _next[i] = 0; _path[i].Add(new PathFinder.Stop(CellOf(i), 0)); }
    }

    /// <summary>Whether it has a weapon left that works now. Without one it stands before nothing: it walks on and crushes what is in its way.</summary>
    private bool CanBreak(Giant giant, UnitType type, int i) => MainFires(i) || GiantPlan.Of(type) is var plan && (plan.SideGun != "" && giant.Has(GiantPart.Side) || plan.BackGun != "" && giant.Has(GiantPart.Back));

    /// <summary>It is near enough to what it breaks, so it stands.</summary>
    private bool StandsToFight(int i, Giant giant)
    {
        int prey = Order[i] == OrderKind.Attack ? _target[i] : Prey(giant);
        if (prey < 0 || !Alive[prey] || !CanBreak(giant, TypeOf(i), i) || Order[i] is not (OrderKind.Attack or OrderKind.AttackMove or OrderKind.None)) return false;
        int close = IsCold(i) || !giant.Has(GiantPart.Main) ? Math.Min(GiantPlan.Of(TypeOf(i)).Close, 15_000) : GiantPlan.Of(TypeOf(i)).Close;
        return FarFrom(prey, X[i], Y[i], close) < close && (Order[i] != OrderKind.Attack || Shows(i, prey));
    }

    /// <summary>Whether its great weapon works.</summary>
    private bool MainFires(int i) => GiantOf(i) is var giant && giant.Has(GiantPart.Main) && !IsCold(i) && Tick >= giant.WakesAt && !giant.Falls;

    /// <summary>The hammer and the drones fire beside the great weapon, each at what it hurts most.</summary>
    private void UseSides(int i, Giant giant)
    {
        if (Stances[i] == Stance.HoldFire || Tick < _blindUntil[i]) return;
        GiantPlan plan = GiantPlan.Of(TypeOf(i));
        if (plan.SideGun != "" && giant.Has(GiantPart.Side) && Tick >= giant.SideAt && Best(plan.SideGun) is (>= 0, _) and var (victim, gun))
        {
            giant.SideAt = Tick + gun.Reload;
            // From the walls that are nearest to it.
            long dx = X[victim] - X[i], dy = Y[victim] - Y[i], far = Math.Max(1, Numbers.Sqrt(dx * dx + dy * dy)), reach = Math.Min(far, TypeOf(i).Radius + gun.Range);
            (giant.AtX, giant.AtY, giant.Struck) = (X[i] + (int)(dx * reach / far), Y[i] + (int)(dy * reach / far), Tick);
            Note(EventKind.GiantStrikes, i, victim);
            Shots.Add(new Shot(gun.Index, IdOf(i), Team[i], PowerOf(i), victim, IdOf(victim), X[i], Y[i], giant.AtX, giant.AtY, Tick, Tick + 12, true));
        }
        if (plan.BackGun != "" && giant.Has(GiantPart.Back) && Tick >= giant.BackAt && Best(plan.BackGun) is (>= 0, _) and var (prey, drones))
        {
            giant.BackAt = Tick + drones.Reload;
            Note(EventKind.Hatched, i, prey);
            int time = drones.FlightTicks(Numbers.Sqrt(DistanceBetween(i, prey)));
            for (int n = 0; n < drones.Volley; n++) Shots.Add(new Shot(drones.Index, IdOf(i), Team[i], PowerOf(i), prey, IdOf(prey), X[i], Y[i], X[prey], Y[prey], Tick + n * drones.Spacing, Tick + n * drones.Spacing + time, !_moved[prey] || _random.Next(100) < drones.HitChance));
        }

        (int, Weapon) Best(string id)
        {
            Weapon gun = Array.Find(Types.Weapons, w => w.Id == id)!;
            int best = -1;
            long most = 0;
            foreach (int enemy in InSight(Team[i]))
            {
                if (!Alive[enemy] || IsFalling(enemy) || !CanBeHitBy(enemy, gun)) continue;
                long harm = Types.Harm(gun, Body(enemy)) * (long)gun.Volley;
                int reach = gun.Range + (gun.Edge ? TypeOf(i).Radius : 0);
                if (harm == 0 || (gun.Edge ? FarFrom(enemy, X[i], Y[i], reach) >= reach : DistanceBetween(i, enemy) > (long)reach * reach)) continue;
                long worth = Math.Min(Health[enemy], harm) * TypeOf(enemy).Cost / TypeOf(enemy).Health * gun.Prefers[(int)Types[Body(enemy)].Armour] * (IsGiant(enemy) ? 3 : 1);
                if (worth > most) (most, best) = (worth, enemy);
            }
            return (best, gun);
        }
    }

    // ---- Its might ----

    private bool WantsMight(int i)
    {
        Ability ability = TypeOf(i).Ability;
        if (ability.Effect == Effect.Eruption) return !IsCold(i) && GiantOf(i).Has(GiantPart.Back) && RichestPlace(i, ability).Worth >= 2500;
        int armed = 0;
        foreach (int enemy in InSight(Team[i])) if (Alive[enemy] && TypeOf(enemy).Damage > 0 && ReachOf(enemy, i) > 0 && DistanceBetween(i, enemy) < Square(ability.Radius)) armed += TypeOf(enemy).Cost;
        return armed >= 3000;
    }

    /// <summary>Whether it can use its might now: the eruption needs chimneys and a fire.</summary>
    private bool HasMight(int i) => !IsHelpless(i) && (TypeOf(i).Ability.Effect == Effect.Eruption ? !IsCold(i) && GiantOf(i).Has(GiantPart.Back) : GiantOf(i).Has(GiantPart.Main));

    /// <summary>Where the rocks do most: around the enemy who has most beside him.</summary>
    private (int X, int Y, long Worth) RichestPlace(int i, Ability ability)
    {
        (int x, int y, long most) = (X[i] + FaceX[i] * 45, Y[i] + FaceY[i] * 45, 0);
        List<int> sees = InSight(Team[i]);
        foreach (int middle in sees)
        {
            if (!Alive[middle] || IsUp(middle) || IsFalling(middle) || DistanceBetween(i, middle) is var far && (far > Square(ability.Reach) || far < Square(12_000))) continue;
            long worth = 0;
            foreach (int beside in sees) if (Alive[beside] && !IsUp(beside) && !IsFalling(beside) && DistanceBetween(middle, beside) < Square(ability.Radius)) worth += TypeOf(beside).Cost;
            if (worth > most) (x, y, most) = (X[middle], Y[middle], worth);
        }
        return (x, y, most);
    }

    private void BeginMight(int i)
    {
        Giant giant = GiantOf(i);
        if (TypeOf(i).Ability.Effect == Effect.Eruption) (giant.AtX, giant.AtY, _) = RichestPlace(i, TypeOf(i).Ability);
    }

    /// <summary>The Great Light takes everybody his aim. The Eruption throws a rock every few ticks.</summary>
    private void RunMight(int i, Giant giant)
    {
        Ability ability = TypeOf(i).Ability;
        int left = _boostUntil[i] - Tick;
        if (ability.Effect == Effect.GreatLight && left % GiantEvery == 0)
        {
            for (int other = 0; other < Count; other++)
            {
                if (!Alive[other] || Team[other] == Team[i] || TypeOf(other).Damage == 0 || IsGiant(other) || DistanceBetween(i, other) > Square(ability.Radius)) continue;
                Blind(other, GiantEvery + 2);
                if (Views.Count > 0) Views[Team[i]].Expose(other);
            }
        }
        if (ability.Effect == Effect.Eruption && HasMight(i) && left % (ability.Lasts / ability.Amount) == 0)
        {
            Weapon rock = Array.Find(Types.Weapons, w => w.Id == "eruption-rock")!;
            int way = Turned(i, _random.Next(16)), far = _random.Next(ability.Radius / 1000);
            int x = InMap(giant.AtX + WayX[way] * far, Map.Wide), y = InMap(giant.AtY + WayY[way] * far, Map.High);
            long dx = x - X[i], dy = y - Y[i];
            Shots.Add(new Shot(rock.Index, IdOf(i), Team[i], PowerOf(i), -1, -1, X[i] - FaceX[i] * 7, Y[i] - FaceY[i] * 7, x, y, Tick, Tick + Math.Max(30, rock.FlightTicks(Numbers.Sqrt(dx * dx + dy * dy))), true));
            if (KeepEvents) Events.Add(new Event(EventKind.GroundShot, i, rock.Index, x, y));
        }
    }

    // Only in a match with a giant, so that all others keep their number.
    private void AddGiants(ref Hash hash)
    {
        foreach (Giant giant in Giants)
        {
            hash.Add((long)giant.Unit << 32 | (uint)giant.WakesAt);
            hash.Add((long)giant.FellAt << 32 | (uint)(giant.LostLeg + 1));
            hash.Add((long)giant.FallX << 32 | (uint)giant.FallY);
            hash.Add(giant.FelledBy);
            foreach (int part in giant.Parts) hash.Add(part);
            hash.Add((long)giant.Shield << 32 | (uint)giant.ShieldHit);
            for (int n = 0; n < 6; n++) { hash.Add((long)giant.FootX[n] << 32 | (uint)giant.FootY[n]); hash.Add((long)giant.FromX[n] << 32 | (uint)giant.FromY[n]); hash.Add(giant.Lifted[n]); }
            hash.Add((long)giant.Turn << 32 | (uint)giant.NextStep);
            hash.Add((long)giant.SideAt << 32 | (uint)giant.BackAt);
            hash.Add((long)giant.AtX << 32 | (uint)giant.AtY);
            hash.Add((long)giant.Struck << 32 | (uint)giant.Prey);
        }
        foreach (GiantWreck wreck in GiantWrecks) { hash.Add((long)wreck.X << 32 | (uint)wreck.Y); hash.Add((long)wreck.FallX << 32 | (uint)wreck.FallY); hash.Add((long)wreck.Tick << 32 | (uint)(wreck.Type << 8 | wreck.Left)); hash.Add((long)wreck.FaceX << 32 | (uint)wreck.FaceY); hash.Add((long)wreck.Player << 32 | (uint)(wreck.LostLeg + 1)); }
    }
}
