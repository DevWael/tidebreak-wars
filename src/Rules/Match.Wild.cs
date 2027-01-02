namespace TidebreakWars.Rules;

// The wild land: see WildPlan.cs and docs/wild.md. It asks nobody whose side he is on.
public sealed partial class Match
{
    private const int LavaEvery = 5;                // ticks between two steps of the lava
    private const int LavaAhead = 6 * Tide.TicksPerSecond; // so long before it arrives everybody who stands there with nothing to do steps aside
    private const int LavaBurns = 12;               // percent of the whole health in a second
    private const int SlideHarms = 70;              // the same for a mountain that comes down
    private const int SandHarms = 8;                // and for sand that somebody is buried in
    private const int WaveAfter = 4 * Tide.TicksPerSecond, WaveSpeed = 1100; // mm a tick
    private const int WhirlEvery = 4, WhirlReach = 32_000, WhirlCore = 12_000, WhirlHarm = 30, HullHarm = 60, HullWave = 28_000, FireEvery = 10; // ticks, mm, and percent of the whole health in a second
    private const int LeavesBefore = 40 * Tide.TicksPerSecond; // units go out of the danger so long before it begins
    private const int RockReach = 9000, RockCore = 3500, RockHarm = 260; // mm and hit points
    private const int WildMargin = 9000;            // mm between the danger and where they go

    /// <summary>What the land does in this match, and when. Computers may only ask for Known.</summary>
    public WildClock Wild { get; private set; } = WildClock.None;
    /// <summary>How many cells the lava of each has reached, and how many rocks have come down.</summary>
    private int[] _poured = [], _rocks = [];
    /// <summary>The number of the gold field that each leaves behind, or -1.</summary>
    private int[] _gifts = [];
    /// <summary>Whether the land of this match does something.</summary>
    public bool HasWild => Wild.All.Length > 0;

    private void WakeLand() { if (Map.Plan.Dunes != null && HasBases) { SetWild(WildClock.OfDunes(Map, Setup.Seed)); return; } if (Setup.Wild && HasBases) SetWild(new WildClock(Map, Setup.Seed, [.. Setup.Players.Select(p => p.Side)], [.. Enumerable.Range(0, Players.Length).Select(World.StartOf)])); }

    private void SetWild(WildClock wild)
    {
        (Wild, World.Wild, _poured, _rocks, _gifts) = (wild, wild, new int[wild.All.Length], new int[wild.All.Length], [.. wild.All.Select(_ => -1)]);
        foreach (Dune dune in wild.Dunes) Map.KeepFree(dune);
        foreach (int gate in wild.Buried) Map.Shift(wild.Dunes[gate], null);
        if (Gold.Length == 0) return;
        // The gold of the new ground is there from the start, asleep: nobody sees it, wants it or counts on it.
        int before = Gold.Length;
        foreach (Upheaval one in wild.All)
        {
            int[] gift = (WildPlan.OfLand(Map.Plan) ?? WildPlan.Of(Map.Plan.Id)!).Places[one.Place].Gift;
            // A gate that opens again has what was left in it.
            if (one.Kind == WildKind.Dunes && Gold.Skip(before).FirstOrDefault(f => f.X == gift[0] * 1000 && f.Y == gift[1] * 1000) is { } old) { _gifts[Array.IndexOf(wild.All, one)] = Array.IndexOf(Gold, old); continue; }
            var field = new GoldField(one.HasWall ? GoldSize.Small : GoldSize.Large, Map.CellAt(gift[0] * 1000, gift[1] * 1000), gift[0] * 1000, gift[1] * 1000, World.Sides) { Left = 0, Asleep = true };
            Array.Clear(field.Seen);
            _gifts[Array.IndexOf(wild.All, one)] = Gold.Length;
            Gold = [.. Gold, field];
        }
        if (Gold.Length > before) _shunned = new int[Gold.Length * Players.Length];
    }

    /// <summary>For tests and pictures, before the first tick: the land wakes at one place at one moment.</summary>
    public void WakeAt(int place, int from) => SetWild(new WildClock(Map, place, from));

