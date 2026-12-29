using Godot;
using TidebreakWars.Film.Music;
using TidebreakWars.Rules;
using Tune = TidebreakWars.Film.Music.Piece;

namespace TidebreakWars.Game;

// The music of a battle as it leaves the game: the bars meet, no two pieces are loud together, a pause stops it, and it costs next to nothing.
public partial class SoundTest
{
    private async Task ExamineMusic(Battle battle)
    {
        Music music = main.Music;
        BattleMusic play = music.Battle;
        music.Set(Music.Mood.Silent);
        await Frames(100);
        (BattleMusic.Spent, BattleMusic.Most, BattleMusic.Pictures) = (0, 0, 0);
        var line = new List<Bar>();
        var band = new Band(0) { Line = line };
        play.Rehearse(battle, band);
        foreach (string other in (string[])["Effects", "Voices", "Ambience", "Commanders"]) AudioServer.SetBusMute(AudioServer.GetBusIndex(other), true); // no text
        // What the match would say, one after the other. The music does not know that nothing of it is true.
        (Cue Cue, double Seconds)[] course = [(Cue.Scout, 7), (Cue.Comes, 6), (Cue.Fight, 6), (Cue.Fight, 7), (Cue.Giant, 6), (Cue.After, 11), (Cue.Comes, 5), (Cue.Ahead, 6), (Cue.Last, 5)];
        var ear = _out;
        float both = 0;
        double longest = 0; // a picture, in seconds
        // Without a sound card the engine tells its place only every 93 ms, with one about every 15. So how far behind the line a change is seen says
        // nothing about the band. What counts: two pictures before it, the place that was told had not yet passed the line.
        var turns = new List<(Bar Bar, double Before, double After)>(); // seconds from the bar line, of the piece that leaves and of the one that comes
        (string? File, double At) last = default, older = default;
        int seen = 0;
        static double FromLine(string piece, double bar) => (bar - Math.Round(bar)) * Tune.Find(piece).Bar;
        int told = 0, pictures = 0;
        var before = new float[5];
        var loud = new List<(Cue, double)>();
        foreach ((Cue cue, double seconds) in course)
        {
            bool great = cue == Cue.Fight && band.Cue == Cue.Fight; // the second time it is a great battle, with a big weapon
            play.Pretend(cue, new Reading(0, cue == Cue.Comes ? 20 : 200, 0, 0, true, false, false, -1, false, false, false, false, 1), great, great);
            ulong until = Time.GetTicksMsec() + (ulong)(seconds * 1000);
            // What is compared is heard over whole bars of the piece, not over seconds of the clock: the first bar after a change still sounds of what
            // was before, and a busy computer plays slower. A great battle is heard in the great bars. After half a minute it is given up.
            // The others last until five seconds after their turn at least.
            bool weighed = cue is Cue.Comes or Cue.Fight, turned = false;
            int from = line.Count, bar = -1, bars = -2; // -2: it has not turned yet, -1: the first bar
            ulong given = Time.GetTicksMsec() + 30_000;
            for (bool half = false; Time.GetTicksMsec() < until || (weighed ? bars < 4 : !turned) && Time.GetTicksMsec() < given; pictures++)
            {
                await Frames(1);
                longest = Math.Max(longest, GetProcessDeltaTime());
                for (; seen < line.Count; seen++)
                    if (older.File is { } left && line[seen].Piece != "") turns.Add((line[seen], FromLine(left, Tune.Find(left).BarAt(older.At)), FromLine(line[seen].Piece, line[seen].At)));
                (older, last) = (last, (band.Main.File, band.Main.At));
                if (!weighed && !turned && line.Skip(from).Any(l => l.Cue == cue)) (turned, half, until) = (true, false, Math.Max(until, Time.GetTicksMsec() + 5000));
                if (!weighed && !half && Time.GetTicksMsec() + 3000 > until) { ear.Clear(); half = true; }
                if (weighed && band.Piece is { } piece && (int)piece.BarAt(band.Main.At) is var now && now != bar)
                {
                    bar = now;
                    bool there = great ? piece.Passages.Any(p => p.Use == Use.Great && p.From <= now && now < p.To) : line.Skip(from).Any(l => l.Cue == cue);
                    if (bars == -2 ? there : bars < 4) bars++;
                    if (bars == 0 && !half) { ear.Clear(); half = true; }
                }
                if (!weighed || bars < 4) ear.Listen();
                both = Math.Max(both, (float)Math.Min(band.Voices[0].Gain, band.Voices[1].Gain));
                for (int n = 0; n < 5; n++) if (play.Players[n].VolumeDb != before[n]) { told++; before[n] = play.Players[n].VolumeDb; }
            }
            loud.Add((cue, weighed && bars < 4 ? double.NaN : ear.Loudness())); // not heard to the end: then no comparison is true
            if (great)
            {
                // One answer can come while the engine is half way through a step, and is a whole step wrong. So nine, and the middle one. Two drummers who are 10 ms apart are still together.
                var off = new List<double>();
                for (int n = 0; n < 9; n++)
                {
                    await Frames(1);
                    double at = band.Main.At;
                    band.Main.At = play.Players[Array.IndexOf(band.Voices, band.Main)].GetPlaybackPosition();
                    off.Add(band.DrumsOff(play.Players[2].GetPlaybackPosition()) * 1000);
                    band.Main.At = at;
                }
                Check("the drums stand on the bars", Math.Abs(off.Order().ElementAt(4)) < 10, string.Join(" ", off.Select(o => $"{o:F1}")) + " ms"); // no text
            }
            if (great) Check("a great battle brings the drums, and a big weapon a low tone", band.Voices[2].Volume > 0.2 && band.Voices[3].Volume > 0.1 && play.Players[2].Playing && play.Players[3].Playing);
        }
        double Of(Cue cue) => loud.First(l => l.Item1 == cue).Item2;
        GD.Print($"     music alone: {string.Join(", ", loud.Select(l => $"{l.Item1} {l.Item2:F1}"))} LUFS"); // no text
        foreach (Bar one in line) GD.Print($"       {one.Time,5:F2} {one.Cue,-6} {one.What,-12} {one.Piece} {one.At:F2}"); // no text
        Check("the music turns with the match, each time on a bar line", course.Skip(1).Where(c => c.Cue != Cue.After).All(c => line.Any(l => l.Cue == c.Cue)) && turns.Count >= 5 && turns.All(t => t.Before < 0.012 && t.After > -0.012),
            $"{line.Count} changes, longest picture {longest * 1000:F0} ms, before and after the line: {string.Join(", ", turns.Select(t => $"{t.Before * 1000:F0} {t.After * 1000:F0}"))} ms"); // no text
        Check("bars that are joined are not more than 12 ms apart", play.Apart < 0.012, $"{play.Apart * 1000:F1} ms, of the joins that could be measured; {play.Unsure} came too fast for that");
        Check("no two pieces are loud together", both < 0.8f, $"{both:P0}");
        Check("what comes is quieter than the fight, and the great battle is the loudest", Of(Cue.Comes) < Of(Cue.Fight) - 2 && loud[3].Item2 > Of(Cue.Fight), $"{Of(Cue.Comes):F1}, {Of(Cue.Fight):F1}, {loud[3].Item2:F1}");
        Check("after a great battle there is no music at all", Of(Cue.After) < -55, $"{Of(Cue.After):F0} LUFS");
        Check("volumes are told only when they are new", told < pictures, $"{told} in {pictures} pictures");
        battle.Paused = true;
        await Frames(60);
        float place = play.Players.Where(p => p.Stream != null).Max(p => p.GetPlaybackPosition());
        await Frames(30);
        Check("a pause stops it where it is", music.Silent && play.Players.All(p => !p.Playing || p.StreamPaused) && Math.Abs(place - play.Players.Where(p => p.Stream != null).Max(p => p.GetPlaybackPosition())) < 0.001f);
        battle.Paused = false;
        await Frames(40);
        Check("then it goes on", !music.Silent && play.Playing && play.Players.Any(p => p.Playing && !p.StreamPaused));
        double each = BattleMusic.Spent * 1000.0 / System.Diagnostics.Stopwatch.Frequency / Math.Max(1, BattleMusic.Pictures);
        Check("it takes less than 0.1 ms in a picture", each < 0.1, $"{each:F4} ms, at most {BattleMusic.Most * 1000.0 / System.Diagnostics.Stopwatch.Frequency:F2} ms");
        play.Leave();
        await Frames(120);
        Check("and it ends with the match", play.Players.All(p => !p.Playing));
    }
}
