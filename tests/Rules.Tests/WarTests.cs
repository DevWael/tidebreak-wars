using TidebreakWars.Commanders;
using TidebreakWars.Conquest;
using TidebreakWars.Rules;
using Xunit;
using CoastWar = TidebreakWars.Conquest.War;

namespace TidebreakWars.Rules.Tests;

/// <summary>The war for the coast: its map, its rules, and its file.</summary>
public sealed class WarTests
{
    private static Region[] Regions => Coast.Regions;
    private static int Best(CoastWar war) => Regions.Select(r => r.Number).Where(r => war.FightFor(r) != null).MaxBy(r => war.FallAlong(r).Length);

    /// <summary>A whole war. WINS says how each round ends.</summary>
    private static CoastWar Play(ulong seed, Func<int, bool> wins, int most = 80, Action<CoastWar>? look = null, BotLevel level = BotLevel.Medium)
    {
        CoastWar war = CoastWar.Begin(seed, "egypt", level);
        while (!war.Over && war.Round <= most)
        {
            Assert.True(war.Choose(Best(war)));
            look?.Invoke(war);
            war.Finish(wins(war.Round));
        }
        return war;
    }

    /// <summary>A war with a map made by hand: the player has region 0, all others belong to power 1, but for what is named.</summary>
    private static CoastWar Made(params (int Region, int Owner, int Army)[] posts)
    {
        CoastWar war = CoastWar.Begin(3, "egypt", BotLevel.Medium, enemies: 3);
        foreach (Post post in war.Posts) (post.Owner, post.Army) = (1, 1);
        war.Posts[0].Owner = 0;
        foreach ((int region, int owner, int army) in posts) (war.Posts[region].Owner, war.Posts[region].Army) = (owner, army);
        for (int p = 1; p < war.Powers.Length; p++) if (war.Holds(p) == 0) (war.Powers[p].Fell, war.Powers[p].FellTo) = (1, 1);
        return war;
    }

    [Fact]
    public void On_easy_nobody_has_big_weapons_and_from_medium_on_everybody()
    {
        foreach ((BotLevel level, MassWeapons wanted) in ((BotLevel, MassWeapons)[])[(BotLevel.Easy, MassWeapons.None), (BotLevel.Medium, MassWeapons.All), (BotLevel.Admiral, MassWeapons.All)])
        {
            CoastWar war = CoastWar.Begin(5, "egypt", level);
            int goal = Enumerable.Range(0, Coast.Regions.Length).First(r => war.CanAttack(r) && !war.IsCapital(r));
            Assert.True(war.Choose(goal));
            Assert.Equal(wanted, war.Setup().Weapons);
        }
    }

    [Fact]
    public void The_coast_hangs_together()
    {
        Assert.InRange(Regions.Length, 16, 20);
        foreach (Region region in Regions)
        {
            Assert.NotEmpty(region.Beside);
            Assert.DoesNotContain(region.Number, region.Beside);
            Assert.All(region.Beside, b => Assert.Contains(region.Number, Regions[b].Beside));
            Assert.Contains(MapFile.All, m => m.Title == region.Map);
            if (region.Own > 0) Assert.True(region.Seats is [var one, var other] && one != other && one > 0 && Math.Max(one, other) <= MapFile.PlacesOf(region.Ground), region.Name);
            Assert.True(region.X > 0 && region.X < Coast.Wide && region.Y > 0 && region.Y < Coast.High);
        }
        var reached = new HashSet<int> { 0 };
        for (int before = 0; before != reached.Count;) { before = reached.Count; foreach (int r in reached.ToArray()) reached.UnionWith(Regions[r].Beside); }
        Assert.Equal(Regions.Length, reached.Count);
        foreach (Aid aid in Enum.GetValues<Aid>()) Assert.Equal(3, Regions.Count(r => r.Aid == aid));
    }

