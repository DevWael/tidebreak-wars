using Godot;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

/// <summary>A house as the player knows it.</summary>
/// <param name="Room">For how many more squads of his side there is room, as far as he knows.</param>
/// <param name="Ours">Squads of his side inside, and enemies whom he sees at the windows.</param>
/// <param name="Holder">The player of the first of those whom he sees, or -1.</param>
/// <param name="Left">What is left of its walls, from 0 to 1. 1 when he does not see it.</param>
/// <param name="Well">How well those inside are, from 0 to 1.</param>
public readonly record struct HouseView(int Room, int Ours, int Foes, int Holder, float Left, float Well, bool Ruin, bool Burns, bool Stormed);

public sealed partial class Snapshot
{
    /// <summary>The house a unit is in, or -1.</summary>
    public readonly int[] Within = [.. Enumerable.Repeat(-1, Capacity)];
    public HouseView[] Houses = [];
    private static bool[] _ruined = [];         // of the match on the screen: RoofOf asks it from everywhere

    private void ReadHouses(World world, TeamView view, bool all)
    {
        int count = world.Houses.Length;
        if (Houses.Length != count) Houses = new HouseView[count];
        if (_ruined.Length != count) _ruined = new bool[count];
        if (count == 0) return;
        Span<int> each = stackalloc int[World.MostPlayers];
        for (int n = 0; n < count; n++)
        {
            bool seen = all || view.SeesHouse(n), ruin = all ? world.IsRuin(n) : view.KnowsRuin(n);
            _ruined[n] = ruin;
            Houses[n] = new HouseView(ruin || seen && world.Burns(n) ? 0 : world.Map.Houses[n].Room, 0, 0, -1, seen && world.Map.Houses[n].Health > 0 ? world.Houses[n] / (world.Map.Houses[n].Health * 100f) : 1, 1, ruin, seen && world.Burns(n), false);
        }
        for (int i = 0; i < Count; i++)
        {
            if (!Alive[i]) continue;
            int goes = Team[i] == _own ? world.GoesInto(i) : -1, house = Within[i] >= 0 ? Within[i] : goes;
            if (house < 0) continue;
            HouseView old = Houses[house];
            if (Team[i] == _own) old = old with { Room = Math.Max(0, old.Room - 1) };
            if (Within[i] >= 0)
            {
                bool ours = Team[i] == _own;
                float well = (old.Well * (old.Ours + old.Foes) + Health[i]) / (old.Ours + old.Foes + 1);
                old = old with { Ours = old.Ours + (ours ? 1 : 0), Foes = old.Foes + (ours ? 0 : 1), Holder = old.Holder < 0 ? Player[i] : old.Holder, Well = well, Stormed = world.IsStormed(house) };
            }
            Houses[house] = old;
        }
    }

    /// <summary>At the window, a little in front of the wall: from there the shots come.</summary>
    private static Vector3 AtWindow(Map map, int number, Vector3 place)
    {
        House house = map.Houses[number];
        int cell = map.CellAt((int)(place.X * 1000), (int)(place.Z * 1000)), best = 0;
        for (int n = 1; n < house.Windows.Length; n++) if (map.Between(house.Windows[n], cell) < map.Between(house.Windows[best], cell)) best = n;
        Vector3 window = OnGround(map, house.Windows[best]), door = OnGround(map, house.Doors[best]);
        return window.Lerp(door, 0.62f) with { Y = window.Y + (house.IsWall ? 5.6f : 2.6f) };
    }
}
