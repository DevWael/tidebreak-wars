namespace TidebreakWars.Rules;

// Salvage: what the sea washes onto the flats and what lost units leave behind. Any unit on land collects it by standing
// on it, as it takes a vent, and only while it lies dry: a ship sunk at Flood is money for tanks at Ebb.
public sealed partial class Match
{
    public const int SalvageRadius = 12_000, WreckRadius = 7_000; // mm
    public const int FieldFull = 1500;          // brine-fire in a whole field
    private const int FieldGrows = 1000;        // what the sea adds every eight minutes, the time of a normal tide
    private const int CollectEvery = 4, CollectPart = 5; // 25 a second
    private const int WreckPercent = 15, WreckCools = 5 * Tide.TicksPerSecond, MostWrecks = 80;

    /// <summary>What a lost unit is worth to whoever gets there first.</summary>
    /// <param name="From">The tick from which it can be taken: it has to burn out first.</param>
    public readonly record struct Wreck(int X, int Y, int Amount, int From);

    /// <summary>What is left in each salvage field of the map.</summary>
    public int[] Fields { get; private set; } = [];
    public readonly List<Wreck> Wrecks = [];
    private readonly int[] _near = new int[World.MostPlayers];

    /// <summary>
    /// Whether a field lies dry, so that it can be collected. When the sea stands high for the whole match it never would, so
    /// then everything floats, and hovercraft fish it out.
    /// </summary>
    public bool IsDry(int cell, int tick) => Setup.Sea == SeaSpeed.HighWater || !World.Map.IsClosed(Mover.Land, cell, tick);

    /// <summary>What can lie in one field. The sea brings the same in a minute at every speed (also a sea that stands still washes salvage ashore), so with a longer Flood more gathers under it.</summary>
    public int FieldHolds => FieldFull * World.Map.Clock.Slower;

    private void CollectSalvage()
    {
        int tick = World.Tick;
        if (tick > 0 && tick % Tide.Cycle == Tide.FallingAt) for (int f = 0; f < Fields.Length; f++) Fields[f] = Math.Min(FieldHolds, Fields[f] + FieldGrows);
        if (tick % CollectEvery != 0) return;
        for (int f = 0; f < Fields.Length; f++)
        {
            int cell = World.Map.Salvage[f];
            if (Fields[f] == 0 || !IsDry(cell, tick) || Finder(Map.CentreX(cell), Map.CentreY(cell), SalvageRadius) is not (>= 0 and var player)) continue;
            int part = Math.Min(CollectPart, Fields[f]);
            Fields[f] -= part;
            Players[player].Owe(part * Players[player].Bonus.Income * (60 * Tide.TicksPerSecond), Source.Salvage);
        }
        for (int n = Wrecks.Count - 1; n >= 0; n--)
        {
            Wreck wreck = Wrecks[n];
            if (tick - wreck.From > World.Map.Clock.Cycle) { Wrecks.RemoveAt(n); continue; } // sand and sea have covered it
            if (tick < wreck.From || !IsDry(Map.CellAt(wreck.X, wreck.Y), tick) || Finder(wreck.X, wreck.Y, WreckRadius) is not (>= 0 and var player)) continue;
            int amount = wreck.Amount * Players[player].Bonus.Income / 100;
            Players[player].Earn(amount, tick, Source.Salvage);
            Tell(EventKind.Salvaged, player, amount, wreck.X, wreck.Y);
            Wrecks.RemoveAt(n);
        }
    }

    /// <summary>The player who has most units at a place, or -1 when nobody is there, or both sides. Allies with equally many take turns.</summary>
    private int Finder(int x, int y, long radius)
    {
        Array.Clear(_near);
        int side = -1;
        for (int i = 0; i < World.Count; i++)
        {
            long dx = x - World.X[i], dy = y - World.Y[i];
            if (dx * dx + dy * dy > radius * radius) continue; // nearly all, so it comes first
            if (!World.Alive[i] || World.Kind[i] is Mover.Fixed or Mover.Ship or Mover.Air || World.IsCopy(i) || World.IsBelow(i) || World.IsAboard(i)) continue;
            if (side >= 0 && side != World.Team[i]) return -1;
            side = World.Team[i];
            _near[World.Player[i]]++;
        }
        if (side < 0) return -1;
        int best = 0;
        int most = _near.Max(), turn = World.Tick / CollectEvery % _near.Count(n => n == most);
        while (_near[best] < most || turn-- > 0) best++;
        return best;
    }

    /// <summary>Units that were lost since the last tick leave a wreck.</summary>
    private void LeaveWrecks()
    {
        foreach ((int type, int x, int y) in World.Lost)
        {
            if (Wrecks.Count == MostWrecks) Wrecks.RemoveAt(0);
            Wrecks.Add(new Wreck(x, y, World.Types[type].Cost * WreckPercent / 100 + GoldIn(type, x, y), World.Tick + WreckCools));
        }
        World.Lost.Clear();
    }
}
