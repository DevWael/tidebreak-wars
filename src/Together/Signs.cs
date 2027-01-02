using TidebreakWars.Rules;

namespace TidebreakWars.Together;

/// <summary>What a person shows to those on his side, without a word.</summary>
public enum SignKind : byte { Look, Help, Attack, Thanks }

/// <summary>A sign of a person.</summary>
/// <param name="Player">His number in the match.</param>
/// <param name="X">The place in mm, or -1 when it has none: only thanks can do without.</param>
public readonly record struct FriendSign(int Player, SignKind Kind, int X, int Y);

// Little signs between the persons on one side. They are no orders: the match, its log and its fingerprint never hear of them.
// docs/evening.md
internal sealed partial class Referee
{
    private sealed partial class Member { public long SignedAt = -100_000; }

    /// <summary>Who shows more than this gives some for nothing: the others do not see them.</summary>
    internal const int SignEvery = 900;

    private void TakeSign(Member member, ref Unpacking from, long now)
    {
        FriendSign sign = Post.ReadSign(ref from, member.Player);
        if (!Playing || member.Presence == Presence.Led || now - member.SignedAt < SignEvery || !MaySign(member, now)) return;
        member.SignedAt = now;
        PlayerSetup[] players = Setup!.Players;
        Parcel parcel = new Parcel(Word.Sign).Byte((byte)member.Player).Put(sign);
        foreach (Member other in _members)
            if (other != member && !other.NeedsState && players[other.Player].Side == players[member.Player].Side) other.Pipe?.Send(parcel);
    }
}

public sealed partial class Session
{
    private const int MostSigns = 16;
    private readonly Queue<FriendSign> _signs = new();
    private long _signedAt = -100_000;

    /// <summary>Another person plays on my side in this match.</summary>
    public bool HasFriend => Setup is { } setup && (uint)Player < (uint)setup.Players.Length && Persons.Any(p => p.Player != Player && p.Player < setup.Players.Length && setup.Players[p.Player].Side == setup.Players[Player].Side);

    /// <summary>Shows something to those on my side.</summary>
    /// <param name="x">The place in mm, or -1.</param>
    /// <returns>The sign as the others see it, or null: too quick after the last one, or nobody is there to see it.</returns>
    public FriendSign? Show(SignKind kind, int x, int y)
    {
        lock (_door)
        {
            long now = _clock();
            if (Stage != Stage.Playing || !HasFriend || now - _signedAt < Referee.SignEvery + 100 || kind != SignKind.Thanks && x < 0) return null;
            _signedAt = now;
            var sign = new FriendSign(Player, kind, x < 0 || y < 0 ? -1 : Math.Min(x, Post.MostPlace), x < 0 || y < 0 ? -1 : Math.Min(y, Post.MostPlace));
            _up?.Send(new Parcel(Word.Sign).Put(sign));
            return sign;
        }
    }

    /// <summary>The next sign of somebody on my side, once.</summary>
    public FriendSign? NextSign() => _signs.TryDequeue(out FriendSign sign) ? sign : null;

    private void HearSign(ref Unpacking from)
    {
        int player = from.Byte();
        FriendSign sign = Post.ReadSign(ref from, player);
        if (Setup is not { } setup || Player < 0) return; // a little too late, or it is not for who only watches
        if (player >= setup.Players.Length) throw new BadParcelException("Nobody has this number");
        if (player == Player || setup.Players[player].Side != setup.Players[Player].Side || _signs.Count >= MostSigns) return;
        _signs.Enqueue(sign);
    }
}

public static partial class Post
{
    /// <summary>No coast is as wide as this, in mm.</summary>
    public const int MostPlace = 10_000_000;

    public static Parcel Put(this Parcel to, FriendSign sign) => to.Byte((byte)sign.Kind).Num(sign.X).Num(sign.Y);

    public static FriendSign ReadSign(ref Unpacking from, int player)
    {
        var sign = new FriendSign(player, from.One<SignKind>(), from.Num(-1, MostPlace), from.Num(-1, MostPlace));
        return sign.X < 0 != sign.Y < 0 || sign.X < 0 && sign.Kind != SignKind.Thanks ? throw new BadParcelException("A sign has no place") : sign;
    }
}
