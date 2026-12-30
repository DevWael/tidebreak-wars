namespace TidebreakWars.Rules;

/// <summary>What a player could have built against a type: for the table after a match that he has lost.</summary>
public static class Counters
{
    private const int Minute = 60 * Tide.TicksPerSecond;

    /// <summary>The unit of his own that does most against a type for its money, or -1 when he has none.</summary>
    public static int To(Match match, int player, int enemy)
    {
        Catalogue types = match.World.Types;
        UnitType foe = types[enemy];
        int best = -1;
        long most = 0;
        foreach (UnitType unit in types.All)
        {
            // Ships come to nobody who stands on land, and what is gone after one shot is no army.
            if (unit.IsBuilding || unit.IsSnare || unit.IsGiant || unit.OfGiants || unit.OneWay || unit.Cost <= 0 || unit.Tab == Tab.None || unit.Repairs || unit.Index == enemy || !match.IsFor(player, unit.Index)) continue;
            if (unit.Mover == Mover.Ship && foe.Mover != Mover.Ship || foe.Dives > 0 && unit.Sonar == 0) continue;
            if (unit.Mover == Mover.Air && foe.Mover is not (Mover.Air or Mover.Ship)) continue; // it dies of what stands beside it, and that no duel shows
            long gain = Rate(types, unit, foe), loss = Rate(types, foe, unit);
            if (foe.IsBuilding && gain > 0)
            {
                // A turret does not come after whoever shoots from further away: he is always the best answer to it.
                if (types.GunFor(foe.Index, unit.Index) is not { } theirs)
                {
                    if (foe.Hits.Where((share, armour) => share > 0 && armour != (int)Armour.Air).Any()) continue; // another turret beside it hits him
                    loss = 0;
                }
                else if (types.GunFor(unit.Index, foe.Index)!.Range > theirs.Range) (gain, loss) = (gain * 4, 0);
            }
            if (gain == 0) continue;
            long score = 1000 * gain / (gain + Math.Max(loss, gain / 8) + 1) * Math.Min(gain, 3000) / 3000;
            if (score > most) (best, most) = (unit.Index, score);
        }
        return best;
    }

    /// <summary>What one type destroys of another in a minute, in thousandths of what it costs itself. Who reaches further shoots longer.</summary>
    internal static long Rate(Catalogue types, UnitType from, UnitType to)
    {
        if (types.GunFor(from.Index, to.Index) is not { } gun) return 0;
        long harm = types.Blow(from.Index, to.Index) * (long)gun.HitChance / 100 * Minute / Math.Max(1, from.NeedsPad ? (from.RearmTicks + Minute / 3) / Math.Max(1, from.Ammo) : gun.Reload);
        if (from.Crushes && to.Mover == Mover.Foot) harm *= 2;
        int far = types.GunFor(to.Index, from.Index)?.Range ?? gun.Range;
        return harm * Math.Max(100, to.Cost) / Math.Max(1, to.Health) * 10 / Math.Max(100, from.Cost) * Math.Clamp(gun.Range * 100L / Math.Max(1, far), 40, 130) / 100;
    }
}
