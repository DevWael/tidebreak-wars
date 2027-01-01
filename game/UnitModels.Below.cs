using Godot;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

// Who is under water has nobody on deck, and small lights of ships. docs/ships.md
public partial class UnitModels
{
    private readonly bool[] _shut = new bool[Snapshot.Capacity], _dark = new bool[Snapshot.Capacity];

    /// <summary>How a model stands now.</summary>
    public Transform3D PoseOf(int unit) => _pose[unit];

    /// <param name="shut">Its hatches are shut, and nobody is on deck.</param>
    /// <param name="dark">It shows no lamp.</param>
    public void Shuts(int unit, bool shut, bool dark) => (_shut[unit], _dark[unit]) = (shut, dark);

    /// <summary>A white lamp that burns in this picture.</summary>
    public void Shine(Vector3 at, float size) => _dress.Shine(at, size);
    public void Glimmer(Vector3 at, float size, Color light) => _dress.Shine(at, size, light);
}
