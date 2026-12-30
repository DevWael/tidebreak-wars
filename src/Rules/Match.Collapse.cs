namespace TidebreakWars.Rules;

// The heart of a beaten base takes the rest with it. A computer that has lost its last main building in a fight, and has next to no army left against
// its enemies, is beaten: nobody has to look for its last barracks behind a hill, or for a yard out in the water that no tank
// reaches. Its houses blow up one after the other, from the main building outwards, and the match is over. Never for a side with a person in it.
public sealed partial class Match
{
    private const int CollapseEvery = 7;        // ticks between two rounds of explosions
    private const int CollapseRounds = 16;      // so all is over after less than six seconds, however large the base is
    private const long AtBase = 300_000;       // mm around the main building: who is there has a part in its fall
    private const int BeatenPart = 3;           // its army is worth less than one in so many of that of its strongest enemy
    private const int CollapseFrom = 5 * 60 * Tide.TicksPerSecond; // before that nobody has an army, and a lost main building says nothing

    private readonly int[] _heart = new int[World.MostPlayers]; // for each player: the cell of his main building and 1, or 0
    private readonly int[] _falling = new int[World.MostPlayers]; // for each player: how many buildings go in each round, or 0

    /// <summary>Whether what is left of a player blows up now.</summary>
    public bool IsCollapsing(int player) => _falling[player] > 0;

    private bool CanCollapse(int player) => Setup.Survival == false && Setup.War == 0 && !Players[player].Out && !Setup.Players.Any(p => p.Side == Setup.Players[player].Side && p.Computer == null);

    private void RunCollapse()
    {
        int tick = World.Tick;
        if (Winner >= 0) return;
        if (tick % CollapseEvery == 0) for (int p = 0; p < Players.Length; p++) if (_falling[p] > 0) BlowUp(p);
        if (tick % Tide.TicksPerSecond == 0 && tick >= CollapseFrom) SeeHearts();
    }

    /// <summary>Once a second: who has just lost his last main building, and is beaten. A friend who still stands does not save him: he takes over what is left of the army.</summary>
    private void SeeHearts()
    {
        Span<int> hearts = stackalloc int[Players.Length], left = stackalloc int[Players.Length];
        Span<long> armies = stackalloc long[Players.Length];
        hearts.Clear(); left.Clear(); armies.Clear();
        for (int i = 0; i < World.Count; i++)
        {
            if (!World.Alive[i] || World.IsCopy(i) || World.Player[i] >= Players.Length) continue;
            int p = World.Player[i];
            UnitType type = World.TypeOf(i);
            if (type.Role is Role.Command or Role.BaseVehicle) hearts[p] = World.CellOf(i) + 1;
            if (type.IsBuilding && !type.IsOfPlace) left[p]++; else if (type.Damage > 0) armies[p] += type.Cost;
        }
        for (int p = 0; p < Players.Length; p++)
        {
            int had = _heart[p];
            if (hearts[p] > 0) { (_heart[p], _falling[p]) = (hearts[p], 0); continue; } // also when a base vehicle has just come out of a factory
            if (had == 0 || _falling[p] > 0 || left[p] == 0 || !CanCollapse(p)) continue;
            // Among several sides only those count who stand at his base. A rich one at the other end of the map has not beaten him.
            bool many = false;
            for (int o = 0; o < Players.Length; o++) many |= !Players[o].Out && Setup.Players[o].Side != Setup.Players[p].Side && Setup.Players[o].Side != Setup.Players[LastEnemy(p)].Side;
            long most = 0;
            for (int o = 0; o < Players.Length; o++) if (Setup.Players[o].Side != Setup.Players[p].Side && !Players[o].Out) most = Math.Max(most, many ? ArmyNear(o, had - 1) : armies[o]);
            if (armies[p] * BeatenPart < most) _falling[p] = Math.Max(1, (left[p] + CollapseRounds - 1) / CollapseRounds);
        }
    }

    /// <summary>One of the enemies of a player who still stand, or himself.</summary>
    private int LastEnemy(int player)
    {
        for (int o = 0; o < Players.Length; o++) if (!Players[o].Out && Setup.Players[o].Side != Setup.Players[player].Side) return o;
        return player;
    }

    /// <summary>What the units of a player are worth that stand around a cell.</summary>
    private long ArmyNear(int player, int cell)
    {
        long worth = 0, x = Map.CentreX(cell), y = Map.CentreY(cell);
        for (int i = 0; i < World.Count; i++)
            if (World.Alive[i] && World.Player[i] == player && !World.IsCopy(i) && World.TypeOf(i) is { IsBuilding: false, Damage: > 0 } type && World.X[i] - x is var dx && World.Y[i] - y is var dy && dx * dx + dy * dy < AtBase * AtBase) worth += type.Cost;
        return worth;
    }

    /// <summary>Engineers have taken a main building. Then the rest stays for them too, and does not blow up.</summary>
    private void SpareBase(int player) => _heart[player] = 0;

    /// <summary>The next ones, those nearest to where the main building stood. The last one that makes anything goes last of all, because with it he is out.</summary>
    private void BlowUp(int player)
    {
        // Its enemies see all of it: also the yard behind the cape that nobody has found.
        int side = Setup.Players[player].Side;
        for (int i = 0; i < World.Count; i++) if (IsLeft(i, player)) foreach (TeamView view in World.Views) if (view.Team != side) view.Expose(i);
        int x = Map.CentreX(_heart[player] - 1), y = Map.CentreY(_heart[player] - 1);
        for (int n = _falling[player]; n > 0; n--)
        {
            int cores = 0;
            for (int i = 0; i < World.Count; i++) if (IsLeft(i, player) && World.TypeOf(i).IsCore) cores++;
            int next = Nearest(player, -1, x, y);
            if (next >= 0 && cores == 1 && World.TypeOf(next).IsCore && Nearest(player, next, x, y) is >= 0 and var other) next = other;
            if (next < 0) { _falling[player] = 0; return; }
            World.Remove(next, EventKind.Destroyed);
        }
    }

    private bool IsLeft(int i, int player) => World.Alive[i] && World.Player[i] == player && World.TypeOf(i) is { IsBuilding: true, IsOfPlace: false };

    /// <summary>The nearest building of a player besides one, or -1.</summary>
    private int Nearest(int player, int but, int x, int y)
    {
        int best = -1;
        long nearest = long.MaxValue;
        for (int i = 0; i < World.Count; i++)
        {
            if (i == but || !IsLeft(i, player)) continue;
            long dx = World.X[i] - x, dy = World.Y[i] - y, far = dx * dx + dy * dy;
            if (far < nearest) (nearest, best) = (far, i);
        }
        return best;
    }

    private void AddCollapse(ref Hash hash)
    {
        for (int p = 0; p < Players.Length; p++) if (_falling[p] > 0) { hash.Add(p); hash.Add(_falling[p]); }
    }
}
