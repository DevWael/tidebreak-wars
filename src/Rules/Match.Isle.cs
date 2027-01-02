namespace TidebreakWars.Rules;

/// <summary>Somebody who came from the walking island: whom he goes for, and where and when he last got on.</summary>
public record struct IsleRaider(int Id, int Goal, int AtX, int AtY, int Since);

// A match against the walking island (docs/walking-island.md): all players on one side, and the last player of the set-up owns the island and has nothing else.
//
// It lives by the sea. When the water rises it stands up and walks as far as this tide carries it, and when the water leaves it kneels on the flats, so that
// soldiers and tanks can go up. It is won when its heart is out, and lost when nobody has a base any more.
public sealed partial class Match
{
    private const int LooksFor = 260_000;           // mm: so far its guns reach
    private const int SalvoShows = 4 * Tide.TicksPerSecond, LineShows = 5 * Tide.TicksPerSecond; // from the ring on the ground to the hit
    private const int SalvoReach = 15_000, LineReach = 9_000, LineLong = 130_000, LineFrom = 100_000;
    private const int LineEvery = 34 * Tide.TicksPerSecond;
    private const int KeepsAway = 310_000;          // mm: it never kneels where its guns would reach the heart of a base
    private const int FootPause = 84; // ticks from one group of legs to the next
    private const int FootCrushes = 13_000;         // mm
    private const int IsleRest = 30 * Tide.TicksPerSecond; // whoever of its crews gets nowhere for so long goes for another building, and after twice as long he is gone
    private const int MostOfIsle = 150;             // so many of its crews are there at once
    private const int RisesAfter = 38 * Tide.TicksPerSecond; // from the moment when the sea begins to rise

    public Isle? Isle => World.Isle;
    public readonly List<IsleRaider> IsleCrews = [];
    private int _isleWave, _isleNext;               // how often it has sent somebody, and when it does so again
    private int _isleSend, _isleAir;                // brine-fire that its yard and its hangar still have to spend on this wave

    private void StartIsle()
    {
        if (!HasBases || Players.Length < 2 || Setup.Players[Raider].Side == Setup.Players[0].Side || Setup.Players.SkipLast(1).Any(p => p.Side != Setup.Players[0].Side))
            throw new ArgumentException("The walking island is one side with bases against the last player, who owns the island", nameof(Setup));
        var isle = new Isle { Player = (byte)Raider, Level = IsleLevel.Of(Setup.Players[Raider].Computer ?? BotLevel.Medium), Defenders = Players.Length - 1 };
        World.Isle = isle;
        if (MissionPlan?.Isle is { } plan)
        {
            isle.Level = isle.Level with { Money = isle.Level.Money * plan.Money.At(MissionLevel) / 100, Harm = isle.Level.Harm * plan.Harm.At(MissionLevel) / 100 };
            (isle.X, isle.Y) = (MissionPlan.Places[plan.At][0] * 1000, MissionPlan.Places[plan.At][1] * 1000);
        }
        else (isle.X, isle.Y) = Berth();
        (isle.FaceX, isle.FaceY) = Towards(isle.X, isle.Y, MiddleOfBases());
        for (int n = 0; n < IslePlan.Parts.Length; n++)
        {
            int i = World.Add(World.Types.Find(IslePlan.Parts[n].Type), (byte)Raider, Map.CellAt(isle.X, isle.Y), quietly: true);
            isle.Parts[n] = World.IdOf(i);
            World.Auto[i] = true;
        }
        for (int n = 0; n < 6; n++) (isle.FootX[n], isle.FootY[n]) = (isle.FromX[n], isle.FromY[n]) = isle.Place(IslePlan.Feet[n].Side, IslePlan.Feet[n].Ahead);
        for (int n = 0; n < isle.Loaded.Length; n++) isle.Loaded[n] = n * 3 * Tide.TicksPerSecond;
        (isle.GoalX, isle.GoalY) = (isle.X, isle.Y);
        CarryParts(isle);
    }

    private (int X, int Y) MiddleOfBases()
    {
        long x = 0, y = 0;
        int count = 0;
        for (int p = 0; p < Raider; p++) { int home = Map.Home(World.StartOf(p), Mover.Land); x += Map.CentreX(home); y += Map.CentreY(home); count++; }
        return ((int)(x / count), (int)(y / count));
    }

    private static (int X, int Y) Towards(int x, int y, (int X, int Y) to)
    {
        long dx = to.X - x, dy = to.Y - y;
        int far = Numbers.Sqrt(dx * dx + dy * dy);
        return far == 0 ? (0, 1000) : ((int)(dx * 1000 / far), (int)(dy * 1000 / far));
    }

    /// <summary>Where it sleeps: in water that never leaves, with room around it, as far from all bases as there is, and near the middle line between them.</summary>
    private (int X, int Y) Berth()
    {
        const int step = 16_000, room = 165_000;
        (int bx, int by) = MiddleOfBases();
        (int X, int Y) best = (bx, by);
        long most = long.MinValue;
        for (int y = room; y < Map.High * Map.CellSize - room; y += step)
            for (int x = room; x < Map.Wide * Map.CellSize - room; x += step)
            {
                bool deep = true;
                for (int n = 0; n < 16 && deep; n++) deep = Map.NeverCloses(Mover.Ship, Map.CellAt(x + World.WayX[n] * (IslePlan.Wide / 1000), y + World.WayY[n] * (IslePlan.Wide / 1000)));
                if (!deep) continue;
                long worth = 0, least = long.MaxValue, far = 0;
                for (int p = 0; p < Raider; p++)
                {
                    int home = Map.Home(World.StartOf(p), Mover.Land);
                    long away = Numbers.Sqrt(Square(x - Map.CentreX(home)) + Square(y - Map.CentreY(home))) / 1000;
                    (least, far) = (Math.Min(least, away), Math.Max(far, away));
                }
                worth = Math.Min(least, 950) * 3 - far;
                if (worth > most) (most, best) = (worth, (x, y));
            }
        return best;
    }

