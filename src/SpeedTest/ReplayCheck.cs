using System.Diagnostics;
using System.IO.Compression;
using TidebreakWars.Rules;
using TidebreakWars.Saves;

/// <summary>Whole matches as replays: whether they are the same, how large they are, and how long it takes to play them again and to jump in them.</summary>
internal static class ReplayCheck
{
    public static int Run(string teams, string map, int minutes, BotLevel level, ulong seed)
    {
        MatchSetup setup = MatchSetup.Teams(seed, map, teams, level) with { Landmarks = true };
        var match = new Match(setup);
        match.World.KeepEvents = true;
        var chronicle = new Chronicle();
        double print = 0, note = 0, longest = 0;
        long start = Stopwatch.GetTimestamp();
        while (match.Winner < 0 && match.World.Tick < minutes * Chronicle.Minute)
        {
            long now = Stopwatch.GetTimestamp();
            chronicle.Print(match);
            double took = Stopwatch.GetElapsedTime(now).TotalMilliseconds;
            (print, longest) = (print + took, Math.Max(longest, took));
            match.World.Events.Clear();
            match.Step();
            now = Stopwatch.GetTimestamp();
            chronicle.Note(match);
            note += Stopwatch.GetElapsedTime(now).TotalMilliseconds;
        }
        double played = Stopwatch.GetElapsedTime(start).TotalSeconds;
        int ticks = match.World.Tick;
        Recording recording = Recording.Of(match, chronicle);
        byte[] all = Things.Write(recording);
        Console.WriteLine($"{teams} on {map}: {ticks / 1200.0:F1} min, {match.World.Count} slots, winner {match.Winner}, {recording.Orders.Length} orders. Played in {played:F1} s, {played * 1000 / ticks:F2} ms a tick.");
        Console.WriteLine($"  Writing it down: fingerprints {print:F0} ms in all, the longest {longest:F1} ms; moments {note:F0} ms in all, {note * 1000 / ticks:F1} us a tick. {all.Length / 1e6:F2} MB, packed {Packed(all) / 1e3:F0} KB");
        foreach (Moment moment in chronicle.Moments) Console.WriteLine($"    {moment.Tick / 1200.0:F1} {moment.Kind} {moment.Player} {moment.What}");
        recording = Things.Read<Recording>(all);
        start = Stopwatch.GetTimestamp();
        (MatchState state, Projector projector) = Projector.Begin(recording);
        double begin = Stopwatch.GetElapsedTime(start).TotalSeconds, step = 0, save = 0;
        int bad = 0;
        long size = 0, packed = 0;
        for (int minute = 0; state.Match.World.Tick < ticks; minute++)
        {
            start = Stopwatch.GetTimestamp();
            if (state.Match.Fingerprint() != recording.Chronicle.Prints[minute]) { bad++; Console.WriteLine($"  DIFFERENT at minute {minute}"); }
            byte[] bytes = state.Save(orders: false);
            size = bytes.Length;
            packed += Packed(bytes);
            save += Stopwatch.GetElapsedTime(start).TotalSeconds;
            start = Stopwatch.GetTimestamp();
            while (state.Match.World.Tick < Math.Min(ticks, (minute + 1) * Chronicle.Minute)) projector.Step(state.Match);
            step += Stopwatch.GetElapsedTime(start).TotalSeconds;
        }
        if (state.Match.Fingerprint() != recording.Last) { bad++; Console.WriteLine("  DIFFERENT at the end"); }
        Console.WriteLine($"  Again: a new match {begin:F1} s, steps {step:F1} s ({step * 1000 / ticks:F2} ms a tick), a state for each minute {save:F1} s in all, the last {size / 1e6:F1} MB, all packed {packed / 1e6:F1} MB");
        return bad + Jumps(recording);
    }

    /// <summary>Jumps to and fro, as a player does with the line of a replay.</summary>
    private static int Jumps(Recording recording)
    {
        int bad = 0;
        long start = Stopwatch.GetTimestamp();
        using var timeline = new Timeline(recording);
        List<ulong> prints = recording.Chronicle.Prints;
        int last = prints.Count - 1;
        foreach (int minute in (ReadOnlySpan<int>)[0, last, last / 2, last / 2 + 1, 1, last, last / 3])
        {
            long now = Stopwatch.GetTimestamp();
            Match there = timeline.Reach(minute * Chronicle.Minute).GetAwaiter().GetResult().State.Match;
            bool same = there.World.Tick == minute * Chronicle.Minute && there.Fingerprint() == prints[minute];
            if (!same) bad++;
            Console.WriteLine($"  Jump to minute {minute}: {Stopwatch.GetElapsedTime(now).TotalSeconds:F2} s {(same ? "same" : "DIFFERENT")}");
        }
        Match end = timeline.Reach(recording.Ticks).GetAwaiter().GetResult().State.Match;
        if (end.Fingerprint() != recording.Last || timeline.Wrong != null) { bad++; Console.WriteLine($"  DIFFERENT at the end {timeline.Wrong}"); }
        Console.WriteLine($"  All jumps {Stopwatch.GetElapsedTime(start).TotalSeconds:F1} s, {timeline.States} states, {timeline.Memory / 1e6:F0} MB");
        return bad;
    }

    private static long Packed(byte[] bytes)
    {
        using var small = new MemoryStream();
        using (var zip = new DeflateStream(small, CompressionLevel.Fastest, true)) zip.Write(bytes);
        return small.Length;
    }
}
