using System.Diagnostics;
using System.Globalization;
using System.Text;
using TidebreakWars.Record;
using TidebreakWars.Rules;
using Xunit;
using Xunit.Abstractions;

namespace TidebreakWars.Rules.Tests;

/// <summary>Matches that nobody played, for the tests of the record.</summary>
internal static class Played
{
    private static readonly DateTime Start = new(2026, 12, 25, 18, 0, 0, DateTimeKind.Utc);

    /// <summary>The n-th match of the player: one against one.</summary>
    public static PlayedMatch One(int n, string result = PlayedMatch.Win, double seconds = 600, string? country = "france", string level = "Medium", string map = "Wadden Sea", string kind = "Bases") => new()
    {
        Ended = Start.AddHours(n), Seed = (ulong)n, Game = "0.15", Kind = kind, Map = map, Result = result, Seconds = seconds, Weapons = "All",
        Players = [new(0, country), new(1, "russia", level)], Teams = [new(MostVents: 0, LostInBattle: 3, LostToSea: 1), new(MostVents: 0, LostInBattle: 7, LostToSea: 2)],
    };
}

/// <summary>A record in a folder of its own, which goes away after the test.</summary>
public abstract class RecordFolder : IDisposable
{
    protected const string Head = "{\"tidebreak_record\":1}\n";
    protected readonly string Folder = Directory.CreateTempSubdirectory("tidebreak-record-").FullName;
    protected string File => Path.Combine(Folder, "record.jsonl");
    protected string Text => System.IO.File.ReadAllText(File);
    protected static string Line(int n) => Played.One(n).Line() + "\n";

    public void Dispose() => Directory.Delete(Folder, true);

    protected RecordBook Book(string text) => Book(Encoding.UTF8.GetBytes(text));
    protected RecordBook Book(byte[] bytes)
    {
        System.IO.File.WriteAllBytes(File, bytes);
        return new RecordBook(File);
    }

    protected string[] Copies(string what = "damaged") => Directory.GetFiles(Folder, $"record-{what}*.jsonl");
    protected static ulong[] Seeds(RecordBook book) => [.. book.Matches.Select(m => m.Seed)];

    /// <summary>Exactly these matches are read, the old file is kept to the last byte, and after a new match and a new start all is well.</summary>
    protected void Repairs(byte[] file, params ulong[] matches)
    {
        RecordBook book = Book(file);
        Assert.Equal(matches, Seeds(book));
        Assert.NotEqual("", book.Trouble);
        Assert.Equal(file, System.IO.File.ReadAllBytes(Assert.Single(Copies())));
        book.Add(Played.One(900));
        var next = new RecordBook(File);
        Assert.Equal([.. matches, 900UL], Seeds(next));
        Assert.Equal("", next.Trouble);
        Assert.Single(Copies());
    }
    protected void Repairs(string file, params ulong[] matches) => Repairs(Encoding.UTF8.GetBytes(file), matches);
}

public class RecordFileTests(ITestOutputHelper output) : RecordFolder
{
    [Theory, InlineData("cut"), InlineData("empty"), InlineData("zeros"), InlineData("letters"), InlineData("huge")]
    public void What_is_damaged_comes_back_from_the_second_file(string how)
    {
        var book = new RecordBook(File);
        for (int n = 1; n <= 12; n++) book.Add(Played.One(n));
        byte[] whole = System.IO.File.ReadAllBytes(File);
        if (how == "huge") using (var stream = System.IO.File.OpenWrite(File)) stream.SetLength((128 << 20) + 1);
        else System.IO.File.WriteAllBytes(File, how switch { "cut" => whole[..(whole.Length / 3)], "empty" => [], "zeros" => new byte[whole.Length], _ => [.. whole.Select((b, n) => n % 50 == 7 ? (byte)(b ^ 0x15) : b)] });
        for (int start = 0; start < 2; start++)
        {
            var next = new RecordBook(File);
            Assert.Equal(Enumerable.Range(1, 12).Select(n => (ulong)n), Seeds(next));
            Assert.Equal("", next.Trouble); // nothing is lost, so there is nothing to tell
        }
        // Whoever deletes his record wants both gone.
        Assert.True(new RecordBook(File).Delete());
        Assert.Empty(new RecordBook(File).Matches);
        Assert.False(System.IO.File.Exists(Path.Combine(Folder, "record-copy.jsonl")));
    }

    [Fact]
    public void A_match_comes_back_as_it_was()
    {
        PlayedMatch match = Played.One(1, seconds: 754.35) with { Seed = ulong.MaxValue, Map = "Bay \"Ä\" \n 湾", Me = 1, UnlimitedMoney = true, MapKnown = true, PointsToWin = 1000, LeadChanges = 4, Orders = 321, Ended = new DateTime(638_999_999_999_999_999, DateTimeKind.Utc) };
        new RecordBook(File).Add(match);
        PlayedMatch back = Assert.Single(new RecordBook(File).Matches);
        Assert.Equal(match.Line(), back.Line());
        Assert.Equal(match with { Players = back.Players, Teams = back.Teams }, back);
        Assert.Equal(match.Players, back.Players);
        Assert.Equal(match.Teams, back.Teams);
        Assert.Equal(DateTimeKind.Utc, back.Ended.Kind);
        Assert.Equal(2, Text.Count(c => c == '\n'));
    }

    [Fact]
    public void Without_a_file_the_record_is_empty_and_nothing_is_written()
    {
        var book = new RecordBook(Path.Combine(Folder, "a", "b", "record.jsonl"));
        Assert.Empty(book.Matches);
        Assert.Equal((0, 0, ""), (book.Tally.All.Matches, book.Tally.All.Percent, book.Trouble));
        Assert.Null(book.Tally.Favourite);
        Assert.Empty(Directory.GetFileSystemEntries(Folder));
        Assert.True(book.Delete());
        book.Add(Played.One(1));
        Assert.Equal("", book.Trouble);
        Assert.True(System.IO.File.Exists(Path.Combine(Folder, "a", "b", "record.jsonl")));
    }

