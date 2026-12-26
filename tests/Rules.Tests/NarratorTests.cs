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
        string[] named = [.. Narrator.All.SelectMany(a => a.Files)], later = ["enemy_out0", "ally_out0", "place_taken0", "place_lost0", "wave_coming0", "great_wave0", "goal_reached0", "truck_hit0", "base_unfolded0", "oil_burns0"];
        Assert.Equal(named.Length, named.Distinct().Count());
        foreach (Country country in Country.All)
        {
            string[] own = [.. there.Where(f => f.StartsWith(country.Id + "_")).Select(f => f[(country.Id.Length + 1)..])];
            Assert.Equal([], own.Except(named).Except(Narrator.Unused.Keys));
            Assert.Equal([], named.Except(later).Except(own));
            Assert.Equal([], Narrator.Unused.Keys.Except(own));
        }
        // The old ones, for a match without countries. Those with one way to say it have no number.
        string[] old = [.. there.Where(f => !Country.All.Any(c => f.StartsWith(c.Id + "_")))];
        Assert.Equal(35, old.Length);
        Assert.All(old, f => Assert.True(named.Contains(f) || Narrator.All.Any(a => a.Name == f && a.Count == 1), f));
        Assert.Equal([], Narrator.Unused.Keys.Intersect(named));
        Assert.All(Narrator.All.Where(a => a.Else != ""), a => Narrator.Of(a.Else));
    }

    [Fact]
    public void The_texts_and_the_files_are_the_same_list()
    {
        string[] Lines(string file) => [.. File.ReadAllLines(Path.Combine(Root, "tools/sounds", file)).Select(l => Regex.Match(l, @"^a_(\S+)\.ogg \| (.+)$")).Where(m => m.Success).Select(m => m.Groups[1].Value)];
        string[] first = Lines("Narrator-Voice-Prompt.md"), second = Lines("Narrator-Voice-Prompt-2.md"), third = Lines("Narrator-Voice-Prompt-3.md"), fourth = Lines("Narrator-Voice-Prompt-4.md"), fifth = Lines("Narrator-Voice-Prompt-5.md");
        Assert.Equal(1050, first.Length);
        Assert.Equal(20, second.Length);
        Assert.Equal(20, third.Length);
        Assert.Equal(30, fourth.Length);
        Assert.Equal(30, fifth.Length);
        Assert.Equal(Country.All.SelectMany(c => Narrator.All.SelectMany(a => a.Files).Select(f => $"{c.Id}_{f}")).Order(), first.Concat(second).Concat(third).Concat(fourth).Concat(fifth).Order());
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
    }

    [Fact]
    public void What_is_grave_goes_first_and_what_is_small_is_dropped()
    {
        Assert.Equal("building_lost", new Stage().Wait(30).Ask("arrived", "vent_taken", "building_lost").Wait(20).Heard);
        // Small things and news do not wait until somebody has finished.
        Assert.Equal("hacked", new Stage().Wait(30).Ask("hacked").Wait(0.5).Ask("arrived", "promoted", "attacked").Wait(20).Heard);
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
            for (int n = 0; n < 400; n++) stage.Ask(what.Name).Wait(0.5);
            double least = Math.Max(what.Pause, what.Matter switch { Matter.Small => Narrator.BeforeSmall, Matter.News => Narrator.BeforeNews, Matter.Answer => Narrator.BetweenAnswers, _ => 0 });
            Assert.NotEmpty(stage.Said);
            Assert.All(stage.Said.Zip(stage.Said.Skip(1)), p => Assert.True(p.Second.At - p.First.At >= least - 0.001, what.Name));
        }
    }

    [Fact]
    public void Without_a_crisis_he_speaks_three_times_in_a_minute_at_most()
    {
        // Everything that is not grave, all the time, for an hour.
        string[] all = [.. Narrator.All.Where(a => a.Matter is Matter.News or Matter.Small).Select(a => a.Name)];
        var stage = new Stage();
        for (int n = 0; n < 3600; n++) stage.Ask(all[n * 7 % all.Length], all[n * 13 % all.Length]).Wait(1);
        Assert.InRange(stage.Said.Count, 100, 181);
        Assert.All(stage.Said, s => Assert.InRange(stage.Said.Count(o => o.At >= s.At && o.At < s.At + 60), 1, Narrator.MostNews));
        // Clicks into a wall for a minute: an answer every four seconds and not more.
        stage = new Stage();
        for (int n = 0; n < 240; n++) stage.Ask(n % 2 == 0 ? "bad_place" : "place_far").Wait(0.25);
        Assert.InRange(stage.Said.Count, 8, 15);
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
        stage.Ask("vent_taken", "arrived", "bad_place").Wait(5);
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
        Assert.True(stage.He.Begins("no_pad", true));
        stage.Ask("vent_taken").Wait(10).Ask("low_power").Wait(5);
        NarratorMemory loaded = Things.Read<NarratorMemory>(Things.Write(stage.He.Memory));
        Assert.Null(Things.Difference(stage.He.Memory, loaded));
        Assert.True(Narrator.Fits(loaded));
        var later = new Stage(loaded);
        Assert.False(later.He.Begins("no_pad", true));
        Assert.Equal("", later.Ask("low_power").Wait(1).Ask("vent_taken").Wait(8).Heard);
        Assert.Equal("vent_taken", later.Wait(10).Ask("vent_taken").Wait(1).Heard);
        Assert.Equal(1, later.He.Way("vent_taken", 3) - stage.He.Way("vent_taken", 3) + 1);
        Assert.False(Narrator.Fits(new NarratorMemory { Clock = double.NaN }));
        Assert.False(Narrator.Fits(new NarratorMemory { Last = null! }));
    }

    [Fact]
    public void A_state_is_told_once_until_it_is_over()
    {
        var he = new Narrator();
        Assert.True(he.Begins("map_full", true));
        Assert.False(he.Begins("map_full", true));
        Assert.False(he.Begins("map_full", false));
        Assert.True(he.Begins("map_full", true));
    }

    [Fact]
    public void The_same_words_never_come_twice_in_a_row()
    {
        var he = new Narrator();
        Assert.Equal([0, 1, 2, 0, 1], Enumerable.Range(0, 5).Select(_ => he.Way("vent_taken", 3)));
        Assert.Equal([0, 0], Enumerable.Range(0, 2).Select(_ => he.Way("welcome", 1)));
    }
}
