namespace TidebreakWars.Rules;

// Weapons of mass destruction: how they charge, who may use them, and what they do. Everybody hears of them, sees where the
// building stands and how long it still needs, and gets a warning before each hit. See docs/countries.md.
public sealed partial class Match
{
    private const int RevealRange = 22_000;     // mm around the building that everybody sees
    private const int CommandKeeps = 20;        // percent of its health that a command building keeps in the worst strike
    private const int DoseEvery = 5;            // ticks between two doses of a beam, a storm and fallout
    private const int DoseInfantry = 400, DoseOthers = 130; // fallout: of the full health in a second, in 1/10000
    private const int WaveTop = 6200, WaveSinks = 2200; // mm above the sea: a wave at its beginning, and what it loses on its way
    private const int BridgeHarm = 150;         // percent of the harm to a building that a bridge takes, so that one missile breaks it
    private const int WaveThick = 12_000;       // mm
    private const int SeaBegins = 130_000;       // mm: how far from the click the sea may be from which a wave comes

    /// <summary>Strikes that are on their way, at work, or have left something behind.</summary>
    public readonly List<Strike> Strikes = [];
    private int _launched;

    // ---- What the screen and the computer ask ----

    /// <summary>The weapons of mass destruction a player has, as the slots of their buildings.</summary>
    public IEnumerable<int> PowersOf(int player)
    {
        for (int i = 0; i < World.Count; i++) if (Owns(player, i) && World.Kind[i] == Mover.Fixed && Power.Of(World.TypeOf(i)) != null) yield return i;
    }

    /// <summary>The work in his next strike, in ticks. All his weapons share it: he chooses one when it is done.</summary>
    public int ChargeNeeded(int player) => Players[player].Strikes == 0 ? Power.FirstCharge : Power.NextCharge;

    /// <summary>Ticks until a player can strike, or -1 when he has nothing to strike with.</summary>
    public int Countdown(int player) => PowersOf(player).Any() ? Math.Max(ChargeNeeded(player) - Players[player].Charge, Players[player].Strikes == 0 ? FirstStrikeAt - World.Tick : 0) : -1;

    /// <summary>
    /// The tick before which nobody strikes for the first time, or 0. A usual match begins at or after a high water; at the next one the fleets come. The first strikes fell half a minute before it
    /// and decided the match, so they wait until that high water is over: docs/sea-power.md.
    /// </summary>
    public int FirstStrikeAt => AtOnce || Setup.SeaFrom == 0 || !string.IsNullOrEmpty(Setup.Mission) || World.Map.Clock.Still ? 0 : _firstStrikeAt;
    private readonly int _firstStrikeAt;
    /// <summary>For the match tool: the first strike comes as soon as it is loaded.</summary>
    internal static bool AtOnce;

    private static int AfterHighWater(SeaClock sea)
    {
        bool low = false, high = false;
        for (int t = 0; t < 2 * sea.Cycle; t += Tide.TicksPerSecond)
        {
            TidePhase phase = sea.Phase(t);
            low |= phase == TidePhase.Ebb;
            high |= low && phase == TidePhase.Flood;
            if (high && phase != TidePhase.Flood) return t;
        }
        return 0;
    }

    /// <summary>The countdown stands still: too little power, or the sea has stopped the building.</summary>
    public bool IsHeld(int player) => Players[player].LowPower || PowersOf(player).All(i => World.IsStopped(i));

    /// <summary>Whether a player can strike with a type of building now.</summary>
    public bool CanStrike(int player, int type) => Countdown(player) == 0 && !IsHeld(player) && PowersOf(player).Any(i => World.Type[i] == type && !World.IsStopped(i));

    /// <summary>A player has one of each weapon of mass destruction at most, and of each unit that exists once, those in his queue included.</summary>
    private bool HasTheOne(int player, int type)
    {
        if (World.Types[type].Upgrade is { } upgrade) return World.HasUpgrade(player, upgrade) || Players[player].Queue.Exists(j => j.Type == type);
        if (Power.Of(World.Types[type]) == null && !World.Types[type].Single) return false;
        if (World.Types[type].OfGiants && _raised[player]) return true;
        foreach (Job job in Players[player].Queue) if (job.Type == type) return true;
        for (int i = 0; i < World.Count; i++) if (World.Type[i] == type && Owns(player, i)) return true;
        return false;
    }

