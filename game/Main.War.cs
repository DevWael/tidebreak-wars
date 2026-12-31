using Godot;
using TidebreakWars.Together;

namespace TidebreakWars.Game;

// A round of the war for the coast with friends: how it is given up, and pictures of its map. docs/war-together.md
public partial class Main
{
    /// <summary>The host gives a round up for all. It counts as lost, and everybody is on the map again.</summary>
    private void AskToGiveUp(Control over) => over.AddChild(new EndQuestion(Friends is { Persons.Count: > 1 } ? T("This battle ends for all and counts as lost") : T("This battle counts as lost"), T("Give up"), () => GiveUpRound(false)));

    internal void GiveUpRound(bool won)
    {
        if (Friends is not { IsHost: true } session || _battle is not { } battle) return;
        if (session.FinishRound(battle.Match, won)) Wars.Keep(session.War!);
        session.IsOver();
        session.Again();
    }
}
