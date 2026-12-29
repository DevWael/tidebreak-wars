using TidebreakWars.Rules;
using Xunit;

namespace TidebreakWars.Rules.Tests;

/// <summary>Which ground hangs together is found in one sweep. Here it is found again by walking from cell to cell, and both must give the same numbers.</summary>
public class RegionTests
{
    [Theory]
    [InlineData(Map.WaddenSea)]
    [InlineData("Storm Coast")]
    [InlineData("Coral Isles")]
    [InlineData("New Coast 1.81025")]
    public void The_sweep_finds_the_same_pieces_as_a_walk(string title)
    {
        var map = new Map(title);
        foreach (Mover mover in new[] { Mover.Land, Mover.Hover, Mover.Ship, Mover.Foot })
        {
            var walked = new int[map.Cells];
            var next = new Queue<int>();
            int pieces = 0;
            for (int start = 0; start < map.Cells; start++)
            {
                if (walked[start] != 0 || !map.EverOpen(mover, start) || map.IsBarred(mover, start)) continue;
                walked[start] = ++pieces;
                next.Enqueue(start);
                while (next.TryDequeue(out int cell))
                {
                    int x = cell % map.Width, y = cell / map.Width;
                    if (x > 0) Visit(cell, cell - 1);
                    if (x < map.Width - 1) Visit(cell, cell + 1);
                    if (y > 0) Visit(cell, cell - map.Width);
                    if (y < map.Height - 1) Visit(cell, cell + map.Width);
                }
            }
            for (int cell = 0; cell < map.Cells; cell++) if (walked[cell] != map.Region(mover, cell)) Assert.Fail($"{title}, {mover}: cell {cell} is in piece {map.Region(mover, cell)} and not in {walked[cell]}");
            Assert.True(pieces > 0);

            void Visit(int from, int to)
            {
                if (walked[to] != 0 || !map.EverOpen(mover, to) || !map.CanStep(mover, from, to)) return; // nobody has built anything here
                walked[to] = pieces;
                next.Enqueue(to);
            }
        }
    }
}