    private void RunWild()
    {
        for (int n = 0; n < Wild.All.Length; n++)
        {
            Upheaval one = Wild.All[n];
            int tick = World.Tick;
            if (one.Kind == WildKind.Ship && _poured[n] > 0 && tick % Tide.TicksPerSecond == 0) Map.KeepLava(); // the wreck stays closed, whatever falls beside it
            if (tick < one.Told || tick > one.Until) continue;
            if (tick == one.Told) Tell(EventKind.LandStirs, n, one.Place, one.X, one.Y);
            if (tick % Tide.TicksPerSecond == 0 && tick >= one.From - LeavesBefore) Reveal(n, one);
            if (tick % CareEvery == 0 && tick >= one.From - LeavesBefore && tick < one.DangerUntil) LeaveDanger(one);
            if (one.Kind == WildKind.Dunes) Walk(n, one);
            if (tick == one.Until) { Settle(n); continue; }
            if (tick < one.From) continue;
            if (tick == one.From) Tell(EventKind.LandWakes, n, one.Place, one.X, one.Y);
            for (; _rocks[n] < one.Rocks.Length && one.Rocks[_rocks[n]].Tick <= tick; _rocks[n]++) FallRock(n, one.Rocks[_rocks[n]]);
            switch (one.Kind)
            {
                case WildKind.Volcano: if (tick % LavaEvery == 0) Flow(n, LavaBurns); break;
                case WildKind.Slide: Flow(n, SlideHarms); Surge(one); break;
                case WildKind.Whirl: if (tick % WhirlEvery == 0 && tick < one.DangerUntil) Whirl(one); break;
                case WildKind.Ship: if (tick % WhirlEvery == 0 && tick < one.DangerUntil) Ram(n, one); break;
                case WildKind.Fire: if (tick % FireEvery == 0) Blaze(n, one); break;
                case WildKind.Dunes: if (tick % LavaEvery == 0 && tick < one.DangerUntil) Flow(n, SandHarms); break; // and World.Sky.cs
                case WildKind.Sand: break; // World.Sky.cs
            }
        }
    }

    /// <summary>A dune has come to its gate and has left the other one. What gold it covers sleeps until the gate opens again.</summary>
    private void Walk(int number, Upheaval one)
    {
        if (World.Tick != one.DangerUntil) return;
        (Dune comes, Dune goes) = (Wild.Dunes[one.Place], Wild.Dunes[one.Place ^ 1]);
        Map.Shift(comes, goes);
        foreach (TeamView view in World.Views.Take(1)) view.Land.Renew(Map, comes.Cells.Concat(goes.Cells)); // all look over the same land
        World.LookForWays([.. comes.Cells]);
        foreach (GoldField field in Gold) if (Map.Between(field.Cell, Map.CellAt(one.X, one.Y)) < 30_000L * 30_000) field.Asleep = true;
        if (_gifts[number] < 0) return;
        GoldField old = Gold[_gifts[number]];
        if (!old.Fresh) old.Left = old.Full;
        (old.Asleep, old.Fresh) = (false, true);
        Array.Fill(old.Seen, old.Left);
    }

    /// <summary>It is no secret: smoke and fire are seen from everywhere, so everybody sees the place and the whole stream.</summary>
    private void Reveal(int number, Upheaval one)
    {
        foreach (TeamView view in World.Views)
        {
            view.Light(World.X.Length + 9000 + number * 20, one.X, one.Y, TeamView.FromAbove, one.Reach, World.Tick + Tide.TicksPerSecond + 1);
            for (int n = 0; n < one.Line.Length; n += 4) view.Light(World.X.Length + 9001 + number * 20 + n / 4, one.Line[n], one.Line[n + 1], TeamView.FromAbove, one.Beside, World.Tick + Tide.TicksPerSecond + 1);
        }
    }

    private void Flow(int number, int harm)
    {
        Upheaval one = Wild.All[number];
        int since = World.Tick - one.From, from = _poured[number], to = from;
        while (to < one.Cells.Length && one.When[to] <= since) to++;
        if (to > from) Map.Pour(one.Cells.AsSpan(from, to - from));
        _poured[number] = to;
        if (World.Tick % Tide.TicksPerSecond != 0) return;
        Map.KeepLava();
        int next = to;
        while (next < one.Cells.Length && one.When[next] <= since + LavaAhead) next++;
        var hot = new HashSet<int>(one.Cells.AsSpan(0, to).ToArray());
        var soon = new HashSet<int>(one.Cells.AsSpan(to, next - to).ToArray());
        for (int i = 0; i < World.Count; i++)
        {
            if (!World.Alive[i] || World.Kind[i] == Mover.Air || World.IsAboard(i) || World.IsLifted(i)) continue;
            int cell = World.CellOf(i);
            bool stands = World.Kind[i] == Mover.Fixed ? Map.Under(World.TypeOf(i), cell).Any(hot.Contains) : hot.Contains(cell);
            if (stands) World.Harm(i, World.TypeOf(i).Health * (long)harm);
            // Nobody stands and waits for it, whoever leads him.
            if (World.Alive[i] && World.Kind[i] != Mover.Fixed && (stands || soon.Contains(cell)) && World.Order[i] == OrderKind.None && !World.IsMoving(i) && WayOutOf(i, one, 2000) is >= 0 and var way)
                World.Give(new Command(World.Player[i], OrderKind.Move, way, -1, [World.IdOf(i)]));
        }
        World.HurtWallsOn(hot);
    }

