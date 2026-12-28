using TidebreakWars.Game;
using TidebreakWars.NewCoast;
using TidebreakWars.Record;
using TidebreakWars.Rules;
using TidebreakWars.Saves;
using Xunit;

namespace TidebreakWars.Rules.Tests;

/// <summary>What the menu, the saves and the record make of the coasts that the game draws: their names, the start places of small matches, and coasts of another version. Nothing here draws one, but for the climates.</summary>
public sealed class CoastChoiceTests : IDisposable
{
    private readonly string _folder = Path.Combine(Path.GetTempPath(), "tidebreak-coasts-" + Guid.NewGuid().ToString("N"));
    public void Dispose() { if (Directory.Exists(_folder)) Directory.Delete(_folder, true); }

    private static readonly string[] _languages = ["en", "ar", "es", "pt", "tr", "zh", "de", "fr", "ru", "uk", "ja", "ko", "fa"];

    [Fact]
    public void A_number_has_one_name_for_ever()
    {
        // Whoever changes the syllables gives every coast another name: players know them by it.
        Assert.Equal(["Selvalan", "Valdala", "سيلفالان", "Селвалан", "Селвалан", "セルヴァラン", "세르바란", "塞尔瓦兰", "سیلوالان"], [CoastName.Of(24), CoastName.Of(501), CoastName.Of(24, "ar"), CoastName.Of(24, "ru"), CoastName.Of(24, "uk"), CoastName.Of(24, "ja"), CoastName.Of(24, "ko"), CoastName.Of(24, "zh"), CoastName.Of(24, "fa")]);
        Assert.All(["es", "pt", "tr", "de", "fr"], l => Assert.Equal(CoastName.Of(24), CoastName.Of(24, l)));
    }

    [Fact]
    public void Names_are_short_and_no_two_near_each_other_are_the_same()
    {
        Assert.True(CoastName.Count > 2000);
        string[] all = [.. Enumerable.Range(1, CoastName.Count).Select(n => CoastName.Of(n))];
        Assert.Equal(all.Length, all.Distinct().Count());
        Assert.All(all, n => Assert.True(n.Length is >= 6 and <= 9 && char.IsAsciiLetterUpper(n[0]) && n[1..].All(char.IsAsciiLetterLower), n));
        foreach (string language in _languages) Assert.All(Enumerable.Range(1, CoastName.Count), n => Assert.InRange(CoastName.Of(n, language).Length, 3, 11));
        Assert.NotEqual("", CoastName.Of(Coast.MostNumber));
    }

    [Fact]
    public void Each_language_has_its_own_letters()
    {
        foreach ((string language, char from, char to) in new[] { ("ar", '\u0621', '\u064A'), ("fa", '\u0621', '\u06CC'), ("ru", '\u0400', '\u045F'), ("uk", '\u0400', '\u045F'), ("ja", '\u30A0', '\u30FF'), ("ko", '\uAC00', '\uD7A3'), ("zh", '\u4E00', '\u9FFF') })
            Assert.All(Enumerable.Range(1, CoastName.Count).SelectMany(n => CoastName.Of(n, language)).Distinct(), c => Assert.InRange(c, from, to));
        Assert.DoesNotContain(Enumerable.Range(1, CoastName.Count), n => CoastName.Of(n, "uk").ToLowerInvariant().Any(c => c is 'и' or 'ы' or 'э') || CoastName.Of(n, "fa").Any(c => c is 'ي' or 'ك'));
    }

    [Fact]
    public void No_name_says_anything_bad()
    {
        (string Languages, string[] Words)[] bad =
        [
            ("en", ["puta", "cul", "mierd", "verga", "caca", "culo", "pene", "teta", "rola", "vadia", "merd", "bite", "nazi", "anus", "porn", "dick", "cunt", "fag", "shit", "sex", "kak", "bok", "sik", "piç", "kir", "arsch", "fick", "hure", "negr", "mona", "mara", "satan", "hitler"]),
            ("ar", ["كس", "زب", "طيز", "نيك", "خرا", "قحب", "شرم", "بز", "لوط", "كلب", "حمار", "الله", "نبي", "لعن", "موت"]), ("fa", ["کیر", "کس", "کون", "گوز", "جند"]),
            ("ru", ["хуй", "хер", "бля", "еба", "жоп", "пизд", "сук", "манд", "сра", "муд", "залуп", "кал", "гов"]), ("ja", ["マラ", "マン", "チン", "クソ", "バカ", "シネ", "ブス"]), ("ko", ["보지", "자지", "씨발", "시발", "좆", "병신", "똥"]), ("zh", ["死", "日", "屎", "尿", "奸", "鬼"]),
        ];
        foreach ((string language, string[] words) in bad)
            Assert.All(Enumerable.Range(1, CoastName.Count).Select(n => CoastName.Of(n, language).ToLowerInvariant()), name => Assert.DoesNotContain(words, name.Contains));
        // Real places.
        string[] all = [.. Enumerable.Range(1, CoastName.Count).Select(n => CoastName.Of(n))];
        Assert.Empty(all.Intersect(["Verdena", "Tordera", "Selvania", "Norlina", "Meldola", "Landana", "Valmira"]));
    }

