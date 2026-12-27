using TidebreakWars.Rules;
using TidebreakWars.Saves;
using Xunit;

namespace TidebreakWars.Rules.Tests;

/// <summary>The files of replays, and the folder that keeps the last twenty.</summary>
public sealed class ReplayFileTests : IDisposable
{
    private readonly string _folder = Path.Combine(Path.GetTempPath(), "tidebreak-replays-" + Guid.NewGuid().ToString("N"));
    private ReplayShelf Shelf => new(_folder, "1.0", "this");
    public void Dispose() { if (Directory.Exists(_folder)) Directory.Delete(_folder, true); }

    private static ReplayHead Head(string match, int ticks, ReplayResult result = ReplayResult.Won) => new() { Match = match, Map = Map.WaddenSea, Mode = "Bases", Ticks = ticks, Result = result, Players = [new(0, "egypt"), new(1, "usa", "Hard")] };
    private static Tape Film(int ticks, params int[] orders) => new() { Setup = MatchSetup.Bases(1), Ticks = ticks, Orders = [.. orders.Select(o => (o, new Command(0, OrderKind.Move, o, -1, [1, 2])))] };

    [Fact]
    public void The_last_twenty_stay_and_locked_ones_on_top()
    {
        ReplayShelf shelf = Shelf;
        for (int n = 0; n < 3; n++) Assert.Null(shelf.Keep(Head($"old-{n}", 5000), Film(5000)));
        string? locked = shelf.SetLock(shelf.List().Single(e => e.Head!.Match == "old-0").File, true);
        Assert.NotNull(locked);
        for (int n = 0; n < 25; n++) shelf.Keep(Head($"new-{n}", 5000), Film(5000));
        ReplayEntry[] all = Shelf.List();
        Assert.Equal(ReplayShelf.Most + 1, all.Length);
        Assert.Equal("new-24", all[0].Head!.Match);
        Assert.True(all[^1] is { Locked: true, Head.Match: "old-0" });
        Assert.NotNull(shelf.SetLock(locked, false));
        shelf.Keep(Head("last", 5000), Film(5000));
        Assert.DoesNotContain(shelf.List(), e => e.Head!.Match == "old-0");
    }

    [Fact]
    public void A_match_that_goes_on_is_one_replay()
    {
        ReplayShelf shelf = Shelf;
        shelf.Keep(Head("a", 1000, ReplayResult.Left), Film(1000, 10));
        Assert.Empty(shelf.List()); // too short
        shelf.Keep(Head("a", 2000, ReplayResult.Left), Film(2000, 10, 1500));
        shelf.SetLock(shelf.List()[0].File, true);
        shelf.Keep(Head("a", 3000, ReplayResult.Left), Film(3000, 10, 1500, 2100));
        Assert.True(shelf.List() is [{ Locked: true, Head.Ticks: 3000 }]);
        // He went back, and left again before anything new happened: all of it is there already.
        shelf.Keep(Head("a", 2500, ReplayResult.Left), Film(2500, 10, 1500, 2100));
        Assert.True(shelf.List() is [{ Head.Ticks: 3000 }]);
        // He went back and played another way. The locked one stays. Then he left once more, and only that one goes.
        shelf.Keep(Head("a", 2800, ReplayResult.Left), Film(2800, 10, 1500, 2300));
        Assert.Equal(2, shelf.List().Length);
        shelf.Keep(Head("a", 2900, ReplayResult.Lost), Film(2900, 10, 1500, 2400));
        Assert.Equal([2900, 3000], shelf.List().Select(e => e.Head!.Ticks));
        // Lost, loaded and won: both ends are replays.
        shelf.Keep(Head("a", 4000), Film(4000, 10, 1500, 2600));
        Assert.Equal([4000, 2900, 3000], shelf.List().Select(e => e.Head!.Ticks));
    }

    [Fact]
    public void Another_version_and_damage_are_said_and_nothing_throws()
    {
        ReplayShelf shelf = Shelf;
        new ReplayShelf(_folder, "0.9", "old").Keep(Head("old", 5000), Film(5000));
        shelf.Keep(Head("good", 5000), Film(5000, 3, 4));
        ReplayEntry good = shelf.List()[0], old = shelf.List()[1];
        Assert.Equal((SaveTrouble.OtherVersion, "0.9"), (old.Trouble, old.Head!.Game));
        Assert.True(shelf.Open(old.File) is (SaveTrouble.OtherVersion, { Game: "0.9" }, null));
        Assert.True(shelf.Open(good.File) is (SaveTrouble.None, _, { Orders.Length: 2 }));
        string path = Path.Combine(_folder, good.File);
        byte[] whole = File.ReadAllBytes(path);
        for (int at = 0; at < whole.Length; at += 7)
        {
            byte[] bad = [.. whole];
            bad[at] ^= 0x41;
            File.WriteAllBytes(path, bad);
            Assert.Null(shelf.Open(good.File).Tape);
            File.WriteAllBytes(path, whole[..at]);
            Assert.Null(shelf.Open(good.File).Tape);
            shelf.List();
        }
        Assert.Equal(SaveTrouble.Gone, shelf.Open("replay-none.tidereplay").Trouble);
        Assert.Null(shelf.SetLock("replay-none.tidereplay", true));
        // Nothing of an old version is lost before it is its turn.
        Assert.Equal(2, shelf.List().Length);
    }

    [Fact]
    public void A_file_whose_tape_makes_no_sense_is_refused()
    {
        ReplayShelf shelf = Shelf;
        Tape[] wild = [new Tape { Ticks = 5000 }, new Tape { Setup = MatchSetup.Bases(1) with { Map = "Nowhere" }, Ticks = 5000 }, Film(5000, 9, 3), Film(100, 200), new Tape { Setup = MatchSetup.Bases(1), Ticks = 5000, Orders = [(1, new Command(9, OrderKind.Move, 1, 1, []))] }, new Tape { Setup = MatchSetup.Bases(1), Ticks = 5000, Orders = [(1, null!)] }];
        for (int n = 0; n < wild.Length; n++)
        {
            shelf.Keep(Head($"w{n}", 5000), wild[n]);
            Assert.Equal(SaveTrouble.Damaged, shelf.Open(shelf.List()[0].File).Trouble);
        }
    }
}