    private static long Square(long a) => a * a;

    // ---- What it does ----

    private void RunIsle()
    {
        if (World.Isle is not { } isle) return;
        int tick = World.Tick;
        if (isle.FellAt != 0)
        {
            if (tick - isle.FellAt == IslePlan.DropsAfter && !isle.Walled) foreach (int i in World.Below(byte.MaxValue, (x, y) => IslePlan.Oval(isle.Local(x, y).Side, isle.Local(x, y).Ahead) < 1010)) World.Harm(i, 10_000_000, isle.Player);
            if (tick - isle.FellAt == IslePlan.DropsAfter) CrushWalls(isle);
            if (tick - isle.FellAt >= IslePlan.FallsFor && Winner < 0) Winner = Setup.Players[0].Side;
            return;
        }
        CountParts(isle);
        if (isle.FellAt != 0) return;
        switch (isle.State)
        {
            case IsleState.Sleeps:
                if (Phase == TidePhase.Rising) Enter(isle, IsleState.Rises);
                break;
            case IsleState.Rises:
                if (tick - isle.Since == IslePlan.RisesFor / 5) LetGo(isle);
                if (tick - isle.Since >= IslePlan.RisesFor) { Enter(isle, IsleState.Walks); FindWay(isle); }
                break;
            case IsleState.Walks:
                WalkOn(isle);
                break;
            case IsleState.Stands:
                // The water is gone: it kneels.
                if (isle.Act == 3) { Enter(isle, IsleState.Walks); FindWay(isle); }
                else if (Map.Clock.TicksUntil(TidePhase.Ebb, tick) <= 6 * Tide.TicksPerSecond) Enter(isle, IsleState.Kneels);
                break;
            case IsleState.Kneels:
                if (tick - isle.Since == IslePlan.KneelsFor * 3 / 4) Settle(isle);
                if (tick - isle.Since >= IslePlan.KneelsFor) Enter(isle, IsleState.Sits);
                break;
            case IsleState.Sits:
                if (isle.Rests) break;
                bool sea = Phase == TidePhase.Rising && Map.Clock.TicksToNextPhase(tick) < (Tide.FloodAt - Tide.RisingAt - RisesAfter) * Map.Clock.Slower || Phase == TidePhase.Flood;
                // Who has just opened its heart stands on it: he has a moment for it, and then to get off.
                if (sea || isle.Act == 3 && tick - Math.Max(isle.Turned, isle.Since) >= HeartBeats) Enter(isle, IsleState.Shakes);
                break;
            case IsleState.Shakes:
                if (tick - isle.Since >= IslePlan.ShakesFor) Enter(isle, IsleState.Rises);
                break;
            case IsleState.Tramples:
                Trample(isle);
                break;
        }
        if (isle.State is IsleState.Kneels or IsleState.Shakes || isle.State == IsleState.Stands && Map.Clock.TicksUntil(TidePhase.Ebb, tick) < 16 * Tide.TicksPerSecond) KeepClear(isle);
        SetFeet(isle);
        CarryParts(isle);
        if (isle.Rests) { isle.Marks.Clear(); if (tick % LookEvery == 0) TakeCrewsIn(); return; }
        Shoot(isle);
        StepAside(isle);
        SendCrews(isle);
        if (tick % LookEvery == 0) LeadCrews(isle);
    }

    /// <summary>Ticks until it kneels or stands up again, or -1: it comes and stops no more.</summary>
    public int IsleNext()
    {
        if (World.Isle is not { FellAt: 0, Act: < 3, Rests: false } isle || isle.State == IsleState.Tramples || isle.Ashore && isle.State == IsleState.Walks) return -1;
        int tick = World.Tick, up = (int)(Map.Clock.TicksUntil(TidePhase.Rising, tick) is var left && Phase == TidePhase.Rising ? 0 : left) + RisesAfter;
        return isle.State switch
        {
            IsleState.Sleeps => Map.Clock.TicksUntil(TidePhase.Rising, tick),
            IsleState.Sits => Phase == TidePhase.Rising ? Math.Max(0, Map.Clock.TicksToNextPhase(tick) - (Tide.FloodAt - Tide.RisingAt - RisesAfter) * Map.Clock.Slower) : Phase == TidePhase.Flood ? 0 : up,
            IsleState.Shakes or IsleState.Rises => 0,
            _ => Math.Max(0, Map.Clock.TicksUntil(TidePhase.Ebb, tick) - 6 * Tide.TicksPerSecond),
        };
    }

    private TidePhase Phase => Map.Clock.Phase(World.Tick);

