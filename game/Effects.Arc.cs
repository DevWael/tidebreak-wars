using Godot;

namespace TidebreakWars.Game;

public partial class Effects
{
    /// <summary>A spark of a coil that waits: thin, crooked, gone at once. It hurts nobody. docs/air-sea-guns.md</summary>
    public void Arc(Vector3 from, Vector3 to)
    {
        if (!InView(from)) return;
        Vector3 way = to - from, last = from;
        for (int n = 1; n <= 4; n++)
        {
            Vector3 next = n == 4 ? to : from + way * (n / 4f) + Around(0.22f * way.Length());
            Add(Kind.Bolt, last, (next - last) * 1.05f, 0.34f, 0, 0.13f, Azure);
            last = next;
        }
        Glares(Glare.Crooked, to, 1.1f, Azure);
        Add(Kind.Light, from + way / 2, Vector3.Zero, 2.4f, 0, 0.16f, Azure * 0.45f);
    }
}
