using TidebreakWars.Film.Music;
using TidebreakWars.Rules;
using Xunit;

namespace TidebreakWars.Rules.Tests;

public sealed class MusicTests
{
    private const double Picture = 1 / 60.0;

    /// <summary>Plays a match that is only told: what is read in each second, and what the music makes of it.</summary>
    private static (List<(double Time, Cue Cue)> Changes, List<Bar> Line, double Both) Play(int seconds, Func<int, Reading> now, int first = 0, Action<Band, double>? look = null)
    {
        var line = new List<Bar>();
        var (conductor, band) = (new Conductor(), new Band(first) { Line = line });
        var changes = new List<(double, Cue)>();
        double both = 0;
        for (int s = 0; s < seconds; s++)
        {
            if (conductor.Hear(now(s), 1)) changes.Add((s, conductor.Now));
            band.Follow(conductor.Now, now(s), conductor.Full, conductor.Doom);
            for (int n = 0; n < 60; n++)
            {
                band.Advance(Picture);
                both = Math.Max(both, Math.Min(band.Voices[0].Gain, band.Voices[1].Gain));
                look?.Invoke(band, s + n * Picture);
            }
        }
        return (changes, line, both);
    }

    private static Reading Calm(int s) => new(s * 20, 0, 0, 0, false, false, false, -1, false, false, false, false, 1);
    private static Reading Wild(int s, Random dice) => new(s * 20, dice.Next(600), dice.Next(9000), dice.Next(6000), dice.Next(2) == 0, dice.Next(40) == 0, dice.Next(40) == 0, dice.Next(3) == 0 ? dice.NextSingle() : -1, dice.Next(2) == 0, dice.Next(30) == 0, dice.Next(30) == 0, dice.Next(60) == 0, dice.NextSingle(), dice.Next(20) == 0);

    [Fact]
    public void The_table_fits_the_pieces()
    {
        Assert.Equal(6, Piece.All.Count);
        foreach (Piece piece in Piece.All)
        {
            Assert.InRange(piece.Tempo, 60, 200);
            Assert.InRange(piece.FromD, -6, 6);
            for (int n = 0; n < piece.Passages.Length; n++)
            {
                Passage one = piece.Passages[n];
                Assert.True(one.Bars >= 3, $"{piece.File} {one.From}");
                Assert.True(one.Loud is > -22 and < -14 && one.Under < one.Loud, $"{piece.File} {one.From}");
                if (n > 0) Assert.Equal(piece.Passages[n - 1].To, one.From);
            }
        }
        Assert.Equal(2, Piece.Find("music_calm1").FromD); // E
        Assert.Equal(-5, Piece.Find("music_fight1").FromD); // A
    }

    [Fact]
    public void Whatever_happens_it_does_not_flutter()
    {
        for (int seed = 0; seed < 12; seed++)
        {
            var dice = new Random(seed);
            var (changes, line, both) = Play(1500, s => Wild(s, dice), seed % 3);
            Assert.True(changes.Count > 10);
            for (int n = 1; n < changes.Count; n++) Assert.True(changes[n].Time - changes[n - 1].Time >= (changes[n].Cue is Cue.Giant or Cue.Last or Cue.Fight ? Conductor.LeastUrgent : changes[n - 1].Cue == Cue.After ? Conductor.Afterwards : Conductor.Least), $"seed {seed}: {changes[n]}");
            for (int n = 2; n < changes.Count; n++)
                if (changes[n].Cue == changes[n - 2].Cue && changes[n].Cue is not (Cue.Giant or Cue.Last)) Assert.True(changes[n].Time - changes[n - 2].Time >= 60, $"seed {seed}: back to {changes[n]}");
            Assert.True(both < 0.75, $"seed {seed}: two pieces at {both:P0}");
            // Every bar line is one, also the last bar of a piece that ends.
            Assert.All(line.Where(b => b.Piece != ""), b => Assert.True(Math.Abs(b.At - Math.Round(b.At)) < 0.05, $"seed {seed}: {b}"));
        }
    }

