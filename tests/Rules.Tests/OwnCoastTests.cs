using TidebreakWars.NewCoast;
using TidebreakWars.Together;
using Xunit;

namespace TidebreakWars.Rules.Tests;

/// <summary>A coast that a player has drawn: its word carries all of it, the same drawing gives the same land for ever, and whatever is drawn can be played.</summary>
public class OwnCoastTests
{
    internal static Drawing Sample(string name) => OwnSamples.All.First(d => d.Name == name);

    // If this fails, a drawing that somebody has saved or sent to a friend gives another land. Then OwnCoast.Version has to go up by one, and only then these change.
    [Theory]
    [InlineData("Ten strokes", 0x2511F662BABA8235UL)]
    [InlineData("Two shores", 0x08060FE536EF8AA8UL)]
    [InlineData("River", 0xD2A426D05422A621UL)]
    [InlineData("Snake", 0xD86E76923F85235CUL)]
    [InlineData("Full wood", 0x00A1017BBF765478UL)]
    public void A_drawing_gives_the_same_land_for_ever(string name, ulong print) => Assert.Equal($"{print:X16}", $"{new Coast(Sample(name)).Print():X16}");

    // The same for a drawing on a new coast and for one on a map made by hand.
    [Theory]
    [InlineData(32, 0xDC060509DD3F3112UL)]
    [InlineData(-2, 0x81E89F44C9FB8D83UL)]
    public void What_lies_under_the_strokes_stays_too(int under, ulong print)
    {
        Drawing d = Below.Begin(under);
        d = d.With(new Stroke(Brush.Sea, 3, Fair.None, [new(d.Wide / 3, d.High / 4), new(d.Wide / 2, d.High / 2)]));
        var coast = new Coast(d);
        Assert.Equal($"{print:X16}", $"{coast.Print():X16}");
        Assert.Equal(d.Starts!.Count, coast.Places);
    }

    /// <summary>A race for vents too: on a coast without flats it had none, and the match died with the first thought of the computer.</summary>
    [Theory]
    [InlineData("All land"), InlineData("Two shores"), InlineData("Full wood"), InlineData("Wall"), InlineData("One lake")]
    public void A_race_for_vents_has_some_on_every_drawn_coast(string name)
    {
        var match = new Match(MatchSetup.Teams(3, OwnCoast.TitleOf(Sample(name)), "1v1", BotLevel.Medium, mode: MatchMode.Vents));
        Assert.NotEmpty(match.World.Map.Vents);
        Assert.All(match.World.Map.Vents, v => Assert.True(v.Cell > 0));
        while (match.World.Tick < 3000) { match.World.Events.Clear(); match.Step(); }
        Assert.True(match.Points.Sum() > 0, "nobody has taken one");
    }

    private static Drawing Any(int seed)
    {
        var dice = new Random(seed);
        Peg Place(int wide, int high) => new(dice.Next(wide + 1), dice.Next(high + 1));
        bool Half() => dice.Next(2) == 0;
        int wide = dice.Next(3) == 0 ? dice.Next(Drawing.LeastSide, Drawing.MostSide + 1) : Drawing.Papers[dice.Next(3)] / Peg.Step, high = dice.Next(3) == 0 ? dice.Next(Drawing.LeastSide, Drawing.MostSide + 1) : wide, places = dice.Next(2, 9);
        T[]? Some<T>(int least, int most, Func<T> one) => Half() ? null : [.. Enumerable.Range(0, dice.Next(least, most + 1)).Select(_ => one())];
        Peg[]? starts = Some(places, places, () => Place(wide, high));
        return new Drawing
        {
            Wide = wide, High = high, Climate = dice.Next(Drawing.Climates.Length), Places = places, Luck = dice.Next(3) == 0 ? dice.Next(10_000) : 0, Under = dice.Next(4) == 0 ? dice.Next(-7, Coast.MostNumber + 1) : 0,
            Name = ((string[])["", "Hook Island", "ساحل الصيادين", "漁村の海岸", "Ærø & Zoë's #1 🌊"])[dice.Next(5)],
            Strokes = [.. Enumerable.Range(0, dice.Next(dice.Next(1, 60))).Select(_ => new Stroke((Brush)dice.Next(6), dice.Next(Drawing.Sizes.Length), (Fair)dice.Next(5), [.. Enumerable.Range(0, dice.Next(1, 40)).Select(_ => new Peg(dice.Next(-60, wide + 61), dice.Next(-60, high + 61)))]))],
            Starts = starts, Villages = Some(0, Drawing.MostVillages, () => Place(wide, high)), Forts = Some(0, Drawing.MostKeeps, () => new Keep(Place(wide, high), Half())),
            Vents = Some(0, 30, () => new Veins(dice.Next(16), [.. Enumerable.Range(0, Half() ? 1 : places).Select(_ => Place(wide, high))])),
        };
    }

