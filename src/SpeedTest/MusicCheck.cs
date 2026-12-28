using System.Diagnostics;
using System.Globalization;
using System.Text;
using TidebreakWars.Film;
using TidebreakWars.Film.Music;
using TidebreakWars.Rules;

/// <summary>Plays a match without a window and prints the line of its music: what plays when, and why. With line=FILE it writes down every voice, for tools/sounds/score.py.</summary>
internal static class MusicCheck
{
    private const int Pictures = 60; // a second

    public static int Run(string teams, string map, int minutes, BotLevel level, ulong seed, SeaSpeed sea, DayChoice day, string[] args)
    {
        string? Option(string name) => args.FirstOrDefault(a => a.StartsWith(name + "="))?[(name.Length + 1)..];
        MatchSetup setup = args.Contains("survival") ? MatchSetup.Survive(seed, map, level, BotLevel.Hard)
            : MatchSetup.Teams(seed, map, teams, level, mode: args.Contains("vents") ? MatchMode.Vents : MatchMode.Bases) with { Landmarks = args.Contains("places"), Harbour = args.Contains("harbour"), Boons = args.Contains("powers"), Giants = args.Contains("giants") };
        string[] countries = (Option("countries") ?? "egypt,russia,usa,iran,france,china,germany,north-korea").Split(',');
        setup = setup.With([.. setup.Players.Select((_, n) => countries[n % countries.Length])]) with { Sea = sea, Hour = day };
        setup.Players[0] = setup.Players[0] with { Computer = Enum.Parse<BotLevel>(Option("first") ?? level.ToString(), true) };
        double speed = double.Parse(Option("speed") ?? "1", CultureInfo.InvariantCulture);
        var match = new Match(setup);
        match.World.KeepEvents = true;
        var line = new List<Bar>();
        var (sense, conductor, band, story) = (new Sense(match.World.SideOf(0)), new Conductor(), new Band((int)(seed % 3)) { Line = line }, new Story());
        var written = new StringBuilder();
        var changes = new List<(double Time, Cue Cue, string Why)> { (0, conductor.Now, conductor.Why) };
        var stresses = new List<(double Time, string What)>();
        bool full = false, doom = false;
        long spent = 0;
        var ticks = new List<long>();
        double time = 0, last = 0, loudest = 0;
        int pictures = 0, most = 0;
        var readings = new List<(double Time, Reading Now)>();
        bool old = args.Contains("old");
        var before = new Before((int)(seed % 3));
        while (match.Winner < 0 && match.World.Tick < minutes * 1200)
        {
            match.World.Events.Clear();
            match.Step();
            story.Note(match);
            long begin = Stopwatch.GetTimestamp();
            if (sense.Note(match) is { } now)
            {
                if (conductor.Hear(now, time - last)) changes.Add((time, conductor.Now, conductor.Why));
                if (conductor.Full != full) { full = !full; stresses.Add((time, full ? "drums" : "no-drums")); }
                if (conductor.Doom && !doom) stresses.Add((time, "weapon"));
                doom = conductor.Doom;
                last = time;
                band.Follow(conductor.Now, now, conductor.Full, conductor.Doom);
                readings.Add((time, now));
                most = Math.Max(most, now.Heat);
            }
            long took = Stopwatch.GetTimestamp() - begin;
            spent += took;
            if (match.World.Tick > 200) ticks.Add(took);
            for (double until = match.World.Tick / (20 * speed); time < until; pictures++)
            {
                begin = Stopwatch.GetTimestamp();
                band.Advance(1.0 / Pictures);
                if (old) before.Advance(1.0 / Pictures, readings.Count > 0 ? readings[^1].Now.Heat / 200f : 0);
                spent += Stopwatch.GetTimestamp() - begin;
                time += 1.0 / Pictures;
                loudest = Math.Max(loudest, Math.Min(band.Voices[0].Gain, band.Voices[1].Gain));
                if (pictures % 3 == 0) if (old) before.Write(written, time); else Write(written, time, band);
            }
        }
        Console.WriteLine($"{teams} on {map}, seed {seed}: {match.World.Tick / 1200.0:F1} min, winner {match.Winner}, {changes.Count - 1} changes, hottest {most}, two pieces together at most at {loudest:P0} of their loudness");
        Console.WriteLine($"  Time: {Stopwatch.GetElapsedTime(0, spent).TotalMilliseconds / Math.Max(1, pictures):F4} ms in a picture, 999 of 1000 ticks below {Stopwatch.GetElapsedTime(0, ticks.Order().ElementAtOrDefault(ticks.Count * 999 / 1000)).TotalMilliseconds:F3} ms");
        foreach ((double at, string what) in changes.Select(c => (c.Time, $"{c.Cue,-7} {c.Why}")).Concat(stresses.Select(s => (s.Time, $"        over it: {s.What}"))).OrderBy(c => c.Item1)) Console.WriteLine($"  {(int)at / 60,3}:{at % 60:00} {what}");
        if (args.Contains("bars")) foreach (Bar one in line) Console.WriteLine($"      {(int)one.Time / 60,3}:{one.Time % 60:00.00} {one.Cue,-7} {one.What,-12} {one.Piece} bar {one.At:F2}");
        double gap = changes.Skip(1).Zip(changes.Skip(2), (a, b) => b.Time - a.Time).DefaultIfEmpty(99).Min();
        int back = changes.Skip(2).Where((c, n) => c.Cue == changes[n].Cue && c.Time - changes[n + 1].Time < 45).Count();
        Console.WriteLine($"  Shortest stay {gap:F0} s, back and forth {back} times");
        if (Option("line") is { } file)
        {
            foreach ((double at, Reading now) in readings) written.AppendLine(FormattableString.Invariant($"R {at:F2} {now.Heat} {now.Lost} {now.Coming} {now.Water:F2} {(now.Strike ? 1 : 0)} {(now.Giant ? 1 : 0)} {(now.Dark ? 1 : 0)} {(now.Met ? 1 : 0)}"));
            foreach ((double at, Cue cue, string why) in changes) written.AppendLine(FormattableString.Invariant($"C {at:F2} {cue} {why}"));
            foreach ((double at, string what) in stresses) written.AppendLine(FormattableString.Invariant($"S {at:F2} {what}"));
            foreach (Bar one in line) written.AppendLine(FormattableString.Invariant($"B {one.Time:F2} {one.Cue} {(one.Piece == "" ? "-" : one.Piece)} {one.At:F2} {one.What}"));
            foreach (Turn turn in story.Turns()) written.AppendLine(FormattableString.Invariant($"T {turn.Tick / (20 * speed):F2} {turn.Kind} {turn.Side}"));
            File.WriteAllText(file, written.ToString());
        }
        return gap >= 19.9 && back == 0 && loudest < 0.75 ? 0 : 1;
    }

