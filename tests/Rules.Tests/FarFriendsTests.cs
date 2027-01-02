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
    public void A_code_has_six_digits_with_a_rhythm()
    {
        Assert.Equal(296, Enumerable.Range(0, 1000).Count(n => TableCode.HasRhythm($"{n:000}")));
        foreach (string group in new[] { "772", "288", "474", "555", "234", "876", "012", "000" }) Assert.True(TableCode.HasRhythm(group), group);
        foreach (string group in new[] { "135", "902", "790", "241", "77", "7722", "" }) Assert.False(TableCode.HasRhythm(group), group);
        var drawn = new HashSet<string>();
        for (int n = 0; n < 2000; n++) { string text = TableCode.Draw().Text; Assert.Matches(@"^\d{3} \d{3}$", text); Assert.True(TableCode.HasRhythm(text[..3]) && TableCode.HasRhythm(text[4..])); drawn.Add(text); }
        Assert.True(drawn.Count > 1800, $"{drawn.Count}");
        Assert.DoesNotContain(TableCode.Draw().Text, $"{TableCode.Draw()}");
    }

    [Theory]
    [InlineData("772 234")]
    [InlineData("772234")]
    [InlineData(" 772-234 ")]
    [InlineData("77 22 34")]
    [InlineData("٧٧٢ ٢٣٤")]
    [InlineData("۷۷۲۲۳۴")]
    [InlineData("come and play: 772 234!")]
    [InlineData("come at 8 772 234")]
    [InlineData("at 20:30 772 234")]
    [InlineData("تعالى نلعب \u200f772\u00a0234\u200e بسرعة")]
    [InlineData("call me +20 100 772 2341 or\n772 234\nhurry up")]
    [InlineData("\u2066772 234\u2069")]
    public void A_code_is_read_however_somebody_sends_it(string text) => Assert.Equal("772 234", TableCode.Read(text)?.Text);

    [Theory]
    [InlineData("")]
    [InlineData("772 23")]
    [InlineData("772 2345")]
    [InlineData("772 235")]                                         // a group without a rhythm is a typing mistake
    [InlineData("call +20 100 772 234")]
    [InlineData("+1 772 234 5566")]
    [InlineData("0100 772 234")]
    [InlineData("772 234 788")]
    [InlineData("on 2027-01-02")]
    [InlineData("192.168.1.20")]
    [InlineData("192.168.1.20:47816")]
    [InlineData("order no. AB772234")]
    public void This_is_no_code(string text) => Assert.Null(TableCode.Read(text));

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
        Assert.StartsWith("ok", Villages.Play(4, 0, 2600, 4, Map.PracticeEight, new Weather(50, 20, 20, 0), 2, story, far: homes));
    }

    // --- Two groups, and strangers ---

    private long _now;
    private readonly Town _town;
    private readonly string[] _roots;
    public FarFriendsTests() { _town = new Town(() => _now, 9); _roots = BookNode.In(_town, seed: 9).Roots; }

    private FarCarrier Way(Town.House house, TableCode code) { code.Make(); ICarrier inner = house.Computer(out FarSettings settings, _roots); return new FarCarrier(inner, code, () => _now, settings); }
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
        code.Make();
        var village = new Village();
        var thief = new Thief(village.House());
        using var one = new FarCarrier(thief, code, () => _now, new FarSettings { LetsAllIn = true }) { Leads = true };
        ICarrier house = village.House();
        using var other = new FarCarrier(house, code, () => _now, new FarSettings { LetsAllIn = true }, [new IPEndPoint(IPAddress.Loopback, one.Port)]);
        var box = new byte[2048];
        void Pass(int milliseconds) { for (long end = _now + milliseconds; _now < end; _now += 5) { while (one.Receive(box, out _) >= 0) { } while (other.Receive(box, out _) >= 0) { } } }
        Pass(3000);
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
        code.Make();
        var village = new Village();
        var thief = new Thief(village.House());
        using var one = new FarCarrier(thief, code, () => _now, new FarSettings { LetsAllIn = true }, [new IPEndPoint(IPAddress.Loopback, 2)]);
        var box = new byte[2048];
        ICarrier house = village.House();
        _now += 100;
        one.Receive(box, out _);                                    // the first knock, and nobody is there yet
        byte[] knock = Assert.Single(thief.Taken).Letter;
        using var other = new FarCarrier(house, code, () => _now, new FarSettings { LetsAllIn = true });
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

    // --- The door ---

    private sealed record Player(string Name) { public readonly FarSelf Self = FarSelf.New(); public readonly FarGuests Guests = new(); public readonly Passport Pass = Passport.New(Name); }
    private FarCarrier Way(Town.House house, TableCode code, Player who, int day = 0, bool checks = false)
    {
        int today = TableCode.Today + day;
        code.Keys(today).Wait();
        ICarrier inner = house.Computer(out FarSettings settings, _roots);
        return new FarCarrier(inner, code, () => _now, settings with { LetsAllIn = false, Self = who.Self, Guests = who.Guests, Today = today }) { Checks = checks };
    }
    private Session Host(Town.House house, TableCode code, Player who, int day = 0) => Session.Host(Way(house, code, who, day), who.Pass, Villages.Table(4, 0, "Storm Coast"), clock: () => _now, rules: 1);
    private Session Guest(Town.House house, TableCode code, Player who, int day = 0) => Session.Join(Way(house, code, who, day), who.Pass, clock: () => _now, rules: 1);

    [Fact]
    public void Whoever_is_new_knocks_and_comes_in_by_himself_the_next_time()
    {
        Town.House home = _town.Build(RouterKind.Usual), far = _town.Build(RouterKind.Usual), third = _town.Build(RouterKind.Usual);
        TableCode code = TableCode.Draw();
        Player nour = new("Nour"), sami = new("Sami"), lena = new("Lena");
        Session host = Host(home, code, nour), guest = Guest(far, code, sami);
        Go(8000, host, guest);
        FarKnock knock = Assert.Single(host.Knocks);
        Assert.Equal(("Sami", KnockKind.New), (knock.Name, knock.Kind));
        Assert.Equal(("Nour", false), (guest.AtDoor?.Host, guest.AtDoor?.OtherKey));
        Go(60_000, host, guest);                                    // the host is in no hurry
        Assert.Equal(Stage.Knocking, guest.Stage);
        Assert.Equal(["Nour"], Names(host));
        host.Answer(knock, true);
        Go(1500, host, guest);
        Assert.Equal(["Nour", "Sami"], Names(guest));
        Assert.Empty(host.Knocks);
        // Somebody else knocks: he hears of nobody but the host, and nobody hears of him.
        Session other = Guest(third, code, lena);
        Go(10_000, host, guest, other);
        Assert.Equal("Lena", Assert.Single(host.Knocks).Name);
        Assert.Single(other.FarReport(), line => line.StartsWith("friend") && !line.Contains("through"));
        Assert.Single(guest.FarReport(), line => line.StartsWith("friend") && !line.Contains("through"));
        host.Answer(host.Knocks[0], true);
        Go(4000, host, guest, other);
        Assert.Equal(["Nour", "Sami", "Lena"], Names(other));
        Assert.Equal(2, other.FarReport().Count(line => line.StartsWith("friend") && line.Contains("is reached"))); // and now everybody has a way to everybody
        foreach (Session one in new[] { host, guest, other }) one.Dispose();
        // The next evening, with another code, and the other way round.
        TableCode next = TableCode.Draw();
        host = Host(home, next, nour); guest = Guest(far, next, sami);
        Go(8000, host, guest);
        Assert.Equal(["Nour", "Sami"], Names(host));
        host.Dispose(); guest.Dispose();
        TableCode last = TableCode.Draw();
        host = Host(far, last, sami); guest = Guest(home, last, nour);
        Go(8000, host, guest);
        host.Answer(Assert.Single(host.Knocks), true);              // he has only sat at Nour's table, and nobody was let in here
        Go(2000, host, guest);
        Assert.Equal(["Sami", "Nour"], Names(host));
        host.Dispose(); guest.Dispose();
    }

    [Fact]
    public void A_no_holds_for_the_evening_and_many_of_them_shut_the_door()
    {
        Town.House home = _town.Build(RouterKind.Open), far = _town.Build(RouterKind.Usual);
        TableCode code = TableCode.Draw();
        Player nour = new("Nour"), sami = new("Sami");
        Session host = Host(home, code, nour), guest = Guest(far, code, sami);
        Go(6000, host, guest);
        host.Answer(Assert.Single(host.Knocks), false);
        Go(1500, host, guest);
        Assert.Equal((Stage.Refused, Refusal.NotLetIn), (guest.Stage, guest.Refusal));
        guest.Dispose();
        // The same one again, and another name and key from the same address: the host is not asked.
        foreach (Player who in new[] { sami, new Player("Samir") })
        {
            guest = Guest(far, code, who);
            for (int n = 0; n < 20; n++) { Go(400, host, guest); Assert.Empty(host.Knocks); }
            Assert.Equal(Refusal.NotLetIn, guest.Refusal);
            guest.Dispose();
        }
        for (int n = 0; n < 4; n++)
        {
            Assert.False(host.OnlyKnown);
            guest = Guest(_town.Build(RouterKind.Open), code, new Player($"Guest {n}"));
            Go(6000, host, guest);
            host.Answer(Assert.Single(host.Knocks), false);
            Go(1000, host, guest);
            guest.Dispose();
        }
        Assert.True(host.OnlyKnown);
        guest = Guest(_town.Build(RouterKind.Open), code, new Player("Mei"));
        Go(6000, host, guest);
        Assert.Empty(host.Knocks);
        Assert.Equal(Refusal.NotLetIn, guest.Refusal);
        guest.Dispose();
        host.OpenAgain();
        guest = Guest(_town.Build(RouterKind.Open), code, new Player("Mei"));
        Go(6000, host, guest);
        Assert.Single(host.Knocks);
        guest.Dispose(); host.Dispose();
    }

    [Fact]
    public void At_most_three_wait_at_the_door()
    {
        TableCode code = TableCode.Draw();
        Session host = Host(_town.Build(RouterKind.Open), code, new Player("Nour"));
        Session[] all = [.. Enumerable.Range(0, 5).Select(n => Guest(_town.Build(RouterKind.Open), code, new Player($"Guest {n}")))];
        Go(8000, [host, .. all]);
        Assert.Equal(3, host.Knocks.Length);
        host.Answer(host.Knocks[0], true);
        Go(1000, [host, .. all]);
        Assert.Equal(3, host.Knocks.Length);
        foreach (Session one in all) one.Dispose();
        Go(4000, host);
        Assert.Empty(host.Knocks);                                  // they have gone
        host.Dispose();
    }

    [Fact]
    public void A_known_name_with_another_key_is_told()
    {
        Town.House home = _town.Build(RouterKind.Open), far = _town.Build(RouterKind.Open);
        TableCode code = TableCode.Draw();
        Player nour = new("Nour"), sami = new("Sami"), liar = new("sami");
        nour.Guests.Keep(sami.Self.Print, "Sami", true);
        Session host = Host(home, code, nour), guest = Guest(far, code, liar);
        Go(6000, host, guest);
        Assert.Equal(KnockKind.OtherKey, Assert.Single(host.Knocks).Kind);
        host.Dispose(); guest.Dispose();
        // What is kept can be read again, and nothing else can.
        var again = new FarGuests { Kept = [.. nour.Guests.Kept, "x", "", "0 in - Name", $"{new string('Z', 32)} in - Name"] };
        Assert.Equal(nour.Guests.Kept, again.Kept);
        Assert.True(again.MayCome(sami.Self.Print));
        Assert.Equal(sami.Self.Print, FarSelf.From(sami.Self.Kept)!.Print);
        Assert.Null(FarSelf.From("nonsense"));
    }

    [Fact]
    public void Two_tables_with_one_code_and_the_guest_says_which()
    {
        TableCode code = TableCode.Draw();
        Player nour = new("Nour"), lena = new("Lena"), sami = new("Sami");
        Session one = Host(_town.Build(RouterKind.Usual), code, nour), two = Host(_town.Build(RouterKind.Usual), code, lena), guest = Guest(_town.Build(RouterKind.Usual), code, sami);
        Go(9000, one, two, guest);
        if (guest.AtDoor == null)
        {
            Assert.Equal(["Lena", "Nour"], guest.Choices.Select(c => c.Host).Order());
            Assert.Empty(one.Knocks.Concat(two.Knocks));            // he has not said his name to anybody yet
            guest.Choose(guest.Choices.Single(c => c.Host == "Lena"));
            Go(1500, one, two, guest);
            Assert.Empty(one.Knocks);
            two.Answer(Assert.Single(two.Knocks), true);
            Go(1500, one, two, guest);
            Assert.Equal(["Lena", "Sami"], Names(guest));
            Assert.Equal(["Nour"], Names(one));
        }
        foreach (Session session in new[] { one, two, guest }) session.Dispose();
    }

    [Fact]
    public void A_code_that_somebody_else_has_is_drawn_anew_and_a_new_one_reaches_the_guests()
    {
        TableCode code = TableCode.Draw();
        Player nour = new("Nour"), lena = new("Lena"), sami = new("Sami");
        Session one = Host(_town.Build(RouterKind.Usual), code, nour);
        Go(6000, one);
        Session two = Session.Host(Way(_town.Build(RouterKind.Usual), code, lena, checks: true), lena.Pass, Villages.Table(4, 0, "Storm Coast"), clock: () => _now, rules: 1);
        Assert.False(two.IsCodeReady);
        for (int n = 0; n < 9000 && !two.IsCodeReady; n++) { Go(5, one, two); Thread.Sleep(1); } // the keys are made on the clock of the wall
        Assert.True(two.IsCodeReady);
        Assert.False(code.Is(two.Code));
        two.Code!.Make();
        Session guest = Guest(_town.Build(RouterKind.Usual), two.Code!, sami);
        Go(8000, one, two, guest);
        two.Answer(Assert.Single(two.Knocks), true);
        Go(2000, one, two, guest);
        two.NewCode();
        two.Code!.Make();
        for (int n = 0; n < 9000 && !two.IsCodeReady; n++) { Go(5, one, two, guest); Thread.Sleep(1); }
        Go(2500, one, two, guest);
        Assert.True(two.Code!.Is(guest.Code));
        Assert.Equal(["Lena", "Sami"], Names(guest));
        foreach (Session session in new[] { one, two, guest }) session.Dispose();
    }

    [Fact]
    public void A_false_host_is_not_taken_for_a_friend()
    {
        TableCode code = TableCode.Draw();
        Player nour = new("Nour"), liar = new("Nour"), sami = new("Sami");
        sami.Guests.Keep(nour.Self.Print, "Nour", true);
        Session host = Host(_town.Build(RouterKind.Open), code, liar), guest = Guest(_town.Build(RouterKind.Usual), code, sami);
        Go(15_000, host, guest);
        Assert.Empty(host.Knocks);                                  // he has not heard who the guest is
        Assert.Equal(("Nour", true), (Assert.Single(guest.Choices).Host, guest.Choices[0].OtherKey));
        Session right = Host(_town.Build(RouterKind.Usual), code, nour);
        Go(9000, host, guest, right);
        Assert.Equal("Nour", guest.AtDoor?.Host ?? guest.Table?.Chairs[0].Name); // the right one has his key
        Assert.Single(right.Knocks);
        foreach (Session one in new[] { host, guest, right }) one.Dispose();
    }

    [Fact]
    public void Strangers_who_fill_the_door_put_nobody_out()
    {
        TableCode code = TableCode.Draw();
        Player nour = new("Nour"), sami = new("Sami"), lena = new("Lena");
        nour.Guests.Keep(sami.Self.Print, "Sami", true);
        nour.Guests.Keep(lena.Self.Print, "Lena", true);
        Town.House home = _town.Build(RouterKind.Open);
        Session host = Host(home, code, nour), guest = Guest(_town.Build(RouterKind.Open), code, sami);
        Go(6000, host, guest);
        Assert.Equal(2, Names(host).Length);
        List<Session> all = [host, guest];
        for (int n = 0; n < 24; n++) { all.Add(Guest(_town.Build(RouterKind.Open), code, new Player($"Guest {n}"))); Go(300, [.. all]); }
        Go(6000, [.. all]);
        Assert.Equal(3, host.Knocks.Length);
        Assert.Equal(["Nour", "Sami"], Names(guest));
        host.Answer(host.Knocks[0], false);
        Session friend = Guest(_town.Build(RouterKind.Open), code, lena);
        all.Add(friend);
        Go(15_000, [.. all]);
        Assert.Contains("Lena", Names(host));                       // a known friend comes in all the same
        // And when the host has gone nobody of them is taken for the next one.
        host.Dispose();
        all.Remove(host);
        Go(30_000, [.. all]);
        Assert.DoesNotContain(new[] { guest, friend }.Where(s => s.Stage == Stage.Table).SelectMany(Names), name => name.StartsWith("Guest"));
        Assert.All(new[] { guest, friend }, s => Assert.Null(s.AtDoor));
        foreach (Session one in all) one.Dispose();
    }

    [Fact]
    public void A_no_is_for_all_who_wait_behind_him_at_the_same_address()
    {
        TableCode code = TableCode.Draw();
        Town.House far = _town.Build(RouterKind.Usual);
        Session host = Host(_town.Build(RouterKind.Open), code, new Player("Nour"));
        Session[] all = [host, .. Enumerable.Range(0, 3).Select(n => Guest(far, code, new Player($"Guest {n}")))];
        Go(9000, all);
        host.Answer(Assert.Single(host.Knocks), false);
        Go(3000, all);
        Assert.Empty(host.Knocks);
        foreach (Session one in all) one.Dispose();
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(1)]
    public void A_clock_that_is_a_day_wrong_keeps_nobody_out(int day)
    {
        TableCode code = TableCode.Draw();
        Session host = Host(_town.Build(RouterKind.Usual), code, new Player("Nour")), guest = Guest(_town.Build(RouterKind.Usual), code, new Player("Sami"), day);
        Go(7000, host, guest);
        code.Others(TableCode.Today).Wait();                        // the names of the other days are made on the clock of the wall
        code.Others(TableCode.Today + day).Wait();
        for (int n = 0; n < 40 && host.Knocks.Length == 0; n++) { Go(400, host, guest); Thread.Sleep(50); }
        Assert.Single(host.Knocks);
        host.Dispose(); guest.Dispose();
    }

    [Fact]
    public void Friends_find_each_other_again_without_a_code_until_one_is_sent_away()
    {
        Town.House home = _town.Build(RouterKind.Usual), far = _town.Build(RouterKind.Usual);
        Player nour = new("Nour"), sami = new("Sami");
        TableCode code = TableCode.Draw(), next = TableCode.Draw();
        Session host = Host(home, code, nour), guest = Guest(far, code, sami);
        Go(8000, host, guest);
        host.Answer(Assert.Single(host.Knocks), true);
        Go(2000, host, guest);
        host.Dispose(); guest.Dispose();
        var kept = new FarGuests { Kept = sami.Guests.Kept };       // as it is read from the file the next day
        (string name, TableCode way) = Assert.Single(kept.Tables);
        Assert.Equal(("Nour", ""), (name, way.Text));
        host = Host(home, next, nour); guest = Guest(far, way, sami);
        Assert.Null(guest.Code);
        Go(8000, host, guest);
        Assert.Equal(["Nour", "Sami"], Names(guest));
        Assert.True(next.Is(guest.Code));                           // and now he can tell it to others
        // The host sends him away: what he knows leads nowhere any more, and a stranger with the code is no friend.
        host.SetChair(1, new Chair(ChairKind.Open, 1));
        Go(5000, host, guest);
        Assert.Equal(Refusal.SentAway, guest.Refusal);
        guest.Dispose(); host.Dispose();
        host = Host(home, next, nour); guest = Guest(far, way, sami);
        Go(47_000, host, guest);
        Assert.Equal(Stage.Refused, guest.Stage);                   // the old entry still stands in the book, but nobody answers
        Assert.Empty(host.Knocks);
        host.Dispose(); guest.Dispose();
    }

    [Fact]
    public void A_friend_comes_into_a_match_that_runs_and_takes_the_army_that_he_chooses()
    {
        TableCode code = TableCode.Draw();
        Town.House far = _town.Build(RouterKind.Usual);
        Player sami = new("Sami");
        Session host = Session.Host(Way(_town.Build(RouterKind.Usual), code, new Player("Nour")), Passport.New("Nour"), Villages.Table(1, 3, Map.PracticeEight), clock: () => _now, rules: 1);
        using var one = new Participant("Nour", host, BotLevel.Easy);
        List<Participant> all = [one];
        void Play(int milliseconds) { for (long end = _now + milliseconds; _now < end; _now += 5) { _town.Look(); foreach (Participant each in all) each.Look(_now, 1_000_000); } }
        Play(3000);
        Assert.True(host.Start(5));
        Play(25_000);
        Participant Comes() { var who = new Participant("Sami", Guest(far, code, sami), BotLevel.Easy); all.Add(who); return who; }
        // The host packs the match beside the game, on the clock of the wall: so what counts is that it has arrived, not how long the clock of the test has run.
        void Arrives(Participant who)
        {
            var wall = System.Diagnostics.Stopwatch.StartNew();
            while (who.Session.Stage != Stage.Playing && wall.Elapsed.TotalSeconds < 90) { Play(20); Thread.Sleep(20); }
            Assert.True(who.Session.Stage == Stage.Playing, $"{who.Session.Stage}: {string.Join(" | ", who.Session.Log.TakeLast(8))} || {string.Join(" | ", host.Log.TakeLast(8))}");
            Play(1000);
        }
        Participant late = Comes();
        Play(9000);
        host.Answer(Assert.Single(host.Knocks), true);
        Arrives(late);
        Assert.True(late.Session.Watches);
        Assert.Equal([1, 2, 3], late.Session.FreeArmies);
        late.Session.Ask(3);
        Play(1500);
        Assert.Equal((false, 3), (late.Session.Watches, late.Session.Player)); // he was let in, so nobody is asked once more
        Assert.False(host.PersonOf(3)!.Presence == Presence.Led);
        // He goes, a computer leads on, and he comes back: now only an army of the side that he has seen.
        all.Remove(late);
        late.Session.Dispose();
        Play(4000);
        Assert.Contains(3, host.FreeArmies);
        late = Comes();
        Arrives(late);
        if (late.Session.Watches)
        {
            late.Session.Ask(2);
            Play(1500);
            Assert.True(late.Session.Watches);
            late.Session.Ask(1);
            Play(1500);
        }
        Assert.Contains(late.Session.Player, new[] { 1, 3 });
        Assert.Equal(one.Match!.World.Tick / 400, late.Match!.World.Tick / 400);
        foreach (Participant each in all) each.Session.Dispose();
    }

    [Fact]
    public void Whoever_does_not_get_through_is_helped_only_when_the_host_agrees()
    {
        TableCode code = TableCode.Draw();
        Player nour = new("Nour"), lena = new("Lena"), sami = new("Sami");
        nour.Guests.Keep(lena.Self.Print, "Lena", true);
        Session host = Host(_town.Build(RouterKind.Usual), code, nour), helper = Guest(_town.Build(RouterKind.Open), code, lena);
        Go(8000, host, helper);
        Assert.Equal(["Nour", "Lena"], Names(host));
        Session guest = Guest(_town.Build(RouterKind.Each), code, sami);
        for (int n = 0; n < 40 && host.Knocks.Length == 0; n++) Go(500, host, helper, guest);
        Assert.Equal(KnockKind.NoWay, Assert.Single(host.Knocks).Kind);
        Assert.DoesNotContain(guest.FarReport(), line => line.StartsWith("friend"));
        host.Answer(host.Knocks[0], true);
        for (int n = 0; n < 40 && host.Knocks.Length == 0; n++) Go(500, host, helper, guest);
        Assert.Equal(("Sami", KnockKind.New), (Assert.Single(host.Knocks).Name, host.Knocks[0].Kind));
        host.Answer(host.Knocks[0], true);
        Go(5000, host, helper, guest);
        Assert.Equal(["Nour", "Lena", "Sami"], Names(guest));
        foreach (Session session in new[] { host, helper, guest }) session.Dispose();
    }

    // --- In the house ---

    [Fact]
    public void A_table_only_with_the_code_stands_in_no_list_and_answers_who_has_it()
    {
        int port = 48_600 + Random.Shared.Next(300);
        TableCode code = TableCode.Draw();
        code.Make();
        using Session host = Session.Host(new FarCarrier(new UdpCarrier(onlyHere: true), code, settings: new FarSettings { LetsAllIn = true }), Passport.New("Nour"), Villages.Table(2, 0, "Storm Coast"), rules: 7);
        using var door = new HouseDoor(host, port);
        using var search = new HouseSearch(Passport.New("Sami"), port);
        host.Near = false;
        for (int n = 0; n < 60; n++) { search.Look(); door.Look(); host.Look(); Thread.Sleep(10); }
        Assert.Empty(search.Found);
        using (Session guest = Session.Join(new FarCarrier(new UdpCarrier(onlyHere: true), code, settings: new FarSettings { LetsAllIn = true, CallsHouse = true, HousePort = port }), Passport.New("Sami"), rules: 7))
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
        using Session host = Session.Host(new FarCarrier(new UdpCarrier(onlyHere: true), code, settings: new FarSettings { LetsAllIn = true }) { Near = true }, Passport.New("Nour"), Villages.Table(2, 0, "Storm Coast"), rules: 7);
        code.Make();
        host.Look();
        host.Breathe();
        var at = new IPEndPoint(IPAddress.Loopback, host.Port);
        Assert.True(code.Is(await HouseCall.AskCode(at)));
        host.Near = false;
        Assert.Null(await HouseCall.AskCode(at));
    }
}