    private void Enter(Isle isle, IsleState state)
    {
        (isle.State, isle.Since) = (state, World.Tick);
        if (state == IsleState.Walks && isle.WalkedAt == 0) isle.WalkedAt = World.Tick;
        Tell(EventKind.IsleTurns, (int)state, isle.Act, isle.X, isle.Y);
        if (state is IsleState.Rises or IsleState.Walks or IsleState.Sits) StartWave(isle, state);
    }

    /// <summary>Which parts are lost. A third of them, and its rock breaks off. Two thirds, or when it comes ashore, and its heart lies open.</summary>
    private void CountParts(Isle isle)
    {
        for (int n = 0; n < isle.Parts.Length; n++)
        {
            if (isle.Lost[n] != 0 || World.SlotOf(isle.Parts[n]) >= 0) continue;
            isle.Lost[n] = Math.Max(1, World.Tick);
            (int x, int y) = (isle.LostX[n], isle.LostY[n]) = PlaceOfPart(isle, n);
            Tell(EventKind.IslePartGone, n, isle.Gone, x, y);
            if (n != IslePlan.Heart) continue;
            isle.FellAt = World.Tick;
            isle.Marks.Clear();
            Tell(EventKind.IsleFalls, -1, 0, isle.X, isle.Y);
            // What is left of it shoots no more, and who came from it has nobody any more who leads him.
            foreach (int part in isle.Parts) if (World.SlotOf(part) is >= 0 and var i) World.TakeAway(i);
            foreach (IsleRaider crew in IsleCrews) if (World.SlotOf(crew.Id) is >= 0 and var i) { World.Give(new Command(isle.Player, OrderKind.SetStance, (int)Stance.HoldFire, -1, [crew.Id])); World.Give(new Command(isle.Player, OrderKind.Move, World.CellOf(i), -1, [crew.Id])); }
            return;
        }
        int act = isle.Gone >= IslePlan.Opens || isle.Ashore && isle.State is IsleState.Walks or IsleState.Tramples && Map.NeverCloses(Mover.Land, Map.CellAt(isle.X, isle.Y)) ? 3 : isle.Gone >= IslePlan.Breaks ? 2 : 1;
        if (act <= isle.Act || Mission != null) return; // the island of a story keeps its village
        (isle.Act, isle.Turned) = (act, World.Tick);
        if (isle.BrokeAt == 0) (isle.BrokeAt, isle.BrokeX, isle.BrokeY, isle.BrokeFaceX, isle.BrokeFaceY, isle.BrokeLift) = (World.Tick, isle.X, isle.Y, isle.FaceX, isle.FaceY, isle.Lift(World.Tick));
        Tell(EventKind.IsleTurns, -1, act, isle.X, isle.Y);
    }

    /// <summary>For pictures and tests: one of its parts is gone.</summary>
    public void LosePart(int part)
    {
        if (World.Isle is not { } isle || World.SlotOf(isle.Parts[part]) is not (>= 0 and var i)) return;
        if (part == IslePlan.Heart) isle.Act = 3;
        World.Remove(i, EventKind.Destroyed);
    }

    // ---- Its way ----

    private int SpeedOf(Isle isle)
    {
        int speed = isle.Level.Speed * (100 - 10 * isle.LegsGone) / 100;
        if (World.Tick >= 3 * Tide.Cycle + Tide.RisingAt) speed = speed * 3 / 2; // from the fourth high water on: a long match comes to its end
        return isle.Act == 3 ? speed * 160 / 100 : isle.Act == 2 ? speed * 112 / 100 : speed;
    }

    /// <summary>The nearest building that makes something, of whoever is nearest, or a vehicle that can become a base: there it goes. -1: nobody has any.</summary>
    private int PreyOf(Isle isle)
    {
        int best = -1;
        long least = long.MaxValue;
        for (int i = 0; i < World.Count; i++)
        {
            if (!World.Alive[i] || World.Player[i] >= Raider || !TypeAt(i).KeepsAlive || World.IsAboard(i)) continue;
            long far = Square(World.X[i] - isle.X) + Square(World.Y[i] - isle.Y);
            if (!TypeAt(i).IsBuilding) far *= 9;
            if (far < least) (least, best) = (far, i);
        }
        return best;
    }

    /// <summary>How far this tide carries it, and the last place on the way where it can kneel. Is there none any more, it goes on to the base and stays awake.</summary>
    private void FindWay(Isle isle)
    {
        int prey = PreyOf(isle);
        if (prey < 0) return;
        (isle.GoalX, isle.GoalY) = (World.X[prey], World.Y[prey]);
        if (isle.Act == 3 || isle.Ashore) { isle.Ashore = true; return; }
        long dx = isle.GoalX - isle.X, dy = isle.GoalY - isle.Y, all = Numbers.Sqrt(dx * dx + dy * dy), reach = (long)SpeedOf(isle) * Math.Max(0, Map.Clock.TicksUntil(TidePhase.Ebb, World.Tick) - 12 * Tide.TicksPerSecond);
        const int step = 8_000, least = 60_000;
        for (long far = Math.Min(all - KeepsAway, reach); far >= least; far -= step)
        {
            int x = isle.X + (int)(dx * far / all), y = isle.Y + (int)(dy * far / all);
            if (!CanKneel(x, y)) continue;
            (isle.GoalX, isle.GoalY) = (x, y);
            return;
        }
        // The tide is too short for the next flats: it goes as far as it gets, and stands there in the water until the next one.
        if (reach < all && !CanKneel(isle.X, isle.Y)) { (isle.GoalX, isle.GoalY) = (isle.X + (int)(dx * reach / all), isle.Y + (int)(dy * reach / all)); return; }
        if (Mission != null) (isle.GoalX, isle.GoalY) = (isle.X, isle.Y); // the story needs it on the flats: it only turns round there
        else isle.Ashore = true;
    }

