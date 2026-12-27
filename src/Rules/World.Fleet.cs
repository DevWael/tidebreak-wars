namespace TidebreakWars.Rules;

// What ships can do besides sailing and shooting. The numbers are in data/game, so any unit can have it.
public sealed partial class World
{
    // ---- A light over the enemy, for guns that reach further than their crew sees ----

    /// <summary>Where the light of a unit would go: over the nearest enemy building that its side knows of and its gun reaches, or -1.</summary>
    private int FlarePlace(int i, bool dark = false)
    {
        if (Views.Count == 0 || TypeOf(i).Guns.Length == 0) return -1;
        TeamView view = Views[Team[i]];
        int best = -1;
        long nearest = long.MaxValue;
        for (int other = 0; other < Count; other++)
        {
            if (Team[other] == Team[i] || Kind[other] != Mover.Fixed || TypeOf(other).IsOfPlace || Types.GunFor(Type[i], Type[other]) is not { } gun || !view.CanSee(other) && !view.Remembers(other)) continue;
            long square = DistanceBetween(i, other), reach = BaseReach(i, gun);
            if (square > reach * reach || square < (long)gun.Least * gun.Least) continue;
            if (dark && view.CanSee(other)) return -1;  // somebody else looks there already
            if (square < nearest) (nearest, best) = (square, other);
        }
        return best;
    }

    private void RaiseFlare(int i, Ability ability)
    {
        int over = FlarePlace(i), far = Math.Max(20_000, RangeOf(i) * 8 / 10);
        // Without a building that it knows of it lights up what lies ahead.
        int x = over >= 0 ? X[over] : Math.Clamp(X[i] + (int)((long)FaceX[i] * far / 1000), 0, Map.Wide * Map.CellSize - 1), y = over >= 0 ? Y[over] : Math.Clamp(Y[i] + (int)((long)FaceY[i] * far / 1000), 0, Map.High * Map.CellSize - 1);
        if (Views.Count > 0) Views[Team[i]].Light(i, x, y, TeamView.FromAbove, ability.Radius, Tick + ability.Lasts);
        if (KeepEvents) Events.Add(new Event(EventKind.FlareUp, i, ability.Lasts, x, y));
    }

    /// <summary>It is ready to shoot, and does not see what it could hit.</summary>
    private bool WantsLight(int i) => Aim[i] < 0 && _reload[i] < 2 * Tide.TicksPerSecond && !IsCaughtMoving(i) && FlarePlace(i, dark: true) >= 0;

    private bool IsCaughtMoving(int i) => _moved[i] && Order[i] == OrderKind.Move; // on an order to move it saves its light
}
