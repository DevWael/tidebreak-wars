namespace TidebreakWars.Rules;

// One fast raider shot every gold truck of a player while his army was away: the trucks fled to the refinery, and died before its wall. Now the
// workers let a truck in that comes home under fire and shut the gate. Who wants the truck has to break the refinery first, and that takes long
// enough for help to come. Only for persons: a computer knows every second where its trucks are, and its matches stay as they were measured.
public sealed partial class Match
{
    private const int GateSees = 55_000;            // mm: with an armed enemy so near the gate stays shut

    /// <summary>Opens and shuts the gate for a truck.</summary>
    private void TendGate(Truck truck, int slot)
    {
        if (Setup.Players[World.Player[slot]].Computer != null) return;
        int refinery = truck.Job is TruckJob.Idle or TruckJob.Home or TruckJob.Unloading && !World.IsLifted(slot) ? NearestRefinery(slot) : -1;
        bool inside = refinery >= 0 && IsAtWalls(slot, refinery) && (World.Tick < truck.Shy || IsBeset(slot));
        World.House(slot, inside ? refinery : -1);
    }

    /// <summary>Whether somebody with a weapon is near whom the side sees.</summary>
    private bool IsBeset(int slot)
    {
        int side = World.Team[slot];
        for (int i = 0; i < World.Count; i++)
            if (World.Alive[i] && World.Team[i] != side && World.TypeOf(i) is { Damage: > 0, IsOfPlace: false } && World.Views[side].CanSee(i) && Within(i, World.X[slot], World.Y[slot], GateSees)) return true;
        return false;
    }
}
