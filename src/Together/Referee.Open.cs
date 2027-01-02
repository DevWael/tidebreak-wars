using System.Net;
using TidebreakWars.Rules;

namespace TidebreakWars.Together;

/// <summary>What the host of an open match tells about it, or what somebody who takes part in one is told about himself.</summary>
public enum OpenNews : byte
{
    None,
    /// <summary>He gave no order for long, and a computer leads his army until he says that he is here.</summary>
    Stood,
    /// <summary>His way or his computer was too slow for a while. He gets his army back when it is better.</summary>
    Slow,
}

// A match in which anybody may sit, so nobody who sits in it is trusted. He can spoil his own army a little, and nothing else: he stops nobody, slows nobody
// down, says nothing, and whoever does not play gives his army to a computer. docs/open-matches.md
internal sealed partial class Referee
{
    private sealed partial class Member
    {
        public bool Stranger;
        public IPAddress? House;                            // kept also when his way is gone
        public OpenNews Held;                               // why a computer leads on although he is here
        public long OrderedAt = -1, HeldAt, BadSince = -1, GoodSince = -1, CameAt = -1;
        public int Falls, Wrongs;
        public bool Looked;                                 // he has watched, and not only chosen
        public readonly List<long> Sold = [];
        public Measure Messages = new(50, 1500), OrdersLeft = new(15, 90), UnitsLeft = new(1500, 9000), SignsLeft = new(0.15, 4), WishesLeft = new(4, 20);
    }

    /// <summary>So long an army may stand without any order.</summary>
    public const int StandsFor = 120_000;
    private const int BadFor = 8000, GoodFor = 5000, TooFar = 500, MostFalls = 3, MostWaitingOrders = 400, ChoosesFor = 60_000, StandsInVain = 300_000, LoadsAfterHost = 12_000, MostUndecided = 2, MostOfHouse = 2;
    /// <summary>So many buildings somebody can sell in so many milliseconds. Enough to make room, and too few to tear down a base.</summary>
    public const int MostSold = 3, SoldIn = 120_000;
    private readonly Share _large = new(130_000);            // bytes in a second of the match itself, for all who come in together: the match goes on beside it

    /// <summary>Anybody may come in. It stays so for the whole match, also with another host.</summary>
    public bool Open { get; private set; }
    /// <summary>Who wants no army may look on.</summary>
    public bool MayWatch { get; private set; }
    /// <summary>He came by the open door, and not with the code.</summary>
    public Func<IPEndPoint, bool?>? IsStranger { get; set; }
    /// <summary>What all at one address have in common, whatever they say of themselves.</summary>
    public Func<IPEndPoint, IPAddress?>? HouseOf { get; set; }
    /// <summary>He is gone already, and this address is not let in again.</summary>
    public Action<IPAddress>? Bans { get; set; }
    private readonly Dictionary<IPAddress, int> _sideOfHouse = [];
    private readonly Dictionary<IPAddress, List<long>> _statesOf = [];
    private const int MostStates = 8, StatesIn = 10 * 60_000;
    private long _hostLoadedAt = -1;

    public void SetOpen(bool open, bool mayWatch)
    {
        if (open == Open && mayWatch == MayWatch) return;
        (Open, MayWatch) = (open, mayWatch);
        foreach (Member member in Everybody) TellOpen(member);
    }

    private void TellOpen(Member member) { See(member); member.Pipe?.Send(new Parcel(Word.Open).Yes(Open).Yes(MayWatch).Byte((byte)member.Held).Num(BoundTo(member))); }

    /// <summary>The side of whoever has looked on: he has seen all of them, so no army is for him.</summary>
    public const int NoSide = World.MostPlayers;

    /// <summary>The side that he has seen in this match, or -1. He gets an army of no other.</summary>
    private int BoundTo(Member member) => !Open || Setup == null ? -1 : member.Looked ? NoSide : _sideOf.TryGetValue(member.Print, out int own) ? own : member.Stranger && At(member, HouseOf) is { } house && _sideOfHouse.TryGetValue(house, out int seen) ? seen : -1;

    /// <summary>All of them have come by the open door, as the new host knows it.</summary>
    public void GoesOnOpen(bool mayWatch) { (Open, MayWatch) = (true, mayWatch); foreach (Member member in Everybody) member.Stranger = member.Pipe is null or Link; }

