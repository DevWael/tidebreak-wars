using System.Reflection;
using TidebreakWars.Rules;
using TidebreakWars.Saves;
using Xunit;

namespace TidebreakWars.Rules.Tests;

/// <summary>A match that is saved and loaded goes on as if nothing had happened, and nobody can forget a field.</summary>
public class StateTests
{
    // ---- No field is forgotten ----

    /// <summary>If this fails, its message names a field of yours that a save would lose. See docs/saves.md, "A new field".</summary>
    /// <summary>Several processors take a save, and it is put together when the match goes on already. It has to be the one that a single thread writes while all stands still.</summary>
    [Theory]
    [InlineData("Wadden Sea", "1v1", false)]
    [InlineData("Great Delta", "2v2", false)]
    [InlineData("Storm Coast", "1v1v1", true)]
    public void A_save_is_one_moment_while_the_match_goes_on(string map, string teams, bool withoutOrders)
    {
        MatchState state = MatchState.Begin(new Match(MatchSetup.Teams(11, map, teams) with { UnlimitedMoney = true }));
        state.MakeReady();
        for (int t = 1; t <= 3600; t++)
        {
            state.Match.Step();
            state.Match.World.Events.Clear();
            if (t % 600 != 7 && t != 3600) continue;
            byte[] then = state.SaveInTurn(!withoutOrders);
            using MatchState.Held held = state.Hold(!withoutOrders);
            for (int n = 0; n < 25; n++) { state.Match.Step(); state.Match.World.Events.Clear(); }
            byte[] taken = held.ToArray();
            Assert.True(then.AsSpan().SequenceEqual(taken), $"tick {t}: {then.Length} and {taken.Length} bytes, the first other one at {then.AsSpan().CommonPrefixLength(taken)}");
        }
        Assert.True(state.Match.Log.Count > 128, "too few orders to write them later");
        Assert.Null(MatchState.Difference(state.Match, MatchState.Load(state.Save()).Match));
    }

    [Fact]
    public void Every_field_of_a_match_can_be_saved()
    {
        Layout.Entry[] all = Layout.Of(typeof(Match));
        foreach (Type type in new[] { typeof(Match), typeof(World), typeof(Map), typeof(TeamView), typeof(Vision), typeof(PathFinder), typeof(Bot), typeof(Builder), typeof(PowerMind), typeof(PlayerState), typeof(Strike) })
            Assert.Contains(all, e => e.Owner == type.Name);
        Assert.All(LeftOut.Fields, left => Assert.True(all.Contains(new(left.Key.Owner.Name, left.Key.Field, left.Value)), $"LeftOut.cs names {left.Key.Owner.Name}.{left.Key.Field}, and there is no such field"));
    }

    [Fact]
    public void Nothing_of_a_match_lies_outside_of_it()
    {
        Assert.Equal([], Layout.Loose());
        // A read-only list can still be filled. So all of them are compared before and after a match.
        Dictionary<string, ulong> before = Layout.Shared();
        foreach (MatchMode mode in Enum.GetValues<MatchMode>()) Play(MatchSetup.Duel(6, BotLevel.Admiral, BotLevel.Hard).With("usa", "russia") with { Mode = mode }, 3000);
        Assert.Equal(before, Layout.Shared());
        Assert.Contains("Catalogue.Standard", before.Keys);
        Assert.Equal([], before.Where(b => b.Value == 0).Select(b => b.Key).Except(["MapFile._options"]));
    }

