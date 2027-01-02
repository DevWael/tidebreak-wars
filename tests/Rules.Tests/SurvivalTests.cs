using TidebreakWars.Record;
using TidebreakWars.Rules;
using TidebreakWars.Saves;
using Xunit;

namespace TidebreakWars.Rules.Tests;

/// <summary>One player, alone or with a friend, against waves: Match.Survival.cs.</summary>
public class SurvivalTests
{
    private const int Second = Tide.TicksPerSecond;

    private static Match Start(BotLevel waves = BotLevel.Medium, BotLevel? friend = null, string map = "Storm Coast", ulong seed = 1, bool rich = false) =>
        new(MatchSetup.Survive(seed, map, waves, friend: friend) with { UnlimitedMoney = rich });

    private static int[] Cores(Match match, int player) => [.. Enumerable.Range(0, match.World.Count).Where(i => match.World.Alive[i] && match.World.Player[i] == player && match.World.TypeOf(i).IsCore)];
    private static void Raze(Match match, int player) { foreach (int i in Cores(match, player)) match.World.Remove(i, EventKind.Destroyed); }
    /// <summary>The walls of the player never fall, so that a test sees many waves although nobody plays.</summary>
    private static void Prop(Match match) { for (int i = 0; i < match.World.Count; i++) if (match.World.Alive[i] && match.World.Kind[i] == Mover.Fixed) match.World.Health[i] = match.World.TypeOf(i).Health * 100; }
    private static void Order(Match match, OrderKind kind, byte player = 0) => match.Give(new Command(player, kind, -1, -1, []));
    private static void Kill(Match match) { for (int i = 0; i < match.World.Count; i++) if (match.World.Alive[i] && match.IsRaider(match.World.Player[i])) match.World.Remove(i, EventKind.Destroyed); match.Survival!.Coming.Clear(); }

    private static int Price(Match match, WaveGroup group) => group.Units.Sum(u => match.World.Types[u.Type].Cost * u.Count) + (group.Squads is { } squads ? match.World.Types[squads.Type].Cost * squads.Count : 0);

    [Fact]
    public void The_owner_of_the_waves_has_no_base_and_the_match_goes_on_without_one()
    {
        Match match = Start();
        Assert.Empty(Cores(match, 1));
        Assert.NotEmpty(Cores(match, 0));
        Assert.True(match.IsRaider(1));
        Assert.Null(match.BuilderOf(1));
        for (int n = 0; n < 200; n++) match.Step();
        Assert.Equal(-1, match.Winner);
        Assert.Equal(1, match.Survival!.Wave);
        Assert.NotEmpty(match.Survival.Groups);
        Assert.Null(new Match(Today.Bases(1)).Survival);
        Assert.Throws<ArgumentException>(() => new Match(MatchSetup.Survive(1, "Storm Coast", BotLevel.Easy) with { Mode = MatchMode.Vents }));
    }