    /// <summary>Flats all around: dry at low water, so that one can get there, and sea at high water, so that it can go on.</summary>
    private bool CanKneel(int x, int y)
    {
        int good = 0, all = 0;
        for (int dy = -120_000; dy <= 120_000; dy += 12_000)
            for (int dx = -132_000; dx <= 132_000; dx += 12_000)
            {
                int cx = x + dx, cy = y + dy;
                if (cx < 0 || cy < 0 || cx >= Map.Wide * Map.CellSize || cy >= Map.High * Map.CellSize) return false;
                all++;
                if (Map.IsTidal(Map.CellAt(cx, cy))) good++;
            }
        return good * 100 >= all * 82;
    }

    private void WalkOn(Isle isle)
    {
        if (isle.Ashore && World.Tick % Tide.TicksPerSecond == 0 && PreyOf(isle) is >= 0 and var prey) (isle.GoalX, isle.GoalY) = (World.X[prey], World.Y[prey]);
        long dx = isle.GoalX - isle.X, dy = isle.GoalY - isle.Y, far = Numbers.Sqrt(dx * dx + dy * dy);
        int speed = SpeedOf(isle);
        if (far <= (isle.Ashore ? 45_000 : speed)) { Enter(isle, isle.Ashore ? IsleState.Tramples : IsleState.Stands); return; }
        Face(isle, (int)(dx * 1000 / far), (int)(dy * 1000 / far));
        // It leans into its first and last steps.
        int pace = (int)Math.Min(speed, speed * Math.Min((World.Tick - isle.Since + 10) * 10L, isle.Ashore ? 1000 : Math.Min(1000, 150 + far / 20)) / 1000);
        (isle.X, isle.Y) = (isle.X + (int)(dx * pace / far), isle.Y + (int)(dy * pace / far));
    }

    /// <summary>It turns slowly: a quarter of a turn takes 25 seconds.</summary>
    private static void Face(Isle isle, int x, int y)
    {
        long side = (long)isle.FaceX * y - (long)isle.FaceY * x, front = (long)isle.FaceX * x + (long)isle.FaceY * y;
        const int turn = 3;
        if (front > 0 && Math.Abs(side) <= turn * 1000L) { (isle.FaceX, isle.FaceY) = (x, y); return; }
        int way = side >= 0 ? 1 : -1, fx = isle.FaceX * 1000 - way * isle.FaceY * turn, fy = isle.FaceY * 1000 + way * isle.FaceX * turn, long_ = Math.Max(1, Numbers.Sqrt((long)fx * fx + (long)fy * fy));
        (isle.FaceX, isle.FaceY) = ((int)(fx * 1000L / long_), (int)(fy * 1000L / long_));
    }

    /// <summary>It stands over what it has come for and stamps on it, until nothing is left there.</summary>
    private void Trample(Isle isle)
    {
        if (World.Tick % 50 != 0 || World.Tick < isle.StompAt) return;
        int prey = PreyOf(isle);
        if (prey < 0) return;
        (isle.GoalX, isle.GoalY) = (World.X[prey], World.Y[prey]);
        if (Square(isle.GoalX - isle.X) + Square(isle.GoalY - isle.Y) > 95_000L * 95_000) { Enter(isle, IsleState.Walks); return; }
        isle.StompAt = World.Tick + 50;
        World.Pound(isle.GoalX, isle.GoalY, 16_000, 100_000, 100, isle.Player);
        Tell(EventKind.IsleStep, -1, 0, isle.GoalX, isle.GoalY);
    }

    // ---- Its feet and what it carries ----

    private void SetFeet(Isle isle)
    {
        int tick = World.Tick, pause = isle.Act == 3 ? FootPause * 2 / 3 : FootPause, lift = IslePlan.LiftFor(isle.Act);
        for (int n = 0; n < 6; n++)
            if (isle.Lifted[n] > 0 && tick - isle.Lifted[n] >= lift)
            {
                isle.Lifted[n] = 0;
                Tell(EventKind.IsleStep, n, 0, isle.FootX[n], isle.FootY[n]);
                if (isle.Has(IslePlan.FirstLeg + n)) World.Pound(isle.FootX[n], isle.FootY[n], FootCrushes, 300_000, 60, isle.Player);
            }
        if (tick < isle.NextStep || isle.State is not (IsleState.Walks or IsleState.Stands or IsleState.Tramples)) return;
        bool lifts = false;
        int ahead = isle.State == IsleState.Walks ? SpeedOf(isle) * (lift + pause) : 0;
        foreach (int n in IslePlan.Groups[isle.Turn])
        {
            // It comes down where the leg will be in the middle of the time that it stands there.
            (int x, int y) = isle.Place(IslePlan.Feet[n].Side, IslePlan.Feet[n].Ahead + ahead);
            if (Square(x - isle.FootX[n]) + Square(y - isle.FootY[n]) < 3500L * 3500) continue;
            (isle.FromX[n], isle.FromY[n], isle.FootX[n], isle.FootY[n], isle.Lifted[n]) = (isle.FootX[n], isle.FootY[n], x, y, tick);
            lifts = true;
        }
        isle.Turn ^= 1;
        if (lifts) isle.NextStep = tick + pause;
    }

