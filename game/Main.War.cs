using Godot;
using TidebreakWars.Together;

namespace TidebreakWars.Game;

// A round of the war for the coast with friends: how it is given up, and pictures of its map. docs/war-together.md
public partial class Main
{
    /// <summary>Against friends he gives up for himself: Battle.GiveUp.cs. In a war the host gives a round up for all: it counts as lost, and everybody is on the map again.</summary>
    private void AskToGiveUp(Control over)
    {
        if (_battle is { CanGiveUp: true } battle) over.AddChild(new EndQuestion(battle.TeamGoesOn ? T("The computer plays on for you") : T("You lose this match"), T("Give up"), () => { Resume(); battle.GiveUp(); }));
        else AskToGiveUpRound(over);
    }

    private void AskToGiveUpRound(Control over) => over.AddChild(new EndQuestion(Friends is { Persons.Count: > 1 } ? T("This battle ends for all and counts as lost") : T("This battle counts as lost"), T("Give up"), () => GiveUpRound(false)));

    internal void GiveUpRound(bool won)
    {
        if (Friends is not { IsHost: true } session || _battle is not { } battle) return;
        if (session.FinishRound(battle.Match, won)) Wars.Keep(session.War!);
        session.IsOver();
        session.Again();
    }
}
