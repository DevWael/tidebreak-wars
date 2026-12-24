namespace TidebreakWars.Rules;

// What weapons of mass destruction need from the world: harm that no weapon of a unit does.
public sealed partial class World
{
    /// <summary>Takes health away, in 1/100 of a hit point. Whoever has none left is lost in battle.</summary>
    internal void Harm(int i, long amount)
    {
        if (!Alive[i] || amount <= 0) return;
        Health[i] = (int)Math.Max(0, Health[i] - amount);
        _lastHit[i] = Tick;
        Nerve[i] = Math.Max(100, Nerve[i] - (int)Math.Min(400, amount * 60 / (TypeOf(i).Health * 100L)));
        if (Health[i] > 0) return;
        if (Kind[i] != Mover.Fixed) LostInBattle[Team[i]]++;
        Shake(i);
        Destroy(i, EventKind.Destroyed);
    }

    // The tick from which it can aim again. It lies a few ticks ahead at most, so nobody who gets the slot later inherits it.
    private readonly int[] _blindUntil;
    internal int BlindUntil(int i) => _blindUntil[i];

    /// <summary>It sees nothing to shoot at for some ticks: a sandstorm is around it.</summary>
    internal void Blind(int i, int ticks) => _blindUntil[i] = Math.Max(_blindUntil[i], Tick + ticks);

    /// <summary>Whether a unit or a defence can hit what flies, now.</summary>
    internal bool ShootsAtAircraft(int i) => TypeOf(i).Damage > 0 && TypeOf(i).Prefers[(int)Armour.Air] > 0 && !Offline[i] && !NoPower[i] && Tick >= _blindUntil[i] && !(Kind[i] == Mover.Land && IsCaught(i));

    /// <summary>The distance from a place to a unit, or to the walls of a building, in mm.</summary>
    public int DistanceTo(int i, int x, int y)
    {
        long dx = Math.Abs((long)X[i] - x), dy = Math.Abs((long)Y[i] - y);
        UnitType type = TypeOf(i);
        if (type.IsBuilding) (dx, dy) = (Math.Max(0, dx - type.Wide * Map.CellSize / 2), Math.Max(0, dy - type.Deep * Map.CellSize / 2));
        return Numbers.Sqrt(dx * dx + dy * dy);
    }
}