    [Theory]
    [InlineData("")]
    [InlineData("\n")]
    [InlineData("\r\n \r\n")]
    [InlineData(Head)]
    [InlineData("\uFEFF")]
    [InlineData("\uFEFF" + Head)]
    public void A_file_without_matches_is_no_trouble(string text)
    {
        RecordBook book = Book(text);
        Assert.Equal((0, ""), (book.Matches.Count, book.Trouble));
        book.Add(Played.One(1));
        book.Add(Played.One(2));
        book = new RecordBook(File);
        Assert.Equal([1UL, 2UL], Seeds(book));
        Assert.Equal("", book.Trouble);
        Assert.Empty(Copies());
    }

    [Theory]
    [InlineData("")]
    [InlineData("folder")]
    [InlineData("file/record.jsonl")]
    [InlineData("no\0name")]
    public void A_place_that_cannot_hold_a_file_stops_nothing(string name)
    {
        Directory.CreateDirectory(Path.Combine(Folder, "folder"));
        System.IO.File.WriteAllText(Path.Combine(Folder, "file"), "something else");
        var book = new RecordBook(name == "" ? "" : Path.Combine(Folder, name));
        for (int n = 1; n < 4; n++) book.Add(Played.One(n));
        Assert.Equal(3, book.Tally.All.Won);
        Assert.NotEqual("", book.Trouble);
        book.Delete();
        Assert.True(Directory.Exists(Path.Combine(Folder, "folder")));
        Assert.Equal("something else", System.IO.File.ReadAllText(Path.Combine(Folder, "file")));
    }

    [Fact]
    public void A_locked_file_is_left_alone_and_read_as_soon_as_it_is_free()
    {
        System.IO.File.WriteAllText(File, Head + Line(1) + Line(2));
        RecordBook book;
        using (new FileStream(File, FileMode.Open, FileAccess.ReadWrite, FileShare.None))
        {
            book = new RecordBook(File);
            Assert.NotEqual("", book.Trouble);
            // Nobody knows what is in the file, so nobody can say that this is the first win.
            Assert.Empty(book.Add(Played.One(3)));
            Assert.Equal([3UL], Seeds(book));
        }
        Assert.DoesNotContain(book.Add(Played.One(4)), b => b.Kind == BestKind.FirstWin);
        Assert.Equal([1UL, 2UL, 3UL, 4UL], Seeds(book));
        Assert.Equal((4, ""), (book.Tally.All.Matches, book.Trouble));
        Assert.Equal(Head + Line(1) + Line(2) + Line(3) + Line(4), Text);
    }

    [Fact]
    public void A_newer_file_that_was_locked_is_still_copied_first()
    {
        string newer = "{\"tidebreak_record\":2}\n" + Line(1) + "{\"new\":1}\n";
        System.IO.File.WriteAllText(File, newer);
        RecordBook book;
        using (new FileStream(File, FileMode.Open, FileAccess.ReadWrite, FileShare.None)) book = new RecordBook(File);
        book.Add(Played.One(2));
        Assert.Equal(newer, System.IO.File.ReadAllText(Assert.Single(Copies("version-2"))));
        Assert.Equal(newer + Line(2), Text);
    }

    [Fact]
    public void A_match_that_could_not_be_saved_is_saved_with_the_next()
    {
        RecordBook book = Book(Head + Line(1));
        using (new FileStream(File, FileMode.Open, FileAccess.ReadWrite, FileShare.None))
        {
            book.Add(Played.One(2));
            book.Add(Played.One(3));
            Assert.Contains("could not be saved", book.Trouble);
            Assert.Equal(3, book.Tally.All.Matches);
        }
        Assert.Equal(Head + Line(1), Text);
        book.Add(Played.One(4));
        Assert.Equal("", book.Trouble);
        Assert.Equal(Head + Line(1) + Line(2) + Line(3) + Line(4), Text);
    }

    // ---- Damage ----

    [Fact]
    public void Zeros_at_the_end_cost_no_match() => Repairs(Head + Line(1) + Line(2) + new string('\0', 4096), 1, 2);

    [Fact]
    public void A_broken_line_in_the_middle_costs_only_itself() => Repairs(Head + Line(1) + Line(2).Replace("{", "") + Line(3), 1, 3);

