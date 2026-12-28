using TidebreakWars.Rules;
using TidebreakWars.Saves;
using Xunit;
using static TidebreakWars.Rules.Tests.SharedSurvivalTests;

namespace TidebreakWars.Rules.Tests;

/// <summary>Several persons against waves: Match.Survival.Shared.cs.</summary>
public class SharedSurvivalTests
{
    private const int Second = Tide.TicksPerSecond;

    internal static Match Start(int persons = 2, ulong seed = 3, bool giants = false, bool rich = false, SeaSpeed sea = SeaSpeed.Slow, params BotLevel[] computers) =>
        new(MatchSetup.SurviveTogether(seed, "Storm Coast", BotLevel.Medium, [.. new BotLevel?[persons], .. computers.Select(c => (BotLevel?)c)]) with { Giants = giants, UnlimitedMoney = rich, Sea = sea });

    internal static void Give(Match match, int player, OrderKind kind, int cell = 1, int end = -1, int type = -1, params int[] units) => match.Give(new Command((byte)player, kind, cell, -1, units, CellEnd: end, Type: type));
    private static void Wait(Match match, int ticks) { for (int n = 0; n < ticks; n++) match.Step(); }
    internal static IEnumerable<int> Of(Match match, int player) => Enumerable.Range(0, match.World.Count).Where(i => match.World.Alive[i] && match.World.Player[i] == player);
    internal static void Raze(Match match, int player) { foreach (int i in Of(match, player).Where(i => match.World.TypeOf(i).KeepsAlive).ToArray()) match.World.Remove(i, EventKind.Destroyed); }
    internal static void Prop(Match match) { for (int i = 0; i < match.World.Count; i++) if (match.World.Alive[i] && match.World.Kind[i] == Mover.Fixed) match.World.Health[i] = match.World.TypeOf(i).Health * 100; }
    private static void To(Match match, int wave) { Survival w = match.Survival!; w.Groups.Clear(); w.Wave = wave; do match.Step(); while (w.Plans.Count > 0); }
    internal static int Price(Match match, WaveGroup group) => group.Units.Sum(u => match.World.Types[u.Type].Cost * u.Count) + (group.Squads is { } squads ? match.World.Types[squads.Type].Cost * squads.Count : 0);

    [Theory]
    [InlineData(2), InlineData(3), InlineData(4)]
    public void Everybody_has_a_part_of_every_wave_and_nobody_has_too_many(int persons)
    {
        Match match = Start(persons, giants: true);
        for (int wave = 1; wave <= 30; wave++)
        {
            To(match, wave);
            Survival waves = match.Survival!;
            Assert.Equal(persons, waves.Groups.Select(g => g.Against).Distinct().Count());
            Assert.InRange(waves.Groups.Count, persons, 6);
            if (Match.IsGreat(wave)) Assert.True(waves.Groups.Count > persons || persons >= 5, $"wave {wave}");
            Assert.InRange(waves.Groups.Sum(g => Price(match, g)), match.WorthOfWave(wave) * 6 / 10, match.WorthOfWave(wave) * 14 / 10);
        }
    }

    [Fact]
    public void The_wave_comes_early_only_when_all_persons_want_it()
    {
        Match match = Start(2, computers: BotLevel.Easy);
        Wait(match, 100);
        Give(match, 0, OrderKind.CallWave);
        Give(match, 2, OrderKind.CallWave); // a computer has no say
        match.Step();
        Assert.False(match.Survival!.Fights);
        Assert.Equal(1, match.Survival.Ready);
        Give(match, 0, OrderKind.CallWave, 0);
        match.Step();
        Assert.Equal(0, match.Survival.Ready);
        Give(match, 1, OrderKind.CallWave);
        match.Step();
        Assert.False(match.Survival.Fights);
        int money = match.Players[1].Money;
        Give(match, 0, OrderKind.CallWave);
        Wait(match, 10); // its parts look at their places one after the other
        Assert.True(match.Survival.Fights);
        Assert.True(match.Players[1].Money > money + 500);
    }

