using TidebreakWars.Together;
using Xunit;

namespace TidebreakWars.Rules.Tests;

/// <summary>Little signs between persons on one side: docs/evening.md.</summary>
public class SignTests
{
    private static FriendsRoom Playing(int people)
    {
        var room = new FriendsRoom(people); // on the sides 0, 1, 0, ...
        Assert.True(room.Host.Start(3), room.Host.Table!.Missing);
        room.Wait(2000);
        Assert.All(room.All, s => Assert.Equal(Stage.Playing, s.Stage));
        return room;
    }

    private static List<FriendSign> Seen(Session one) { List<FriendSign> all = []; while (one.NextSign() is { } sign) all.Add(sign); return all; }

    [Fact]
    public void Only_friends_see_a_sign_and_only_one_a_second()
    {
        using FriendsRoom room = Playing(3);
        Session me = room.All[0], enemy = room.All[1], friend = room.All[2];
        Assert.True(me.HasFriend && friend.HasFriend && !enemy.HasFriend);
        Assert.Null(enemy.Show(SignKind.Look, 5, 5));
        Assert.Equal(new FriendSign(friend.Player, SignKind.Help, 100_000, 250_000), friend.Show(SignKind.Help, 100_000, 250_000));
        Assert.Null(friend.Show(SignKind.Look, 1, 1)); // too quick
        Assert.Null(me.Show(SignKind.Attack, -1, -1)); // without a place
        Assert.NotNull(me.Show(SignKind.Thanks, -1, -1));
        room.Wait(700);
        Assert.Equal([new FriendSign(friend.Player, SignKind.Help, 100_000, 250_000)], Seen(me));
        Assert.Equal([new FriendSign(me.Player, SignKind.Thanks, -1, -1)], Seen(friend));
        Assert.Empty(Seen(enemy));
        // They are in no turn: neither the match nor its log knows of them.
        Assert.All(room.All, s => Assert.All(Enumerable.Range(0, 20).Select(s.TurnFor), t => Assert.True(t == null || t.Orders.Length == 0)));
        room.Wait(1000);
        // Whoever sends a hundred at once shows one, and nobody is sent away for it.
        for (int n = 0; n < 100; n++) FriendsRoom.SayRaw(friend, new Parcel(Word.Sign).Put(new FriendSign(0, SignKind.Look, n, n)).ToArray());
        room.Wait(700);
        Assert.Equal([new FriendSign(friend.Player, SignKind.Look, 0, 0)], Seen(me)); // and always under his own number
        room.Wait(2000);
        Assert.Equal(Stage.Playing, friend.Stage);
        Assert.NotNull(friend.Show(SignKind.Attack, 7, 8));
        room.Wait(700);
        Assert.Single(Seen(me));
    }

    [Fact]
    public void They_go_on_with_a_new_host()
    {
        using FriendsRoom room = Playing(5);
        room.Go(room.Host);
        room.Wait(5000);
        Assert.True(room.All[0].IsHost);
        Assert.NotNull(room.All[1].Show(SignKind.Help, 3, 4)); // P2, and P4 is his friend
        room.Wait(700);
        Assert.Single(Seen(room.All[3]));
        Assert.Empty(Seen(room.All[0]));
        Assert.Empty(Seen(room.All[2]));
    }

    [Fact]
    public void Wild_bytes_are_no_sign()
    {
        var dice = new Random(4);
        for (int n = 0; n < 20_000; n++)
        {
            var bytes = new byte[dice.Next(12)];
            dice.NextBytes(bytes);
            try { var from = new Unpacking(bytes); FriendSign sign = Post.ReadSign(ref from, 1); Assert.True(sign.Kind <= SignKind.Thanks && sign.X is >= -1 and <= Post.MostPlace && (sign.X >= 0 || sign is { Kind: SignKind.Thanks, Y: -1 })); } catch (BadParcelException) { }
        }
        // Who talks nonsense is not heard any more, and the match goes on.
        using FriendsRoom room = Playing(3);
        FriendsRoom.SayRaw(room.All[2], [(byte)Word.Sign, 9, 1, 1]);
        room.Wait(300);
        Assert.Empty(Seen(room.All[0]));
        Assert.Equal(Presence.Away, room.Host.PersonOf(2)!.Presence);
        Assert.Equal(Stage.Playing, room.Host.Stage);
    }
}