    [Fact]
    public void It_never_runs_past_the_end_of_a_passage()
    {
        for (int first = 0; first < 3; first++)
        {
            var dice = new Random(first);
            Play(1200, s => s % 300 < 150 ? Calm(s) with { Met = true } : Wild(s, dice), first, (band, time) =>
            {
                if (band.Piece is not { } piece) return;
                double bar = piece.BarAt(band.Main.At);
                Assert.True(bar > -0.2 && bar < piece.Passages[^1].To + 0.1, $"{piece.File} bar {bar} at {time}");
            });
        }
    }

    [Fact]
    public void No_sound_breaks_off_and_every_blow_falls_on_a_bar_line()
    {
        for (int seed = 0; seed < 9; seed++)
        {
            var dice = new Random(100 + seed);
            double before = 0, blow = 0;
            Piece? piece = null;
            Play(1500, s => Wild(s, dice), seed % 3, (band, time) =>
            {
                double loud = Math.Sqrt(band.Voices[0].Gain * band.Voices[0].Gain + band.Voices[1].Gain * band.Voices[1].Gain);
                Assert.True(before - loud < 0.25, $"seed {seed} at {time}: from {before:F2} to {loud:F2}");
                before = loud;
                if (blow < Band.BlowAt && band.Voices[4].At >= Band.BlowAt && band.Voices[4].File != null && band.Piece is { } now && now == piece)
                    Assert.True(Math.Abs(now.BarAt(band.Main.At) - Math.Round(now.BarAt(band.Main.At))) * now.Bar < 0.06, $"seed {seed} at {time}: bar {now.BarAt(band.Main.At):F2}");
                (blow, piece) = (band.Voices[4].File == null ? 0 : band.Voices[4].At, band.Piece);
            });
        }
    }

    [Fact]
    public void A_war_without_end_has_silence_in_it()
    {
        double silent = 0, longest = 0, since = 0;
        var dice = new Random(4);
        Play(2400, s => Calm(s) with { Heat = 200 + dice.Next(350), Lost = 9000, Weak = s > 1200, Giant = s % 500 < 200, Strike = s % 300 < 40 }, 0, (band, _) =>
        {
            if (band.Piece == null) (silent, since) = (silent + Picture, 0); else since += Picture;
            longest = Math.Max(longest, since);
        });
        Assert.InRange(silent / 2400, 0.08, 0.3);
        Assert.True(longest < 400, $"{longest:F0} s without a rest");
    }

    [Fact]
    public void A_fight_opens_what_was_dark_before_and_the_same_bars_go_on()
    {
        double dark = 0, open = 0;
        var (changes, line, _) = Play(80, s => Calm(s) with { Coming = s >= 25 ? 4000 : 0, Heat = s >= 50 ? 150 : 0 }, 0, (band, time) => { if (Math.Abs(time - 45) < 0.01) dark = band.Main.Cut; if (Math.Abs(time - 60) < 0.01) open = band.Main.Cut; });
        Assert.Equal([Cue.Comes, Cue.Fight], changes.Select(c => c.Cue));
        Assert.InRange(dark, 250, 400);
        Assert.Equal(Band.Open, open, 1.0);
        Assert.Contains(line, b => b is { Cue: Cue.Fight, What: "turns" });
        Assert.InRange(line.First(b => b.Cue == Cue.Fight).Time, 49, 53); // with the next bar
    }