    [Fact]
    public void A_computer_that_plays_for_somebody_agrees_with_those_who_are_there()
    {
        Match match = Start(3);
        match.StandIn(2, BotLevel.Hard);
        Wait(match, 200);
        Assert.Equal(0, match.Survival!.Ready);
        Give(match, 0, OrderKind.CallWave);
        Wait(match, 100);
        Assert.False(match.Survival.Fights);
        Give(match, 1, OrderKind.CallWave);
        for (int n = 0; n < 100 && !match.Survival.Fights; n++) match.Step();
        Assert.True(match.Survival.Fights);
        Assert.Contains(match.Log, o => o.Command is { Kind: OrderKind.CallWave, Player: 2 }); // so a replay has it too
    }

    [Fact]
    public void A_side_is_taken_and_given_back_and_a_new_wave_begins_without()
    {
        Match match = Start();
        Wait(match, 20);
        Survival waves = match.Survival!;
        Give(match, 1, OrderKind.TakeSide, 0, 1, 1);
        Give(match, 0, OrderKind.TakeSide, 0, 1, 1);
        Give(match, 0, OrderKind.TakeSide, 1, 1, 2);    // that wave is not there yet
        Give(match, 0, OrderKind.TakeSide, 99, 1, 1);
        match.Step();
        Assert.Equal((3, 0), (waves.Taken[0], waves.Taken[1]));
        Give(match, 0, OrderKind.TakeSide, 0, 0, 1);
        match.Step();
        Assert.Equal(2, waves.Taken[0]);
        waves.Until = match.World.Tick + 20;
        while (waves.Survived == 0)
        {
            match.Step();
            Prop(match);
            if (!waves.Fights) continue;
            foreach (int i in Of(match, 2).ToArray()) match.World.Remove(i, EventKind.Destroyed);
            waves.Coming.Clear();
        }
        Assert.Equal((0, 0, 1), (waves.Taken[0], waves.Held[0], waves.Held[1]));
    }

    [Fact]
    public void Who_loses_his_base_plays_on_and_a_friend_brings_him_back()
    {
        Match match = Start();
        World world = match.World;
        world.KeepEvents = true;
        Wait(match, 40);
        int alone = match.WorthOfWave(5), units = Of(match, 0).Count(i => world.Kind[i] != Mover.Fixed);
        int kept = match.Survival!.Groups.FindIndex(g => g.Against == 1);
        Give(match, 1, OrderKind.TakeSide, kept, type: 1);
        Wait(match, 1);
        Raze(match, 0);
        match.Step();
        Assert.Equal((1, 2), (match.Survival.Groups[0].Against, match.Survival.Taken[0])); // the plan of the other one stays
        Assert.True(match.IsDown(0));
        Assert.Equal(-1, match.Winner);
        Assert.False(match.Players[0].Out);
        Assert.Equal(units, Of(match, 0).Count(i => world.Kind[i] != Mover.Fixed));
        Assert.True(match.WorthOfWave(5) < alone);
        Assert.All(match.Survival!.Groups, g => Assert.Equal(1, g.Against));
        Assert.Contains(world.Events, e => e is { Kind: EventKind.PlayerDown, Unit: 0 });
        // He still leads what he has, and can say that he is ready.
        int mine = Of(match, 0).First(i => world.Kind[i] == Mover.Land), before = world.X[mine];
        Give(match, 0, OrderKind.Move, world.Map.Front(world.StartOf(1)), units: world.IdOf(mine));
        Wait(match, 100);
        Assert.NotEqual(before, world.X[mine]);

        int vehicle = world.Add(match.Own(1, Role.BaseVehicle), 1, world.Map.Front(world.StartOf(1)));
        Give(match, 1, OrderKind.GiveUnits, type: 0, units: world.IdOf(vehicle));
        Wait(match, 2);
        Assert.False(match.IsDown(0));
        Give(match, 0, OrderKind.GiveUnits, type: 1, units: world.IdOf(vehicle)); // nobody gives away his last
        Wait(match, 2);
        Assert.Equal(0, world.Player[vehicle]);
        Assert.True(match.Survival.Gave[1] > 0);
        Assert.Contains(world.Events, e => e is { Kind: EventKind.PlayerUp, Unit: 0 });
        Assert.Equal(-1, match.Winner);
    }

