using System.Net;
using Xunit;
using TidebreakWars.Saves;
using TidebreakWars.Together;
using TidebreakWars.TogetherTest;

namespace TidebreakWars.Rules.Tests;

/// <summary>Matches over a network: docs/together.md. Whole matches are played by src/TogetherTest.</summary>
public class TogetherTests
{
    [Theory]
    [InlineData(0, 0, 0, 0)]
    [InlineData(80, 60, 200, 100)]
    [InlineData(20, 100, 500, 300)]
    public void Every_message_comes_once_and_in_order_whatever_the_network_does(int delay, int wobble, int lost, int twice)
    {
        long now = 0;
        var village = new Village();
        var weather = new Weather(delay, wobble, lost, twice);
        using ICarrier here = new BadCarrier(village.House(), weather, 1, () => now), there = new BadCarrier(village.House(), weather, 2, () => now);
        Link a = new(here, new IPEndPoint(IPAddress.Loopback, there.Port), 1, 2) { MostMessage = 1 << 20 }, b = new(there, new IPEndPoint(IPAddress.Loopback, here.Port), 2, 1) { MostMessage = 1 << 20 };
        var dice = new Random(5);
        byte[][] sent = [.. Enumerable.Range(0, 300).Select(n => { var bytes = new byte[n % 50 == 0 ? 60_000 : dice.Next(40)]; dice.NextBytes(bytes); return bytes; })];
        List<byte[]> atB = [], atA = [];
        for (int n = 0; (atA.Count < sent.Length || atB.Count < sent.Length) && now < 600_000; now += 5)
        {
            if (n < sent.Length && now % 20 == 0) { a.Send(sent[n]); b.Send(sent[n++]); }
            Pump(here, a, atA);
            Pump(there, b, atB);
        }
        Assert.Equal(sent, atB);
        Assert.Equal(sent, atA);

        void Pump(ICarrier carrier, Link link, List<byte[]> into)
        {
            var letter = new byte[2048];
            while (carrier.Receive(letter, out IPEndPoint from) is >= 0 and var length) { var all = new Unpacking(letter.AsSpan(0, length)); all.Raw(13); link.Hear(all, length, from, now); }
            while (link.Read() is { } message) into.Add(message);
            link.Flush(now);
        }
    }

    [Fact]
    public void Orders_and_set_ups_come_back_as_they_were()
    {
        var dice = new Random(3);
        for (int n = 0; n < 500; n++)
        {
            var order = new Command((byte)dice.Next(8), (OrderKind)dice.Next(Enum.GetValues<OrderKind>().Length), dice.Next(-1, 1_000_000), dice.Next(-1, int.MaxValue), [.. Enumerable.Range(0, dice.Next(40)).Select(_ => dice.Next())], dice.Next(2) == 0, dice.Next(-1, 5000), dice.Next(2) == 0, dice.Next(-1, 300), dice.Next(2) == 0);
            var from = new Unpacking(new Parcel().Put(order).Written);
            Command back = Post.Order(ref from);
            from.End();
            Assert.Equal(order.Units, back.Units);
            Assert.Equal(order with { Units = [] }, back with { Units = order.Units } with { Units = back.Units.Length == 0 ? [] : [] }, new Same());
        }
        MatchSetup setup = Villages.Table(3, 2, "Storm Coast") is var table ? (table with { Chairs = [.. table.Chairs.Select(c => c.Kind == ChairKind.Open ? c with { Kind = ChairKind.Person, Ready = true } : c)] }).Deal(77, out _)! with { Wild = true } : null!;
        var letter = new Unpacking(new Parcel().Put(setup).Written);
        Assert.Null(Things.Difference(setup, Post.Setup(ref letter, true)));
        letter.End();
    }

    private sealed class Same : IEqualityComparer<Command>
    {
        public bool Equals(Command? a, Command? b) => a!.ToString().Replace("System.Int32[]", "") == b!.ToString().Replace("System.Int32[]", "");
        public int GetHashCode(Command one) => 0;
    }