    [Fact]
    public void Every_war_begins_with_two_regions_and_two_to_four_enemies()
    {
        int shut = 0;
        for (ulong seed = 0; seed < 300; seed++)
        {
            CoastWar war = CoastWar.Begin(seed, "germany", BotLevel.Hard, 5);
            Assert.InRange(war.Powers.Length, 3, 5);
            Assert.InRange(war.Holds(0), 1, 3);
            shut += war.Holds(0) != 2 ? 1 : 0;
            Assert.All(Enumerable.Range(1, war.Powers.Length - 1), p => Assert.True(war.Holds(p) >= 2));
            Assert.Equal(war.Powers.Length, war.Powers.Select(p => p.Colour).Distinct().Count());
            Assert.Equal(war.Powers.Length, war.Powers.Select(p => p.Country).Distinct().Count());
            Assert.Contains(Regions, r => war.CanAttack(r.Number));
        }
        Assert.InRange(shut, 0, 15); // a dead end behind the player is rare
    }

    [Fact]
    public void The_same_seed_and_the_same_results_give_the_same_war()
    {
        Assert.Equal(Play(11, n => n % 3 != 0).Write(), Play(11, n => n % 3 != 0).Write());
        Assert.NotEqual(Play(11, n => n % 3 != 0).Write(), Play(12, n => n % 3 != 0).Write());
    }

    [Fact]
    public void Whoever_wins_every_match_has_the_coast_soon()
    {
        for (ulong seed = 0; seed < 60; seed++)
        {
            CoastWar war = Play(seed, _ => true);
            Assert.True(war.Over);
            Assert.InRange(war.Wins, 4, 10); // with twelve regions it comes to the last battle
            Assert.All(war.Powers.Skip(1), p => Assert.True(p.Fell > 0));
            Assert.Equal(MoveKind.Won, war.News[^1].Kind);
        }
    }

    [Fact]
    public void Whoever_loses_every_match_still_has_a_war()
    {
        for (ulong seed = 0; seed < 60; seed++)
        {
            CoastWar war = Play(seed, _ => false, 40, w => { Assert.True(w.Holds(0) >= 1); Assert.NotNull(w.Fight); });
            Assert.False(war.Over);
            Assert.Equal(CoastWar.LeastSkill, war.Skill);
            Assert.True(war.Skill < war.FirstSkill);
        }
    }

    [Fact]
    public void A_war_reads_back_in_every_round()
    {
        Play(5, n => n % 4 != 0, look: war =>
        {
            CoastWar? again = CoastWar.Read(war.Write());
            Assert.NotNull(again);
            Assert.Equal(war.Write(), again.Write());
            (MatchSetup first, MatchSetup second) = (war.Setup(), again.Setup());
            Assert.Equal((first.Seed, first.Map, first.Sea, first.Weather, first.Hour, first.War), (second.Seed, second.Map, second.Sea, second.Weather, second.Hour, second.War));
            Assert.Equal(first.Players.Select(p => (p.Computer, p.Country, p.Colour, string.Join(' ', p.Aids ?? []))), second.Players.Select(p => (p.Computer, p.Country, p.Colour, string.Join(' ', p.Aids ?? []))));
        });
    }

    [Theory]
    [InlineData("")]
    [InlineData("{}")]
    [InlineData("null")]
    [InlineData("[1, 2]")]
    [InlineData("{\"Version\": 1, \"Powers\": null}")]
    [InlineData("{\"Version\": 1, \"Powers\": [null, null], \"Posts\": [null]}")]
    public void A_broken_file_is_no_war(string text) => Assert.Null(CoastWar.Read(text));

    [Fact]
    public void A_file_that_makes_no_sense_is_no_war()
    {
        void Wrong(Action<CoastWar> change) { CoastWar war = Play(5, _ => true, 4); Assert.NotNull(CoastWar.Read(war.Write())); change(war); Assert.Null(CoastWar.Read(war.Write())); }
        Wrong(w => w.Version = 99);
        Wrong(w => w.Posts[3].Owner = 40);
        Wrong(w => w.Posts[3].Army = -1);
        Wrong(w => w.Powers[1].Country = "atlantis");
        Wrong(w => w.Fight = new Fight(0, 0, true, 0));
        Wrong(w => w.Storms = [500]);
        Wrong(w => { foreach (Post post in w.Posts) post.Owner = 1; });
    }