    [Theory]
    [InlineData("Storm Coast", 11), InlineData("Salt Coast", 12), InlineData("Great Delta", 13), InlineData("Northern Fjords", 14), InlineData("Coral Isles", 15), InlineData("Amber Estuary", 16), InlineData("Ember Island", 17), InlineData("Sunken Harbour", 18), InlineData("Crane Harbour", 19)]
    [InlineData("Storm Coast", 21), InlineData("Salt Coast", 22), InlineData("Great Delta", 23), InlineData("Northern Fjords", 24), InlineData("Coral Isles", 25), InlineData("Amber Estuary", 26), InlineData("Ember Island", 27), InlineData("Sunken Harbour", 28), InlineData("Crane Harbour", 29)]
    public void On_every_big_map_and_at_every_tide_the_waves_start_unseen_and_reach_the_base(string map, int seed)
    {
        Match match = Start(BotLevel.Medium, map: map, seed: (ulong)seed);
        World world = match.World;
        world.KeepEvents = true;
        Survival waves = match.Survival!;
        waves.Wave = 5;
        waves.Until = 40 * Second;
        (int came, int gone, int began, int touched) = (0, 0, 0, -1);
        var kinds = new HashSet<WaveKind>();
        while (waves.Survived < 11)
        {
            match.Step();
            Prop(match);
            foreach (Event e in world.Events)
            {
                if (e.Kind == EventKind.Withdrew && !world.TypeOf(e.Unit).Jet) gone++;
                if (e.Kind != EventKind.WaveCame) continue;
                came += e.Other;
                (began, touched) = (world.Tick, -1);
                Assert.NotEmpty(waves.Groups);
                foreach (WaveGroup group in waves.Groups)
                {
                    kinds.Add(group.Kind);
                    foreach (WavePart part in group.Units)
                        for (int i = 0; i < world.Count; i++)
                            if (world.Alive[i] && world.Kind[i] == Mover.Fixed) Assert.True(world.Map.Between(part.From, world.CellOf(i)) > 150_000L * 150_000, $"{world.Types[part.Type].Id} starts beside a building");
                }
            }
            world.Events.Clear();
            Assert.True(waves.Left <= Survival.MostAtOnce);
            if (!waves.Fights) { Assert.True(began == 0 || touched >= 0, $"wave {waves.Survived} never fought"); continue; }
            Assert.True(world.Tick - began <= Survival.Longest + 40, "a wave without end");
            if (touched < 0) for (int i = 0; i < world.Count; i++) if (world.Alive[i] && match.IsRaider(world.Player[i]) && world.Aim[i] >= 0 && world.Kind[world.Aim[i]] == Mover.Fixed) { touched = world.Tick; break; }
        }
        Assert.Equal(3, kinds.Count);
        Assert.True(gone * 6 < came, $"{gone} of {came} never got anywhere");
    }

    [Fact]
    public void A_wave_that_hides_does_not_stop_the_match()
    {
        Match match = Start();
        Survival waves = match.Survival!;
        waves.Until = 20 * Second;
        while (!waves.Fights) match.Step();
        int began = match.World.Tick;
        while (waves.Fights)
        {
            match.Step();
            Prop(match);
            for (int i = 0; i < match.World.Count; i++) if (match.World.Alive[i] && match.World.Player[i] == 0 && match.World.Kind[i] != Mover.Fixed) match.World.Remove(i);
        }
        Assert.InRange(match.World.Tick - began, 1, Survival.Longest + 40);
        Assert.Equal(1, waves.Survived);
        Assert.Equal(2, waves.Wave);
        Assert.Equal(-1, match.Winner);
    }

    [Fact]
    public void Whoever_gets_nowhere_is_gone_after_a_while()
    {
        Match match = Start();
        World world = match.World;
        Survival waves = match.Survival!;
        waves.Until = 20 * Second;
        while (waves.Left == 0) match.Step();
        int stuck = Enumerable.Range(0, world.Count).First(i => world.Alive[i] && match.IsRaider(world.Player[i])), id = world.IdOf(stuck), x = world.X[stuck], y = world.Y[stuck], began = world.Tick;
        while (world.SlotOf(id) >= 0 && world.Alive[stuck] && world.Tick - began < 5000) { match.Step(); Prop(match); (world.X[stuck], world.Y[stuck], world.Aim[stuck]) = (x, y, -1); }
        Assert.InRange(world.Tick - began, 30 * Second, 70 * Second);
    }