    private static void Same(Drawing a, Drawing b)
    {
        Assert.Equal((a.Wide, a.High, a.Climate, a.Places, a.Luck, a.Under, a.Name), (b.Wide, b.High, b.Climate, b.Places, b.Luck, b.Under, b.Name));
        Assert.True(a.Strokes.Count == b.Strokes.Count && a.Strokes.Zip(b.Strokes).All(s => s.First.Same(s.Second)));
        Assert.Equal(a.Starts, b.Starts);
        Assert.Equal(a.Forts, b.Forts);
        Assert.Equal(a.Villages, b.Villages);
        Assert.Equal(a.Vents?.SelectMany(v => v.At.Prepend(new(v.Kind, v.At.Length))), b.Vents?.SelectMany(v => v.At.Prepend(new(v.Kind, v.At.Length))));
    }

    [Fact]
    public void The_word_has_the_whole_drawing()
    {
        for (int seed = 0; seed < 400; seed++)
        {
            Drawing d = Any(seed);
            string word = Code.Write(d);
            Assert.All(word, c => Assert.True(char.IsAsciiLetterOrDigit(c)));
            Same(d, Code.Read(word) ?? throw new Exception($"{seed} cannot be read: {word}"));
            Assert.Equal(word, Code.Write(Code.Read(word)!));
        }
    }

    [Fact]
    public void The_word_is_short()
    {
        // About 9 letters for each stroke: ten strokes fit into every message.
        Assert.InRange(Code.Write(Sample("Ten strokes")).Length, 30, 140);
        Assert.All(OwnSamples.All, d => Assert.InRange(Code.Write(d).Length, 10, 200));
    }

    [Fact]
    public void A_word_that_is_damaged_is_no_coast_and_does_no_harm()
    {
        string word = Code.Write(Sample("Ten strokes"));
        int read = 0, all = 0;
        void Try(string other) { all++; if (Code.Read(other) != null) read++; }
        for (int n = 0; n < word.Length; n++)
        {
            foreach (char c in "0aZ") if (c != word[n]) Try(word[..n] + c + word[(n + 1)..]);
            Try(word[..n]);
            Try(word[n..] + word[..n] + "1");
            Try(word[..n] + "-" + word[n..]);
        }
        var dice = new Random(5);
        for (int n = 0; n < 3000; n++) Try(string.Concat(Enumerable.Range(0, dice.Next(1, 200)).Select(_ => word[dice.Next(word.Length)])));
        // One byte tells whether a word is whole, so one in 256 slips through. What does is a coast of some kind, and stays within its limits.
        Assert.True(read < all / 60, $"{read} of {all}");
        Assert.Null(Code.Read(new string('z', 100_000)));
        Assert.Null(OwnCoast.Of("Own Coast "));
    }

    [Fact]
    public void A_word_is_found_in_a_message()
    {
        string word = Code.Write(Sample("Ring"));
        foreach (string text in (string[])[word, $"  {word}\r\n", $"Try my island: \"{word}\". It is mean!", word[..20] + "\n" + word[20..]]) Same(Sample("Ring"), OwnCoast.Find(text)!);
        Assert.Null(OwnCoast.Find("Hello, shall we play tonight?"));
        Assert.Null(OwnCoast.Find(""));
    }