    private static IPAddress? At(Member member, Func<IPEndPoint, IPAddress?>? houseOf) => member.Pipe is Link link && houseOf?.Invoke(link.There) is { } house ? member.House = house : member.House;

    /// <summary>A door for everybody fits to this match at all.</summary>
    public bool MayOpen => !(Closed || Over || Table.War != null || Table.Story != null || Table.Race != null || Table.Running != null);

    /// <summary>What can be had in this match now: armies that a computer leads, or chairs at the table.</summary>
    public int FreePlaces => !MayOpen || _members.Count(m => !m.Left) + _watchers.Count >= World.MostPlayers ? 0
        : Setup is not { } setup ? Table.Chairs.Count(c => c.Kind == ChairKind.Open) : setup.War != 0 ? 0 : Math.Max(0, Enumerable.Range(0, setup.Players.Length).Count(IsFree) - (MayWatch ? 0 : _watchers.Count(w => w.Stranger))); // who chooses now takes one of them

    private bool IsHeld(Member member) => member.Held == OpenNews.Stood && member.Presence == Presence.Led;

    /// <summary>Whether somebody new finds room here. One way is one person, whatever keys he shows.</summary>
    private bool MayTakePlace(Pipe pipe, ulong print)
    {
        if (!Open || pipe is not Link link) return true;
        if (Everybody.Any(m => m.Print != print && m.Pipe is Link other && other != link && other.There.Equals(link.There))) return false;
        if (IsStranger?.Invoke(link.There) == false) return true;
        if (Setup != null && _watchers.Count(w => w.Stranger && w.Print != print && !(MayWatch && w.CameAt >= 0 && _now - w.CameAt > ChoosesFor)) >= MostUndecided) return false;
        if (Setup != null && !MayWatch && FreePlaces == 0 && !_watchers.Any(w => w.Print == print) && !_members.Any(m => m.Print == print)) return false;
        if (HouseOf?.Invoke(link.There) is not { } house) return false;
        // He was here before, and no army of the side that he knows is free: he would only keep others from choosing.
        if (Setup is { } setup && !MayWatch && !_members.Any(m => m.Print == print) && _sideOfHouse.TryGetValue(house, out int seen) && !Enumerable.Range(0, setup.Players.Length).Any(p => setup.Players[p].Side == seen && IsFree(p))) return false;
        return Everybody.Count(m => m.Print != print && house.Equals(At(m, HouseOf))) < MostOfHouse;
    }

    // ---- What somebody says ----

    /// <summary>Whether this message of his is heard at all.</summary>
    private bool MaySay(Member member, Word word, long now)
    {
        if (!Open || member.Pipe is not Link) return true;
        if (word is Word.SetPace or Word.Hand or Word.Turns or Word.War or Word.Mark or Word.Try or Word.Answer) return false; // pause and speed belong to the host, a drawing can be a word, and nobody makes turns but the referee
        if (!member.Stranger) return true;
        if (word is Word.Wish or Word.Land && Setup == null && !member.WishesLeft.Take(now)) return false; // each of them tells the whole table to everybody
        if (member.Messages.Take(now)) return true;
        SendOut(member, Refusal.SentAway, true, now);
        return false;
    }

    /// <summary>An order as it may be in an open match. What he may not do becomes an order of nothing: his computer still waits for it to come back.</summary>
    private Command Tamed(Member member, Command order, long now)
    {
        member.OrderedAt = now;
        if (!Open) return order;
        if (order.Kind == OrderKind.Draw) return Nothing(order);
        if (!member.Stranger) return order;
        if (order.Kind is OrderKind.GiveUp or OrderKind.EndSurvival) return Nothing(order); // he can leave. The side plays on
        if (order.Kind != OrderKind.Sell) return order;
        member.Sold.RemoveAll(s => now - s > SoldIn);
        int left = MostSold - member.Sold.Count;
        if (order.Units.Length > left) order = left <= 0 ? Nothing(order) : order with { Units = order.Units[..left] };
        for (int n = 0; n < order.Units.Length; n++) member.Sold.Add(now);
        return order;
    }