    [Fact]
    public void Calling_a_wave_pays_for_the_time_and_works_only_in_a_break()
    {
        Match match = Start();
        for (int n = 0; n < 100; n++) match.Step();
        Survival waves = match.Survival!;
        int money = match.Players[0].Money, reward = match.RewardForCalling;
        Assert.InRange(reward, 1000, 3000);
        Order(match, OrderKind.CallWave, 1); // it is not his
        match.Step();
        Assert.False(waves.Fights);
        Order(match, OrderKind.CallWave);
        Order(match, OrderKind.CallWave);
        match.Step();
        Assert.True(waves.Fights);
        Assert.InRange(match.Players[0].Money - money, reward - 20, reward + 20);
        Assert.Equal(0, match.RewardForCalling);
        int before = waves.Until;
        Order(match, OrderKind.CallWave);
        match.Step();
        Assert.Equal(before, waves.Until);
        while (waves.Left == 0) match.Step();
        Kill(match);
        money = match.Players[0].Earned;
        while (waves.Fights) match.Step();
        Assert.InRange(match.Players[0].Earned - money, Match.RewardForWave(1), Match.RewardForWave(1) + 30);
    }

    [Fact]
    public void A_wave_that_is_called_early_comes_from_the_side_that_was_named()
    {
        (int same, int all) = (0, 0);
        foreach ((string map, int n) in ((string, int)[])[("Storm Coast", 1), ("Salt Coast", 2), ("Great Delta", 3), ("Northern Fjords", 4), ("Coral Isles", 5), ("Ember Island", 6)])
        {
            Match match = Start(BotLevel.Medium, map: map, seed: (ulong)(40 + n));
            Survival waves = match.Survival!;
            for (int wave = 0; wave < 12; wave++)
            {
                for (int t = 0; t < (wave * 7 % 5 + 1) * 4 * Second && !waves.Fights; t++) match.Step();
                int[] named = [.. waves.Groups.Select(g => g.Side)];
                Order(match, OrderKind.CallWave);
                match.Step();
                Assert.True(waves.Fights);
                for (int g = 0; g < named.Length; g++, all++) if (waves.Groups[g].Side == named[g]) same++;
                while (waves.Fights) { Kill(match); Prop(match); match.Step(); }
            }
        }
        Assert.True(same * 100 >= all * 97, $"{same} of {all} came from where they were announced");
    }

    [Fact]
    public void With_unlimited_money_a_call_repairs_what_he_has()
    {
        Match match = Start(rich: true);
        for (int n = 0; n < 10; n++) match.Step();
        int core = Cores(match, 0)[0], full = match.World.TypeOf(core).Health * 100;
        match.World.Health[core] = full / 4;
        Order(match, OrderKind.CallWave);
        match.Step();
        Assert.InRange(match.World.Health[core], full * 3 / 4 - 10, full * 3 / 4 + full / 50);
    }

    [Fact]
    public void Without_his_last_building_he_has_lost_also_when_his_friend_stands()
    {
        Match alone = Start();
        alone.Step();
        Raze(alone, 0);
        alone.Step();
        Assert.Equal(1, alone.Winner);

        Match both = Start(friend: BotLevel.Medium);
        both.Step();
        Raze(both, 0);
        both.Step();
        Assert.Equal(1, both.Winner);
        Assert.NotEmpty(Cores(both, 1));
    }

    [Fact]
    public void When_the_friend_falls_the_player_has_what_is_left_and_the_waves_are_smaller()
    {
        Match match = Start(friend: BotLevel.Medium);
        World world = match.World;
        for (int n = 0; n < 50; n++) match.Step();
        int worth = match.WorthOfWave(10), units = match.ArmySize(1), own = match.ArmySize(0);
        Assert.Contains(match.Survival!.Groups, g => g.Against == 1);
        Assert.True(worth > new Match(match.Setup with { Players = [match.Setup.Players[0], match.Setup.Players[2]] }).WorthOfWave(10) * 3 / 2);
        Raze(match, 1);
        match.Step();
        Assert.Equal(-1, match.Winner);
        Assert.True(match.Players[1].Out);
        Assert.Equal(own + units, match.ArmySize(0));
        Assert.True(match.WorthOfWave(10) < worth);
        // The wave that was planned for two is planned again, for one.
        Assert.All(match.Survival.Groups, g => Assert.Equal(0, g.Against));
        Assert.InRange(match.Survival.Groups.Sum(g => Price(match, g)), 1, match.WorthOfWave(1) * 3 / 2);
        Order(match, OrderKind.CallWave);
        match.Step();
        Assert.All(match.Survival.Groups, g => Assert.Equal(0, g.Against));
        while (match.Survival.Fights) { match.Step(); Prop(match); }
        Assert.Equal(-1, match.Winner);
    }