    [Fact]
    public void The_rules_know_its_title_without_a_file()
    {
        string title = OwnCoast.TitleOf(Sample("Two shores"));
        Assert.True(MapFile.Knows(title) && !MapFile.IsGone(title));
        Assert.Equal(2, MapFile.PlacesOf(title));
        // One that another version has drawn: 5 bits in front say which.
        Assert.True(MapFile.IsGone("Own Coast " + new string('7', 40)));
        Assert.False(MapFile.IsGone("Storm Coast"));
    }

    // Silly ones among them: nothing but sea, nothing but hills, a wall from side to side.
    [Theory]
    [InlineData("Nothing")]
    [InlineData("All hills")]
    [InlineData("All flats")]
    [InlineData("Wall")]
    [InlineData("Scribble")]
    [InlineData("Eight islands")]
    public void Whatever_is_drawn_can_be_played(string name)
    {
        string title = OwnCoast.TitleOf(Sample(name));
        var map = new Map(title);
        MapPlan plan = MapFile.Plan(title);
        Assert.Equal(Sample(name).Count, plan.Starts.Length);
        int ebb = map.Clock.Cycle + 600;
        const Mover tank = Mover.Land, hover = Mover.Hover, ship = Mover.Ship;
        int[] homes = [.. plan.Starts.Select(s => map.CellAt(s.Land[0], s.Land[1]))];
        foreach (StartPlace one in plan.Starts)
        {
            int home = map.CellAt(one.Land[0], one.Land[1]), sea = map.CellAt(one.Sea[0], one.Sea[1]);
            Assert.True(map.CanPark(tank, home) && !map.IsClosed(tank, home, ebb), $"{name}: no room for a base");
            Assert.True(map.CanPark(ship, sea), $"{name}: no water for ships");
            // Nobody is shut in: at least hovercraft get to everybody.
            Assert.True(map.Region(tank, homes[0]) == map.Region(tank, home) || map.Region(hover, homes[0]) == map.Region(hover, home), $"{name}: nobody can reach a start place");
        }
        Assert.True(plan.Vents.Length >= plan.Starts.Length, $"{name}: {plan.Vents.Length} vents");
    }

    [Fact]
    public void Repair_puts_right_what_is_wrong_and_changes_nothing_else()
    {
        Drawing torn = Sample("Only islands"), better = Coast.RepairAll(torn);
        Assert.NotEmpty(new Coast(torn).Marks);
        Assert.Empty(new Coast(better).Marks);
        Assert.True(torn.Strokes.Count < better.Strokes.Count && torn.Strokes.Zip(better.Strokes).All(s => s.First.Same(s.Second)));
        Assert.Equal((torn.Wide, torn.Climate, torn.Luck, torn.Name, torn.Count), (better.Wide, better.Climate, better.Luck, better.Name, better.Count));
    }

    // Little land around a start: it is moved, and when that does not help it gets land. Places that somebody has chosen where nobody can play go, and the game looks for others.
    [Theory]
    [InlineData("Fjords", false)]
    [InlineData("Scribble", false)]
    [InlineData("Ten strokes", true)]
    public void Repair_does_not_give_up_early(string name, bool close)
    {
        Drawing d = Sample(name);
        if (close) d = d with { Starts = [new(100, 100), new(122, 100), new(100, 122), new(122, 122)] };
        Assert.NotEmpty(new Coast(d).Marks);
        Drawing better = Coast.RepairAll(d);
        Assert.Empty(new Coast(better).Marks);
        Assert.True(d.Count == better.Count && d.Strokes.Zip(better.Strokes).All(s => s.First.Same(s.Second)));
    }

