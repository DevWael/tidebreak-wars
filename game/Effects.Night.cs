using Godot;

namespace TidebreakWars.Game;

public partial class Effects
{
    /// <summary>The lamp at the wing or the mast of something: a short flash.</summary>
    public void Blink(Vector3 place, Color colour) => Add(Kind.Light, place, Vector3.Zero, 0.9f, 0, 0.16f, colour);
}