    [Fact]
    public void Every_fight_is_a_match_that_can_begin()
    {
        var maps = new HashSet<string>();
        for (ulong seed = 0; seed < 25; seed++)
            Play(seed, n => n % 5 != 0, look: war =>
            {
                MatchSetup setup = war.Setup();
                Assert.Equal(setup.Seed, war.Setup().Seed);
                Assert.Equal(war.Mark, setup.War);
                if (war.IsLast) return; // LastBattleTests
                Assert.Equal((2, MatchMode.Bases), (setup.Players.Length, setup.Mode));
                Assert.NotNull(setup.Players[1].Computer);
                Assert.Null(setup.Players[0].Computer);
                if (maps.Add(setup.Map) && maps.Count == 1) Assert.True(new Match(setup).Winner < 0);
            });
        Assert.Equal(Regions.Select(r => r.Ground).Distinct().Count(), maps.Count);
        Assert.Equal(Regions.Length, maps.Count); // no two regions look alike
    }

    [Fact]
    public void A_war_from_before_keeps_its_maps()
    {
        CoastWar war = CoastWar.Begin(5, "egypt", BotLevel.Medium);
        var file = System.Text.Json.Nodes.JsonNode.Parse(war.Write())!.AsObject();
        Assert.True(file.Remove(nameof(CoastWar.OwnLands)));
        CoastWar old = CoastWar.Read(file.ToJsonString())!;
        int to = Regions.First(r => r.Own > 0 && old.FightFor(r.Number) != null).Number;
        Assert.True(old.Choose(to) && war.Choose(to));
        Assert.Equal((Regions[to].Map, null), (old.Setup().Map, old.Setup().Players[0].Start));
        Assert.Equal(Regions[to].Ground, CoastWar.Read(war.Write())!.Setup().Map);
    }

    [Fact]
    public void What_is_left_undefended_is_said_before_the_fight()
    {
        int seen = 0, lost = 0;
        for (ulong seed = 1; seed <= 60; seed++)
        {
            CoastWar war = CoastWar.Begin(seed, "egypt", BotLevel.Medium);
            for (int n = 0; n < 40 && !war.Over; n++)
            {
                int[] ways = [.. Regions.Select(r => r.Number).Where(r => war.FightFor(r) != null)];
                int to = ways.FirstOrDefault(r => war.Undefended(r) != null, ways[(n + (int)seed) % ways.Length]);
                var said = war.Undefended(to);
                bool won = n % 3 != 0;
                int[] along = war.FallAlong(to);
                int from = war.Threat?.From ?? -1;
                war.Choose(to);
                Move[] news = war.Finish(won);
                if (said is not { } left || won && along.Contains(from)) continue; // whoever came was beaten where he came from
                seen++;
                if (!left.Holds) lost++;
                Assert.Equal(left.Holds ? MoveKind.Held : MoveKind.Took, news.First(m => m.Region == left.Region && m.Kind is MoveKind.Held or MoveKind.Took or MoveKind.Follows).Kind);
            }
        }
        Assert.True(seen > 100 && lost > 20 && lost < seen, $"{lost} of {seen}");
    }

    [Fact]
    public void An_empty_region_goes_along_but_never_the_last()
    {
        int target = Regions[0].Beside[0];
        CoastWar war = Made([.. Regions.Where(r => r.Number > 0 && r.Number != target).Select(r => (r.Number, 1, 0))]);
        int[] along = war.FallAlong(target);
        Assert.Equal(Math.Min(CoastWar.MostAlong, Regions[target].Beside.Count(b => b != 0)), along.Length);
        Assert.All(along, b => Assert.Contains(b, Regions[target].Beside));
        war.Choose(target);
        war.Finish(true);
        Assert.Equal((1, Memory.Lost), (war.Powers[1].Lost, war.MemoryOf(1))); // one fight, however much fell with it
        // He has two left: only the one that is fought for falls.
        int other = Regions[target].Beside.First(b => b != 0);
        war = Made([.. Regions.Where(r => r.Number > 0).Select(r => (r.Number, r.Number == target || r.Number == other ? 2 : 1, 0))]);
        Assert.Empty(war.FallAlong(target));
    }