    [Fact]
    public void Strokes_that_nobody_sees_go_and_the_picture_stays()
    {
        Drawing d = Sample("River");
        Drawing many = d with { Strokes = [new Stroke(Brush.Cliff, 1, Fair.None, [d.Strokes[0].Line[0]]), .. d.Strokes] };
        Assert.True(many.Tidy().Strokes.Count < many.Strokes.Count);
        Assert.Equal(new Paper(many).Kind, new Paper(many.Tidy()).Kind);
    }

    [Theory]
    [InlineData(Fair.Sides)]
    [InlineData(Fair.Ends)]
    [InlineData(Fair.Half)]
    [InlineData(Fair.Quarters)]
    public void A_fair_stroke_gives_everybody_the_same(Fair fair)
    {
        var d = new Drawing { Strokes = [new Stroke(Brush.Land, 2, fair, [new(30, 40), new(70, 60), new(80, 20)])] };
        var paper = new Paper(d);
        for (int y = 0; y < paper.High; y++)
            for (int x = 0; x < paper.Wide; x++)
            {
                int other = fair switch { Fair.Sides => y * paper.Wide + paper.Wide - 1 - x, Fair.Ends => (paper.High - 1 - y) * paper.Wide + x, _ => (paper.High - 1 - y) * paper.Wide + paper.Wide - 1 - x };
                Assert.Equal(paper.Kind[y * paper.Wide + x], paper.Kind[other]);
            }
        Assert.Contains((byte)Brush.Land, paper.Kind);
    }

    [Fact]
    public void Work_that_nobody_wants_any_more_stops()
    {
        int steps = 0;
        Assert.ThrowsAny<Exception>(() => new Coast(Sample("Ten strokes"), () => { if (++steps == 3) throw new OperationCanceledException(); }));
        Assert.Equal(3, steps);
    }

    // A drawing with two hundred strokes has about 2000 letters: more than one letter of the network carries.
    [Fact]
    public void A_long_drawing_comes_to_the_friends_at_a_table()
    {
        var dice = new Random(3);
        var long_ = new Drawing { Name = "Ærø", Strokes = [.. Enumerable.Range(0, 200).Select(_ => new Stroke((Brush)dice.Next(5), dice.Next(6), Fair.None, [.. Enumerable.Range(0, 5).Select(_ => new Peg(dice.Next(200), dice.Next(200)))]))] };
        string title = OwnCoast.TitleOf(long_);
        Assert.InRange(title.Length, 1500, Code.Longest);
        long now = 0;
        var village = new TidebreakWars.Together.Village();
        TidebreakWars.Together.ICarrier house = village.House();
        using var host = TidebreakWars.Together.Session.Host(house, TidebreakWars.Together.Passport.New("Host"), TogetherTest.Villages.Table(2, 0, title), clock: () => now, rules: 1);
        using var guest = TidebreakWars.Together.Session.Join(village.House(), new(System.Net.IPAddress.Loopback, house.Port), TidebreakWars.Together.Passport.New("Guest"), clock: () => now, rules: 1);
        void Wait(int ms) { for (int n = 0; n < ms; n += 5) { now += 5; host.Look(); guest.Look(); } }
        Wait(1000);
        Assert.Equal(title, guest.Table!.Frame.Map);
        (host.Lands, guest.Lands) = (_ => 7, map => map == title ? 8 : null);
        Wait(500);
        Assert.Equal("ready", host.Table!.Missing);
        guest.Wish(guest.Table.Chairs[1] with { Ready = true });
        Wait(500);
        Assert.Equal("land", host.Table.Missing); // the two have made different land of it
        Assert.Equal(("Ærø", "Own Coast", "Storm Coast"), (OwnCoast.Short(title), OwnCoast.Short(OwnCoast.TitleOf(new Drawing())), OwnCoast.Short("Storm Coast")));
    }

