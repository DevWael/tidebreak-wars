using Godot;

namespace TidebreakWars.Game;

// Ground that changes in the middle of a match: lava, for now. Every match on a map uses the same landscape, so the old
// heights are kept and come back before the next match begins. The triangles of the ground stay as they are: whoever raises
// the ground draws something over it (LavaModel). What rises here is what everything else asks for: heights, and the shore.
public sealed partial class Landscape
{
    private readonly Dictionary<int, (float Height, Half Slope)> _before = [];
    private bool _raised;
    /// <summary>Counts each change of a height, for whoever remembers what follows from them.</summary>
    public int Changes { get; private set; }

    /// <summary>The number of the point of the painted world at a place of the map, in m.</summary>
    public int PointAt(int x, int z) => (z + Beyond) * Wide + x + Beyond;

    /// <summary>Gives some points another height. The shaders know of it only after <see cref="ShowRaised"/>.</summary>
    public void Raise(int point, float height)
    {
        if (!_before.ContainsKey(point)) _before[point] = (_height[point], Shape[point * 2 + 1]);
        if (_height[point] == height) return;
        (_height[point], Shape[point * 2], _raised) = (height, (Half)height, true);
        Changes++;
    }

    /// <summary>Hands the new heights to the shaders. A map of 2 km has 27 MB of them, so not in every picture.</summary>
    public void ShowRaised()
    {
        if (!_raised) return;
        _raised = false;
        foreach (int point in _before.Keys)
            if (_height[point] != _before[point].Height) Shape[point * 2 + 1] = (Half)Math.Clamp(Math.Max(Math.Abs(_height[point + 2] - _height[point - 2]), Math.Abs(_height[point + 2 * Wide] - _height[point - 2 * Wide])) / 4, 0.02f, 2);
        SendShape();
    }

    /// <summary>The ground is as the map file has it.</summary>
    public void Restore()
    {
        if (_before.Count == 0) return;
        foreach ((int point, (float height, Half slope)) in _before) (_height[point], Shape[point * 2], Shape[point * 2 + 1]) = (height, (Half)height, slope);
        _before.Clear();
        Changes++;
        _raised = false;
        SendShape();
    }

    private void SendShape()
    {
        if (_shapePicture is not ImageTexture picture) return;
        using Image image = Image.CreateFromData(Wide, High, false, Image.Format.Rgh, System.Runtime.InteropServices.MemoryMarshal.AsBytes(Shape.AsSpan()));
        picture.Update(image);
    }
}