    /// <summary>Changes every field of a real match, one after the other, and looks whether the comparison names it and the save brings it back.</summary>
    [Theory]
    [InlineData(MatchMode.Bases)]
    [InlineData(MatchMode.Vents)]
    public void A_change_in_any_field_is_saved_and_noticed(MatchMode mode)
    {
        (Match match, MatchState state) = Play(MatchSetup.Duel(11, BotLevel.Hard, BotLevel.Medium) with { Mode = mode, Map = mode == MatchMode.Bases ? Map.PracticeBases : Map.Practice }, 3000);
        Match other = MatchState.Load(state.Save()).Match;
        Assert.Null(MatchState.Difference(match, other));
        int changed = 0;
        var there = Objects(match);
        var here = Objects(other);
        Assert.Equal(there.Count, here.Count);
        var before = new List<string>();
        for (int n = 0; n < there.Count; n++)
        {
            Assert.Same(there[n].GetType(), here[n].GetType());
            foreach (FieldInfo field in Fields.Of(there[n].GetType()))
            {
                if (LeftOut.Fields.ContainsKey((field.DeclaringType!, Fields.NameOf(field))) || Other(field.GetValue(here[n])) is not { } fresh) continue;
                string name = $"{there[n].GetType().Name}.{Fields.NameOf(field)}";
                if (before.Count(b => b == name) >= 2) continue; // two of each kind are enough
                before.Add(name);
                object? old = field.GetValue(here[n]);
                field.SetValue(here[n], fresh);
                string? way = MatchState.Difference(match, other);
                field.SetValue(here[n], old);
                // What a search has done is told by its number. Another number means another search.
                Assert.True(way != null && (way.Contains(Fields.NameOf(field)) || there[n] is PathFinder), $"{name} was changed, and the comparison says '{way}'");
                changed++;
            }
        }
        Assert.InRange(changed, 150, 100_000);
        Assert.Null(MatchState.Difference(match, other));
    }

    /// <summary>Who came back while smoke lay there saw through it: the heights of the new match, from which every loaded one is made, were still known.</summary>
    [Fact]
    public void Nothing_that_the_new_match_knew_already_is_known_after_loading()
    {
        (_, MatchState state) = Play(MatchSetup.Duel(11, BotLevel.Hard, BotLevel.Medium) with { Mode = MatchMode.Bases, Map = Map.PracticeBases }, 600);
        Match loaded = MatchState.Load(state.Save()).Match;
        int looked = 0;
        foreach (object thing in Objects(loaded))
            foreach (FieldInfo field in Fields.Of(thing.GetType()))
            {
                if (field.FieldType != typeof(bool) || !LeftOut.Fields.ContainsKey((field.DeclaringType!, Fields.NameOf(field)))) continue;
                looked++;
                Assert.False((bool)field.GetValue(thing)!, $"{thing.GetType().Name}.{Fields.NameOf(field)}");
            }
        Assert.InRange(looked, 4, 1000);
    }

    /// <summary>Another value of the same type, for a number, a yes or no, or a list of numbers.</summary>
    private static object? Other(object? value) => value switch
    {
        bool yes => !yes, int number => number ^ 0x55, byte small => (byte)(small ^ 1), long large => large ^ 0x55, ulong bits => bits ^ 0x55,
        Enum choice => Enum.ToObject(choice.GetType(), (Convert.ToInt64(choice) ^ 1) & 0xFF),
        int[] { Length: > 0 } list => Changed(list, n => n ^ 0x55), bool[] { Length: > 0 } list => Changed(list, b => !b), byte[] { Length: > 0 } list => Changed(list, b => (byte)(b ^ 1)),
        long[] { Length: > 0 } list => Changed(list, n => n ^ 0x55), ulong[] { Length: > 0 } list => Changed(list, n => n ^ 0x55), _ => null,
    };

    private static T[] Changed<T>(T[] list, Func<T, T> change)
    {
        T[] copy = [.. list];
        copy[^1] = change(copy[^1]);
        return copy;
    }

    /// <summary>All objects of our own types in a match, in the order in which they are found. The tables that all matches share are not among them.</summary>
    private static List<object> Objects(object root)
    {
        var found = new List<object>();
        var seen = new HashSet<object>(ReferenceEqualityComparer.Instance);
        var match = (Match)root;
        foreach (object table in new object[] { match.World.Types, match.World.Map.Plan, match.Setup }) seen.Add(table);
        Look(root);
        return found;

        void Look(object? thing)
        {
            if (thing is null or string or UnitType or Power or Country || thing.GetType().IsPrimitive || thing.GetType().IsEnum || !thing.GetType().IsValueType && !seen.Add(thing)) return;
            Type type = thing.GetType();
            if (thing is Array numbers && Fields.IsPlain(type.GetElementType()!)) return;
            if (thing is System.Collections.IEnumerable row && !Form.IsOurs(type)) { int left = 40; foreach (object? item in row) if (left-- > 0) Look(item); else break; return; }
            if (!Form.IsOurs(type)) return;
            if (type.IsClass && !Fields.IsValueRecord(type)) found.Add(thing);
            foreach (FieldInfo field in Fields.Of(type)) if (!LeftOut.Fields.ContainsKey((field.DeclaringType!, Fields.NameOf(field)))) Look(field.GetValue(thing));
        }
    }