    [Fact]
    public void Letters_that_the_disk_has_changed_are_noticed() => Repairs([.. Encoding.UTF8.GetBytes(Head + "{\"map\":\""), 0xC3, .. Encoding.UTF8.GetBytes(Line(1)[1..] + Line(2))], 2);

    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(3)]
    public void Random_bytes_are_kept_and_a_new_record_begins(int seed)
    {
        byte[] bytes = new byte[100_000];
        new Random(seed).NextBytes(bytes);
        Repairs(bytes);
    }

    [Fact]
    public void A_file_in_another_encoding_loses_nothing() => Repairs([.. Encoding.Unicode.GetPreamble(), .. Encoding.Unicode.GetBytes(Head + Line(1))], 1);

    [Fact]
    public void A_file_that_ends_anywhere_keeps_every_whole_line_and_takes_new_ones()
    {
        string whole = Head + Line(1) + Line(2);
        int first = (Head + Line(1)).Length;
        for (int length = 1; length < whole.Length; length += 3)
        {
            Book(whole[..length]).Add(Played.One(3));
            // A line is whole without its line end too.
            ulong[] left = length >= first - 1 ? length == whole.Length - 1 ? [1, 2, 3] : [1, 3] : [3];
            Assert.Equal(left, Seeds(new RecordBook(File)));
        }
    }

    [Fact]
    public void A_half_line_that_is_written_while_the_game_runs_does_not_swallow_the_next()
    {
        RecordBook book = Book(Head + Line(1));
        System.IO.File.AppendAllText(File, Line(2)[..40]);
        book.Add(Played.One(3));
        Assert.Equal([1UL, 3UL], Seeds(new RecordBook(File)));
        Assert.Contains(Line(2)[..40], System.IO.File.ReadAllText(Assert.Single(Copies())));
    }

    [Fact]
    public void Whatever_happens_to_the_bytes_no_exception_comes_out_and_nothing_is_lost()
    {
        var random = new Random(1961);
        byte[] whole = Encoding.UTF8.GetBytes(Head + Line(1) + Line(2) + Line(3));
        byte[] likely = Encoding.UTF8.GetBytes("{}[]\",:-+.eE0123456789\\u\n\r\0 nulltrue\u00E9");
        for (int n = 0; n < 1500; n++)
        {
            var bytes = whole.ToList();
            for (int change = random.Next(1, 6); change > 0; change--)
            {
                int at = random.Next(bytes.Count);
                byte to = random.Next(4) == 0 ? (byte)random.Next(256) : likely[random.Next(likely.Length)];
                switch (random.Next(4))
                {
                    case 0: bytes.Insert(at, to); break;
                    case 1: bytes.RemoveRange(at, Math.Min(random.Next(1, 30), bytes.Count - at)); break;
                    default: bytes[at] = to; break;
                }
                if (bytes.Count == 0) bytes.Add(to);
            }
            RecordBook book = Book([.. bytes]);
            _ = (book.Tally, book.Matches.Select(m => (m.Course, m.OwnTeam, m.TheirsToSea)).ToList(), Best.Of(book.Matches, Played.One(9)));
            byte[] now = System.IO.File.ReadAllBytes(File);
            if (now.SequenceEqual(bytes)) Assert.Empty(Copies());
            else Assert.Equal(bytes, System.IO.File.ReadAllBytes(Assert.Single(Copies())));
            foreach (string copy in Copies()) System.IO.File.Delete(copy);
        }
    }

    public static TheoryData<string, string> Nonsense => new()
    {
        // A piece of a good line, and what stands there instead.
        { "\"seconds\":600", "\"seconds\":\"600\"" }, { "\"seconds\":600", "\"seconds\":null" }, { "\"seconds\":600", "\"seconds\":NaN" }, { "\"seconds\":600", "\"seconds\":\"NaN\"" },
        { "\"seconds\":600", "\"seconds\":1e999" }, { "\"seconds\":600", "\"seconds\":-1" }, { "\"seconds\":600", "\"seconds\":1e300" }, { "\"seconds\":600", "\"seconds\":[]" },
        { "\"me\":0", "\"me\":2" }, { "\"me\":0", "\"me\":-1" }, { "\"me\":0", "\"me\":99999999999999999999" }, { "\"me\":0", "\"me\":0.5" }, { "\"me\":0", "\"me\":true" },
        { "\"team\":1", "\"team\":2" }, { "\"team\":1", "\"team\":-1" }, { "\"team\":1", "\"team\":2147483648" },
        { "\"earned\":0", "\"earned\":-5" }, { "\"lost_to_sea\":1", "\"lost_to_sea\":-1" }, { "\"lost_in_battle\":3", "\"lost_in_battle\":-3" },
        { "\"points\":0", "\"points\":-7" }, { "\"most_vents\":0", "\"most_vents\":-7" }, { "\"vents_taken\":0", "\"vents_taken\":-7" }, { "\"orders\":0", "\"orders\":-7" },
        { "\"lead_changes\":0", "\"lead_changes\":-7" }, { "\"points_to_win\":0", "\"points_to_win\":-7" },
        { "\"seed\":5", "\"seed\":-5" }, { "\"seed\":5", "\"seed\":18446744073709551616" },
        { "\"kind\":\"Bases\"", "\"kind\":null" }, { "\"kind\":\"Bases\"", "\"kind\":\"\"" }, { "\"kind\":\"Bases\"", "\"kind\":7" }, { "\"kind\":\"Bases\"", "\"kind\":\"\\ud800\"" },
        { "\"map\":\"Wadden Sea\"", "\"map\":null" }, { "\"result\":\"won\"", "\"result\":null" }, { "\"game\":\"0.15\"", "\"game\":null" }, { "\"weapons\":\"All\"", "\"weapons\":null" },
        { "\"ended\":\"2026", "\"ended\":\"0001" }, { "\"ended\":\"2026-12", "\"ended\":\"2026-13" }, { "\"ended\":\"2026", "\"ended\":\"\u0662\u0660\u0662\u0666" }, { "\"ended\":\"", "\"ended\":null,\"x\":\"" }, { "\"ended\"", "\"finished\"" },
        { "\"players\":[", "\"players\":null,\"x\":[" }, { "\"players\":[", "\"players\":[],\"x\":[" }, { "\"players\":[", "\"players\":[null," }, { "\"players\":[", "\"players\":[[]," },
        { "\"teams\":[", "\"teams\":null,\"x\":[" }, { "\"teams\":[", "\"teams\":[],\"x\":[" }, { "\"teams\":[", "\"teams\":[null," }, { "\"teams\":[", "\"teams\":{},\"x\":[" },
    };

    [Theory]
    [MemberData(nameof(Nonsense))]
    public void A_line_that_makes_no_sense_is_no_match(string good, string bad)
    {
        string line = Line(5);
        Assert.Contains(good, line);
        Repairs(Head + Line(1) + line.Replace(good, bad) + Line(2), 1, 2);
    }

    [Theory]
    [InlineData("null")]
    [InlineData("[]")]
    [InlineData("{}")]
    [InlineData("7")]
    [InlineData("\"text\"")]
    [InlineData("{\"tidebreak_record\":null}")]
    [InlineData("{\"tidebreak_record\":\"2\"}")]
    [InlineData("{\"tidebreak_record\"}")]
    public void Lines_of_something_else_are_no_matches(string line) => Repairs(Head + line + "\n" + Line(1), 1);

    [Fact]
    public void Deep_nesting_does_not_end_the_game()
    {
        string deep = new('[', 200_000);
        Repairs(Head + deep + "\n" + Line(1) + Line(2).Replace("\"seed\"", $"\"x\":{deep}{new string(']', 200_000)},\"seed\"") + "{\"tidebreak_record\":" + deep + "\n", 1);
    }

    [Fact]
    public void A_file_that_is_far_too_large_is_put_aside()
    {
        System.IO.File.WriteAllText(File, Head + Line(1));
        using (FileStream stream = System.IO.File.OpenWrite(File)) stream.SetLength((128L << 20) + 1); // it takes no room on the disk
        var book = new RecordBook(File);
        Assert.Empty(book.Matches);
        Assert.NotEqual("", book.Trouble);
        book.Add(Played.One(2));
        Assert.Equal(Head + Line(2), Text);
        Assert.Equal((128L << 20) + 1, new FileInfo(Assert.Single(Copies())).Length);
    }

    [Fact]
    public void Windows_line_ends_and_a_mark_at_the_start_are_no_damage()
    {
        RecordBook book = Book("\uFEFF" + (Head + Line(1) + Line(2)).Replace("\n", "\r\n"));
        Assert.Equal([1UL, 2UL], Seeds(book));
        book.Add(Played.One(3));
        book = new RecordBook(File);
        Assert.Equal([1UL, 2UL, 3UL], Seeds(book));
        Assert.Equal("", book.Trouble);
        Assert.Empty(Copies());
    }

    [Fact]
    public void The_same_match_counts_once()
    {
        RecordBook book = Book(Head + Line(1) + Line(2) + Line(1) + Line(2));
        Assert.Equal([1UL, 2UL], Seeds(book));
        Assert.Empty(book.Add(Played.One(2)));
        Assert.Equal(2, book.Tally.All.Matches);
        // The same seed can be played again.
        book.Add(Played.One(3) with { Seed = 2 });
        Assert.Equal(3, new RecordBook(File).Tally.All.Matches);
    }

    [Fact]
    public void Two_repairs_in_one_second_keep_both_files()
    {
        Book("first");
        Book("second");
        Assert.Equal(["first", "second"], Copies().Select(System.IO.File.ReadAllText).Order());
    }

    [Fact]
    public void A_repair_that_stopped_halfway_is_done_again()
    {
        // The new file is only half there, and the old one is still in its place.
        System.IO.File.WriteAllText(File + ".new", Head + Line(1)[..50]);
        Repairs(Head + Line(1) + "half\n" + Line(2), 1, 2);
        Assert.False(System.IO.File.Exists(File + ".new"));
    }

    [Fact]
    public void A_repair_that_fails_leaves_the_file_and_shows_the_matches()
    {
        Directory.CreateDirectory(File + ".new");
        string damaged = Head + Line(1) + "half";
        RecordBook book = Book(damaged);
        Assert.Equal([1UL], Seeds(book));
        Assert.NotEqual("", book.Trouble);
        Assert.Equal(damaged, Text);
        book.Add(Played.One(2));
        Assert.Equal(damaged + "\n" + Line(2), Text);
        Assert.Empty(Copies()); // nothing was replaced, and a copy at every start would fill the folder
    }

    // ---- Trying again, and deleting only what was seen ----

    [Fact]
    public void Coming_back_to_a_screen_opens_the_file_and_saves_what_waits()
    {
        System.IO.File.WriteAllText(File, Head + Line(1));
        RecordBook book;
        using (new FileStream(File, FileMode.Open, FileAccess.ReadWrite, FileShare.None))
        {
            book = new RecordBook(File);
            book.Add(Played.One(2));
            book.Retry();
            Assert.Equal((true, true), (book.Unread, book.Unsaved));
        }
        book.Retry();
        Assert.Equal((false, false, ""), (book.Unread, book.Unsaved, book.Trouble));
        Assert.Equal([1UL, 2UL], Seeds(book));
        Assert.Equal(Head + Line(1) + Line(2), Text);
    }

    [Fact]
    public void Matches_that_nobody_has_seen_are_not_deleted()
    {
        System.IO.File.WriteAllText(File, Head + Line(1));
        RecordBook book;
        using (new FileStream(File, FileMode.Open, FileAccess.ReadWrite, FileShare.None)) { book = new RecordBook(File); book.Add(Played.One(2)); }
        Assert.False(book.Delete());
        Assert.NotEqual("", book.Trouble);
        Assert.Equal([1UL, 2UL], Seeds(book));
        Assert.Equal(Head + Line(1), Text);
        Assert.True(book.Delete());
        Assert.False(System.IO.File.Exists(File));
    }

    [Fact]
    public void A_newer_file_is_copied_before_it_is_deleted()
    {
        string newer = "{\"tidebreak_record\":3}\n" + Line(1) + "{\"new\":1}\n";
        Assert.True(Book(newer).Delete());
        Assert.False(System.IO.File.Exists(File));
        Assert.Equal(newer, System.IO.File.ReadAllText(Assert.Single(Copies("version-3"))));
    }

    [Fact]
    public void The_share_of_wins_is_never_all_or_nothing_when_that_is_not_true()
    {
        Assert.Equal(99, new Tally(Enumerable.Range(1, 200).Select(n => Played.One(n, n == 1 ? PlayedMatch.Loss : PlayedMatch.Win))).All.Percent);
        Assert.Equal(1, new Tally(Enumerable.Range(1, 300).Select(n => Played.One(n, n == 1 ? PlayedMatch.Win : PlayedMatch.Loss))).All.Percent);
    }

    [Fact]
    public void Several_enemies_are_compared_by_all_their_levels()
    {
        PlayedMatch Against(params string[] levels) => Played.One(1) with { Players = [new(0, "france"), .. levels.Select((l, n) => new PlayedPlace(1 + n, null, l))], Teams = [.. Enumerable.Repeat(new PlayedTeam(), 1 + levels.Length)] };
        Assert.NotEqual(Against("Admiral", "Easy").Course, Against("Admiral", "Admiral").Course);
        Assert.Equal(Against("Admiral", "Easy").Course, Against("Easy", "Admiral").Course);
    }

    // ---- Other versions ----

    [Fact]
    public void A_newer_file_is_copied_before_the_first_new_line_and_loses_nothing()
    {
        string newer = "{\"tidebreak_record\":7,\"more\":{}}\n" + Line(1) + "{\"season\":3}\n" + Line(2).Replace("\"seed\"", "\"medals\":[1,2],\"seed\"") + "\u00A7 not even JSON";
        RecordBook book = Book(newer);
        Assert.Equal([1UL, 2UL], Seeds(book));
        Assert.Contains("newer", book.Trouble);
        Assert.Equal(newer, Text);
        Assert.Empty(Copies("version"));
        book.Add(Played.One(3));
        book.Add(Played.One(4));
        Assert.Equal(newer, System.IO.File.ReadAllText(Assert.Single(Copies("version-7"))));
        Assert.Equal(newer + "\n" + Line(3) + Line(4), Text);
        Assert.Empty(Copies());
        Assert.Equal([1UL, 2UL, 3UL, 4UL], Seeds(new RecordBook(File)));
    }

    [Fact]
    public void A_newer_file_that_goes_away_meanwhile_does_not_stop_the_saving()
    {
        RecordBook book = Book("{\"tidebreak_record\":2}\n" + Line(1));
        System.IO.File.Delete(File);
        book.Add(Played.One(2));
        Assert.Equal(Head + Line(2), Text);
    }

    [Fact]
    public void A_repair_keeps_facts_that_this_version_does_not_know()
    {
        string known = Line(1).Replace("\"seed\"", "\"best_wave\":12,\"seed\"").Replace("\"team\":0", "\"team\":0,\"medal\":\"gold\"");
        Repairs(Head + known + "broken\n", 1);
        Assert.StartsWith(Head + known, Text);
    }

    [Fact]
    public void Names_of_later_versions_count_as_played()
    {
        RecordBook book = Book(Head + (Played.One(1, "wave 12", kind: "Survival", country: "atlantis", level: "Nightmare", map: "Moon") with { Weapons = "Lasers" }).Line() + "\n");
        Assert.Equal("", book.Trouble);
        Assert.Equal((1, 0, 0, 0), (book.Tally.All.Matches, book.Tally.All.Won, book.Tally.All.Lost, book.Tally.All.Percent));
        Assert.Equal(("atlantis", "Survival", "Nightmare", "Moon"), (book.Tally.Favourite, book.Tally.Kinds.Keys.Single(), book.Tally.Levels.Keys.Single(), book.Tally.Maps.Keys.Single()));
    }

    // ---- What may go in ----

    [Fact]
    public void A_match_that_makes_no_sense_is_not_saved_and_stops_nothing()
    {
        RecordBook book = Book(Head + Line(1));
        foreach (PlayedMatch bad in (PlayedMatch[])[new(), Played.One(2) with { Players = [] }, Played.One(3, seconds: double.NaN), Played.One(4) with { Me = 5 }, Played.One(5, seconds: double.PositiveInfinity)])
            Assert.Empty(book.Add(bad));
        Assert.Equal(1, book.Tally.All.Matches);
        Assert.Equal(Head + Line(1), Text);
    }

    [Theory]
    [InlineData(1970)]
    [InlineData(1980)]
    [InlineData(2000)]
    [InlineData(2099)]
    public void A_computer_with_a_wrong_clock_keeps_its_matches(int year)
    {
        new RecordBook(File).Add(Played.One(1) with { Ended = new DateTime(year, 1, 1, 0, 3, 0, DateTimeKind.Utc) });
        var book = new RecordBook(File);
        Assert.Equal((1, ""), (book.Tally.All.Matches, book.Trouble));
    }

    [Fact]
    public void After_deleting_it_goes_on_from_nothing()
    {
        RecordBook book = Book(Head + Line(1) + "broken\n");
        book.Add(Played.One(2));
        Assert.True(book.Delete());
        Assert.False(System.IO.File.Exists(File));
        Assert.Equal((0, 0, ""), (book.Matches.Count, book.Tally.All.Matches, book.Trouble));
        Assert.Single(Copies());
        Assert.Equal(BestKind.FirstWin, book.Add(Played.One(2)).Single().Kind); // even the same match
        Assert.Equal(Head + Line(2), Text);
    }

    [Fact]
    public void What_was_not_saved_is_gone_after_deleting()
    {
        RecordBook book = Book(Head);
        using (new FileStream(File, FileMode.Open, FileAccess.ReadWrite, FileShare.None)) book.Add(Played.One(1));
        book.Delete();
        book.Add(Played.One(2));
        Assert.Equal(Head + Line(2), Text);
    }

    [Theory]
    [InlineData("ar-EG")]
    [InlineData("ar-SA")]
    [InlineData("de-DE")]
    [InlineData("th-TH")]
    [InlineData("fa-IR")]
    [InlineData("tr-TR")]
    public void The_language_of_the_computer_changes_nothing_in_the_file(string language)
    {
        string there = Head + Played.One(1, seconds: 1234.55).Line() + "\n";
        CultureInfo before = CultureInfo.CurrentCulture;
        try
        {
            CultureInfo.CurrentCulture = new CultureInfo(language);
            if (language == "th-TH") Assert.Equal("2569", new DateTime(2026, 1, 1).ToString("yyyy")); // the languages are really there
            new RecordBook(File).Add(Played.One(1, seconds: 1234.55));
            Assert.Equal(there, Text);
            Assert.Equal(1234.55, Book(there + "broken\n").Tally.All.Seconds);
            Assert.Matches(@"record-damaged-20\d\d-\d\d-\d\d-\d{6}\.jsonl$", Assert.Single(Copies()));
            Book("{\"tidebreak_record\":2}\n").Add(Played.One(2));
            Assert.Single(Copies("version-2"));
        }
        finally { CultureInfo.CurrentCulture = before; }
    }

    [Fact]
    public void Thousands_of_matches_are_quick()
    {
        const int many = 20_000;
        string[] results = [PlayedMatch.Win, PlayedMatch.Loss], countries = ["france", "russia", "usa"];
        string text = Head + string.Concat(Enumerable.Range(1, many).Select(n => Played.One(n, results[n % 2], 100 + n % 977, countries[n % 3]).Line() + "\n"));
        System.IO.File.WriteAllText(File, text);
        var clock = Stopwatch.StartNew();
        var book = new RecordBook(File);
        long read = clock.ElapsedMilliseconds;
        Assert.Equal(many / 2, book.Tally.All.Won);
        long counted = clock.ElapsedMilliseconds;
        book.Add(Played.One(many + 1));
        output.WriteLine($"{many:N0} matches, {text.Length / 1024:N0} KB: read in {read} ms, counted in {counted - read} ms, one more in {clock.ElapsedMilliseconds - counted} ms");
        Assert.True(clock.ElapsedMilliseconds < 10_000, $"{clock.ElapsedMilliseconds} ms");
    }
}