    /// <summary>Where a part is. A leg is between its joint and its foot.</summary>
    public static (int X, int Y) PlaceOfPart(Isle isle, int part)
    {
        if (part is < IslePlan.FirstLeg or IslePlan.Heart) return isle.Place(IslePlan.Parts[part].Side, IslePlan.Parts[part].Ahead);
        int n = part - IslePlan.FirstLeg;
        (int hx, int hy) = isle.Place(IslePlan.Hips[n].Side, IslePlan.Hips[n].Ahead);
        return ((hx + isle.FootX[n]) / 2, (hy + isle.FootY[n]) / 2);
    }

    private void CarryParts(Isle isle)
    {
        for (int n = 0; n < isle.Parts.Length; n++)
        {
            if (World.SlotOf(isle.Parts[n]) is not (>= 0 and var i)) continue;
            (int x, int y) = PlaceOfPart(isle, n);
            World.Carry(i, x, y, isle.FaceX, isle.FaceY);
            if (n == 7 && isle.State is not (IsleState.Walks or IsleState.Stands)) World.Drain(i);
        }
    }

    // ---- It kneels, and stands up again ----

    private const int HeartBeats = 12 * Tide.TicksPerSecond;
    private const int UnderIt = 1100;               // of its oval, in 1/1000

    private static bool IsUnder(Isle isle, int x, int y)
    {
        (int side, int ahead) = isle.Local(x, y);
        return Math.Abs(side) < 170_000 && Math.Abs(ahead) < 130_000 && (IslePlan.Oval(side, ahead) < UnderIt || IslePlan.OnRamp(side, ahead, out _) >= 0);
    }

    /// <summary>It is about to kneel: who has nothing to do goes away from below it.</summary>
    private void KeepClear(Isle isle)
    {
        if (World.Tick % 10 != 0) return;
        foreach (int i in World.Below(Setup.Players[isle.Player].Side, (x, y) => IsUnder(isle, x, y)))
        {
            if (TypeAt(i).IsBuilding || IsHauling(i)) continue;
            int Danger(int x, int y) { (int side, int ahead) = isle.Local(x, y); return IslePlan.OnRamp(side, ahead, out _) >= 0 ? -1 : (IslePlan.Oval(side, ahead) - UnderIt) * 80; }
            if (Setup.Players[World.Player[i]].Computer == null) { if (World.MayStepOut(i) && WayOut(i, Danger, 3000) is >= 0 and var way) World.StepOut(i, way, World.Tick + 20 * Tide.TicksPerSecond); }
            else if (!World.IsMoving(i) && WayOut(i, Danger, 3000) is >= 0 and var away) World.Give(new Command(World.Player[i], OrderKind.Move, away, -1, [World.IdOf(i)]));
        }
    }

    /// <summary>It sits down. What lay below it is gone, and the ground closes where its cliffs are.</summary>
    private void Settle(Isle isle)
    {
        byte side = Setup.Players[isle.Player].Side;
        if (!CanKneel(isle.X, isle.Y)) return;      // it only stands lower, in the water
        foreach (int i in World.Below(side, (x, y) => IslePlan.Oval(isle.Local(x, y).Side, isle.Local(x, y).Ahead) < 1010)) World.Harm(i, 10_000_000, isle.Player);
        CrushWalls(isle);
        FindWalls(isle);
        Map.Wall(isle.Walls, true);
        Map.OnIsle = new(isle.X, isle.Y, isle.FaceX, isle.FaceY);
        for (int i = 0; i < World.Count; i++) if (World.Alive[i] && World.Kind[i] is not (Mover.Fixed or Mover.Air) && !World.OfIsle(i) && Map.IsBlocked(World.CellOf(i))) World.MakeRoom(i);
    }

    // Walls are no units: without this a line across the flats stood on inside its rock, and stopped whoever went up on it.
    private void CrushWalls(Isle isle) => World.LoseWalls((x, y) => IslePlan.HeightAt(isle.Local(x, y).Side, isle.Local(x, y).Ahead) >= 0);

    private void FindWalls(Isle isle)
    {
        int x0 = Math.Max(1, (isle.X - 172_000) / Map.CellSize), x1 = Math.Min(Map.Wide - 2, (isle.X + 172_000) / Map.CellSize), y0 = Math.Max(1, (isle.Y - 172_000) / Map.CellSize), y1 = Math.Min(Map.High - 2, (isle.Y + 172_000) / Map.CellSize);
        for (int y = y0; y <= y1; y++)
            for (int x = x0; x <= x1; x++)
            {
                int cell = y * Map.Width + x;
                (int side, int ahead) = isle.Local(Map.CentreX(cell), Map.CentreY(cell));
                if (IslePlan.IsWall(side, ahead) && !Map.IsBlocked(cell)) isle.Walls.Add(cell);
            }
    }

    /// <summary>It stands up. Who is still on it falls: machines are lost, and soldiers swim.</summary>
    private void LetGo(Isle isle)
    {
        if (!isle.Walled) return;
        foreach (int i in World.Below(Setup.Players[isle.Player].Side, (x, y) => IslePlan.HeightAt(isle.Local(x, y).Side, isle.Local(x, y).Ahead) > 3000))
            if (World.Kind[i] != Mover.Foot) World.Harm(i, 10_000_000, isle.Player); else World.Harm(i, TypeAt(i).Health * 40L, isle.Player);
        CrushWalls(isle);                           // and what somebody has built on it goes with it
        Map.Wall(isle.Walls, false);
        Map.OnIsle = null;
        isle.Walls.Clear();
    }