    // ---- It goes on in the same way ----

    internal static (Match, MatchState) Play(MatchSetup setup, int ticks)
    {
        var match = new Match(setup);
        MatchState state = MatchState.Begin(match);
        for (int t = 0; t < ticks; t++) match.Step();
        return (match, state);
    }

    internal static void Same(Match one, Match other, string when)
    {
        Assert.True(one.Fingerprint() == other.Fingerprint(), $"Two fingerprints {when}: {MatchState.Difference(one, other)}");
        Assert.True(MatchState.Difference(one, other) is not { } way, $"A difference {when}: {MatchState.Difference(one, other)}");
    }

    /// <summary>The moments in which most is under way, each found in a match and then saved.</summary>
    [Fact]
    public void Every_kind_of_moment_can_be_saved()
    {
        PlayerSetup[] players = [new(0, BotLevel.Hard, Country: "usa"), new(1, BotLevel.Hard, Country: "russia"), new(0, BotLevel.Medium, Country: "egypt"), new(1, BotLevel.Admiral, Country: "china")];
        var match = new Match(new MatchSetup(5, [.. players.Select(p => Country.Find(p.Country) == null ? p with { Country = null } : p)], StartMoney: 30_000, Map: Map.WaddenSea, Mode: MatchMode.Bases, UnlimitedMoney: true));
        MatchState state = MatchState.Begin(match);
        match.World.KeepEvents = true;
        At<World, int[]> work = Fields.At<World, int[]>("_work");
        World world = match.World;
        var moments = new Dictionary<string, Func<bool>>
        {
            ["shots in the air"] = () => world.Shots.Count > 3,
            ["buildings and units in the queue"] = () => match.Players.Count(p => p.Queue.Count > 1) > 1,
            ["a long search for a way"] = () => Fields.At<World, (int Unit, int Goal)[]>("_searching")(ref world).Any(s => s.Unit >= 0),
            ["units that wait for the sea"] = () => Enumerable.Range(0, world.Count).Any(i => world.Alive[i] && world.WaitsForTide(i)),
            ["aircraft in the air"] = () => Enumerable.Range(0, world.Count).Any(i => world.Alive[i] && world.Kind[i] == Mover.Air),
            ["a slot that is used again"] = () => world.Generation.Any(g => g > 0),
            ["wrecks"] = () => match.Wrecks.Count > 0,
        };
        var copies = new List<(string What, int From, Match Match)>();
        for (int t = 0; t < 14 * 1200 && match.Winner < 0 && (moments.Count > 0 || copies.Count > 0); t++)
        {
            foreach (string what in moments.Keys.ToArray())
                if (moments[what]()) { moments.Remove(what); copies.Add((what, t, MatchState.Load(state.Save()).Match)); }
            world.Events.Clear();
            match.Step();
            foreach (var copy in copies.ToArray())
            {
                copy.Match.World.Events.Clear();
                copy.Match.Step();
                if (t - copy.From < 1200) continue;
                Same(match, copy.Match, $"a minute after {copy.What}");
                copies.Remove(copy);
            }
        }
        foreach (var copy in copies) Same(match, copy.Match, $"after {copy.What}");
        Assert.True(moments.Count == 0, $"never seen: {string.Join(", ", moments.Keys)}");
    }