    [Fact]
    public void Twenty_waves_are_a_victory_and_then_it_goes_on_until_he_stops_or_falls()
    {
        foreach (bool stops in (bool[])[true, false])
        {
            Match match = Start();
            Survival waves = match.Survival!;
            Order(match, OrderKind.EndSurvival);
            match.Step();
            Assert.Equal(-1, match.Winner); // not yet
            (waves.Wave, waves.Survived, waves.Until) = (Survival.Goal, Survival.Goal - 1, match.World.Tick);
            match.Step();
            Assert.True(waves.Fights);
            Assert.False(waves.Won);
            Kill(match);
            while (waves.Fights) match.Step();
            Assert.True(waves.Won);
            Assert.Equal(-1, match.Winner);
            Assert.Equal(Survival.Goal + 1, waves.Wave);
            string file = Path.Combine(Directory.CreateTempSubdirectory().FullName, "record.jsonl");
            var book = new RecordBook(file);
            PlayedMatch Facts() => PlayedMatch.Of(match, 0, [0, 0], new DateTime(2026, 12, 26, 12, 0, 0, DateTimeKind.Utc).AddSeconds(match.World.Tick), "test", 1, id: "one");
            Assert.Contains(book.Add(Facts()), b => b.Kind == BestKind.Waves && b.Count == Survival.Goal);
            Assert.True(book.Matches.Single() is { Won: true, GoesOn: true, Waves: Survival.Goal, Kind: PlayedMatch.Survival });
            if (stops) Order(match, OrderKind.EndSurvival); else { waves.Survived = 23; Raze(match, 0); }
            match.Step();
            Assert.Equal(0, match.Winner);
            Best[] news = book.Add(Facts());
            Assert.Equal(stops ? 0 : 1, news.Length);
            Assert.True(book.Matches.Single() is { Won: true, GoesOn: false } last && last.Waves == (stops ? 20 : 23));
            Assert.Empty(book.Add(Facts() with { Waves = 40, Ended = DateTime.UtcNow })); // the first real end counts
            var again = new RecordBook(file);
            Assert.Equal(book.Matches.Single().Line(), again.Matches.Single().Line());
            Assert.Equal((1, 1), (again.Tally.All.Won, again.Tally.All.Matches));
        }
    }

    [Fact]
    public void Who_goes_on_keeps_his_victory_and_a_loaded_save_takes_nothing_from_his_best()
    {
        PlayedMatch Of(int waves, bool on, int back = 0, int drowned = 0, int minute = 0) => new()
        {
            Id = "one", Kind = PlayedMatch.Survival, Map = "Storm Coast", Waves = waves, Result = PlayedMatch.Win, GoesOn = on, WentBack = back, Seconds = 3600 + minute * 60,
            Ended = new DateTime(2026, 12, 26, 12, minute, 0, DateTimeKind.Utc), Teams = [new(LostToSea: drowned), new()], Players = [new(0), new(1, null, "Medium")],
        };
        string file = Path.Combine(Directory.CreateTempSubdirectory().FullName, "record.jsonl");
        var book = new RecordBook(file);
        book.Add(Of(20, on: true));
        int medals = book.Medals.Count(m => m.Won != null);
        book.Add(Of(21, on: true, back: 1, drowned: 5, minute: 5)); // from a save before the goal
        Assert.Equal(20, Best.WavesOf(book.Matches, "Storm Coast", "Medium", false, false));
        book.Add(Of(24, on: false, back: 1, drowned: 9, minute: 9));
        foreach (RecordBook now in (RecordBook[])[book, new RecordBook(file)])
        {
            Assert.True(now.Matches.Single() is { Won: true, GoesOn: false, Waves: 20, WentBack: 0, Seconds: 3600 } kept && kept.OwnTeam.LostToSea == 0);
            Assert.Equal(medals, now.Medals.Count(m => m.Won != null));
        }
    }

