namespace TidebreakWars.Rules;

// What only the field orders need: an enemy who buys with the same money, and a coast on which was fought before. docs/field-orders.md
public sealed partial class Match
{
    private const int MostCopies = 26;

    /// <summary>Somebody gets the army that the player has made himself: not those that the mission gave him, and no buildings.</summary>
    private void Mirror(MissionDeed deed)
    {
        HashSet<int> given = [.. Mission!.Units.Select(u => u.Id)];
        string tag = deed.Order ?? "";
        foreach (IGrouping<int, int> kind in Enumerable.Range(0, World.Count).Where(i => World.Alive[i] && World.Player[i] == 0 && World.Kind[i] is not (Mover.Fixed or Mover.Air or Mover.Ship) && World.TypeOf(i).Damage > 0 && !World.TypeOf(i).IsGiant && !given.Contains(World.IdOf(i))).GroupBy(i => World.Type[i]).OrderBy(g => g.Key).ToArray())
            Send(new MissionGroup(World.Types[kind.Key].Id, deed.Player, deed.At!, OrderDraft.All(Math.Min(MostCopies, (kind.Count() * deed.Mirror + 50) / 100)), tag, MissionTask.Attack, deed.To), quietly: false);
    }

    /// <summary>Wrecks of the orders before lie around the places of this one. Nobody can use them: they are only there.</summary>
    private void Wear(MissionOrder order)
    {
        var dice = new Random64((ulong)order.Number + 77);
        string[] places = [.. MissionPlan!.Places.Keys];
        for (int n = 0; n < order.Wear * 9; n++)
        {
            int[] at = MissionPlan.Places[places[dice.Next(places.Length)]];
            int cell = Map.CellAt((at[0] + dice.Next(121) - 60) * 1000, (at[1] + dice.Next(121) - 60) * 1000);
            if (Map.Has(cell) && !Map.IsBlocked(cell) && Map.EverOpen(Mover.Land, cell)) Wrecks.Add(new Wreck(Map.CentreX(cell), Map.CentreY(cell), 1, int.MaxValue / 2));
        }
    }
}
