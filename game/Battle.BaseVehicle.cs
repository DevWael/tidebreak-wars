using Godot;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

// The base vehicle of the player: the key shows the base at the mouse, a click sends the vehicle there, and the same key
// on a base building folds it up again.
public partial class Battle
{
    /// <summary>The slot of the vehicle for which the player looks for a place, or -1. Placing is the building it becomes.</summary>
    public int Unfolding { get; private set; } = -1;

    /// <summary>The key of the ability belongs to the base vehicle and the base building too, because neither has an ability.</summary>
    private bool UseBaseKey()
    {
        if (Selected.Count == 0 || Base == null) return false;
        if (SubgroupType.Role == Role.BaseVehicle) { StartUnfolding(); return true; }
        if (SubgroupType.Role == Role.Command) { FoldUp(); return true; }
        return false;
    }

    private void StartUnfolding()
    {
        int vehicle = Selected.Where(i => Now.Type[i] == Subgroup && Now.Player[i] == Player).Order().FirstOrDefault(-1);
        if (vehicle < 0) { _sounds.Play("deny"); return; }
        StartPlacing(Match.BaseOf(Now.Type[vehicle]));
        Unfolding = vehicle;
    }

    /// <summary>Whether what the player finds a place for can still be put down.</summary>
    private bool CanStillPlace() => Unfolding >= 0 ? Now.Alive[Unfolding] && Match.World.Types[Now.Type[Unfolding]].Role == Role.BaseVehicle : Base!.Jobs.Any(j => j.Type == Placing && j.State == JobState.Ready);

    private void UnfoldThere()
    {
        _orders.Add(new Command(Player, OrderKind.Unfold, PlaceCell, -1, [Unfolding], Legs: PlaceOnLegs));
        Mark(GroundOf(PlaceCell), new Color("8ff0a8"));
        Count();
        _sounds.Play("order");
        _sounds.Voices.Answer(Match.World.Types[Now.Type[Unfolding]], "move");
        StopPlacing();
    }

    /// <summary>Folds the selected base up, or lets one stay that is folding up.</summary>
    private void FoldUp()
    {
        int[] bases = [.. Selected.Where(i => Now.Type[i] == Subgroup && Now.Player[i] == Player).Order()];
        if (bases.Length == 0) { _sounds.Play("deny"); return; }
        bool up = !Now.FoldsUp[bases[0]];
        if (up && WhyNotFoldUp(bases[0]) is { } why) { _sounds.Play("deny"); Say(why); return; }
        _orders.Add(new Command(Player, OrderKind.FoldUp, up ? 1 : 0, -1, bases));
        Count();
        _sounds.PlayAt("lock", Now.Place[bases[0]]);
        Say(up ? $"The base folds up in {World.FoldTicks / Tide.TicksPerSecond} seconds. What stands around it stays" : "The base stays");
    }

    /// <summary>One line that says why a base cannot fold up now, or nothing.</summary>
    public string? WhyNotFoldUp(int unit) => Base!.Hacked[unit] > 0 ? "It is hacked" : Base.FoldState[unit] switch
    {
        Site.UnderWater => "Not now: the vehicle would come out into the sea", Site.NeedsLand => "Not here: the vehicle cannot drive over deep water", _ => null,
    };

    private void ReactToFold(Event happened)
    {
        if (happened.Kind != EventKind.Unfolded) _sounds.PlayAt("lock", Now.Place[happened.Unit]);
        if (happened.Other != Player) return;
        if (happened.Kind == EventKind.Unfolded) { Alerts.Add(AlertKind.Built, Now.Place[happened.Unit], happened.Unit, Now.Type[happened.Unit]); _sounds.Voices.Announce("base_unfolded"); }
        // The card stays with it when nothing else is selected.
        else if (Selected.Count == 0) SelectOnly(happened.Unit);
    }
}