    [Theory]
    [InlineData("ukraine", 1), InlineData("ukraine", 9), InlineData("egypt", 5), InlineData("egypt", 11), InlineData("germany", 9)]
    public void A_landing_comes_in_boats_and_begins_on_the_water(string enemy, int wave)
    {
        Match match = new(MatchSetup.Survive(3, "Salt Coast", BotLevel.Medium).With(enemy == "ukraine" || enemy == "germany" ? "russia" : "france", enemy) with { Sea = SeaSpeed.HighWater });
        World world = match.World;
        match.Survival!.Wave = wave;
        match.Survival.LastSide = -1;
        match.Step();
        WaveGroup[] landings = [.. match.Survival.Groups.Where(g => g.Kind == WaveKind.Sea)];
        Assert.NotEmpty(landings);
        Assert.Contains(landings, g => g.Squads != null);
        foreach (WavePart part in landings.SelectMany(g => g.Units))
        {
            Assert.True(world.Types[part.Type].Mover is Mover.Hover or Mover.Ship);
            Assert.True(world.Map.IsClosed(Mover.Land, part.From, match.Survival.Until));
        }
    }

    [Fact]
    public void The_waves_take_no_place_but_stop_who_takes_it()
    {
        Match match = new(MatchSetup.Survive(1, "Storm Coast", BotLevel.Medium) with { Landmarks = true });
        World world = match.World;
        Landmark place = match.Landmarks.First(l => !l.IsFort);
        int rifles = match.Own(1, Role.Rifles), stays = world.Add(rifles, 1, place.Cell);
        world.Stances[stays] = Stance.HoldGround;
        for (int n = 0; n < Match.TakeWork * 2; n++) match.Step();
        Assert.Equal(-1, place.Owner);
        Assert.Equal(0, place.Taken);
        match.HandTo(place, 0);
        for (int n = 0; n < Match.TakeWork * 2; n++) match.Step();
        Assert.Equal(0, place.Owner);
    }

    [Fact]
    public void A_wave_is_never_empty_even_when_nothing_is_hidden()
    {
        Match match = Start();
        World world = match.World;
        // Something of the player stands everywhere, so no place is far from his buildings.
        int plant = match.Own(0, Role.Power);
        for (int y = 20; y < world.Map.High; y += 60) for (int x = 20; x < world.Map.Wide; x += 60) world.Add(plant, 0, y * world.Map.Width + x);
        match.Step();
        Assert.NotEmpty(match.Survival!.Groups);
        match.Survival.Until = world.Tick;
        match.Step();
        Assert.True(match.Survival.Fights);
        Assert.True(match.Survival.Left + match.Survival.Coming.Count > 0);
    }

    [Fact]
    public void The_best_wave_belongs_to_a_map_a_level_and_the_way_it_was_played()
    {
        PlayedMatch Of(int waves, string level = "Hard", string map = "Storm Coast", bool rich = false, int back = 0, bool friend = false) => new()
        {
            Kind = PlayedMatch.Survival, Map = map, Waves = waves, Result = PlayedMatch.Loss, UnlimitedMoney = rich, WentBack = back, Ended = DateTime.UtcNow, Teams = [new(), new()],
            Players = friend ? [new(0), new(0, null, "Easy"), new(1, null, level)] : [new(0), new(1, null, level)],
        };
        PlayedMatch[] all = [Of(7), Of(12), Of(15, back: 1), Of(20, "Easy"), Of(18, map: "Salt Coast"), Of(17, rich: true), Of(16, friend: true)];
        Assert.Equal(12, Best.WavesOf(all, "Storm Coast", "Hard", false, false));
        Assert.Equal(17, Best.WavesOf(all, "Storm Coast", "Hard", false, true));
        Assert.Equal(16, Best.WavesOf(all, "Storm Coast", "Hard", true, false));
        Assert.Equal(0, Best.WavesOf(all, "Great Delta", "Hard", false, false));
        Assert.Equal(13, Assert.Single(Best.Of(all, Of(13))).Count);
        Assert.Empty(Best.Of(all, Of(12)));
        Assert.Empty(Best.Of(all, Of(19, back: 2)));
    }