    /// <summary>The whole match costs every computer a moment, and the host his line. So nobody gets it again and again.</summary>
    private bool MayHaveState(Member member, long now)
    {
        if (!Open || member.Pipe is not Link link || IsStranger?.Invoke(link.There) == false || (At(member, HouseOf) ?? member.House) is not { } house) return true;
        if (!_statesOf.TryGetValue(house, out List<long>? all)) { if (_statesOf.Count > 500) _statesOf.Clear(); _statesOf[house] = all = []; }
        all.RemoveAll(s => now - s > StatesIn);
        all.Add(now);
        if (all.Count <= MostStates) return true;
        member.Stranger = true;
        SendOut(member, Refusal.SentAway, true, now);
        return false;
    }

    /// <summary>Who leads this army now, if it is a stranger who came by the open door and no computer.</summary>
    public ulong? StrangerAt(int player) => _members.Find(m => m.Player == player) is { Stranger: true, Pipe: not null, Presence: Presence.Here or Presence.Slow } one ? one.Print : null;

    private static Command Nothing(Command order) => new(order.Player, OrderKind.None, -1, -1, []);

    /// <summary>More orders than any hand gives wait, and who goes on all the same is no player.</summary>
    private bool MayOrder(Member member, Command order) => !member.Stranger || member.OrdersLeft.Owe(_now, 1) && member.UnitsLeft.Owe(_now, order.Units.Length);

    private bool MaySign(Member member, long now) => !Open || member.SignsLeft.Take(now);

    private void HearIsHere(Member member, long now)
    {
        if (member.Held != OpenNews.Stood) return;
        (member.Held, member.OrderedAt) = (OpenNews.None, now);
        TellOpen(member);
    }

    // ---- All the time ---

    private void See(Member member)
    {
        // Who has said good-bye to the way below may still speak: he stays what he was.
        if (member.Pipe is Link link)
        {
            member.Stranger = Open && (IsStranger?.Invoke(link.There) ?? (member.CameAt < 0 || member.Stranger));
            if (member.Stranger) { link.Share = _large; At(member, HouseOf); }
        }
        else if (member.Pipe != null) member.Stranger = false;      // the one at this computer leads the match
    }

    private void TendOpen(long now)
    {
        foreach (Member member in Everybody)
        {
            See(member);
            if (member.CameAt < 0) member.CameAt = now;
        }
        if (!Open) return;
        foreach (Member member in _members.Where(m => m.Stranger && m.Orders.Count > MostWaitingOrders).ToArray()) { _note($"{member.Name} gives orders without an end"); SendOut(member, Refusal.SentAway, true, now); }
        if (Setup == null) return;
        if (MayWatch)
        {
            foreach (Member member in _watchers.Where(w => w is { Stranger: true, Looked: false, Loaded: true } && now - w.CameAt > ChoosesFor).ToArray())
            {
                member.Looked = true;
                if (At(member, HouseOf) is { } house && _sideOfHouse.Count < 1000) _sideOfHouse[house] = NoSide;
                TellOpen(member);
            }
            return;
        }
        foreach (Member member in _watchers.Where(w => w.Stranger && w.Pipe != null && now - w.CameAt > (w.Loaded ? 1 : 3) * ChoosesFor).ToArray()) SendOut(member, Refusal.TooLate, false, now);
    }

    /// <summary>He has to go. His army stays with a computer.</summary>
    /// <param name="forGood">He does not come back into this match.</param>
    private void SendOut(Member member, Refusal why, bool forGood, long now)
    {
        _note($"{member.Name} has to go: {why}");
        IPEndPoint? there = (member.Pipe as Link)?.There;
        member.Pipe?.Send(new Parcel(Word.No).Byte((byte)why));
        if (forGood) _sentAway.Add(member.Print);
        if (_watchers.Remove(member)) { if (_asks?.Who == member) EndAsking(); }
        else if (Setup == null) Stand(member);
        else
        {
            member.Left = member.SaidBye = true;
            Lose(member, now);
            if (member.Presence != Presence.Led) CallComputer(member);
        }
        if (!forGood) return;
        if (there != null) Expels?.Invoke(there);
        if (member.Stranger && member.House is { } house) Bans?.Invoke(house);
    }

    public bool IsStrange(int player) => Setup != null && _members.Any(m => m.Player == player && m is { Stranger: true, Pipe: not null });

    /// <summary>The host sends somebody away in the middle of the match.</summary>
    public void SendAway(int player)
    {
        if (Setup == null || _members.Find(m => m.Player == player) is not { Pipe: null or Link } member) return;
        SendOut(member, Refusal.SentAway, true, _now);
    }