public class RecordTallyTests
{
    private const string Won = PlayedMatch.Win, Lost = PlayedMatch.Loss;

    [Fact]
    public void Everything_is_counted_from_the_facts()
    {
        PlayedMatch[] all =
        [
            Played.One(1, Won, 700, "france", "Easy", "A", "Vents"),
            Played.One(2, Won, 500, "usa", "Hard", "A"),
            Played.One(3, Lost, 90, "usa", "Hard", "B"),
            Played.One(4, "left", 900, null, "Hard", "B"),
            Played.One(5, Won, 500, "france", "Easy", "B"),
            Played.One(6, Lost, 900, "france", "Hard", "B"),
        ];
        var tally = new Tally(all);
        Assert.Equal((6, 3, 2, 60, 3590.0), (tally.All.Matches, tally.All.Won, tally.All.Lost, tally.All.Percent, tally.All.Seconds));
        Assert.Equal((6, 18, 12, 42), (tally.All.LostToSea, tally.All.LostInBattle, tally.All.TheirsToSea, tally.All.TheirsInBattle));
        // Of two equal ones the earlier. A fast loss is no best time.
        Assert.Equal((all[1], all[3], all[5]), (tally.All.Fastest, tally.All.Longest, tally.All.Last));
        Assert.Equal([("", 1, 0), ("france", 3, 2), ("usa", 2, 1)], Groups(tally.Countries));
        Assert.Equal([("Easy", 2, 2), ("Hard", 4, 1)], Groups(tally.Levels));
        Assert.Equal([("A", 2, 2), ("B", 4, 1)], Groups(tally.Maps));
        Assert.Equal([("Bases", 5, 2), ("Vents", 1, 1)], Groups(tally.Kinds));
        Assert.Equal((33, all[4], all[5]), (tally.Levels["Hard"].Percent, tally.Levels["Easy"].Fastest, tally.Countries["france"].Longest));
    }

