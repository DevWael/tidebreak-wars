using System.Text.Json.Nodes;
using TidebreakWars.Conquest;
using TidebreakWars.Rules;
using TidebreakWars.Together;
using TidebreakWars.TogetherTest;
using Xunit;
using CoastWar = TidebreakWars.Conquest.War;

namespace TidebreakWars.Rules.Tests;

/// <summary>When the war is decided, all who are left stand together, and one great battle is about the rest of the coast: src/Conquest/War.Last.cs.</summary>
public sealed class LastBattleTests
{
    private static Region[] Regions => Coast.Regions;
    private static int Best(CoastWar war) => Regions.Select(r => r.Number).Where(r => war.FightFor(r) != null).MaxBy(r => war.Gains(r).Length);

    /// <summary>Until it has come to the last battle.</summary>
    private static CoastWar Until(ulong seed, BotLevel level = BotLevel.Medium, bool threeOfFour = true)
    {
        CoastWar war = CoastWar.Begin(seed, "egypt", level);
        for (int n = 0; n < 200 && !war.Over && !war.IsLast; n++) { Assert.True(war.Choose(Best(war))); war.Finish(!threeOfFour || n % 4 != 2); }
        return war;
    }

    [Fact]
    public void With_two_thirds_of_the_coast_all_who_are_left_stand_together()
    {
        int seen = 0;
        for (ulong seed = 0; seed < 80; seed++)
        {
            CoastWar war = Until(seed);
            if (war.Over) continue; // the round before has brought all of it
            seen++;
            Assert.True(war.Holds(0) >= CoastWar.Decided);
            Assert.Null(war.Threat);
            Assert.Equal(MoveKind.Stand, war.News[^1].Kind);
            Assert.DoesNotContain(war.News, m => m.Kind == MoveKind.Threat);
            // Wherever he points at them, it is one fight, and it is about everything.
            Fight[] all = [.. Regions.Where(r => war.Posts[r.Number].Owner != 0).Select(r => war.FightFor(r.Number)!)];
            Assert.Single(all.Distinct());
            Assert.Equal(all.Length, war.Gains(all[0].Region).Length);
            Assert.All(Regions.Where(r => war.Posts[r.Number].Owner == 0), r => Assert.Null(war.FightFor(r.Number)));
            Assert.All(war.Standing, p => Assert.Equal(Memory.Last, war.MemoryOf(p)));
        }
        Assert.True(seen > 70, $"{seen}");
    }

    [Fact]
    public void Its_match_has_a_base_for_everybody_who_is_left_and_the_last_one_beaten_at_his_side()
    {
        var sizes = new HashSet<int>();
        for (ulong seed = 0; seed < 80; seed++)
        {
            CoastWar war = Until(seed);
            if (war.Over) continue;
            int[] left = war.Standing;
            Assert.True(war.Choose(Best(war)));
            MatchSetup setup = war.Setup();
            PlayerSetup[] ours = [.. setup.Players.Where(p => p.Side == 0)], theirs = [.. setup.Players.Where(p => p.Side == 1)];
            sizes.Add(theirs.Length);
            Assert.Null(setup.Players[0].Computer);
            Assert.Equal(2, ours.Length);
            Assert.Equal(war.Comrade is { } comrade ? war.Powers[comrade].Country : war.Helper, ours[1].Country);
            Assert.DoesNotContain(theirs, p => p.Country == ours[1].Country);
            Assert.NotEqual("egypt", ours[1].Country);
            Assert.True(theirs.Length >= CoastWar.LeastBases);
            Assert.Equal(left.Select(p => war.Powers[p].Country).Order(), theirs.Select(p => p.Country!).Distinct().Order());
            Assert.Equal(setup.Players.Length, setup.Players.Select(p => p.Colour).Distinct().Count());
            Assert.Equal(setup.Players.Length, setup.Players.Select(p => p.Start).Distinct().Count());
            Assert.Equal(8, MapFile.PlacesOf(setup.Map));
            Assert.Equal(war.Mark, setup.War);
            Assert.Equal(-1, new Match(setup).Winner);
        }
        Assert.Contains(2, sizes);
        Assert.Contains(3, sizes);
    }

