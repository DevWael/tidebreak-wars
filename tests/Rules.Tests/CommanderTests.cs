using System.Text.Json;
using System.Text.RegularExpressions;
using TidebreakWars.Commanders;
using TidebreakWars.Rules;
using Xunit;

namespace TidebreakWars.Rules.Tests;

/// <summary>The commanders of the enemy: their lines, and when they speak.</summary>
public class CommanderTests
{
    private const int Second = Tide.TicksPerSecond, Minute = 60 * Second;
    private static readonly Catalogue Types = Catalogue.Standard;

    /// <summary>What was said in a match, with the tick.</summary>
    private static List<(int Tick, Said Said)> Listen(TidebreakWars.Rules.Match match, Talk talk, int until = 60 * Minute, Func<TalkMoment>? moment = null, Action<int>? each = null)
    {
        var heard = new List<(int, Said)>();
        match.World.KeepEvents = true;
        while (match.Winner < 0 && match.World.Tick < until)
        {
            each?.Invoke(match.World.Tick);
            match.Step();
            if (talk.Look(match, Noticed(match), moment?.Invoke() ?? new TalkMoment(1.0 / Second, 1, true, true)) is { } said) heard.Add((match.World.Tick, said));
        }
        return heard;
    }

    private static Event[] Noticed(TidebreakWars.Rules.Match match)
    {
        Event[] noticed = [.. match.World.Events.Where(e => match.World.Views[0].Notices(e))];
        match.World.Events.Clear();
        return noticed;
    }

    private static MatchSetup Setup(string enemy, ulong seed = 1, bool bases = true, SeaSpeed sea = SeaSpeed.Normal)
    {
        string own = Country.Of(Country.Find(enemy)!.Union == Union.Nato ? Union.Soviet : Union.Nato).First().Id;
        return (bases ? MatchSetup.Bases(seed, BotLevel.Medium, BotLevel.Medium) : MatchSetup.Duel(seed, BotLevel.Medium, BotLevel.Medium)).With(own, enemy) with { Sea = sea };
    }

    [Fact]
    public void Every_country_has_a_commander_and_a_line_for_every_occasion()
    {
        Assert.Equal(Country.All.Select(c => c.Id).Order(), Commander.All.Select(c => c.Country).Order());
        Assert.Equal(Commander.All.Count, Commander.All.Select(c => c.Name).Distinct().Count());
        Assert.All(Commander.All, c => Assert.True(c.Name.Contains(' ') && c.Plays.StartsWith(c.Woman ? "She " : "He ") && c.Plays.EndsWith('.') && c.Plays.Length <= 75, c.Name));
        foreach (Commander commander in Commander.All)
            foreach (Occasion on in Enum.GetValues<Occasion>())
                Assert.Equal(on == Occasion.Free ? [0, 1] : [0], Commander.Lines.Where(l => l.Country == commander.Country && l.On == on).Select(l => l.Number));
        Assert.Equal(120, Commander.Lines.Count);
    }

    [Fact]
    public void Every_line_can_be_read_and_has_a_file_of_its_own()
    {
        Assert.All(Commander.Lines, l => Assert.True(l.Text.Length is >= 10 and <= 80 && l.Text == l.Text.Trim() && ".!?".Contains(l.Text[^1]), l.Text));
        Assert.Equal(120, Commander.Lines.Select(l => l.Text).Distinct().Count());
        Assert.All(Commander.Lines, l => Assert.Matches("^e_[a-z-]+_(greeting|contact|winning|losing|tide_good|tide_bad|weapon|respect|defeat|victory|free)[01]$", l.File));
        Assert.Contains(Commander.Lines, l => l.File == "e_north-korea_tide_bad0");
        Assert.All(Commander.Lines.SelectMany(l => l.Needs), need => Assert.True(Talk.IsKnown(need), need));
    }

