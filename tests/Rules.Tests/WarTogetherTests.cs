using System.Net;
using Xunit;
using TidebreakWars.Conquest;
using TidebreakWars.Saves;
using TidebreakWars.Together;
using TidebreakWars.TogetherTest;

namespace TidebreakWars.Rules.Tests;

/// <summary>The war for the coast with friends: docs/war-together.md. Whole wars over a bad network are played by tools/wars.sh.</summary>
public class WarTogetherTests
{
    private static Friend[] Friends(int count) => [.. Enumerable.Range(0, count).Select(n => new Friend((ulong)n + 1, $"P{n}", Country.All[n].Id, n == 0 ? 0 : 4 + n))];
    private static int Any(War war, int n) { int[] open = [.. Coast.Regions.Select(r => r.Number).Where(r => war.FightFor(r) != null)]; return open[n % open.Length]; }

    private static Alliance After(int rounds, int friends, ulong seed = 3)
    {
        Alliance war = Alliance.Begin(seed, "egypt", BotLevel.Medium);
        for (int n = 0; n < rounds && !war.War.Over; n++) { Assert.True(war.Choose(Any(war.War, n * 5), Friends(friends))); Assert.True(war.Finish(war.War.Mark, n % 4 != 3, [.. war.Here.Select(f => new Deed(f, 10 + f, 5))])); }
        return war;
    }

    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(3)]
    [InlineData(4)]
    public void Every_region_gives_to_one_friend_and_nobody_gets_two_more_than_another(int friends)
    {
        for (int rounds = 0; rounds < 14; rounds++)
        {
            Alliance war = After(rounds, friends);
            if (war.War.Over) break;
            int region = Any(war.War, rounds);
            int[] dealt = war.Dealt(friends);
            Assert.All(Coast.Regions, r => Assert.Equal(war.War.Posts[r.Number].Owner == War.Player, dealt[r.Number] >= 0));
            int[] each = [.. Enumerable.Range(0, friends).Select(p => dealt.Count(d => d == p))];
            Assert.InRange(each.Max() - each.Min(), 0, 1);
            Aid[][] gifts = war.Gifts(region, friends);
            if (war.War.Skill >= 0) Assert.Equal(war.War.AidsOf(War.Player, region), gifts.SelectMany(g => g).Order());
            Fight fight = war.War.FightFor(region)!;
            Assert.Equal(war.War.EnemyAids(fight), war.EnemyGifts(fight, friends).SelectMany(g => g).Order());
        }
    }

    [Fact]
    public void Who_begins_with_the_gifts_changes_with_the_rounds()
    {
        Aid[] three = [Aid.Ship, Aid.Money, Aid.Tanks];
        Assert.Equal([0, 1, 0], Alliance.Deal(three, 2, 0));
        Assert.Equal([1, 0, 1], Alliance.Deal(three, 2, 1));
        // Two of a kind go to two friends.
        int[] twice = Alliance.Deal([Aid.Tanks, Aid.Tanks, Aid.Money, Aid.Money], 2, 0);
        Assert.NotEqual(twice[0], twice[1]);
        Assert.NotEqual(twice[2], twice[3]);
    }

    [Fact]
    public void In_trouble_everybody_gets_help_and_not_only_one()
    {
        Alliance war = After(2, 3);
        war.War.Skill = War.LeastSkill;
        Assert.All(war.Gifts(Any(war.War, 0), 3), g => { Assert.Contains(Aid.Tanks, g); Assert.Contains(Aid.Money, g); Assert.Contains(Aid.Walls, g); });
        Assert.Single(war.EnemyGifts(war.War.FightFor(Any(war.War, 0))!, 3).SelectMany(g => g));
    }

    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(3)]
    [InlineData(4)]
    public void The_match_has_all_friends_on_one_side_and_as_many_armies_on_the_other(int friends)
    {
        Alliance war = After(3, friends);
        war.Choose(Any(war.War, 1), Friends(friends));
        MatchSetup setup = Alliance.Seats(war.Setup());
        Assert.Equal(2 * friends, setup.Players.Length);
        Assert.All(setup.Players.Take(friends), p => Assert.True(p is { Side: 0, Computer: null, Aids: not null }));
        Assert.All(setup.Players.Skip(friends), p => Assert.True(p is { Side: 1, Computer: not null } && p.Country == war.War.Powers[war.War.Fight!.Enemy].Country));
        Assert.Equal(2 * friends, setup.Players.Select(p => p.Colour).Distinct().Count());
        if (friends > 2)
        {
            Assert.Equal(2 * friends, setup.Players.Select(p => p.Start).Distinct().Count());
            int[] ours = [.. setup.Players.Take(friends).Select(p => p.Start!.Value)];
            Assert.All(Enumerable.Range(1, friends - 1), n => Assert.Equal((ours[n - 1] + 1) % 8, ours[n]));
        }
        // It comes over the network as it was, and can be built.
        var letter = new Unpacking(new Parcel().Put(setup).Written);
        Assert.Null(Things.Difference(setup, Together.Post.Setup(ref letter, true)));
        letter.End();
        Assert.Equal(2 * friends, new Match(setup).Players.Length);
    }

    [Fact]
    public void The_same_results_give_the_same_war_and_a_result_counts_once()
    {
        Alliance one = After(6, 3), other = Alliance.Read(After(6, 3).Write())!;
        Assert.Equal(one.Print(), other.Print());
        Assert.Equal((6, 5, 10 * 6, 5 * 6), one.SumOf(0));
        one.Choose(Any(one.War, 0), Friends(2));
        int mark = one.War.Mark;
        Assert.False(one.Finish(mark + 1, true, []));
        Assert.True(one.Finish(mark, true, []));
        Assert.False(one.Finish(mark, true, []));
        other.Choose(Any(other.War, 0), Friends(2));
        ulong before = After(6, 3).War.Dice;
        other.CallOff();
        Assert.Equal(before, other.War.Dice); // nothing has happened
        Assert.Null(other.War.Fight);
    }

    [Fact]
    public void A_friend_who_comes_back_has_what_he_did()
    {
        Alliance war = After(2, 3);
        Friend[] all = Friends(3);
        war.Choose(Any(war.War, 0), [all[2] with { Name = "New name" }, all[0]]);
        Assert.Equal([2, 0], war.Here);
        war.Finish(war.War.Mark, true, [new Deed(2, 7, 1), new Deed(0, 3, 2)]);
        Assert.Equal("New name", war.Friends[2].Name);
        Assert.Equal((3, 3, 12 + 12 + 7, 11), war.SumOf(2));
        Assert.Equal(2, war.SumOf(1).Rounds);
    }

    [Fact]
    public void A_broken_war_is_not_read_and_nothing_else_happens()
    {
        string good = After(5, 2).Write();
        Assert.NotNull(Alliance.Read(good));
        foreach (string bad in (string[])["", "{}", "null", "[]", good[..^20], good.Replace("\"Friends\":[", "\"Friends\":[null,"), good.Replace("\"Region\":", "\"Region\":9"), good.Replace("\"Here\":[]", "\"Here\":[7]"), good.Replace("egypt", "nowhere"), good.Replace("\"Deeds\":[", "\"Deeds\":[null,")])
            Assert.Null(Alliance.Read(bad));
        var dice = new Random(4);
        for (int n = 0; n < 400; n++)
        {
            char[] letters = good.ToCharArray();
            for (int k = 0; k < 3; k++) letters[dice.Next(letters.Length)] = (char)dice.Next(32, 126);
            // Whatever is read can be played on.
            if (Alliance.Read(new string(letters)) is { War: { Over: false, Fight: null } } war && war.Choose(Any(war.War, 0), Friends(2))) Assert.NotNull(war.Setup());
        }
    }

    private sealed class House : IDisposable
    {
        public long Now;
        public readonly Village Village = new();
        public readonly List<Session> All = [];
        private readonly ICarrier _first;
        public House(Alliance war, Passport? pass = null) { _first = Village.House(); All.Add(Session.Host(_first, pass ?? Passport.New("Nour", "egypt"), Table.OfWar(war, new Chair(ChairKind.Open, 0, "egypt", 0)), clock: () => Now, rules: 1)); Wait(50); }
        public Session Join(string name, string country, Passport? pass = null, Alliance? kept = null)
        {
            Session guest = Session.Join(Village.House(), new IPEndPoint(IPAddress.Loopback, _first.Port), pass ?? Passport.New(name, country), clock: () => Now, rules: 1);
            guest.KeptWar = id => kept?.Id == id ? kept : null;
            All.Add(guest);
            Wait(600);
            return guest;
        }
        public void Wait(int ms) { for (int n = 0; n < ms; n += 5) { Now += 5; foreach (Session one in All) one.Look(); } }
        public void Dispose() { foreach (Session one in All) one.Dispose(); }
    }

    [Fact]
    public void At_the_table_everybody_has_the_war_a_colour_of_his_own_and_sees_where_the_others_point()
    {
        using var house = new House(After(3, 2));
        Session host = house.All[0], sami = house.Join("Sami", "france"), lena = house.Join("Lena", "germany"), mei = house.Join("Mei", "china");
        Assert.All(house.All, s => Assert.Equal(host.War!.Print(), s.War!.Print()));
        Chair[] chairs = mei.Table!.Chairs;
        Assert.All(chairs, c => Assert.Equal(ChairKind.Person, c.Kind));
        Assert.Equal(4, chairs.Select(c => c.Colour).Distinct().Count());
        Assert.All(chairs, c => Assert.False(host.War!.IsTaken(c.Colour)));
        // Nobody takes a colour of a power or of a friend.
        lena.Wish(chairs[2] with { Colour = host.War!.War.Powers[1].Colour });
        house.Wait(300);
        Assert.Equal(chairs[2].Colour, host.Table!.Chairs[2].Colour);
        sami.Point(7, 300, 200);
        lena.Point(-1, 12, 400);
        house.Wait(300);
        Assert.All(house.All, s => { Assert.Contains(new Mark(1, 7, 300, 200), s.Marks); Assert.Contains(new Mark(2, -1, 12, 400), s.Marks); });
        // Four are at the table, and there is no fifth place.
        Assert.Equal(Refusal.Full, house.Join("Omar", "iran").Refusal);
        // Only the host decides.
        int region = Any(host.War.War, 0);
        Assert.False(sami.StartRound(region));
        Assert.False(host.StartRound(Enumerable.Range(0, 18).First(r => host.War.War.FightFor(r) == null)));
        Assert.True(host.StartRound(region));
        house.Wait(500);
        Assert.All(house.All.Take(4), s => { Assert.Equal(8, s.Setup!.Players.Length); Assert.Equal(host.Setup!.War, s.Setup.War); Assert.Equal(region, s.War!.War.Fight!.Region); });
    }

    [Fact]
    public void The_newest_round_at_the_table_counts_but_only_from_a_friend_of_this_war()
    {
        Passport sami = Passport.New("Sami", "france");
        Alliance Played(int rounds)
        {
            Alliance war = Alliance.Begin(5, "egypt", BotLevel.Medium);
            for (int n = 0; n < rounds; n++) { war.Choose(Any(war.War, n), [new Friend(9, "Nour", "egypt", 0), new Friend(sami.Print, "Sami", "france", 6)]); war.Finish(war.War.Mark, true, []); }
            return war;
        }
        using (var house = new House(Played(2)))
        {
            house.Join("Omar", "iran", kept: Played(5));                // nobody knows him
            Assert.Equal(3, house.All[0].War!.War.Round);
            Session friend = house.Join("Sami", "france", sami, Played(4));
            Assert.All(house.All, s => Assert.Equal(5, s.War!.War.Round));
            Assert.Equal(6, friend.Table!.Chairs[friend.Chair].Colour); // and he has what he had
        }
        using (var house = new House(Played(4)))
        {
            house.Join("Sami", "france", sami, Played(2));
            Assert.All(house.All, s => Assert.Equal(5, s.War!.War.Round));
        }
    }

    [Fact]
    public void Two_rounds_of_a_war_agree_on_a_bad_network_also_when_the_host_goes()
    {
        string told = WarVillages.Play(3, 2, 240, 11, new Weather(40, 30, 30, 20), 16, "1:leave=0");
        Assert.StartsWith("ok", told);
    }

    [Fact]
    public void A_name_of_twenty_signs_that_take_two_letters_each_does_not_stop_the_war()
    {
        Alliance war = Alliance.Begin(3, "egypt", BotLevel.Medium);
        war.Choose(Any(war.War, 0), [new Friend(1, string.Concat(Enumerable.Repeat("\U0001F525", 20)), "egypt", 0)]);
        Assert.NotNull(Alliance.Read(war.Write()));
    }

    [Fact]
    public void No_friend_has_the_country_of_a_power()
    {
        using var house = new House(After(2, 1));
        string enemy = house.All[0].War!.War.Powers[1].Country;
        Session guest = house.Join("Sami", enemy);
        Assert.False(guest.War!.IsEnemy(guest.Table!.Chairs[1].Country));
        guest.Wish(guest.Table.Chairs[1] with { Country = enemy });
        house.Wait(300);
        Assert.False(guest.War.IsEnemy(guest.Table.Chairs[1].Country));
    }

    [Fact]
    public void Before_a_war_begins_the_power_gives_way_and_not_the_friend()
    {
        using var house = new House(Alliance.Begin(3, "egypt", BotLevel.Medium));
        War before = house.All[0].War!.War;
        string enemy = before.Powers[1].Country, second = before.Powers[2].Country;
        Session sami = house.Join("Sami", enemy), lena = house.Join("Lena", second);
        Assert.Equal(["egypt", enemy, second], lena.Table!.Chairs.Take(3).Select(c => c.Country));
        Assert.All(house.All, s => Assert.Equal(house.All[0].War!.Print(), s.War!.Print()));
        War now = lena.War!.War;
        Assert.Equal(now.Powers.Length, now.Powers.Select(p => p.Country).Distinct().Count());
        Assert.DoesNotContain(now.Powers.Skip(1), p => p.Country == enemy || p.Country == second);
        Assert.Equal(before.Powers.Select(p => p.Colour), now.Powers.Select(p => p.Colour));
        // Other enemies are laid on the table: these give way too.
        house.All[0].SetWar(Alliance.Begin(3, "egypt", BotLevel.Medium));
        house.Wait(600);
        Assert.Equal(["egypt", enemy, second], lena.Table!.Chairs.Take(3).Select(c => c.Country));
    }

    [Fact]
    public void Who_goes_on_alone_does_not_take_the_evenings_of_the_others_away()
    {
        Passport nour = Passport.New("Nour", "egypt"), sami = Passport.New("Sami", "france");
        Friend[] all = [new(nour.Print, "Nour", "egypt", 0), new(sami.Print, "Sami", "france", 6), new(77, "Lena", "germany", 4)];
        Alliance Played(Alliance from, int rounds, params Friend[] who)
        {
            Alliance war = Alliance.Read(from.Write())!;
            for (int n = 0; n < rounds; n++) { war.Choose(Any(war.War, n), who); war.Finish(war.War.Mark, true, [.. war.Here.Select(f => new Deed(f, 9, 4))]); }
            return war;
        }
        Alliance first = Played(Alliance.Begin(5, "egypt", BotLevel.Medium), 2, all), others = Played(first, 2, all[0], all[2]), alone = Played(first, 3, all[1]);
        Assert.True(alone.War.Round > others.War.Round && others.IsFurther(alone) && !alone.IsFurther(others) && !others.IsFurther(others) && others.IsFurther(first));
        Assert.Equal((first.War.Story.Count, others.War.Story.Count), (others.Shared(first), others.Shared(others)));
        Assert.InRange(others.Shared(alone), first.War.Story.Count, others.War.Story.Count);
        // He comes to their table, and next evening they come to his.
        using (var house = new House(others, nour)) { house.Join("Sami", "france", sami, alone); Assert.All(house.All, s => Assert.Equal(others.Print(), s.War!.Print())); }
        using (var house = new House(alone, sami)) { house.Join("Nour", "egypt", nour, others); Assert.All(house.All, s => Assert.Equal(others.Print(), s.War!.Print())); }
    }

    [Fact]
    public void What_is_older_than_the_news_is_the_map_before_the_round()
    {
        for (ulong seed = 1; seed < 30; seed++)
        {
            Alliance war = After(3, 2, seed);
            for (int n = 0; n < 12 && !war.War.Over; n++)
            {
                int[] before = [.. war.War.Posts.Select(p => p.Owner)];
                war.Choose(Any(war.War, n), Friends(2));
                war.Finish(war.War.Mark, n % 3 != 0, []);
                int[] back = [.. war.War.Posts.Select(p => p.Owner)];
                foreach (Conquest.Change change in war.War.Story.Skip(war.War.Told).Reverse()) back[change.Region] = change.From;
                Assert.Equal(before, back);
            }
        }
    }

    [Fact]
    public void A_colour_waits_for_a_friend_who_is_away()
    {
        Passport nour = Passport.New("Nour", "egypt"), sami = Passport.New("Sami", "france");
        Alliance war = Alliance.Begin(5, "egypt", BotLevel.Medium);
        int his = new[] { 6, 4, 2, 7, 1, 3, 5 }.First(c => !war.IsTaken(c));
        war.Choose(Any(war.War, 0), [new Friend(nour.Print, "Nour", "egypt", 0), new Friend(sami.Print, "Sami", "france", his)]);
        war.Finish(war.War.Mark, true, []);
        using var house = new House(war, nour);
        Session omar = house.Join("Omar", "iran");
        Assert.NotEqual(his, omar.Table!.Chairs[omar.Chair].Colour);
        Session back = house.Join("Sami", "germany", sami);
        Assert.Equal((his, "france"), (back.Table!.Chairs[back.Chair].Colour, back.Table.Chairs[back.Chair].Country));
    }

    [Fact]
    public void A_friend_who_is_new_to_an_old_war_brings_the_later_one_when_it_knows_the_host()
    {
        Passport nour = Passport.New("Nour", "egypt"), omar = Passport.New("Omar", "iran");
        Alliance old = After(2, 1, 5), late = Alliance.Read(old.Write())!;
        for (int n = 0; n < 2; n++) { late.Choose(Any(late.War, n), [new Friend(nour.Print, "Nour", "egypt", 0), new Friend(omar.Print, "Omar", "iran", 6)]); late.Finish(late.War.Mark, true, []); }
        using var house = new House(old, nour);
        house.Join("Omar", "iran", omar, late);
        Assert.All(house.All, s => Assert.Equal(5, s.War!.War.Round));
    }

    [Fact]
    public void A_round_can_be_given_up_while_a_friend_still_loads()
    {
        using var house = new House(After(2, 2));
        Session host = house.All[0], guest = house.Join("Sami", "france");
        Assert.True(host.StartRound(Any(host.War!.War, 0)));
        house.Wait(400);
        var match = new Match(host.TakeArrival()!.Setup);
        host.Loaded();
        house.Wait(200);
        Assert.True(host.FinishRound(match, false));
        host.IsOver();
        host.Again();
        house.Wait(500);
        Assert.All(house.All, s => { Assert.Equal(Stage.Table, s.Stage); Assert.Equal(4, s.War!.War.Round); });
        // His world is ready only now, and the host waits for him.
        Assert.Equal((false, true), (host.IsAway, guest.IsAway));
        Assert.False(host.StartRound(Any(host.War!.War, 0)));
        Assert.Null(host.War.War.Fight);
        guest.SitsDown();
        house.Wait(300);
        Assert.True(host.StartRound(Any(host.War!.War, 0)));
        house.Wait(300);
        Assert.Equal(host.War!.Print(), guest.War!.Print());
    }
}