    [Theory]
    [InlineData(4), InlineData(8)]
    public void Small_matches_start_on_neighbours(int places)
    {
        (int One, int Other)[] pairs = CoastStarts.Pairs(places);
        Assert.Equal(places, pairs.Distinct().Count());
        Assert.Contains((places, 1), pairs);
        Assert.All(pairs, p => Assert.True(CoastStarts.AreNear(places, p.One - 1, p.Other - 1)));
        Assert.Equal(2 * places, Enumerable.Range(0, places * places).Count(n => CoastStarts.AreNear(places, n / places, n % places)));
        // Allies share a shore, and everybody can stand in one of the rows.
        Assert.Equal(places / 2, CoastStarts.Rows(places).Length);
        Assert.All(CoastStarts.Rows(places), first => Assert.True(first % 2 == 1 && first < places));
    }

    [Fact]
    public void A_coast_of_another_version_is_no_map_any_more()
    {
        string now = Coast.TitleOf(24), old = $"New Coast {Coast.Version + 1}.24";
        Assert.True(MapFile.Knows(now) && !MapFile.IsGone(now) && MapFile.PlacesOf(now) == 4);
        Assert.True(!MapFile.Knows(old) && MapFile.IsGone(old));
        Assert.False(MapFile.IsGone("Storm Coast"));
        Assert.Throws<ArgumentException>(() => MapFile.Plan(old));

        var saves = new SaveShelf(_folder, "1.0", "this");
        SaveHead head = new() { Kind = SaveKind.Quick, Match = "a", Map = old, Mode = "Bases", Tick = 100, Players = [new(0, "egypt"), new(1, "usa", "Hard")] };
        Assert.Null(saves.Save(head, [], [1], [2]));
        SaveEntry entry = Assert.Single(saves.List());
        Assert.Equal(SaveTrouble.OtherVersion, entry.Trouble);
        Assert.Null(saves.Newest());
        Assert.Equal(saves.Say(SaveTrouble.OtherVersion, entry.Head), saves.Open(entry.File).Wrong);
        saves.Save(head with { Map = now }, [], [1], [2]);
        Assert.Equal(now, saves.Newest()?.Head?.Map);

        var replays = new ReplayShelf(_folder, "1.0", "this");
        foreach (string map in new[] { old, now })
            Assert.Null(replays.Keep(new() { Match = map, Map = map, Mode = "Bases", Ticks = 5000, Players = head.Players }, new() { Setup = MatchSetup.Bases(1) with { Map = map }, Ticks = 5000 }));
        Assert.Equal([SaveTrouble.None, SaveTrouble.OtherVersion], replays.List().Select(r => r.Trouble));
        Assert.Equal([SaveTrouble.None, SaveTrouble.OtherVersion], replays.List().Select(r => replays.Open(r.File).Trouble));
    }

    [Fact]
    public void The_record_counts_all_coasts_as_one_map()
    {
        Assert.Equal(PlayedMatch.NewCoast, PlayedMatch.MapKey(Coast.TitleOf(24)));
        Assert.Equal(PlayedMatch.NewCoast, PlayedMatch.MapKey("New Coast 7.3"));
        Assert.Equal("Storm Coast", PlayedMatch.MapKey("Storm Coast"));
        Assert.False(MapFile.IsGone(PlayedMatch.NewCoast));
        Assert.DoesNotContain(MapFile.All, m => m.Title == PlayedMatch.NewCoast);
    }

    [Fact]
    public void A_coast_has_the_weather_of_its_climate()
    {
        foreach (int number in new[] { 24, 6 })
        {
            string title = Coast.TitleOf(number), like = MapFile.Alike(title);
            Assert.Contains(MapFile.All, m => m.Id == like);
            Assert.Equal(WeatherClock.ClimateOf(like), WeatherClock.ClimateOf(title));
            Assert.Equal(Coast.Of(number).Climate is "north" or "autumn", WeatherClock.ClimateOf(title).Contains(WeatherKind.Snow));
        }
        Assert.All(MapFile.All, m => Assert.Equal(m.Id, MapFile.Alike(m.Id)));
    }
}