    [Fact]
    public void Nobody_starts_on_a_coast_before_all_have_drawn_the_same()
    {
        const string Coast = "New Coast 1.38";
        long now = 0;
        var village = new Village();
        ICarrier house = village.House();
        using Session host = Session.Host(house, Passport.New("Host"), Villages.Table(2, 0, Coast), clock: () => now, rules: 1);
        using Session guest = Session.Join(village.House(), new IPEndPoint(IPAddress.Loopback, house.Port), Passport.New("Guest"), clock: () => now, rules: 1);
        void Wait(int ms) { for (int n = 0; n < ms; n += 5) { now += 5; host.Look(); guest.Look(); } }
        LandState[] All() => [.. guest.Table!.Chairs.Where(c => c.Kind == ChairKind.Person).Select(c => c.Land)];
        Wait(1000);
        guest.Wish(guest.Table!.Chairs[1] with { Ready = true, Land = LandState.Same }); // what he says about it himself does not count
        Wait(500);
        Assert.Equal(4, host.Table!.Chairs.Length);
        Assert.Equal([LandState.Waits, LandState.Waits], All());
        guest.Lands = _ => 7;
        Wait(500);
        Assert.Equal([LandState.Waits, LandState.Same], All());
        Assert.Equal("land", host.Table.Missing);
        Assert.False(host.Start(1));
        host.Lands = _ => 8;
        Wait(500);
        Assert.Equal([LandState.Same, LandState.Other], All());
        Assert.False(host.Start(1));

        // Another one, and now both have the same.
        host.SetFrame(host.Table.Frame with { Map = "New Coast 1.39" });
        host.Lands = guest.Lands;
        Wait(500);
        Assert.Equal((8, "New Coast 1.39"), (guest.Table!.Chairs.Length, guest.Table.Frame.Map));
        Assert.Equal([LandState.Same, LandState.Same], All());
        guest.Wish(guest.Table.Chairs[1] with { Ready = true });
        Wait(500);
        Assert.True(host.Start(1));
        Wait(500);
        Assert.Equal((Stage.Loading, "New Coast 1.39"), (guest.Stage, guest.Setup!.Map));
    }

    [Fact]
    public void The_waves_take_the_place_of_the_enemies_at_the_table_and_friends_stay()
    {
        long now = 0;
        var village = new Village();
        ICarrier house = village.House();
        Table table = Villages.Table(2, 3, "Storm Coast");
        table = new Table(table.Frame, [.. table.Chairs.Select((c, n) => c with { Team = n < 3 ? 0 : 1 })]); // two persons and a computer against two computers
        using Session host = Session.Host(house, Passport.New("P0"), table, clock: () => now);
        using Session guest = Session.Join(village.House(), new IPEndPoint(IPAddress.Loopback, house.Port), Passport.New("P1"), clock: () => now);
        void Wait(int length) { for (long end = now + length; now < end; now += 5) { host.Look(); guest.Look(); } }
        Wait(1000);
        host.SetFrame(host.Table!.Frame with { Survival = true }, new WaveSide(BotLevel.Hard));
        Wait(500);
        Assert.Equal([ChairKind.Person, ChairKind.Person, ChairKind.Computer, ChairKind.Closed], guest.Table!.Chairs.Select(c => c.Kind));
        // Whoever comes to the table later is a friend, and another frame sends nobody away.
        host.SetChair(3, new Chair(ChairKind.Computer, 0));
        host.SetFrame(host.Table.Frame with { StartMoney = 9000 });
        Wait(500);
        Assert.Equal(ChairKind.Computer, guest.Table.Chairs[3].Kind);
    }

    /// <summary>It falls asleep for half a minute while it takes in its letters.</summary>
    private sealed class Sleeper(ICarrier inner, Action sleeps) : ICarrier
    {
        public bool Tired;
        public int Port => inner.Port;
        public void Send(IPEndPoint to, ReadOnlySpan<byte> letter) => inner.Send(to, letter);
        public int Receive(Span<byte> into, out IPEndPoint from) { if (Tired) { Tired = false; sleeps(); } return inner.Receive(into, out from); }
        public void Dispose() => inner.Dispose();
    }