    [Fact]
    public void A_region_that_is_cut_off_goes_along()
    {
        int target = Regions[0].Beside[0];
        // Power 2 has the target, one region that only the target joins to it, and one more far away with a neighbour of its own.
        int lone = Regions[target].Beside.First(b => b != 0);
        Region far = Regions.First(r => r.Number != 0 && r.Number != target && r.Number != lone && !r.Beside.Contains(target) && !r.Beside.Contains(lone) && r.Beside.Any(b => b != 0 && b != target && b != lone && !Regions[b].Beside.Contains(target) && !Regions[b].Beside.Contains(lone)));
        int mate = far.Beside.First(b => b != 0 && b != target && b != lone && !Regions[b].Beside.Contains(target) && !Regions[b].Beside.Contains(lone));
        CoastWar war = Made((target, 2, 3), (lone, 2, 3), (far.Number, 2, 3), (mate, 2, 3));
        Assert.Equal([lone], war.FallAlong(target));
    }

    [Fact]
    public void The_last_region_is_a_capital_with_more_to_defend_it()
    {
        int target = Regions[0].Beside[0];
        CoastWar war = Made((target, 2, 1));
        Assert.True(war.IsCapital(target));
        Fight fight = war.FightFor(target)!;
        Assert.Equal(BotLevel.Hard, war.LevelOf(fight));
        Assert.True(war.EnemyAids(fight).Length >= 3);
        Assert.Equal(Memory.Capital, war.MemoryOf(2));
        Assert.False(war.IsCapital(Regions[0].Beside[^1]));
    }

    [Fact]
    public void An_enemy_brings_at_least_half_of_what_the_player_does()
    {
        for (ulong seed = 0; seed < 40; seed++)
            Play(seed, _ => true, look: war =>
            {
                if (war.IsLast) return; // there they have more bases instead
                Aid[] own = war.AidsOf(0, war.Fight!.Region), enemy = war.EnemyAids(war.Fight);
                Assert.True(enemy.Length >= own.Length / 2, $"{own.Length} against {enemy.Length}");
                Assert.All(enemy.GroupBy(a => a), kind => Assert.InRange(kind.Count(), 1, Match.MostAids));
            });
    }

    [Fact]
    public void A_lost_attack_costs_nothing_and_a_won_defence_takes_the_region_it_came_from()
    {
        int target = Regions[0].Beside[0];
        CoastWar war = Made((target, 1, 2));
        war.Choose(target);
        Move[] moves = war.Finish(false);
        Assert.Equal((MoveKind.Held, 1, target), (moves[0].Kind, moves[0].Power, moves[0].Region));
        Assert.Equal((0, 1), (war.Posts[0].Owner, war.Losses));

        war = Made((target, 1, 2));
        war.Threat = new Threat(target, 0);
        Assert.Contains(target, war.FallAlong(0));
        Assert.True(war.Choose(0));
        Assert.False(war.Fight!.Attack);
        moves = war.Finish(true);
        Assert.Contains(moves, m => m is { Kind: MoveKind.Took, Power: 0 } && m.Region == target);
    }

    [Fact]
    public void The_others_play_better_after_a_win_and_worse_after_a_loss()
    {
        CoastWar war = CoastWar.Begin(4, "egypt", BotLevel.Medium);
        int before = war.Skill;
        war.Choose(Best(war));
        war.Finish(true);
        int after = war.Skill;
        Assert.True(after > before);
        war.Choose(Best(war));
        war.Finish(false);
        Assert.True(war.Skill < before);
    }

    [Fact]
    public void Who_loses_at_the_easiest_level_gets_help_and_his_enemy_less()
    {
        CoastWar war = CoastWar.Begin(4, "egypt", BotLevel.Easy);
        int[] own = [.. war.AidsOf(0, 0).Select(a => (int)a)];
        war.Choose(Best(war));
        war.Finish(false);
        Assert.True(war.Skill < 0);
        Assert.True(war.AidsOf(0, 0).Length >= own.Length + 3 - 1); // he can have lost one region meanwhile
        int fought = Best(war);
        Assert.Single(war.EnemyAids(war.FightFor(fought)!));
        Assert.Equal(BotLevel.Easy, war.LevelOf(war.FightFor(fought)!));
    }

    [Fact]
    public void Every_commander_has_something_to_say_about_everything_he_remembers()
    {
        foreach (Country country in Country.All)
        {
            string[] lines = [.. Enum.GetValues<Memory>().Select(m => Words.Of(country.Id, m))];
            Assert.All(lines, l => Assert.InRange(l.Length, 4, 90));
            Assert.Equal(lines.Length, lines.Distinct().Count());
        }
    }
}