    /// <summary>
    /// What a strike will really be aimed at after the clicks of the player, or nothing when it is not possible. A line and
    /// a way get their full length in the direction of the second click, and a wave begins in the sea nearest to the first.
    /// </summary>
    /// <param name="deep">From CountDeep, for whoever asks about many places at once.</param>
    public (int X, int Y)[]? AimAt(Power power, IReadOnlyList<int> cells, int[]? deep = null)
    {
        if (cells.Count < power.Clicks || cells.Any(c => !Map.InGrid(c))) return null;
        (int X, int Y)[] places = [.. cells.Take(power.Clicks).Select(c => (Map.CentreX(c), Map.CentreY(c)))];
        if (power.Aim is not (Aim.Line or Aim.Way)) return places;
        if (power.Works == Works.Wave)
        {
            int sea = SeaNear(cells[0], deep);
            if (sea < 0) return null;
            places[0] = (Map.CentreX(sea), Map.CentreY(sea));
        }
        long dx = places[1].X - places[0].X, dy = places[1].Y - places[0].Y, far = Numbers.Sqrt(dx * dx + dy * dy);
        if (far < 4000) (dx, dy, far) = (1000, 0, 1000);
        // A line lies around the first click, a way begins there.
        long back = power.Aim == Aim.Line ? power.Length / 2 : 0;
        int startX = (int)(places[0].X - dx * back / far), startY = (int)(places[0].Y - dy * back / far);
        return [(startX, startY), ((int)(startX + dx * power.Length / far), (int)(startY + dy * power.Length / far))];
    }

    /// <summary>The nearest place to a cell where the sea is deep enough now for a wave to begin, or -1.</summary>
    private int SeaNear(int cell, int[]? deep)
    {
        int cx = cell % Map.Width, cy = cell / Map.Width, most = SeaBegins / Map.CellSize;
        for (int ring = deep == null ? 0 : FirstRing(deep, cx, cy, most); ring <= most; ring++)
        {
            int best = -1;
            long nearest = long.MaxValue;
            for (int y = Math.Max(0, cy - ring); y <= Math.Min(Map.Height - 1, cy + ring); y++)
                for (int x = Math.Max(0, cx - ring); x <= Math.Min(Map.Width - 1, cx + ring); x += Math.Abs(y - cy) == ring ? 1 : Math.Max(1, 2 * ring))
                {
                    if (Math.Max(Math.Abs(x - cx), Math.Abs(y - cy)) != ring) continue;
                    int place = y * Map.Width + x;
                    if (!World.Map.NeverCloses(Mover.Ship, place)) continue;
                    long far = (long)(x - cx) * (x - cx) + (long)(y - cy) * (y - cy);
                    if (far < nearest) (nearest, best) = (far, place);
                }
            if (best >= 0) return best;
        }
        return -1;
    }

    /// <summary>
    /// For each corner of a cell how many cells between it and the first corner of the map are deep enough for a wave to begin. A
    /// computer asks about a thousand places at once, and far inland each of them has to look at ten thousand cells.
    /// </summary>
    internal void CountDeep(int[] deep)
    {
        int wide = Map.Width + 1;
        Array.Clear(deep, 0, wide);
        for (int y = 0; y < Map.Height; y++)
        {
            int row = deep[(y + 1) * wide] = 0;
            for (int x = 0; x < Map.Width; x++)
            {
                if (World.Map.NeverCloses(Mover.Ship, y * Map.Width + x)) row++;
                deep[(y + 1) * wide + x + 1] = deep[y * wide + x + 1] + row;
            }
        }
    }
    internal int CornersOfMap => (Map.Width + 1) * (Map.Height + 1);

    /// <summary>The first ring around a cell that holds deep water, or one more than the most.</summary>
    private int FirstRing(int[] deep, int cx, int cy, int most)
    {
        int from = 0, to = most + 1, wide = Map.Width + 1;
        while (from < to)
        {
            int ring = (from + to) / 2, left = Math.Max(0, cx - ring), top = Math.Max(0, cy - ring), right = Math.Min(Map.Width, cx + ring + 1), bottom = Math.Min(Map.Height, cy + ring + 1);
            if (deep[bottom * wide + right] - deep[top * wide + right] - deep[bottom * wide + left] + deep[top * wide + left] > 0) to = ring; else from = ring + 1;
        }
        return from;
    }

    /// <summary>How high a wave stands above zero, in mm, when it has run a part of its way.</summary>
    public static int TopOfWave(SeaClock sea, Power power, int tick, int run) => sea.Level(tick) + HeightOfWave(power, run);

    /// <summary>The same above the sea.</summary>
    public static int HeightOfWave(Power power, int run) => WaveTop - (int)((long)WaveSinks * run / power.Length);

    // ---- Orders ----

