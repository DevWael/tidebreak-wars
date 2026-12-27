using System.Buffers.Binary;
using System.Security.Cryptography;
using System.Text;
using TidebreakWars.Record;
using TidebreakWars.Rules;
using TidebreakWars.Saves;
using Xunit;

namespace TidebreakWars.Rules.Tests;

/// <summary>The files of saved matches, and the folder they are in.</summary>
public sealed class SaveTests : IDisposable
{
    private readonly string _folder = Directory.CreateTempSubdirectory("tidebreak-saves-").FullName;
    private readonly SaveShelf _shelf;
    public SaveTests() => _shelf = Shelf();
    public void Dispose() => Directory.Delete(_folder, true);

    private SaveShelf Shelf(string game = "1.0", string build = "A") => new(_folder, game, build);
    private static readonly byte[] Match = [.. Enumerable.Range(0, 50_000).Select(n => (byte)(n * n >> 5))], Screen = [1, 2, 3], Picture = [9, 8, 7];
    private static SaveHead Head(string name = "", SaveKind kind = SaveKind.Named, string match = "M1", int tick = 100) => new() { Name = name, Kind = kind, Match = match, Map = "Wadden Sea", Mode = "Bases", Tick = tick, Players = [new(0, "france"), new(1, "russia", "Hard")] };
    private string PathOf(string file) => Path.Combine(_folder, file);
    private string[] Files() => [.. Directory.GetFiles(_folder).Select(f => Path.GetFileName(f)).Where(f => f.EndsWith(SaveShelf.Ending)).Order()];
    private void Put(string name = "", SaveKind kind = SaveKind.Named, string match = "M1", int tick = 100, byte[]? bytes = null) => Assert.Null(_shelf.Save(Head(name, kind, match, tick), Picture, bytes ?? Match, Screen));

    [Fact]
    public void A_save_comes_back_as_it_was()
    {
        Put("My Flood");
        SaveEntry entry = Assert.Single(_shelf.List());
        Assert.Equal((SaveTrouble.None, "My Flood", "1.0", false), (entry.Trouble, entry.Head!.Name, entry.Head.Game, entry.Ended));
        Assert.Equal(Picture, entry.Picture);
        Assert.InRange(entry.Head.Saved, DateTime.UtcNow.AddMinutes(-1), DateTime.UtcNow);
        var open = Shelf().Open(entry.File);
        Assert.Null(open.Wrong);
        Assert.Equal(Match, open.Match);
        Assert.Equal(Screen, open.Screen);
        Assert.Equal(entry.Head.Players, open.Head.Players);
    }

    [Fact]
    public void Saves_of_the_same_name_replace_each_other_and_others_do_not()
    {
        Put("one"); Put("two"); Put("ONE ", tick: 200);
        Assert.Equal(["ONE", "two"], _shelf.List().Select(e => e.Head!.Name));
        foreach (string odd in (string[])["../../x", "a/b\\c:*?\"<>|", "con", "line\nbreak\0", new string('w', 300), "", "Été 潮"]) Put(odd);
        Assert.Equal(9, _shelf.List().Length);
        Assert.All(Files(), f => Assert.Matches(@"^match-[\d-]+\.tidesave$", f));
        Assert.All(_shelf.List(), e => Assert.True(e.Head!.Name.Length <= 40 && !e.Head.Name.Any(char.IsControl)));
    }

    [Fact]
    public void Saves_by_themselves_take_turns()
    {
        for (int n = 1; n <= SaveShelf.Autos + 3; n++) Put(kind: SaveKind.Auto, tick: n);
        Assert.Equal(Enumerable.Range(4, SaveShelf.Autos).Reverse(), _shelf.List().Select(e => e.Head!.Tick));
        // A broken one makes room first.
        string third = _shelf.List()[2].File;
        File.WriteAllText(PathOf(third), "nothing");
        Put(kind: SaveKind.Auto, tick: 99);
        Assert.Equal(third, _shelf.List()[0].File);
        Put(kind: SaveKind.Quick, tick: 5); Put(kind: SaveKind.Quick, tick: 6);
        Assert.Equal(6, _shelf.QuickSave()!.Head!.Tick);
        Assert.Equal(SaveShelf.Autos + 1, Files().Length);
    }

