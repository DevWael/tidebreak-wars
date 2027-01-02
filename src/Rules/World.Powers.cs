namespace TidebreakWars.Rules;

// What weapons of mass destruction need from the world: harm that no weapon of a unit does.
public sealed partial class World
{
    /// <summary>Takes health away, in 1/100 of a hit point. Whoever has none left is lost in battle.</summary>
    /// <param name="by">The player who does it.</param>
    internal void Harm(int i, long amount, int by = -1)
    {
        if (!Alive[i] || amount <= 0 || IsBelow(i) || IsAboard(i) || _hasTransports && _landsAt[i] != 0 && _setOffAt[i] == Tick || TruceReach > 0 && InTruce(i)) return; // what hit his transport does not hit him again in the same moment
        if (BehindGates(i) != i) return; // what falls on both has hit the building already
        if (IsCopy(i)) { Fade(i); return; }
        if (IsGiant(i) && (amount = Batter(i, -1, Math.Min(amount, TypeOf(i).Health * MostOfGiant))) <= 0) return;
        if (OfIsle(i) && (amount = OnIsle(i, Math.Min(amount, TypeOf(i).Health * MostOfPart * (long)Isle!.Level.Tough / 100))) <= 0) return;
        Health[i] = (int)Math.Max(0, Health[i] - amount);
        _lastHit[i] = Tick;
        Nerve[i] = Math.Max(100, Nerve[i] - (int)Math.Min(400, amount * 60 / (TypeOf(i).Health * 100L)));
        if (Health[i] > 0) return;
        if (IsGiant(i)) { Fell(i, -1, by); return; }
        if (Kind[i] != Mover.Fixed) CountLoss(LostInBattle, i);
        Shake(i);
        if (TypeOf(i).Breaks >= 0) BreakUp(i);
        Destroy(i, EventKind.Destroyed, by);
    }

    private readonly int[] _blindUntil;     // the tick from which it can aim again

    /// <summary>It sees nothing to shoot at for some ticks: a storm of ash is around it.</summary>
    internal void Blind(int i, int ticks) => _blindUntil[i] = Math.Max(_blindUntil[i], Tick + ticks);

    /// <summary>Whether a unit or a defence can hit what flies, now.</summary>
    internal bool ShootsAtAircraft(int i) => TypeOf(i).Damage > 0 && TypeOf(i).Prefers[(int)Armour.Air] > 0 && !IsAboard(i) && !IsStopped(i) && !NoPower[i] && Tick >= _blindUntil[i] && !(Kind[i] == Mover.Land && IsCaught(i));

    /// <summary>The distance from a place to a unit, or to the walls of a building, in mm.</summary>
    public int DistanceTo(int i, int x, int y)
    {
        long dx = Math.Abs((long)X[i] - x), dy = Math.Abs((long)Y[i] - y);
        UnitType type = TypeOf(i);
        if (type.IsBuilding) (dx, dy) = (Math.Max(0, dx - type.Wide * Map.CellSize / 2), Math.Max(0, dy - type.Deep * Map.CellSize / 2));
        return Numbers.Sqrt(dx * dx + dy * dy);
    }
}