    [Theory]
    [InlineData(false), InlineData(true)]
    public void A_match_saved_in_the_middle_of_a_wave_goes_on_in_the_same_way(bool friend)
    {
        MatchState state = MatchState.Begin(new Match(MatchSetup.Survive(5, "Storm Coast", BotLevel.Hard, BotLevel.Medium, friend ? BotLevel.Easy : null)));
        Match match = state.Match;
        match.Survival!.Wave = 5;
        while (!match.Survival.Fights || match.Survival.Left < 6) match.Step();
        Assert.True(match.Survival.Coming.Count > 0);
        Match loaded = MatchState.Load(state.Save()).Match;
        Assert.Null(MatchState.Difference(match, loaded));
        for (int n = 0; n < 5 * 60 * Second && match.Winner < 0; n++) { match.Step(); loaded.Step(); }
        Assert.Equal(match.Fingerprint(), loaded.Fingerprint());
        Assert.True(match.Survival.Survived >= 5 || match.Winner >= 0);
    }

    [Fact]
    public void The_orders_alone_play_the_same_match_again()
    {
        var match = new Match(MatchSetup.Survive(3, "Salt Coast", BotLevel.Medium, BotLevel.Medium));
        while (match.World.Tick < 1000) match.Step();
        Order(match, OrderKind.CallWave);
        while (match.World.Tick < 7000) match.Step();
        var again = new Match(match.Setup, replay: true);
        int next = 0;
        while (again.World.Tick < 7000)
        {
            for (; next < match.Log.Count && match.Log[next].Tick == again.World.Tick; next++) again.Give(match.Log[next].Command);
            again.Step();
        }
        Assert.Equal(match.Fingerprint(), again.Fingerprint());
    }

    [Fact]
    public void Later_waves_bring_vehicles_of_the_big_arsenal_and_a_colossus_comes_alone()
    {
        var seen = new HashSet<string>();
        for (ulong seed = 1; seed <= 3; seed++)
        {
            Match match = Start(seed: seed);
            Survival waves = match.Survival!;
            for (int wave = 5; wave < 20; wave++)
            {
                (waves.Wave, waves.Survived, waves.Until) = (wave, wave - 1, match.World.Tick);
                match.Step();
                Assert.True(waves.Fights);
                foreach (WavePart part in waves.Groups.SelectMany(g => g.Units))
                {
                    UnitType type = match.World.Types[part.Type];
                    if (type.Role == Role.Vehicle) seen.Add(type.Id);
                    if (type.Single) Assert.Equal(1, part.Count);
                }
                Kill(match);
                while (waves.Fights) match.Step();
                Prop(match);
            }
        }
        Assert.True(seen.Count >= 3, string.Join(' ', seen));
    }

    [Fact]
    public void Waves_grow_with_number_level_and_money_and_every_fifth_is_great()
    {
        Match medium = Start(), hard = Start(BotLevel.Hard), rich = Start(rich: true);
        for (int wave = 1; wave < 60; wave++)
        {
            Assert.True(Match.IsGreat(wave) || medium.WorthOfWave(wave) < medium.WorthOfWave(wave + 1));
            Assert.True(medium.WorthOfWave(wave) < hard.WorthOfWave(wave));
            Assert.True(medium.WorthOfWave(wave) < rich.WorthOfWave(wave));
        }
        Assert.True(medium.WorthOfWave(15) > medium.WorthOfWave(16));
        Assert.True(Start(BotLevel.Admiral, rich: true).WorthOfWave(100_000) > 0);
    }
}