    private void Launch(Command order)
    {
        if (order.Type < 0 || order.Type >= World.Types.Count || !CanStrike(order.Player, order.Type)) return;
        Power power = Power.Of(World.Types[order.Type])!;
        int[] cells = power.Aim == Aim.Places ? order.Units : [order.Cell, order.CellEnd];
        if (AimAt(power, [.. cells.Take(power.Clicks)]) is not { } places) return;
        PlayerState player = Players[order.Player];
        int source = PowersOf(order.Player).First(i => World.Type[i] == order.Type && !World.IsStopped(i));
        player.Charge = 0;
        player.Strikes++;
        var strike = new Strike
        {
            Number = _launched++, Power = power, Player = order.Player, Start = World.Tick, Source = World.IdOf(source), From = (World.X[source], World.Y[source]), Places = places,
            X = places[0].X, Y = places[0].Y, WantX = places[0].X, WantY = places[0].Y, Health = power.Works == Works.Swarm ? 0 : power.Health,
        };
        MakePlan(strike);
        Strikes.Add(strike);
        Tell(EventKind.Launched, order.Player, order.Type, places[0].X, places[0].Y);
    }

    /// <summary>Where each of its shots will land. What is steered or hunts decides that later.</summary>
    private void MakePlan(Strike strike)
    {
        Power power = strike.Power;
        int Time(int n) => strike.Hits + (power.Shots > 1 ? power.Lasts * n / (power.Shots - 1) : 0);
        for (int n = 0; n < power.Shots; n++)
        {
            (int x, int y) = strike.Places[0];
            if (power.Works is Works.Beam or Works.Wave or Works.Storm) return;
            if (power.Works == Works.Swarm)
            {
                (x, y) = Somewhere(strike, power.Spread);
                strike.Hunters.Add(new Hunter(x, y, -1, power.Health, World.Random(1000), n));
                continue;
            }
            if (power.Aim == Aim.Line)
            {
                (int ex, int ey) = strike.Places[1];
                (x, y) = (x + (int)((long)(ex - x) * n / Math.Max(1, power.Shots - 1)), y + (int)((long)(ey - y) * n / Math.Max(1, power.Shots - 1)));
            }
            else if (power.Aim == Aim.Places) (x, y) = strike.Places[n];
            else if (power.Spread > 0) (x, y) = Somewhere(strike, power.Spread);
            strike.Plan.Add(new Hit(Time(n), x, y));
        }
    }

    /// <summary>A place in a circle around the target. As many near the edge as in the middle, for the same piece of ground.</summary>
    private (int X, int Y) Somewhere(Strike strike, int spread)
    {
        while (true)
        {
            int dx = World.Random(2 * spread + 1) - spread, dy = World.Random(2 * spread + 1) - spread;
            if ((long)dx * dx + (long)dy * dy <= (long)spread * spread) return (strike.Places[0].X + dx, strike.Places[0].Y + dy);
        }
    }

    /// <summary>The player moves the shells or the beam of the strike that he steers. It follows as fast as it can.</summary>
    private void Steer(Command order)
    {
        if (!Map.InGrid(order.Cell)) return;
        foreach (Strike strike in Strikes)
            if (strike.Player == order.Player && strike.Power.Aim == Aim.Steered && World.Tick < strike.Ends) (strike.WantX, strike.WantY) = (Map.CentreX(order.Cell), Map.CentreY(order.Cell));
    }

    // ---- Every tick ----

    private void RunPowers()
    {
        if (!HasBases) return;
        // One walk tells who has a silo, and not one for each player.
        int have = 0;
        for (int i = 0; i < World.Count; i++) if (World.Kind[i] == Mover.Fixed && World.Alive[i] && Power.Of(World.TypeOf(i)) != null) have |= 1 << World.Player[i];
        for (int p = 0; p < Players.Length; p++) if ((have >> p & 1) != 0) Charge(p); else Players[p].Charge = 0;
        for (int n = Strikes.Count - 1; n >= 0; n--) if (!Run(Strikes[n])) Strikes.RemoveAt(n);
        TakeCare();
    }

    private void Charge(int p)
    {
        PlayerState player = Players[p];
        int count = 0;
        foreach (int i in PowersOf(p))
        {
            count++;
            // Its place is no secret. A light that comes from above also shows it behind a hill.
            if (World.Tick % Tide.TicksPerSecond == 0) foreach (TeamView view in World.Views) if (view.Team != World.Team[i]) view.Light(World.X.Length + 1000 + i, World.X[i], World.Y[i], TeamView.FromAbove, RevealRange, World.Tick + Tide.TicksPerSecond + 1);
        }
        if (count == 0) { player.Charge = 0; return; }
        if (player.Charge >= ChargeNeeded(p) || IsHeld(p)) return;
        if (player.Charge == ChargeNeeded(p) - 1 && player.Strikes == 0 && World.Tick + 1 < FirstStrikeAt) return;
        if (++player.Charge == ChargeNeeded(p)) Tell(EventKind.PowerReady, p, World.Type[PowersOf(p).First()]);
    }