    [Fact]
    public void The_newest_is_the_newest_also_when_the_clock_was_set_back()
    {
        // Seven saves from a clock that is an hour ahead.
        for (int n = 1; n <= SaveShelf.Autos; n++) Put(kind: SaveKind.Auto, tick: n);
        Put("early", tick: 6); Put(kind: SaveKind.Quick, tick: 7);
        byte[] key = File.ReadAllBytes(PathOf("key"));
        foreach (string file in Files())
        {
            var open = SaveFile.Open(File.ReadAllBytes(PathOf(file)), key, "A");
            File.WriteAllBytes(PathOf(file), SaveFile.Pack(open.Head! with { Saved = open.Head.Saved.AddHours(1) }, Picture, open.Match, open.Screen, key));
        }
        var later = Shelf(); // the game was started again since
        for (int n = 8; n <= 10; n++) Assert.Null(later.Save(Head(kind: SaveKind.Auto, tick: n), Picture, Match, Screen));
        Assert.Equal([10, 9, 8, 7, 6, 5, 4], later.List().Select(e => e.Head!.Tick));
        Assert.Equal(10, later.Newest()!.Head!.Tick);
        // A save from somewhere else with the last number that there is must not be the end of saving.
        var last = SaveFile.Pack(Head("last") with { Game = "1.0", Build = "A", Saved = DateTime.UtcNow, Number = 1L << 60 }, Picture, Match, Screen, new byte[32]);
        File.WriteAllBytes(PathOf("last" + SaveShelf.Ending), last);
        Put(kind: SaveKind.Quick, tick: 11);
        Assert.Equal(11, _shelf.List()[0].Head!.Tick);
    }

    /// <summary>What cannot be read or deleted beside the saves must not hide them.</summary>
    [Fact]
    public void Saves_are_listed_whatever_else_is_in_the_folder()
    {
        Put("one", match: "A", tick: 10);
        _shelf.End("B");
        using (new FileStream(PathOf("ended.txt"), FileMode.Open, FileAccess.Read, FileShare.None)) // another program holds it
        {
            string file = Assert.Single(_shelf.List()).File;
            Assert.Equal((null, 0), (_shelf.Open(file).Wrong, _shelf.Open(file).Head.WentBack));
            _shelf.End("A");
        }
        _shelf.End("C");
        Assert.Equal(["B", "C"], File.ReadAllLines(PathOf("ended.txt"))); // what could not be read was not lost
    }

    [Fact]
    public void A_match_that_was_left_is_not_pushed_out_by_another()
    {
        for (int n = 1; n <= 3; n++) Put(kind: SaveKind.Auto, match: "left", tick: n);
        for (int n = 10; n < 30; n++) Put(kind: SaveKind.Auto, match: "long", tick: n);
        Assert.Equal(3, Assert.Single(_shelf.List(), e => e.Head!.Match == "left").Head!.Tick);
        Assert.Equal([29, 28, 27, 26], _shelf.List().Where(e => e.Head!.Match == "long").Select(e => e.Head!.Tick));
        // Five matches that were left, and a sixth: the one that was left first goes.
        foreach (string match in (string[])["a", "b", "c", "d"]) Put(kind: SaveKind.Auto, match: match, tick: 50);
        Assert.Equal(["a", "b", "c", "d", "long"], _shelf.List().Select(e => e.Head!.Match).Order());
    }