    private static void Write(StringBuilder to, double time, Band band)
    {
        for (int n = 0; n < band.Voices.Length; n++)
            if (band.Voices[n] is { File: not null } voice)
                to.AppendLine(FormattableString.Invariant($"V {time:F3} {n} {voice.Begun} {voice.File} {voice.At:F4} {voice.Volume:F4} {voice.Cut:F0} {voice.Pitch:F4}"));
    }

    /// <summary>How the music was before: two moods, a cross-fade of 2.2 seconds, each piece from its beginning and always at full loudness. To compare. The fighting near the view is not known here, so it is the fighting of the whole match.</summary>
    private sealed class Before(int first)
    {
        private readonly (string File, double At, double In, int Begun)[] _players = [("music_calm" + first, 0, 0, 1), ("", 0, 0, 0)];
        private int _now, _count = 1;
        private bool _fights;
        private double _stayed;

        public void Advance(double seconds, float heat)
        {
            _stayed += seconds;
            for (int n = 0; n < 2; n++) _players[n] = _players[n] with { At = _players[n].At + seconds, In = Math.Clamp(_players[n].In + (n == _now ? seconds : -seconds) / 2.2, 0, 1) };
            bool turn = _fights ? heat < 0.12f && _stayed > 14 : heat > 0.45f && _stayed > 4;
            double length = _players[_now].File switch { "music_calm0" => 292, "music_calm1" => 199, "music_calm2" => 196, "music_fight0" => 202, "music_fight1" => 210, _ => 127 };
            if (!turn && _players[_now].At < length - 2.2) return;
            if (turn) (_fights, _stayed) = (!_fights, 0);
            _now = 1 - _now;
            _players[_now] = ($"music_{(_fights ? "fight" : "calm")}{(first + ++_count) % 3}", 0, _fights ? 0.6 : 0, _count);
        }

        public void Write(StringBuilder to, double time)
        {
            for (int n = 0; n < 2; n++)
                if (_players[n].In > 0) to.AppendLine(FormattableString.Invariant($"V {time:F3} {n} {_players[n].Begun} {_players[n].File} {_players[n].At:F4} {Math.Sin(_players[n].In * Math.PI / 2):F4} 20000 1"));
        }
    }
}
