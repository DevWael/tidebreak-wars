using TidebreakWars.Rules;

namespace TidebreakWars.Saves;

/// <summary>A ship that went down, so that its wreck can lie on the floor of the sea to the end of the match. No rule knows of it: docs/under-sea.md.</summary>
/// <param name="X">Where, in mm.</param>
/// <param name="FaceX">The way of its bow.</param>
/// <param name="Seed">Decides how it broke and how it lies.</param>
/// <param name="Known">The sides that know of it, one bit for each.</param>
public sealed record Sunk(int Type, byte Team, byte Player, int X, int Y, int FaceX, int FaceY, int Seed, int Unit, int Tick, long Known);

/// <summary>Writes down every ship that sinks, for replays: they jump to another moment, and what sank before it must lie there.</summary>
/// <param name="before">Those that are known already, when it does not begin with the match.</param>
public sealed class SunkList(IEnumerable<Sunk>? before = null)
{
    private readonly List<Sunk> _all = [.. before ?? []];

    /// <summary>After each tick of the match that runs ahead, on its thread.</summary>
    public void Note(Match match)
    {
        World world = match.World;
        foreach (Event happened in world.Events)
        {
            if (happened.Kind != EventKind.Destroyed || world.Kind[happened.Unit] != Mover.Ship || world.TypeOf(happened.Unit).IsSnare) continue; // nets are no ships
            int unit = happened.Unit;
            long known = 0;
            for (int side = 0; side < Math.Min(64, world.Views.Count); side++) if (world.Views[side].Notices(happened)) known |= 1L << side;
            // One that is known from before is not counted twice. The screen may have written it down a tick later.
            lock (_all) if (!_all.Exists(s => s.Unit == unit && Math.Abs(s.Tick - world.Tick) <= 2)) _all.Add(new Sunk(world.Type[unit], world.Team[unit], world.Player[unit], world.X[unit], world.Y[unit], world.FaceX[unit], world.FaceY[unit], SeedOf(unit, world.Tick), unit, world.Tick, known));
        }
    }

    public static int SeedOf(int unit, int tick) => unit * 7919 + tick;

    /// <summary>Those that lie there at a moment.</summary>
    public Sunk[] Until(int tick) { lock (_all) return [.. _all.Where(s => s.Tick <= tick)]; }
}