    // ---- Its weapons ----

    private void Shoot(Isle isle)
    {
        int tick = World.Tick;
        for (int n = isle.Marks.Count - 1; n >= 0; n--)
        {
            IsleMark mark = isle.Marks[n];
            if (tick < mark.At) continue;
            isle.Marks.RemoveAt(n);
            Tell(EventKind.IsleHits, mark.Part, mark.IsLine ? 1 : 0, mark.X, mark.Y);
            if (!mark.IsLine) World.Pound(mark.X, mark.Y, mark.Reach, 30_000L * isle.Level.Harm / 100, 60, isle.Player);
            else
                for (int k = 0; k <= 10; k++) World.Pound(mark.X + (mark.ToX - mark.X) * k / 10, mark.Y + (mark.ToY - mark.Y) * k / 10, mark.Reach, 22_000L * isle.Level.Harm / 100, 45, isle.Player);
        }
        if (isle.State is IsleState.Sleeps or IsleState.Rises or IsleState.Shakes) return;
        if (tick % 10 == 0)
            for (int n = 0; n < 5; n++)
            {
                if (!isle.Has(n) || tick < isle.Loaded[n]) continue;
                (int x, int y) from = PlaceOfPart(isle, n);
                if (Target(from.x, from.y, 45_000) is not (>= 0 and var victim)) continue;
                isle.Loaded[n] = tick + isle.Level.Guns * (isle.IsDown ? 24 : isle.Act == 1 ? 10 : 7) / 10 + World.Random(40); // who comes up to it has the crews and the guns near to him, so fewer shells fall there
                // Three shells close to each other.
                for (int k = 0; k < 3; k++)
                {
                    int way = World.Random(16), off = k == 0 ? 0 : 9000 + World.Random(9000);
                    int x = Math.Clamp(World.X[victim] + World.WayX[way] * off / 1000, 0, Map.Wide * Map.CellSize - 1), y = Math.Clamp(World.Y[victim] + World.WayY[way] * off / 1000, 0, Map.High * Map.CellSize - 1);
                    isle.Marks.Add(new IsleMark(x, y, x, y, SalvoReach, tick, tick + SalvoShows + k * 5, n));
                }
                Tell(EventKind.IsleShoots, n, victim, from.x, from.y);
            }
        // Its two lights burn a line from its feet towards the most of them.
        if (isle.Act < 2 || tick < isle.EyesAt || tick % 20 != 0) return;
        (int ex, int ey) = isle.Place(0, IslePlan.Long);
        if (Target(ex, ey, 0, LineLong + 60_000) is not (>= 0 and var prey)) return;
        (int fx, int fy) = Towards(ex, ey, (World.X[prey], World.Y[prey]));
        long front = (long)fx * isle.FaceX + (long)fy * isle.FaceY;
        if (front < 300_000) return;                // it does not look behind itself
        isle.EyesAt = tick + LineEvery;
        long far = Math.Max(LineLong / 2 + 10_000, Numbers.Sqrt(Square(World.X[prey] - ex) + Square(World.Y[prey] - ey)));
        // Across its look, so that it sweeps from one side to the other.
        long mx = ex + fx * far / 1000, my = ey + fy * far / 1000;
        int At(long v, int cells) => (int)Math.Clamp(v, 0, cells * (long)Map.CellSize - 1);
        isle.Marks.Add(new IsleMark(At(mx - fy * (LineLong / 2) / 1000, Map.Wide), At(my + fx * (LineLong / 2) / 1000, Map.High), At(mx + fy * (LineLong / 2) / 1000, Map.Wide), At(my - fx * (LineLong / 2) / 1000, Map.High), LineReach, tick, tick + LineShows, -1));
        Tell(EventKind.IsleShoots, -1, prey, ex, ey);
    }

    /// <summary>Whoever has nothing to do leaves a red ring by himself, and a computer that plays well pulls out those who fight too.</summary>
    private void StepAside(Isle isle)
    {
        if (World.Tick % 10 != 0 || isle.Marks.Count == 0) return;
        for (int i = 0; i < World.Count; i++)
        {
            if (!World.Alive[i] || World.Player[i] >= Raider || World.Kind[i] is Mover.Fixed or Mover.Air || World.IsAboard(i) || IsHauling(i)) continue;
            BotLevel? computer = Setup.Players[World.Player[i]].Computer;
            bool pulls = computer != null && (computer >= BotLevel.Hard || computer == BotLevel.Medium && World.IdOf(i) % 3 != 0) && World.Order[i] is OrderKind.Attack or OrderKind.AttackMove && !World.IsMoving(i);
            if (!pulls && !World.MayStepOut(i)) continue;
            foreach (IsleMark mark in isle.Marks)
            {
                if (mark.At - World.Tick < 10 || FromMark(mark, World.X[i], World.Y[i]) > 1000) continue;
                int until = mark.At + CareEvery;
                if (WayOut(i, (x, y) => isle.Marks.Min(m => FromMark(m, x, y)), 1500) is not (>= 0 and var way)) break;
                if (pulls) World.Give(new Command(World.Player[i], OrderKind.Move, way, -1, [World.IdOf(i)])); else World.StepOut(i, way, until);
                break;
            }
        }
    }