    /// <summary>How far the wave of a slide has run, in mm: it begins when the first rock is in the water.</summary>
    public static int WaveRun(Upheaval one, int tick) => (tick - one.From - WaveAfter) * WaveSpeed;
    /// <summary>How high it stands above the sea when it has run so far.</summary>
    public static int WaveHigh(Upheaval one, int run) => run >= one.Reach ? 0 : 1200 + 3200 * (one.Reach - run) / one.Reach;

    /// <summary>A round wave runs away from where the mountain fell in. It meets everybody once who stands lower than its top, unless higher ground is between.</summary>
    private void Surge(Upheaval one)
    {
        int run = WaveRun(one, World.Tick), top = World.Map.Clock.Level(World.Tick) + WaveHigh(one, run);
        if (run <= 0 || run > one.Reach) return;
        for (int i = 0; i < World.Count; i++)
        {
            if (!World.Alive[i] || World.Kind[i] == Mover.Air || World.IsAboard(i) || World.IsLifted(i)) continue;
            int far = World.DistanceTo(i, one.X, one.Y);
            if (far > run || far <= run - WaveSpeed || Map.Floor[World.CellOf(i)] > top || Shielded(World.X[i], World.Y[i], far)) continue;
            int percent = World.Kind[i] switch { Mover.Ship => 30, Mover.Hover => 40, Mover.Fixed => 15, _ => 60 };
            World.Harm(i, World.TypeOf(i).Health * (long)percent * WaveHigh(one, run) / WaveHigh(one, 0));
        }

        bool Shielded(int x, int y, int far)
        {
            for (int at = 8000; at < far - 4000; at += 8000)
                if (Map.Ground[Map.CellAt(one.X + (int)((long)(x - one.X) * at / far), one.Y + (int)((long)(y - one.Y) * at / far))] > top + 400) return true;
            return false;
        }
    }

    /// <summary>A few times in a second it tears at everything near its foot, and at aircraft further away.</summary>
    private void Whirl(Upheaval one)
    {
        (int x, int y) = one.At(World.Tick);
        for (int i = 0; i < World.Count; i++)
        {
            if (!World.Alive[i] || World.IsAboard(i)) continue;
            int far = World.DistanceTo(i, x, y), reach = World.Kind[i] == Mover.Air ? WhirlReach * 3 / 2 : WhirlReach;
            if (far >= reach) continue;
            int percent = (far < WhirlCore ? WhirlHarm : WhirlHarm * (reach - far) / (reach - WhirlCore)) / (World.Kind[i] == Mover.Fixed ? 4 : 1);
            World.Harm(i, World.TypeOf(i).Health * (long)percent * WhirlEvery / Tide.TicksPerSecond);
        }
    }

    /// <summary>
    /// The ship without a crew goes its way, whoever is in it. Under its hull everything breaks, and its wave tears at what is
    /// beside it. When it lies on the shore it stays there like a building.
    /// </summary>
    private void Ram(int number, Upheaval one)
    {
        (int bx, int by, int sx, int sy) = one.Hull(World.Tick);
        bool lies = World.Tick >= one.From + WildPlan.HullSails * Tide.TicksPerSecond;
        if (lies && _poured[number] == 0) { Map.Pour(one.Cells); _poured[number] = one.Cells.Length; }
        const int hull = (WildPlan.HullHalf + 3) * 1000;
        for (int i = 0; i < World.Count; i++)
        {
            if (!World.Alive[i] || World.Kind[i] == Mover.Air || World.IsAboard(i) || World.IsLifted(i)) continue;
            int far = WildClock.FromLine(World.X[i], World.Y[i], bx, by, sx, sy).Far;
            bool under = far < hull || lies && World.Kind[i] == Mover.Fixed && Map.Under(World.TypeOf(i), World.CellOf(i)).Any(one.Reached.ContainsKey);
            if (far >= HullWave && !under) continue;
            int percent = under ? HullHarm : lies ? 0 : HullHarm * (HullWave - far) / (HullWave - hull) / 6;
            if (percent > 0) World.Harm(i, World.TypeOf(i).Health * (long)percent * WhirlEvery / Tide.TicksPerSecond);
        }
        if (lies) World.HurtWallsOn([.. one.Cells]);
    }

