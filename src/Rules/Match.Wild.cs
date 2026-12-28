namespace TidebreakWars.Rules;

// The wild land: see WildPlan.cs and docs/wild.md. It asks nobody whose side he is on.
public sealed partial class Match
{
    private const int LavaEvery = 5;                // ticks between two steps of the lava
    private const int LavaAhead = 6 * Tide.TicksPerSecond; // so long before it arrives everybody who stands there with nothing to do steps aside
    private const int LavaBurns = 12;               // percent of the whole health in a second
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

    private void WakeLand() { if (Setup.Wild && HasBases) SetWild(new WildClock(Map, Setup.Seed, [.. Setup.Players.Select(p => p.Side)], [.. Enumerable.Range(0, Players.Length).Select(World.StartOf)])); }

    private void SetWild(WildClock wild)
    {
        (Wild, _poured, _rocks, _gifts) = (wild, new int[wild.All.Length], new int[wild.All.Length], [.. wild.All.Select(_ => -1)]);
        if (Gold.Length == 0) return;
        // The gold of the new ground is there from the start, asleep: nobody sees it, wants it or counts on it.
        int before = Gold.Length;
        foreach (Upheaval one in wild.All)
        {
            int[] gift = WildPlan.Of(Map.Plan.Id)!.Places[one.Place].Gift;
            var field = new GoldField(GoldSize.Large, Map.CellAt(gift[0] * 1000, gift[1] * 1000), gift[0] * 1000, gift[1] * 1000, World.Sides) { Left = 0, Asleep = true };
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
            if (tick < one.Told || tick > one.Until) continue;
            if (tick == one.Told) Tell(EventKind.LandStirs, n, one.Place, one.X, one.Y);
            if (tick % Tide.TicksPerSecond == 0 && tick >= one.From - LeavesBefore) Reveal(n, one);
            if (tick % CareEvery == 0 && tick >= one.From - LeavesBefore && tick < one.RocksUntil) LeaveDanger(one);
            if (tick == one.Until) { Settle(n); continue; }
            if (tick < one.From) continue;
            if (tick == one.From) Tell(EventKind.LandWakes, n, one.Place, one.X, one.Y);
            for (; _rocks[n] < one.Rocks.Length && one.Rocks[_rocks[n]].Tick <= tick; _rocks[n]++) FallRock(n, one.Rocks[_rocks[n]]);
            if (tick % LavaEvery == 0) Flow(n);
        }
    }

    /// <summary>It is no secret: smoke and fire are seen from everywhere, so everybody sees the place and the whole stream.</summary>
    private void Reveal(int number, Upheaval one)
    {
        foreach (TeamView view in World.Views)
        {
            view.Light(World.X.Length + 9000 + number * 20, one.X, one.Y, TeamView.FromAbove, one.Reach, World.Tick + Tide.TicksPerSecond + 1);
            for (int n = 0; n < one.Line.Length; n += 4) view.Light(World.X.Length + 9001 + number * 20 + n / 4, one.Line[n], one.Line[n + 1], TeamView.FromAbove, WildPlan.Beside * 1000, World.Tick + Tide.TicksPerSecond + 1);
        }
    }

    private void Flow(int number)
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
            if (stands) World.Harm(i, World.TypeOf(i).Health * (long)LavaBurns);
            // Nobody stands and waits for it, whoever leads him.
            if (World.Alive[i] && World.Kind[i] != Mover.Fixed && (stands || soon.Contains(cell)) && World.Order[i] == OrderKind.None && !World.IsMoving(i) && WayOutOf(i, one, 2000) is >= 0 and var way)
                World.Give(new Command(World.Player[i], OrderKind.Move, way, -1, [World.IdOf(i)]));
        }
        World.HurtWallsOn(hot);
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
            if (!World.Alive[i] || World.Kind[i] is Mover.Fixed or Mover.Air || World.IsAboard(i) || one.FromDanger(World.X[i], World.Y[i]) >= 0) continue;
            if (Setup.Players[World.Player[i]].Computer == null)
            {
                if (World.MayStepOut(i) && !IsHauling(i) && WayOutOf(i, one, WildMargin) is >= 0 and var out1) World.StepOut(i, out1, one.RocksUntil + CareEvery);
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
        Map.Harden(one.Cells, one.Tops);
        if (_gifts[number] is >= 0 and var gift)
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