    private double BehindOf(Member member, long now) => Over || member.Did >= _next - 1 ? 0 : now - _issuedAt[Math.Max(0, member.Did - _firstTurn)] - (member.Pipe?.Trip ?? 0) - 500;

    private void Hold(Member member, OpenNews why, long now)
    {
        CallComputer(member);
        (member.Held, member.HeldAt, member.BadSince, member.GoodSince) = (why, now, -1, -1);
        TellOpen(member);
    }

    /// <summary>In an open match nobody is waited for. Whoever stands still, or cannot keep up, gives his army to a computer.</summary>
    private void TendArmy(Member member, long silent, long now)
    {
        if (!Open || Over) return;
        bool here = member.Presence is Presence.Here or Presence.Slow;
        if (here && member.OrderedAt < 0 || _paused >= 0) member.OrderedAt = Math.Max(member.OrderedAt, now - (_paused >= 0 ? StandsFor / 2 : 0));
        if (here && now - member.OrderedAt > StandsFor && _members.Count(m => m.Presence is Presence.Here or Presence.Slow) > 1) { Hold(member, OpenNews.Stood, now); return; }
        if (!member.Stranger) return;
        if (member.Held == OpenNews.Stood && !MayWatch && now - member.HeldAt > StandsInVain) { SendOut(member, Refusal.Stood, false, now); return; }
        if (member.Presence == Presence.Loading) { CallComputer(member); return; }
        bool bad = BehindOf(member, now) > 2500 || member.Pipe?.Trip > TooFar || silent > _settings.Hiccup, good = BehindOf(member, now) < 300 && member.Pipe is { Trip: < TooFar * 4 / 5 } && silent < _settings.Hiccup && member is { Loaded: true, NeedsState: false };
        member.BadSince = !bad ? -1 : member.BadSince < 0 ? now : member.BadSince;
        member.GoodSince = !good ? -1 : member.GoodSince < 0 ? now : member.GoodSince;
        if (member.Presence is Presence.Here or Presence.Slow or Presence.Away && member.BadSince >= 0 && now - member.BadSince > BadFor)
        {
            if (member.Pipe == null) { CallComputer(member); return; }
            if (++member.Falls >= MostFalls) { SendOut(member, Refusal.TooSlow, false, now); return; }
            Hold(member, OpenNews.Slow, now);
        }
        else if (member.Held == OpenNews.Slow && member.GoodSince >= 0 && now - member.GoodSince > GoodFor) { member.Held = OpenNews.None; TellOpen(member); }
    }

    /// <summary>While the world is built: the host waits for strangers only a moment longer than for himself.</summary>
    private bool LoadsTooLong(Member member, long now)
    {
        if (!Open) return false;
        if (_hostLoadedAt < 0 && _members.Concat(_watchers).Where(m => m.Pipe is not (null or Link)).All(m => m.Loaded)) _hostLoadedAt = now;
        return member.Stranger && _hostLoadedAt >= 0 && now - _hostLoadedAt > LoadsAfterHost;
    }

    /// <summary>His computer has another match than that of the host. A mistake happens once: who says it again wants to stop the others.</summary>
    /// <returns>He is gone.</returns>
    private bool Disagrees(Member member, long now)
    {
        if (!member.Stranger) { (member.Presence, member.AwaySince) = (Presence.Loading, now); return false; }
        if (++member.Wrongs > 1) { SendOut(member, Refusal.TooSlow, false, now); return true; }
        if (member.Presence != Presence.Led) CallComputer(member);
        return false;
    }

    /// <summary>He takes an army that is free. What he or somebody of his house has seen once binds him to that side.</summary>
    private void TakeArmy(Member member, int player, long now)
    {
        if (!Playing || _gathers >= 0 || !member.Loaded || !IsFree(player)) return;
        int side = Setup!.Players[player].Side;
        if (BoundTo(member) is >= 0 and var seen && seen != side) return;
        IPAddress? house = member.Stranger ? At(member, HouseOf) : null;
        if (house != null && _sideOfHouse.Count < 1000) _sideOfHouse[house] = side;
        if (_members.Find(m => m.Player == player) is { Pipe: not null } before) SendOut(before, Refusal.Stood, false, now); // he only stood there
        Hand(member, player, now);
        (member.Held, member.OrderedAt, member.BadSince) = (OpenNews.None, now, -1);
    }
}
