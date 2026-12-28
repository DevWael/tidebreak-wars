namespace TidebreakWars.Rules;

// Battles 7 to 12.
public sealed partial class SharpPilot
{
    // Guns that stand in the sea do not shoot: wait for that, then fly.
    private void Airships()
    {
        int[] ships = All("airships"), main = All("main");
        if (main.Length == 0) return;
        if (Trick && !_once.ContainsKey("go") && All("flak").Any(i => !World.IsStopped(i))) return;
        // Without the sea: around the field, to where only the last guns reach.
        if (!Trick && Once("go"))
        {
            foreach ((int x, int y) in new[] { (790, 1040), (880, 1000), (1010, 1000), (1110, 1040), (1165, 1110) }) Queue(OrderKind.Move, Cell(x, y), ships);
            return;
        }
        _once.TryAdd("go", Now);
        At(main[0], [.. ships.Where(i => World.Order[i] == OrderKind.None)]);
    }
}