    /// <summary>One tick of a strike. Returns whether there is more to come.</summary>
    private bool Run(Strike strike)
    {
        Power power = strike.Power;
        int tick = World.Tick;
        // Whoever destroys the silo in the last moment, before the missile has left it, stops the strike. A bomber can be
        // shot down on its whole way, and it does not need its airfield any more.
        bool flies = power.Health > 0 && power.Works == Works.Hits;
        if (tick < strike.Hits && (flies ? strike.Health <= 0 : tick - strike.Start < power.Leaves && World.SlotOf(strike.Source) < 0))
        {
            Tell(EventKind.CalledOff, strike.Player, World.Types.Find(power.Id), strike.Places[0].X, strike.Places[0].Y);
            return false;
        }
        // The gun has to stand until its last shot.
        if (power.Works == Works.Shells && strike.Plan.Count > 0 && World.SlotOf(strike.Source) < 0)
        {
            Tell(EventKind.CalledOff, strike.Player, World.Types.Find(power.Id), strike.X, strike.Y);
            return false;
        }
        if (flies && tick < strike.Hits) ShootDown(strike);
        if (Falls(strike)) StopMissiles(strike);
        if (power.Works == Works.Hits && strike.Plan.Count == 0 && strike.Done == 0)
        {
            // Everything was shot down.
            if (tick < strike.Stopped[^1].Tick + Lingers) return true;
            Tell(EventKind.CalledOff, strike.Player, World.Types.Find(power.Id), strike.Places[0].X, strike.Places[0].Y);
            return false;
        }
        if (power.Aim == Aim.Steered && tick >= strike.Start) Follow(strike);
        if (tick < strike.Hits) return true;
        switch (power.Works)
        {
            case Works.Hits: while (strike.Plan.Count > 0 && strike.Plan[0].Tick <= tick) { Blast(strike, strike.Plan[0].X, strike.Plan[0].Y); strike.Plan.RemoveAt(0); } break;
            case Works.Shells: while (strike.Plan.Count > 0 && strike.Plan[0].Tick <= tick) { Blast(strike, strike.X, strike.Y); strike.Plan.RemoveAt(0); } break;
            case Works.Bolts: while (strike.Plan.Count > 0 && strike.Plan[0].Tick <= tick) { Bolt(strike, strike.Plan[0]); strike.Plan.RemoveAt(0); } break;
            case Works.Beam: Begin(strike); if (tick % DoseEvery == 0) Dose(strike); break;
            case Works.Storm: Begin(strike); Advance(strike); if (tick % DoseEvery == 0) Dose(strike); break;
            case Works.Wave: Begin(strike); Advance(strike); Wash(strike); break;
            case Works.Swarm when tick < strike.Ends: Begin(strike); Hunt(strike); break;
        }
        if (strike.HasFallout(tick))
        {
            strike.Washed = Math.Max(strike.Washed, World.Map.Clock.Level(tick));
            if (tick % DoseEvery == 0) Poison(strike);
            return true;
        }
        // It stays a moment longer than its last hit, so that everybody hears of that one too.
        if (strike.Landed.Count > 0 && tick < Math.Max(strike.Landed[^1].Tick, strike.Stopped.Count > 0 ? strike.Stopped[^1].Tick : 0) + Lingers) return true;
        return power.Works switch { Works.Hits or Works.Shells or Works.Bolts => strike.Plan.Count > 0, Works.Swarm => tick < strike.Ends && strike.Hunters.Count > 0, _ => tick < strike.Ends };
    }

    private void Begin(Strike strike)
    {
        if (strike.Done > 0) return;
        strike.Done = 1;
        if (World.KeepEvents) World.Events.Add(new Event(EventKind.Struck, strike.Number, World.Types.Find(strike.Power.Id), strike.X, strike.Y));
    }

    /// <summary>What is steered moves towards the wish of its player.</summary>
    private static void Follow(Strike strike)
    {
        long dx = strike.WantX - strike.X, dy = strike.WantY - strike.Y, far = Numbers.Sqrt(dx * dx + dy * dy);
        if (far <= strike.Power.Speed) { (strike.X, strike.Y) = (strike.WantX, strike.WantY); return; }
        strike.X += (int)(dx * strike.Power.Speed / far);
        strike.Y += (int)(dy * strike.Power.Speed / far);
    }

    /// <summary>How far a wave or a storm has run, in mm.</summary>
    public static int RunOf(Strike strike, int tick) => (int)Math.Clamp((long)(tick - strike.Hits) * strike.Power.Speed, 0, strike.Power.Length);

