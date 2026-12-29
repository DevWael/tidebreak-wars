namespace TidebreakWars.Rules;

// The ground below the walking island while it kneels: its cliffs, its peak and what stands on it are closed like the ground under a building.
public sealed partial class Map
{
    /// <summary>The kneeling island as ground: where it is, for whoever draws what stands on it. Null while it stands. It changes no rule.</summary>
    public sealed record IsleGround(int X, int Y, int FaceX, int FaceY)
    {
        /// <summary>How high its ground is over the flats at a place, in mm, or -1 beside it.</summary>
        public int HeightAt(int x, int y)
        {
            long dx = x - X, dy = y - Y;
            if (Math.Abs(dx) > 180_000 || Math.Abs(dy) > 180_000) return -1;
            return IslePlan.HeightAt((int)((dx * FaceY - dy * FaceX) / 1000), (int)((dx * FaceX + dy * FaceY) / 1000));
        }
    }
    public IsleGround? OnIsle { get; internal set; }

    /// <summary>Closes these cells for everything that drives or sails, or opens them again. They have to be the same both times.</summary>
    internal void Wall(List<int> cells, bool on)
    {
        if (cells.Count == 0) return;
        _changed = true;
        foreach (int cell in cells) _blocked[cell] = on;
        var near = new SortedSet<int>();
        int left = Width, right = 0, top = Height, bottom = 0;
        foreach (int cell in cells)
        {
            int x = cell % Width, y = cell / Width;
            (left, right, top, bottom) = (Math.Min(left, x), Math.Max(right, x), Math.Min(top, y), Math.Max(bottom, y));
            for (int dy = -1; dy <= 1; dy++)
                for (int dx = -1; dx <= 1; dx++) if (x + dx >= 0 && x + dx < Width && y + dy >= 0 && y + dy < Height) near.Add((y + dy) * Width + x + dx);
        }
        foreach (int cell in near)
        {
            _tight[cell] += (byte)(on ? 1 : -1);
            foreach (Mover mover in _movers) FindSteps(mover, cell);
        }
        Blocks?.Renew(left - 1, top - 1, right + 1, bottom + 1, _allSteps);
    }
}