    [Fact]
    public void Who_falls_asleep_while_he_reads_his_letters_still_has_his_friends()
    {
        long now = 0, slept = 0;
        var village = new Village();
        ICarrier house = village.House();
        using Session host = Session.Host(house, Passport.New("Host"), Villages.Table(2, 0, "Storm Coast"), clock: () => now, rules: 1);
        var bed = new Sleeper(village.House(), () => slept += 30_000);
        using Session guest = Session.Join(bed, new IPEndPoint(IPAddress.Loopback, house.Port), Passport.New("Guest"), clock: () => now + slept, rules: 1);
        for (int n = 0; n < 200; n++) { now += 5; host.Look(); guest.Look(); }
        Assert.Equal(Stage.Table, guest.Stage);
        for (int n = 0; n < 200; n++) { now += 5; host.Look(); } // letters wait for him
        bed.Tired = true;
        guest.Look();
        Assert.Equal(30_000, slept);
        now += 5;
        guest.Look(); // and nothing new has come since
        Assert.Equal((Stage.Table, Refusal.None), (guest.Stage, guest.Refusal));
    }

    [Theory]
    [InlineData(false), InlineData(true)]
    public void After_survival_all_sit_at_the_table_again(bool hostLeaves)
    {
        long now = 0;
        var village = new Village();
        ICarrier house = village.House();
        Table table = Villages.Table(3, 1, "Storm Coast");
        table = new Table(table.Frame with { Survival = true }, [.. table.Chairs.Take(4).Select(c => c with { Team = 0 })], new WaveSide(BotLevel.Hard, "russia"));
        Session host = Session.Host(house, Passport.New("P0"), table, clock: () => now, rules: 1);
        Session[] guests = [.. Enumerable.Range(1, 2).Select(n => Session.Join(village.House(), new IPEndPoint(IPAddress.Loopback, house.Port), Passport.New($"P{n}"), clock: () => now, rules: 1))];
        List<Session> all = [host, .. guests];
        void Wait(int ms) { for (int n = 0; n < ms; n += 5) { now += 5; foreach (Session one in all) { one.Look(); if (one.TakeArrival() != null) one.Loaded(); } } }
        Wait(1000);
        foreach (Session guest in guests) guest.Wish(guest.Table!.Chairs[guest.Chair] with { Ready = true });
        Wait(500);
        Assert.True(host.Start(1));
        Wait(1500);
        Assert.True(guests[0].Setup is { Survival: true, Shared: true, Players.Length: 5 });
        Assert.All(all, s => Assert.Equal(Stage.Playing, s.Stage));
        if (hostLeaves) { host.Dispose(); all.Remove(host); Wait(6000); }
        foreach (Session one in all) one.IsOver();
        all[0].Again();
        Wait(1500);
        Assert.All(all, s => Assert.Equal(Stage.Table, s.Stage));
        Assert.All(all, s => Assert.True(s.Table is { Waves: { Level: BotLevel.Hard, Country: "russia" }, Frame: { Survival: true, Shared: false }, Chairs.Length: 4 }));
        Assert.Equal(all.Count, all[0].Table!.Chairs.Count(c => c.Kind == ChairKind.Person));
        foreach (Session one in all) one.Dispose();
    }

    [Fact]
    public void A_coast_of_another_version_does_not_travel()
    {
        foreach ((string title, bool goes) in (ReadOnlySpan<(string, bool)>)[("New Coast 1.7", true), ("New Coast 1.0", false), ("New Coast 2.7", false), ("New Coast 1.100000", false)])
        {
            var letter = new Unpacking(new Parcel().Put(Villages.Table(2, 0, "Storm Coast").Frame with { Map = title }).Written);
            string? read = null;
            try { read = Post.Setup(ref letter, false).Map; } catch (BadParcelException) { }
            Assert.Equal(goes ? title : null, read);
        }
    }

    [Fact]
    public void A_field_of_the_set_up_that_does_not_travel_is_known()
    {
        // Whoever adds a rule to the set-up has to send it along, or say here that no match together can have it.
        string[] never = ["Forbidden", "First", "Day", "War"];
        string[] sent = ["Seed", "Players", "PointsToWin", "StartMoney", "MapKnown", "Map", "Mode", "Weapons", "UnlimitedMoney", "Sea", "SeaFrom", "Landmarks", "Weather", "Boons", "Harbour", "Hour", "Giants", "Wild", "Survival", "Isle", "Shared", "Leader", "Mission"]; // the mission travels as its name: MissionTwoTests
        Assert.Equal([.. never.Concat(sent).Order()], typeof(MatchSetup).GetProperties().Where(p => p.CanWrite).Select(p => p.Name).Order());
    }