    /// <summary>How far a place is from what will be hit, in mm; less than 0: in it.</summary>
    public static int FromMark(IsleMark mark, int x, int y)
    {
        long dx = mark.ToX - mark.X, dy = mark.ToY - mark.Y, all = dx * dx + dy * dy, along = all == 0 ? 0 : Math.Clamp(((x - mark.X) * dx + (y - mark.Y) * dy) * 1000 / all, 0, 1000);
        return Numbers.Sqrt(Square(x - mark.X - dx * along / 1000) + Square(y - mark.Y - dy * along / 1000)) - mark.Reach;
    }

    /// <summary>Where a salvo does most: what it sees, and every base in reach, because those do not walk away.</summary>
    private int Target(int x, int y, int least, int most = LooksFor)
    {
        int best = -1;
        long worthiest = 0;
        TeamView? view = World.Views.Count > 0 ? World.Views[Setup.Players[Raider].Side] : null;
        for (int i = 0; i < World.Count; i++)
        {
            if (!World.Alive[i] || World.Player[i] >= Raider || World.Kind[i] == Mover.Air || TypeAt(i).IsOfPlace || World.IsAboard(i) || Square(World.X[i] - x) + Square(World.Y[i] - y) is var far && (far > (long)most * most || far < (long)least * least)) continue;
            bool wall = World.Kind[i] == Mover.Fixed;
            if (!wall && view != null && !view.CanSee(i)) continue;
            long worth = TypeAt(i).Cost * (wall ? 60L : 100L) / 100;
            for (int other = 0; other < World.Count; other++) if (other != i && World.Alive[other] && World.Player[other] < Raider && World.Kind[other] != Mover.Air && World.DistanceBetween(i, other) < 15_000L * 15_000) worth += TypeAt(other).Cost / 2;
            worth = worth * (60 + World.Random(60)) / 100;
            if (worth > worthiest) (worthiest, best) = (worth, i);
        }
        return best;
    }

    // ---- Who comes from it ----

    /// <summary>What it sends at once is worth more with every tide, and with every defender.</summary>
    private void StartWave(Isle isle, IsleState state)
    {
        if (state == IsleState.Walks && _isleWave > 0 && World.Tick - _isleNext < 30 * Tide.TicksPerSecond) return;
        long worth = isle.Level.Money * (4L + 6 * _isleWave) / 10 * IslePlan.MoneyFor(isle.Defenders) / 100;
        if (Setup.UnlimitedMoney) worth *= 2;
        _isleWave++;
        _isleNext = World.Tick;
        _isleSend = isle.Has(6) ? (int)worth : 0;
        _isleAir = isle.Has(5) && _isleWave > 1 ? (int)(worth * 45 / 100) : 0;
    }

    private static readonly (Role Role, int From, int Share)[] _fromYard = [(Role.Rifles, 1, 25), (Role.Rockets, 2, 20), (Role.Raider, 1, 25), (Role.Tank, 2, 45), (Role.Warrior, 3, 20), (Role.Vehicle, 3, 25), (Role.Artillery, 4, 12)];

    private void SendCrews(Isle isle)
    {
        if (World.Tick % 15 != 0 || IsleCrews.Count >= MostOfIsle || World.FreeSlots < KeptForBuildings) return;
        if (_isleSend > 0 && isle.Has(6) && isle.State is IsleState.Walks or IsleState.Stands or IsleState.Sits)
        {
            bool dry = isle.State == IsleState.Sits, floods = Phase is TidePhase.Flood or TidePhase.Rising;
            int type = dry ? Pick(_fromYard, t => t.Mover is Mover.Land or Mover.Foot or Mover.Hover) : floods ? Hovercraft() : -1;
            if (type >= 0)
            {
                // Down the two ramps in front, or out of the gate between its legs.
                int side = World.Random(2) == 0 ? IslePlan.RampSide : -IslePlan.RampSide;
                (int x, int y) = dry ? isle.Place(side, IslePlan.RampEnd + 6_000) : isle.Place(side + World.Random(30_000) - 15_000, IslePlan.Long + 10_000);
                _isleSend -= World.Types[type].Cost;
                SetOff(type, Map.CellAt(x, y));
            }
        }
        if (_isleAir > 0 && isle.Has(5) && isle.State is not (IsleState.Sleeps or IsleState.Rises) && World.Tick % 60 == 0)
        {
            (Role, int, int)[] list = [(Role.Drone, 1, 50), (Role.Flyer, 3, 50)];
            int type = Pick(list, t => t.Mover == Mover.Air && !t.Jet);
            if (type < 0) { _isleAir = 0; return; }
            _isleAir -= World.Types[type].Cost;
            (int x, int y) = isle.Place(0, IslePlan.Long + 4_000);
            SetOff(type, Map.CellAt(x, y));
        }
    }

    private int Hovercraft()
    {
        int type = World.Types.Find(Setup.Players[Raider].Union == Union.Nato ? "nato" : "soviet", Role.Raider);
        return type >= 0 && World.Types[type].Mover == Mover.Hover && !IsForbidden(type) ? type : -1;
    }

