using System.Net;
using System.Reflection;
using TidebreakWars.Together;
using TidebreakWars.TogetherTest;
using Xunit;

namespace TidebreakWars.Rules.Tests;

/// <summary>Some persons at a table on a bad network, with a clock of their own. Who plays what, the test decides by hand.</summary>
internal sealed class FriendsRoom : IDisposable
{
    public long Now;
    public readonly List<Session> All = [];
    public readonly Passport[] Passports = [.. Enumerable.Range(0, 9).Select(n => Passport.New($"P{n}", "egypt"))];
    private readonly Village _village = new();
    private readonly List<(Session One, BadCarrier Way)> _ways = [];
    private readonly Weather _weather = new(30, 30, 40, 20);

    public FriendsRoom(int people, bool counts = true)
    {
        BadCarrier way = Way();
        All.Add(Session.Host(way, Passports[0], Villages.Table(8, 0, "Storm Coast"), clock: () => Now, rules: 1));
        _ways.Add((All[0], way));
        if (counts) All[0].Count(1000, null);
        for (int n = 1; n < people; n++) { Come(n); Wait(900); }
        Wait(1500);
        foreach (Session one in All.Where(s => !s.IsHost)) one.Wish(one.Table!.Chairs[one.Chair] with { Ready = true });
        Wait(700);
    }

    private BadCarrier Way() => new(_village.House(), _weather, 7 + _ways.Count, () => Now);
    public Session Host => All.Single(s => s.IsHost);
    public Session Come(int n)
    {
        BadCarrier way = Way();
        Session one = Session.Join(way, new IPEndPoint(IPAddress.Loopback, Host.Port), Passports[n], clock: () => Now, rules: 1);
        _ways.Add((one, way));
        All.Add(one);
        return one;
    }
    public void Go(Session one) { one.Dispose(); All.Remove(one); }
    public void Crash(Session one) { _ways.First(w => w.One == one).Way.Cut = true; All.Remove(one); }
    public void Wait(int ms)
    {
        for (int n = 0; n < ms; n += 5)
        {
            Now += 5;
            foreach (Session one in All) { one.Look(); if (one.TakeArrival() != null) one.Loaded(); }
        }
    }

    /// <summary>Everybody goes into the race, and his battle stands.</summary>
    public void Race(string battle, ulong seed = 11)
    {
        Host.SetRace(battle);
        Wait(500);
        foreach (Session one in All.Where(s => !s.IsHost && !s.Table!.Chairs[s.Chair].Ready)) one.Wish(one.Table!.Chairs[one.Chair] with { Ready = true });
        Wait(500);
        Assert.True(Host.Start(seed), Host.Table!.Missing);
        Wait(500);
        Assert.All(All, s => Assert.True(s.Races));
        foreach (Session one in All) one.BeInRace(RacerState.Plays);
        Wait(500);
    }

    /// <summary>Says something to the host that no honest program says.</summary>
    public static void SayRaw(Session one, byte[] bytes)
    {
        object up = typeof(Session).GetField("_up", BindingFlags.NonPublic | BindingFlags.Instance)!.GetValue(one)!;
        up.GetType().GetMethod("Send", [typeof(Parcel)])!.Invoke(up, [new Parcel().Raw(bytes)]);
    }

    public ulong Print(int n) => Passports[n].Print;
    public void Dispose() { foreach (Session one in All) one.Dispose(); }
}

/// <summary>A sharp battle that everybody plays at the same time: docs/evening.md.</summary>
public class RaceTests
{
    private static string Line(Session one) => string.Join(" ", one.Race!.Ranked.Select(r => $"{r.Name}:{r.Stars}:{r.Seconds}"));

