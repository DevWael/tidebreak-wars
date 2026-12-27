using System.Text.RegularExpressions;
using TidebreakWars.Commanders;
using TidebreakWars.Saves;
using Xunit;

namespace TidebreakWars.Rules.Tests;

/// <summary>The narrator: what he may say and when, and that lines and files belong together.</summary>
public class NarratorTests
{
    private const double Frame = 0.05;
    private static string Root { get { string folder = AppContext.BaseDirectory; while (!Directory.Exists(Path.Combine(folder, "src"))) folder = Path.GetDirectoryName(folder)!; return folder; } }

    /// <summary>A narrator whose lines take two seconds.</summary>
    private sealed class Stage(NarratorMemory? memory = null)
    {
        public readonly Narrator He = new(memory);
        public readonly List<(double At, string Name)> Said = [];
        public bool Commander;
        private double _speaks;
        public bool Speaks => _speaks > 0;
        public Stage Ask(params string[] names) { foreach (string name in names) He.Ask(name); return this; }
        public Stage Wait(double seconds)
        {
            for (int n = 0; n < (int)Math.Round(seconds / Frame); n++)
            {
                _speaks -= Frame;
                if (He.Next(Frame, Speaks, Commander) is not { } said) continue;
                Assert.False(Commander);
                Said.Add((He.Memory.Clock, said.Name));
                _speaks = 2;
            }
            return this;
        }
        public string Heard => string.Join(' ', Said.Select(s => s.Name));
    }

    [Fact]
    public void Every_file_is_used_or_listed_as_unused_and_every_line_has_a_file()
    {
        string[] there = [.. Directory.GetFiles(Path.Combine(Root, "game/sounds"), "a_*.ogg").Select(f => Path.GetFileNameWithoutExtension(f)[2..])];
        string[] named = [.. Narrator.All.SelectMany(a => a.Files)];
        Assert.Equal(named.Length, named.Distinct().Count());
        foreach (Country country in Country.All)
        {
            string[] own = [.. there.Where(f => f.StartsWith(country.Id + "_")).Select(f => f[(country.Id.Length + 1)..])];
            Assert.Equal([], own.Except(named).Except(Narrator.Unused.Keys));
            Assert.Equal([], named.Except(own));
            Assert.Equal([], Narrator.Unused.Keys.Except(own));
        }
        // The old ones, for a match without countries. Those with one way to say it have no number.
        string[] old = [.. there.Where(f => !Country.All.Any(c => f.StartsWith(c.Id + "_")))];
        Assert.Equal(35, old.Length);
        Assert.All(old, f => Assert.True(named.Contains(f) || Narrator.Unused.ContainsKey(f) || Narrator.Unused.ContainsKey(f + "0") || Narrator.All.Any(a => a.Name == f && a.Count == 1), f));
        Assert.Equal([], Narrator.Unused.Keys.Intersect(named));
        Assert.All(Narrator.All.Where(a => a.Else != ""), a => Narrator.Of(a.Else));
    }

    [Fact]
    public void The_texts_and_the_files_are_the_same_list()
    {
        string[] Lines(string file) => [.. File.ReadAllLines(Path.Combine(Root, "tools/sounds", file)).Select(l => Regex.Match(l, @"^a_(\S+)\.ogg \| (.+)$")).Where(m => m.Success).Select(m => m.Groups[1].Value)];
        string[] first = Lines("Narrator-Voice-Prompt.md"), second = Lines("Narrator-Voice-Prompt-2.md"), third = Lines("Narrator-Voice-Prompt-3.md"), fourth = Lines("Narrator-Voice-Prompt-4.md");
        Assert.Equal(1050, first.Length);
        Assert.Equal(Country.All.SelectMany(c => Narrator.All.SelectMany(a => a.Files).Concat(Narrator.Unused.Keys).Select(f => $"{c.Id}_{f}")).Order(), first.Order());
        // The later ones were never recorded, and nothing asks for them any more.
        Assert.Equal(70, second.Length + third.Length + fourth.Length);
        Assert.Empty(second.Concat(third).Concat(fourth).Intersect(first));
    }

    [Fact]
    public void The_game_has_an_event_for_every_line()
    {
        string code = string.Concat(Directory.GetFiles(Path.Combine(Root, "game"), "*.cs").Where(f => Path.GetFileName(f) is var name && !name.Contains("Test") && (name.StartsWith("Battle") || name is "Alerts.cs" or "Voices.cs")).Select(File.ReadAllText));
        Assert.Equal([], Narrator.All.Where(a => !code.Contains($"\"{a.Name}\"")).Select(a => a.Name));
        // And it names none that does not exist.
        foreach (System.Text.RegularExpressions.Match call in Regex.Matches(code, @"Announce(?:While)?\((?!string)[^;]*?\)?;"))
            foreach (System.Text.RegularExpressions.Match word in Regex.Matches(call.Value, "\"([a-z_]+)\""))
                Assert.Contains(Narrator.All, a => a.Name == word.Groups[1].Value);
        // "Hear" has the line first, and then the sound for when he does not say it.
        MatchCollection both = Regex.Matches(code, @"\bHear\((?!string)([^,;]*),");
        Assert.True(both.Count >= 10);
        foreach (System.Text.RegularExpressions.Match call in both)
            foreach (System.Text.RegularExpressions.Match word in Regex.Matches(call.Groups[1].Value, "\"([a-z_]+)\""))
                Assert.Contains(Narrator.All, a => a.Name == word.Groups[1].Value);
    }

