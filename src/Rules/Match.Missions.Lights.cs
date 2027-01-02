namespace TidebreakWars.Rules;

// What the third campaign brought into the missions: a giant that sleeps and wakes, lamps that it follows, a storm in which
// guns see nothing, and somebody whom the story still needs. The files say when: see MissionPlan.
public sealed partial class Match
{
    private const int GiantSleeps = int.MaxValue / 2; // the tick in which it wakes, as long as nobody wakes it

    /// <summary>A giant that sits there and does nothing until the mission wakes it.</summary>
    public static bool IsAsleep(Giant giant) => giant.WakesAt == GiantSleeps;

    /// <summary>How many of those whom a goal counts are there.</summary>
    public int CountOfGoal(MissionGoal goal) => goal.Counts is { } what ? CountOf(what, goal.Of) : goal.Fell != null ? FellOf(goal.Fell) : goal.Who == null ? 0 : Count(goal.Who, goal.There ?? goal.At, null);

    /// <summary>Whether a lamp burns, and for whom: 0 it is dark, 1 for the player and his friends, 2 for the others.</summary>
    public int LampOf(int thing) => !IsOpened(thing) ? 0 : IsWrong(MissionPlan!.Things![thing]) && Count("theirs", MissionPlan.Things[thing].At, null) > 0 && Count("own", MissionPlan.Things[thing].At, null) == 0 ? 2 : 1;

    /// <summary>A lamp of the others: they can light it too.</summary>
    private bool IsWrong(MissionThing lamp) => Setup.Players[lamp.Player].Side != 0;

    // A lamp burns while somebody stands beside it.
    private void LightLamps(Mission mission, MissionPlan plan)
    {
        for (int n = 0; n < mission.Opened.Length; n++)
        {
            if (plan.Things![n].Type != MissionThing.Lamp) continue;
            bool burns = Count("own", plan.Things[n].At, null) > 0 || IsWrong(plan.Things[n]) && Count("theirs", plan.Things[n].At, null) > 0;
            if (burns != mission.Opened[n] >= 0) mission.Opened[n] = burns ? World.Tick : -1;
        }
    }

    /// <summary>A giant goes to the last lamp of the file that burns, and stands when all are dark. An old lamp never calls it back: it keeps the number of the furthest one.</summary>
    private void FollowLamps(MissionUnit unit, int i)
    {
        MissionThing[] things = MissionPlan!.Things ?? [];
        int best = -1;
        for (int n = 0; n < things.Length; n++) if (things[n].Type == MissionThing.Lamp && IsOpened(n)) best = n;
        if (best < unit.Target) best = -1; else unit.Target = best;
        int cell = best < 0 ? -1 : PlaceOf(things[best].At!);
        if (cell == unit.Cell && (cell < 0 || World.Order[i] != OrderKind.None || Map.Between(World.CellOf(i), cell) < MissionThere)) return;
        unit.Cell = cell;
        World.Give(new Command(World.Player[i], cell < 0 ? OrderKind.None : OrderKind.Move, cell, -1, [unit.Id]));
    }

    // Guns that need clear air.
    private void FollowStorm(Mission mission)
    {
        bool blind = World.Sky.At(World.Tick).Kind != WeatherKind.Clear;
        foreach (MissionUnit unit in mission.Units)
            if (unit.Blind && World.SlotOf(unit.Id) is >= 0 and var i && World.Alive[i] && World.Stances[i] == Stance.HoldFire != blind)
                SetStance(i, blind ? Stance.HoldFire : Stance.Guard);
    }

    /// <summary>Whether a gun sees nothing in this weather, for the screen.</summary>
    public bool IsBlinded(int slot) => Mission is { } mission && World.Sky.At(World.Tick).Kind != WeatherKind.Clear && mission.Units.Exists(u => u.Blind && u.Id == World.IdOf(slot));

    /// <summary>The slots of all guns that go by the weather.</summary>
    public IEnumerable<int> BlindGuns()
    {
        foreach (MissionUnit unit in Mission!.Units) if (unit.Blind && World.SlotOf(unit.Id) is >= 0 and var i && World.Alive[i]) yield return i;
    }

    // Once in every tick, or many shots at once would be too much.
    private void KeepAlive(Mission mission)
    {
        foreach (MissionUnit unit in mission.Units)
            if (unit.Least > 0 && World.SlotOf(unit.Id) is >= 0 and var i && World.Alive[i]) World.Health[i] = Math.Max(World.Health[i], World.TypeOf(i).Health * unit.Least);
    }

    private void SetStance(int i, Stance stance) => World.Give(new Command(World.Player[i], OrderKind.SetStance, (int)stance, -1, [World.IdOf(i)]));

    /// <summary>What a new unit of a mission is besides its type.</summary>
    private void Settle(MissionGroup group, int i, bool quietly)
    {
        if (group.Calm) SetStance(i, Stance.HoldFire);
        else if (group.Bold) SetStance(i, Stance.HoldGround);
        if (World.TypeOf(i).IsGiant && (group.Asleep || quietly)) World.GiantOf(i).WakesAt = group.Asleep ? GiantSleeps : 0;
    }

    /// <summary>The player leads it from now on, and it fights for him.</summary>
    private void Release(MissionUnit unit, int i, bool now)
    {
        unit.Task = MissionTask.Guard;
        if (now) SetStance(i, Stance.Guard); // whoever was his before keeps what he has told them
    }

    private void DoLight(Mission mission, MissionDeed deed)
    {
        if (deed.Weather is { } kind) World.Sky.Call(kind, World.Tick + MissionDeed.WeatherComes * Tide.TicksPerSecond, deed.Lasts!.Value.At(MissionLevel) * Tide.TicksPerSecond);
        if (deed.Morning) World.Day.Dawn(World.Tick);
        if (deed.Frail != null) foreach (int i in Those(deed.Frail)) mission.Units.Find(u => u.Id == World.IdOf(i))!.Least = 0;
        if (deed.Safe != null)
            foreach (int i in Those(deed.Safe).ToArray())
                if (Map.Between(World.CellOf(i), PlaceOf(deed.At!)) is var far && far <= MissionPlan!.Places[deed.At!][2] * 1000L * (MissionPlan.Places[deed.At!][2] * 1000L)) mission.Units.Find(u => u.Id == World.IdOf(i))!.Least = 100;
        if (deed.Holds != null) foreach (int i in Those(deed.Holds).ToArray()) SetStance(i, Stance.HoldFire);
        if (deed.Fights != null) foreach (int i in Those(deed.Fights).ToArray()) SetStance(i, Stance.Guard);
        if (deed.Dark is { } dark) mission.Dark = dark;
        if (deed.Wake != null) foreach (int i in Those(deed.Wake)) if (World.TypeOf(i).IsGiant && IsAsleep(World.GiantOf(i))) World.Rouse(i);
        if (deed.Sleep != null)
            foreach (int i in Those(deed.Sleep).ToArray())
            {
                if (!World.TypeOf(i).IsGiant || World.IsFalling(i)) continue;
                World.Give(new Command(World.Player[i], OrderKind.None, -1, -1, [World.IdOf(i)]));
                World.GiantOf(i).WakesAt = GiantSleeps;
            }
    }
}
