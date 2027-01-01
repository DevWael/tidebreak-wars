namespace TidebreakWars.Rules;

// Somebody has to stand in front. A duel does not show it: a main tank by itself is no better for its money than others, and it is slow. But for the same money
// an army of long guns with tanks before them beats the long guns alone by far, and two fifths in front is the best of all mixtures. docs/main-tanks.md.
public sealed partial class Builder
{
    private const int ForGuns = 67, ForOthers = 33; // percent of the price of those behind that should stand in front of them: long guns need it most, and who is quick gets away
    private const int LeastFront = 1250;            // brine-fire: while less than one tank is wanted nobody needs a front yet
    private const int ShortGun = 70_000;            // mm: who reaches further stands behind. As in World.RankOf

    private int _openFront;                         // how much of the front is missing, in percent of the whole front

    /// <summary>Hard, with a short gun, and made for the ground: the others can stand behind it.</summary>
    private static bool StandsInFront(UnitType unit) => unit is { Mover: Mover.Land or Mover.Hover, Armour: Armour.Heavy, IsBuilding: false, Damage: > 0, Single: false } && unit.Range < ShortGun && unit.Role != Role.GoldTruck;

    /// <summary>Counts who stands in front and who needs somebody there.</summary>
    private void CountFront()
    {
        _openFront = 0;
        if (!Has(Thought.Fronts)) return;
        long front = 0, wanted = 0;
        foreach (UnitType type in _world.Types.All)
        {
            if (type.IsBuilding || type.Damage == 0 || type.Role == Role.GoldTruck || type.Mover is Mover.Ship or Mover.Air) continue;
            long cost = _have[type.Index] + (_grows ? (long)_ordered[type.Index] * type.Cost : 0);
            if (StandsInFront(type)) front += cost; else wanted += cost * (type.Range >= ShortGun ? ForGuns : ForOthers) / 100;
        }
        if (wanted < LeastFront) return;
        _openFront = (int)Math.Max(0, 100 - front * 100 / wanted);
    }

    /// <summary>
    /// What a place in front adds to the worth of a unit, in percent: what it keeps alive behind it. The more health for the money, the more that is. The main tank
    /// has it in full, and whoever has a trick of his own besides a part: he is dearer than his armour.
    /// </summary>
    private int InFront(UnitType unit)
    {
        if (_openFront == 0 || !StandsInFront(unit)) return 100;
        int hard = Math.Clamp(unit.Health * 100 / unit.Cost, 80, 150);
        return 100 + _openFront * hard / 100 * (unit.Role == Role.Tank ? MainTank : OtherTank) / 100;
    }

    /// <summary>For tests.</summary>
    internal int FrontNow(UnitType unit) { Consider(); CountFront(); return InFront(unit); }

    private const int MainTank = 70, OtherTank = 20;
}
