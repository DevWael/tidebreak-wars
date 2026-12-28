namespace TidebreakWars.Rules;

/// <summary>How a sharp battle is played in a test: with its trick, in the way that everybody tries first, or not at all.</summary>
public enum SharpWay : byte { Trick, Plain, Nothing }

/// <summary>Plays the sharp battles, for tests and pictures. Each has a script of its own in SharpPilot.Scripts.cs.</summary>
/// <param name="late">So many seconds it only looks: a person has to see first what there is.</param>
public sealed partial class SharpPilot(Match match, SharpWay way, int late = 0)
{
    private const int Second = Tide.TicksPerSecond;
    private World World => match.World;
    private Map Map => World.Map;
    private int Now => World.Tick / Second;
    private bool Trick => way == SharpWay.Trick;
    private readonly Dictionary<string, int> _once = [];

    /// <summary>Before each step. It thinks once a second.</summary>
    public void Think()
    {
        if (way == SharpWay.Nothing || match.Winner >= 0 || match.Mission == null || World.Tick % Second != 0 || Now < late) return;
        Play(match.MissionPlan!.Id);
    }

    // ---- Small words for the scripts ----

    private int[] All(string tag) => match.UnitsOf(tag);
    private int[] Own(params string[] types) => [.. Enumerable.Range(0, World.Count).Where(i => World.Alive[i] && World.Player[i] == 0 && !World.IsAboard(i) && World.Kind[i] != Mover.Fixed && (types.Length == 0 || types.Contains(World.TypeOf(i).Id)))];
    private int[] Theirs(params string[] types) => [.. Enumerable.Range(0, World.Count).Where(i => World.Alive[i] && World.Team[i] == 1 && (types.Length == 0 || types.Contains(World.TypeOf(i).Id)))];
    private int Cell(int x, int y) => Map.CellAt(x * 1000, y * 1000);
    private int Place(string name) => match.PlaceOf(name);
    private int Far(int i, int cell) => Numbers.Sqrt(Map.Between(World.CellOf(i), cell)) / 1000;
    private int Apart(int i, int j) => Numbers.Sqrt(World.DistanceBetween(i, j)) / 1000;
    private void Give(OrderKind kind, int cell, params int[] units) { if (units.Length > 0) match.Give(new Command(0, kind, cell, -1, [.. units.Select(World.IdOf)])); }
    private void Queue(OrderKind kind, int cell, params int[] units) { if (units.Length > 0) match.Give(new Command(0, kind, cell, -1, [.. units.Select(World.IdOf)], Queue: true)); }
    private void At(int target, params int[] units) { if (units.Length > 0) match.Give(new Command(0, OrderKind.Attack, -1, World.IdOf(target), [.. units.Select(World.IdOf)])); }
    private void Hold(Stance stance, params int[] units) { if (units.Length > 0) match.Give(new Command(0, OrderKind.SetStance, (int)stance, -1, [.. units.Select(World.IdOf)])); }

    /// <summary>True the first time it is asked with a name, and again after so many seconds.</summary>
    private bool Once(string name, int again = int.MaxValue / 40)
    {
        if (_once.TryGetValue(name, out int last) && Now - last < again) return false;
        _once[name] = Now;
        return true;
    }

    /// <summary>Sends those who are not there and have nothing to do.</summary>
    private void Go(OrderKind kind, int cell, int near, params int[] units) => Give(kind, cell, [.. units.Where(i => World.Order[i] == OrderKind.None && World.Aim[i] < 0 && Far(i, cell) > near)]);
}
