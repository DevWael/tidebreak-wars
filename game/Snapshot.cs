using Godot;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

/// <summary>
/// What the player knows of the match after a tick, and nothing more: an enemy out of sight is not Alive here and leaves
/// no number behind. The drawing side only reads this, never the running rules, so nothing can give him away.
/// </summary>
public sealed class Snapshot
{
    public const int Capacity = 500;
    public readonly Vector3[] Place = new Vector3[Capacity];
    public readonly float[] Heading = new float[Capacity];
    public readonly bool[] Alive = new bool[Capacity], Caught = new bool[Capacity], Moving = new bool[Capacity];
    public readonly float[] Health = new float[Capacity];
    public readonly int[] Type = new int[Capacity]; // its number in the catalogue
    public readonly Mover[] Kind = new Mover[Capacity]; // how it moves
    public readonly byte[] Team = new byte[Capacity];
    public readonly int[] Destination = new int[Capacity];
    public readonly int[][] Waypoints = [.. Enumerable.Range(0, Capacity).Select(_ => Array.Empty<int>())];
    public readonly Stance[] Stances = new Stance[Capacity];
    public readonly bool[] Locked = new bool[Capacity], Auto = new bool[Capacity];
    public readonly int[] AbilityReady = new int[Capacity];
    public readonly int[] Aim = new int[Capacity]; // the unit it shoots at, or -1
    public readonly int[] Owner = new int[3];
    public readonly float[] Capture = new float[3];
    public readonly bool[] Contested = new bool[3];
    public readonly int[] Score = new int[2], Army = new int[2], LostInBattle = new int[2], LostToWater = new int[2], VentsTaken = new int[2];
    public readonly bool[] Found = new bool[3]; // vents the player has seen
    public readonly ulong[] InSight = new ulong[Sightlines.High * Sightlines.Words], Known = new ulong[Sightlines.High * Sightlines.Words]; // see Vision
    /// <summary>Shows everything: development pictures, and the end of a match.</summary>
    public bool Open;
    public readonly List<Event> Events = [];
    public int Count, Tick, Winner, LeadChanges;

    public void Read(Match match)
    {
        World world = match.World;
        TeamView view = world.Views[Battle.Player];
        bool all = Open || match.Winner >= 0;
        view.Vision.Seen.CopyTo(InSight);
        view.Vision.Found.CopyTo(Known);
        if (all) { Array.Fill(InSight, ulong.MaxValue); Array.Fill(Known, ulong.MaxValue); }
        Count = world.Count;
        Tick = world.Tick;
        Winner = match.Winner;
        LeadChanges = match.LeadChanges;
        Array.Clear(Army);
        float water = Tide.Level(Tick) / 1000f;
        for (int i = 0; i < Count; i++)
        {
            Alive[i] = all ? world.Alive[i] : view.CanSee(i);
            Team[i] = world.Team[i];
            if (!all && !view.HasMet(i)) continue;
            Type[i] = world.Type[i];
            Kind[i] = world.Kind[i];
            if (!Alive[i]) continue;
            Army[Team[i]]++;
            float ground = GroundAt(world.Map, world.X[i], world.Y[i]);
            float height = Kind[i] switch { Mover.Tank => ground, Mover.Hover => Math.Max(ground, water), _ => Math.Max(ground, water - 1.1f) };
            Place[i] = new Vector3(world.X[i] / 1000f, height, world.Y[i] / 1000f);
            Heading[i] = Mathf.Atan2(world.FaceX[i], world.FaceY[i]);
            Health[i] = world.Health[i] / (world.TypeOf(i).Health * 100f);
            Caught[i] = world.IsCaught(i);
            Moving[i] = world.IsMoving(i);
            Destination[i] = world.Destination(i);
            Waypoints[i] = Team[i] == Battle.Player ? [.. world.Waypoints(i)] : [];
            Stances[i] = world.Stances[i];
            Locked[i] = world.Locked[i];
            Auto[i] = world.Auto[i];
            AbilityReady[i] = world.AbilityReady[i];
            Aim[i] = world.Aim[i];
        }
        for (int v = 0; v < 3; v++)
        {
            Owner[v] = match.Owner[v];
            // Everybody hears who took a vent. How a fight for it goes, only those who see it know.
            bool watched = all || view.Sees(Match.VentCell[v]);
            Found[v] = all || view.Knows(Match.VentCell[v]);
            Capture[v] = watched ? match.Capture[v] / (float)Match.CaptureTime : Owner[v] < 0 ? 0 : Owner[v] * 2 - 1;
            Contested[v] = watched && match.Contested[v];
        }
        for (int team = 0; team < 2; team++)
        {
            Score[team] = match.Score(team);
            LostInBattle[team] = all || team == Battle.Player ? world.LostInBattle[team] : 0;
            LostToWater[team] = all || team == Battle.Player ? world.LostToWater[team] : 0;
            VentsTaken[team] = match.VentsTaken[team];
        }
        foreach (Event happened in world.Events) if (all || view.Notices(happened)) Events.Add(happened);
        world.Events.Clear();
    }

    /// <summary>Whether the player has ever seen a place.</summary>
    public bool Knows(Vector3 place) => KnowsAt((int)(place.X * 1000), (int)(place.Z * 1000));
    /// <param name="cell">A cell of the Map.</param>
    public bool Knows(int cell) => KnowsAt(Map.CentreX(cell), Map.CentreY(cell));

    private bool KnowsAt(int x, int y)
    {
        int cell = Sightlines.CellAt(x, y), column = cell % Sightlines.Wide;
        return (Known[cell / Sightlines.Wide * Sightlines.Words + column / 64] >> column % 64 & 1) != 0;
    }

    /// <summary>Height of the ground as it is drawn, in m.</summary>
    public static float GroundAt(Map map, int x, int y) => Landscape.Of(map).HeightAt(x / 1000f, y / 1000f);

    /// <summary>The middle of a cell, on the ground.</summary>
    public static Vector3 OnGround(Map map, int cell) =>
        new(Map.CentreX(cell) / 1000f, GroundAt(map, Map.CentreX(cell), Map.CentreY(cell)), Map.CentreY(cell) / 1000f);
}
