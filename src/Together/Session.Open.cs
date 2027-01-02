using TidebreakWars.Rules;

namespace TidebreakWars.Together;

// A match in which anybody may come in, as one computer sees it. docs/open-matches.md
public sealed partial class Session
{
    /// <summary>Anybody may come into this match, so pause and speed belong to the host, and nobody draws.</summary>
    public bool Open { get; private set; }
    /// <summary>Who wants no army may look on.</summary>
    public bool MayWatch { get; private set; }
    /// <summary>Why a computer leads my army although I am here.</summary>
    public OpenNews Held { get; private set; }
    /// <summary>The side that I have seen in this match already, or -1: I get an army of no other.</summary>
    public int BoundTo { get; private set; } = -1;
    private long _orderedAt = -1, _shownAt = -100_000;
    private readonly List<long> _sold = [];

    /// <summary>The host opens his match for everybody, or shuts that door again. Who is in stays in.</summary>
    public void SetOpen(bool open, bool mayWatch = false)
    {
        lock (_door)
        {
            if (_referee == null) return;
            (Open, MayWatch) = (open, mayWatch);
            _referee.SetOpen(open, mayWatch);
            _shownAt = -100_000;
        }
    }

    /// <summary>Whether this coast can be shown to everybody. One that somebody has drawn can have words in it.</summary>
    public bool CanBeOpen => Table is not { Story: not null } and not { War: not null } and not { Race: not null } && (Setup?.Map ?? Table?.Frame.Map) is { } map && !NewCoast.OwnCoast.IsTitle(map) && Setup?.Mission == null;

    /// <summary>It stands in the phone book: somebody can find it.</summary>
    public bool IsListed { get { lock (_door) return Far?.IsListed ?? false; } }
    /// <summary>Armies and chairs that somebody new could have.</summary>
    public int FreePlaces { get { lock (_door) return _referee?.FreePlaces ?? 0; } }
    /// <summary>Somebody who came by the open door: the host can send him away.</summary>
    public bool IsStranger(int player) { lock (_door) return player != Player && _referee?.IsStrange(player) == true; }
    /// <summary>The host sends somebody away in the middle of the match, and he does not come back into it.</summary>
    public void SendAway(int player) { lock (_door) if (player != Player) _referee?.SendAway(player); }

    /// <summary>I stood still, a computer leads my army, and I want it back.</summary>
    public void IsHere() { lock (_door) { _orderedAt = _clock(); _up?.Send(new Parcel(Word.Here)); } }

    /// <summary>Milliseconds until a computer takes my army because I give no orders. Large when nobody waits for me.</summary>
    public long UntilIStand => !Open || Watches || Stage != Stage.Playing || _orderedAt < 0 || PausedBy >= 0 || Held != OpenNews.None || Persons.Count(p => p.Presence is Presence.Here or Presence.Slow) < 2 ? long.MaxValue : Math.Max(0, Referee.StandsFor - (_clock() - _orderedAt));

    public const int SellsAtMost = Referee.MostSold;
    /// <summary>So many buildings I may still sell now. In an open match nobody tears down the base that he has got from a computer.</summary>
    public int MaySell
    {
        get
        {
            if (!Open || IsHost) return int.MaxValue;
            long now = _clock();
            _sold.RemoveAll(s => now - s > Referee.SoldIn + 1000);
            return Referee.MostSold - _sold.Count;
        }
    }

    private void NoteOrder(Command order)
    {
        _orderedAt = _clock();
        if (Open && !IsHost && order.Kind == OrderKind.Sell) for (int left = MaySell, n = 0; n < Math.Min(order.Units.Length, left); n++) _sold.Add(_orderedAt);
    }

    // ---- Who shoots at his own side ----

    private const int HarmAtOnce = 4, MostHarm = 10, HarmEvery = 10_000;
    private readonly System.Collections.Concurrent.ConcurrentQueue<(int Player, int Harm)> _harm = new();
    private readonly Dictionary<ulong, (long Since, int Now, int All)> _harmOf = [];

    /// <summary>After each tick, on the thread of the match: the host sees who destroys what belongs to others of his own side. Once is an accident.</summary>
    public void Witness(Match match)
    {
        if (!Open || _referee == null) return;
        World world = match.World;
        foreach (Event one in world.Events)
            if (one.Kind == EventKind.Destroyed && one.Other is >= 0 and var by && by < match.Players.Length && by != Player && world.Player[one.Unit] is var whose && whose != by && whose < match.Players.Length && match.Setup.Players[whose].Side == match.Setup.Players[by].Side && !world.TypeOf(one.Unit).IsForNow)
                _harm.Enqueue((by, world.Kind[one.Unit] == Mover.Fixed ? 3 : 1));
    }

    // A great weapon that hits wrongly counts little, and whoever does it again and again has to go.
    private void CountHarm(long now)
    {
        while (_harm.TryDequeue(out var one))
        {
            // It belongs to the person and not to the army, and what a computer does belongs to nobody.
            if (_referee!.StrangerAt(one.Player) is not { } who) continue;
            var all = _harmOf.GetValueOrDefault(who);
            if (now - all.Since > HarmEvery) all = (now, 0, all.All);
            int more = Math.Min(one.Harm, HarmAtOnce - all.Now);
            _harmOf[who] = all = (all.Since, all.Now + more, all.All + more);
            if (all.All < MostHarm) continue;
            _harmOf.Remove(who);
            _referee.SendAway(one.Player);
        }
    }