    [Fact]
    public void Won_it_is_the_end_of_the_war_and_everybody_falls()
    {
        int led = 0, seen = 0;
        for (ulong seed = 0; seed < 60; seed++)
        {
            CoastWar war = Until(seed);
            if (war.Over) continue;
            seen++;
            int[] left = war.Standing;
            war.Choose(Best(war));
            Move[] news = war.Finish(true);
            Assert.True(war.Over);
            Assert.False(war.IsLast);
            Assert.Equal(MoveKind.Won, news[^1].Kind);
            Assert.Equal(left.Order(), news.Where(m => m.Kind == MoveKind.Fell).Select(m => m.Other).Order());
            led += news.Last(m => m.Kind == MoveKind.Fell).Other == left[0] ? 1 : 0; // whoever led them, unless somebody stands behind him
            Assert.All(news.Where(m => m.Kind is MoveKind.Took or MoveKind.Follows), m => Assert.Contains(m.From, Regions[m.Region].Beside)); // it goes on from region to region
            Assert.All(left, p => Assert.Equal(Memory.Fallen, war.MemoryOf(p)));
            Assert.NotNull(CoastWar.Read(war.Write()));
        }
        Assert.True(led > seen * 8 / 10, $"{led} of {seen}");
    }

    [Fact]
    public void Lost_it_costs_one_region_and_they_still_stand_there()
    {
        for (ulong seed = 0; seed < 60; seed++)
        {
            CoastWar war = Until(seed);
            if (war.Over) continue;
            int before = war.Holds(0), leads = war.Standing[0];
            war.Choose(Best(war));
            int risk = war.AtRisk(war.Fight!);
            war.Finish(false);
            Assert.Equal(before - 1, war.Holds(0));
            Assert.Equal(leads, war.Posts[risk].Owner);
            Assert.True(war.IsLast);
            Assert.Null(war.Threat);
            Assert.NotNull(CoastWar.Read(war.Write()));
            // Again and again: at some time they go apart, and the war goes on as before.
            for (int n = 0; n < 12 && war.IsLast; n++) { war.Choose(Best(war)); war.Finish(false); }
            Assert.False(war.IsLast);
            Assert.True(war.Holds(0) < CoastWar.Undecided);
            Assert.Contains(Regions, r => war.CanAttack(r.Number));
        }
    }

    [Fact]
    public void A_war_from_before_opens_and_ends_this_way_too()
    {
        CoastWar now = Until(7);
        Assert.True(now.IsLast);
        CoastWar old = Before(now);
        Assert.True(old.IsLast);
        // Left in the middle of a fight: that one is played to its end first, with the match that was saved.
        CoastWar begun = CoastWar.Read(now.Write())!;
        (begun.Stand, begun.Ends) = (false, false);
        int to = Regions.First(r => begun.CanAttack(r.Number)).Number;
        Assert.True(begun.Choose(to));
        MatchSetup match = begun.Setup();
        Assert.Equal(2, match.Players.Length);
        begun = Before(begun);
        Assert.False(begun.IsLast);
        Assert.Equal(to, begun.Fight!.Region);
        Assert.Equal((match.Seed, match.Map, match.War), (begun.Setup().Seed, begun.Setup().Map, begun.Setup().War));
        begun.Finish(true);
        Assert.True(begun.IsLast || begun.Over);

        static CoastWar Before(CoastWar war)
        {
            JsonObject file = JsonNode.Parse(war.Write())!.AsObject();
            foreach (string name in (string[])[nameof(CoastWar.Ends), nameof(CoastWar.Stand), nameof(CoastWar.LastRounds), nameof(CoastWar.StoodBy)]) Assert.True(file.Remove(name));
            return CoastWar.Read(file.ToJsonString())!;
        }
    }