    [Fact]
    public void The_save_that_is_loaded_is_not_the_one_that_makes_room()
    {
        for (int n = 1; n <= SaveShelf.Autos; n++) Put(kind: SaveKind.Auto, match: $"M{n}", tick: n);
        SaveEntry oldest = _shelf.List()[^1];
        Assert.Null(_shelf.Save(Head(kind: SaveKind.Auto, match: "running", tick: 70), Picture, Match, Screen, oldest.File));
        Assert.Contains(_shelf.List(), e => e.File == oldest.File && e.Head!.Match == oldest.Head!.Match);
        Assert.Contains(_shelf.List(), e => e.Head!.Match == "running");
    }

    [Fact]
    public void Going_on_is_offered_until_the_match_is_over()
    {
        Assert.Null(_shelf.Newest());
        Put("mine", match: "A", tick: 10); Put(kind: SaveKind.Auto, match: "B", tick: 20); Put(kind: SaveKind.Auto, match: "B", tick: 30);
        Assert.Equal(30, _shelf.Newest()!.Head!.Tick);
        _shelf.End("B");
        Assert.Equal("mine", _shelf.Newest()!.Head!.Name);
        _shelf.End("A");
        Assert.Null(_shelf.Newest());
        Assert.True(Assert.Single(_shelf.List()).Ended); // what the player saved himself stays
        Assert.Null(_shelf.Open(Files()[0]).Wrong);
    }

    [Fact]
    public void Going_back_is_counted_and_going_on_is_not()
    {
        Put("early", tick: 100); Put(kind: SaveKind.Auto, tick: 500);
        string early = _shelf.Named("early")!.File, late = _shelf.Newest()!.File;
        Assert.Equal(0, _shelf.Open(late).Head.WentBack);
        Assert.Equal(1, _shelf.Open(early).Head.WentBack);
        Assert.Equal(0, _shelf.Open(late).Head.WentBack - 1); // the match has it from now on, whichever of its saves goes on
        Assert.Equal(2, _shelf.Open(late, "M1", 501).Head.WentBack);
        Assert.Equal(3, _shelf.Open(late, "other", 9000).Head.WentBack); // it was at 501 once
        // Whoever deletes the later saves has been there all the same.
        Put("a", match: "M2", tick: 100); Put("b", match: "M2", tick: 900);
        Assert.True(_shelf.Delete(_shelf.Named("b")!.File));
        Assert.Equal([1, 2], new[] { 1, 2 }.Select(_ => Shelf().Open(_shelf.Named("a")!.File).Head.WentBack));
    }

    // ---- What must be refused ----

    [Fact]
    public void Every_damaged_byte_and_every_short_file_is_noticed()
    {
        Put("good", bytes: [.. Match.Take(3000)]);
        string file = Files()[0];
        byte[] good = File.ReadAllBytes(PathOf(file));
        for (int n = 0; n < good.Length; n += n < 700 ? 1 : 13)
        {
            byte[] bad = [.. good];
            bad[n] ^= 0x10;
            File.WriteAllBytes(PathOf(file), bad);
            Assert.NotNull(_shelf.Open(file).Wrong);
            File.WriteAllBytes(PathOf(file), good[..n]);
            Assert.NotNull(_shelf.Open(file).Wrong);
            _shelf.List();
        }
        File.WriteAllBytes(PathOf(file), [.. good, 0]);
        Assert.Contains("damaged", _shelf.Open(file).Wrong);
        File.WriteAllBytes(PathOf(file), good);
        Assert.Null(_shelf.Open(file).Wrong);
    }

