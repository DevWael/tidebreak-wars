using Godot;
using TidebreakWars.Together;

namespace TidebreakWars.Game;

// A round of the war for the coast with friends: how it is given up, and pictures of its map. docs/war-together.md
public partial class Main
{
    /// <summary>The host gives a round up for all. It counts as lost, and everybody is on the map again.</summary>
    private void AskToGiveUp(Control over)
    {
        Control? root = null;
        (root, VBoxContainer body) = Menu.Question(over, T("This battle counts as lost"), 620, () => root!.QueueFree());
        HBoxContainer row = Menu.Row(body, 14);
        Menu.Key(row, T("Give up"), () => GiveUpRound(false), 260, 58, Menu.Kind.Danger, 24).Name = "Yes"; // no text
        Menu.Gap(row);
        Menu.Key(row, T("Back"), () => root.QueueFree(), 260, 58, Menu.Kind.Main, 24, "back").Name = "No"; // no text
    }

    internal void GiveUpRound(bool won)
    {
        if (Friends is not { IsHost: true } session || _battle is not { } battle) return;
        if (session.FinishRound(battle.Match, won)) Wars.Keep(session.War!);
        session.IsOver();
        session.Again();
    }
}