    /// <summary>
    /// A search over all cells of a large map fills a table with the distances to its goal. While it is under way they are a
    /// part of the match. When it is over the next one fills the table anew: then they are neither saved nor compared.
    /// </summary>
    [Fact]
    public void The_distances_of_a_search_count_only_while_it_goes_on()
    {
        Match Fresh() => new(new MatchSetup(5, [new(0), new(1)], Map: "Great Delta", Mode: MatchMode.Bases));
        (Match one, Match other) = (Fresh(), Fresh());
        MatchState state = MatchState.Begin(one);
        MatchState.Begin(other);
        PathFinder[] finders = [Search(one), Search(other)];
        PathFinder first = finders[0], second = finders[1];
        var distances = Fields.At<PathFinder, (int Left, int Last, int Slow)[]>("_field");
        var path = new List<PathFinder.Stop>();
        foreach (PathFinder finder in finders) Assert.Null(finder.Go(50, path));
        Assert.Null(MatchState.Difference(one, other));
        int under = state.Save().Length;
        int part = Array.FindIndex(distances(ref second), d => d.Left < int.MaxValue);
        distances(ref second)[part].Left++;
        Assert.Contains("_field", MatchState.Difference(one, other));
        distances(ref second)[part].Left--;
        // Between the distances lie bytes that belong to no number. What is in them is left from other work, and it is no difference.
        Span<byte> bytes = Plain.Bytes(distances(ref second).AsSpan());
        Assert.Equal(16, bytes.Length / distances(ref second).Length);
        for (int at = 12; at < bytes.Length; at += 16) bytes[at] ^= 0xFF;
        Assert.Null(MatchState.Difference(one, other));
        foreach (PathFinder finder in finders) Assert.True(finder.Go(int.MaxValue, path));
        Assert.Null(MatchState.Difference(one, other));
        distances(ref second)[part].Left++;
        Assert.Null(MatchState.Difference(one, other));
        Assert.True(state.Save().Length < under - 500_000, "the distances of a search that is over are saved");

        // The finder of side 0 that takes its time, sent from one harbour to the other as a ship without a way.
        static PathFinder Search(Match match)
        {
            World world = match.World;
            Map map = world.Map;
            var finder = new PathFinder(map);
            Fields.At<World, PathFinder?[]>("_patient")(ref world)[0] = finder;
            finder.BeginAgain(0, Tread.Keel, 400, map.Home(world.StartOf(0), Mover.Ship), map.Home(world.StartOf(1), Mover.Ship), 0, false, false, int.MaxValue);
            typeof(PathFinder).GetMethod("LookEverywhere", BindingFlags.Instance | BindingFlags.NonPublic)!.Invoke(finder, null);
            return finder;
        }
    }

    /// <summary>What a list looks like in memory can differ although its numbers are the same. A print of it would refuse a good save.</summary>
    [Fact]
    public void A_print_is_only_made_of_lists_without_holes()
    {
        Assert.True(Plain.HasHoles(typeof((int, int, int))));
        Assert.True(Plain.HasHoles(typeof((int, byte))));
        Assert.False(Plain.HasHoles(typeof((int, int))));
        Assert.False(Plain.HasHoles(typeof(PathFinder.Stop)));
        Assert.False(Plain.HasHoles(typeof(Mover)));
        foreach (MatchMode mode in Enum.GetValues<MatchMode>())
            foreach (object list in new Origin(new Match(MatchSetup.Teams(3, "Great Delta", "4v4", BotLevel.Hard, false, mode))).Prints.Keys)
                Assert.False(Plain.HasHoles(list.GetType().GetElementType()!), $"a print was made of {list.GetType().Name}");
    }

    public static TheoryData<string> Weapons => [.. Power.All.Select(p => p.Id)];

    /// <summary>Every weapon of mass destruction, saved on its way and at work.</summary>
    [Theory]
    [MemberData(nameof(Weapons))]
    public void A_strike_goes_on(string id)
    {
        Power power = Power.All.First(p => p.Id == id);
        var match = new Match(Today.Bases(1).With(power.Nuclear ? "france" : power.Country, power.Country == "usa" ? "france" : "usa"));
        MatchState state = MatchState.Begin(match);
        Catalogue types = match.World.Types;
        int home = Today.Home(0, Mover.Land), theirs = Today.Home(1, Mover.Land), type = types.Find(id);
        for (int n = 0; n < 2; n++) match.World.Add(types.Find("fusion-plant"), 0, home - 20 + (n * 14 - 7) * Grid.Width);
        match.World.Add(type, 0, Today.Nearest(match.World.Map, home, 40_000, c => match.World.CanPlace(type, c)));
        for (int t = 0; t < 30; t++) match.Step();
        match.Players[0].Charge = Power.FirstCharge;
        // A wave needs the sea, so it has to be Flood.
        while (match.World.Tick < (power.Works == Works.Wave ? Tide.FloodAt : 40)) match.Step();
        int[] cells = [.. Enumerable.Range(0, Math.Max(1, power.Clicks)).Select(n => theirs + n * 6)];
        match.Give(new Command(0, OrderKind.Strike, cells[0], -1, power.Aim == Aim.Places ? cells : [], CellEnd: cells.Length > 1 ? cells[1] : -1, Type: type));
        match.Step();
        Strike strike = Assert.Single(match.Strikes);
        var copies = new List<Match>();
        int end = power.Warning + power.Lasts + 400;
        for (int t = 1; t <= end; t++)
        {
            if (t == power.Warning / 2 || t == power.Warning + Math.Max(1, power.Lasts / 2)) copies.Add(MatchState.Load(state.Save()).Match);
            match.Step();
            foreach (Match copy in copies) copy.Step();
        }
        Assert.Equal(2, copies.Count);
        foreach (Match copy in copies) Same(match, copy, $"after {id}");
    }