    private void Advance(Strike strike)
    {
        long run = RunOf(strike, World.Tick);
        ((int x, int y), (int ex, int ey)) = (strike.Places[0], strike.Places[1]);
        (strike.X, strike.Y) = ((int)(x + (ex - x) * run / strike.Power.Length), (int)(y + (ey - y) * run / strike.Power.Length));
    }

    /// <summary>One hit. It asks nobody whose side he is on.</summary>
    /// <param name="percent">Of the normal harm.</param>
    private void Blast(Strike strike, int x, int y, int percent = 100)
    {
        for (int i = 0; i < World.Count; i++)
            if (World.Alive[i] && strike.Power.HarmAt(World.DistanceTo(i, x, y), World.Kind[i] == Mover.Fixed) is > 0 and var harm) Hurt(strike, i, harm * (long)percent);
        for (int n = 0; n < World.Bridges.Length; n++) World.HurtBridge(n, strike.Power.HarmAt(World.Map.Bridges[n].FarFrom(x, y), true) * BridgeHarm * (long)percent / 100);
        if (World.Houses.Length > 0) World.HurtHouses(x, y, far => strike.Power.HarmAt(far, true), percent, strike.Player);
        World.HurtWalls(x, y, strike.Power.Outer, far => strike.Power.HarmAt(far, true) * (long)percent);
        strike.Done++;
        strike.Landed.Add(new Hit(World.Tick, x, y));
        if (World.KeepEvents) World.Events.Add(new Event(EventKind.Struck, strike.Number, World.Types.Find(strike.Power.Id), x, y));
    }

    /// <summary>Takes health, in 1/100 of a hit point. Sea legs are weak, and no strike takes the last fifth of a command building that still has it.</summary>
    private void Hurt(Strike strike, int i, long harm)
    {
        UnitType type = World.TypeOf(i);
        if (World.Legs[i]) harm = harm * 4 / 3;
        int kept = type.Health * CommandKeeps;
        if (type.Makes.Contains(type.Index) && World.Health[i] >= kept) harm = Math.Min(harm, World.Health[i] - kept);
        World.Harm(i, harm, strike.Player);
    }

    /// <summary>Where something that flies to its target is now, such as the bomber: in a straight line from its building.</summary>
    public static (int X, int Y) OnItsWay(Strike strike, int tick)
    {
        long gone = Math.Clamp(tick - strike.Start, 0, strike.Power.Warning), all = strike.Power.Warning;
        return ((int)(strike.From.X + (strike.Places[0].X - strike.From.X) * gone / all), (int)(strike.From.Y + (strike.Places[0].Y - strike.From.Y) * gone / all));
    }

    private const int StoppedBefore = 7;            // ticks before a hit: then it is low enough for air defence, and high enough to do no harm
    private const int ShieldStops = 35, BatteryStops = 9, StopsAtMost = 70; // percent: a guard, any other heavy anti-air, and all of them together

    /// <summary>Whether it falls as a missile that air defence can shoot down.</summary>
    private static bool Falls(Strike strike) => strike.Power is { Works: Works.Hits, Health: 0, Aim: not Aim.Line };

    /// <summary>Whether a unit is heavy anti-air of the other side.</summary>
    private bool StopsMissiles(int i, Strike strike) => World.Team[i] != Setup.Players[strike.Player].Side && World.Kind[i] != Mover.Air && World.ShootsAtAircraft(i) && World.TypeOf(i).Guns.Max(g => g.Ceiling) >= 100;

    /// <summary>
    /// Heavy anti-air near the target can shoot a falling missile down, but never surely. Rods from orbit are too fast for it.
    /// Against many small rockets each gun is only half as good.
    /// </summary>
    private void StopMissiles(Strike strike)
    {
        for (int n = strike.Plan.Count - 1; n >= 0; n--)
        {
            Hit hit = strike.Plan[n];
            if (hit.Tick != World.Tick + StoppedBefore) continue;
            int misses = 1000;
            for (int i = 0; i < World.Count; i++)
            {
                if (!World.Alive[i] || !StopsMissiles(i, strike) || !Within(World.X[i], World.Y[i], hit.X, hit.Y, World.RangeOf(i))) continue;
                int stops = World.TypeOf(i).Guards > 0 ? ShieldStops : BatteryStops;
                misses = misses * (100 - (strike.Power.Spread > 0 ? stops / 2 : stops)) / 100;
            }
            if (misses == 1000 || World.Random(1000) < Math.Max(misses, 1000 - 10 * StopsAtMost)) continue;
            strike.Plan.RemoveAt(n);
            strike.Stopped.Add(new Hit(World.Tick, hit.X, hit.Y));
        }
    }

