using Godot;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

// What is different in the set-up when the next match is one against waves: the levels say when the first wave comes and
// how far the player got here, and in place of the teams there is one friend.
public sealed partial class SetupScreen
{
    internal static string WavesAt(BotLevel level)
    {
        int best = MatchChoice.BestWave(level), first = SurvivalLevel.Of(level).First;
        return best > 0 ? T($"First wave after {Records.Time(first)}. Best: {best}") : T($"First wave after {Records.Time(first)}");
    }

    private void FillWaves()
    {
        Heading(true, T("Your team"), true);
        AddPlayer();
        // Alone, or with a friend: he belongs to your side, and stands below you.
        BotLevel?[] friends = [null, .. Enum.GetValues<BotLevel>()];
        Field(Column(true), "Friend", Room - 48, true, (on, room) => PaintField(on, room, T("Ally"), Called(MatchChoice.Friend)), under => OpenList(under, T("Ally"), 1, // no text
            [.. friends.Select(f => ($"Friend{(f == null ? "Alone" : f)}", Called(f), "", true, f == MatchChoice.Friend, (Action<CanvasItem, Rect2>?)null, (Action)(() => { CloseList(); Change(() => { MatchChoice.SetFriend(f); return ""; }); })))]), firm: true) // no text
            .SetMeta(Stands, Called(MatchChoice.Friend));
        FormField(T("Survival"), -1);
        LevelField(MatchChoice.Level, level => Change(() => { MatchChoice.SetLevel(level); return ""; }), about: WavesAt);

        Heading(false, T("Enemies"), true);
        Nation? enemy = Nation.Find(MatchChoice.Enemy);
        AddBand(false, new Band { Name = "Country1", Nation = enemy, Called = enemy == null ? T("Surprise") : Shown(enemy.Name), Says = [(T($"First wave after {Records.Time(SurvivalLevel.Of(MatchChoice.Level).First)}"), Kit.Rest)] }); // no text

        static string Called(BotLevel? friend) => friend is { } plays ? T(MatchChoice.NameOf(plays)) : T("Alone");
    }
}