    [Fact]
    public void Wild_bytes_do_no_harm()
    {
        var dice = new Random(11);
        long now = 0;
        var village = new Village();
        ICarrier house = village.House(), stranger = village.House();
        using Session host = Session.Host(house, Passport.New("Host"), Villages.Table(2, 1, "Storm Coast"), clock: () => now, rules: 1);
        var at = new IPEndPoint(IPAddress.Loopback, house.Port);
        for (int n = 0; n < 20_000; n++)
        {
            var bytes = new byte[dice.Next(1, 200)];
            dice.NextBytes(bytes);
            if (n % 2 == 0) { "TBW1"u8.CopyTo(bytes.Length >= 4 ? bytes : new byte[4]); if (bytes.Length > 4) bytes[4] = (byte)dice.Next(5); }
            stranger.Send(at, bytes);
            if (n % 100 == 0) { now += 5; host.Look(); }
        }
        // The same bytes as messages of somebody who is let in.
        Parcel[] honest = [new Parcel(Word.Order).Put(new Command(0, OrderKind.Move, 5, -1, [1, 2, 3])), new Parcel(Word.Wish).Put(host.Table!.Chairs[1]), new Parcel(Word.Me).Text("x").Text("any").Long(4).Num(-1).Yes(false)];
        for (int n = 0; n < 20_000; n++)
        {
            byte[] message = honest[n % honest.Length].ToArray();
            for (int m = dice.Next(1, 4); m > 0; m--) message[dice.Next(message.Length)] = (byte)dice.Next(256);
            foreach (Action read in (Action[])[() => { var u = new Unpacking(message.AsSpan(1)); Post.Order(ref u); }, () => { var u = new Unpacking(message.AsSpan(1)); Post.ReadChair(ref u); }, () => { var u = new Unpacking(message); Post.ReadTurn(ref u); }, () => { var u = new Unpacking(message); Post.ReadTable(ref u); }, () => { var u = new Unpacking(message); Post.ReadPersons(ref u); }])
                try { read(); } catch (BadParcelException) { }
        }
        Assert.Equal(Stage.Table, host.Stage);
    }

    [Fact]
    public void Whoever_only_knocks_or_floods_does_not_close_the_door()
    {
        long now = 0;
        var village = new Village();
        ICarrier house = village.House(), stranger = village.House();
        using Session host = Session.Host(house, Passport.New("Host"), Villages.Table(2, 1, "Storm Coast"), clock: () => now, rules: 1);
        var at = new IPEndPoint(IPAddress.Loopback, house.Port);
        var letter = new byte[2048];
        var greedy = new List<Link>();
        for (int n = 0; n < 4000; n++)
        {
            stranger.Send(at, new Parcel().Raw(Link.Mark).Byte((byte)Letter.Hello).Long((ulong)n + 1).Long(1).Written);
            now += 5;
            host.Look();
            while (stranger.Receive(letter, out IPEndPoint from) is >= 0 and var length)
            {
                var all = new Unpacking(letter.AsSpan(0, length));
                all.Raw(4);
                if (all.One<Letter>() != Letter.Welcome || greedy.Count >= 5) continue;
                ulong mine = all.Long();
                greedy.Add(new Link(stranger, from, mine, all.Long()));
                greedy[^1].Send(new byte[60_000]); // much more than anybody has to say at the door
            }
            foreach (Link link in greedy) link.Flush(now);
        }
        Assert.Equal(5, greedy.Count);
        now += 7000;
        for (int n = 0; n < 1400; n++) { now += 5; host.Look(); }
        using Session guest = Session.Join(village.House(), at, Passport.New("Guest"), clock: () => now, rules: 1);
        for (int n = 0; n < 400; n++) { now += 5; host.Look(); guest.Look(); }
        Assert.Equal(Stage.Table, guest.Stage);
        Assert.Equal(1, host.Links);
    }

