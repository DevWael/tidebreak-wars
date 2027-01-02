using System.Reflection;
using TidebreakWars.Rules;
using Xunit;

namespace TidebreakWars.Rules.Tests;

/// <summary>What Hard and Admiral think of besides the rest: docs/clever.md.</summary>
public class ThoughtTests
{
    private static Builder Of(BotLevel level) => new Match(MatchSetup.Bases(5, level) with { Map = Map.PracticeBases }).BuilderOf(0)!;

    [Fact]
    public void Only_Hard_and_Admiral_think_more_and_never_in_a_mission()
    {
        Assert.Equal(Thought.Shares, Of(BotLevel.Easy).Thoughts);
        Assert.Equal(Thought.Ends | Thought.Shares | Thought.Fronts, Of(BotLevel.Medium).Thoughts);
        Assert.Equal(Thought.All, Of(BotLevel.Hard).Thoughts);
        Assert.Equal(Thought.All, Of(BotLevel.Admiral).Thoughts);
        foreach (MissionPlan plan in MissionPlan.All)
        {
            var match = new Match(plan.Setup(BotLevel.Admiral));
            for (int p = 0; p < match.Players.Length; p++) if (match.BuilderOf(p) is { } builder) Assert.Equal(Thought.None, builder.Thoughts);
        }
    }

    /// <summary>With the thought a unit that shoots aircraft is worth more against aircraft, and less against somebody who comes on foot.</summary>
    [Theory]
    [InlineData("storm-glider", true)]
    [InlineData("conscripts", false)]
    public void What_stands_before_its_door_counts_for_more(string foes, bool better)
    {
        int with = AntiAir(foes, Thought.All), without = AntiAir(foes, Thought.None);
        Assert.True(better ? with > without : with < without, $"{with} with it and {without} without");
    }

    /// <summary>What hits several at once is worth more against many. Before, only its defences were judged like that, and the Furnace was never built.</summary>
    [Fact]
    public void A_blast_counts_for_more_against_a_crowd()
    {
        int with = Furnace(Thought.All), without = Furnace(Thought.All & ~Thought.Blasts);
        Assert.True(with > without, $"{with} with it and {without} without");

        static int Furnace(Thought thoughts)
        {
            var match = new Match(MatchSetup.Bases(5, BotLevel.Admiral).With("russia", "germany") with { Map = Map.PracticeBases, MapKnown = true });
            World world = match.World;
            Builder builder = match.BuilderOf(0)!;
            Set(builder, "_thoughts", thoughts);
            Put(world, world.Types.Find("riflemen"), 1, world.Map.Home(0, Mover.Land), 40);
            for (int t = 0; t < 2 * Tide.TicksPerSecond; t++) match.Step();
            return builder.WorthNow(world.Types[world.Types.Find("furnace")]) * 100 / builder.WorthNow(world.Types[world.Types.Find("halberd")]);
        }
    }

    /// <summary>What a Lightkeeper is worth to it for each 100 that a Halberd is, after it has seen an army of one kind.</summary>
    private static int AntiAir(string foes, Thought thoughts)
    {
        var match = new Match(MatchSetup.Bases(5, BotLevel.Admiral).With("germany", "russia") with { Map = Map.PracticeBases, MapKnown = true });
        World world = match.World;
        Builder builder = match.BuilderOf(0)!;
        typeof(Builder).GetField("_thoughts", BindingFlags.NonPublic | BindingFlags.Instance)!.SetValue(builder, thoughts);
        int home = world.Map.Home(0, Mover.Land), foe = world.Types.Find(foes);
        for (int n = 0, put = 0; put < 12_000 / world.Types[foe].Cost && n < 4000; n++)
        {
            int at = home + (n % 12 - 6) * 3 - (n / 12 + 8) * 3 * world.Map.Width; // where the base sees them
            if (world.Map.Has(at) && world.CanPlace(foe, at)) { world.Add(foe, 1, at); put++; }
        }
        for (int t = 0; t < 2 * Tide.TicksPerSecond; t++) match.Step();
        Assert.Contains(Enumerable.Range(0, world.Count), i => world.Type[i] == foe && world.Views[0].HasMet(i));
        return builder.WorthNow(world.Types[world.Types.Find("lightkeeper")]) * 100 / builder.WorthNow(world.Types[world.Types.Find("halberd")]);
    }