    private static (string, int, int)[] Groups(IReadOnlyDictionary<string, Sum> groups) => [.. groups.OrderBy(g => g.Key, StringComparer.Ordinal).Select(g => (g.Key, g.Value.Matches, g.Value.Won))];

    [Theory]
    [InlineData("", 0, 0, 0)]
    [InlineData("w", 1, 1, 100)]
    [InlineData("l", 0, 0, 0)]
    [InlineData("wwlw", 1, 2, 75)]
    [InlineData("wwwlww", 2, 3, 83)]
    [InlineData("wwllllll", 0, 2, 25)]
    [InlineData("wwllllllllllllll", 0, 2, 13)] // 12.5
    [InlineData("w?w", 2, 2, 100)] // neither won nor lost: it does not break a row
    [InlineData("??", 0, 0, 0)]
    public void Rows_and_percent(string results, int row, int longest, int percent)
    {
        var tally = new Tally(results.Select((r, n) => Played.One(n, r switch { 'w' => Won, 'l' => Lost, _ => "draw" })));
        Assert.Equal((row, longest, percent), (tally.Row, tally.LongestRow, tally.All.Percent));
    }

    [Theory]
    [InlineData("a", "a")]
    [InlineData("ab", "b")]
    [InlineData("aba", "a")]
    [InlineData("aabb", "b")]
    [InlineData("abab", "b")]
    [InlineData("abba", "a")]
    [InlineData("aabbcca", "a")]
    [InlineData("aab", "a")]
    [InlineData("---ab-", "b")]
    [InlineData("--", null)]
    public void The_favourite_is_played_most_and_of_equals_last(string countries, string? favourite) =>
        Assert.Equal(favourite, new Tally(countries.Select((c, n) => Played.One(n, country: c == '-' ? n % 2 == 0 ? null : "" : c.ToString()))).Favourite);