    /// <summary>No line names a person, except two who say their own name. A new name has to be looked at by somebody before it comes in here.</summary>
    [Fact]
    public void No_line_names_a_real_person()
    {
        string[] allowed = ["Commander", "Flood", "Ebb", "I", "Brinkwerth", "Stepovenko"];
        foreach (Line line in Commander.Lines)
            foreach (System.Text.RegularExpressions.Match word in Regex.Matches(line.Text, @"\b\p{Lu}\p{L}*"))
                if (word.Index > 0 && !Regex.IsMatch(line.Text[..word.Index], @"[.!?:]\s*$")) Assert.True(allowed.Contains(word.Value), $"{line.File}: {word.Value}");
        Assert.All(Commander.Lines.Where(l => l.Text.Contains("Brinkwerth") || l.Text.Contains("Stepovenko")), l => Assert.Contains(Commander.Of(l.Country)!.Name.Split(' ')[^1], l.Text));
    }

    [Theory]
    [InlineData("usa", true, SeaSpeed.Normal)]
    [InlineData("egypt", true, SeaSpeed.Slow)]
    [InlineData("russia", true, SeaSpeed.LowWater)]
    [InlineData("pakistan", false, SeaSpeed.Normal)]
    [InlineData("north-korea", false, SeaSpeed.Normal)]
    [InlineData("iran", false, SeaSpeed.HighWater)]
    public void Nobody_talks_too_much_or_into_a_warning(string enemy, bool bases, SeaSpeed sea)
    {
        var match = new TidebreakWars.Rules.Match(Setup(enemy, 4, bases, sea));
        var talk = new Talk(match, 0, everything: true);
        var heard = Listen(match, talk);
        Assert.InRange(heard.Count, 2, Talk.MostLines + 1); // the greeting and one more at least: some matches are over after nine minutes
        Assert.Equal(Occasion.Greeting, heard[0].Said.Line.On);
        Assert.Equal(heard.Count, heard.Select(h => h.Said.Line.File).Distinct().Count());
        for (int n = 1; n < heard.Count; n++) Assert.True(heard[n].Tick - heard[n - 1].Tick >= Talk.Pause * Second);
        SeaClock clock = match.World.Map.Clock;
        foreach ((int tick, Said said) in heard.Where(h => h.Said.Line.On != Occasion.Weapon))
        {
            Assert.True(clock.TicksToNextPhase(tick) > 15 * Second && (tick < 8 * Second || clock.Phase(tick) == clock.Phase(tick - 5 * Second)), $"{said.Line.File} at {tick}");
            foreach ((string need, TidePhase phase) in (ReadOnlySpan<(string, TidePhase)>)[("ebb", TidePhase.Ebb), ("rising", TidePhase.Rising), ("flood", TidePhase.Flood)]) if (said.Line.Needs.Contains(need)) Assert.Equal(phase, clock.Phase(tick));
            if (clock.Still) Assert.DoesNotContain("moves", said.Line.Needs);
        }
        Said last = talk.LastWord(match)!.Value;
        Assert.Equal(match.Winner == 0 ? Occasion.Defeat : Occasion.Victory, last.Line.On);
        Assert.Equal(enemy, last.Line.Country);
    }

    /// <summary>In the game they speak at the start and at the end. All other lines are kept, and the tests around this one look after them.</summary>
    [Theory]
    [InlineData("usa", true)]
    [InlineData("iran", true)]
    [InlineData("pakistan", false)]
    public void They_speak_only_at_the_start_and_at_the_end(string enemy, bool bases)
    {
        var match = new TidebreakWars.Rules.Match(Setup(enemy, 3, bases));
        var talk = new Talk(match, 0);
        var heard = Listen(match, talk, 90 * Minute); // two even computers may need more than an hour
        Assert.True(match.Winner >= 0);
        Assert.Equal(Occasion.Greeting, Assert.Single(heard).Said.Line.On);
        Assert.True(heard[0].Tick < 40 * Second);
        Assert.Equal(match.Winner == 0 ? Occasion.Defeat : Occasion.Victory, talk.LastWord(match)!.Value.Line.On);
        Assert.Equal(Commander.All.Count * 3, Commander.Lines.Count(l => Talk.Used.Contains(l.On)));
    }

    [Fact]
    public void The_match_does_not_notice_the_talk()
    {
        TidebreakWars.Rules.Match with = new(Setup("china")), without = new(Setup("china"));
        Listen(with, new Talk(with, 0, everything: true), 5 * Minute);
        without.World.KeepEvents = true;
        while (without.World.Tick < with.World.Tick) { without.Step(); without.World.Events.Clear(); }
        Assert.Equal(without.Fingerprint(), with.Fingerprint());
    }