    [Fact]
    public void A_base_vehicle_of_the_other_union_becomes_one_of_his_own()
    {
        Match match = new(MatchSetup.SurviveTogether(3, "Storm Coast", BotLevel.Easy, null, null).With("france", "russia", "china"));
        World world = match.World;
        Wait(match, 5);
        int vehicle = world.Add(match.Own(1, Role.BaseVehicle), 1, world.Map.Front(world.StartOf(1)));
        world.Health[vehicle] /= 2;
        Give(match, 1, OrderKind.GiveUnits, type: 0, units: world.IdOf(vehicle));
        Wait(match, 2);
        int now = Of(match, 0).Single(i => world.TypeOf(i).Role == Role.BaseVehicle);
        Assert.Equal(match.Own(0, Role.BaseVehicle), world.Type[now]);
        Assert.InRange(world.Health[now], world.TypeOf(now).Health * 45, world.TypeOf(now).Health * 60);
        Assert.DoesNotContain(Of(match, 1), i => world.TypeOf(i).Role == Role.BaseVehicle);
    }

    [Fact]
    public void It_is_over_when_nobody_has_a_base()
    {
        Match match = Start(3);
        Wait(match, 40);
        Raze(match, 0);
        Raze(match, 1);
        Wait(match, 5);
        Assert.Equal(-1, match.Winner);
        Raze(match, 2);
        match.Step();
        Assert.Equal(1, match.Winner);
        Assert.True(match.IsOut(0));
    }

    [Fact]
    public void With_a_computer_as_a_friend_only_it_is_over_with_the_person_as_before()
    {
        Match match = new(MatchSetup.Survive(3, "Storm Coast", BotLevel.Easy, friend: BotLevel.Easy));
        Wait(match, 40);
        Assert.False(match.IsShared);
        Assert.All(Enumerable.Range(1, 40), w => Assert.Equal(WaveTrial.None, match.TrialOf(w)));
        Raze(match, 0);
        match.Step();
        Assert.Equal(1, match.Winner);
    }

    [Fact]
    public void Friends_give_money_but_no_more_than_they_have()
    {
        Match match = Start();
        Wait(match, 5);
        (int one, int two) = (match.Players[0].Money, match.Players[1].Money);
        Give(match, 0, OrderKind.GiveMoney, 500, type: 1);
        match.Step();
        Assert.InRange(match.Players[1].Money, two + 500, two + 520);
        Assert.InRange(match.Players[0].Money, one - 500, one - 480);
        Give(match, 0, OrderKind.GiveMoney, int.MaxValue, type: 1);
        Give(match, 0, OrderKind.GiveMoney, -400, type: 1);
        Give(match, 0, OrderKind.GiveMoney, 400, type: 2);  // the waves get nothing
        Give(match, 0, OrderKind.GiveMoney, 400, type: 0);
        match.Step();
        Assert.InRange(match.Players[0].Money, 0, 20);
        Assert.Equal(one, match.Survival!.Gave[0], 20.0);
    }

    [Fact]
    public void Units_go_over_to_a_friend_but_not_those_of_others_and_no_trucks()
    {
        Match match = Start();
        World world = match.World;
        Wait(match, 20);
        int[] mine = [.. Of(match, 0).Where(i => world.Kind[i] != Mover.Fixed)], his = [.. Of(match, 1)];
        int[] go = [.. mine.Where(match.CanBeGiven)];
        Assert.NotEmpty(go);
        Give(match, 0, OrderKind.GiveUnits, type: 1, units: [.. Of(match, 0).Select(world.IdOf)]);
        Give(match, 0, OrderKind.GiveUnits, type: 0, units: [.. his.Select(world.IdOf)]);
        Wait(match, 2);
        Assert.All(go, i => Assert.Equal(1, world.Player[i]));
        Assert.All(his, i => Assert.Equal(1, world.Player[i]));
        Assert.NotEmpty(Of(match, 0));
        Give(match, 1, OrderKind.Move, world.Map.Front(world.StartOf(0)), units: [.. go.Select(world.IdOf)]);
        Wait(match, 40);
        Assert.Contains(go, i => world.IsMoving(i));
    }

