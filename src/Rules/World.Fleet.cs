namespace TidebreakWars.Rules;

// What ships can do besides sailing and shooting. The numbers are in data/game, so any unit can have it.
public sealed partial class World
{
    // ---- A light over the enemy, for guns that reach further than their crew sees ----

    /// <summary>Where the light of a unit would go: over what it was sent to attack, or else over the nearest enemy building that its side knows of and its gun reaches. Or -1.</summary>
    private int FlarePlace(int i, bool dark = false)
    {
        if (Views.Count == 0 || TypeOf(i).Guns.Length == 0) return -1;
        TeamView view = Views[Team[i]];
        if (TargetOf(i) is >= 0 and var sent && Kind[sent] == Mover.Fixed && (view.CanSee(sent) || view.Remembers(sent)) && InReachOfLight(i, sent) && (dark || !IsLampOver(i, X[sent], Y[sent]))) return dark && view.CanSee(sent) ? -1 : sent;
        int best = -1;
        long nearest = long.MaxValue;
        for (int other = 0; other < Count; other++)
        {
            if (Team[other] == Team[i] || Kind[other] != Mover.Fixed || TypeOf(other).IsOfPlace || !view.CanSee(other) && !view.Remembers(other) || !InReachOfLight(i, other)) continue;
            long square = DistanceBetween(i, other);
            if (dark && view.CanSee(other)) return -1;  // somebody else looks there already
            if (!dark && IsLampOver(i, X[other], Y[other])) continue; // the next ship lights the next building
            if (square < nearest) (nearest, best) = (square, other);
        }
        return best;
    }

    private readonly List<(int X, int Y, int Until, byte Side)> _lamps = []; // over which places a light hangs now

    private bool IsLampOver(int i, int x, int y)
    {
        _lamps.RemoveAll(l => l.Until <= Tick);
        foreach ((int lampX, int lampY, _, byte side) in _lamps) if (side == Team[i] && Square(lampX - x) + Square(lampY - y) < Square(18_000)) return true;
        return false;
    }

    private bool InReachOfLight(int i, int other)
    {
        if (Types.GunFor(Type[i], Type[other]) is not { } gun) return false;
        long square = DistanceBetween(i, other), reach = BaseReach(i, gun);
        return square <= reach * reach && square >= (long)gun.Least * gun.Least;
    }

    /// <summary>It was sent to shoot at a building that is dark now, and its gun reaches it from here: it waits for its next light and does not sail up to the shore.</summary>
    private bool WaitsForLight(int i) => TypeOf(i).Ability.Effect == Effect.Flare && Auto[i] && Stances[i] != Stance.HoldFire && _target[i] is >= 0 and var sent && Kind[sent] == Mover.Fixed && InReachOfLight(i, sent);

    private void RaiseFlare(int i, Ability ability)
    {
        int over = FlarePlace(i), far = Math.Max(20_000, RangeOf(i) * 8 / 10);
        // Without a building that it knows of it lights up what lies ahead.
        int x = over >= 0 ? X[over] : Math.Clamp(X[i] + (int)((long)FaceX[i] * far / 1000), 0, Map.Wide * Map.CellSize - 1), y = over >= 0 ? Y[over] : Math.Clamp(Y[i] + (int)((long)FaceY[i] * far / 1000), 0, Map.High * Map.CellSize - 1);
        if (Views.Count > 0) Views[Team[i]].Light(i, x, y, TeamView.FromAbove, ability.Radius, Tick + ability.Lasts);
        Burn(x, y, Tick + ability.Lasts);
        if (Has(i, Wit.Turns)) _lamps.Add((x, y, Tick + ability.Lasts, Team[i]));
        if (KeepEvents) Events.Add(new Event(EventKind.FlareUp, i, ability.Lasts, x, y));
    }

    /// <summary>It is ready to shoot, and does not see what it could hit.</summary>
    private bool WantsLight(int i) => Aim[i] < 0 && Stances[i] != Stance.HoldFire && _reload[i] < 2 * Tide.TicksPerSecond && !IsCaughtMoving(i) && FlarePlace(i, dark: true) >= 0;

    private bool IsCaughtMoving(int i) => _moved[i] && Order[i] == OrderKind.Move; // on an order to move it saves its light
}