    /// <summary>A few tanks before the enemy's door meet many. Whoever takes the hurt ones home takes these home too, and Russia never turns round.</summary>
    [Theory]
    [InlineData("germany", true, true)]
    [InlineData("germany", false, false)]
    [InlineData("russia", true, false)]
    public void A_losing_group_turns_round_when_its_commander_is_a_careful_one(string country, bool thinks, bool turns)
    {
        var match = new Match(MatchSetup.Bases(5, BotLevel.Admiral).With(country, country == "russia" ? "germany" : "russia") with { Map = Map.PracticeBases, MapKnown = true });
        World world = match.World;
        Builder builder = match.BuilderOf(0)!;
        Set(builder, "_thoughts", thinks ? Thought.All : Thought.None);
        int there = world.Map.Home(1, Mover.Land), tank = world.Types.Find("halberd");
        List<int> few = Put(world, tank, 0, there, 3), many = Put(world, tank, 1, there, 14);
        for (int t = 0; t < Tide.TicksPerSecond / 2; t++) match.Step();
        Array roles = (Array)typeof(Builder).GetField("_role", BindingFlags.NonPublic | BindingFlags.Instance)!.GetValue(builder)!;
        for (int t = 0; t < 6 * Tide.TicksPerSecond && builder.Turned == 0; t++)
        {
            foreach (int i in few) if (world.Alive[i] && builder.Turned == 0) roles.SetValue(Enum.Parse(roles.GetType().GetElementType()!, "Attacker"), i);
            match.Step();
        }
        Assert.Equal(turns, builder.Turned > 0);
    }

    /// <summary>With money without end airships over its base bring many batteries, and none of them waits long for its ground.</summary>
    [Fact]
    public void Airships_are_answered()
    {
        // Eight matches together: in a single one it is 3 to 7 batteries, by the dice.
        int with = 0, without = 0;
        for (ulong seed = 3; seed < 11; seed++) { with += Batteries(Thought.All, seed); without += Batteries(Thought.Believes, seed); }
        Assert.True(with >= 32 && with >= without * 2, $"{with} batteries with it and {without} without");
    }

    /// <summary>On a large coast nothing that is finished waits long for its ground, with ordinary money too.</summary>
    [Fact]
    public void Finished_buildings_do_not_wait_for_each_other()
    {
        int with = Waits(Thought.All), without = Waits(Thought.All & ~Thought.Places);
        Assert.True(with * 2 < without, $"{with} seconds with it and {without} without");
    }

    /// <summary>Seconds that finished buildings waited for their ground in eight matches of up to twelve minutes, all together. An extractor waits for a vent, and that is something else.</summary>
    private static int Waits(Thought thoughts)
    {
        int waited = 0;
        for (ulong seed = 5; seed < 13; seed++)
        {
            var match = new Match(MatchSetup.Bases(seed, BotLevel.Admiral).With("germany", "russia") with { Map = "Storm Coast", Sea = SeaSpeed.Slow });
            for (int p = 0; p < 2; p++) if (match.BuilderOf(p) is { } builder) Set(builder, "_thoughts", thoughts);
            while (match.World.Tick < 12 * 60 * Tide.TicksPerSecond && match.Winner < 0)
            {
                match.Step();
                if (match.World.Tick % Tide.TicksPerSecond == 0) waited += match.Players.Sum(p => p.Queue.Count(j => j.Ready && !match.World.Types[j.Type].OnVent));
            }
        }
        return waited;
    }

    /// <summary>All extractors but the first two fall after 20 seconds. Whoever thinks does not put the next one there at once.</summary>
    [Fact]
    public void A_place_where_an_extractor_just_fell_is_left_alone()
    {
        int with = Wasted(Thought.All), without = Wasted(Thought.All & ~Thought.Shuns);
        Assert.True(with == 0 && without >= 3, $"{with} at once in the same place with it and {without} without");
    }

    /// <summary>How many it began less than two minutes after one had fallen in the same place.</summary>
    private static int Wasted(Thought thoughts)
    {
        var match = new Match(MatchSetup.Bases(5, BotLevel.Admiral).With("germany", "russia") with { Map = "Storm Coast", Sea = SeaSpeed.Slow });
        World world = match.World;
        int me = Enumerable.Range(0, match.Players.Length).First(p => match.BuilderOf(p) != null), wasted = 0;
        Set(match.BuilderOf(me)!, "_thoughts", thoughts);
        Dictionary<int, int> since = [], fell = [];
        while (world.Tick < 12 * 60 * Tide.TicksPerSecond && match.Winner < 0)
        {
            match.Step();
            int[] own = [.. match.Extractors.Where(i => i >= 0 && world.Alive[i] && world.Player[i] == me)];
            foreach (int gone in since.Keys.Except(own).ToArray()) since.Remove(gone);
            foreach (int i in own) if (since.TryAdd(i, world.Tick) && fell.TryGetValue(world.CellOf(i), out int before) && world.Tick - before < 110 * Tide.TicksPerSecond) wasted++;
            foreach (int i in own.OrderBy(i => since[i]).Skip(2)) if (world.Tick - since[i] == 20 * Tide.TicksPerSecond) { fell[world.CellOf(i)] = world.Tick; world.Harm(i, int.MaxValue); }
        }
        return wasted;
    }