    [Fact]
    public void A_landing_cannot_be_called_to_dry_ground_and_its_long_break_is_not_paid_for()
    {
        Match match = Start(2);
        Survival waves = match.Survival!;
        waves.LandsAt = 7;
        To(match, 7);
        waves.Until = match.World.Tick + 260 * Second;
        match.Step();
        Assert.True(match.WaitsForWater); // a match begins at low water
        Assert.Equal(70 * 13, match.RewardForCalling);
        Give(match, 0, OrderKind.CallWave);
        Give(match, 1, OrderKind.CallWave);
        Wait(match, 40);
        Assert.False(waves.Fights);
        Assert.Equal(3, waves.Ready);
        Give(match, 0, OrderKind.TakeSide, 0, type: 7);
        match.Step();
        waves.Until = match.World.Tick + 1;
        Wait(match, 10);
        Assert.True(waves.Fights);
        Give(match, 1, OrderKind.TakeSide, 0, type: 7); // too late
        match.Step();
        Assert.Equal(1, waves.Taken[0]);
    }

    [Fact]
    public void A_raid_goes_for_whoever_has_the_fewest_guns()
    {
        Match match = Start(3);
        World world = match.World;
        Wait(match, 5);
        int gun = match.Own(0, Role.Flak);
        Assert.True(world.Types[gun].Prefers[(int)Armour.Air] > 0);
        foreach (int p in (ReadOnlySpan<int>)[0, 2]) for (int n = 0; n < 6; n++) world.Add(match.Own(p, Role.Flak), (byte)p, world.Map.Front(world.StartOf(p)));
        To(match, 12);
        Assert.Equal(1, match.Survival!.Focus);
        Assert.Equal(1, match.FocusOf(22));
    }

    [Fact]
    public void After_the_goal_it_ends_when_all_persons_want_that()
    {
        Match match = Start();
        Wait(match, 20);
        match.Survival!.Survived = Survival.Goal;
        Give(match, 0, OrderKind.EndSurvival);
        match.Step();
        Assert.Equal((-1, 1), (match.Winner, match.Survival.Stops));
        Give(match, 1, OrderKind.EndSurvival);
        match.Step();
        Assert.Equal(0, match.Winner);
    }

    [Fact]
    public void A_computer_brings_a_fallen_person_back()
    {
        Match match = Start(1, computers: BotLevel.Hard);
        World world = match.World;
        Wait(match, 3000);
        for (int n = 0; n < 4; n++) match.Players[1].Money += 5000;
        Raze(match, 0);
        match.Step();
        Assert.True(match.IsDown(0));
        for (int n = 0; n < 9000 && match.IsDown(0); n++) { match.Step(); Prop(match); match.Survival!.Coming.Clear(); }
        Assert.False(match.IsDown(0));
        Assert.Contains(Of(match, 0), i => world.TypeOf(i).Role == Role.BaseVehicle);
    }

    [Fact]
    public void Nobody_hides_from_the_waves_by_folding_up_his_base()
    {
        Match match = new(MatchSetup.Survive(5, "Storm Coast", BotLevel.Medium));
        World world = match.World;
        Wait(match, 5);
        world.Add(match.Own(0, Role.BaseVehicle), 0, world.Map.Front(world.StartOf(0)));
        foreach (int i in Of(match, 0).Where(i => world.Kind[i] == Mover.Fixed).ToArray()) world.Remove(i, EventKind.Destroyed);
        match.Survival!.Groups.Clear();
        match.Survival.Until = world.Tick + 60;
        while (!match.Survival.Fights) match.Step();
        Assert.NotEmpty(match.Survival.Groups);
        long nearest = long.MaxValue;
        for (int n = 0; n < 3600 && match.Winner < 0; n++)
        {
            match.Step();
            if (Of(match, 0).FirstOrDefault(i => world.TypeOf(i).Role == Role.BaseVehicle, -1) is >= 0 and var vehicle) foreach (int i in Of(match, 1)) nearest = Math.Min(nearest, world.DistanceBetween(i, vehicle));
        }
        Assert.True(nearest < 60_000L * 60_000, "nobody has found it");
    }
}

