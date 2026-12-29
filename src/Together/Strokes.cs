using TidebreakWars.Rules;

namespace TidebreakWars.Together;

/// <summary>What the hand of a friend does. Begin: a new line. More: it goes on. Lift: the line is finished, or was dropped. Lay: before the match, a finished drawing. Clear: before the match, all of his are gone.</summary>
public enum HandAct : byte { Begin, More, Lift, Lay, Clear }

/// <summary>A piece of what a friend draws, while he draws it.</summary>
/// <param name="Who">His number in the match, or his chair at the table.</param>
/// <param name="AtTable">Which of the two it is.</param>
/// <param name="Points">Places in dm.</param>
public sealed record HandNote(int Who, bool AtTable, HandAct Act, PlanKind Kind, (int X, int Y)[] Points);

// The line under the hand of a friend, so that all of his side see it grow. It is no order: a finished drawing in the match is one, and travels like
// every other. Before the match there are no orders yet, so finished drawings come this way too, and everybody gives his own when the match begins.
// docs/war-plan.md
internal sealed partial class Referee
{
    private sealed partial class Member { public long HandSince; public int HandNotes; }

    /// <summary>So many notes in a second are more than any hand makes. What comes beyond that goes nowhere.</summary>
    internal const int MostHandNotes = 30;

    private void TakeHand(Member member, ref Unpacking from, long now)
    {
        HandNote note = Post.ReadHand(ref from, Setup == null ? member.Chair : member.Player, Setup == null);
        if (now - member.HandSince >= 1000) (member.HandSince, member.HandNotes) = (now, 0);
        if (member.Presence == Presence.Led || ++member.HandNotes > MostHandNotes) return;
        Parcel parcel = new Parcel(Word.Hand).Byte((byte)note.Who).Yes(note.AtTable).Put(note);
        foreach (Member other in _members) if (other != member && !other.NeedsState && AreFriends(member, other)) other.Pipe?.Send(parcel);
    }

    private bool AreFriends(Member one, Member other) => Setup is { } setup ? setup.Players[one.Player].Side == setup.Players[other.Player].Side
        : Table.Waves != null || Table.Story != null || Table.Chairs[one.Chair].Team == Table.Chairs[other.Chair].Team;
}

public sealed partial class Session
{
    private const int MostHands = 200;
    private readonly Queue<HandNote> _hands = new();

    /// <summary>Shows a piece of the own line to those on my side. At the table, while the match loads, and in it.</summary>
    public void ShowHand(HandAct act, PlanKind kind, IReadOnlyList<(int X, int Y)> points)
    {
        lock (_door)
        {
            if (Stage is not (Stage.Table or Stage.Loading or Stage.Playing) || Watches || Stage != Stage.Table && !HasFriend) return;
            for (int n = 0; n == 0 || n < points.Count; n += Post.MostHandPoints)
                _up?.Send(new Parcel(Word.Hand).Put(new HandNote(0, false, n > 0 && act == HandAct.Begin ? HandAct.More : act, kind, [.. points.Skip(n).Take(Post.MostHandPoints)])));
        }
    }

    /// <summary>The next piece of a line of somebody on my side, once.</summary>
    /// <param name="atTable">Only those from the table, or only those from after it. What is left from the table is gone then, and what comes from after it waits.</param>
    public HandNote? NextHand(bool? atTable = null)
    {
        lock (_door)
        {
            while (_hands.TryPeek(out HandNote? note))
            {
                if (atTable == true && !note.AtTable) return null;
                _hands.Dequeue();
                if (atTable != false || !note.AtTable) return note;
            }
            return null;
        }
    }

    private void HearHand(ref Unpacking from)
    {
        int who = from.Byte();
        HandNote note = Post.ReadHand(ref from, who, from.Yes());
        if (note.AtTable ? Setup != null || Table is not { } table || who >= table.Chairs.Length || who == Chair : Setup is not { } setup || Player < 0 || who >= setup.Players.Length || who == Player || setup.Players[who].Side != setup.Players[Player].Side) return;
        if (_hands.Count >= MostHands) _hands.Dequeue(); // nobody looks at them now
        _hands.Enqueue(note);
    }
}

public static partial class Post
{
    public const int MostHandPoints = 48;
    private const int MostDecimetre = MostPlace / 100;

    public static Parcel Put(this Parcel to, HandNote note)
    {
        to.Byte((byte)note.Act).Byte((byte)note.Kind).Byte((byte)note.Points.Length);
        int x = 0, y = 0;
        foreach ((int px, int py) in note.Points) { to.Num(px - x).Num(py - y); (x, y) = (px, py); }
        return to;
    }

    public static HandNote ReadHand(ref Unpacking from, int who, bool atTable)
    {
        var act = from.One<HandAct>();
        var kind = from.One<PlanKind>();
        int count = from.Byte(), x = 0, y = 0;
        if (count > MostHandPoints || act == HandAct.Lay && kind == PlanKind.Avoid && count != 4 || act == HandAct.Lay && count < 2) throw new BadParcelException("A drawing has too many places, or too few");
        var points = new (int X, int Y)[count];
        for (int n = 0; n < count; n++)
        {
            (x, y) = (unchecked(x + from.Num()), unchecked(y + from.Num()));
            points[n] = x is >= 0 and <= MostDecimetre && y is >= 0 and <= MostDecimetre ? (x, y) : throw new BadParcelException("A drawing lies beyond every coast");
        }
        return new HandNote(who, atTable, act, kind, points);
    }
}