    [Fact]
    public void Very_large_numbers_are_added_correctly()
    {
        PlayedTeam huge = new(LostInBattle: int.MaxValue, LostToSea: int.MaxValue);
        PlayedMatch match = Played.One(1) with { Players = [new(0), new(1, null, "Easy"), new(2, null, "Easy")], Teams = [huge, huge, huge] };
        var tally = new Tally([match, match]);
        Assert.Equal((2L * int.MaxValue, 4L * int.MaxValue, 4L * int.MaxValue), (tally.All.LostToSea, tally.All.TheirsToSea, tally.All.TheirsInBattle));
    }

    [Fact]
    public void Eight_players_in_several_teams_are_counted_for_the_own_team()
    {
        PlayedMatch match = Played.One(1) with
        {
            Me = 3,
            Players = [new(0, "usa", "Admiral"), new(1, "france", "Hard"), new(2, "russia", "Medium"), new(1, "japan"), new(2, "china", "Easy"), new(2, "india", "Easy"), new(3, "italy", "Hard"), new(3, "iran", "Hard")],
            Teams = [new(LostInBattle: 1, LostToSea: 10), new(LostInBattle: 2, LostToSea: 20), new(LostInBattle: 4, LostToSea: 40), new(LostInBattle: 8, LostToSea: 80)],
        };
        match = PlayedMatch.Read(match.Line())!;
        Assert.Equal(("2v1v2v3", "Admiral"), (match.Sides, match.Level));
        Tally tally = new([match]);
        Assert.Equal((20, 2, 130, 13), (tally.All.LostToSea, tally.All.LostInBattle, tally.All.TheirsToSea, tally.All.TheirsInBattle));
        Assert.Equal("japan", tally.Favourite);
    }

