using Godot;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

/// <summary>A shot that charges. Whoever stands on its line sees it, and can step aside.</summary>
/// <param name="At">The slot at which it is aimed, or -1 when it is aimed at a place.</param>
/// <param name="To">How far the shot goes: to the target, or through it to the end of its reach.</param>
/// <param name="Pulls">It is a magnet.</param>
public readonly record struct ChargeView(int By, int At, Vector3 To, float Part, bool Ours, bool Pulls);

/// <summary>A magnet that holds somebody.</summary>
/// <param name="By">The slot of the magnet, or -1 when the player does not know where it is.</param>
/// <param name="Ours">It works for the side of the player.</param>
public readonly record struct HoldView(int Unit, int By, float Part, int Ticks, bool Ours);

/// <summary>What an enemy sees where somebody hides in plain sight: a tree, a rock or a wreck.</summary>
/// <param name="Look">A number that stays the same as long as it stands there.</param>
public readonly record struct PoseView(Vector3 Place, float Heading, int Look);

/// <summary>Ground that burns.</summary>
/// <param name="Left">From 1 to 0.</param>
public readonly record struct EmberView(Vector3 Place, float Left);

// What the player knows of the vehicles of the big arsenal.
public sealed partial class Snapshot
{
    /// <summary>It swims, and is slow and easy to hit; so many neighbours have joined their armour to it.</summary>
    public readonly bool[] Afloat = new bool[Capacity];
    public readonly int[] Joined = new int[Capacity];
    /// <summary>Of an own tank on a road of ice over the sea: ticks until the ice under it melts, or 0.</summary>
    public readonly int[] Melts = new int[Capacity];
    public readonly List<ChargeView> Charges = [];
    public readonly List<HoldView> Holds = [];
    public readonly List<PoseView> Poses = [];
    public readonly List<EmberView> Fires = [];
    /// <summary>Plates of ice that somebody froze over the flats, and what is left of each, from 1 to 0. Only those in sight.</summary>
    public readonly List<(Vector3 Place, float Left)> Roads = [];

    /// <summary>So far a machine sinks into the water when it swims, in m, and so deep it can stand on long legs.</summary>
    internal const float SwimsIn = 1.2f, LegsReach = 3.4f;

    /// <summary>The height of something that goes over land and sea.</summary>
    private float OnHover(World world, int i, float ground, float water)
    {
        UnitType type = world.TypeOf(i);
        Afloat[i] = world.IsAfloat(i);
        return Math.Max(ground, type.Stilts ? water - LegsReach : Afloat[i] || type.Paves && !world.Map.IsFrozen(world.CellOf(i), Tick) ? water - SwimsIn : water);
    }

    /// <summary>A vehicle on its way up a cliff, or on its way to a magnet.</summary>
    private float OnTheWay(World world, int i, float height, float water)
    {
        Crosses[i] = world.CrossingOf(i);
        if (Crosses[i] == Crossing.None) return height;
        (int from, int to) = world.CrossingPlaces(i);
        Vector3 end = OnGround(_map, to), start = OnGround(_map, from);
        (Crossed[i], Landing[i], DownIn[i]) = (world.CrossedOf(i) / 1000f, end, world.LandsIn(i));
        if (Crosses[i] == Crossing.Lift) return Math.Max(start.Y, end.Y) + CraneView.LiftOf(world.HangsHigh(i));
        if (Crosses[i] != Crossing.Haul) return height;
        // It hangs in the air as if on a rope.
        float part = Crossed[i];
        return Math.Max(height, Mathf.Lerp(Math.Max(start.Y, water), Math.Max(end.Y, water), part) + Math.Min(5, 1 + 0.12f * start.DistanceTo(end)) * 4 * part * (1 - part));
    }

    private void ReadVehicles(World world, TeamView view, bool all, float water)
    {
        Charges.Clear();
        Holds.Clear();
        Poses.Clear();
        Fires.Clear();
        Roads.Clear();
        ReadMines(world, all, water);
        for (int i = 0; i < Count; i++)
        {
            UnitType type = world.TypeOf(i);
            Melts[i] = _map.HasRoads && Alive[i] && Kind[i] == Mover.Land && Team[i] == _own && world.CellOf(i) is var at && Place[i].Y > water && GroundAt(_map, world.X[i], world.Y[i]) < water - Map.WadeDepth / 1000f ? _map.RoadLeft(at, Tick) : 0;
            if (type.Poses && !Alive[i] && world.Alive[i] && Team[i] != _own && world.IsLying(i) && view.Sees(world.CellOf(i)))
                Poses.Add(new PoseView(new Vector3(world.X[i] / 1000f, GroundAt(_map, world.X[i], world.Y[i]), world.Y[i] / 1000f), Mathf.Atan2(world.FaceX[i], world.FaceY[i]), world.IdOf(i)));
            if (!Alive[i] || !type.Guns.Any(g => g.Charge > 0) || world.ChargeOf(i) is not (> 0, _) charge) continue;
            int place = world.ChargesAt(i), target = place >= 0 ? -1 : charge.At;
            if (place < 0 && (target < 0 || !Alive[target])) continue;
            Weapon gun = type.Guns.First(g => g.Charge > 0);
            Vector3 from = Place[i], to = target >= 0 ? Place[target] : OnGroundAt(_map, _map.CentreX(place), _map.CentreY(place), water);
            if (gun.Pierces) to = from + (to - from) * (gun.Range / 1000f / Math.Max(1, from.DistanceTo(to)));
            Charges.Add(new ChargeView(i, target, to, charge.Part / 1000f, Team[i] == _own, gun.Pulls));
        }
        foreach (Hold hold in world.Holdings)
        {
            if (world.SlotOf(hold.Unit) is not (>= 0 and var held) || !Alive[held] || world.SlotOf(hold.By) is not (>= 0 and var by)) continue;
            int left = world.HoldLeft(by);
            Holds.Add(new HoldView(held, Alive[by] ? by : -1, left / (float)Math.Max(1, world.Types.Conditions[hold.What].Lasts), left, Team[held] != _own));
        }
        foreach (Ember fire in world.Embers)
            if (all || fire.Team == _own || view.Vision.Sees(fire.X, fire.Y)) Fires.Add(new EmberView(OnGroundAt(_map, fire.X, fire.Y, water), (fire.Until - Tick) / (float)Math.Max(1, world.Types.Weapons[fire.Gun].Embers)));
        foreach (int cell in _map.Roads)
            if ((all || view.Sees(cell)) && _map.RoadLeft(cell, Tick) is > 0 and var left && GroundAt(_map, _map.CentreX(cell), _map.CentreY(cell)) < water + 0.1f)
                Roads.Add((new Vector3(_map.CentreX(cell) / 1000f, water, _map.CentreY(cell) / 1000f), left / (float)Map.RoadLasts));
    }
}