    [Fact]
    public void Friends_fight_it_together()
    {
        Friend[] all = [new Friend(1, "Nour", "egypt", 0), new Friend(2, "Sami", "germany", 6), new Friend(3, "Lena", "iran", 7), new Friend(4, "Omar", "france", 5)];
        int seen = 0;
        for (ulong seed = 0; seed < 24; seed++)
        {
            Alliance war = Alliance.Begin(seed, "egypt", BotLevel.Medium);
            Friend[] here = [.. all.Take(1 + (int)(seed % 4)).Select(f => f with { Colour = Enumerable.Range(0, 8).Where(c => !war.IsTaken(c)).ElementAt((int)f.Key - 1) })];
            for (int n = 0; n < 60 && !war.War.Over && !war.War.IsLast; n++) { Assert.True(war.Choose(Best(war.War), here)); war.Finish(war.War.Mark, n % 4 != 2, []); }
            if (war.War.Over) continue;
            seen++;
            Assert.True(war.Choose(Best(war.War), here));
            MatchSetup setup = Alliance.Seats(war.Setup());
            Assert.Equal(here.Select(f => (f.Country, f.Colour)), setup.Players.Take(here.Length).Select(p => (p.Country!, p.Colour!.Value)));
            Assert.Equal(here.Length + (here.Length < 4 ? 1 : 0), setup.Players.Count(p => p.Side == 0));
            Assert.Equal(war.BasesAgainst(here.Length), setup.Players.Count(p => p.Side == 1));
            Assert.All(war.War.Standing, p => Assert.Contains(setup.Players, q => q.Side == 1 && q.Country == war.War.Powers[p].Country));
            Assert.Equal(setup.Players.Length, setup.Players.Select(p => p.Colour).Distinct().Count());
            Assert.Equal(setup.Players.Length, setup.Players.Select(p => p.Start).Distinct().Count());
            Assert.Equal(-1, new Match(setup).Winner);
            Alliance again = Alliance.Read(war.Write())!;
            Assert.True(war.Finish(war.War.Mark, true, []) && again.Finish(again.War.Mark, true, []));
            Assert.True(war.War.Over);
            Assert.Equal(war.Print(), again.Print());
        }
        Assert.True(seen > 18, $"{seen}");
    }

    [Fact]
    public void When_whoever_leads_them_has_lost_his_base_the_others_give_up()
    {
        CoastWar war = Until(7);
        war.Choose(Best(war));
        MatchSetup setup = war.Setup();
        Assert.Equal((1, war.Powers[war.Standing[0]].Country), (setup.Players[setup.Leader].Side, setup.Players[setup.Leader].Country));
        foreach ((int falls, bool over) in ((int, bool)[])[(setup.Leader, true), (setup.Leader + 1, false), (0, false)])
        {
            var match = new Match(setup);
            for (int i = 0; i < match.World.Count; i++) if (match.World.Alive[i] && match.World.Player[i] == falls && match.World.TypeOf(i).KeepsAlive) match.World.Remove(i, EventKind.Destroyed, -1);
            match.Step();
            Assert.Equal(over ? 0 : -1, match.Winner);
        }
        // Without a leader the last base counts, as in every other match.
        var usual = new Match(setup with { Leader = -1 });
        for (int i = 0; i < usual.World.Count; i++) if (usual.World.Alive[i] && usual.World.Player[i] == setup.Leader && usual.World.TypeOf(i).KeepsAlive) usual.World.Remove(i, EventKind.Destroyed, -1);
        usual.Step();
        Assert.Equal(-1, usual.Winner);
    }

    [Fact]
    public void A_friend_who_got_the_set_up_over_the_network_sees_the_same_end()
    {
        Alliance war = WarVillages.AtLast(3);
        Friend[] here = [.. ((Friend[])[new(1, "Nour", "egypt", 0), new(2, "Sami", "germany", 0), new(3, "Lena", "iran", 0)]).Select((f, n) => f with { Colour = Enumerable.Range(0, 8).Where(c => !war.IsTaken(c)).ElementAt(n) })];
        Assert.True(war.Choose(Best(war.War), here));
        MatchSetup sent = Alliance.Seats(war.Setup());
        var from = new Unpacking(new Parcel().Put(sent).Written);
        MatchSetup got = Together.Post.Setup(ref from, players: true);
        from.End();
        Assert.True(sent.Leader >= 0);
        Assert.Equal(sent.Leader, got.Leader);
        Match host = new(sent), guest = new(got);
        for (int n = 0; n < 400; n++) Both();
        Assert.Equal(-1, host.Winner);
        foreach (Match one in (Match[])[host, guest])
            for (int i = 0; i < one.World.Count; i++) if (one.World.Alive[i] && one.World.Player[i] == sent.Leader && one.World.TypeOf(i).KeepsAlive) one.World.Remove(i, EventKind.Destroyed, -1);
        for (int n = 0; n < 20; n++) Both();
        Assert.Equal((0, 0), (host.Winner, guest.Winner));

        void Both()
        {
            host.Step();
            guest.Step();
            Assert.Equal(host.Fingerprint(), guest.Fingerprint());
        }
    }
}