    /// <summary>The words of the short recordings are in tools/sounds/short-voices.csv: every line that is used, for every country, and the commander of Egypt.</summary>
    [Fact]
    public void The_short_recordings_have_their_words_in_a_list()
    {
        string[] rows = [.. File.ReadAllLines(Path.Combine(Root, "tools/sounds/short-voices.csv")).Skip(1).Select(l => l.Split(',')[0])];
        string[] wanted = [.. Country.All.SelectMany(c => Narrator.All.SelectMany(a => a.Files).Select(f => $"a_{c.Id}_{f}.ogg")), "e_egypt_greeting0.ogg", "e_egypt_defeat0.ogg", "e_egypt_victory0.ogg"];
        Assert.Equal(wanted.Order(), rows.Order());
        Assert.All(rows, file => Assert.True(File.Exists(Path.Combine(Root, "game/sounds", file)), file));
    }

    [Fact]
    public void What_is_grave_goes_first_and_what_is_small_is_dropped()
    {
        Assert.Equal("building_lost", new Stage().Wait(30).Ask("unit_lost", "vent_taken", "building_lost").Wait(20).Heard);
        // Small things and news do not wait until somebody has finished.
        Assert.Equal("hacked", new Stage().Wait(30).Ask("hacked").Wait(0.5).Ask("unit_lost", "vent_taken", "attacked").Wait(20).Heard);
        // What is grave does.
        Assert.Equal("hacked building_lost", new Stage().Wait(30).Ask("hacked").Wait(0.5).Ask("building_lost").Wait(20).Heard);
    }

    [Fact]
    public void The_sea_and_a_strike_cut_him_off_but_never_each_other_the_wrong_way_round()
    {
        var stage = new Stage().Wait(30).Ask("hacked").Wait(1).Ask("flood_soon").Wait(0.1);
        Assert.Equal("hacked flood_soon", stage.Heard);
        Assert.Equal("hacked flood_soon strike", stage.Wait(0.5).Ask("strike").Wait(0.1).Heard);
        Assert.Equal("hacked flood_soon strike", stage.Ask("flood_soon").Wait(1).Heard);
        Assert.Equal("hacked flood_soon strike flood_soon", stage.Wait(2).Heard);
    }

    [Fact]
    public void Every_line_keeps_its_pause()
    {
        foreach (Announcement what in Narrator.All)
        {
            var stage = new Stage();
            for (int n = 0; n < 800; n++) stage.Ask(what.Name).Wait(0.5);
            double least = Math.Max(what.Pause, what.Matter switch { Matter.Small => Narrator.PerSmall, Matter.News => Narrator.PerNews, Matter.Answer => Narrator.BetweenAnswers, _ => 0 });
            Assert.NotEmpty(stage.Said);
            Assert.All(stage.Said.Zip(stage.Said.Skip(1)), p => Assert.True(p.Second.At - p.First.At >= least - 0.001, what.Name));
        }
    }

    [Fact]
    public void Without_a_crisis_he_speaks_once_in_a_minute_at_most()
    {
        // Everything that is not grave, all the time, for an hour.
        string[] all = [.. Narrator.All.Where(a => a.Matter is Matter.News or Matter.Small).Select(a => a.Name)];
        var stage = new Stage();
        for (int n = 0; n < 3600; n++) stage.Ask(all[n * 7 % all.Length], all[n * 13 % all.Length]).Wait(1);
        Assert.InRange(stage.Said.Count, 30, 60);
        Assert.All(stage.Said, s => Assert.Equal(1, stage.Said.Count(o => o.At >= s.At && o.At < s.At + 59.9)));
        // Only small things: one in two minutes. And warnings take nothing away from the news, they only need their silence.
        stage = new Stage();
        for (int n = 0; n < 1200; n++) stage.Ask("unit_lost").Wait(1);
        Assert.InRange(stage.Said.Count, 9, 11);
        stage = new Stage().Wait(30).Ask("hacked").Wait(5).Ask("building_lost").Wait(5).Ask("low_power").Wait(24).Ask("vent_taken").Wait(5);
        Assert.Equal("hacked building_lost low_power vent_taken", stage.Heard);
        // Clicks into a wall for a minute: an answer every four seconds and not more.
        stage = new Stage();
        for (int n = 0; n < 240; n++) stage.Ask(n % 2 == 0 ? "bad_place" : "choose_target").Wait(0.25);
        Assert.InRange(stage.Said.Count, 8, 15);
    }

