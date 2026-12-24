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
    public readonly Mover[] Kind = new Mover[Capacity];
    public readonly byte[] Team = new byte[Capacity];
    public readonly int[] Destination = new int[Capacity];
    public readonly int[][] Waypoints = [.. Enumerable.Range(0, Capacity).Select(_ => Array.Empty<int>())];
    public readonly Stance[] Stances = new Stance[Capacity];
    public readonly bool[] Locked = new bool[Capacity], Auto = new bool[Capacity];
    public readonly int[] AbilityReady = new int[Capacity];
    public readonly int[] Owner = new int[3];
    public readonly float[] Capture = new float[3];
    public readonly bool[] Contested = new bool[3];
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
            Kind[i] = world.Kind[i];
            Team[i] = world.Team[i];
            if (!Alive[i]) continue;
            Army[Team[i]]++;
            float ground = GroundAt(world.Map, world.X[i], world.Y[i]);
            float height = Kind[i] switch { Mover.Tank => ground, Mover.Hover => Math.Max(ground, water), _ => Math.Max(ground, water - 1.1f) };
            Place[i] = new Vector3(world.X[i] / 1000f, height, world.Y[i] / 1000f);
            Heading[i] = Mathf.Atan2(world.FaceX[i], world.FaceY[i]);
            Health[i] = world.Health[i] / (MoverData.Health[(int)Kind[i]] * 100f);
            Caught[i] = world.IsCaught(i);
            Moving[i] = world.IsMoving(i);
            Destination[i] = world.Destination(i);
            Waypoints[i] = Team[i] == Battle.Player ? [.. world.Waypoints(i)] : [];
            Stances[i] = world.Stances[i];
            Locked[i] = world.Locked[i];
            Auto[i] = world.Auto[i];
            AbilityReady[i] = world.AbilityReady[i];
        }
        for (int v = 0; v < 3; v++)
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

    /// <summary>Height of the ground in m, smoothed between cells.</summary>
    public static float GroundAt(Map map, int x, int y)
    {
        float fx = Math.Clamp(x / 2000f - 0.5f, 0, Map.Width - 1.001f), fy = Math.Clamp(y / 2000f - 0.5f, 0, Map.Height - 1.001f);
        int cx = (int)fx, cy = (int)fy, cell = cy * Map.Width + cx;
        float top = Mathf.Lerp(map.Ground[cell], map.Ground[cell + 1], fx - cx), bottom = Mathf.Lerp(map.Ground[cell + Map.Width], map.Ground[cell + Map.Width + 1], fx - cx);
        return Mathf.Lerp(top, bottom, fy - cy) / 1000f;
    }
}
