using Godot;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

// What is different in the set-up when the next match is one against waves: the levels say when the first wave comes and
// how far the player got here, and in place of more players he can have one friend.
public sealed partial class SetupScreen
{
    private Button _survival = null!;

    private static string WavesAt(BotLevel level)
    {
        int best = MatchChoice.BestWave(level), first = SurvivalLevel.Of(level).First;
        return best > 0 ? T($"First wave after {Records.Time(first)}. Best: {best}") : T($"First wave after {Records.Time(first)}");
    }

    /// <summary>The best wave of each level is that of the chosen map.</summary>
    private void MarkBestWaves()
    {
        foreach (BotLevel level in Enum.GetValues<BotLevel>()) _levels[(int)level].GetChildren().OfType<Label>().First().Text = WavesAt(level);
    }

    private void RefreshSurvival(Nation own)
    {
        Nation? enemy = Nation.Find(MatchChoice.Enemy);
        _computers.Text = T("THE WAVES");
        _more.Text = MatchChoice.Friend is { } friend ? T($"Ally: {MatchChoice.NameOf(friend)}").Caps() : T("ALONE");
        int best = MatchChoice.BestWave(MatchChoice.Level);
        _opponent.Show(enemy?.Name ?? T("Surprise"), best > 0 ? T($"Best wave: {best}") : T("Not tried yet"), [enemy]);
        _against.Text = MatchChoice.Friend == null ? P(Survival.Goal, $"{own.Name} against {Survival.Goal} waves", $"{own.Name} against {Survival.Goal} waves")
            : P(Survival.Goal, $"{own.Name} and an ally against {Survival.Goal} waves", $"{own.Name} and an ally against {Survival.Goal} waves");
    }

    /// <summary>The window in which the player takes a friend, or none.</summary>
    public void OpenFriend()
    {
        NoteOpener();
        _window?.QueueFree();
        _leave = null;
        (_window, VBoxContainer body) = Menu.Window(this, T("Alone, or with an ally?"), T("With an ally the waves are twice as large"), _tight ? 1100 : 1180, Close);
        HBoxContainer row = Menu.Row(body, 10);
        var group = new ButtonGroup();
        Pick(T("Alone"), T("All waves come for you"), null);
        foreach (BotLevel level in Enum.GetValues<BotLevel>()) Pick(MatchChoice.NameOf(level), level switch { BotLevel.Easy => T("Will need your help"), BotLevel.Medium => T("Holds its base for a while"), BotLevel.Hard => T("Good crews"), _ => T("Very strong") }, level);
        Reach(_window);
        Menu.Words(body, T("If you fall, the match is over."), 19, new Color("d3e2ea"));

        void Pick(string name, string about, BotLevel? level)
        {
            Button key = Menu.Option(row, name, about, MatchChoice.Friend == level, group, () => { MatchChoice.SetFriend(level); Refresh(); }, 88);
            key.Name = $"Friend{level?.ToString() ?? "Alone"}"; // no text
            key.CustomMinimumSize = new Vector2(190, 88);
        }
    }
}
