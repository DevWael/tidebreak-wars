using System.Net;
using System.Net.Sockets;
using TidebreakWars.Together;
using TidebreakWars.TogetherTest;
using Xunit;

namespace TidebreakWars.Rules.Tests;

/// <summary>Friends in many houses who find each other by a code: docs/far-friends.md. The routers, the internet and the phone book are in this program, on a clock of its own.</summary>
public class FarFriendsTests
{
    // --- The code ---

    [Fact]
    public void A_code_is_read_however_somebody_types_it()
    {
        for (int n = 0; n < 200; n++)
        {
            TableCode code = TableCode.Draw();
            string text = code.Text;
            foreach (string typed in new[] { text, text.ToLowerInvariant(), text.Replace("-", ""), text.Replace('-', ' '), $"  {text} ", $"Come and play: {text}!", $"تعالى نلعب {text}", $"the code is\n{text.ToLowerInvariant()}\nhurry up" })
                Assert.True(code.Is(TableCode.Read(typed)), typed);
        }
    }

    [Fact]
    public void One_wrong_letter_is_seen_at_once()
    {
        TableCode code = TableCode.Draw();
        string plain = code.Text.Replace("-", "");
        for (int at = 0; at < plain.Length; at++)
            foreach (char other in TableCode.Letters)
                if (other != plain[at]) Assert.Null(TableCode.Read(plain[..at] + other + plain[(at + 1)..]));
        Assert.True(TableCode.LooksLikeOne("KXQ7-M4TR-9WBO"));
        foreach (string other in new[] { "192.168.1.20", "192.168.1.20:47816", "2001:db8::1", "", "nour.example.org" }) { Assert.Null(TableCode.Read(other)); Assert.False(TableCode.LooksLikeOne(other)); }
        Assert.DoesNotContain(code.Text, $"{code}");
    }

    [Fact]
    public void No_letter_is_heard_twice()
    {
        var heard = new Heard();
        var dice = new Random(3);
        var known = new HashSet<ulong>();
        ulong top = 0;
        for (int n = 0; n < 50_000; n++)
        {
            ulong number = dice.Next(500) == 0 ? top + (ulong)dice.Next(3000) : top + (ulong)dice.Next(40) is var far && far > 30 ? far - 30 : far;
            bool old = number + 960 < top;
            Assert.Equal(known.Contains(number) || heard.Knows(number) && old, heard.Knows(number));
            if (heard.Knows(number)) continue;
            heard.Add(number);
            known.Add(number);
            Assert.True(heard.Knows(number));
            top = Math.Max(top, number + 1);
        }
    }

    // --- Who meets ---

    [Theory]
    [InlineData("usual", "usual", true)]
    [InlineData("usual", "provider", true)]
    [InlineData("provider", "usual", true)]
    [InlineData("each", "known", true)]
    [InlineData("wide", "each", true)]
    [InlineData("counting", "usual", true)]
    [InlineData("each, IPv6", "usual, IPv6", true)]
    [InlineData("each", "usual", false)]
    [InlineData("deaf", "open", false)]
    public void Two_friends_behind_these_routers(string one, string other, bool meet)
    {
        (long after, string[] notes, long letters) = FarPairs.Meet(FarPairs.Houses.First(h => h.Name == one), FarPairs.Houses.First(h => h.Name == other), 3);
        string told = string.Join("\n", notes);
        Assert.True(meet ? after is >= 0 and < 12_000 : after < 0, $"{after}\n{told}");
        Assert.InRange(letters, 0, 400);                            // few questions
        Assert.DoesNotMatch(@"\d+\.\d+\.\d+\.\d+", told);           // no address in full
    }

    [Theory]
    [InlineData("usual:0,1;usual:2;provider:3", "1000:leave=0;2000:crash=3;2400:back=3")]
    [InlineData("usual:0,1;each:2;wide:3", "1000:cut=2;1030:mend=2;2000:leave=0")]
    [InlineData("usual:0,1;usual:2;provider:3", "600:cut=2;1000:mend=2;1100:reunite=2")]
    public void Near_and_far_in_one_match(string homes, string story)
    {
        Villages.Homes = homes;
        try { Assert.StartsWith("ok", Villages.Play(4, 0, 2600, 4, Map.PracticeEight, new Weather(50, 20, 20, 0), 2, story)); }
        finally { Villages.Homes = ""; }
    }

    // --- Two groups, and strangers ---

