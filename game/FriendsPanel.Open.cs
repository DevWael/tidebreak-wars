using Godot;
using static TidebreakWars.Game.Look;
using TidebreakWars.Together;

namespace TidebreakWars.Game;

// In an open match: the host sends a stranger away in two presses, and whoever stood still takes his army back in one. docs/open-matches.md
public sealed partial class FriendsPanel
{
    private const float OutWide = 34;
    private const int WarnsFor = 20;
    private int _sends = -1;
    private double _sendsUntil;
    /// <summary>The keys that send somebody away, and the one that takes the own army back: for the self-test.</summary>
    public IReadOnlyDictionary<int, Rect2> Outs => _outs;
    private readonly Dictionary<int, Rect2> _outs = [];
    public Rect2? IsHere { get; private set; }

    // Room for the key, and for the question while it is asked: the name stays readable.
    private float OutRoom(Session? session) => session is not { Open: true, IsHost: true } ? 0 : _sends >= 0 && Clock < _sendsUntil ? Wide(T("Send away?"), Kit.Small, Title) + 32 : OutWide;

    /// <summary>Whether this row belongs to the question now: then nothing else stands at its end.</summary>
    private bool OutKey(Session session, int player, Rect2 key, Rect2 box)
    {
        if (session is not { Open: true, IsHost: true } || !session.IsStranger(player)) { _outs.Remove(player); return false; }
        bool asks = _sends == player && Clock < _sendsUntil;
        if (asks)
        {
            string says = T("Send away?");
            float wide = Wide(says, Kit.Small, Title) + 20;
            key = new Rect2(box.End.X - wide - 4, key.Position.Y, wide, key.Size.Y);
            DrawRect(key, Danger.Darkened(0.45f));
            Plain(this, new Vector2(key.GetCenter().X, key.GetCenter().Y + 6), says, Kit.Small, Ink, HorizontalAlignment.Center, Title);
        }
        else
        {
            if (Hovers(key)) KeyBox(this, key, true);
            Icon(this, "cross", key.GetCenter(), 15, Hovers(key) ? Danger : Quiet);
        }
        _outs[player] = key;
        Button(key, _ =>
        {
            if (_sends == player && Clock < _sendsUntil) { _sends = -1; session.SendAway(player); return; }
            (_sends, _sendsUntil) = (player, Clock + 3);
        }, new Tip(T("Send away"), ""));
        return asks;
    }

    private bool OpenCard(Session session)
    {
        IsHere = null;
        if (!session.Open || session.Player < 0) return false;
        if (session.Held == OpenNews.Stood) { Card(session.Player, "gear", Gold, T("A COMPUTER LEADS YOUR ARMY"), 1, false, "person"); return true; }
        if (session.Held == OpenNews.Slow) { Card(session.Player, "wait", Gold, T("TOO SLOW. A COMPUTER HELPS OUT"), 1, true); return true; }
        long left = session.UntilIStand;
        if (left > WarnsFor * 1000) return false;
        int seconds = (int)(left / 1000) + 1;
        Card(session.Player, "clock", Gold, P(seconds, $"NO ORDERS. A COMPUTER TAKES OVER IN {seconds} SECOND", $"NO ORDERS. A COMPUTER TAKES OVER IN {seconds} SECONDS"), 1, false);
        return true;
    }

    private void TakeBack(Rect2 key)
    {
        IsHere = key;
        Button(key, _ => Battle.Together?.IsHere(), new Tip(T("Take it back"), ""));
    }
}
