namespace TidebreakWars.Rules;

// The first low water of a match that began at high water comes at minute 6, when armies are small. Whoever attacks then with a handful loses it before
// the first turrets, and is behind for the rest of the match. The habits of some commanders are just that: China, Iran and Egypt go with little, and North
// Korea comes with the water, which stands there in the first minute. In a match that began at low water none of them had anything to send so early.
// So here everybody waits until he has an army, and then goes in his own way. Easy is left out: its army is small on purpose, and what it sends is a visit. Every other match is as it was. docs/middle-game.md.
public sealed partial class Builder
{
    private const int FirstUntil = 12 * Minute, FirstSail = 6 * Minute; // until when a low water is the first one, and before when nobody comes with the water
    private const int FirstArmy = 16;               // strength. Without it NATO won 45 of 72, with it 82 of 162, and with 22 it won 25 of 40

    private bool IsFirst => _level != BotLevel.Easy && _world.Tick < FirstUntil && Map.Clock is { Slower: 2, From: > 0 } && _match.Setup.Mission == null;

    /// <summary>With what strength it goes, in the first low water of such a match.</summary>
    private int First(int needed) => IsFirst ? Math.Max(needed, FirstArmy) : needed;

    /// <summary>Whether it is too early to come with the water.</summary>
    private bool IsTooEarly(bool sea) => sea && IsFirst && _world.Tick < FirstSail;
}
