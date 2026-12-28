using Godot;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

public sealed partial class FilmDirector
{
    private const float Room = 5.2f; // m of water that a camera needs to look up at a ship

    /// <summary>A ship goes down before a camera under the sea. Once in a film: the second time it is no wonder any more.</summary>
    private IEnumerable<Try> FromBelow(Actor ship)
    {
        if (ship.Type.Mover != Mover.Ship || Shots.Exists(s => s.Kind == ShotKind.Below)) return [];
        Vector3 foot = ship.At(take.StepOf(ship.Falls));
        float floor = set.TopAt(foot.X, foot.Z, under: true);
        if (set.Level - floor < Room) return [];
        // It floats, and then it goes down as Collapse.cs has it: slowly first.
        Vector3 Look(double tick)
        {
            Vector3 at = ship.At(take.StepOf(Math.Min(tick, ship.Falls)));
            float since = (float)Math.Max(0, tick - ship.Falls) / Tide.TicksPerSecond;
            return at with { Y = Math.Max(floor + 1.5f, set.Level - 0.9f - 0.35f * since) };
        }
        float low = Math.Max(floor + 1.6f, set.Level - 5.5f);
        Vector3 Stands(double tick) => Look(tick) with { Y = low };
        return Around(ShotKind.Below, Look, Stands, ship.Reach, t => (Look(t), ship.Reach), [0, 4], [ship.Reach * 1.5f + 7, ship.Reach * 2 + 10], 1, 0.9f, (52, 48), 16, 2.0f, ship);
    }
}