    [Fact]
    public void Wild_orders_of_a_stranger_do_not_stop_the_match()
    {
        var match = new Match(new MatchSetup(5, [new(0, Country: "france"), new(1, BotLevel.Hard, Country: "russia")], Map: Map.PracticeBases, Mode: MatchMode.Bases, Boons: true, Giants: true));
        var dice = new Random(4);
        OrderKind[] kinds = Enum.GetValues<OrderKind>();
        for (int tick = 0; tick < 1500; tick++)
        {
            for (int n = 0; n < 4; n++)
            {
                int[] units = [.. Enumerable.Range(0, dice.Next(6)).Select(_ => dice.Next(3) == 0 ? dice.Next() : match.World.IdOf(dice.Next(Math.Max(1, match.World.Count))))];
                int Cell() => dice.Next(4) switch { 0 => dice.Next(-1, 1 << 24), 1 => -1, _ => dice.Next(match.World.Map.Cells) };
                var order = new Command(0, kinds[dice.Next(kinds.Length)], Cell(), dice.Next(3) == 0 ? dice.Next(-1, int.MaxValue) : match.World.IdOf(dice.Next(match.World.Count)), units, dice.Next(2) == 0, Cell(), dice.Next(2) == 0, dice.Next(-1, 400), dice.Next(2) == 0);
                var from = new Unpacking(new Parcel().Put(order).Written);
                match.Give(Post.Order(ref from));
            }
            match.Step();
            match.World.Events.Clear();
        }
        Assert.Equal(1500, match.World.Tick + (match.Winner >= 0 ? 1500 - match.World.Tick : 0));
    }

    /// <summary>Numbers that he had sent before he got the right state come in while he is building it: they say nothing about the new one.</summary>
    [Fact]
    public void Who_got_the_right_state_is_not_repaired_again_for_what_he_said_before()
    {
        string told = Villages.Play(3, 0, 900, 5, "Storm Coast", new Weather(120, 60, 0, 0), 16, "300:cheat=1");
        Assert.True(told.StartsWith("ok"), told);
    }

    /// <summary>The host crashes, and somebody has got more turns of him than the new host. He says so once, and is not taken for somebody who stands still.</summary>
    [Theory, InlineData(1), InlineData(4)]
    public void Who_is_ahead_of_the_new_host_holds_nobody_up(int seed)
    {
        string told = Villages.Play(4, 0, 900, seed, "Storm Coast", new Weather(120, 60, 10, 3), 16, "300:crash=0");
        Assert.True(told.StartsWith("ok"), told);
    }

    [Theory]
    [InlineData("")]
    [InlineData("300:cheat=1;900:leave=2;1300:back=2")]
    [InlineData("300:crash=1;700:back=1;1100:leave=0")]
    [InlineData("-1:loads=1;-2:leave=0")]
    [InlineData("300:crash=1;700:back=1;800:leave=0")]
    [InlineData("300:cheat=2;405:leave=0")]
    [InlineData("-1:loads=2;-1:loads=1;-2:leave=2")]
    [InlineData("1:leave=2;120:back=2")]
    [InlineData("60:crash=1;150:back=1")]
    [InlineData("300:freeze=2;700:thaw=2;1100:cut=1;1110:mend=1")]
    public void Three_persons_agree_to_the_end(string story)
    {
        string told = Villages.Play(3, 0, 1800, 21, Map.PracticeEight, new Weather(25, 20, 30, 20), 4, story);
        Assert.StartsWith("ok", told);
    }

    /// <summary>After a minute without a network there are two matches. The smaller side hears of the other one and can go back.</summary>
    [Theory]
    [InlineData(2, "300:cut=1;900:mend=1;900:reunite=1")]
    [InlineData(3, "300:cut=2;900:mend=2;900:reunite=2")]
    [InlineData(3, "300:cut=0;900:mend=0;900:reunite=0")]      // it is the host who was away: two are more than one
    public void After_a_long_break_all_can_come_together_again(int people, string story)
    {
        string told = Villages.Play(people, 0, 2600, 21, Map.PracticeEight, new Weather(25, 20, 30, 20), 1, story);
        Assert.StartsWith("ok", told);
        Assert.Contains("goes back", told);
    }

    [Fact]
    public void Who_comes_back_knows_what_has_sunk_and_tells_it_on()
    {
        // The second one comes back, then the host is gone, and what he knew is known all the same.
        // Not in each match does a ship sink before that: one of these has to have it. After 13 minutes it is about every second one.
        bool sank = false;
        foreach (int seed in (int[])[1, 3, 6, 2, 4, 5])
        {
            string told = Villages.Play(2, 2, 16_000, seed, "Coral Isles", new Weather(25, 20, 30, 20), 4, "11500:crash=1;12500:back=1;15200:crash=0");
            Assert.StartsWith("ok", told);
            if (sank = !told.Contains(" 0 ships sank")) break;
        }
        Assert.True(sank, "no ship sank in six matches");
    }

