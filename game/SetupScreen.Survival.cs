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
        return $"First wave after {first / 60}:{first % 60:00}{(best > 0 ? $". Best: {best}" : "")}";
    }

    /// <summary>The best wave of each level is that of the chosen map.</summary>
    private void MarkBestWaves()
    {
        foreach (BotLevel level in Enum.GetValues<BotLevel>()) _levels[(int)level].GetChildren().OfType<Label>().First().Text = WavesAt(level);
    }

    private void RefreshSurvival(Nation own)
    {
        Nation? enemy = Nation.Find(MatchChoice.Enemy);
        _computers.Text = "THE WAVES";
        _more.Text = MatchChoice.Friend is { } friend ? $"FRIEND: {friend.ToString().ToUpper()}" : "ALONE";
        int best = MatchChoice.BestWave(MatchChoice.Level);
        _opponent.Show(enemy?.Name ?? "Surprise", $"They land at Flood and drive at Ebb. {(best > 0 ? $"Your best wave: {best}" : "Not tried yet")}", [enemy]);
        _against.Text = $"{own.Name}{(MatchChoice.Friend == null ? "" : " and a friend")} against {Survival.Goal} waves";
    }

    /// <summary>The window in which the player takes a friend, or none.</summary>
    public void OpenFriend()
    {
        NoteOpener();
        _window?.QueueFree();
        _leave = null;
        (_window, VBoxContainer body) = Menu.Window(this, "Alone, or with a friend?", "A computer of your own union starts beside you. The waves are nearly twice as large then, and each of you gets his part", _tight ? 1100 : 1180, Close);
        HBoxContainer row = Menu.Row(body, 10);
        var group = new ButtonGroup();
        Pick("Alone", "All waves come for you", null);
        foreach (BotLevel level in Enum.GetValues<BotLevel>()) Pick(level.ToString(), level switch { BotLevel.Easy => "Will need your help", BotLevel.Medium => "Holds its base for a while", BotLevel.Hard => "Good crews", _ => "Your best friend" }, level);
        Reach(_window);
        Menu.Words(body, "If your friend falls, you get what is left, and the waves become smaller. If you fall, the match is over.", 19, new Color("d3e2ea"));

        void Pick(string name, string about, BotLevel? level)
        {
            Button key = Menu.Option(row, name, about, MatchChoice.Friend == level, group, () => { MatchChoice.SetFriend(level); Refresh(); }, 88);
            key.Name = $"Friend{name}";
            key.CustomMinimumSize = new Vector2(190, 88);
        }
    }
}