    private long _now;
    private readonly Town _town;
    private readonly string[] _roots;
    public FarFriendsTests() { _town = new Town(() => _now, 9); _roots = BookNode.In(_town, seed: 9).Roots; }

    private FarCarrier Way(Town.House house, TableCode code) { code.Keys.Wait(); ICarrier inner = house.Computer(out FarSettings settings, _roots); return new FarCarrier(inner, code, () => _now, settings); }
    private Session Host(Town.House house, TableCode code, string name) => Session.Host(Way(house, code), Passport.New(name), Villages.Table(3, 0, "Storm Coast"), clock: () => _now, rules: 1);
    private Session Guest(Town.House house, TableCode code, string name) => Session.Join(Way(house, code), Passport.New(name), clock: () => _now, rules: 1);
    private void Go(int milliseconds, params Session[] all) { for (long end = _now + milliseconds; _now < end; _now += 5) { _town.Look(); foreach (Session one in all) one.Look(); } }
    private static string[] Names(Session one) => [.. one.Table!.Chairs.Where(c => c.Kind == ChairKind.Person).Select(c => c.Name)];

    [Fact]
    public void Two_groups_in_one_house_never_see_each_other()
    {
        Town.House home = _town.Build(RouterKind.Usual), far = _town.Build(RouterKind.Usual);
        TableCode one = TableCode.Draw(), two = TableCode.Draw();
        Session[] all = [Host(home, one, "Nour"), Host(home, two, "Lena"), Guest(far, one, "Sami"), Guest(far, two, "Mei")];
        Go(12_000, all);
        Assert.Equal(["Nour", "Sami"], Names(all[0]));
        Assert.Equal(["Nour", "Sami"], Names(all[2]));
        Assert.Equal(["Lena", "Mei"], Names(all[1]));
        Assert.Equal(["Lena", "Mei"], Names(all[3]));
        foreach (Session session in all) session.Dispose();
    }

    [Fact]
    public void A_code_that_nobody_has_open_is_told_in_twenty_seconds()
    {
        Session guest = Guest(_town.Build(RouterKind.Usual), TableCode.Draw(), "Sami");
        Go(19_000, guest);
        Assert.Equal(Stage.Knocking, guest.Stage);
        Go(1500, guest);
        Assert.Equal((Stage.Refused, Refusal.Nobody), (guest.Stage, guest.Refusal));
    }

    [Fact]
    public void The_phone_book_is_closed_when_the_table_is_full()
    {
        Town.House home = _town.Build(RouterKind.Open);
        TableCode code = TableCode.Draw();
        Session host = Session.Host(Way(home, code), Passport.New("Nour"), Villages.Table(2, 0, "Storm Coast"), clock: () => _now, rules: 1), guest = Guest(_town.Build(RouterKind.Open), code, "Sami");
        Go(8000, host, guest);
        Assert.Equal(2, Names(host).Length);
        Assert.Contains("phone book: closed", string.Join("\n", host.FarReport()));
        Assert.Contains("phone book: closed", string.Join("\n", guest.FarReport()));
        host.Dispose();
        guest.Dispose();
    }

    [Fact]
    public void Somebody_without_the_code_hears_nothing_and_disturbs_nobody()
    {
        TableCode code = TableCode.Draw();
        Town.House home = _town.Build(RouterKind.Open), far = _town.Build(RouterKind.Open);
        Session host = Host(home, code, "Nour"), guest = Guest(far, code, "Sami");
        IPAddress[] before = [.. _town.Internet.At.Keys];
        using ICarrier spy = _town.Build(RouterKind.Open).Computer(out _, _roots);
        Go(8000, host, guest);
        Assert.Equal(2, Names(host).Length);
        IPEndPoint at = new(IPAddress.Parse("0.0.0.0"), 47816);
        foreach (IPAddress one in before) // everybody of this internet is knocked at
        {
            at = new IPEndPoint(one, 47816);
            var dice = new Random(7);
            for (int n = 0; n < 400; n++)
            {
                var letter = new byte[n % 4 == 0 ? 130 : dice.Next(1, 1400)];
                dice.NextBytes(letter);
                letter[0] = (n % 6) switch { 0 => 0xE1, 1 => 0xE2, 2 => (byte)'d', 3 => (byte)'T', _ => letter[0] };
                spy.Send(at, letter);
            }
            spy.Send(at, FarCarrier.AskForCode(1).Written);          // only the house is told the code
            spy.Send(at, new Parcel().Raw(Link.Mark).Byte((byte)Letter.Hello).Long(1).Long(1).Written);
        }
        Go(3000, host, guest);
        Assert.True(spy.Receive(new byte[2048], out IPEndPoint who) == -1, $"{who}\n{string.Join("\n", host.FarReport().Concat(guest.FarReport()))}");
        Assert.Equal(2, Names(host).Length);
        host.Dispose();
        guest.Dispose();
    }