    /// <summary>The eyes are not saved. The fresh match into which a save is loaded has some of its own, also for places that somebody else has by now, and those went on seeing.</summary>
    [Fact]
    public void Nobody_sees_with_the_eyes_of_those_who_had_his_place_at_the_start()
    {
        var match = new Match(Today.Duel(4));
        MatchState state = MatchState.Begin(match);
        World world = match.World;
        int[] first = [.. Enumerable.Range(0, world.Count).Where(i => world.Alive[i])], had = [.. first.Select(i => (int)world.Player[i])];
        int[] home = [Today.Home(0, Mover.Tank), Today.Home(1, Mover.Tank)];
        for (int t = 0; t < 10; t++) match.Step();
        // All change sides of the map, so that nobody looks at the place where his side began.
        for (int player = 0; player < 2; player++) world.Add(Today.Unit(Mover.Tank).Index, (byte)player, home[1 - player]);
        foreach (int i in first) world.Remove(i, EventKind.Destroyed);
        for (int t = 0; t < World.SlotFree + 100; t++) match.Step();
        var taken = new HashSet<int>();
        for (int n = 0; n < first.Length; n++) taken.Add(world.Add(Today.Unit(Mover.Tank).Index, (byte)(1 - had[n]), home[had[n]]));
        Assert.Contains(first.Zip(had), f => taken.Contains(f.First) && world.Player[f.First] != f.Second);
        for (int t = 0; t < 5; t++) match.Step();
        Match loaded = MatchState.Load(state.Save()).Match;
        for (int t = 0; t < 100; t++)
        {
            match.Step();
            loaded.Step();
            Same(match, loaded, $"{t + 1} ticks after loading");
        }
    }

    /// <summary>What a replay needs: a state without orders and without computers, and the orders of the whole match.</summary>
    [Fact]
    public void A_state_can_be_watched_with_the_orders_of_the_match()
    {
        (Match match, MatchState state) = Play(Today.Bases(8, BotLevel.Hard, BotLevel.Hard), 2500);
        byte[] small = state.Save(orders: false), full = state.Save();
        for (int t = 0; t < 1500; t++) match.Step();
        foreach (byte[] bytes in (byte[][])[small, full])
        {
            MatchState watched = MatchState.Load(bytes, watch: true);
            int next = watched.OrdersBefore;
            for (int t = 2500; t < 4000; t++)
            {
                while (next < match.Log.Count && match.Log[next].Tick == t) watched.Match.Give(match.Log[next++].Command);
                watched.Match.Step();
            }
            Assert.Equal(match.Fingerprint(), watched.Match.Fingerprint());
        }
        Assert.True(small.Length < full.Length);
    }

    [Fact]
    public void Orders_that_were_given_and_not_yet_carried_out_are_saved()
    {
        var match = new Match(Today.Bases(3, null, BotLevel.Medium));
        MatchState state = MatchState.Begin(match);
        for (int t = 0; t < 40; t++) match.Step();
        int mine = Enumerable.Range(0, match.World.Count).First(i => match.World.Player[i] == 0);
        match.Give(new Command(0, OrderKind.Build, -1, -1, [match.World.IdOf(mine)], Type: match.Own(0, Role.Power)));
        Match copy = MatchState.Load(state.Save()).Match;
        for (int t = 0; t < 300; t++) { match.Step(); copy.Step(); }
        Same(match, copy, "after an order");
        Assert.NotEmpty(match.Players[0].Queue);
    }

    // ---- Damaged ----

