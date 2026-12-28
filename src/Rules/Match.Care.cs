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
        foreach (Strike strike in Strikes) if (World.Tick < OverAt(strike)) StepOut(strike);
        if (HasBases) for (int i = 0; i < World.Count; i++) if (World.Alive[i] && (World.Cares[i] || World.IsGoneForRepairs(i))) MendHim(i);
    }

    /// <summary>When a strike and what it leaves in the air are over.</summary>
    private static int OverAt(Strike strike) => Math.Max(strike.Ends, strike.Power.Fallout > 0 ? strike.Hits + strike.Power.FalloutLasts : 0);

    /// <summary>Everybody hears the siren. Units of a person that have nothing else to do leave the red area, and come back when it is over.</summary>
    private void StepOut(Strike strike)
    {
        for (int i = 0; i < World.Count; i++)
        {
            if (!World.Alive[i] || World.Kind[i] == Mover.Fixed || Setup.Players[World.Player[i]].Computer != null || !World.MayStepOut(i) || IsHauling(i) || FromDanger(strike, World.X[i], World.Y[i]) >= OutOfDanger) continue;
            if (strike.Player == World.Player[i] && strike.Power.Works == Works.Swarm) continue; // hunters know their own side
            if (Falls(strike) && strike.Plan.Count > 0 && StopsMissiles(i, strike)) continue; // air defence stays while there is something to shoot down
            if (WayOut(i, strike, OutOfDanger) is >= 0 and var way) World.StepOut(i, way, OverAt(strike) + CareEvery);
        }
    }

    /// <summary>The nearest place outside of a red area to which a unit can go in a straight line, or -1.</summary>
    internal int WayOut(int unit, Strike strike, int margin) => WayOut(unit, (x, y) => FromDanger(strike, x, y), margin);

    /// <param name="danger">How far a place is from what is dangerous, in mm.</param>
    internal int WayOut(int unit, Func<int, int, int> danger, int margin)
    {
        Mover mover = World.Kind[unit];
        int here = World.CellOf(unit);
        for (int far = 12_000; far <= 160_000; far += 12_000)
        {
            int best = -1, most = margin;
            for (int n = 0; n < 16; n++)
            {
                int way = World.Turned(unit, n);          // the same for both sides
                long x = Map.CentreX(here) + (long)World.WayX[way] * far / 1000, y = Map.CentreY(here) + (long)World.WayY[way] * far / 1000;
                if (x < 0 || y < 0 || x >= Map.Width * Map.CellSize || y >= Map.Height * Map.CellSize) continue;
                int cell = Map.CellAt((int)x, (int)y);
                if (danger(Map.CentreX(cell), Map.CentreY(cell)) is var safe && safe <= most) continue;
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
        if (World.IsGoneForRepairs(i))
        {
            // It is whole, may not go any more, or stands where nobody repairs it: the workshop is gone, or there was no room.
            if (World.Health[i] >= World.TypeOf(i).Health * 100 || !World.Cares[i] || World.IsIdle(i) && !IsAtFactory(i)) World.BackFromRepairs(i);
            return;
        }
        if (World.Health[i] >= (long)World.TypeOf(i).Health * HurtBelow || !World.MayGoForRepairs(i) || IsHauling(i) || IsAtFactory(i)) return;
        int goal = -1;
        long nearest = long.MaxValue;
        for (int f = 0; f < World.Count; f++)
        {
            if (!World.Alive[f] || World.Kind[f] != Mover.Fixed || World.Team[f] != World.Team[i] || World.IsStopped(f) || !World.TypeOf(i).MadeBy.Contains(World.Type[f])) continue;
            if (World.DistanceBetween(i, f) is var far && far < nearest && World.RepairPlace(i, f) is >= 0 and var place) (nearest, goal) = (far, place);
        }
        if (goal >= 0) World.GoForRepairs(i, goal);
    }
}