    [Fact]
    public void Letters_that_are_sent_again_or_changed_do_nothing()
    {
        TableCode code = TableCode.Draw();
        code.Keys.Wait();
        var village = new Village();
        var thief = new Thief(village.House());
        using var one = new FarCarrier(thief, code, () => _now, new FarSettings());
        ICarrier house = village.House();
        using var other = new FarCarrier(house, code, () => _now, new FarSettings(), [new IPEndPoint(IPAddress.Loopback, one.Port)]);
        var box = new byte[2048];
        void Pass(int milliseconds) { for (long end = _now + milliseconds; _now < end; _now += 5) { while (one.Receive(box, out _) >= 0) { } while (other.Receive(box, out _) >= 0) { } } }
        Pass(1000);
        Assert.True(one.IsReached(other.Me) && other.IsReached(one.Me));
        thief.Taken.Clear();
        one.Send(other.Me, "first"u8);
        byte[] letter = Assert.Single(thief.Taken).Letter;
        int length = other.Receive(box, out IPEndPoint from);
        Assert.Equal("first", System.Text.Encoding.ASCII.GetString(box, 0, length));
        Assert.Equal(one.Me, from);
        var way = new IPEndPoint(IPAddress.Loopback, house.Port);
        thief.Send(way, letter);                                    // once more
        for (int n = 0; n < letter.Length; n++) { byte[] bad = [.. letter]; bad[n] ^= 1; bad[9] += 50; thief.Send(way, bad); bad[9] -= 50; thief.Send(way, bad); }
        Assert.Equal(-1, other.Receive(box, out _));
        one.Send(other.Me, "second"u8);
        Assert.Equal(6, other.Receive(box, out _));
    }

    private sealed class Thief(ICarrier inner) : ICarrier
    {
        public readonly List<(IPEndPoint To, byte[] Letter)> Taken = [];
        public int Port => inner.Port;
        public void Send(IPEndPoint to, ReadOnlySpan<byte> letter) { Taken.Add((to, letter.ToArray())); inner.Send(to, letter); }
        public int Receive(Span<byte> into, out IPEndPoint from) => inner.Receive(into, out from);
        public void Dispose() => inner.Dispose();
    }

    [Fact]
    public void Broken_answers_of_the_phone_book_do_no_harm()
    {
        var dice = new Random(11);
        byte[] good = Ben.Write(new (string, object)[] { ("ip", new byte[6]), ("r", new (string, object)[] { ("id", new byte[20]), ("nodes", new byte[52]), ("token", "abc"), ("values", new object[] { new byte[6], new byte[5] }) }), ("t", "aaaa"), ("y", "r") });
        Assert.NotNull(Ben.Read(good));
        for (int n = 0; n < 200_000; n++)
        {
            byte[] bad = [.. good];
            for (int k = dice.Next(1, 6); k > 0; k--) bad[dice.Next(bad.Length)] = (byte)(dice.Next(3) == 0 ? dice.Next(256) : "0123456789:iled"[dice.Next(15)]);
            _ = Ben.Read(bad.AsSpan(0, dice.Next(bad.Length + 1)));
        }
        _ = Ben.Read(System.Text.Encoding.ASCII.GetBytes(new string('l', 60_000)));
        _ = Ben.Read(System.Text.Encoding.ASCII.GetBytes("d" + string.Concat(Enumerable.Repeat("1:ai1e", 9000)) + "e"));
    }

