namespace TidebreakWars.Rules;

// The heart of a beaten base takes the rest with it. A computer that has lost its last main building, and has next to no army left against
// the one that did it, is beaten: nobody has to look for its last barracks behind a hill, or for a yard out in the water that no tank
// reaches. Its houses blow up one after the other, from the main building outwards, and the match is over. Never for a side with a person in it.
public sealed partial class Match
{
    private const int CollapseEvery = 7;        // ticks between two rounds of explosions
    private const int CollapseRounds = 16;      // so all is over after less than six seconds, however large the base is
    private const int BeatenPart = 3;           // its army is worth less than one in so many of that of its strongest enemy
    private const int CollapseFrom = 5 * 60 * Tide.TicksPerSecond; // before that nobody has an army, and a lost main building says nothing

    private readonly int[] _heart = new int[World.MostPlayers]; // for each side: the cell of its main building and 1, or 0
    private readonly int[] _falling = new int[World.MostPlayers]; // for each side: how many buildings go in each round, or 0

    /// <summary>Whether what is left of a side blows up now.</summary>
    public bool IsCollapsing(int side) => _falling[side] > 0;

    private bool CanCollapse(int side) => Setup.Survival == false && Setup.War == 0 && !Setup.Players.Any(p => p.Side == side && p.Computer == null);

    private void RunCollapse()
    {
        int tick = World.Tick;
        if (Winner >= 0) return;
        if (tick % CollapseEvery == 0) for (int side = 0; side < World.Sides; side++) if (_falling[side] > 0) BlowUp(side);
        if (tick % Tide.TicksPerSecond == 0 && tick >= CollapseFrom) SeeHearts();
    }

    /// <summary>Once a second: which side has just lost its last main building, and is beaten.</summary>
    private void SeeHearts()
    {
        Span<int> hearts = stackalloc int[World.Sides], left = stackalloc int[World.Sides];
        Span<long> armies = stackalloc long[World.Sides];
        hearts.Clear(); left.Clear(); armies.Clear();
        for (int i = 0; i < World.Count; i++)
        {
            if (!World.Alive[i] || World.IsCopy(i)) continue;
            UnitType type = World.TypeOf(i);
            int side = World.Team[i];
            if (type.Role is Role.Command or Role.BaseVehicle) hearts[side] = World.CellOf(i) + 1;
            if (type.IsBuilding && !type.IsOfPlace) left[side]++; else if (type.Damage > 0) armies[side] += type.Cost;
        }
        for (int side = 0; side < World.Sides; side++)
        {
            int had = _heart[side];
            if (hearts[side] > 0) { _heart[side] = hearts[side]; continue; }
            if (had == 0 || _falling[side] > 0 || left[side] == 0 || IsOut(side) || !CanCollapse(side)) continue;
            long most = 0;
            for (int other = 0; other < World.Sides; other++) if (other != side && !IsOut(other)) most = Math.Max(most, armies[other]);
            if (armies[side] * BeatenPart < most) _falling[side] = Math.Max(1, (left[side] + CollapseRounds - 1) / CollapseRounds);
        }
    }

    /// <summary>The next ones, those nearest to where the main building stood. The last one that makes anything goes last of all, because with it the match is over.</summary>
    private void BlowUp(int side)
    {
        // Its enemies see all of it: also the yard behind the cape that nobody has found.
        for (int i = 0; i < World.Count; i++)
            if (World.Alive[i] && World.Team[i] == side && World.TypeOf(i) is { IsBuilding: true, IsOfPlace: false })
                foreach (TeamView view in World.Views) if (view.Team != side) view.Expose(i);
        int x = Map.CentreX(_heart[side] - 1), y = Map.CentreY(_heart[side] - 1);
        for (int n = _falling[side]; n > 0; n--)
        {
            int next = -1, last = -1, cores = 0;
            long nearest = long.MaxValue;
            for (int i = 0; i < World.Count; i++)
            {
                if (!World.Alive[i] || World.Team[i] != side || World.TypeOf(i) is not { IsBuilding: true, IsOfPlace: false }) continue;
                if (World.TypeOf(i).IsCore) cores++;
                long dx = World.X[i] - x, dy = World.Y[i] - y, far = dx * dx + dy * dy;
                if (far < nearest) (nearest, next) = (far, i);
            }
            if (next >= 0 && cores == 1 && World.TypeOf(next).IsCore) (last, next) = (next, Other(side, next, x, y));
            if (next < 0) next = last;
            if (next < 0) return;
            World.Remove(next, EventKind.Destroyed);
        }
    }

    /// <summary>The nearest building of a side besides one, or -1.</summary>
    private int Other(int side, int but, int x, int y)
    {
        int best = -1;
        long nearest = long.MaxValue;
        for (int i = 0; i < World.Count; i++)
        {
            if (i == but || !World.Alive[i] || World.Team[i] != side || World.TypeOf(i) is not { IsBuilding: true, IsOfPlace: false }) continue;
            long dx = World.X[i] - x, dy = World.Y[i] - y, far = dx * dx + dy * dy;
            if (far < nearest) (nearest, best) = (far, i);
        }
        return best;
    }

    private void AddCollapse(ref Hash hash)
    {
        for (int side = 0; side < World.Sides; side++) if (_falling[side] > 0) { hash.Add(side); hash.Add(_falling[side]); }
    }
}
