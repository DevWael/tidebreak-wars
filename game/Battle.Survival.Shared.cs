using Godot;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

/// <summary>What several persons who hold a shore together plan and know, as the screen shows it.</summary>
/// <param name="Taken">For each part of the wave who has taken it, one bit for each player.</param>
/// <param name="Persons">All persons who play, one bit for each. Ready and Stops: who wants the next wave now, and who wants to stop after the victory.</param>
/// <param name="Down">For each player whether he has no base any more.</param>
/// <param name="Waits">The landing cannot begin before the water is high.</param>
/// <param name="Ahead">What is special about this wave and the next ones, and whom each is meant for, or -1.</param>
public sealed record SharedView(int[] Taken, int Persons, int Ready, int Stops, bool[] Down, int[] Held, int[] Gave, (int Wave, WaveTrial Trial, int Focus)[] Ahead, bool Waits)
{
    public static SharedView? Of(Match match) => !match.IsShared || match.Survival is not { } waves ? null
        : new([.. waves.Taken], match.Persons, waves.Ready, waves.Stops, [.. waves.Down], [.. waves.Held], [.. waves.Gave],
            [.. Enumerable.Range(waves.Wave, Survival.Ahead + 1).Select(w => (w, match.TrialOf(w), match.FocusOf(w)))], match.WaitsForWater);

    public static int[] PlayersOf(int bits) => [.. Enumerable.Range(0, World.MostPlayers).Where(p => (bits >> p & 1) != 0)];

    public static string IconOf(WaveTrial trial) => trial switch { WaveTrial.Fist => "attack", WaveTrial.Landing => "ship", WaveTrial.Raid => "plane", WaveTrial.Giant => "fortress", _ => "wave" };
    /// <summary>What a trial is called, in at most three words, with the one it is meant for.</summary>
    public static string NameOf(WaveTrial trial, int focus) => trial switch
    {
        WaveTrial.Fist => focus == Battle.Player ? T("Most come for you") : focus < 0 ? T("Most come for one") : T($"Most come for {Sides.PlayerName(focus)}"),
        WaveTrial.Raid => focus == Battle.Player ? T("Air raid on you") : focus < 0 ? T("Large air raid") : T($"Air raid on {Sides.PlayerName(focus)}"),
        WaveTrial.Landing => T("Large landing"),
        WaveTrial.Giant => T("With a giant"),
        _ => "",
    };
}

// Survival of several persons: who takes which side, who is ready, and what friends give each other. Match.Survival.Shared.cs
public partial class Battle
{
    private const int GiftOf = 500;
    /// <summary>A friend has given me something: from whom, what the screen writes, and whether it is money.</summary>
    public event Action<int, string, bool>? Received;

    private bool Commands => !Watching && !_demo && Replay == null && Now.Winner < 0;
    public bool CanTakeSides => Commands && Now.Wave is { Shared: not null, Fights: false };

    /// <summary>Who has taken a part of the wave. An own click counts at once, before the others know of it.</summary>
    public int[] TakenBy(int group)
    {
        if (Now.Wave is not { Shared: { } shared } wave || group >= shared.Taken.Length) return [];
        int bits = shared.Taken[group], me = 1 << Player;
        foreach (Command order in Unheard) if (order.Kind == OrderKind.TakeSide && order.Cell == group && order.Type == wave.Wave) bits = order.CellEnd == 0 ? bits & ~me : bits | me;
        return SharedView.PlayersOf(bits);
    }

    /// <summary>Whether somebody does not want to wait for the next wave. The own click counts at once.</summary>
    public bool IsReady(int player)
    {
        bool ready = Now.Wave?.Shared is { } shared && (shared.Ready >> player & 1) != 0;
        if (player == Player) foreach (Command order in Unheard) if (order.Kind == OrderKind.CallWave) ready = order.Cell != 0;
        return ready;
    }

