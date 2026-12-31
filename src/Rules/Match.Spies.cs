namespace TidebreakWars.Rules;

/// <summary>What a spy gets out of a building. Money: he takes it. Power: all of it is out. Map: the small map stands still. Eyes: his side sees the base and what it makes.
/// Unit: the next one that this building makes is his. Clock: the big weapon begins again.</summary>
public enum Loot : byte { None, Money, Power, Map, Eyes, Unit, Clock }

/// <summary>A theft that still works.</summary>
/// <param name="Building">The id of the building.</param>
/// <param name="Amount">For Money: how much.</param>
public readonly record struct Theft(Loot What, byte Thief, byte Victim, int Building, int Since, int Until, int Amount);

// What follows when a spy has robbed a building: see docs/spies.md.
public sealed partial class Match
{
    public const int StolenMoney = 800, DarkTicks = 30 * Tide.TicksPerSecond, FrozenTicks = 45 * Tide.TicksPerSecond, EyesTicks = 60 * Tide.TicksPerSecond, UnitTicks = 90 * Tide.TicksPerSecond;
    private const int ToldFor = 5 * Tide.TicksPerSecond, EyesAround = 16_000;

    /// <summary>All thefts that still work, the oldest first. What is over at once stays for a moment, so that it can be told.</summary>
    public readonly List<Theft> Thefts = [];

    /// <summary>What a kind of building gives.</summary>
    public static Loot LootOf(UnitType type) => type.IsOfPlace ? Loot.None : type.Role switch
    {
        Role.GoldRefinery or Role.OilRefinery or Role.Extractor => Loot.Money,
        Role.Power => Loot.Power,
        Role.Tech => Loot.Map,
        Role.Command => Loot.Eyes,
        Role.Barracks or Role.Factory or Role.Yard or Role.Airfield => Loot.Unit,
        Role.Silo or Role.NationalWeapon => Loot.Clock,
        _ => Loot.None,
    };

    /// <summary>Whether spies belong into this match: only where bases of players stand against each other.</summary>
    public bool HasSpies => HasBases && Setup.Mission == null && Survival == null && Isle == null;

    private bool Suffers(int player, Loot what)
    {
        foreach (Theft theft in Thefts) if (theft.What == what && theft.Victim == player && World.Tick < theft.Until) return true;
        return false;
    }

    /// <summary>All power of a player is out.</summary>
    public bool IsDark(int player) => Thefts.Count > 0 && Suffers(player, Loot.Power);
    /// <summary>Ticks until it is back, or 0.</summary>
    public int DarkLeft(int player)
    {
        int until = World.Tick;
        foreach (Theft theft in Thefts) if (theft.What == Loot.Power && theft.Victim == player) until = Math.Max(until, theft.Until);
        return until - World.Tick;
    }
    /// <summary>The small map of a player stands still.</summary>
    public bool IsMapFrozen(int player) => Thefts.Count > 0 && Suffers(player, Loot.Map);
    /// <summary>A side sees what a player builds.</summary>
    public bool IsWatched(int player, int side)
    {
        foreach (Theft theft in Thefts) if (theft.What == Loot.Eyes && theft.Victim == player && World.SideOf(theft.Thief) == side && World.Tick < theft.Until) return true;
        return false;
    }
    /// <summary>Who gets the next unit of a building, or -1.</summary>
    public int ThiefAt(int building)
    {
        foreach (Theft theft in Thefts) if (theft.What == Loot.Unit && theft.Building == World.IdOf(building) && World.Tick < theft.Until) return theft.Thief;
        return -1;
    }

    private void RunSpies()
    {
        foreach ((int building, int spy) in World.Thefts) if (World.Alive[building] && World.Team[building] != World.Team[spy]) Steal(building, World.Player[spy]);
        World.Thefts.Clear();
        if (Thefts.Count == 0) return;
        Thefts.RemoveAll(t => World.Tick >= t.Until);
        if (World.Tick % Tide.TicksPerSecond != 0) return;
        foreach (Theft theft in Thefts)
        {
            if (theft.What != Loot.Eyes) continue;
            for (int i = 0; i < World.Count; i++)
                if (World.Alive[i] && World.Player[i] == theft.Victim && World.Kind[i] == Mover.Fixed) World.Views[World.SideOf(theft.Thief)].Light(-1, World.X[i], World.Y[i], TeamView.Tower, EyesAround, World.Tick + Tide.TicksPerSecond + 1);
        }
    }

    private void Steal(int building, byte thief)
    {
        byte victim = World.Player[building];
        Loot what = LootOf(World.TypeOf(building));
        int amount = 0, lasts = what switch { Loot.Power => DarkTicks, Loot.Map => FrozenTicks, Loot.Eyes => EyesTicks, Loot.Unit => UnitTicks, _ => ToldFor };
        if (what == Loot.None) return;
        if (what == Loot.Money)
        {
            // The thief gets all of it, also from somebody who has just spent his last money.
            amount = StolenMoney;
            Players[victim].Money -= Math.Min(amount, Players[victim].Money);
            Players[thief].Money += amount;
        }
        if (what == Loot.Clock) Players[victim].Charge = 0;
        Thefts.RemoveAll(t => t.What == what && t.Building == World.IdOf(building));
        Thefts.Add(new Theft(what, thief, victim, World.IdOf(building), World.Tick, World.Tick + lasts, amount));
        Tell(EventKind.Robbed, building, thief, World.X[building], World.Y[building]);
    }

    /// <summary>The unit that a building has just made goes to whoever has robbed it.</summary>
    private bool GoesToThief(int maker, int unit)
    {
        if (Thefts.Count == 0 || ThiefAt(maker) is not (>= 0 and var thief) || World.TypeOf(unit).IsGiant) return false;
        Thefts.RemoveAll(t => t.What == Loot.Unit && t.Building == World.IdOf(maker));
        World.ChangeHands(unit, (byte)thief);
        int home = World.Map.Home(World.StartOf(thief), World.Kind[unit]);
        World.Give(new Command((byte)thief, OrderKind.Move, home, -1, [World.IdOf(unit)]));
        Tell(EventKind.UnitStolen, unit, thief, World.X[unit], World.Y[unit]);
        return true;
    }

    private void AddSpies(ref Hash hash)
    {
        foreach (Theft theft in Thefts) { hash.Add((long)theft.What << 48 | (long)theft.Thief << 40 | (long)theft.Victim << 32 | (uint)theft.Building); hash.Add((long)theft.Since << 32 | (uint)theft.Until); }
    }
}
