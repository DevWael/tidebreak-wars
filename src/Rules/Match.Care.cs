namespace TidebreakWars.Rules;

// What units do for their own good between two orders, where the match has to help them: it knows the red areas of the weapons of
// mass destruction, and where who is repaired. A computer looks after its units itself, see PowerMind and Builder.MendHurt.
public sealed partial class Match
{
    private const int CareEvery = 20;               // ticks
    /// <summary>Whoever may drive home for repairs does it below this share of his health, in percent.</summary>
    public const int HurtBelow = 45;
    private const int OutOfDanger = 6000;           // mm beyond the edge of a red area

    private void TakeCare()
    {
        if (World.Tick % CareEvery != 0) return;
        foreach (Strike strike in Strikes) if (World.Tick < strike.Ends) StepOut(strike);
        if (HasBases) for (int i = 0; i < World.Count; i++) if (World.Alive[i] && World.Cares[i]) MendHim(i);
    }

    /// <summary>Everybody hears the siren. Units of a person that have nothing else to do leave the red area, and come back when it is over.</summary>
    private void StepOut(Strike strike)
    {
        for (int i = 0; i < World.Count; i++)
        {
            if (!World.Alive[i] || World.Kind[i] == Mover.Fixed || Setup.Players[World.Player[i]].Computer != null || !World.MayStepOut(i) || FromDanger(strike, World.X[i], World.Y[i]) >= OutOfDanger) continue;
            if (strike.Player == World.Player[i] && strike.Power.Works == Works.Swarm) continue; // hunters know their own side
            if (WayOut(i, strike, OutOfDanger) is >= 0 and var way) World.StepOut(i, way, strike.Ends + CareEvery);
        }
    }

    /// <summary>The nearest place outside of a red area to which a unit can go in a straight line, or -1.</summary>
    internal int WayOut(int unit, Strike strike, int margin)
    {
        Mover mover = World.Kind[unit];
        int here = World.CellOf(unit);
        for (int far = 12_000; far <= 160_000; far += 12_000)
        {
            int best = -1, most = margin;
            for (int way = 0; way < 16; way++)
            {
                long x = Map.CentreX(here) + (long)World.WayX[way] * far / 1000, y = Map.CentreY(here) + (long)World.WayY[way] * far / 1000;
                if (x < 0 || y < 0 || x >= Map.Width * Map.CellSize || y >= Map.Height * Map.CellSize) continue;
                int cell = Map.CellAt((int)x, (int)y);
                if (FromDanger(strike, Map.CentreX(cell), Map.CentreY(cell)) is var safe && safe <= most) continue;
                if (Map.IsClosed(mover, cell, World.Tick) || Map.Region(mover, cell) != Map.Region(mover, here) || !Map.CanPark(mover, cell)) continue;
                (most, best) = (safe, cell);
            }
            if (best >= 0) return best;
        }
        return -1;
    }

    /// <summary>A hurt unit whose player allows it drives to the nearest building that repairs it, and back to its post when it is whole.</summary>
    private void MendHim(int i)
    {
        if (World.Kind[i] == Mover.Fixed || World.TypeOf(i).Jet) return; // jets go home by themselves
        if (World.IsGoneForRepairs(i)) { if (World.Health[i] >= World.TypeOf(i).Health * 100) World.BackFromRepairs(i); return; }
        if (World.Health[i] >= (long)World.TypeOf(i).Health * HurtBelow || !World.MayGoForRepairs(i) || IsAtFactory(i)) return;
        int factory = -1;
        long nearest = long.MaxValue;
        for (int f = 0; f < World.Count; f++)
        {
            if (!World.Alive[f] || World.Kind[f] != Mover.Fixed || World.Team[f] != World.Team[i] || World.IsStopped(f) || !World.TypeOf(i).MadeBy.Contains(World.Type[f])) continue;
            if (World.DistanceBetween(i, f) is var far && far < nearest) (nearest, factory) = (far, f);
        }
        if (factory < 0) return;
        // Beside it, on the side where the unit is, and not in front of its door.
        int aside = (World.TypeOf(factory).Wide / 2 + 5) * (World.X[i] < World.X[factory] ? -1 : 1), x = Math.Clamp(World.CellOf(factory) % Map.Width + aside, 0, Map.Width - 1);
        World.GoForRepairs(i, World.CellOf(factory) / Map.Width * Map.Width + x);
    }
}
