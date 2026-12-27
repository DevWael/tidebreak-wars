using System.Diagnostics;
using TidebreakWars.Rules;

/// <summary>Teams of computers who help each other against teams who do not, each match twice with the sides changed: who wins, how often help comes in time, and what a tick costs.</summary>
internal static class Allies
{
    private sealed class Counts
    {
        public int Won, Lost, Open, Defends, Attacks, AskedDefence, AskedAttack, SavedInTime, Late, Turned, Reached, Rings;
        public long Way, Ticks;
        public double With;
        public void Add(Counts c)
        {
            (Won, Lost, Open, Defends, Attacks) = (Won + c.Won, Lost + c.Lost, Open + c.Open, Defends + c.Defends, Attacks + c.Attacks);
            (AskedDefence, AskedAttack, SavedInTime, Late, Turned, Reached, Rings) = (AskedDefence + c.AskedDefence, AskedAttack + c.AskedAttack, SavedInTime + c.SavedInTime, Late + c.Late, Turned + c.Turned, Reached + c.Reached, Rings + c.Rings);
            (Way, Ticks, With) = (Way + c.Way, Ticks + c.Ticks, With + c.With);
        }
    }

    public static int Show(string map, string teams, int pairs, BotLevel level, string[] args)
    {
        string Word(string name, string normal) => args.FirstOrDefault(a => a.StartsWith(name + "="))?[(name.Length + 1)..] ?? normal;
        ulong from = ulong.Parse(Word("from", "1"));
        int minutes = int.Parse(Word("minutes", "45"));
        bool story = args.Contains("story"), none = args.Contains("nobody"), both = args.Contains("both");
        Builder.Alone = (match, player) => none || !both && match.Setup.Players[player].Side != (match.Setup.StartMoney - 6000);
        var all = new Counts();
        Parallel.For(0, pairs * 2, new ParallelOptions { MaxDegreeOfParallelism = int.Parse(Word("threads", "1")) }, n =>
        {
            // The side that helps is told by one brine-fire more at the start.
            int helps = n % 2;
            MatchSetup setup = MatchSetup.Teams(from + (ulong)(n / 2), map, teams, level) with { StartMoney = 6000 + helps };
            Counts c = Play(setup, helps, minutes, story);
            lock (all)
            {
                all.Add(c);
                Console.WriteLine($"seed {setup.Seed} side {helps} helps: {(c.Won > 0 ? "won" : c.Lost > 0 ? "LOST" : "open")} after {c.Ticks / 1200.0:F0} min, {c.With / c.Ticks:F2} ms a tick; asked for defence {c.AskedDefence}, helped {c.Defends}, in time {c.SavedInTime}; asked to attack {c.AskedAttack}, went {c.Attacks}, got there {c.Reached}");
            }
        });
        Console.WriteLine($"{map} {teams} {level}: with help {all.Won}, without {all.Lost}, open {all.Open}");
        Console.WriteLine($"bases in danger: asked {all.AskedDefence} times ({all.AskedDefence / (double)(pairs * 2):F1} in a match), somebody went {all.Defends} times, in time {all.SavedInTime}, after it was over {all.Late}, turned round {all.Turned}, {all.Way / 20.0 / Math.Max(1, all.SavedInTime + all.Reached):F0} s on the way");
        Console.WriteLine($"attacks together: asked {all.AskedAttack} times, went {all.Attacks} times, got there or destroyed it on the way {all.Reached}; rings that a person in place of the first player would see {all.Rings / (double)(pairs * 2):F1} in a match");
        return 0;
    }

    private static Counts Play(MatchSetup setup, int side, int minutes, bool story)
    {
        var match = new Match(setup);
        var c = new Counts();
        int players = match.Players.Length, last = 0, rest = 0;
        var busy = new (CallKind Kind, byte From, int Began, int Arrived, int Target)?[players];
        while (match.Winner < 0 && match.World.Tick < minutes * 1200)
        {
            long start = Stopwatch.GetTimestamp();
            match.Step();
            c.With += Stopwatch.GetElapsedTime(start).TotalMilliseconds;
            foreach (Call call in match.Calls)
            {
                if (call.Number <= last || setup.Players[call.From].Side != side) continue;
                last = call.Number;
                if (call.Kind == CallKind.Defend) c.AskedDefence++; else c.AskedAttack++;
                if (call.To == (side == 0 ? 0 : players / 2) && match.World.Tick >= rest) { c.Rings++; rest = match.World.Tick + (call.Kind == CallKind.Defend ? 150 : 330) * 20; }
                if (story) Console.WriteLine($"  {match.World.Tick / 1200.0:F1} min: {call.From} asks {call.To}: {call.Kind}");
            }
            for (int p = 0; p < players; p++)
            {
                var now = match.BuilderOf(p)?.Helping;
                if (now is { } n && (busy[p] is not { } old || old.Began != n.Began))
                {
                    if (n.Kind == CallKind.Defend) c.Defends++; else c.Attacks++;
                    if (story) Console.WriteLine($"  {match.World.Tick / 1200.0:F1} min: {p} GOES for {n.From}: {n.Kind}, army {match.ArmySize(p)}");
                }
                if (now is { Arrived: > 0 } there && busy[p] is { Arrived: 0 })
                {
                    if (there.Kind == CallKind.Defend) c.SavedInTime++; else c.Reached++;
                    c.Way += there.Arrived - there.Began;
                    if (story) Console.WriteLine($"  {match.World.Tick / 1200.0:F1} min: {p} is there for {there.From} after {(there.Arrived - there.Began) / 20} s");
                }
                if (now == null && busy[p] is { Arrived: 0 } gone)
                {
                    if (gone.Kind == CallKind.Defend && !match.Calls.Any(k => k.From == gone.From && k.Kind == CallKind.Defend)) c.Late++; else if (gone.Target >= 0 && match.World.SlotOf(gone.Target) < 0) { c.Reached++; c.Way += match.World.Tick - gone.Began; } else c.Turned++;
                    if (story) Console.WriteLine($"  {match.World.Tick / 1200.0:F1} min: {p} gives up for {gone.From}: {gone.Kind} after {(match.World.Tick - gone.Began) / 20} s");
                }
                if (now == null && story && busy[p] is { Arrived: > 0 } done) Console.WriteLine($"  {match.World.Tick / 1200.0:F1} min: {p} is done for {done.From}: {done.Kind} after {(match.World.Tick - done.Arrived) / 20} s there");
                busy[p] = now;
            }
        }
        c.Ticks = match.World.Tick;
        if (match.Winner < 0) c.Open = 1; else if (match.Winner == side) c.Won = 1; else c.Lost = 1;
        return c;
    }
}
