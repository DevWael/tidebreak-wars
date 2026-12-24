namespace TidebreakWars.Rules;

// Weapons of mass destruction: how they charge, who may use them, and what they do. Everybody hears of them, sees where the
// building stands and how long it still needs, and gets a warning before each hit. See docs/countries.md.
public sealed partial class Match
{
    private const int RevealRange = 22_000;     // mm around the building that everybody sees
    private const int CommandKeeps = 20;        // percent of its health that a command building keeps in the worst strike
    private const int FalloutEvery = 10;        // ticks between two doses
    private const int DoseInfantry = 400, DoseOthers = 130; // of the full health in a second, in 1/10000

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
    public int Countdown(int player) => PowersOf(player).Any() ? ChargeNeeded(player) - Players[player].Charge : -1;

    /// <summary>The countdown stands still: too little power, or the sea has stopped the building.</summary>
    public bool IsHeld(int player) => Players[player].LowPower || PowersOf(player).All(i => World.Offline[i]);

    /// <summary>Whether a player can strike with a type of building now.</summary>
    public bool CanStrike(int player, int type) => Countdown(player) == 0 && !IsHeld(player) && PowersOf(player).Any(i => World.Type[i] == type && !World.Offline[i]);

    /// <summary>A player has one of each weapon of mass destruction at most, those in his queue included.</summary>
    private bool HasTheOne(int player, int type)
    {
        if (Power.Of(World.Types[type]) == null) return false;
        foreach (Job job in Players[player].Queue) if (job.Type == type) return true;
        for (int i = 0; i < World.Count; i++) if (World.Type[i] == type && Owns(player, i)) return true;
        return false;
    }

    // ---- Orders ----

    private void Launch(Command order)
    {
        if (order.Cell is < 0 or >= Map.Cells || order.Type < 0 || order.Type >= World.Types.Count || !CanStrike(order.Player, order.Type)) return;
        Power power = Power.Of(World.Types[order.Type])!;
        PlayerState player = Players[order.Player];
        int source = PowersOf(order.Player).First(i => World.Type[i] == order.Type && !World.Offline[i]);
        player.Charge = 0;
        player.Strikes++;
        Strikes.Add(new Strike(_launched++, power, order.Player, World.Tick, World.IdOf(source), [(Map.CentreX(order.Cell), Map.CentreY(order.Cell))]));
        Tell(EventKind.Launched, order.Player, order.Type, Map.CentreX(order.Cell), Map.CentreY(order.Cell));
    }

    private void Steer(Command order) { }

    // ---- Every tick ----

    private void RunPowers()
    {
        if (!HasBases) return;
        for (int p = 0; p < Players.Length; p++) Charge(p);
        for (int n = Strikes.Count - 1; n >= 0; n--) if (!Run(Strikes[n])) Strikes.RemoveAt(n);
    }

    private void Charge(int p)
    {
        PlayerState player = Players[p];
        int count = 0;
        foreach (int i in PowersOf(p))
        {
            count++;
            // Its place is no secret. A light that comes from above also shows it behind a hill.
            if (World.Tick % Tide.TicksPerSecond == 0) World.Views[1 - World.Team[i]].Light(World.X.Length + 1000 + i, World.X[i], World.Y[i], TeamView.FromAbove, RevealRange, World.Tick + Tide.TicksPerSecond + 1);
        }
        if (count == 0) { player.Charge = 0; return; }
        if (player.Charge >= ChargeNeeded(p) || IsHeld(p)) return;
        if (++player.Charge == ChargeNeeded(p)) Tell(EventKind.PowerReady, p, World.Type[PowersOf(p).First()]);
    }

    /// <summary>One tick of a strike. Returns whether there is more to come.</summary>
    private bool Run(Strike strike)
    {
        Power power = strike.Power;
        int age = World.Tick - strike.Start;
        // Whoever destroys the silo in the last moment, before the missile has left it, stops the strike.
        if (age < power.Leaves && World.SlotOf(strike.Source) < 0) { Tell(EventKind.CalledOff, strike.Player, World.Types.Find(power.Id), strike.Places[0].X, strike.Places[0].Y); return false; }
        if (age < power.Warning) return true;
        if (strike.Done < power.Shots)
        {
            Blast(strike, strike.Places[0].X, strike.Places[0].Y);
            strike.Done++;
        }
        if (!strike.HasFallout(World.Tick)) return strike.Done < power.Shots;
        strike.Washed = Math.Max(strike.Washed, Tide.Level(World.Tick));
        if (World.Tick % FalloutEvery == 0) Poison(strike);
        return true;
    }

    /// <summary>One hit. It asks nobody whose side he is on.</summary>
    private void Blast(Strike strike, int x, int y)
    {
        for (int i = 0; i < World.Count; i++)
        {
            if (!World.Alive[i]) continue;
            UnitType type = World.TypeOf(i);
            int harm = strike.Power.HarmAt(World.DistanceTo(i, x, y), type.IsBuilding);
            if (harm == 0) continue;
            long most = long.MaxValue;
            // A healthy command building outlives every strike.
            if (type.Makes.Contains(type.Index)) most = type.Health * (100L - CommandKeeps);
            World.Harm(i, Math.Min(harm * 100L * (World.Legs[i] ? 4 : 3) / 3, most));
        }
        if (World.KeepEvents) World.Events.Add(new Event(EventKind.Struck, strike.Number, World.Types.Find(strike.Power.Id), x, y));
    }

    /// <summary>Whether fallout lies at a place: inside its circle, and where the sea has not been since.</summary>
    public bool IsPoisoned(Strike strike, int x, int y)
    {
        long dx = x - strike.Places[0].X, dy = y - strike.Places[0].Y, reach = strike.Power.Fallout;
        return strike.HasFallout(World.Tick) && dx * dx + dy * dy < reach * reach && World.Map.Ground[Map.CellAt(x, y)] >= strike.Washed;
    }

    private void Poison(Strike strike)
    {
        for (int i = 0; i < World.Count; i++)
        {
            if (!World.Alive[i] || World.Kind[i] == Mover.Fixed || !IsPoisoned(strike, World.X[i], World.Y[i])) continue;
            UnitType type = World.TypeOf(i);
            World.Harm(i, (long)type.Health * (type.Armour == Armour.Infantry ? DoseInfantry : DoseOthers) * FalloutEvery / Tide.TicksPerSecond / 100);
        }
    }

    private void AddPowers(ref Hash hash)
    {
        hash.Add(_launched);
        foreach (Strike strike in Strikes) { hash.Add(strike.Number); hash.Add(strike.Start); hash.Add(strike.Source); hash.Add(strike.Done); hash.Add(strike.Washed); foreach ((int x, int y) in strike.Places) hash.Add((long)x << 32 | (uint)y); }
    }
}
