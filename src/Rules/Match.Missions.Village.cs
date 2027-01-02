namespace TidebreakWars.Rules;

// What the fourth campaign brought into the missions (docs/station-twelve.md): chairs that say whose a place is, a village that must not wake up,
// somebody who sells tea to both sides, glasses that must not break, and the walking island as a guest. The files say when: see MissionPlan.
public sealed partial class Match
{
    // ---- Chairs ----

    /// <summary>Whose chair stands at a place: 0 nobody's, 1 the player's, 2 the others'.</summary>
    public int ChairOf(int thing) => Math.Max(0, Mission!.Opened[thing]);

    private int ChairsOf(string? of) => MissionPlan!.Things is { } things ? things.Where((t, n) => t.Type == MissionThing.Chair && ChairOf(n) == (of == "own" ? 1 : 2)).Count() : 0;

    /// <summary>Whether a door of the mission has been opened.</summary>
    public bool IsOpenNow(MissionThing door) => door.Then is { } then && HasHappened(then);

    /// <summary>How far the fallen lighthouse has been set up, from 0 to 1000: it takes as long as the goal that came with its event.</summary>
    public int RaisedOf(MissionThing tower)
    {
        if (tower.Then == null) return 1000; // it was done in a mission before
        int n = Array.FindIndex(MissionPlan!.Events, e => e.Id == tower.Then);
        if (n < 0 || Mission!.Happened[n] < 0) return 0;
        string? goal = MissionPlan.Events[n].Do.FirstOrDefault(d => d.Goal != null)?.Goal;
        int takes = (MissionPlan.Goals.FirstOrDefault(g => g.Id == goal)?.Seconds?.At(MissionLevel) ?? 60) * Tide.TicksPerSecond;
        return (int)Math.Clamp((World.Tick - Mission.Happened[n]) * 1000L / takes, 1, 1000);
    }

    /// <summary>The nearest place without a chair of the player's, or -1.</summary>
    private int NextChair()
    {
        long x = 0, y = 0;
        int count = 0, best = -1;
        foreach (int i in Those("own")) if (World.Kind[i] is not (Mover.Fixed or Mover.Air)) { x += World.X[i]; y += World.Y[i]; count++; }
        if (count == 0) return -1;
        long least = long.MaxValue;
        for (int n = 0; n < MissionPlan!.Things!.Length; n++)
        {
            if (MissionPlan.Things[n] is not { Type: MissionThing.Chair, At: { } at } || ChairOf(n) == 1) continue;
            int cell = PlaceOf(at);
            if (Square(Map.CentreX(cell) - x / count) + Square(Map.CentreY(cell) - y / count) is var far && far < least) (least, best) = (far, cell);
        }
        return best;
    }

    // Whoever stands there without the others puts up his chair, and it stays when he goes. After its event the sea has it.
    private void SetChairs(Mission mission, MissionPlan plan)
    {
        for (int n = 0; n < mission.Opened.Length; n++)
        {
            MissionThing chair = plan.Things![n];
            if (chair.Type != MissionThing.Chair || chair.Then is { } then && HasHappened(then)) continue;
            bool own = Count("ours", chair.At, null) > 0, theirs = Count("theirs", chair.At, null) > 0;
            if (own != theirs) mission.Opened[n] = own ? 1 : 2;
        }
    }

    // ---- Quiet ----

    // A shot is heard where it is fired and where it falls. Each counts once: in the tick in which it leaves.
    private void Listen(Mission mission)
    {
        if (MissionPlan!.Quiet is not { } quiet || mission.Windows >= quiet.Windows) return;
        int[] place = MissionPlan.Places[quiet.Place];
        long x = place[0] * 1000L, y = place[1] * 1000L, reach = place[2] * 1000L * (place[2] * 1000L);
        foreach (Shot shot in World.Shots)
            if (shot.Start == World.Tick - 1 && (Square(shot.FromX - x) + Square(shot.FromY - y) <= reach || Square(shot.ToX - x) + Square(shot.ToY - y) <= reach)) mission.Noise++;
        int each = quiet.Shots.At(MissionLevel);
        while (mission.Noise >= each && mission.Windows < quiet.Windows) { mission.Noise -= each; mission.Windows++; }
    }

    // ---- Tea ----

    private void SetTruce()
    {
        if (MissionPlan!.Truce is not { } truce) return;
        int who = truce.Until is { } until && HasHappened(until) ? -1 : Those(truce.Who).DefaultIfEmpty(-1).First();
        if (who < 0) World.TruceReach = 0; else (World.TruceX, World.TruceY, World.TruceReach) = (World.X[who], World.Y[who], truce.Reach * 1000);
    }

    private const int Customers = 3;                // fewer are not worth the way
    private const int PoursFor = 22 * Tide.TicksPerSecond, ForgetsAfter = 50 * Tide.TicksPerSecond; // then he looks for others, and after so long the old ones are thirsty again
    private const long Crowd = 26_000L * 26_000;

