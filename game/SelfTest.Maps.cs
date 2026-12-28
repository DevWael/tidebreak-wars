using Godot;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

public partial class SelfTest
{
    /// <summary>Which maps can be chosen, and which start places a small match gets on a large one.</summary>
    private async Task CheckMaps()
    {
        Check("only big maps can be chosen, and the others are still there", MatchChoice.Open.Length >= 4 && MatchChoice.Open.All(m => m.Starts.Length > 2 && !m.Practice) && MatchChoice.Maps.Any(m => m.Title == Map.WaddenSea));
        foreach (MapPlan plan in MatchChoice.Open)
        {
            MatchChoice.SetMap(plan.Title);
            int places = plan.Starts.Length;
            var ways = new Places(new Map(plan.Title), 1);
            var map = new Map(plan.Title);
            foreach (bool bases in new[] { false, true })
            {
                MatchChoice.SetBases(bases);
                (int One, int Other)[] near = MatchChoice.PairsOf(plan.Title, bases);
                string what = $"{plan.Title}, {(bases ? "bases" : "vents")}";
                int[][] seats = [.. Enumerable.Range(1, 60).Select(seed => MatchChoice.Setup((ulong)seed).Players.Select(p => p.Start ?? -1).ToArray())];
                int[] seconds = [.. near.Select(n => ways.TimeTo(n.One - 1, false, map.Home(n.Other - 1, Mover.Land)) / 16 / Tide.TicksPerSecond)];
                Check($"{what}: one against one starts one to two minutes apart, or a little more; up to four in a race for vents", seconds.Length > 0 && seconds.All(s => s >= 60 && s <= (bases ? 140 : 240)), string.Join(" ", seconds));
                Check($"{what}: the seed chooses among all these places, on both sides", near.All(n => seats.Any(s => s[0] == n.One - 1 && s[1] == n.Other - 1) && seats.Any(s => s[1] == n.One - 1 && s[0] == n.Other - 1))
                    && seats.All(s => near.Any(n => s.Order().SequenceEqual(new[] { n.One - 1, n.Other - 1 }.Order()))));
            }
            MatchChoice.Arrange(0, 1, 1);
            int[][] fours = [.. Enumerable.Range(1, 60).Select(seed => MatchChoice.Setup((ulong)seed).Players.Select(p => p.Start ?? -1).ToArray())];
            bool Beside(int a, int b) => Math.Abs(a - b) is 1 || Math.Abs(a - b) == places - 1;
            Check($"{plan.Title}: two against two, allies beside each other", MatchChoice.Many && MatchChoice.Rows[plan.Title].Length > 0 && fours.All(s => s.Distinct().Count() == 4 && s.Min() >= 0 && s.Max() < places && Beside(s[0], s[1]) && Beside(s[2], s[3])));
            MatchChoice.Arrange(0, 1);
            Check($"{plan.Title}: the rules deal out the places of other matches", MatchChoice.Setup(3).Players.All(p => p.Start == null));
            MatchChoice.Arrange(1);
        }
        MatchChoice.SetBases(true);
        MatchChoice.SetMap(Map.WaddenSea);
        MatchChoice.LoadAgain();
        Check("a saved choice of a small map becomes the first big one", MatchChoice.Map == MatchChoice.FirstMap);
        MatchChoice.SetMap(Map.WaddenSea); // the rest of the test knows this land
        main.ShowStart();
        await Frames(3);
    }
}
