using TidebreakWars.Rules;

/// <summary>A piece of a map in letters, for whoever writes a mission: ground "Great Delta" X1 Y1 X2 Y2 [STEP] in m. "." dry at all times, "," dry only at low water, "~" water only at high water for ships, "=" always deep, "#" a wall or a house, "^" a cliff or a wood where no tank goes, "o" only soldiers.</summary>
internal static class Ground
{
    public static int Show(string[] words)
    {
        var map = new Map(words[0]);
        int[] at = [.. words.Skip(1).Select(int.Parse)];
        int step = at.Length > 4 ? at[4] : 8;
        int flood = Tide.FloodAt + 600;
        Console.Write("      ");
        for (int x = at[0]; x <= at[2]; x += step) Console.Write((x - at[0]) / step % 10 == 0 ? $"{x,-10}" : "");
        Console.WriteLine();
        for (int y = at[1]; y <= at[3]; y += step)
        {
            Console.Write($"{y,5} ");
            for (int x = at[0]; x <= at[2]; x += step)
            {
                int c = map.CellAt(x * 1000, y * 1000);
                bool low = !map.IsClosed(Mover.Land, c, 600), high = !map.IsClosed(Mover.Land, c, flood), foot = !map.IsClosed(Mover.Foot, c, 600);
                Console.Write(!map.Has(c) ? ' ' : map.IsBlocked(c) ? '#' : map.NeverCloses(Mover.Ship, c) ? '=' : low && high ? '.' : low && !map.IsClosed(Mover.Ship, c, flood) ? '~' : low ? ',' : foot ? 'o' : '^');
            }
            Console.WriteLine();
        }
        return 0;
    }
}
