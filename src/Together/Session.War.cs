using TidebreakWars.Conquest;
using TidebreakWars.Rules;

namespace TidebreakWars.Together;

// The part of one computer in a war for the coast with friends. Every computer has the whole war and changes it by itself after
// a round. What the host has comes back with the next table, and both must be the same. docs/war-together.md
public sealed partial class Session
{
    private readonly List<Mark> _marks = [];
    private Mark _mark = new(0, -1, -1, -1);
    private long _markedAt = -1000;
    private Mark? _markWaits;

    /// <summary>The war that is on the table or whose round is fought now, or null. Another object whenever it has changed.</summary>
    public Alliance? War { get; private set; }
    /// <summary>The war that this computer has kept from another evening, by its number, or null. The game gives it.</summary>
    public Func<ulong, Alliance?>? KeptWar { get; set; }
    /// <summary>Gives everybody his start place in the match of a round. The game of the host gives it.</summary>
    public Func<MatchSetup, MatchSetup>? Seats { get; set; }
    /// <summary>Where the friends point, as the host has told it last. Mine is in it too.</summary>
    public IReadOnlyList<Mark> Marks => _marks;
    /// <summary>How often this computer had come to another war than the host. It is never more than 0.</summary>
    public int WarsApart { get; private set; }
    private ulong _finished;                                        // the print of the war after the last round, as this computer has it

    /// <summary>The host lays a war on the table.</summary>
    public void SetWar(Alliance war) { lock (_door) if (Stage == Stage.Table) _referee?.SetWar(war); }

    /// <summary>The host has the last word: the round begins there, for all.</summary>
    public bool StartRound(int region) { lock (_door) return Stage == Stage.Table && _referee?.StartRound(region, Seats, _clock()) == true; }

    /// <summary>My flag and my pointer. The others see them a moment later.</summary>
    public void Point(int region, int x, int y)
    {
        lock (_door)
        {
            if (Stage != Stage.Table || War == null) return;
            var mark = new Mark(Chair, region, x, y);
            if (mark == _mark && _markWaits == null) return;
            _markWaits = mark;
            SendMark(_clock());
        }
    }

    private void SendMark(long now)
    {
        // A flag goes at once, a pointer twenty times a second.
        if (_markWaits is not { } mark || Stage != Stage.Table || mark.Region == _mark.Region && now - _markedAt < 50) return;
        (_mark, _markWaits, _markedAt) = (mark, null, now);
        _up?.Send(new Parcel(Word.Mark).Put(mark));
    }

    /// <summary>The match of the round is decided, on this computer. The host goes on with what comes out here.</summary>
    /// <returns>False when it was no match of this war, or when it was counted already.</returns>
    public bool FinishRound(Match match, bool won)
    {
        lock (_door)
        {
            if (War is not { } war || Setup is not { War: not 0 } || !war.Finish(match.Setup.War, won, war.DeedsOf(match))) return false;
            War = Copy(war);
            _finished = war.Print();
            if (_referee != null) _referee.WarNow = Copy(war);
            Note($"round {war.War.Round - 1} is {(won ? "won" : "lost")}, the war is {_finished:x16}");
            return true;
        }
    }

    // The referee and the screen never hold the same one: over the network they could not either.
    private static Alliance Copy(Alliance war) => Alliance.Read(war.Write())!;

    private void HearWar(ref Unpacking from)
    {
        Alliance war = Post.ReadAlliance(ref from);
        // The next host is perhaps still some ticks before the end of a match that is counted here already.
        if (Setup != null && war.War.Fight != null && War?.Id == war.Id && war.War.Round < War.War.Round) return;
        if (_finished != 0 && War?.Id == war.Id && war.War.Fight == null && war.War.Round == War.War.Round && war.Print() != _finished) { WarsApart++; Note($"the war of the host is another one: {war.Print():x16}"); }
        (War, _finished) = (war, 0);
        // I was there when the host was not.
        if (war.War.Fight == null && _referee == null && KeptWar?.Invoke(war.Id) is { } mine && mine.War.Round > war.War.Round) _up?.Send(Post.Put(mine));
    }

    private void HearMarks(ref Unpacking from)
    {
        var all = new Mark[from.Num(0, World.MostPlayers)];
        for (int n = 0; n < all.Length; n++) all[n] = Post.ReadMark(ref from, from.Byte());
        _marks.Clear();
        _marks.AddRange(all);
    }
}