    [Fact]
    public void A_great_battle_brings_the_drums_and_a_big_weapon_a_blow_and_nothing_else_changes()
    {
        double drums = 0, low = 0;
        var blows = new HashSet<int>();
        var (changes, line, _) = Play(100, s => Calm(s) with { Heat = s < 5 ? 0 : s is > 40 and < 75 ? 400 : 160, Lost = s is > 40 and < 75 ? 8000 : 0, Strike = s is > 80 and < 95 }, 0, (band, time) =>
        {
            if (Math.Abs(time - 60) < 0.01) drums = band.Voices[2].Volume;
            if (Math.Abs(time - 90) < 0.01) low = band.Voices[3].Volume;
            if (band.Voices[4].File != null) blows.Add(band.Voices[4].Begun);
        });
        Assert.Equal([Cue.Fight], changes.Select(c => c.Cue));
        Assert.True(drums > 0.3 && low > 0.2, $"{drums} {low}");
        Assert.Equal(2, blows.Count); // of the first shots, and of the weapon
        Assert.Single(line.Where(b => b.Piece != "").Select(b => b.Piece).Distinct(), "music_fight0");
    }

    [Fact]
    public void After_a_great_battle_there_is_only_the_sea()
    {
        double heard = 1;
        var (changes, _, _) = Play(180, s => Calm(s) with { Heat = s is > 20 and < 70 ? 400 : 0, Lost = s is > 20 and < 80 ? 8000 : 0 }, 0, (band, time) => { if (Math.Abs(time - 110) < 0.01) heard = band.Voices.Sum(v => v.Volume); });
        Assert.Equal([Cue.Fight, Cue.After], changes.Take(2).Select(c => c.Cue));
        Assert.Equal(0, heard, 3);
        Assert.True(changes.Count > 2 && changes[2].Cue < Cue.After);
    }

    [Fact]
    public void Nobody_hears_what_he_cannot_know()
    {
        // An army of the enemy stands behind the fog, near the base. The music of the one it comes for knows nothing of it, and with everything open it does.
        var match = new Match(MatchSetup.Bases(1) with { Map = Map.WaddenSea });
        match.World.KeepEvents = true;
        World world = match.World;
        int home = world.Map.Home(world.StartOf(0), Mover.Land), tank = world.Types.Find("bulwark");
        int hidden = Enumerable.Range(0, world.Map.Cells).Where(c => world.Map.CanPark(Mover.Tank, c) && world.Map.Between(c, home) is > 110_000L * 110_000 and < 150_000L * 150_000 && !world.Views[0].Sees(c)).First();
        for (int n = 0; n < 8; n++) world.Add(tank, 1, hidden, quietly: true);
        match.Give(new Command(1, OrderKind.AttackMove, home, -1, [.. Enumerable.Range(0, world.Count).Where(i => world.Alive[i] && world.Type[i] == tank && world.Player[i] == 1).Select(world.IdOf)]));
        var (fair, all) = (new Sense(0), new Sense(0, open: true));
        long known = 0, there = 0;
        for (int n = 0; n < 60; n++)
        {
            world.Events.Clear();
            match.Step();
            bool seen = Enumerable.Range(0, world.Count).Any(i => world.Alive[i] && world.Team[i] == 1 && world.Views[0].CanSee(i));
            if (fair.Note(match) is { } a && !seen) known = Math.Max(known, a.Coming);
            if (all.Note(match) is { } b) there = Math.Max(there, b.Coming);
        }
        Assert.Equal(0, known);
        Assert.True(there > 0);
    }

    [Fact]
    public void Listening_changes_nothing_in_the_match_and_a_jump_is_no_news()
    {
        Match Begin() { var match = new Match(MatchSetup.Bases(7, BotLevel.Medium, BotLevel.Medium)); match.World.KeepEvents = true; return match; }
        var (heard, alone) = (Begin(), Begin());
        var sense = new Sense(0);
        for (int n = 0; n < 1500; n++)
        {
            foreach (Match match in (Match[])[heard, alone]) { match.World.Events.Clear(); match.Step(); }
            if (n is < 600 or > 1300) sense.Note(heard);
        }
        Assert.Equal(alone.Fingerprint(), heard.Fingerprint());
    }
}
