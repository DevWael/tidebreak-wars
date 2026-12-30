using TidebreakWars.Rules;

/// <summary>
/// The word falls after "middle": what the two of a team did in the last hundred seconds before the first main building fell, when that is before minute 11.
/// Every five seconds: what enemies stand within 200 and 400 m of it, what its owner and his friend have within 200 m and altogether, whether help was called, and what the friend does.
/// </summary>
internal static class Falls
{
    private const int Until = 11 * 60 * Tide.TicksPerSecond, Lines = 21;

    public static string Tell(MatchSetup setup)
    {
        var match = new Match(setup);
        World world = match.World;
        var last = new Dictionary<int, Queue<string>>();
        var calls = new HashSet<int>(); // the numbers of the alarms
        var hearts = new Dictionary<int, int>(); // by player: the cell of his main building
        while (match.Winner < 0 && world.Tick < Until)
        {
            match.Step();
            world.Events.Clear();
            foreach (Call c in match.Calls) if (c.Kind == CallKind.Defend) calls.Add(c.Number);
            if (world.Tick % (5 * Tide.TicksPerSecond) != 0) continue;
            for (int p = 0; p < setup.Players.Length; p++)
            {
                int heart = Enumerable.Range(0, world.Count).Where(i => world.Alive[i] && world.Player[i] == p && world.TypeOf(i).Role == Role.Command).FirstOrDefault(-1);
                if (heart < 0)
                {
                    if (!hearts.ContainsKey(p)) continue;
                    return $"{setup.Map} {setup.Seed}: player {p} ({setup.Players[p].Country}) loses it at {world.Tick / 1200.0:F1}\n" + string.Join('\n', last[p]);
                }
                hearts[p] = world.CellOf(heart);
                if (!last.TryGetValue(p, out Queue<string>? lines)) last[p] = lines = [];
                if (lines.Count == Lines) lines.Dequeue();
                lines.Enqueue(Line(match, p, heart));
            }
        }
        return $"{setup.Map} {setup.Seed}: none, {calls.Count} alarms";
    }

    private static string Line(Match match, int p, int heart)
    {
        World world = match.World;
        int side = world.Team[heart], friend = Enumerable.Range(0, match.Players.Length).First(o => o != p && match.Setup.Players[o].Side == side);
        long[] foes = new long[2], own = new long[2], his = new long[3];
        var from = new Dictionary<int, long>();
        for (int i = 0; i < world.Count; i++)
        {
            if (!world.Alive[i] || world.TypeOf(i) is not { Damage: > 0, IsBuilding: false } type) continue;
            long far = world.DistanceBetween(i, heart);
            int ring = far < 200_000L * 200_000 ? 0 : 1;
            if (world.Team[i] != side) { if (ring == 0) from[world.Player[i]] = from.GetValueOrDefault(world.Player[i]) + type.Cost; if (far < 400_000L * 400_000) foes[ring] += type.Cost; }
            else if (world.Player[i] == p) own[ring] += type.Cost;
            else if (world.Player[i] == friend) his[world.Kind[i] is Mover.Ship ? 2 : ring] += type.Cost;
        }
        int gap = (int)Math.Sqrt(Enumerable.Range(0, world.Count).Where(i => world.Alive[i] && world.Player[i] == friend && world.TypeOf(i).Role == Role.Command).Select(i => (double)world.DistanceBetween(i, heart)).FirstOrDefault()) / 1000;
        bool called = match.IsInAlarm(p);
        string does = match.BuilderOf((byte)friend)?.Helping is { } help ? $"{help.Kind} for {help.From} since {(world.Tick - help.Began) / 20} s{(help.Arrived > 0 ? ", there" : "")}" : "nothing";
        return $"  {world.Tick / 1200.0,5:F2} heart {world.Health[heart] / world.TypeOf(heart).Health,3} % | enemies {foes[0],5} +{foes[1],5} ({string.Join(" ", from.OrderBy(f => f.Key).Select(f => $"{f.Key}:{f.Value}"))}) | own {own[0],5} +{own[1],5} | friend {his[0],5} +{his[1],5} ships {his[2]}, {gap} m | {(called ? "CALLED" : "")}{(match.IsInAlarm(friend) ? " friend in alarm" : "")} friend does {does}";
    }
}
