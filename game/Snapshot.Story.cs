using Godot;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

/// <summary>A gun of a mission that sees nothing in a storm: where it stands and how far it shoots, in m.</summary>
public readonly record struct Watcher(Vector3 Place, float Reach, bool Blind);

// What the player sees of the third campaign besides the units.
public sealed partial class Snapshot
{
    /// <summary>Guns of the others that go by the weather.</summary>
    public Watcher[] Watchers { get; private set; } = [];
    /// <summary>The lamp of a giant that sleeps is out.</summary>
    public bool IsDark { get; private set; }

    private void ReadStory(Match match)
    {
        IsDark = match.Mission?.Dark == true;
        World world = match.World;
        Watchers = match.Mission == null ? [] : [.. match.BlindGuns().Where(i => world.Team[i] != _own).Select(i => new Watcher(OnGround(world.Map, world.CellOf(i)), world.TypeOf(i).Range / 1000f + 2, match.IsBlinded(i)))];
    }
}