    /// <summary>One event, one channel: whoever asks knows at once whether he says it, and plays a sound only when he does not.</summary>
    [Fact]
    public void He_tells_at_once_whether_he_will_say_it()
    {
        var stage = new Stage().Wait(30);
        Assert.True(stage.He.Ask("vent_taken"));
        Assert.False(stage.He.Ask("ready"));        // one piece of news is enough
        Assert.True(stage.He.Ask("low_power"));     // a warning always comes
        Assert.Equal("low_power", stage.Wait(4).Heard);
        stage = new Stage().Wait(30);
        Assert.True(stage.He.Ask("vent_taken"));
        Assert.Equal("vent_taken", stage.Wait(10).Heard);
        Assert.False(stage.He.Ask("ready"));
        Assert.False(stage.Wait(45).He.Ask("vent_taken"));
        Assert.True(stage.Wait(6).He.Ask("ready"));
        stage.He.Few = true;
        Assert.False(stage.Wait(100).He.Ask("vent_taken"));
    }

    /// <summary>"Building flooded" comes once in each high water, however many of them stop.</summary>
    [Fact]
    public void What_is_told_once_in_a_time_comes_again_in_the_next_one()
    {
        var stage = new Stage().Wait(30);
        for (int n = 0; n < 10; n++) stage.Ask("sea_stopped").Wait(30);
        Assert.Equal("sea_stopped", stage.Heard);
        stage.He.Renew("sea_stopped");
        Assert.Equal("sea_stopped sea_stopped", stage.Ask("sea_stopped").Wait(5).Heard);
    }

    [Fact]
    public void An_answer_comes_at_once_or_not_at_all()
    {
        var stage = new Stage().Wait(30).Ask("hacked").Wait(0.1).Ask("bad_place").Wait(20);
        Assert.Equal("hacked", stage.Heard);
        stage.Ask("bad_place").Wait(Frame);
        Assert.Equal("hacked bad_place", stage.Heard);
    }

    [Fact]
    public void He_and_a_commander_never_speak_at_the_same_time()
    {
        // The stage itself checks that nothing is said over a commander.
        var stage = new Stage().Wait(30);
        stage.Commander = true;
        stage.Ask("vent_taken", "unit_lost", "bad_place").Wait(5);
        Assert.False(stage.He.NeedsSilence);
        stage.Ask("building_lost").Wait(0.5);
        Assert.True(stage.He.NeedsSilence); // the game makes the commander stop
        stage.Commander = false;
        Assert.Equal("building_lost", stage.Wait(1).Heard);
        Assert.False(stage.He.NeedsSilence);
    }

    [Fact]
    public void Few_leaves_only_what_is_grave()
    {
        var stage = new Stage();
        stage.He.Few = true;
        foreach (Announcement what in Narrator.All.Where(a => a.Name is not ("victory" or "defeat"))) stage.Ask(what.Name).Wait(8);
        Assert.Equal([], stage.Said.Select(s => s.Name).Where(n => Narrator.Of(n).Matter < Matter.Grave));
        Assert.Contains(stage.Said, s => s.Name == "base_attacked");
        Assert.Contains(stage.Said, s => s.Name == "flood_soon");
    }

    [Fact]
    public void A_loaded_match_does_not_tell_old_news_again()
    {
        var stage = new Stage().Wait(30);
        Assert.True(stage.He.Begins("ship_aground", true));
        stage.Ask("vent_taken").Wait(10).Ask("low_power").Wait(5);
        NarratorMemory loaded = Things.Read<NarratorMemory>(Things.Write(stage.He.Memory));
        Assert.Null(Things.Difference(stage.He.Memory, loaded));
        Assert.True(Narrator.Fits(loaded));
        var later = new Stage(loaded);
        Assert.False(later.He.Begins("ship_aground", true));
        Assert.Equal("", later.Ask("low_power").Wait(1).Ask("vent_taken").Wait(8).Heard);
        Assert.Equal("vent_taken", later.Wait(50).Ask("vent_taken").Wait(1).Heard);
        Assert.Equal(stage.He.Way("vent_taken", 2), later.He.Way("vent_taken", 2));
        Assert.False(Narrator.Fits(new NarratorMemory { Clock = double.NaN }));
        Assert.False(Narrator.Fits(new NarratorMemory { Last = null! }));
    }

    [Fact]
    public void A_state_is_told_once_until_it_is_over()
    {
        var he = new Narrator();
        Assert.True(he.Begins("hq_danger", true));
        Assert.False(he.Begins("hq_danger", true));
        Assert.False(he.Begins("hq_danger", false));
        Assert.True(he.Begins("hq_danger", true));
    }

    [Fact]
    public void The_same_words_never_come_twice_in_a_row()
    {
        var he = new Narrator();
        Assert.Equal([0, 1, 0, 1, 0], Enumerable.Range(0, 5).Select(_ => he.Way("vent_taken", 2)));
        Assert.Equal([0, 0], Enumerable.Range(0, 2).Select(_ => he.Way("welcome", 1)));
    }
}