    [Fact]
    public void Survival_without_an_enemy_player_counts()
    {
        PlayedMatch match = Played.One(1, kind: "Survival") with { Players = [new(0, "france")], Teams = [new(LostToSea: 2)] };
        match = PlayedMatch.Read(match.Line())!;
        Assert.Equal(("", "1", 0L), (match.Level, match.Sides, match.TheirsToSea));
        Assert.Equal(1, new Tally([match]).Levels[""].Won);
    }

    [Theory]
    [InlineData("Medium", "Easy", "Medium", "Easy")]
    [InlineData("Admiral", "Easy", "Admiral", "Hard")]
    [InlineData("Easy", "Easy", "Nightmare")]
    [InlineData("Nightmare", null, "Nightmare")] // a level of a later version beside a person
    [InlineData("", null, null)]
    public void The_level_is_that_of_the_best_enemy(string level, params string?[] enemies)
    {
        PlayedMatch match = Played.One(1) with { Players = [new(0), new(0, null, "Admiral"), .. enemies.Select(e => new PlayedPlace(1, null, e))] };
        Assert.Equal(level, match.Level);
    }
}

public class RecordBestTests
{
    private const string Won = PlayedMatch.Win, Lost = PlayedMatch.Loss;
    private static BestKind[] Kinds(PlayedMatch match, params PlayedMatch[] before) => [.. Best.Of(before, match).Select(b => b.Kind)];

    [Fact]
    public void The_first_win_and_the_first_on_a_level()
    {
        PlayedMatch hard = Played.One(9, level: "Hard");
        Assert.Equal([BestKind.FirstWin], Kinds(hard));
        Assert.Equal([BestKind.FirstWin], Kinds(hard, Played.One(1, Lost, level: "Hard")));
        Assert.Equal([BestKind.FirstOnLevel], Kinds(hard, Played.One(1, Won), Played.One(2, Lost, level: "Hard")));
        Assert.Empty(Kinds(hard, Played.One(1, Won, level: "Hard")));
        Assert.Empty(Kinds(Played.One(9, level: ""), Played.One(1, Won))); // no level, nothing to be first on
    }

    [Fact]
    public void Only_a_win_brings_something()
    {
        Assert.Empty(Kinds(Played.One(9, Lost, 1), Played.One(1), Played.One(2)));
        Assert.Empty(Kinds(Played.One(9, "draw", 1), Played.One(1), Played.One(2)));
    }

    [Theory]
    [InlineData(599.95, true)]
    [InlineData(599, true)]
    [InlineData(600, false)]
    [InlineData(600.05, false)]
    [InlineData(601, false)]
    public void Only_a_whole_second_is_faster(double seconds, bool faster)
    {
        PlayedMatch first = Played.One(1, seconds: 600.9), lost = Played.One(2, Lost, 60);
        Best[] news = Best.Of([Played.One(0, seconds: 800), first, lost], Played.One(9, seconds: seconds));
        Assert.Equal(faster ? [new Best(BestKind.Faster, first)] : [], news);
    }

    [Fact]
    public void Times_are_compared_only_on_the_same_course()
    {
        PlayedMatch fast = Played.One(9, seconds: 100), same = Played.One(1);
        Assert.Equal([BestKind.Faster], Kinds(fast, same));
        Assert.Equal([BestKind.Faster], Kinds(fast, same with { Seed = 77, Weapons = "None", Players = [new(0, "usa"), new(1, "iran", "Medium")] }));
        PlayedPlace me = same.Players[0], enemy = same.Players[1];
        foreach (PlayedMatch other in (PlayedMatch[])
        [
            same with { Kind = "Vents" }, same with { Map = "Other" }, same with { UnlimitedMoney = true }, same with { Sea = "LowWater" }, same with { Players = [me, enemy, enemy] }, same with { Players = [me, new(0, null, "Medium"), enemy] },
            Played.One(2, Won, level: "Easy"), same with { Result = "draw" },
        ])
            Assert.DoesNotContain(BestKind.Faster, Kinds(fast, other));
        // The place of the player and the order of the teams make no other course.
        Assert.Equal([BestKind.Faster], Kinds(fast, same with { Me = 1, Players = [enemy, me] }));
    }

    [Fact]
    public void A_row_is_news_when_it_is_the_longest()
    {
        var before = new List<PlayedMatch>();
        var rows = new List<int>();
        foreach (char result in "wwwwlwwwwwlwww")
        {
            PlayedMatch match = Played.One(before.Count, result == 'w' ? Won : Lost);
            rows.Add(Best.Of(before, match).SingleOrDefault(b => b.Kind == BestKind.Row)?.Count ?? 0);
            before.Add(match);
        }
        Assert.Equal([0, 0, 3, 4, 0, 0, 0, 0, 0, 5, 0, 0, 0, 0], rows);
    }

    [Fact]
    public void The_most_important_comes_first() =>
        Assert.Equal([BestKind.FirstOnLevel, BestKind.Row], Kinds(Played.One(9, level: "Hard", seconds: 5), Played.One(1), Played.One(2)));
}

