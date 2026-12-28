using TidebreakWars.NewCoast;
using Xunit;

namespace TidebreakWars.Rules.Tests;

/// <summary>A coast that a player has drawn: its word carries all of it, the same drawing gives the same land for ever, and whatever is drawn can be played.</summary>
public class OwnCoastTests
{
    private static Drawing Sample(string name) => OwnSamples.All.First(d => d.Name == name);

    // If this fails, a drawing that somebody has saved or sent to a friend gives another land. Then OwnCoast.Version has to go up by one, and only then these change.
    [Theory]
    [InlineData("Ten strokes", 0x91EFDF92A5F0C82AUL)]
    [InlineData("Two shores", 0xD6E44EDF3F398864UL)]
    [InlineData("River", 0xA935BC5AC72FCB04UL)]
    [InlineData("Snake", 0x5572C2EBF5D4BC42UL)]
    [InlineData("Full wood", 0x20595E8F42D02658UL)]
    public void A_drawing_gives_the_same_land_for_ever(string name, ulong print) => Assert.Equal($"{print:X16}", $"{new Coast(Sample(name)).Print():X16}");

    // The same for a drawing on a new coast and for one on a map made by hand.
    [Theory]
    [InlineData(32, 0xE797D89301923BC6UL)]
    [InlineData(-2, 0xBBCF7D8D46D53273UL)]
    public void What_lies_under_the_strokes_stays_too(int under, ulong print)
    {
        Drawing d = Below.Begin(under);
        d = d.With(new Stroke(Brush.Sea, 3, Fair.None, [new(d.Wide / 3, d.High / 4), new(d.Wide / 2, d.High / 2)]));
        var coast = new Coast(d);
        Assert.Equal($"{print:X16}", $"{coast.Print():X16}");
        Assert.Equal(d.Starts!.Count, coast.Places);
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
}
