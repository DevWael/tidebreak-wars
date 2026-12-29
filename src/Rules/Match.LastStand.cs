namespace TidebreakWars.Rules;

// The end of a side that cannot make units any more. Without this the winner searches the whole map for its last buildings.
public sealed partial class Match
{
    /// <summary>
    /// Who has had nothing that makes units for this long shows his buildings to his enemies. A power plant and barracks take half a minute, so whoever
    /// still could build them has done so: the rest have no money, no place or no command structure.
    /// </summary>
    public const int ShowsLastAfter = 2 * 60 * Tide.TicksPerSecond;

    private readonly int[] _bareSince = new int[World.MostPlayers]; // for each side: 0 it has not had anything yet that makes units, -1 it has, otherwise the tick since which it has nothing

    /// <summary>Whether the enemies of a side see all its buildings, because it cannot make units any more.</summary>
    public bool ShowsLast(int side) => _bareSince[side] > 0 && World.Tick - _bareSince[side] >= ShowsLastAfter;

    /// <summary>Looks once a second. The buildings stay in sight until the side makes units again. The small map marks them once, in the moment it begins.</summary>
    private void ShowLastBuildings()
    {
        if (World.Tick % Tide.TicksPerSecond != 0 || Winner >= 0) return;
        Span<bool> makes = stackalloc bool[World.Sides];
        for (int i = 0; i < World.Count; i++) if (World.Alive[i] && World.TypeOf(i) is { Makes.Length: > 0, IsBuilding: true } type && type.Role != Role.Command) makes[World.Team[i]] = true;
        for (int side = 0; side < makes.Length; side++)
        {
            if (IsOut(side)) { _bareSince[side] = 0; continue; }
            if (makes[side]) _bareSince[side] = -1;
            else if (_bareSince[side] < 0) _bareSince[side] = World.Tick;
            if (!ShowsLast(side)) continue;
            bool begins = World.Tick - _bareSince[side] == ShowsLastAfter;
            for (int i = 0; i < World.Count; i++)
            {
                if (!World.Alive[i] || World.Team[i] != side || !World.TypeOf(i).IsBuilding) continue;
                foreach (TeamView view in World.Views) if (view.Team != side) view.Expose(i);
                if (begins) Tell(EventKind.LastShown, i, side, World.X[i], World.Y[i]);
            }
        }
    }

    private void AddLastStand(ref Hash hash)
    {
        for (int side = 0; side < World.Sides; side++) if (_bareSince[side] > 0) { hash.Add(side); hash.Add(_bareSince[side]); }
    }
}