    [Fact]
    public void A_table_only_names_the_drawing_and_whoever_has_another_one_refuses()
    {
        string title = OwnCoast.TitleOf(Sample("Ten strokes")), other = OwnCoast.TitleOf(Sample("River")), card = OwnCoast.Card(title);
        Assert.True(card.Length < 30 && OwnCoast.Of(card) == null && !MapFile.Knows(card) && OwnCoast.Card(card) == card, card);
        Assert.Equal("Storm Coast", OwnCoast.Card("Storm Coast"));
        byte[] table = new Together.Parcel().Put(TogetherTest.Villages.Table(2, 0, title)).Written.ToArray();
        Assert.True(table.Length < 200, $"{table.Length} bytes");
        string? Read(string? has) { try { var from = new Together.Unpacking(table); return Post.ReadTable(ref from, has).Frame.Map; } catch (BadParcelException) { return null; } }
        Assert.Equal((title, null, null), (Read(title), Read(other), Read(null)));
    }

    [Fact]
    public void A_drawing_that_is_too_long_or_broken_is_refused()
    {
        string word = OwnCoast.CodeOf(OwnCoast.TitleOf(Sample("Ten strokes")));
        string? Read(string sent)
        {
            var from = new Together.Unpacking(new Together.Parcel().Text(sent).Written);
            try { string title = Post.ReadDrawing(ref from); from.End(); return title; } catch (BadParcelException) { return null; }
        }
        Assert.Equal(OwnCoast.TitleOf(word), Read(word));
        foreach (string bad in (string[])["", " ", word[..^1], word + "0", word + "\n", "é" + word[1..], new string('A', Code.Longest), new string('A', Code.Longest + 1), word + new string('0', 60_000)]) Assert.Null(Read(bad));
        var dice = new Random(5);
        int kept = 0;
        for (int n = 0; n < 2000; n++)
        {
            char[] letters = word.ToCharArray();
            letters[dice.Next(letters.Length)] = (char)dice.Next(33, 127);
            if (Read(new string(letters)) is { } title && title != OwnCoast.TitleOf(word)) kept++;
        }
        Assert.InRange(kept, 0, 40); // a check sum of the word finds nearly all
    }

    // The drawing goes once to everybody, also to one who comes to the table later, although the host changes the table again and again.
    [Fact]
    public void A_drawing_goes_once_on_every_way()
    {
        var dice = new Random(3);
        string title = OwnCoast.TitleOf(new Drawing { Name = "سمرة", Strokes = [.. Enumerable.Range(0, 200).Select(_ => new Stroke((Brush)dice.Next(5), dice.Next(6), Fair.None, [.. Enumerable.Range(0, 5).Select(_ => new Peg(dice.Next(200), dice.Next(200)))]))] });
        long now = 0;
        var village = new Together.Village();
        var house = new Counting(village.House());
        using var host = Together.Session.Host(house, Together.Passport.New("Host"), TogetherTest.Villages.Table(3, 0, "Storm Coast"), clock: () => now, rules: 1);
        Together.Session Guest(string name) => Together.Session.Join(village.House(), new(System.Net.IPAddress.Loopback, house.Port), Together.Passport.New(name), clock: () => now, rules: 1);
        using var first = Guest("First");
        List<Together.Session> all = [host, first];
        void Wait(int ms) { for (int n = 0; n < ms; n += 5) { now += 5; foreach (var one in all) one.Look(); } }
        Wait(1000);
        long before = house.Bytes;
        host.SetFrame(host.Table!.Frame with { Map = title });
        Wait(500);
        Assert.Equal((title, title), (host.Table.Frame.Map, first.Table!.Frame.Map));
        Assert.InRange(house.Bytes - before, title.Length, title.Length + 1500);
        before = house.Bytes;
        for (int n = 0; n < 20; n++) { host.SetFrame(host.Table.Frame with { StartMoney = 1000 + n }); Wait(200); }
        Assert.InRange(house.Bytes - before, 20 * 100, 20 * 400);
        using var late = Guest("Late");
        all.Add(late);
        Wait(1000);
        Assert.Equal((title, 1019), (late.Table!.Frame.Map, late.Table.Frame.StartMoney));
        host.SetFrame(host.Table.Frame with { Map = "Storm Coast" });
        Wait(300);
        host.SetFrame(host.Table.Frame with { Map = OwnCoast.TitleOf(Sample("River")) });
        Wait(500);
        foreach (var one in all) Assert.Equal(OwnCoast.TitleOf(Sample("River")), one.Table!.Frame.Map);
    }