    [Fact]
    public void A_damaged_state_is_refused_and_never_wrong()
    {
        (Match match, MatchState state) = Play(Today.Bases(4, BotLevel.Hard, BotLevel.Easy), 1500);
        byte[] good = state.Save();
        var dice = new Random(1);
        for (int n = 0; n < 60; n++)
        {
            byte[] bad = [.. good];
            if (n % 4 == 0) bad = bad[..dice.Next(bad.Length)];
            else if (n % 4 == 1) System.Buffers.Binary.BinaryPrimitives.WriteInt32LittleEndian(bad.AsSpan(dice.Next(Math.Min(bad.Length - 4, n < 30 ? 600 : bad.Length))), n % 8 == 1 ? int.MaxValue : -dice.Next());
            else for (int hits = 0; hits < 5; hits++) bad[dice.Next(bad.Length)] ^= (byte)(1 << dice.Next(8));
            // Either it is refused, or the change was in something that a fingerprint does not count. The file around it finds that: see SaveFile.
            try { MatchState.Load(bad); } catch (BrokenSaveException) { }
        }
        Same(match, MatchState.Load(good).Match, "after all of this"); // the tables of the game are still whole
    }
}

/// <summary>Every map with and without bases. Several classes, so that they run side by side.</summary>
public static class StateKinds
{
    /// <param name="large">Only the maps with more than two start places, or only the others. Left out: all.</param>
    public static TheoryData<string, MatchMode, SeaSpeed, int> Kinds(MatchMode only, bool? large)
    {
        var kinds = new TheoryData<string, MatchMode, SeaSpeed, int>();
        SeaSpeed[] seas = Enum.GetValues<SeaSpeed>();
        int n = 0;
        // Every map with and without bases, and over all of them every sea and every number of players.
        foreach (MapPlan map in MapFile.All) foreach (MatchMode mode in Enum.GetValues<MatchMode>()) { if (mode == only && (large ?? map.Starts.Length > 2) == map.Starts.Length > 2) kinds.Add(map.Title, mode, seas[n % seas.Length], map.Starts.Length > 2 ? map.Starts.Length : 2 + n % 5); n++; }
        return kinds;
    }

    public static void Plays(string map, MatchMode mode, SeaSpeed sea, int players)
    {
        int sides = map == Map.PracticeEight ? players : MapFile.Plan(map).Starts.Length; // everybody for himself on the largest map, and teams on the others
        string[] countries = [.. Country.All.Select(c => c.Id)];
        PlayerSetup[] all = [.. Enumerable.Range(0, players).Select(n => new PlayerSetup((byte)(n % sides), (BotLevel)((n + players) % 4), Country: countries[(n * 3 + players) % countries.Length]))];
        var match = new Match(new MatchSetup(77 + (ulong)players, all, Map: map, Mode: mode, Sea: sea));
        MatchState state = MatchState.Begin(match);
        // Loaded copies of three moments go on beside the match that was never saved.
        var copies = new List<(int From, MatchState State)>();
        int long_ = match.World.Map.Cells > 500_000 ? 1000 : 2400; // the largest map takes its time
        for (int t = 0; t < long_; t++)
        {
            if (t == 1 || t == long_ / 3 || t == long_ * 5 / 8) copies.Add((t, MatchState.Load((copies.Count > 0 ? copies[^1].State : state).Save())));
            match.Step();
            foreach ((int from, MatchState copy) in copies) { copy.Match.Step(); if (t % 100 == 0) Assert.True(match.Fingerprint() == copy.Match.Fingerprint(), $"saved at {from}, different at {t}: {MatchState.Difference(match, copy.Match)}"); }
        }
        foreach ((int from, MatchState copy) in copies) StateTests.Same(match, copy.Match, $"for the save of tick {from}");
    }
}

public class StateWithBasesTests
{
    [Theory]
    [MemberData(nameof(StateKinds.Kinds), MatchMode.Bases, null, MemberType = typeof(StateKinds))]
    public void It_goes_on_in_the_same_way(string map, MatchMode mode, SeaSpeed sea, int players) => StateKinds.Plays(map, mode, sea, players);
}

public class StateForVentsTests
{
    [Theory]
    [MemberData(nameof(StateKinds.Kinds), MatchMode.Vents, false, MemberType = typeof(StateKinds))]
    public void It_goes_on_in_the_same_way(string map, MatchMode mode, SeaSpeed sea, int players) => StateKinds.Plays(map, mode, sea, players);
}

public class StateForVentsOnLargeMapsTests
{
    [Theory]
    [MemberData(nameof(StateKinds.Kinds), MatchMode.Vents, true, MemberType = typeof(StateKinds))]
    public void It_goes_on_in_the_same_way(string map, MatchMode mode, SeaSpeed sea, int players) => StateKinds.Plays(map, mode, sea, players);
}