    /// <summary>One click says that a part of the wave is mine, and another one that it is not any more.</summary>
    public void TakeSide(int group)
    {
        if (!CanTakeSides || Now.Wave is not { } wave || (uint)group >= (uint)wave.Groups.Length) return;
        _orders.Add(new Command(Player, OrderKind.TakeSide, group, -1, [], CellEnd: TakenBy(group).Contains(Player) ? 0 : 1, Type: wave.Wave));
        _sounds.Play("order");
    }

    private void SayReady()
    {
        if (!Commands || Now.Wave is not { Fights: false }) return;
        _orders.Add(new Command(Player, OrderKind.CallWave, IsReady(Player) ? 0 : 1, -1, []));
        _sounds.Play("order");
    }

    /// <summary>He changes his mind and goes on after the victory.</summary>
    public void GoOnSurviving() { if (Now.Wave?.Shared != null) _orders.Add(new Command(Player, OrderKind.EndSurvival, 0, -1, [])); }

    public bool CanGiveTo(int friend) => Commands && Match.CanGive(Player, friend);

    public void GiveMoney(int friend)
    {
        if (!CanGiveTo(friend) || Base is not { Unlimited: false } own || own.Money <= 0) { _sounds.Play("deny"); return; }
        _orders.Add(new Command(Player, OrderKind.GiveMoney, GiftOf, -1, [], Type: friend));
        _sounds.Play("order");
    }

    /// <summary>The chosen units that can go over to a friend.</summary>
    public int[] Gifts => [.. Selected.Where(i => i < Now.Count && Now.Alive[i] && Now.Player[i] == Player && Match.World.Types[Now.Type[i]] is { IsBuilding: false, IsGiant: false, Single: false } type && type.Role != Role.GoldTruck)];

    public void GiveUnits(int friend)
    {
        if (!CanGiveTo(friend) || Gifts is not { Length: > 0 } gifts) { _sounds.Play("deny"); return; }
        _orders.Add(new Command(Player, OrderKind.GiveUnits, -1, -1, gifts, Type: friend));
        foreach (int i in gifts) Selected.Remove(i);
        _sounds.Play("order");
    }

    /// <summary>What happens to a friend, or between two. Only who gets something is told of a gift, and only in one line.</summary>
    private void ReactToFriend(Event happened)
    {
        int who = happened.Unit;
        switch (happened.Kind)
        {
            case EventKind.Gift when happened.Other == Player:
                Received?.Invoke(who, $"+{(happened.X > 0 ? happened.X : happened.Y):N0}", happened.X > 0); // it flies: no text beside it
                _sounds.Play("promote");
                break;
            case EventKind.PlayerDown: TellDown(who); break;
            case EventKind.PlayerUp: TellUp(who); break;
        }
    }

    /// <summary>In a usual match with friends the rules send no word of it: what is seen now is compared with what was seen before.</summary>
    private void WatchFriends()
    {
        if (Replay != null) return;
        foreach (FriendView friend in Now.Friends)
            if (_before.FriendOf(friend.Player) is { } was && was.Down != friend.Down) { if (friend.Down) TellDown(friend.Player); else TellUp(friend.Player); }
    }

    private void TellDown(int who)
    {
        Vector3 place = GroundOf(Map.Home(Match.World.StartOf(who), Mover.Land));
        Alerts.Add(AlertKind.AllyOut, place, side: Side).Text = who == Player ? T("You have no base") : T($"{Sides.PlayerName(who)} has no base");
        Defeated?.Invoke(new(Sides.PlayerName(who), Sides.NationOf(who), Side, true, who == Player ? T("A friend can give you a base vehicle") : T("Give a base vehicle"), Down: true));
        _sounds.Play("lost");
    }

    private void TellUp(int who)
    {
        // It comes to him where it was made, far away: the picture of it leads there, and so does the key for the base.
        if (who == Player && Moving is >= 0 and var vehicle) Alerts.Add(AlertKind.Built, Now.Place[vehicle], vehicle, Now.Type[vehicle]);
        _sounds.Play("taken");
    }
}
