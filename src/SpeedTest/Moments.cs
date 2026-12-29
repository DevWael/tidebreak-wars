using TidebreakWars.Rules;

/// <summary>
/// "film ... moments": where a camera at the usual height would have the most to show, for tools/twelve.sh. A view is 240 x 130 m. For each kind of moment the
/// best ones are told, at least 50 seconds apart: a fight on land, at sea, at the shore, a march, a giant among small ones, a grown base.
/// </summary>
internal static class Moments
{
    private const int Every = 100, Wide = 120_000, High = 65_000, Grid = 40_000;
    private static readonly Dictionary<string, List<(int Worth, int Tick, int X, int Y, string Words)>> _best = [];

    public static void Look(Match match)
    {
        World w = match.World;
        if (w.Tick % Every != 0) return;
        int[] all = [.. Enumerable.Range(0, w.Count).Where(i => w.Alive[i])];
        int level = w.Map.Clock.Level(w.Tick);
        foreach (var spot in all.Where(i => w.Kind[i] != Mover.Air).Select(i => (X: w.X[i] / Grid, Y: w.Y[i] / Grid)).Distinct())
        {
            int x = spot.X * Grid + Grid / 2, y = spot.Y * Grid + Grid / 2;
            int[] seen = [.. all.Where(i => Math.Abs(w.X[i] - x) < Wide && Math.Abs(w.Y[i] - y) < High)];
            int Count(Func<int, bool> which) => seen.Count(which);
            bool Fixed(int i) => w.Kind[i] == Mover.Fixed;
            int own = Count(i => !Fixed(i) && w.Team[i] == 0), other = Count(i => !Fixed(i) && w.Team[i] != 0), fires = Count(i => w.Aim[i] >= 0), ships = Count(i => w.Kind[i] == Mover.Ship), houses = Count(i => Fixed(i) && w.Team[i] == 0);
            int moves = Count(i => !Fixed(i) && w.Team[i] == 0 && w.IsMoving(i)), giants = Count(i => w.TypeOf(i).IsGiant);
            bool wet = w.Map.CellAt(x, y) is >= 0 and var c && w.Map.Has(c) && w.Map.Ground[c] < level;
            string words = $"{own} own and {other} others, {fires} aim, {ships} ships, {houses} own buildings, {moves} own on the way, {giants} giants, sea {level / 1000.0:F1} m, {match.World.Sky.At(w.Tick).Kind}";
            int fight = Math.Min(own, other) * 2 + fires;
            Note("land", ships == 0 && houses < 4 ? fight : 0); Note("sea", Math.Min(Count(i => w.Kind[i] == Mover.Ship && w.Team[i] == 0), Count(i => w.Kind[i] == Mover.Ship && w.Team[i] != 0)) * 5 + fires);
            Note("shore", ships > 1 && ships * 3 < own + other && houses < 6 ? fight : 0); Note("march", other == 0 && houses < 3 ? moves : 0); Note("giant", giants > 0 ? fight : 0); Note("base", houses * 3 + own - other);
            void Note(string kind, int worth)
            {
                if (worth < 12) return;
                var list = _best.TryGetValue(kind, out var known) ? known : _best[kind] = [];
                int near = list.FindIndex(b => w.Tick - b.Tick < 1000 && Math.Abs(b.X - x) + Math.Abs(b.Y - y) < 200_000);
                if (near >= 0) { if (list[near].Worth < worth) list[near] = (worth, w.Tick, x, y, words); }
                else list.Add((worth, w.Tick, x, y, words));
            }
        }
    }

    public static void Print()
    {
        foreach (var (kind, list) in _best)
            foreach (var one in list.OrderByDescending(b => b.Worth).Take(5)) Console.WriteLine($"  {kind,-6} {one.Worth,4}  tick={one.Tick} at={one.X / 1000},{one.Y / 1000}  {one.Words}");
    }
}