    [Fact]
    public void Each_refusal_has_its_own_sentence()
    {
        Put("x");
        string file = Files()[0];
        Assert.Contains("from version 1.0. It does not work in version 1.1", Shelf("1.1", "B").Open(file).Wrong);
        Assert.Contains("another version", Shelf("1.0", "B").Open(file).Wrong);
        Assert.Equal(SaveTrouble.OtherVersion, Shelf("1.1", "B").List()[0].Trouble);
        byte[] later = File.ReadAllBytes(PathOf(file));
        later[7] = (byte)'2'; // a later layout, with a sum that is right
        SHA256.HashData(later.AsSpan(0, later.Length - 32)).CopyTo(later.AsSpan(later.Length - 32));
        File.WriteAllBytes(PathOf("later" + SaveShelf.Ending), later);
        Assert.Contains("another version", _shelf.Open("later" + SaveShelf.Ending).Wrong);
        File.WriteAllText(PathOf("text" + SaveShelf.Ending), "Dear diary, today the sea came back.");
        Assert.Contains("not a saved match", _shelf.Open("text" + SaveShelf.Ending).Wrong);
        Assert.Contains("not there", _shelf.Open("gone" + SaveShelf.Ending).Wrong);
        // The same file in the folder of somebody else.
        string other = Directory.CreateTempSubdirectory("tidebreak-other-").FullName;
        File.Copy(PathOf(file), Path.Combine(other, file));
        Assert.Contains("another computer", new SaveShelf(other, "1.0", "A").Open(file).Wrong);
        Directory.Delete(other, true);
        Assert.Null(_shelf.Open(file).Wrong);
    }

    [Fact]
    public void Wild_lengths_are_refused_without_much_memory()
    {
        byte[] key = new byte[32], good = SaveFile.Pack(Head() with { Game = "1", Build = "A", Saved = DateTime.UtcNow }, Picture, Match, Screen, key);
        int head = BinaryPrimitives.ReadInt32LittleEndian(good.AsSpan(8)), match = 12 + head + 4 + Picture.Length + 32;
        Assert.Equal(SaveTrouble.None, SaveFile.Open(good, key, "A").Trouble);
        foreach (int place in (int[])[8, 12 + head, match, match + 4])
            foreach (int wild in (int[])[int.MaxValue, int.MinValue, -1, 0, 1 << 28, 70_000])
            {
                byte[] bad = [.. good];
                BinaryPrimitives.WriteInt32LittleEndian(bad.AsSpan(place), wild);
                // With all sums made right again, so that only the length itself can be the reason.
                if (place >= match) HMACSHA256.HashData(key, bad.AsSpan(0, bad.Length - 64)).CopyTo(bad.AsSpan(bad.Length - 64));
                SHA256.HashData(bad.AsSpan(0, bad.Length - 32)).CopyTo(bad.AsSpan(bad.Length - 32));
                long before = GC.GetAllocatedBytesForCurrentThread();
                Assert.NotEqual(SaveTrouble.None, SaveFile.Open(bad, key, "A").Trouble);
                Assert.InRange(GC.GetAllocatedBytesForCurrentThread() - before, 0, 20_000_000);
            }
    }

    // ---- When something goes wrong while it writes ----

    [Fact]
    public void A_save_that_fails_leaves_the_old_one_whole()
    {
        Put("x", tick: 1);
        string file = Files()[0];
        byte[] old = File.ReadAllBytes(PathOf(file));
        // The place of the file is taken by something that cannot be replaced: writing works, and the last step does not.
        Put(kind: SaveKind.Quick);
        File.Delete(PathOf("quick" + SaveShelf.Ending));
        Directory.CreateDirectory(PathOf("quick" + SaveShelf.Ending) + "/in the way");
        Assert.Contains("could not be saved", _shelf.Save(Head(kind: SaveKind.Quick), Picture, Match, Screen));
        Assert.Equal(old, File.ReadAllBytes(PathOf(file)));
        Assert.Empty(Directory.GetFiles(_folder, "*.new"));
        // A game that was stopped in the middle leaves half a file beside the old one.
        File.WriteAllBytes(PathOf(file + ".AB12.new"), old[..500]);
        Assert.Null(_shelf.Open(file).Wrong);
        Assert.Single(_shelf.List());
        Assert.NotEmpty(Directory.GetFiles(_folder, "*.new")); // it could be from a second game that writes now
        File.SetLastWriteTimeUtc(PathOf(file + ".AB12.new"), DateTime.UtcNow.AddHours(-2));
        _shelf.List();
        Assert.Empty(Directory.GetFiles(_folder, "*.new"));
    }