    /// <summary>Whoever has clearly won and waits for dry ground sends his hovercraft over the water.</summary>
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void The_one_who_has_won_comes_over_the_water(bool thinks)
    {
        var match = new Match(MatchSetup.Bases(5, BotLevel.Admiral).With("russia", "germany") with { Map = "Storm Coast", Sea = SeaSpeed.Slow, MapKnown = true });
        World world = match.World;
        int me = Enumerable.Range(0, match.Players.Length).First(p => match.BuilderOf(p) != null);
        Builder builder = match.BuilderOf(me)!;
        Set(builder, "_thoughts", thinks ? Thought.All : Thought.All & ~Thought.Waves);
        while (match.Winner < 0 && (world.Tick < 10 * 60 * Tide.TicksPerSecond || world.Map.Clock.Phase(world.Tick) != TidePhase.Flood)) { Mend(world, me); match.Step(); }
        Assert.True(match.Winner < 0);
        Put(world, world.Types.Find("mule"), (byte)me, world.Map.Home(world.StartOf(me), Mover.Land), 40);
        int[] wings = (int[])typeof(Builder).GetField("_wing", BindingFlags.NonPublic | BindingFlags.Instance)!.GetValue(builder)!;
        int most = 0;
        for (int t = 0; t < 20 * Tide.TicksPerSecond && match.Winner < 0; t++)
        {
            Set(builder, "_endsUntil", world.Tick + 60 * Tide.TicksPerSecond);
            Mend(world, me);
            match.Step();
            most = Math.Max(most, Enumerable.Range(0, world.Count).Count(i => world.Alive[i] && world.Player[i] == me && wings[i] == 8));
        }
        Assert.True(thinks ? most >= 20 : most == 0, $"{most} went over the water");
    }

    /// <summary>On a large coast one gun used to be all, and always the cheapest: nine others were hardly ever seen there.</summary>
    [Fact]
    public void On_a_large_coast_it_builds_different_guns()
    {
        int with = Guns(Thought.All), without = Guns(Thought.All & ~Thought.Varies);
        Assert.True(with > without, $"{with} types with it and {without} without");
    }

    /// <summary>The other one does nothing. So that the match does not end too early his buildings stay whole.</summary>
    private static void Mend(World world, int me)
    {
        for (int i = 0; i < world.Count; i++) if (world.Alive[i] && world.Player[i] != me && world.TypeOf(i).IsBuilding) world.Health[i] = world.TypeOf(i).Health * 100;
    }

    /// <summary>What flies only once goes for the dearest thing that it can destroy, and only as many as that takes.</summary>
    [Fact]
    public void Hornets_wait_for_something_dear()
    {
        var match = new Match(MatchSetup.Bases(5, BotLevel.Admiral).With("russia", "germany") with { Map = Map.PracticeBases, MapKnown = true });
        World world = match.World;
        int me = Enumerable.Range(0, match.Players.Length).First(p => match.BuilderOf(p) != null), home = world.Map.Home(world.StartOf(me), Mover.Land);
        while (world.Tick < 5 * Tide.TicksPerSecond) match.Step();
        List<int> hornets = Put(world, world.Types.Find("hornets"), (byte)me, home, 8);
        int there = world.Map.Home(world.StartOf(1 - me), Mover.Land), far = (home / world.Map.Width + (there / world.Map.Width - home / world.Map.Width) / 2) * world.Map.Width + home % world.Map.Width + (there % world.Map.Width - home % world.Map.Width) / 2;
        Put(world, world.Types.Find("sparrow"), (byte)me, far, 1); // it sees them, and the hornets do not
        int cheap = Put(world, world.Types.Find("riflemen"), (byte)(1 - me), far, 1)[0], dear = Put(world, world.Types.Find("panther"), (byte)(1 - me), far, 1)[0];
        for (int i = 0; i < 2; i++) world.Stances[i == 0 ? cheap : dear] = Stance.HoldFire;
        int seen = match.Log.Count;
        for (int t = 0; t < 6 * Tide.TicksPerSecond && !match.Log.Skip(seen).Any(l => l.Command.Kind == OrderKind.Attack && l.Command.Units.Any(u => hornets.Any(h => world.IdOf(h) == u))); t++) match.Step();
        Command[] sent = [.. match.Log.Skip(seen).Select(l => l.Command).Where(c => c.Kind == OrderKind.Attack && c.Units.Any(u => hornets.Any(h => world.IdOf(h) == u)))];
        Assert.NotEmpty(sent);
        Assert.All(sent, c => Assert.Equal(world.IdOf(dear), c.Target));
        Assert.InRange(sent[0].Units.Length, 1, 7);
    }