    private int Pick((Role Role, int From, int Share)[] list, Func<UnitType, bool> fits)
    {
        int all = 0;
        var kinds = new List<(int Type, int Share)>();
        foreach ((Role role, int from, int share) in list)
        {
            if (_isleWave < from) continue;
            int type = role is Role.Warrior or Role.Vehicle or Role.Flyer ? InTurn(role, _isleWave) : Own(Raider, role);
            if (type < 0 || IsForbidden(type) || !fits(World.Types[type]) || World.Types[type].Single) continue;
            kinds.Add((type, share));
            all += share;
        }
        if (all == 0) return -1;
        int dice = World.Random(all);
        foreach ((int type, int share) in kinds) if ((dice -= share) < 0) return type;
        return kinds[^1].Type;
    }

    private void SetOff(int type, int cell)
    {
        int i = World.Add(type, (byte)Raider, cell);
        if (i < 0) return;
        World.Auto[i] = true;
        World.Rank[i] = Math.Clamp((_isleWave - 4) / 2, 0, World.Ranks);
        IsleCrews.Add(SendOn(new IsleRaider(World.IdOf(i), -1, World.X[i], World.Y[i], World.Tick), i, other: false));
    }

    /// <summary>Every two seconds: who has nothing to do gets a building to go for, and nobody stands around for ever.</summary>
    private void LeadCrews(Isle isle)
    {
        for (int n = IsleCrews.Count - 1; n >= 0; n--)
        {
            IsleRaider crew = IsleCrews[n];
            int i = World.SlotOf(crew.Id);
            if (i < 0) { IsleCrews.RemoveAt(n); continue; }
            // Somebody else leads him now, for a while or for good: nobody takes him away from there.
            if (World.Player[i] != Raider) { IsleCrews[n] = crew with { AtX = World.X[i], AtY = World.Y[i], Since = World.Tick }; continue; }
            if (World.IsFighting(i) || Square(World.X[i] - crew.AtX) + Square(World.Y[i] - crew.AtY) > 15_000L * 15_000) crew = crew with { AtX = World.X[i], AtY = World.Y[i], Since = World.Tick };
            int still = World.Tick - crew.Since;
            if (still > 2 * IsleRest) { World.Remove(i, World.IsSeenByEnemy(i) ? EventKind.Destroyed : EventKind.Withdrew); IsleCrews.RemoveAt(n); continue; }
            bool lost = crew.Goal >= 0 && World.SlotOf(crew.Goal) < 0;
            if ((lost || World.Order[i] == OrderKind.None) && World.Aim[i] < 0) crew = SendOn(crew, i, other: false);
            else if (still >= IsleRest && still < IsleRest + LookEvery) crew = SendOn(crew, i, other: true);
            IsleCrews[n] = crew;
        }
    }

    private IsleRaider SendOn(IsleRaider crew, int i, bool other)
    {
        int best = -1, before = World.SlotOf(crew.Goal);
        long least = long.MaxValue;
        for (int b = 0; b < World.Count; b++)
        {
            if (!World.Alive[b] || World.Kind[b] != Mover.Fixed || World.Player[b] >= Raider || other && b == before || TypeAt(b).IsOfPlace) continue;
            long worth = Numbers.Sqrt(World.DistanceBetween(i, b)) / 1000 + (TypeAt(b).IsCore ? 0 : 60) + (World.IdOf(i) * 31 + b * 17) % 160;
            if (worth < least) (least, best) = (worth, b);
        }
        if (best < 0) return crew with { Goal = -1 };
        World.Give(new Command((byte)Raider, OrderKind.AttackMove, World.CellOf(best), -1, [World.IdOf(i)]));
        return crew with { Goal = World.IdOf(best) };
    }

    // ---- The end ----

    private void EndOfIsle()
    {
        if (Winner >= 0 || World.Isle is { FellAt: > 0 }) return;
        for (int p = 0; p < Raider; p++) if (!Players[p].Out && HasCore(p)) { TellWhoFell(World.Isle!); HandOver(); return; }
        for (int p = 0; p < Raider; p++) Players[p].Out = true;
        Winner = Setup.Players[Raider].Side;
    }

    /// <summary>As in survival: a person whose last base is gone gets back what he had paid for, and all hear of it. When a friend has given him a new one they hear that too.</summary>
    private void TellWhoFell(Isle isle)
    {
        if (isle.Defenders < 2) return;
        for (int p = 0; p < Raider; p++)
        {
            if (Setup.Players[p].Computer != null || Players[p].Out || HasCore(p) == ((isle.Down >> p & 1) == 0)) continue;
            isle.Down ^= 1 << p;
            bool fell = (isle.Down >> p & 1) != 0;
            if (fell) while (Players[p].Queue.Count > 0) GiveBack(Players[p], Players[p].Queue.Count - 1);
            Tell(fell ? EventKind.PlayerDown : EventKind.PlayerUp, p, -1);
        }
    }

    private void AddIsle(ref Hash hash)
    {
        if (World.Isle == null) return;
        foreach (int number in (ReadOnlySpan<int>)[_isleWave, _isleNext, _isleSend, _isleAir, IsleCrews.Count]) hash.Add(number);
        foreach (IsleRaider crew in IsleCrews) { hash.Add((long)crew.Id << 32 | (uint)crew.Goal); hash.Add(crew.Since); hash.Add((long)crew.AtX << 32 | (uint)crew.AtY); }
    }
}