    [Fact]
    public void The_state_of_a_race_for_vents_is_small_when_a_computer_has_to_lead()
    {
        var match = new Match(MatchSetup.Duel(5) with { Map = "Storm Coast" });
        MatchState state = MatchState.Begin(match);
        for (int t = 0; t < 100; t++) match.Step();
        match.StandIn(1, BotLevel.Hard);
        for (int t = 0; t < 400; t++) match.Step();
        int small = Pack.Small(state.Save()).Length;
        Assert.InRange(small, 1000, 12_000_000);
    }

    [Fact]
    public void Who_changes_sides_and_is_ready_at_once_stays_there()
    {
        long now = 0;
        var village = new Village();
        ICarrier house = village.House();
        Session host = Session.Host(house, Passport.New("P0"), Villages.Table(2, 1, "Storm Coast"), clock: () => now, rules: 1);
        Session guest = Session.Join(village.House(), new IPEndPoint(IPAddress.Loopback, house.Port), Passport.New("P1"), clock: () => now, rules: 1);
        void Wait(int ms) { for (int n = 0; n < ms; n += 5) { now += 5; host.Look(); guest.Look(); } }
        Wait(1000);
        int other = 1 - guest.Table!.Chairs[1].Team;
        guest.Wish(guest.Mine with { Team = other });
        guest.Wish(guest.Mine with { Ready = true });   // before the table has come back
        Wait(500);
        Assert.Equal((other, true), (host.Table!.Chairs[1].Team, host.Table.Chairs[1].Ready));
        Assert.Equal((other, true), (guest.Table.Chairs[1].Team, guest.Mine.Ready));
        // What the host does not take is forgotten after a moment.
        host.Wish(host.Mine with { Colour = 3 });
        Wait(500);
        int had = guest.Table.Chairs[1].Colour;
        guest.Wish(guest.Mine with { Colour = 3 });
        Wait(2000);
        Assert.Equal((had, had), (guest.Table.Chairs[1].Colour, guest.Mine.Colour));
    }

    [Fact]
    public void What_the_screens_know_of_the_past_goes_over_the_network()
    {
        var past = new Past([new Sunk(3, 1, 2, 4_000_000, -5, -700, 714, int.MinValue, 77, 1234, -1), new Sunk(4, 0, 0, 1, 2, 3, 4, 5, 6, 7, 1)], [[100, 5, 6, 1, 0], [200, 7, 8, 0, 1]], [-1, 150]) { Burnt = [[640_000, -3, 70_000, 1234, 100, 6283, -100_000]] };
        byte[] letter = new Parcel().Put(past).ToArray();
        var from = new Unpacking(letter);
        Past same = Post.ReadPast(ref from);
        from.End();
        Assert.Equal(past.Sunken, same.Sunken);
        Assert.Equal(past.FellAt, same.FellAt);
        Assert.Equal(past.Course, same.Course);
        Assert.Equal(past.Burnt, same.Burnt);
        for (int cut = 0; cut < letter.Length; cut++) Assert.Throws<BadParcelException>(() => { var part = new Unpacking(letter.AsSpan(0, cut)); Post.ReadPast(ref part); part.End(); });
    }

    [Fact]
    public void Two_of_the_same_name_are_told_apart()
    {
        long now = 0;
        var village = new Village();
        ICarrier house = village.House();
        using Session host = Session.Host(house, Passport.New("Player"), Villages.Table(3, 0, "Storm Coast"), clock: () => now, rules: 1);
        Session[] guests = [.. Enumerable.Range(0, 2).Select(_ => Session.Join(village.House(), new IPEndPoint(IPAddress.Loopback, house.Port), Passport.New("Player"), clock: () => now, rules: 1))];
        for (int n = 0; n < 200; n++) { now += 5; host.Look(); foreach (Session guest in guests) guest.Look(); }
        Assert.Equal(["Player", "Player 2", "Player 3"], guests[1].Table!.Chairs.Where(c => c.Kind == ChairKind.Person).Select(c => c.Name));
        foreach (Session guest in guests) guest.Dispose();
    }