    [Fact]
    public void The_best_try_of_each_counts_and_the_first_gets_a_cup()
    {
        using var room = new FriendsRoom(3);
        room.Race("bridge");
        Assert.All(room.All, s => Assert.InRange(s.RaceLeft, Race.Lasts - 3000, Race.Lasts));
        Assert.True(room.All.Max(s => s.RaceLeft) - room.All.Min(s => s.RaceLeft) < 150);
        room.Wait(60_000);
        Assert.True(room.All[0].Try(1, 50));
        Assert.True(room.All[1].Try(2, 59));
        Assert.False(room.All[1].Try(1, 10));
        Assert.False(room.All[1].Try(2, 59));
        Assert.True(room.All[2].Try(2, 40));
        room.Wait(500);
        Assert.All(room.All, s => Assert.Equal("P2:2:40 P1:2:59 P0:1:50", Line(s)));
        Assert.True(room.All[1].Try(3, 300));
        room.Host.SetFrame(room.Host.Table!.Frame); // nobody can take the race away
        room.Wait(1000);
        Assert.All(room.All, s => Assert.Equal("P1:3:300 P2:2:40 P0:1:50", Line(s)));
        Assert.All(room.All, s => Assert.True(s.Races));
        room.Wait(Race.Lasts);
        Assert.All(room.All, s => Assert.True(s.Race!.Over && !s.Races && s.RaceLeft == 0 && s.Stage == Stage.Table));
        Assert.All(room.All, s => Assert.Equal([0, 1, 0], [.. Enumerable.Range(0, 3).Select(n => s.Evening!.CupsOf(room.Print(n)))]));
        TidebreakWars.Together.Played game = Assert.Single(room.All[2].Evening!.Games);
        Assert.Equal((TidebreakWars.Together.Game.Sharp, MissionPlan.Find("bridge")!.Map, 3), (game.Game, game.Map, game.There.Length));
        Assert.Null(room.Host.Table!.Missing); // all are ready for the next one
        Assert.False(room.All[0].Try(3, 5)); // too late
    }

    [Fact]
    public void Equal_ones_both_win_and_without_a_star_there_is_no_cup()
    {
        using var room = new FriendsRoom(3);
        room.Race("reef");
        foreach (Session one in room.All) one.BeInRace(RacerState.Sits);
        room.Wait(1000);
        Assert.All(room.All, s => Assert.True(s.Race!.Over)); // nobody plays any more, so nobody waits for the clock
        Assert.All(room.All, s => Assert.True(s.Evening!.IsEmpty));
        room.Race("wood", 12);
        foreach (Session one in room.All.Skip(1)) one.Try(3, 100);
        room.All[0].Try(3, 101);
        foreach (Session one in room.All) one.BeInRace(RacerState.Sits);
        room.Wait(1000);
        Assert.All(room.All, s => Assert.Equal([room.Print(1), room.Print(2)], s.Evening!.Winners));
    }

    [Fact]
    public void The_clock_waits_for_who_loads_and_who_is_not_ready_is_waited_for()
    {
        using var room = new FriendsRoom(3);
        room.Host.SetRace("bait");
        room.Wait(500);
        Assert.All(room.All, s => Assert.Equal("bait", s.Table!.Race));
        Assert.Equal("ready", room.Host.Table!.Missing);
        Assert.False(room.Host.Start(5));
        foreach (Session one in room.All.Skip(1)) one.Wish(one.Table!.Chairs[one.Chair] with { Ready = true });
        room.Wait(500);
        Assert.True(room.Host.Start(5));
        room.Wait(500);
        room.All[0].BeInRace(RacerState.Plays);
        room.Wait(20_000);
        Assert.All(room.All, s => Assert.Equal(Race.Lasts, s.RaceLeft));
        room.Wait(11_000); // longer than anybody has to wait for a slow computer
        Assert.All(room.All, s => Assert.InRange(s.RaceLeft, Race.Lasts - 3000, Race.Lasts - 1));
        // Another frame ends the choice, once nobody races.
        foreach (Session one in room.All) one.BeInRace(RacerState.Sits);
        room.Wait(1000);
        room.Host.SetFrame(room.Host.Table!.Frame);
        room.Wait(500);
        Assert.All(room.All, s => Assert.Null(s.Table!.Race));
    }

