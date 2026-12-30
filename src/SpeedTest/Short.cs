using TidebreakWars.Rules;

/// <summary>
/// Somebody orders much more than he can pay: when is each thing ready, by who gets the money? He has every kind of maker, and the money of a
/// small base comes in. After a minute he orders one turret more, as somebody does who is attacked. See docs/arrive-together.md.
/// </summary>
internal static class Short
{
    public static int Show(string[] args)
    {
        foreach (int income in (int[])[600, 1200, 2400])
            foreach (Purse purse in (Purse[])[Purse.Everybody, Purse.Turns])
            {
                var match = new Match(MatchSetup.Bases(1, null, null) with { Map = "Storm Coast" });
                World world = match.World;
                PlayerState me = match.Players[0];
                me.Purse = purse;
                int Of(Role role) => match.Own(0, role);
                int home = world.Map.Home(world.StartOf(0), Mover.Land);
                int spot = 0;
                foreach (Role role in (Role[])[Role.Power, Role.Power, Role.Power, Role.Barracks, Role.Factory, Role.Tech])
                {
                    int type = Of(role);
                    for (; spot < world.Map.Cells; spot++)
                    {
                        int cell = home + (spot % 60 - 30) + (spot / 60 - 30) * world.Map.Width;
                        if (spot >= 3600) break;
                        if (world.Map.InGrid(cell) && world.CanPlace(type, cell)) { world.Add(type, 0, cell); break; }
                    }
                }
                match.Step();
                me.Money = 300;
                var orders = new List<int>();
                void Build(int type) { if (match.WhyNot(0, type) == Lack.None) { orders.Add(type); match.Give(new Command(0, OrderKind.Build, -1, -1, [world.IdOf(MakerOf(type))], Type: type)); match.Step(); } else Console.WriteLine($"cannot: {world.Types[type].Id} {match.WhyNot(0, type)}"); }
                int MakerOf(int type) => Enumerable.Range(0, world.Count).First(i => world.Alive[i] && world.Player[i] == 0 && world.Types[type].MadeBy.Contains(world.Type[i]));
                foreach (Role role in (Role[])[Role.AntiAir, Role.Tank, Role.Rifles, Role.Tank, Role.Turret, Role.Rockets, Role.Raider, Role.Rifles, Role.Power, Role.Tank]) if (Of(role) >= 0) Build(Of(role));
                var line = new List<string>();
                int had = me.Queue.Count, moment = 0;
                double sum = 0;
                bool late = false;
                Job[] before = [.. me.Queue];
                for (int t = 0; t < 30 * 1200 && (me.Queue.Any(j => !j.Ready) || !late); t++)
                {
                    if (t % 10 == 0) me.Money += income / 120;
                    me.Owed = 0;
                    if (t == 1200) { Build(Of(Role.Turret)); late = true; moment = t; }
                    Job[] was = [.. me.Queue];
                    match.Step();
                    foreach (Job job in was.Where(j => !j.Ready)) if (was.Count(j => j.Type == job.Type && !j.Ready) > me.Queue.Count(j => j.Type == job.Type && !j.Ready)) { line.Add($"{world.Types[job.Type].Id} {t / 20}"); sum += t / 20.0; break; }
                    me.Queue.RemoveAll(j => j.Ready); // he puts it down at once
                }
                Console.WriteLine($"{income,5} a minute, {purse,-9}: {line.Count} ready after {sum / Math.Max(1, line.Count):F0} s on average: {string.Join(", ", line)}; the last turret was ordered at {moment / 20} s");
            }
        return 0;
    }
}