public class RecordOfAMatchTests
{
    [Theory]
    [InlineData(MatchMode.Vents)]
    [InlineData(MatchMode.Bases)]
    public void The_facts_are_those_of_the_match(MatchMode mode)
    {
        MatchSetup setup = (mode == MatchMode.Bases ? Today.Bases(3, BotLevel.Admiral, BotLevel.Easy) with { UnlimitedMoney = true, Weapons = MassWeapons.National } : Today.Duel(3, BotLevel.Easy, BotLevel.Hard) with { MapKnown = true }).With("france", null);
        var match = new Match(setup);
        int[] most = new int[2];
        var ended = new DateTime(2026, 12, 25, 20, 0, 0, DateTimeKind.Utc);
        while (match.Winner < 0 && match.World.Tick < 60 * 60 * Tide.TicksPerSecond)
        {
            if (match.World.Tick % 5000 == 0) Assert.Throws<ArgumentException>(() => PlayedMatch.Of(match, 0, most, ended, "0.15", 0)); // not over, so no facts
            match.Step();
            for (int team = 0; team < 2; team++) most[team] = Math.Max(most[team], match.Owner.Count(o => o == team));
        }
        Assert.InRange(match.Winner, 0, 1);

        ulong print = match.Fingerprint();
        PlayedMatch[] both = [.. new[] { 0, 1 }.Select(me => PlayedMatch.Read(PlayedMatch.Of(match, me, most, ended.ToLocalTime(), "0.15", 12).Line())!)];
        Assert.Equal(print, match.Fingerprint());

        bool bases = mode == MatchMode.Bases;
        for (int me = 0; me < 2; me++)
        {
            PlayedMatch played = both[me];
            Assert.Equal((me == match.Winner, me != match.Winner, me), (played.Won, played.Lost, played.Me));
            Assert.Equal((ended, "0.15", 3UL, mode.ToString(), setup.Map, 12), (played.Ended, played.Game, played.Seed, played.Kind, played.Map, played.Orders));
            Assert.Equal(match.World.Tick, played.Seconds * Tide.TicksPerSecond, 6);
            Assert.Equal((bases ? 0 : 1000, match.LeadChanges, bases, !bases, setup.Weapons.ToString()), (played.PointsToWin, played.LeadChanges, played.UnlimitedMoney, played.MapKnown, played.Weapons));
            for (int team = 0; team < 2; team++)
            {
                Assert.Equal(new PlayedTeam(bases ? 0 : match.Score(team), match.VentsTaken[team], most[team], match.World.LostInBattle[team], match.World.LostToWater[team]), played.Teams[team]);
                Assert.Equal(new PlayedPlace(team, team == 0 ? "france" : null, setup.Players[team].Computer.ToString(), bases ? match.Players[team].Earned : 0), played.Players[team]);
            }
        }
        Assert.Equal((both[0].OwnTeam, both[0].Own), (both[1].Teams[0], both[1].Enemies.Single()));
        Assert.True(both[0].Teams.Sum(t => t.LostInBattle) > 0 && most.Max() > 0);
        if (!bases) Assert.InRange(both[0].Teams[match.Winner].Points, 1000, 1001);
    }

    [Fact]
    public void A_match_of_two_writes_the_same_line_as_before_there_were_more_teams()
    {
        MatchSetup setup = Today.Duel(3, BotLevel.Easy, BotLevel.Hard).With("france", "russia");
        var match = new Match(setup);
        while (match.Winner < 0) match.Step();
        string line = PlayedMatch.Of(match, 0, [2, 3], new DateTime(2026, 12, 25, 20, 0, 0, DateTimeKind.Utc), "0.15", 12).Line();
        string[] names = [.. System.Text.Json.JsonDocument.Parse(line).RootElement.EnumerateObject().Select(p => p.Name)];
        Assert.Equal(["ended", "game", "seed", "kind", "map", "result", "seconds", "me", "players", "teams", "weapons", "unlimited_money", "map_known", "sea", "points_to_win", "lead_changes", "orders"], names);
        Assert.Contains($"\"most_vents\":2,\"lost_in_battle\":{match.World.LostInBattle[0]}", line);
        Assert.Contains($"\"most_vents\":3,\"lost_in_battle\":{match.World.LostInBattle[1]}", line);
        Assert.Equal(line, PlayedMatch.Read(line)!.Line());
    }

    [Fact]
    public void A_team_that_is_out_has_lost_while_the_others_play_on()
    {
        var match = new Match(MatchSetup.Teams(3, Rules.Map.PracticeEight, "1v2v1"));
        match.Step();
        World world = match.World;
        var ended = new DateTime(2026, 12, 25, 20, 0, 0, DateTimeKind.Utc);
        void Raze(int player) { for (int i = 0; i < world.Count; i++) if (world.Alive[i] && world.Player[i] == player && world.TypeOf(i).IsCore) world.Remove(i, EventKind.Destroyed); match.Step(); }
        Raze(0);
        Assert.True(match.Winner < 0);
        PlayedMatch lost = PlayedMatch.Read(PlayedMatch.Of(match, 0, [4, 5, 6], ended, "0.15", 1).Line())!;
        Assert.Equal((true, false, "1v1v2"), (lost.Lost, lost.Won, lost.Sides));
        Assert.Equal([4, 5, 6], lost.Teams.Select(t => t.MostVents!.Value));
        // Those who still fight have no result yet, also the one whose ally goes on for him.
        Raze(1);
        Assert.True(match.Players[1].Out);
        foreach (int player in (int[])[1, 2, 3]) Assert.Throws<ArgumentException>(() => PlayedMatch.Of(match, player, [], ended, "0.15", 0));
        Raze(3);
        Assert.Equal(1, match.Winner);
        Assert.True(PlayedMatch.Of(match, 1, [], ended, "0.15", 0).Won && PlayedMatch.Of(match, 3, [], ended, "0.15", 0).Lost);
    }
}