    [Fact]
    public void A_recorded_knock_gets_one_answer_and_leaves_nothing()
    {
        TableCode code = TableCode.Draw();
        code.Keys.Wait();
        var village = new Village();
        var thief = new Thief(village.House());
        using var one = new FarCarrier(thief, code, () => _now, new FarSettings(), [new IPEndPoint(IPAddress.Loopback, 2)]);
        var box = new byte[2048];
        ICarrier house = village.House();
        _now += 100;
        one.Receive(box, out _);                                    // the first knock, and nobody is there yet
        byte[] knock = Assert.Single(thief.Taken).Letter;
        using var other = new FarCarrier(house, code, () => _now, new FarSettings());
        using ICarrier spy = village.House();
        other.Receive(box, out _);
        for (int n = 0; n < 50; n++) { spy.Send(new IPEndPoint(IPAddress.Loopback, 2), knock); other.Receive(box, out _); _now += 100; }
        int answers = 0;
        while (spy.Receive(box, out _) is > 0 and var length) { answers++; Assert.True(length <= knock.Length); }
        Assert.InRange(answers, 1, 50);
        Assert.Equal(FarStage.Asks, other.Stage);                   // nobody is known by it
    }

    [Fact]
    public void Whoever_has_become_the_host_is_found_by_the_one_who_comes_back()
    {
        Town.House home = _town.Build(RouterKind.Usual), far = _town.Build(RouterKind.Usual), other = _town.Build(RouterKind.Usual);
        TableCode code = TableCode.Draw();
        using FarCarrier guest = Way(far, code);
        (guest.Seeks, guest.Leads) = (true, false);
        var box = new byte[2048];
        void Pass(int milliseconds, params FarCarrier[] all) { for (long end = _now + milliseconds; _now < end; _now += 5) { _town.Look(); foreach (FarCarrier one in all) while (one.Receive(box, out _) >= 0) { } } }
        Pass(7000, guest);                                          // he looks for the host who has died
        (guest.Leads, guest.MissesHost) = (true, true);             // and goes on in his place
        Pass(3000, guest);
        using FarCarrier back = Way(home, code);
        back.Seeks = true;
        Pass(15_000, guest, back);
        Assert.Equal(guest.Me, back.Host);
        // Two who both lead find each other too: each has opened his own save.
        using FarCarrier second = Way(other, code);
        (second.Seeks, second.Leads, second.MissesHost) = (true, true, true);
        Pass(15_000, guest, second);
        Assert.Contains(guest.Me, second.OtherHosts);
    }

    // --- In the house ---

    [Fact]
    public void A_table_only_with_the_code_stands_in_no_list_and_answers_who_has_it()
    {
        int port = 48_600 + Random.Shared.Next(300);
        TableCode code = TableCode.Draw();
        code.Keys.Wait();
        using Session host = Session.Host(new FarCarrier(new UdpCarrier(onlyHere: true), code, settings: new FarSettings()), Passport.New("Nour"), Villages.Table(2, 0, "Storm Coast"), rules: 7);
        using var door = new HouseDoor(host, port);
        using var search = new HouseSearch(Passport.New("Sami"), port);
        host.Near = false;
        for (int n = 0; n < 60; n++) { search.Look(); door.Look(); host.Look(); Thread.Sleep(10); }
        Assert.Empty(search.Found);
        using (Session guest = Session.Join(new FarCarrier(new UdpCarrier(onlyHere: true), code, settings: new FarSettings { CallsHouse = true, HousePort = port }), Passport.New("Sami"), rules: 7))
        {
            for (int n = 0; n < 500 && guest.Stage != Stage.Table; n++) { guest.Look(); door.Look(); host.Look(); Thread.Sleep(10); }
            Assert.Equal(Stage.Table, guest.Stage);
        }
        host.Near = true;
        for (int n = 0; n < 300 && search.Found.Count == 0; n++) { search.Look(); door.Look(); host.Look(); Thread.Sleep(10); }
        Assert.True(Assert.Single(search.Found).Coded);
    }

    [Fact]
    public async Task Whoever_types_an_address_in_the_house_is_told_the_code()
    {
        TableCode code = TableCode.Draw();
        using Session host = Session.Host(new FarCarrier(new UdpCarrier(onlyHere: true), code, settings: new FarSettings()) { Near = true }, Passport.New("Nour"), Villages.Table(2, 0, "Storm Coast"), rules: 7);
        await code.Keys;
        host.Look();
        host.Breathe();
        var at = new IPEndPoint(IPAddress.Loopback, host.Port);
        Assert.True(code.Is(await HouseCall.AskCode(at)));
        // Now only with the code: whoever was told the old one and does not sit here has nothing.
        host.Near = false;
        Assert.False(code.Is(host.Code));
        await host.Code!.Keys;
        Assert.Null(await HouseCall.AskCode(at));
        TableCode now = host.Code;
        host.Near = true;
        host.Near = false;
        Assert.True(now.Is(host.Code)); // nobody was told this one
    }
}
