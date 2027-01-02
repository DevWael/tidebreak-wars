using System.Net;

namespace TidebreakWars.Together;

// When friends sit in many houses not everybody can lead the match on: the one goes on whom all can reach. The order is told to all beforehand. docs/far-friends.md
internal sealed partial class Referee
{
    /// <summary>How many of the others somebody does not reach by himself. Null where everybody reaches everybody.</summary>
    public Func<IPEndPoint, IEnumerable<IPEndPoint>, int>? Misses { get; set; }
    /// <summary>The host has sent somebody away: he does not come in by the door again.</summary>
    public Action<IPEndPoint>? Expels { get; set; }
    /// <summary>The host has let him in at the door.</summary>
    public Func<IPEndPoint, bool>? IsFriend { get; set; }
    private long _orderAt;
    private string _order = "";

    private Member[] InOrder(Func<Member, int> number)
    {
        Member[] all = [.. _members.Where(m => m.Pipe is Link)];
        IPEndPoint[] at = [.. all.Select(m => ((Link)m.Pipe!).There)];
        return [.. all.OrderBy(m => Misses?.Invoke(((Link)m.Pipe!).There, at) ?? 0).ThenBy(number)];
    }

    // A way was found or lost: perhaps another one should go on now.
    private void LookAtOrder(long now)
    {
        if (Misses == null || now - _orderAt < 2000) return;
        _orderAt = now;
        string order = string.Join(" ", InOrder(m => Setup == null ? m.Chair : m.Player).Select(m => m.Print));
        if (order == _order) return;
        (_order, _peersChanged) = (order, true);
    }
}