/// <summary>The same, for tests that play many waves.</summary>
public class SharedTrialTests
{
    private const int Second = Tide.TicksPerSecond;

    [Theory]
    [InlineData(1), InlineData(2)]
    public void Trials_are_known_two_waves_before_and_come_as_they_were_told(int seed)
    {
        Match match = Start(2, (ulong)seed, giants: true);
        Survival waves = match.Survival!;
        waves.Until = 30 * Second;
        var told = new Dictionary<int, WaveTrial>();
        var came = new Dictionary<int, WaveTrial>();
        while (waves.Survived < 20)
        {
            match.Step();
            Prop(match);
            if (!waves.Fights && waves.Groups.Count > 0 && !told.ContainsKey(waves.Wave + Survival.Ahead)) told[waves.Wave + Survival.Ahead] = match.TrialOf(waves.Wave + Survival.Ahead);
            if (!waves.Fights) continue;
            if (came.TryAdd(waves.Wave, match.TrialOf(waves.Wave)))
            {
                long all = waves.Groups.Sum(g => (long)Price(match, g)), focus = waves.Groups.Where(g => g.Against == waves.Focus).Sum(g => (long)Price(match, g));
                switch (came[waves.Wave])
                {
                    case WaveTrial.Landing:
                        Assert.All(waves.Groups, g => Assert.Equal(WaveKind.Sea, g.Kind));
                        Assert.True(waves.Groups.Count >= 4);
                        break;
                    case WaveTrial.Fist: Assert.True(focus * 10 > all * 6, $"{focus} of {all}"); break;
                    case WaveTrial.Raid: Assert.True(waves.Groups.Single(g => g.Kind == WaveKind.Air).Against == waves.Focus); break;
                    case WaveTrial.Giant: Assert.Contains(waves.Coming, c => match.World.Types[c.Type].IsGiant); break;
                }
            }
            // Nobody defends here: what has fought for a while is beaten.
            if (match.World.Tick % 200 == 0) { foreach (int i in Of(match, 2).ToArray()) match.World.Remove(i, EventKind.Destroyed); if (match.World.Tick % 1200 == 0) waves.Coming.Clear(); }
        }
        Assert.All(told.Where(t => came.ContainsKey(t.Key)), t => Assert.Equal(t.Value, came[t.Key]));
        Assert.InRange(came.Count(c => c.Value == WaveTrial.Landing), 1, 2);
        Assert.Equal(2, came.Count(c => c.Value == WaveTrial.Fist));
        Assert.Equal((WaveTrial.Raid, WaveTrial.Giant, WaveTrial.Giant), (came[12], came[15], came[20]));
    }

    [Fact]
    public void It_is_saved_and_played_again_as_it_was()
    {
        MatchState state = MatchState.Begin(Start(3, giants: true));
        Match match = state.Match;
        for (byte p = 0; p < 3; p++) match.StandIn(p, BotLevel.Hard);
        match.Survival!.Until = 1200;
        for (int n = 0; n < 5400; n++)
        {
            if (n == 2000) Raze(match, 1);
            if (n == 5000) Give(match, 0, OrderKind.TakeSide, 0, 1, match.Survival!.Wave);
            match.Step();
            match.World.Events.Clear();
        }
        Assert.True(match.Survival!.Survived > 0);
        Match again = MatchState.Load(state.Save()).Match;
        Assert.Null(MatchState.Difference(match, again));
        for (int n = 0; n < 1200; n++) { match.Step(); again.Step(); match.World.Events.Clear(); again.World.Events.Clear(); }
        Assert.Equal(match.Fingerprint(), again.Fingerprint());
    }
}