    [Fact]
    public void Many_can_save_and_read_at_the_same_time()
    {
        SaveShelf[] games = [_shelf, Shelf()]; // the same folder in two games
        Parallel.For(0, 60, n =>
        {
            SaveShelf shelf = games[n % 2];
            Assert.Null(shelf.Save(Head($"n{n % 7}", (SaveKind)(n % 3), $"M{n % 4}", n), Picture, Match, Screen));
            shelf.List();
            if (n % 9 == 0) shelf.End($"M{n % 4}");
            if (shelf.QuickSave() is { } quick) Assert.Null(shelf.Open(quick.File).Wrong);
        });
        Assert.All(_shelf.List(), e => Assert.Null(_shelf.Open(e.File).Wrong));
        Assert.Empty(Directory.GetFiles(_folder, "*.new"));
    }

    [Fact]
    public void Two_games_that_start_at_the_same_moment_have_one_key()
    {
        for (int n = 0; n < 300; n++)
        {
            string folder = Path.Combine(_folder, $"start{n}");
            SaveShelf[] games = [new(folder, "0.15", "build"), new(folder, "0.15", "build")];
            using var start = new Barrier(2);
            Parallel.For(0, 2, new ParallelOptions { MaxDegreeOfParallelism = 2 }, g =>
            {
                start.SignalAndWait(1000);
                Assert.Null(games[g].Save(Head($"n{g}", SaveKind.Named, "M1", 1), Picture, Match, Screen));
            });
            Assert.All(games[0].List(), e => Assert.All(games, g => Assert.Null(g.Open(e.File).Wrong)));
        }
    }

    [Fact]
    public void Nothing_personal_is_in_a_save()
    {
        var match = new Match(Today.Bases(1, null, BotLevel.Easy));
        MatchState state = MatchState.Begin(match);
        for (int t = 0; t < 100; t++) match.Step();
        Assert.Null(_shelf.Save(SaveHead.Of(match, 0) with { Match = SaveShelf.NewMatch() }, [], state.Save(), []));
        var open = _shelf.Open(Files()[0]);
        string all = Encoding.UTF8.GetString([.. File.ReadAllBytes(PathOf(Files()[0])), .. open.Match]);
        string home = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
        // A name of a few letters can stand in any numbers by chance.
        if (Environment.MachineName.Length > 4) Assert.DoesNotContain(Environment.MachineName, all);
        Assert.All([_folder, home.Length > 1 ? home : "/home/", "/home/", "C:\\Users"], secret => Assert.DoesNotContain(secret, all));
        if (Environment.UserName.Length > 4) Assert.DoesNotContain(Environment.UserName, all);
    }

    // ---- The record ----

    [Fact]
    public void A_match_that_was_loaded_counts_once_and_going_back_sets_no_best_time()
    {
        string file = PathOf("record.jsonl");
        var book = new RecordBook(file);
        book.Add(Played.One(1, seconds: 900) with { Id = "A" });
        Assert.Empty(book.Add(Played.One(2, seconds: 500) with { Id = "A", WentBack = 1 })); // won once more from the same save
        Assert.Empty(book.Add(Played.One(3, PlayedMatch.Loss) with { Id = "A" }));
        Assert.Empty(new RecordBook(file).Add(Played.One(4) with { Id = "A" })); // also after a new start
        Assert.Single(new RecordBook(file).Matches);
        Assert.DoesNotContain(book.Add(Played.One(5, seconds: 300) with { Id = "B", WentBack = 2 }), b => b.Kind == BestKind.Faster);
        Assert.Equal((2, 2, 900), (book.Tally.All.Matches, book.Tally.All.Won, book.Tally.All.Fastest!.Seconds));
        Assert.Contains(book.Add(Played.One(6, seconds: 800) with { Id = "C" }), b => b.Kind == BestKind.Faster && b.Before!.Id == "A");
        book.Add(Played.One(7)); book.Add(Played.One(8)); // from before there were saves
        Assert.Equal(5, new RecordBook(file).Matches.Count);
    }
}
