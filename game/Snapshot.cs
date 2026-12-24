using Godot;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

/// <summary>What the player can see of the match after a tick. The drawing side only reads this, never the running rules.</summary>
public sealed class Snapshot
{
    public const int Capacity = 500;
    public readonly Vector3[] Place = new Vector3[Capacity];
    public readonly float[] Heading = new float[Capacity];
    public readonly bool[] Alive = new bool[Capacity], Caught = new bool[Capacity], Moving = new bool[Capacity];
    public readonly float[] Health = new float[Capacity];
    public readonly int[] Type = new int[Capacity]; // its number in the catalogue
    public readonly Mover[] Kind = new Mover[Capacity]; // how it moves
    public readonly byte[] Player = new byte[Capacity], Team = new byte[Capacity];
    public readonly int[] Id = new int[Capacity]; // orders name units by this number, not by their slot
    public readonly int[] Destination = new int[Capacity];
    // The orders of the player's own units: the present one with its place and the slot of its target, and what comes after it.
    public readonly OrderKind[] Order = new OrderKind[Capacity];
    public readonly int[] Goal = new int[Capacity], Target = new int[Capacity];
    public readonly bool[] WaitsForTide = new bool[Capacity]; // the order goes on when the sea allows
    public readonly (OrderKind Kind, int Cell, int Target)[][] Plan = [.. Enumerable.Range(0, Capacity).Select(_ => Array.Empty<(OrderKind, int, int)>())];
    public readonly int[][] Waypoints = [.. Enumerable.Range(0, Capacity).Select(_ => Array.Empty<int>())];
    public readonly Stance[] Stances = new Stance[Capacity];
    public readonly bool[] Locked = new bool[Capacity], Auto = new bool[Capacity];
    public readonly int[] AbilityReady = new int[Capacity];
    public readonly int[] Aim = new int[Capacity]; // the unit it shoots at, or -1
    public int[] Owner = [];                // of each vent of the map
    public float[] Capture = [];
    public bool[] Contested = [];
    public readonly int[] Score = new int[2], Army = new int[2], LostInBattle = new int[2], LostToWater = new int[2], VentsTaken = new int[2];
    public readonly List<Event> Events = [];
    public int Count, Tick, Winner, LeadChanges;

    public void Read(Match match)
    {
        World world = match.World;
        Count = world.Count;
        Tick = world.Tick;
        Winner = match.Winner;
        LeadChanges = match.LeadChanges;
        Array.Clear(Army);
        float water = Tide.Level(Tick) / 1000f;
        for (int i = 0; i < Count; i++)
        {
            Alive[i] = world.Alive[i];
            Type[i] = world.Type[i];
            Kind[i] = world.Kind[i];
            Player[i] = world.Player[i];
            Team[i] = world.Team[i];
            Id[i] = world.IdOf(i);
            if (!Alive[i]) continue;
            if (Kind[i] != Mover.Fixed) Army[Team[i]]++;
            float ground = GroundAt(world.Map, world.X[i], world.Y[i]);
            float height = Kind[i] switch { Mover.Tank => ground, Mover.Hover or Mover.Fixed => Math.Max(ground, water), _ => Math.Max(ground, water - 1.1f) };
            Place[i] = new Vector3(world.X[i] / 1000f, height, world.Y[i] / 1000f);
            Heading[i] = Mathf.Atan2(world.FaceX[i], world.FaceY[i]);
            Health[i] = world.Health[i] / (world.TypeOf(i).Health * 100f);
            Caught[i] = world.IsCaught(i);
            Moving[i] = world.IsMoving(i);
            Destination[i] = world.Destination(i);
            bool mine = Player[i] == Battle.Player;
            Order[i] = mine ? world.Order[i] : OrderKind.None;
            Goal[i] = mine ? world.GoalOf(i) : -1;
            Target[i] = mine ? world.TargetOf(i) : -1;
            WaitsForTide[i] = mine && world.WaitsForTide(i);
            Plan[i] = mine ? world.PlanOf(i) : [];
            Waypoints[i] = mine ? [.. world.Waypoints(i)] : [];
            Stances[i] = world.Stances[i];
            Locked[i] = world.Locked[i];
            Auto[i] = world.Auto[i];
            AbilityReady[i] = world.AbilityReady[i];
            Aim[i] = world.Aim[i];
        }
        if (Owner.Length != match.Owner.Length) (Owner, Capture, Contested) = (new int[match.Owner.Length], new float[match.Owner.Length], new bool[match.Owner.Length]);
        for (int v = 0; v < Owner.Length; v++)
        {
            Owner[v] = match.Owner[v];
            Capture[v] = match.Capture[v] / (float)Match.CaptureTime;
            Contested[v] = match.Contested[v];
        }
        for (int team = 0; team < 2; team++)
        {
            Score[team] = match.Score(team);
            LostInBattle[team] = world.LostInBattle[team];
            LostToWater[team] = world.LostToWater[team];
            VentsTaken[team] = match.VentsTaken[team];
        }
        Events.AddRange(world.Events);
        world.Events.Clear();
    }

    /// <summary>The same order with the ids of the units instead of their slots, as the rules want it.</summary>
    public Command WithIds(Command order) => order with { Units = [.. order.Units.Select(i => Id[i])], Target = order.Target < 0 ? -1 : Id[order.Target] };

    /// <summary>Height of the ground as it is drawn, in m.</summary>
    public static float GroundAt(Map map, int x, int y) => Landscape.Of(map).HeightAt(x / 1000f, y / 1000f);

    /// <summary>The middle of a cell, on the ground.</summary>
    public static Vector3 OnGround(Map map, int cell) =>
        new(Map.CentreX(cell) / 1000f, GroundAt(map, Map.CentreX(cell), Map.CentreY(cell)), Map.CentreY(cell) / 1000f);
}
