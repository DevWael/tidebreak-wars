using Godot;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

// What is different in the set-up when the next match is one against waves: the levels say when the first wave comes and
// how far the player got here, and in place of more players he can have one friend.
public sealed partial class SetupScreen
{
    private static string WavesAt(BotLevel level)
    {
        int best = MatchChoice.BestWave(level), first = SurvivalLevel.Of(level).First;
        return best > 0 ? T($"First wave after {Records.Time(first)}. Best: {best}") : T($"First wave after {Records.Time(first)}");
    }

    private void FillWaves()
    {
        Menu.Heading(_players, T("THE WAVES"), 28);
        var levels = new GridContainer { Columns = 2 };
        foreach (string gap in (ReadOnlySpan<string>)["h_separation", "v_separation"]) levels.AddThemeConstantOverride(gap, 8);
        _players.AddChild(levels);
        var group = new ButtonGroup();
        foreach (BotLevel level in Enum.GetValues<BotLevel>()) Menu.Option(levels, MatchChoice.NameOf(level), WavesAt(level), MatchChoice.Level == level, group, () => Change(() => { MatchChoice.SetLevel(level); return ""; }), 66).Name = $"Waves{level}"; // no text

        AddPlayer(_players, Kit.Tall, [0, 1], false);
        var enemy = new FaceKey(Nation.Find(MatchChoice.Enemy), null) { Name = "Country1", CustomMinimumSize = new Vector2(0, Kit.Tall) };
        enemy.Pressed += () => { Main.Click(); _row = "Country1"; PickCountry(T("Who plays against you?"), true, MatchChoice.Enemy, id => { MatchChoice.SetEnemy(id); Close(); }); };
        _players.AddChild(enemy);

        // Alone, or with a friend.
        Menu.Heading(_players, T("Ally"), 24);
        BotLevel[] all = Enum.GetValues<BotLevel>();
        Button[] friends = Menu.Choice(_players, [T("Alone"), .. all.Select(MatchChoice.NameOf)], MatchChoice.Friend is { } friend ? (int)friend + 1 : 0, n => Change(() => { MatchChoice.SetFriend(n == 0 ? null : all[n - 1]); return ""; }), high: 46);
        for (int n = 0; n < friends.Length; n++) friends[n].Name = $"Friend{(n == 0 ? "Alone" : all[n - 1])}"; // no text
        _players.AddChild(new Rivals([(Nation.Find(MatchChoice.Enemy), Look.TeamColour[1])], false) { SizeFlagsVertical = SizeFlags.ExpandFill });
    }
}