    [Fact]
    public void In_a_pause_and_without_the_host_nobody_waits_for_a_slow_computer()
    {
        long now = 0;
        var village = new Village();
        ICarrier house = village.House();
        using var host = new Participant("P0", Session.Host(house, Passport.New("P0"), Villages.Table(2, 0, Map.PracticeEight), clock: () => now), BotLevel.Hard);
        using var slow = new Participant("P1", Session.Join(village.House(), new IPEndPoint(IPAddress.Loopback, house.Port), Passport.New("P1"), clock: () => now), BotLevel.Hard) { TickTakes = 200 };
        void Lives(int seconds, Func<bool>? until = null)
        {
            for (long end = now + seconds * 1000; now < end && until?.Invoke() != true; now += 5)
            {
                host.Look(now, 1 << 20);
                slow.Look(now, 1 << 20);
                if (slow.Session is { Stage: Stage.Table, Table: { } table } && !table.Chairs[slow.Session.Chair].Ready) slow.Session.Wish(table.Chairs[slow.Session.Chair] with { Ready = true });
                if (host.Session.Stage == Stage.Table && host.Session.Table!.Chairs.All(c => c.Kind != ChairKind.Open)) host.Session.Start(5);
            }
        }
        bool IsSlow() => host.Session.PersonOf(1)?.Presence == Presence.Slow && slow.Session.PersonOf(1)?.Presence == Presence.Slow;
        Lives(60, () => IsSlow() && host.Session.Awaited.Any());
        Assert.Equal([1], host.Session.Awaited.Select(p => p.Player)); // while it goes on he is the one who holds it up
        host.Session.SetPace(100, true);
        Lives(3);
        Assert.True(IsSlow());
        Assert.All([host.Session, slow.Session], s => { Assert.Equal(0, s.PausedBy); Assert.Empty(s.Awaited); });
        host.Session.SetPace(100, false);
        Lives(30, () => host.Session.Awaited.Any());
        Assert.NotEmpty(host.Session.Awaited);
        // The program of the host dies: the slow one waits for him, and is not told that he himself is to blame.
        Lives(30, () => IsSlow() && slow.Session.Waiting > 0);
        for (long end = now + 4000; now < end; now += 5) slow.Look(now, 1 << 20);
        Assert.Equal([0], slow.Session.Awaited.Select(p => p.Player));
        Assert.Equal((0, Presence.Slow), (slow.Session.Waiting, slow.Session.PersonOf(1)!.Presence));
        Assert.False(slow.Session.HoldsUp(slow.Session.PersonOf(1)!));
    }

    [Theory]
    [InlineData(0, 800), InlineData(1, 800), InlineData(0, 2000), InlineData(1, 2000), InlineData(1, 4000)]
    public void Whose_picture_hangs_once_is_not_slow_afterwards(int who, int hangs)
    {
        long now = 0;
        var village = new Village();
        ICarrier house = village.House();
        using var host = new Participant("P0", Session.Host(house, Passport.New("P0"), Villages.Table(2, 0, Map.PracticeEight), clock: () => now), BotLevel.Hard);
        using var guest = new Participant("P1", Session.Join(village.House(), new IPEndPoint(IPAddress.Loopback, house.Port), Passport.New("P1"), clock: () => now), BotLevel.Hard);
        void Lives(int length)
        {
            for (long end = now + length; now < end; now += 5)
            {
                host.Look(now, 1 << 20);
                guest.Look(now, 1 << 20);
                if (guest.Session is { Stage: Stage.Table, Table: { } table } && !table.Chairs[guest.Session.Chair].Ready) guest.Session.Wish(table.Chairs[guest.Session.Chair] with { Ready = true });
                if (host.Session.Stage == Stage.Table && host.Session.Table!.Chairs.All(c => c.Kind != ChairKind.Open)) host.Session.Start(5);
            }
        }
        Lives(15_000);
        new[] { host, guest }[who].Jam(hangs);
        Lives(hangs + 1000);
        int before = host.Match!.World.Tick;
        Lives(6000);
        Assert.InRange(host.Match.World.Tick - before, 108, 132); // 120 at normal speed
        Assert.DoesNotContain(host.Session.Persons, p => p.Presence == Presence.Slow);
    }

