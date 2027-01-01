using TidebreakWars.Conquest;
using TidebreakWars.Rules;

namespace TidebreakWars.Together;

// The war for the coast at the table: who points where, the word of the host, and the table after a round. The referee knows
// the war only at the table; how a match of it ended the game of the host tells him. docs/war-together.md
internal sealed partial class Referee
{
    private const int MarksEvery = 50;

    private sealed partial class Member
    {
        public Mark Mark = new(0, -1, -1, -1);
        public (Pipe? Pipe, ulong Print) War;               // the last war that he was told, and the way that it took
    }

    /// <summary>The war of this table, also while a round of it is fought.</summary>
    public Alliance? WarNow { get => _war; set => (_war, _warPrint) = (value, value?.Print() ?? 0); }
    private Alliance? _war;
    private ulong _warPrint;
    private bool _marksChanged;
    private long _marksAt;
    private int _marked;                                    // so many were told where the others point

    /// <summary>The host lays a war on the table, or another one in its place.</summary>
    public void SetWar(Alliance war)
    {
        if (Setup != null || RaceRuns || Table.Chairs.Count(c => c.Kind == ChairKind.Person) > Alliance.Most) return; // nobody is sent away by it
        _before = null;
        war.CallOff();
        WarNow = war;
        // Persons move up, and all other places are open.
        Member[] all = [.. _members.OrderBy(m => m.Chair)];
        Seat(war, all, n => Table.Chairs[all[n].Chair]);
        TellTable();
    }

    private void Seat(Alliance war, Member[] here, Func<int, Chair> before)
    {
        Chair[] old = [.. here.Select((_, n) => before(n))];
        if (war.WithoutThese([.. old.Select(c => c.Country)]) is var other && other != war) WarNow = war = other;
        Table = Together.Table.OfWar(war, new Chair(ChairKind.Open, 0));
        for (int n = 0; n < here.Length; n++) (here[n].Chair, here[n].Mark) = (n, new(n, -1, -1, -1)); // all of them first: a chair of before is perhaps no more
        foreach (int n in Enumerable.Range(0, here.Length).OrderBy(n => war.Known(here[n].Print) != null ? 0 : 1)) // whoever has a colour in this war chooses before the others
        {
            Table.Chairs[n] = Dress(war, old[n] with { Kind = ChairKind.Person, Name = here[n].Name }, null, here[n].Print);
        }
        _marksChanged = true;
    }

    /// <summary>Everybody has a colour that no friend and no power of the coast has, and a country that no power has. Whoever has fought in this war before finds what he had.</summary>
    /// <param name="old">What he had until now, or null when he has just sat down.</param>
    private Chair Dress(Alliance war, Chair chair, Chair? old, ulong key = 0)
    {
        if (chair.Kind != ChairKind.Person) return new Chair(ChairKind.Open, 0);
        if (key != 0 && war.Known(key) is { } friend) chair = chair with { Country = friend.Country, Colour = friend.Colour };
        bool Free(int colour) => colour >= 0 && !war.IsTaken(colour) && _members.All(m => Table.Chairs[m.Chair] is var other && (ReferenceEquals(other, old) || other.Kind != ChairKind.Person || other.Name == chair.Name || other.Colour != colour));
        // Whoever is new leaves the colours of friends who are not here tonight, as long as there is another one.
        bool Kept(int colour) => war.Friends.Any(f => f.Key != key && f.Colour == colour);
        bool isNew = key != 0 && war.Known(key) == null;
        if (!Free(chair.Colour) || isNew && Kept(chair.Colour)) chair = chair with { Colour = old != null && Free(old.Colour) ? old.Colour : _bright.Where(Free).OrderBy(c => Kept(c) ? 1 : 0).First() };
        if (chair.Country == Together.Table.Any) chair = chair with { Country = war.War.Powers[War.Player].Country };
        if (war.IsEnemy(chair.Country))
        {
            Union union = Country.Find(chair.Country)!.Union;
            chair = chair with { Country = old != null && !war.IsEnemy(old.Country) && old.Country != Together.Table.Any ? old.Country : Country.All.Where(c => !war.IsEnemy(c.Id)).OrderBy(c => c.Union == union ? 0 : 1).First().Id };
        }
        return chair with { Team = 0, Start = -1, Ready = true };
    }

    // The light ones first: rings and names in them are seen best on the land and on dark ground.
    private static readonly int[] _bright = [0, 6, 4, 2, 7, 1, 3, 5];

    private void TellWar(Member member)
    {
        if (_war == null || Table.War == null && Setup?.War is null or 0 || member.Pipe == null || member.War == (member.Pipe, _warPrint)) return;
        member.Pipe.Send(Post.Put(_war));
        member.War = (member.Pipe, _warPrint);
    }

    /// <summary>The host has chosen where to fight, and it begins at once: everybody builds the match.</summary>
    /// <param name="seats">Gives everybody his start place.</param>
    public bool StartRound(int region, Func<MatchSetup, MatchSetup>? seats, long now)
    {
        if (Setup != null || Table.War is not { } war || Table.Missing == "away") return false;
        Member[] here = [.. _members.OrderBy(m => m.Chair)];
        if (!war.Choose(region, [.. here.Select(m => Table.Chairs[m.Chair] is var chair ? new Friend(m.Print, m.Name, chair.Country, chair.Colour) : null!)])) return false;
        WarNow = war;
        _seats = seats;
        return Start(0, now);
    }

    private Func<MatchSetup, MatchSetup>? _seats;
    private MatchSetup Seated(MatchSetup setup) => setup.War != 0 && _seats != null ? _seats(setup) : setup;

    /// <summary>After a round: the friends who are still there stand around the map again.</summary>
    private void SitDownAtWar(Member[] here)
    {
        Alliance war = _war!;
        war.CallOff(); // a round that nobody has decided is played again
        WarNow = war;
        PlayerSetup[] players = [.. here.Select(m => Setup!.Players[m.Player])];
        ForgetMatch(here);
        Seat(war, here, n => new Chair(ChairKind.Person, 0, players[n].Country ?? Together.Table.Any, players[n].Colour ?? -1));
        LetThemLook();
        TellTable();
    }

    // ---- Who points where ----

    private void TakeMark(Member member, ref Unpacking from)
    {
        Mark mark = Post.ReadMark(ref from, member.Chair);
        if (Table.War == null || mark == member.Mark) return;
        (member.Mark, _marksChanged) = (mark, true);
    }

    private void TellMarks(long now)
    {
        if (!_marksChanged && _marked == _members.Count || Setup != null || Table.War == null || now - _marksAt < MarksEvery) return;
        (_marksAt, _marksChanged, _marked) = (now, false, _members.Count);
        var parcel = new Parcel(Word.Mark).Num(_members.Count);
        foreach (Member member in _members) parcel.Byte((byte)member.Chair).Put(member.Mark);
        ToAll(parcel);
    }

    /// <summary>A friend of this war has played on without us. The copy in which more was fought counts.</summary>
    private void TakeNewer(Member member, ref Unpacking from)
    {
        Alliance his = Post.ReadAlliance(ref from);
        if (Table.War is not { } war || his.Id != war.Id || !his.IsFurther(war) || his.Known(member.Print) == null) return;
        // Our own may be too old to know him. Then his must know whoever has opened it.
        if (war.Known(member.Print) == null && (_members.Find(m => m.Chair == 0) is not { } host || his.Known(host.Print) == null)) return;
        _note($"{member.Name} brings round {his.War.Round}, we had {war.War.Round}");
        SetWar(his);
    }
}
