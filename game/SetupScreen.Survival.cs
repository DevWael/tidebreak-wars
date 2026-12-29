using Godot;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

// What is different in the set-up when the next match is one against waves: the levels say when the first wave comes and
// how far the player got here, and in place of more players he can have one friend.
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
        // Alone, or with a friend.
        VBoxContainer ally = Column(true);
        Menu.Tag(ally, T("Ally"), Kit.Ally, Kit.Title);
        var friends = new GridContainer { Columns = 3 };
        foreach (string gap in (ReadOnlySpan<string>)["h_separation", "v_separation"]) friends.AddThemeConstantOverride(gap, 8); // no text
        ally.AddChild(friends);
        var beside = new ButtonGroup();
        foreach (BotLevel? friend in (BotLevel?[])[null, .. Enum.GetValues<BotLevel>()])
        {
            Button key = Menu.Key(friends, friend is { } plays ? MatchChoice.NameOf(plays) : T("Alone"), () => Change(() => { MatchChoice.SetFriend(friend); return ""; }), (Room - 64) / 3, Kit.Low, size: Kit.Text, option: true);
            (key.Name, key.ButtonGroup) = ($"Friend{(friend == null ? "Alone" : friend)}", beside); // no text
            key.SetPressedNoSignal(friend == MatchChoice.Friend);
        }

        Heading(false, T("Enemies"), true);
        Nation? enemy = Nation.Find(MatchChoice.Enemy);
        AddBand(false, new Band { Name = "Country1", Nation = enemy, Called = enemy == null ? T("Surprise") : Shown(enemy.Name) }); // no text
        VBoxContainer levels = Column(false);
        var group = new ButtonGroup();
        foreach (BotLevel level in Enum.GetValues<BotLevel>()) Menu.Option(levels, MatchChoice.NameOf(level), WavesAt(level), MatchChoice.Level == level, group, () => Change(() => { MatchChoice.SetLevel(level); return ""; }), 66).Name = $"Waves{level}"; // no text
    }
}