    /// <summary>The second gun took the place of the dome, and hardly anybody built one on a large coast any more.</summary>
    [Fact]
    public void A_dome_has_its_place_beside_two_guns()
    {
        int with = 0, without = 0;
        Parallel.For(0, 8, new ParallelOptions { MaxDegreeOfParallelism = 4 }, n =>
        {
            bool had = HasDome((ulong)(n / 2 + 1), n % 2 == 0 ? Thought.All : Thought.All & ~Thought.Domes);
            if (had && n % 2 == 0) Interlocked.Increment(ref with); else if (had) Interlocked.Increment(ref without);
        });
        Assert.True(with > without, $"{with} of 4 matches with a dome, {without} without the thought");

        static bool HasDome(ulong seed, Thought thoughts)
        {
            var match = new Match(MatchSetup.Teams(seed, "Great Delta", "1v1", BotLevel.Admiral).With("germany", "russia") with { Sea = SeaSpeed.Slow });
            World world = match.World;
            for (int p = 0; p < 2; p++) Set(match.BuilderOf(p)!, "_thoughts", thoughts);
            while (world.Tick < 18 * 60 * Tide.TicksPerSecond && match.Winner < 0)
            {
                match.Step();
                if (world.Tick % 100 == 0 && Enumerable.Range(0, world.Count).Any(i => world.Alive[i] && world.TypeOf(i) is { Dome: > 0, IsBuilding: true })) return true;
            }
            return false;
        }
    }

    /// <summary>Different defences against the ground that one computer ever had, all matches added up.</summary>
    private static int Guns(Thought thoughts)
    {
        int types = 0;
        foreach (string country in new[] { "russia", "egypt", "iran", "germany" })
        {
            var match = new Match(MatchSetup.Bases(6, BotLevel.Admiral).With(country, country == "germany" ? "russia" : "germany") with { Map = "Storm Coast", Sea = SeaSpeed.Slow });
            World world = match.World;
            int me = Enumerable.Range(0, match.Players.Length).First(p => match.BuilderOf(p) != null);
            Set(match.BuilderOf(me)!, "_thoughts", thoughts);
            var had = new HashSet<int>();
            while (world.Tick < 14 * 60 * Tide.TicksPerSecond && match.Winner < 0)
            {
                Mend(world, me);
                match.Step();
                if (world.Tick % 100 == 0) for (int i = 0; i < world.Count; i++) if (world.Alive[i] && world.Player[i] == me && world.TypeOf(i) is { Tab: Tab.Defences, Role: Role.Turret or Role.Defence, OnWater: false }) had.Add(world.Type[i]);
            }
            types += had.Count;
        }
        return types;
    }

    private static int Batteries(Thought thoughts, ulong seed)
    {
        var match = new Match(MatchSetup.Bases(seed, BotLevel.Admiral).With("germany", "russia") with { Map = Map.PracticeBases, MapKnown = true, UnlimitedMoney = true });
        World world = match.World;
        Set(match.BuilderOf(0)!, "_thoughts", thoughts);
        while (world.Tick < 150 * Tide.TicksPerSecond) match.Step();
        // They hang there and are seen, but drop nothing: else the base falls before it can show what it would have built.
        List<int> airships = Put(world, world.Types.Find("zeppelin"), 1, world.Map.Home(0, Mover.Land), 5);
        int battery = world.Types.Find("skyguard"), most = 0;
        for (int t = 0; t < 70 * Tide.TicksPerSecond && match.Winner < 0; t++) { foreach (int i in airships) (world.Stances[i], world.Order[i], world.Aim[i]) = (Stance.HoldFire, OrderKind.None, -1); match.Step(); if (t % 20 == 0) most = Math.Max(most, Enumerable.Range(0, world.Count).Count(i => world.Alive[i] && world.Type[i] == battery && world.Player[i] == 0)); }
        return most;
    }

    private static void Set(Builder builder, string field, object value) => typeof(Builder).GetField(field, BindingFlags.NonPublic | BindingFlags.Instance)!.SetValue(builder, value);

    private static List<int> Put(World world, int type, byte player, int near, int count)
    {
        var put = new List<int>();
        for (int n = 0; put.Count < count && n < 40_000; n++)
        {
            int at = near + (n % 40 - 20) * 3 + (n / 40 % 2 == 0 ? 1 : -1) * (n / 80 + 1) * 3 * world.Map.Width;
            if (at >= 0 && world.Map.Has(at) && world.CanPlace(type, at)) put.Add(world.Add(type, player, at));
        }
        Assert.Equal(count, put.Count);
        return put;
    }
}
