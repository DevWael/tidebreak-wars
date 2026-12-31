using Godot;

namespace TidebreakWars.Game;

// The light of an ordinary day in a match. Night, dusk, films and photos have their own.
public partial class Terrain
{
    /// <summary>--old-light: the day as it was in 0.28, to compare.</summary>
    private static readonly bool _oldLight = OS.GetCmdlineUserArgs().Contains("--old-light");
    private static readonly Color Gold = new(1f, 0.83f, 0.56f), Shade = new(0.50f, 0.62f, 0.84f);

    /// <summary>
    /// A warm sun, and shade that is cool and never black: the two tell apart what stands and what lies. On open ground the
    /// day is about a tenth brighter than before. It is only another colour of two lamps, so a picture costs nothing more.
    /// </summary>
    private void Daylight(float warm)
    {
        Color sun = _hour!.Value.Colour;
        _hour = _hour.Value with { Sun = _hour.Value.Sun * 1.36f, Colour = sun.Lerp(Gold, 0.70f * (1 - warm)), Sky = _hour.Value.Sky * 1.28f };
        // A little lower than the map says: longer shadows show the form of what one sees from above. Never so low that woods hide the units behind them.
        Vector3 turn = _sun.RotationDegrees;
        _sun.RotationDegrees = turn with { X = Math.Max(turn.X, -35) };
        _air.AmbientLightSkyContribution = 0.45f;
        _air.AmbientLightColor = Shade;
    }
}