    private void ForgetOpen() { (_orderedAt, Held, BoundTo) = (-1, OpenNews.None, -1); _sold.Clear(); _harmOf.Clear(); _harm.Clear(); }

    private bool _byOpenDoor;
    /// <summary>I came to somebody whom I do not know. Whatever belongs to friends is not heard from him: he would write into what this game keeps.</summary>
    private bool IsForFriends(Word word) => _byOpenDoor && word is (Word.War or Word.Evening or Word.Race or Word.Drawing or Word.Mark or Word.Hand or Word.Ask or Word.Tourney or Word.Try);
    private void MustBePlain(MatchSetup? setup, Table? table)
    {
        if (_byOpenDoor && (setup is { War: not 0 } or { Mission: not null } || table is { War: not null } or { Story: not null } or { Race: not null } or { Running: not null } or { Tourney: not null })) throw new BadParcelException("No such match is open for everybody");
    }

    private void HearOpen(ref Unpacking from)
    {
        (Open, MayWatch) = (from.Yes() | _byOpenDoor, from.Yes());
        Held = from.One<OpenNews>();
        BoundTo = from.Num(-1, World.MostPlayers - 1);
    }

    /// <summary>The match that a stranger has given cannot be played on. Nobody plays it, and the page says that there is no answer.</summary>
    public void BreakOff() { lock (_door) if (Open && !IsHost) { _up?.Send(new Parcel(Word.Bye)); (Stage, Refusal) = (Stage.Refused, Refusal.NoAnswer); } }

    private void TendOpenDoor(FarCarrier far)
    {
        long now = _clock();
        if (_orderedAt < 0 && Stage == Stage.Playing && !Watches) _orderedAt = now;
        // Only the one whom the match follows is believed when he tells who belongs to it.
        if (_referee != null) far.Follows = far.Me;
        else if (_up is Link up) far.Follows = up.There;
        else if (_lost >= 0 && _heir >= 0 && _peers.TryGetValue(_heir, out var heir)) far.Follows = heir;
        if (_referee == null) return;
        _referee.IsStranger = far.IsStranger;
        _referee.HouseOf = far.HouseOf;
        far.Seated = _referee.IsSeated;
        CountHarm(now);
        if (now - _shownAt < 1000) return;
        _shownAt = now;
        // A full match still answers: whoever presses late is told at once that it is full, and whoever looks sees it as soon as somebody leaves.
        if (!Open || !CanBeOpen || !_referee.MayOpen) { far.Show(null, Rules); return; }
        int free = _referee.FreePlaces;
        bool runs = Setup != null;
        Chair[] chairs = Table?.Chairs ?? [];
        int people = runs ? Persons.Count(p => p.Presence != Presence.Led) : chairs.Count(c => c.Kind == ChairKind.Person), all = runs ? Setup!.Players.Length : chairs.Count(c => c.Plays);
        string host = (runs ? PersonOf(HostNumber)?.Name : chairs.FirstOrDefault()?.Name) ?? _me.Name;
        far.Show(new OpenCard([], host, Setup?.Map ?? Table!.Frame.Map, Math.Clamp(people, 1, 8), Math.Clamp(all - people, 0, 8 - Math.Clamp(people, 1, 8)), free, runs ? Math.Max(0, _done) / (60 * Tide.TicksPerSecond) : -1, MayWatch), Rules);
    }

    /// <summary>For tests: what somebody with a changed program says to the host, and to all others below the match.</summary>
    internal void Say(Parcel word) => _up?.Send(word);
    /// <summary>For tests: he comes again by another link, and says that he has nothing of the match.</summary>
    internal void KnocksAgain()
    {
        if (_up is not Link up) return;
        _links.Clear();
        (_up, _knock, _knockedAt, Stage, Setup, Persons) = (null, 0, -1000, Stage.Knocking, null, []);
        Knock(up.There, _clock());
    }
    internal void TellAll(Parcel word) { lock (_door) _referee?.TellAll(word); }
    internal void Shout(byte[] inside) { lock (_door) Far?.Shout(inside); }

    /// <summary>Goes to an open match that was found. Its host gets a number of me that no other host has: so nobody can come in my name, and nobody sees that I was somewhere else before.</summary>
    public static Session Join(OpenSearch search, OpenMatch match, Passport me, Settings? settings = null, Func<long>? clock = null, string version = "", ulong? rules = null)
    {
        Session session = Join(search.To(match), me.For(match.Card.Secret), settings, clock, version, rules);
        (session._byOpenDoor, session.Open) = (true, true);
        return session;
    }
}

internal sealed partial class Referee
{
    /// <summary>For tests: what a host with a changed program says.</summary>
    public void TellAll(Parcel word) { foreach (Member member in Everybody) if (member.Pipe is Link) member.Pipe.Send(word); }

    /// <summary>He has a place in this match, so the others have to know where he is.</summary>
    public bool IsSeated(System.Net.IPEndPoint at) => _members.Any(m => m.Pipe is Link link && link.There.Equals(at)) || MayWatch && _watchers.Any(m => m.Pipe is Link link && link.There.Equals(at)) || _watchers.Any(m => m.Pipe is Link link && link.There.Equals(at) && _now - m.CameAt < ChoosesFor * 3);
}