    /// <summary>Everybody on the other side who can hit aircraft shoots at the bomber when it comes near.</summary>
    private void ShootDown(Strike strike)
    {
        int side = Setup.Players[strike.Player].Side, tick = World.Tick;
        (int x, int y) = OnItsWay(strike, tick);
        for (int i = 0; i < World.Count; i++)
        {
            if (!World.Alive[i] || World.Team[i] == side || !World.ShootsAtAircraft(i) || (tick + i) % Math.Max(1, World.TypeOf(i).Reload) != 0 || !Within(World.X[i], World.Y[i], x, y, World.RangeOf(i))) continue;
            strike.Health -= World.TypeOf(i).Damage;
            if (World.KeepEvents) World.Events.Add(new Event(EventKind.ShotAtStrike, i, strike.Number, x, y));
        }
    }

    /// <summary>How far a place is from what a strike can hurt, in mm. 0 or less: inside the red area.</summary>
    public static int FromDanger(Strike strike, int x, int y)
    {
        if (strike.Power.Aim != Aim.Steered) return FromDanger(strike.Power, strike.Places, x, y);
        return Math.Min(FromDanger(strike.Power, strike.Places, x, y), FromDanger(strike.Power, [(strike.X, strike.Y)], x, y)) - Steered;
    }

    /// <summary>The same before the order, for places that AimAt gave.</summary>
    public static int FromDanger(Power power, (int X, int Y)[] places, int x, int y)
    {
        long least = long.MaxValue;
        if (power.Aim is Aim.Line or Aim.Way)
        {
            // From the line between the two places.
            ((int ax, int ay), (int bx, int by)) = (places[0], places[1]);
            long lx = (bx - ax) / 100, ly = (by - ay) / 100, long2 = Math.Max(1, lx * lx + ly * ly), along = Math.Clamp(((x - ax) / 100L * lx + (y - ay) / 100L * ly) * 1000 / long2, 0, 1000);
            long dx = x - (ax + (bx - ax) * along / 1000), dy = y - (ay + (by - ay) * along / 1000);
            return (int)(Numbers.Sqrt(dx * dx + dy * dy) - power.Outer);
        }
        foreach ((int px, int py) in places)
        {
            long dx = x - px, dy = y - py;
            least = Math.Min(least, Numbers.Sqrt(dx * dx + dy * dy) - power.Reach);
        }
        return (int)least;
    }

    private const int Lingers = Tide.TicksPerSecond;    // ticks
    private const int Steered = 24_000;         // mm around a steered weapon that count as dangerous

    /// <summary>Lightning. Half of it finds something that stands there, and over water it is stronger.</summary>
    private void Bolt(Strike strike, Hit hit)
    {
        (int x, int y) = (hit.X, hit.Y);
        if (World.Random(2) == 0)
        {
            int count = 0;
            for (int i = 0; i < World.Count; i++) if (World.Alive[i] && World.DistanceTo(i, strike.Places[0].X, strike.Places[0].Y) < strike.Power.Spread) count++;
            if (count > 0)
            {
                int pick = World.Random(count);
                for (int i = 0; i < World.Count; i++) if (World.Alive[i] && World.DistanceTo(i, strike.Places[0].X, strike.Places[0].Y) < strike.Power.Spread && pick-- == 0) { (x, y) = (World.X[i], World.Y[i]); break; }
            }
        }
        int cell = Map.CellAt(x, y);
        Blast(strike, x, y, World.Map.Clock.Level(World.Tick) > World.Map.Ground[cell] ? 150 : 100);
    }

    /// <summary>A beam or a storm: a part of the harm of a second, a few times in a second. Light things suffer twice in a storm, and nobody sees through it.</summary>
    private void Dose(Strike strike)
    {
        bool storm = strike.Power.Works == Works.Storm;
        for (int i = 0; i < World.Count; i++)
        {
            if (!World.Alive[i]) continue;
            int harm = strike.Power.HarmAt(World.DistanceTo(i, strike.X, strike.Y), World.Kind[i] == Mover.Fixed);
            if (harm == 0) continue;
            if (storm) { World.Blind(i, DoseEvery + 1); if (World.TypeOf(i).Armour is Armour.Infantry or Armour.Light or Armour.Air) harm *= 2; }
            Hurt(strike, i, harm * 100L * DoseEvery / Tide.TicksPerSecond);
        }
        for (int n = 0; n < World.Bridges.Length && !storm; n++) World.HurtBridge(n, strike.Power.HarmAt(World.Map.Bridges[n].FarFrom(strike.X, strike.Y), true) * (long)BridgeHarm * DoseEvery / Tide.TicksPerSecond);
        if (World.Houses.Length > 0 && !storm) World.HurtHouses(strike.X, strike.Y, far => strike.Power.HarmAt(far, true), 100 * DoseEvery / Tide.TicksPerSecond, strike.Player);
        if (!storm) World.HurtWalls(strike.X, strike.Y, strike.Power.Outer, far => strike.Power.HarmAt(far, true) * 100L * DoseEvery / Tide.TicksPerSecond);
    }