    [Theory]
    [InlineData(70), InlineData(100), InlineData(200)]
    public void A_computer_that_gets_quick_again_is_soon_at_full_speed_and_a_slow_one_does_not_swing(int takes)
    {
        long now = 0;
        var village = new Village();
        ICarrier house = village.House();
        using var host = new Participant("P0", Session.Host(house, Passport.New("P0"), Villages.Table(2, 0, Map.PracticeEight), clock: () => now), BotLevel.Hard);
        using var guest = new Participant("P1", Session.Join(village.House(), new IPEndPoint(IPAddress.Loopback, house.Port), Passport.New("P1"), clock: () => now), BotLevel.Hard);
        int Lives(int length)
        {
            int before = host.Match?.World.Tick ?? 0;
            for (long end = now + length; now < end; now += 5)
            {
                host.Look(now, 1 << 20);
                guest.Look(now, 1 << 20);
                if (guest.Session is { Stage: Stage.Table, Table: { } table } && !table.Chairs[guest.Session.Chair].Ready) guest.Session.Wish(table.Chairs[guest.Session.Chair] with { Ready = true });
                if (host.Session.Stage == Stage.Table && host.Session.Table!.Chairs.All(c => c.Kind != ChairKind.Open)) host.Session.Start(5);
            }
            return (host.Match?.World.Tick ?? 0) - before;
        }
        Lives(5_000);
        guest.TickTakes = takes;
        Lives(20_000);
        int[] every = [.. Enumerable.Range(0, 20).Select(_ => Lives(3000))]; // a minute, and 60 in each at normal speed
        double can = 3000.0 / takes;
        string told = $"{string.Join(" ", every)} of {can:F0}";
        Assert.True(every.Average() > 0.85 * can, told);
        Assert.True(every.Count(n => n < 0.6 * can || n > 1.3 * can) <= 3, told);
        guest.TickTakes = 0;
        Lives(5000);
        int after = Lives(4000);
        Assert.InRange(after, 74, 90); // 80 at normal speed
    }

    [Fact]
    public void One_slow_computer_makes_the_match_slower_and_loses_nobody()
    {
        string told = Villages.Play(3, 0, 1800, 9, Map.PracticeEight, new Weather(25, 20, 20, 0), 1, "100:crawl=1");
        Assert.StartsWith("ok", told);
        int lasts = int.Parse(System.Text.RegularExpressions.Regex.Match(told, @", (\d+) s, bytes").Groups[1].Value);
        Assert.InRange(lasts, 110, 150); // 90 at normal speed, and 124 is all that he can do
    }

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    public void Nobody_waits_for_a_word_that_waits_for_him(int who)
    {
        // He stands still for a moment and is far behind. When he has played all he got, the match has to go on, also when he tells it late.
        string told = Villages.Play(2, 0, 1000, 9, Map.PracticeEight, new Weather(25, 20, 20, 0), 1, $"100:late={who};200:jam={who}");
        Assert.StartsWith("ok", told);
        Assert.InRange(int.Parse(System.Text.RegularExpressions.Regex.Match(told, @", (\d+) s, bytes").Groups[1].Value), 50, 70);
    }

    [Fact]
    public void The_host_has_no_quicker_hands_than_the_others()
    {
        // What a player tells is the mean of his last few orders, and in one match that jumps. So: six matches.
        const int Matches = 6;
        var sums = new int[3];
        var all = new List<string>();
        for (int seed = 2; seed < 2 + Matches; seed++)
        {
            string told = Villages.Play(3, 0, 1800, seed, Map.PracticeEight, new Weather(45, 20, 20, 0), 1, "");
            Assert.StartsWith("ok", told);
            int[] delays = [.. System.Text.RegularExpressions.Regex.Match(told, @"delay ([\d ]+) ms").Groups[1].Value.Split(' ').Select(int.Parse)];
            for (int n = 0; n < sums.Length; n++) sums[n] += delays[n];
            all.Add(told);
            Assert.True(delays.Max() < 400, told);
        }
        Assert.True(sums.Max() - sums.Min() < 60 * Matches, string.Join("\n", all));
    }
}