    /// <summary>A wood burns. Whoever is between the trees burns with them, soldiers most, and nobody waits there for it.</summary>
    private void Blaze(int number, Upheaval one)
    {
        const int second = Tide.TicksPerSecond;
        int since = World.Tick - one.From, to = _poured[number];
        while (to < one.Cells.Length && one.When[to] <= since) to++;
        _poured[number] = to;
        for (int i = 0; i < World.Count; i++)
        {
            if (!World.Alive[i] || World.Kind[i] == Mover.Air || World.IsAboard(i) || World.IsLifted(i) || !one.Reached.TryGetValue(World.CellOf(i), out int when)) continue;
            bool burns = since >= when && since < when + WildPlan.FireStays * second;
            if (burns) World.Harm(i, World.TypeOf(i).Health * (World.Kind[i] switch { Mover.Foot => 14L, Mover.Fixed => 3L, _ => 7L }) * FireEvery / second);
            if (World.Alive[i] && World.Kind[i] != Mover.Fixed && (burns || since < when && since >= when - LavaAhead) && World.Order[i] == OrderKind.None && !World.IsMoving(i) && WayOutOf(i, one, 2000) is >= 0 and var way)
                World.Give(new Command(World.Player[i], OrderKind.Move, way, -1, [World.IdOf(i)]));
        }
    }

    /// <summary>One rock hits the ground.</summary>
    private void FallRock(int number, Hit rock)
    {
        static int HarmAt(int far) => far >= RockReach ? 0 : far <= RockCore ? RockHarm : RockHarm * (RockReach - far) / (RockReach - RockCore);
        for (int i = 0; i < World.Count; i++)
            if (World.Alive[i] && World.Kind[i] != Mover.Air && HarmAt(World.DistanceTo(i, rock.X, rock.Y)) is > 0 and var harm) World.Harm(i, harm * 100L);
        World.HurtWalls(rock.X, rock.Y, RockReach, far => HarmAt(far) * 100L);
        if (World.KeepEvents) World.Events.Add(new Event(EventKind.RockFell, number, _rocks[number], rock.X, rock.Y));
    }

    /// <summary>
    /// Everybody has been told. Units of a person that have nothing else to do leave and come back, as before a big weapon.
    /// Those of a computer leave whatever they do, unless they are on their way out already.
    /// </summary>
    private void LeaveDanger(Upheaval one)
    {
        for (int i = 0; i < World.Count; i++)
        {
            if (!World.Alive[i] || World.Kind[i] == Mover.Fixed || World.Kind[i] == Mover.Air && (one.Kind != WildKind.Whirl || World.TypeOf(i).Jet) || IsHauling(i) || World.IsAboard(i) || one.FromDanger(World.X[i], World.Y[i]) >= 0) continue;
            if (Setup.Players[World.Player[i]].Computer == null)
            {
                if (World.MayStepOut(i) && WayOutOf(i, one, WildMargin) is >= 0 and var out1) World.StepOut(i, out1, one.DangerUntil + CareEvery);
                continue;
            }
            if (World.GoalOf(i) is >= 0 and var goal && World.IsMoving(i) && one.FromDanger(Map.CentreX(goal), Map.CentreY(goal)) >= 0) continue; // it is on its way through
            if (WayOutOf(i, one, WildMargin) is >= 0 and var way) World.Give(new Command(World.Player[i], OrderKind.Move, way, -1, [World.IdOf(i)]));
        }
    }

    /// <summary>Whether the land is about to do something at a place, or does it now. Gold trucks stay away.</summary>
    private bool IsInDanger(int x, int y) => Wild.Known(World.Tick) is { } one && World.Tick >= one.From - LeavesBefore && one.FromDanger(x, y) < 0;

    private int WayOutOf(int unit, Upheaval one, int margin) => WayOut(unit, one.FromDanger, margin);

    /// <summary>It is over: the lava is ground, and gold lies on it.</summary>
    private void Settle(int number)
    {
        Upheaval one = Wild.All[number];
        if (one.Cells.Length > 0 && one.Kind is WildKind.Volcano or WildKind.Slide) Map.Harden(one.Cells, one.Tops);
        if (one.Kind == WildKind.Fire) Map.Scorch(one.Cells);
        if (one.Kind != WildKind.Dunes && _gifts[number] is >= 0 and var gift)
        {
            GoldField field = Gold[gift];
            (field.Left, field.Asleep, field.Fresh) = (field.Full, false, true);
            Array.Fill(field.Seen, field.Full); // everybody has seen from afar what happened there
        }
        Tell(EventKind.LandSettles, number, one.Place, one.X, one.Y);
    }

    private void AddWild(ref Hash hash)
    {
        foreach (int cells in _poured) hash.Add(cells);
        foreach (int rocks in _rocks) hash.Add(rocks);
    }
}