    [Theory]
    [InlineData(false), InlineData(true)]
    public void The_host_goes_in_the_race_and_it_goes_on(bool crashes)
    {
        using var room = new FriendsRoom(3);
        room.Race("bridge"); // as the first match of the evening: nothing was played before
        room.Wait(30_000);
        room.All[1].Try(2, 25);
        room.All[0].Try(3, 20);
        room.Wait(500);
        int left = room.All[1].RaceLeft;
        long at = room.Now;
        if (crashes) room.Crash(room.Host); else room.Go(room.Host);
        room.Wait(100);
        room.All[1].Try(1, 29); // while nobody is the host
        room.Wait(crashes ? 20_000 : 5000);
        Assert.True(room.All[0].IsHost);
        Assert.All(room.All, s => Assert.True(s.Races));
        Assert.All(room.All, s => Assert.Equal("P0:3:20 P1:2:25 P2:1:29", Line(s)));
        Assert.All(room.All, s => Assert.InRange(s.RaceLeft, left - (int)(room.Now - at) - 300, left - (int)(room.Now - at) + 300));
        // The old host comes back with a new program: his try is still there, and he begins at the table.
        Session back = room.Come(0);
        room.Wait(2000);
        Assert.False(back.Races);
        Assert.Equal((3, true), back.Race!.List.Where(r => r.Name == "P0").Select(r => (r.Stars, r.Here)).Single());
        room.Go(back);
        room.Wait(1000);
        foreach (Session one in room.All) one.BeInRace(RacerState.Sits);
        room.Wait(9000);
        // Who is not there at the end gets no cup.
        Assert.All(room.All, s => Assert.Equal([room.Print(1)], s.Evening!.Winners));
        Assert.All(room.All, s => Assert.Equal(Stage.Table, s.Stage));
    }

    [Fact]
    public void A_late_friend_joins_with_the_time_that_is_left()
    {
        using var room = new FriendsRoom(2);
        room.Race("bridge");
        room.Wait(120_000);
        Session late = room.Come(2);
        room.Wait(2000);
        Assert.Equal(Stage.Table, late.Stage);
        Assert.False(late.Races);
        Assert.InRange(late.RaceLeft, Race.Lasts - 126_000, Race.Lasts - 120_000);
        Assert.Equal(3, room.Host.Race!.List.Length);
        late.BeInRace(RacerState.Loads);
        Assert.True(late.Races);
        late.BeInRace(RacerState.Plays);
        Assert.True(late.Try(3, 90));
        room.Wait(300);
        foreach (Session one in room.All.Take(2)) one.BeInRace(RacerState.Sits);
        room.Wait(1000);
        Assert.False(room.Host.Race!.Over); // he still plays
        room.Go(late);
        room.Wait(1000);
        Assert.True(room.Host.Race!.Over);
        Assert.True(room.Host.Evening!.IsEmpty);
    }

    [Fact]
    public void Wild_bytes_are_no_race()
    {
        using var room = new FriendsRoom(3);
        room.Race("bridge");
        room.All[1].Try(2, 77);
        room.Wait(500);
        byte[] race = Post.Put(room.All[2].Race!).ToArray(), table = new Parcel().Put(room.All[2].Table!).ToArray();
        var letter = new Unpacking(race.AsSpan(1));
        Assert.Equal(room.All[2].Race!.List, Post.ReadRace(ref letter).List);
        letter.End();
        var dice = new Random(5);
        for (int n = 0; n < 20_000; n++)
        {
            byte[] bytes = [.. race], plate = [.. table];
            for (int m = dice.Next(1, 4); m > 0; m--) { bytes[dice.Next(1, bytes.Length)] = (byte)dice.Next(256); plate[dice.Next(plate.Length)] = (byte)dice.Next(256); }
            try { var from = new Unpacking(bytes.AsSpan(1, dice.Next(bytes.Length))); Assert.True(Post.ReadRace(ref from) is { List.Length: <= Race.Most, Left: >= 0 and <= Race.Lasts, Plan.IsSharp: true }); from.End(); } catch (BadParcelException) { }
            try { var from = new Unpacking(plate); Assert.True(Post.ReadTable(ref from) is { Race: null } or { Waves: null, Story: null, War: null }); from.End(); } catch (BadParcelException) { }
        }
        // Whoever talks nonsense goes, and the others race on.
        foreach (byte[] wild in (byte[][])[[(byte)Word.Try], [(byte)Word.Try, 11, 0, 0, 0, 0, 0, 0, 0, 2, 6, 0], [(byte)Word.Race, 1]])
        {
            Session bad = room.Come(5);
            room.Wait(1500);
            Assert.Equal(Stage.Table, bad.Stage);
            FriendsRoom.SayRaw(bad, wild);
            room.Wait(1000);
            Assert.Equal(3, room.Host.Table!.Chairs.Count(c => c.Kind == ChairKind.Person));
            room.Go(bad);
        }
        Assert.All(room.All, s => Assert.True(s.Races));
        Assert.Equal("P1:2:77", Line(room.All[2]).Split(' ')[0]);
    }
}