    /// <summary>The same match twice, once with a fleet, tanks and a shipyard more that the player has not found: every word comes at the same moment.</summary>
    [Fact]
    public void What_is_hidden_changes_no_word()
    {
        foreach (string enemy in (string[])["germany", "north-korea", "france", "china"])
        {
            string[] said = [.. new[] { false, true }.Select(more =>
            {
                MatchSetup setup = Setup(enemy);
                var match = new TidebreakWars.Rules.Match(setup with { Players = [.. setup.Players.Select(p => p with { Computer = null })] });
                World world = match.World;
                int home = world.Map.Home(1, Mover.Land), port = world.Map.Home(1, Mover.Ship);
                if (more)
                {
                    foreach ((string id, int cell) in (ReadOnlySpan<(string, int)>)[("bulwark", home), ("halberd", home + 6), ("moray", port), ("pike", port + 8), ("mule", port - 8), ("foundry", home + 20)]) world.Add(Types.Find(id), 1, cell);
                    Assert.All(Enumerable.Range(0, world.Count).Where(i => world.Team[i] == 1), i => Assert.False(world.Views[0].HasMet(i)));
                }
                var talk = new Talk(match, 0, everything: true);
                var heard = Listen(match, talk, 9 * Minute);
                Assert.All(Enum.GetValues<Cue>().Where(c => c is not (Cue.MoreVents or Cue.FarVent)), c => Assert.Equal(-1, talk.Memory.Last[1][(int)c]));
                return string.Join("\n", heard.Select(h => $"{h.Tick} {h.Said.Line.File}"));
            })];
            Assert.Contains("greeting0", said[0]);
            Assert.Equal(said[0], said[1]);
        }
    }

    [Fact]
    public void He_waits_for_the_narrator_and_for_a_calm_moment()
    {
        var match = new TidebreakWars.Rules.Match(Setup("usa"));
        bool free = false, calm = true;
        var talk = new Talk(match, 0, everything: true);
        Assert.Empty(Listen(match, talk, 15 * Second, () => new TalkMoment(1.0 / Second, 1, free, calm)));
        (free, calm) = (true, false);
        Assert.Empty(Listen(match, talk, 20 * Second, () => new TalkMoment(1.0 / Second, 1, free, calm)));
        calm = true;
        Assert.Single(Listen(match, talk, 21 * Second, () => new TalkMoment(1.0 / Second, 1, free, calm)));
        // At 16 times the speed 45 seconds of the match are three of the player. He gets his 45.
        var quick = new TidebreakWars.Rules.Match(Setup("usa"));
        var heard = Listen(quick, new Talk(quick, 0, everything: true), 11 * Minute, () => new TalkMoment(1.0 / Second / 16, 16, true, true));
        Assert.All(heard.Zip(heard.Skip(1), (a, b) => b.Tick - a.Tick), pause => Assert.True(pause >= 16 * Talk.Pause * Second));
    }

    [Fact]
    public void Several_enemies_share_the_words_also_two_of_one_country()
    {
        MatchSetup two = Setup("russia", 5) with { Players = [new(0, BotLevel.Hard, Country: "france"), new(1, BotLevel.Medium, Country: "russia"), new(1, BotLevel.Medium, Country: "russia"), new(1, BotLevel.Medium, Country: "iran")] };
        var match = new TidebreakWars.Rules.Match(two);
        var talk = new Talk(match, 0, everything: true);
        var heard = Listen(match, talk, 12 * Minute);
        Assert.Single(heard, h => h.Said.Line.On == Occasion.Greeting);
        Assert.InRange(heard.Count, 2, Talk.MostLines + 1);
        Assert.Equal(heard.Count, heard.Select(h => h.Said.Line.File).Distinct().Count());
        Assert.All(heard, h => Assert.Equal(two.Players[h.Said.Player].Country, h.Said.Line.Country));
        Assert.All(heard.Zip(heard.Skip(1), (a, b) => b.Tick - a.Tick), pause => Assert.True(pause >= Talk.Pause * Second));
    }