    /// <summary>The wave takes everybody once who stands lower than its top, unless higher ground lies between him and the sea.</summary>
    private void Wash(Strike strike)
    {
        Power power = strike.Power;
        int run = RunOf(strike, World.Tick), top = TopOfWave(World.Map.Clock, power, World.Tick, run);
        ((int x, int y), (int ex, int ey)) = (strike.Places[0], strike.Places[1]);
        long wx = (ex - x) * 1000L / power.Length, wy = (ey - y) * 1000L / power.Length;
        for (int i = 0; i < World.Count; i++)
        {
            if (!World.Alive[i] || strike.Caught.Contains(World.IdOf(i))) continue;
            long dx = World.X[i] - x, dy = World.Y[i] - y, along = (dx * wx + dy * wy) / 1000, across = Math.Abs(dx * wy - dy * wx) / 1000, half = World.TypeOf(i).IsBuilding ? World.TypeOf(i).Wide * Map.CellSize / 2 : 0;
            if (along > run + half || along < run - WaveThick - half || across > power.Outer + half || !Reaches(i, along, top)) continue;
            strike.Caught.Add(World.IdOf(i));
            // What floats rides over it, and legs let most of it through.
            int percent = World.Kind[i] switch { Mover.Ship => 35, Mover.Hover => 60, Mover.Fixed when World.Legs[i] => 40, Mover.Fixed when World.TypeOf(i).OnWater => 50, _ => 100 };
            Hurt(strike, i, (long)(World.Kind[i] == Mover.Fixed ? power.Structures : power.Units) * percent);
        }
        // A bridge breaks when the wave stands higher than its road. Bridges have no ids, so they are remembered below 0.
        for (int n = 0; n < World.Bridges.Length; n++)
        {
            BridgePlan plan = World.Map.Bridges[n].Plan;
            long dx = (plan.From[0] + plan.To[0]) / 2 - x, dy = (plan.From[1] + plan.To[1]) / 2 - y, along = (dx * wx + dy * wy) / 1000, across = Math.Abs(dx * wy - dy * wx) / 1000;
            if (along < 0 || along > run || along < run - WaveThick || across > power.Outer || plan.Deck > top || strike.Caught.Contains(-2 - n)) continue;
            strike.Caught.Add(-2 - n);
            World.HurtBridge(n, power.Structures * 500L); // it pushes against the whole length
        }

        bool Reaches(int i, long along, int high)
        {
            if (World.Map.Floor[World.CellOf(i)] > high) return false; // on a bridge he stands on its road
            for (long at = 0; at < along; at += 8000)
            {
                int cell = Map.CellAt((int)(World.X[i] - wx * at / 1000), (int)(World.Y[i] - wy * at / 1000));
                if (World.Map.Ground[cell] > high + 400) return false;
            }
            return true;
        }
    }

    /// <summary>The hunters look for enemies of their player in the circle and dive at them. Who can shoot at aircraft brings some down.</summary>
    private void Hunt(Strike strike)
    {
        Power power = strike.Power;
        int side = Setup.Players[strike.Player].Side, tick = World.Tick;
        if (tick % 4 == 0)
            for (int i = 0; i < World.Count && strike.Hunters.Count > 0; i++)
            {
                if (!World.Alive[i] || World.Team[i] == side || !World.ShootsAtAircraft(i) || (tick / 4 + i) % 5 != 0) continue;
                int range = World.RangeOf(i), near = strike.Hunters.FindIndex(h => Within(h.X, h.Y, World.X[i], World.Y[i], range));
                if (near >= 0 && World.Random(100) < 70) strike.Hunters.RemoveAt(near);
            }
        for (int n = strike.Hunters.Count - 1; n >= 0; n--)
        {
            Hunter hunter = strike.Hunters[n];
            int target = hunter.Target >= 0 ? World.SlotOf(hunter.Target) : -1;
            // They do not all dive at once: each looks a while.
            if (target < 0 && tick >= strike.Hits + hunter.Turn * (power.Lasts * 2 / 3) / 1000) target = Prey(strike, hunter, side);
            (int gx, int gy) = target >= 0 ? (World.X[target], World.Y[target]) : Circle(strike, hunter, tick);
            long dx = gx - hunter.X, dy = gy - hunter.Y, far = Numbers.Sqrt(dx * dx + dy * dy);
            if (target >= 0 && far <= power.Speed + 1500)
            {
                strike.Hunters.RemoveAt(n);
                Blast(strike, gx, gy);
                continue;
            }
            int step = (int)Math.Min(far, target >= 0 ? power.Speed : power.Speed / 2);
            strike.Hunters[n] = hunter with { X = far == 0 ? hunter.X : hunter.X + (int)(dx * step / far), Y = far == 0 ? hunter.Y : hunter.Y + (int)(dy * step / far), Target = target >= 0 ? World.IdOf(target) : -1 };
        }
    }

