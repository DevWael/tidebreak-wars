namespace TidebreakWars.Rules;

/// <summary>A bank of smoke: nobody sees into it or through it from the ground. From above one does.</summary>
public readonly record struct Smoke(byte Side, int X, int Y, int Radius, int Until);

// What the powers of a commander do to units, sight and the sea. Who may use them and when is in Match.Boons.cs.
public sealed partial class World
{
    /// <summary>What was lost since the match last looked: the type, whose it was, who did it or -1, and whether it is gone and not only taken. Null: nobody counts.</summary>
    internal List<(int Type, byte Owner, int By, bool Lost)>? Fallen;
    public readonly List<Smoke> Smokes = [];
    private const int RepairsUnits = 6000, RepairsBuildings = 3000; // in all, of the full health, in 1/10000

    private void CountFallen(int i, EventKind how, int by)
    {
        if (how is not (EventKind.Destroyed or EventKind.Drowned or EventKind.Captured) || TypeOf(i).IsFree || TypeOf(i).IsOfPlace || TypeOf(i).IsForNow || IsYoung(i)) return;
        Fallen!.Add((Type[i], (byte)NativeOf(i), how == EventKind.Drowned ? -1 : by, how != EventKind.Captured));
    }

    // ---- Smoke ----

    internal void LaySmoke(byte side, int x, int y, int radius, int until)
    {
        Views[0].Land.Smoke(x, y, radius, true); // all sides share the ground
        Smokes.Add(new Smoke(side, x, y, radius, until));
    }

    private void RunSmokes()
    {
        foreach (Smoke smoke in Smokes) if (Tick >= smoke.Until) Views[0].Land.Smoke(smoke.X, smoke.Y, smoke.Radius, false);
        Smokes.RemoveAll(s => Tick >= s.Until);
    }

    // ---- The sea ----

    /// <summary>The sea stands still for some ticks, or with 0 goes on at once. Whoever goes over ground that it covers or leaves looks for his way anew: he has more time, or has to wait longer.</summary>
    internal void HoldSea(int ticks)
    {
        Map.EndMeasuring();
        if (ticks > 0) Map.Clock.Hold(Tick, ticks); else Map.Clock.Release(Tick);
        LookAtSeaAgain();
    }

    /// <summary>The high or low water that is now ends so many ticks earlier.</summary>
    internal void SkipSea(int ticks) { Map.EndMeasuring(); Map.Clock.Skip(Tick, ticks); LookAtSeaAgain(); }

    private void LookAtSeaAgain()
    {
        _highAt = -1; // the screen may have asked in this tick already, and only on one of the computers
        for (int i = 0; i < Count; i++)
        {
            if (!Alive[i] || Kind[i] is Mover.Fixed or Mover.Air || !IsMoving(i) || _landsAt[i] != 0) continue;
            List<PathFinder.Stop> path = _path[i];
            for (int n = _next[i]; n < path.Count; n++) if (path[n].NotBefore > Tick || !Map.NeverCloses(Kind[i], path[n].Cell)) { Request(i); break; }
        }
    }

    // ---- What helps and what hurts ----

    /// <summary>In a circle. Whoever is aboard a transport is out of reach of all powers.</summary>
    private bool IsInside(int i, int x, int y, int radius) => Alive[i] && !IsAboard(i) && (Kind[i] == Mover.Fixed ? DistanceTo(i, x, y) < radius : Square(X[i] - x) + Square(Y[i] - y) < Square(radius));

    private Condition Named(string id) => Types.Conditions.First(c => c.Id == id);

    /// <summary>One step of a repair that lasts some ticks: everything of a side in a circle, soldiers too.</summary>
    /// <param name="since">Ticks since it began.</param>
    internal void RepairAround(byte side, int x, int y, int radius, int lasts, int since)
    {
        if (since % WorkEvery != 0) return;
        for (int i = 0; i < Count; i++)
            if (Alive[i] && Team[i] == side && Health[i] < TypeOf(i).Health * 100 && !IsUp(i) && !IsCopy(i) && IsInside(i, x, y, radius)) Mend(i, (Kind[i] == Mover.Fixed ? RepairsBuildings : RepairsUnits) * WorkEvery / lasts);
    }

    /// <summary>All own units in a circle drive and shoot faster for a while, wherever they go then.</summary>
    internal void Hasten(byte side, byte player, int x, int y, int radius)
    {
        Condition rush = Named("rush");
        for (int i = 0; i < Count; i++) if (Alive[i] && Team[i] == side && IsInside(i, x, y, radius)) Afflict(i, rush, player);
    }

    /// <summary>All enemy buildings in a circle do nothing for a while.</summary>
    internal void Darken(byte side, byte player, int x, int y, int radius)
    {
        Condition dark = Named("dark");
        for (int i = 0; i < Count; i++) if (Alive[i] && Team[i] != side && Kind[i] == Mover.Fixed && IsInside(i, x, y, radius)) Afflict(i, dark, player);
    }

    /// <summary>A side sees a circle from above, also what hides there, and hits the units in it harder.</summary>
    internal void Photograph(byte side, byte player, int number, int x, int y, int radius, int until)
    {
        TeamView view = Views[side];
        if (Tick % Tide.TicksPerSecond != 0 && Tick != until - Boon.Of(BoonKind.Photo).Lasts) return;
        view.Light(4 * X.Length + number, x, y, TeamView.FromAbove, radius, Math.Min(until, Tick + Tide.TicksPerSecond + 1));
        Condition marked = Named("marked");
        for (int i = 0; i < Count; i++)
        {
            if (!Alive[i] || Team[i] == side || !IsInside(i, x, y, radius)) continue;
            view.Expose(i);
            if (Kind[i] != Mover.Fixed) Afflict(i, marked, player);
        }
    }

    // Only in a match with powers, so that all others keep their number. The clock has nothing to add otherwise.
    private void AddBoons(ref Hash hash)
    {
        foreach (Smoke smoke in Smokes) { hash.Add((long)smoke.X << 32 | (uint)smoke.Y); hash.Add((long)smoke.Until << 32 | (uint)smoke.Radius); }
        if (Map.Clock.HeldUntil(Tick) is > 0 and var held) { hash.Add(held); hash.Add(Map.Clock.HoldLeft(Tick)); }
    }
}
