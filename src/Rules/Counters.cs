namespace TidebreakWars.Rules;

/// <summary>What a player could have built against a type: for the table after a match that he has lost.</summary>
public static class Counters
{
    private const int Minute = 60 * Tide.TicksPerSecond;

    private const int Stake = 6000;      // brine-fire on each side of a trial
    private const int Tried = 12;        // of those that look best on paper

    /// <summary>
    /// The unit of his own that does most against a type for its money, or -1 when he has none. What looks best on paper fights it out: blast, speed and
    /// reach decide more than the numbers say. That takes a second or two, so it is nothing for the thread that draws.
    /// </summary>
    public static int To(Match match, int player, int enemy)
    {
        Catalogue types = match.World.Types;
        UnitType foe = types[enemy];
        var known = new List<(long Score, int Type)>();
        foreach (UnitType unit in types.All)
        {
            // Ships come to nobody who stands on land, and what is gone after one shot is no army.
            if (unit.IsBuilding || unit.IsSnare || unit.IsGiant || unit.OfGiants || unit.OneWay || unit.Cost <= 0 || unit.Tab == Tab.None || unit.Repairs || unit.Index == enemy || !match.IsFor(player, unit.Index)) continue;
            if (unit.Mover == Mover.Ship && foe.Mover != Mover.Ship || foe.Dives > 0 && unit.Sonar == 0) continue;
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
            if (gain > 0) known.Add((1000 * gain / (gain + Math.Max(loss, gain / 8) + 1) * Math.Min(gain, 3000) / 3000, unit.Index));
        }
        known.Sort((a, b) => b.Score != a.Score ? b.Score.CompareTo(a.Score) : a.Type - b.Type);
        // At sea and between jets it cannot be tried out on a piece of land.
        if (foe.Mover == Mover.Ship || foe.NeedsPad || foe.Jet) return known.Count > 0 ? known[0].Type : -1;
        // Aircraft die of what stands beside it, and that no duel shows: they are the answer to aircraft, and else only when there is no other.
        bool flies = foe.Mover == Mover.Air;
        return Best(known.Where(k => flies || types[k.Type].Mover != Mover.Air)) is >= 0 and var best ? best : flies ? known.Count > 0 ? known[0].Type : -1 : Best(known.Where(k => types[k.Type].Mover == Mover.Air));

        int Best(IEnumerable<(long Score, int Type)> some)
        {
            var tried = new List<(int Lead, int Type)>();
            foreach ((_, int unit) in some.Where(k => !types[k.Type].NeedsPad && !types[k.Type].Jet).Take(Tried)) tried.Add((Lead(unit, 130_000), unit));
            // One fight can be luck. The two best have another one from elsewhere.
            (int most, int type) = (0, -1);
            foreach ((int lead, int unit) in tried.Where(t => t.Lead > 0).OrderByDescending(t => t.Lead).Take(2).ToArray())
                if (lead + Lead(unit, 160_000) is var both && both > most) (most, type) = (both, unit);
            return type;

            int Lead(int unit, int apart) { (int mine, int theirs) = Duel(types, unit, enemy, apart); return mine - theirs; }
        }
    }

    /// <summary>Two armies of one type each, for the same money, on open ground. What is left of each of them, in percent.</summary>
    internal static (int Mine, int Theirs) Duel(Catalogue types, int answer, int enemy, int apart)
    {
        var map = new Map(Map.WaddenSea, 1, MatchMode.Bases);
        var world = new World(1, 200, WorldSettings.WithBases, types, map: map);
        int[] ground = [.. Enumerable.Range(0, map.Cells).Where(c => map.Has(c) && map.CanPark(Mover.Land, c) && map.NeverCloses(Mover.Land, c))];
        int here = map.Home(0, Mover.Land), there = ground.MinBy(c => Math.Abs(map.Between(c, here) - (long)apart * apart));
        int[] mine = Put(answer, 0, here), theirs = Put(enemy, 1, there);
        world.OpenEyes(mapKnown: true, light: true);
        world.Give(new Command(0, OrderKind.AttackMove, there, -1, [.. mine.Select(world.IdOf)]));
        if (!types[enemy].IsBuilding) world.Give(new Command(1, OrderKind.AttackMove, here, -1, [.. theirs.Select(world.IdOf)]));
        for (int t = 0; t < 2 * Minute && mine.Any(i => world.Alive[i]) && theirs.Any(i => world.Alive[i]); t++) world.Step();
        return (Left(mine), Left(theirs));

        int Left(int[] units) => units.Sum(i => world.Alive[i] ? world.Health[i] / types[world.Type[i]].Health : 0) / units.Length;

        int[] Put(int type, byte side, int place)
        {
            var cells = new List<int>();
            foreach (int c in ground.OrderBy(c => map.Between(c, place)))
            {
                if (cells.Count >= Math.Max(1, Stake / Math.Max(100, types[type].Cost))) break;
                if (cells.TrueForAll(o => map.Between(o, c) > 60_000_000)) cells.Add(c);
            }
            return [.. cells.Select(c => world.Add(type, side, c))];
        }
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