    private static bool Within(int ax, int ay, int bx, int by, long reach) => (long)(ax - bx) * (ax - bx) + (long)(ay - by) * (ay - by) <= reach * reach;

    // The sixteen directions of a circle, 1000 long.
    private static readonly (int X, int Y)[] _round = [(1000, 0), (924, 383), (707, 707), (383, 924), (0, 1000), (-383, 924), (-707, 707), (-924, 383), (-1000, 0), (-924, -383), (-707, -707), (-383, -924), (0, -1000), (383, -924), (707, -707), (924, -383)];

    /// <summary>Where a hunter without prey flies: round and round.</summary>
    private static (int, int) Circle(Strike strike, Hunter hunter, int tick)
    {
        (int x, int y) = _round[(tick / 12 + hunter.Turn) % 16];
        int wide = strike.Power.Spread * (300 + hunter.Turn * 6 / 10) / 1000;
        return (strike.Places[0].X + x * wide / 1000, strike.Places[0].Y + y * wide / 1000);
    }

    /// <summary>The enemy in the circle that the fewest others dive at, the nearest of those. -1 when there is none.</summary>
    private int Prey(Strike strike, Hunter hunter, int side)
    {
        int best = -1;
        long least = long.MaxValue;
        for (int i = 0; i < World.Count; i++)
        {
            if (!World.Alive[i] || World.IsAboard(i) || World.Team[i] == side || World.DistanceTo(i, strike.Places[0].X, strike.Places[0].Y) > strike.Power.Spread) continue;
            int id = World.IdOf(i), others = 0;
            foreach (Hunter other in strike.Hunters) if (other.Target == id) others++;
            // As many as it needs to fall, and no more.
            int harm = World.Kind[i] == Mover.Fixed ? strike.Power.Structures : strike.Power.Units;
            if (others * harm * 100L >= World.Health[i]) continue;
            long dx = World.X[i] - hunter.X, dy = World.Y[i] - hunter.Y, score = Numbers.Sqrt(dx * dx + dy * dy) + others * 6000L;
            if (score < least) (least, best) = (score, i);
        }
        return best;
    }

    // ---- Fallout ----

    /// <summary>Whether fallout lies at a place: inside its circle, and where the sea has not been since.</summary>
    public bool IsPoisoned(Strike strike, int x, int y) =>
        strike.HasFallout(World.Tick) && Within(x, y, strike.Places[0].X, strike.Places[0].Y, strike.Power.Fallout - 1) && World.Map.Ground[Map.CellAt(x, y)] >= strike.Washed;

    private void Poison(Strike strike)
    {
        for (int i = 0; i < World.Count; i++)
        {
            if (!World.Alive[i] || World.Kind[i] == Mover.Fixed || !IsPoisoned(strike, World.X[i], World.Y[i])) continue;
            UnitType type = World.TypeOf(i);
            World.Harm(i, (long)type.Health * (type.Armour == Armour.Infantry ? DoseInfantry : DoseOthers) * DoseEvery / Tide.TicksPerSecond / 100, strike.Player);
        }
    }

    private void AddPowers(ref Hash hash)
    {
        hash.Add(_launched);
        foreach (Strike strike in Strikes)
        {
            foreach (int number in (ReadOnlySpan<int>)[strike.Number, strike.Power.Index, strike.Start, strike.Source, strike.Done, strike.Washed, strike.X, strike.Y, strike.WantX, strike.WantY, strike.Health]) hash.Add(number);
            foreach ((int x, int y) in strike.Places) hash.Add((long)x << 32 | (uint)y);
            foreach (Hit hit in strike.Stopped) hash.Add((long)hit.X << 32 | (uint)hit.Y);
            foreach (Hit hit in strike.Plan) { hash.Add(hit.Tick); hash.Add((long)hit.X << 32 | (uint)hit.Y); }
            foreach (Hunter hunter in strike.Hunters) { hash.Add((long)hunter.X << 32 | (uint)hunter.Y); hash.Add((long)hunter.Target << 32 | (uint)hunter.Health); }
            foreach (int caught in strike.Caught) hash.Add(caught);
        }
    }
}