    /// <summary>He goes where most people stand still, of whatever side, and stays until everybody has had a glass. Nobody can tell him where to go; one can only stand there.</summary>
    private void PourTea(MissionUnit unit, int i)
    {
        int tick = World.Tick, here = World.CellOf(i);
        bool there = unit.Cell >= 0 && Map.Between(here, unit.Cell) < 24_000L * 24_000;
        if (there && unit.Target != unit.Cell) (unit.Target, unit.Since) = (unit.Cell, tick);
        if (there && tick - unit.Since < PoursFor) return;
        if (tick % (2 * Tide.TicksPerSecond) != 0) return;
        List<int> still = [];
        for (int n = 0; n < World.Count; n++)
            if (World.Alive[n] && World.Kind[n] is not (Mover.Fixed or Mover.Air or Mover.Ship) && n != i && !World.IsMoving(n) && !World.IsAboard(n) && !World.IsInside(n) && TypeAt(n).Role != Role.GoldTruck && !Map.IsClosed(Mover.Land, World.CellOf(n), tick)) still.Add(n);
        int best = -1;
        long most = 0;
        foreach (int a in still)
        {
            int at = World.CellOf(a), crowd = 0;
            // The ones he has just served get nothing, for a while.
            if (unit.Target >= 0 && tick - unit.Since < ForgetsAfter && Map.Between(at, unit.Target) < 45_000L * 45_000) continue;
            foreach (int b in still) if (Map.Between(at, World.CellOf(b)) <= Crowd) crowd++;
            if (crowd < Customers) continue;
            long worth = Math.Min(crowd, 12) * 100L - Numbers.Sqrt(Map.Between(here, at)) / 1000;
            if (best < 0 || worth > most) (best, most) = (at, worth);
        }
        if (best < 0 || best == unit.Cell && World.Order[i] != OrderKind.None) return;
        if (unit.Cell >= 0 && !there && World.Order[i] != OrderKind.None && Map.Between(best, unit.Cell) < 30_000L * 30_000) return; // it is still the same crowd
        unit.Cell = best;
        World.Give(new Command(World.Player[i], OrderKind.Move, best, -1, [unit.Id]));
    }

    /// <summary>Where somebody pours tea now, as a slot, or -1.</summary>
    public int TruceOf() => World.TruceReach > 0 ? Those(MissionPlan!.Truce!.Who).DefaultIfEmpty(-1).First() : -1;

    // ---- Glasses ----

    /// <summary>Twelve glasses ride on somebody, and every blow breaks some.</summary>
    private int GlassesOf(string tag) => Those(tag).DefaultIfEmpty(-1).First() is >= 0 and var i ? (int)((World.Health[i] * 12L + World.TypeOf(i).Health * 100L - 1) / (World.TypeOf(i).Health * 100L)) : 0;

    // ---- The island ----

    // It stays where it is, and whoever came from it goes back to it and leaves everybody alone.
    private void SitDown(Isle isle)
    {
        isle.Rests = true;
        int foot = FootOfIsle();
        foreach (IsleRaider crew in IsleCrews)
        {
            if (World.SlotOf(crew.Id) is not (>= 0 and var i)) continue;
            World.Give(new Command(isle.Player, OrderKind.SetStance, (int)Stance.HoldFire, -1, [crew.Id]));
            World.Give(new Command(isle.Player, OrderKind.Move, foot, -1, [World.IdOf(i)]));
        }
        for (int n = 0; n < IsleCrews.Count; n++) IsleCrews[n] = IsleCrews[n] with { Since = World.Tick };
    }

    // Who has come back to its ramp goes up and is gone. The player guards this place, and he would shoot at them.
    private void TakeCrewsIn()
    {
        int foot = FootOfIsle();
        for (int n = IsleCrews.Count - 1; n >= 0; n--)
        {
            int i = World.SlotOf(IsleCrews[n].Id);
            if (i >= 0 && World.Player[i] == Raider && foot >= 0 && Map.Between(World.CellOf(i), foot) > 34_000L * 34_000 && World.Tick - IsleCrews[n].Since < 40 * Tide.TicksPerSecond) continue;
            if (i >= 0 && World.Player[i] == Raider) World.Remove(i, EventKind.Withdrew);
            IsleCrews.RemoveAt(n);
        }
    }

    private int FootOfIsle()
    {
        if (World.Isle is not { } isle || MissionPlan?.Isle == null) return -1;
        (int x, int y) = isle.Place(IslePlan.RampSide, IslePlan.RampEnd + 9_000);
        return Map.CellAt(Math.Clamp(x, 0, Map.Wide * Map.CellSize - 1), Math.Clamp(y, 0, Map.High * Map.CellSize - 1));
    }
}

public sealed partial class World
{
    /// <summary>Within so many mm of this place nobody shoots and nobody is hurt. 0: nowhere. Only missions set it.</summary>
    public int TruceReach { get; internal set; }
    public int TruceX { get; internal set; }
    public int TruceY { get; internal set; }

    /// <summary>Whether a unit is under the umbrella.</summary>
    public bool InTruce(int i)
    {
        long dx = X[i] - TruceX, dy = Y[i] - TruceY;
        return dx * dx + dy * dy <= (long)TruceReach * TruceReach;
    }
}
