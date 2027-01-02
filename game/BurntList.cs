using TidebreakWars.Rules;

namespace TidebreakWars.Game;

/// <summary>
/// Writes down where great blows burn the ground, for replays: they jump to another moment, and what fell before it must be seen there.
/// It follows the match that runs ahead, on its thread, as SunkList does for ships. Only for the eye: docs/great-moments.md.
/// </summary>
public sealed class BurntList
{
    /// <param name="X">In mm, like Y.</param>
    /// <param name="Size">How far the last rays reach, in m.</param>
    public readonly record struct Place(int Tick, int X, int Y, float Size, float Hot);

    private readonly List<Place> _all = [];
    private readonly Dictionary<int, (int X, int Y)> _beams = [];

    /// <summary>How wide and how hot a big weapon burns the ground, for each of its hits. Nothing for one that only leaves small marks.</summary>
    public static (float Size, float Hot)? Of(Power power) => power.Works switch
    {
        Works.Hits when power.Aim == Aim.Line => (power.Outer / 1000f * 1.25f, 0.8f),
        Works.Hits when power.Spread > 0 => null,
        Works.Hits => (power.Outer / 1000f * 1.12f, power.Shots > 1 ? 0.5f : 1), // the missiles of the submarine glow for a moment, then white ash comes down on them
        Works.Shells => (power.Outer / 1000f * 1.2f, 0.8f),
        Works.Beam => (power.Inner / 1000f * 2.3f, 0.5f),
        _ => null,
    };
    /// <summary>How far a beam goes until it burns the next place, in m.</summary>
    public const float Between = 11;
    /// <summary>The dock out of which a giant gets up.</summary>
    public static (float Size, float Hot) OfDock(UnitType giant) => (46, giant.Army == "nato" ? 0 : 1);

    /// <summary>After each tick.</summary>
    public void Note(Match match)
    {
        World world = match.World;
        int tick = world.Tick;
        foreach (Strike strike in match.Strikes)
        {
            if (Of(strike.Power) is not var (size, hot)) continue;
            if (strike.Power.Works == Works.Beam)
            {
                if (tick < strike.Hits || tick > strike.Ends || _beams.TryGetValue(strike.Number, out var last) && Math.Sqrt(Math.Pow(last.X - strike.X, 2) + Math.Pow(last.Y - strike.Y, 2)) < Between * 1000) continue;
                _beams[strike.Number] = (strike.X, strike.Y);
                Add(new Place(tick, strike.X, strike.Y, size, hot));
            }
            else for (int n = strike.Landed.Count - 1; n >= 0 && strike.Landed[n].Tick >= tick - 1; n--) Add(new Place(strike.Landed[n].Tick, strike.Landed[n].X, strike.Landed[n].Y, size, hot));
        }
        foreach (Event happened in world.Events)
        {
            if (happened.Kind == EventKind.GiantWakes) { (float size, float hot) = OfDock(world.Types[happened.Other]); Add(new Place(tick, world.X[happened.Unit], world.Y[happened.Unit], size, hot)); }
            else if (happened.Kind == EventKind.Destroyed && world.TypeOf(happened.Unit).Role == Role.Command) Add(new Place(tick, world.X[happened.Unit], world.Y[happened.Unit], 40, 1));
        }
    }

    private void Add(Place place) { lock (_all) if (!_all.Contains(place)) _all.Add(place); }

    /// <summary>Those that are there at a moment, the oldest first.</summary>
    public Place[] Until(int tick) { lock (_all) return [.. _all.Where(p => p.Tick <= tick)]; }
}