    /// <summary>You against seven on the large map: together they speak no more than one would, and each for his own country.</summary>
    [Fact]
    public void Seven_enemies_speak_as_often_as_one()
    {
        string[] countries = ["egypt", "usa", "france", "germany", "pakistan", "russia", "russia", "iran"];
        var match = new TidebreakWars.Rules.Match(new MatchSetup(4, [.. countries.Select((c, n) => new PlayerSetup((byte)n, BotLevel.Medium, Country: c))], Map: Map.PracticeEight, Mode: MatchMode.Vents));
        var talk = new Talk(match, 0, everything: true);
        var heard = Listen(match, talk, 8 * Minute);
        Assert.InRange(heard.Count, 2, Talk.MostLines + 1);
        Assert.Single(heard, h => h.Said.Line.On == Occasion.Greeting);
        Assert.All(heard, h => Assert.Equal(countries[h.Said.Player], h.Said.Line.Country));
        Assert.All(heard.Zip(heard.Skip(1), (a, b) => b.Tick - a.Tick), pause => Assert.True(pause >= Talk.Pause * Second));
    }

    /// <summary>An enemy who falls while others fight on says his last word then, and not again at the end.</summary>
    [Fact]
    public void Who_is_out_says_goodbye_once()
    {
        var match = new TidebreakWars.Rules.Match(new MatchSetup(4, [new(0, Country: "egypt"), new(1, Country: "usa"), new(2, Country: "france")], Map: Map.PracticeEight, Mode: MatchMode.Bases));
        World world = match.World;
        var talk = new Talk(match, 0, everything: true);
        void Fall(int player) { for (int i = 0; i < world.Count; i++) if (world.Player[i] == player && world.Alive[i]) world.Health[i] = 1; }
        void Attack(int player) { int home = world.Map.Home(world.StartOf(player), Mover.Land); for (int n = 0; n < 6; n++) world.Add(Types.Find("bulwark"), 0, home + 14 + n * 4 * world.Map.Width - 10 * world.Map.Width); Fall(player); }
        var heard = Listen(match, talk, 3 * Minute, each: tick => { if (tick == 60 * Second) Attack(1); });
        Assert.True(match.IsOut(1));
        Assert.Single(heard, h => h.Said.Line.File == "e_usa_defeat0");
        Attack(2);
        heard = Listen(match, talk, 6 * Minute);
        Assert.Equal(0, match.Winner);
        Assert.DoesNotContain(heard, h => h.Said.Player == 1);
        Assert.Equal("e_france_defeat0", talk.LastWord(match)!.Value.Line.File);
    }

    /// <summary>The same when his allies fight on.</summary>
    [Fact]
    public void Who_falls_before_his_team_says_goodbye_too()
    {
        var match = new TidebreakWars.Rules.Match(new MatchSetup(4, [new(0, Country: "egypt"), new(1, Country: "usa"), new(1, Country: "france")], Map: Map.PracticeEight, Mode: MatchMode.Bases));
        World world = match.World;
        var talk = new Talk(match, 0, everything: true);
        var heard = Listen(match, talk, 3 * Minute, each: tick =>
        {
            if (tick != 60 * Second) return;
            int home = world.Map.Home(world.StartOf(1), Mover.Land);
            for (int n = 0; n < 6; n++) world.Add(Types.Find("bulwark"), 0, home + 14 + n * 4 * world.Map.Width - 10 * world.Map.Width);
            for (int i = 0; i < world.Count; i++) if (world.Player[i] == 1 && world.Alive[i]) world.Health[i] = 1;
        });
        Assert.True(match.Players[1].Out && !match.IsOut(1));
        Assert.Single(heard, h => h.Said.Line.File == "e_usa_defeat0");
    }