    private sealed class Counting(Together.ICarrier inner) : Together.ICarrier
    {
        public long Bytes;
        public int Port => inner.Port;
        public void Send(System.Net.IPEndPoint to, ReadOnlySpan<byte> letter) { Bytes += letter.Length; inner.Send(to, letter); }
        public int Receive(Span<byte> letter, out System.Net.IPEndPoint from) => inner.Receive(letter, out from);
        public void Dispose() => inner.Dispose();
    }

    // Letters are lost, late and come twice; somebody comes back in a new program, which knows nothing of the drawing; and the host leaves, so another one has to have it.
    [Theory]
    [InlineData("")]
    [InlineData("-1:loads=2;-2:leave=2;200:back=2")]
    [InlineData("300:crash=1;700:back=1;1100:leave=0")]
    [InlineData("-1:loads=1;-2:leave=0")]
    [InlineData("300:leave=0;700:leave=2;900:back=2")]
    [InlineData("300:cheat=1;900:cut=2;910:mend=2")]
    public void Three_persons_on_a_drawn_coast_agree_to_the_end(string story)
    {
        string told = TogetherTest.Villages.Play(3, 0, 1400, 21, OwnCoast.TitleOf(Sample("Ten strokes")), new Weather(40, 30, 80, 30), 4, story);
        Assert.StartsWith("ok", told);
    }

    [Fact]
    public void What_nobody_can_read_does_not_fit()
    {
        Assert.True(Code.Fits(Sample("Ten strokes")));
        Stroke one = Sample("Ring").Strokes[0];
        Assert.True(Code.Fits(new Drawing { Strokes = [.. Enumerable.Repeat(one, Drawing.MostStrokes)] }));
        Assert.False(Code.Fits(new Drawing { Strokes = [.. Enumerable.Repeat(one, Drawing.MostStrokes + 1)] }));
        Assert.False(Code.Fits(new Drawing { Name = string.Concat(Enumerable.Repeat("🌊", 13)) }));
        Assert.False(Code.Fits(new Drawing { Starts = [new(20, 20), new(231, 20)] }));
        // A word of a few letters that would keep every computer busy for a minute.
        Assert.False(Code.Fits(new Drawing { Strokes = [.. Enumerable.Repeat(new Stroke(Brush.Land, 5, Fair.Quarters, [.. Enumerable.Repeat(new Peg(100, 100), 250)]), 100)] }));
    }

    [Fact]
    public void Starts_count_around_the_middle_and_their_vents_go_along()
    {
        Drawing d = new Drawing { Starts = [new(40, 40), new(160, 160), new(160, 40)], Vents = [new Veins(0, [new(1, 1), new(2, 2), new(3, 3)]), new Veins(12, [new(9, 9)])] }.Round();
        Assert.Equal([new(160, 40), new(160, 160), new(40, 40)], d.Starts!);
        Assert.Equal([new(3, 3), new(2, 2), new(1, 1)], d.Vents![0].At);
        Assert.Equal([new(9, 9)], d.Vents[1].At);
    }

    [Fact]
    public void Vents_of_another_number_of_starts_or_far_too_many_do_no_harm()
    {
        Drawing two = Sample("Full wood");
        var other = new Coast(two with { Vents = [new Veins(0, [new(50, 50), new(60, 60), new(70, 70), new(80, 80)])] });
        Assert.NotEmpty(other.Vents);
        var many = new Coast(two with { Vents = [.. Enumerable.Range(0, 60).Select(n => new Veins(12, [new(15 + n % 10 * 13, 15 + n / 10 * 20)]))] });
        Assert.InRange(many.Vents.Sum(v => v.Names.Length), 1, MapFile.MostVents);
    }
}