    /// <summary>What an ally or a third side does is no deed of the player and no meeting with him, also when he sees it.</summary>
    [Theory]
    [InlineData(0, true)]   // the player himself
    [InlineData(1, false)]  // his ally: no contact, but the side did well
    [InlineData(3, false)]  // a third side
    public void Only_what_the_player_does_is_his(int who, bool meets)
    {
        var match = new TidebreakWars.Rules.Match(new MatchSetup(4, [new(0, Country: "egypt"), new(0, Country: "iran"), new(1, Country: "usa"), new(2, Country: "china")], Map: Map.PracticeEight, Mode: MatchMode.Bases));
        World world = match.World;
        // Beside the home of the player, so that he sees all of it.
        int home = world.Map.Home(world.StartOf(0), Mover.Land), hangar = world.Add(Types.Find("radar-uplink"), 2, home + 24);
        world.Health[hangar] = 1;
        for (int i = 0; i < world.Count; i++) if (world.Player[i] == 0) world.Stances[i] = Stance.HoldFire;
        world.Add(Types.Find("bulwark"), (byte)who, home + 34);
        var talk = new Talk(match, 0, everything: true);
        Listen(match, talk, 25 * Second);
        Assert.False(world.Alive[hangar]);
        Assert.Equal(meets, talk.Memory.First[2][(int)Cue.Fight] >= 0);
        Assert.Equal(who != 3, talk.Memory.First[2][(int)Cue.Deed] >= 0);
    }

    [Fact]
    public void Without_a_country_nobody_speaks()
    {
        var match = new TidebreakWars.Rules.Match(MatchSetup.Duel(1, BotLevel.Medium, BotLevel.Medium));
        Assert.Empty(Listen(match, new Talk(match, 0, everything: true), 3 * Minute));
    }

    /// <summary>What was said goes into a saved match and comes back: no line comes twice, and the pause goes on.</summary>
    [Fact]
    public void The_memory_can_be_saved()
    {
        var match = new TidebreakWars.Rules.Match(Setup("ukraine", 2));
        var talk = new Talk(match, 0, everything: true);
        var before = Listen(match, talk, 6 * Minute);
        var fields = new JsonSerializerOptions { IncludeFields = true };
        string saved = JsonSerializer.Serialize(talk.Memory, fields);
        var again = new Talk(match, 0, JsonSerializer.Deserialize<TalkMemory>(saved, fields), everything: true);
        Assert.Equal(saved, JsonSerializer.Serialize(again.Memory, fields));
        var after = Listen(match, again);
        Assert.NotEmpty(before);
        Assert.NotEmpty(after);
        Assert.Empty(before.Select(h => h.Said.Line.File).Intersect(after.Select(h => h.Said.Line.File)));
        Assert.True(after[0].Tick - before[^1].Tick >= Talk.Pause * Second);
    }

    /// <summary>The warning of a commander comes with his own weapon, while there is still time to run. A nuclear missile gets no words.</summary>
    [Theory]
    [InlineData("russia", "tsar-bomb", true)]
    [InlineData("iran", "thousand-wings", true)]
    [InlineData("iran", "missile-silo", false)]
    public void He_warns_of_his_own_weapon(string enemy, string weapon, bool speaks)
    {
        MatchSetup setup = Setup(enemy) with { Map = Map.PracticeBases };
        var match = new TidebreakWars.Rules.Match(setup with { Players = [.. setup.Players.Select(p => p with { Computer = null })] });
        World world = match.World;
        int home = world.Map.Home(1, Mover.Land), plant = Types.Find("heat-plant"), type = Types.Find(weapon);
        for (int n = 0; n < 2; n++) world.Add(plant, 1, home + 20 + (n * 14 - 7) * Grid.Width);
        world.Add(type, 1, home - 24 * Grid.Width + 4);
        var heard = Listen(match, new Talk(match, 0, everything: true), Power.FirstCharge + 40 * Second, each: tick =>
        {
            if (tick == Power.FirstCharge + 1) match.Give(new Command(1, OrderKind.Strike, world.Map.Home(0, Mover.Land), -1, [], Type: type));
        });
        Assert.Equal(speaks ? 1 : 0, heard.Count(h => h.Said.Line.On == Occasion.Weapon));
        if (!speaks) { Assert.NotEmpty(match.Strikes); Assert.DoesNotContain(heard, h => h.Tick > Power.FirstCharge); return; }
        int tick = heard.Single(h => h.Said.Line.On == Occasion.Weapon).Tick, hits = Power.FirstCharge + 2 + Power.All.First(p => p.Id == weapon).Warning;
        Assert.True(hits - tick > (enemy == "russia" ? 24 : 4) * Second, $"{hits - tick}");
    }
}
