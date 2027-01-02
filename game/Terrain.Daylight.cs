using Godot;

namespace TidebreakWars.Game;

// The light of an ordinary day in a match. Night, dusk, films and photos have their own.
public partial class Terrain
{
    /// <summary>--old-light: the day as it was in 0.28, to compare.</summary>
    private static readonly bool _oldLight = OS.GetCmdlineUserArgs().Contains("--old-light");
    private const float SkyPart = 0.45f; // of the light in the shade that comes from the sky as it is painted; the rest has the one colour of the coast

    /// <summary>
    /// A warm sun, and shade that is cool and never black: the two tell apart what stands and what lies. On open ground the
    /// day is about a tenth brighter than before. It is only another colour of two lamps, so a picture costs nothing more.
    /// </summary>
    private void Daylight(float warm)
    {
        _hour = Warmed(_hour!.Value, warm);
        // A little lower than the map says: longer shadows show the form of what one sees from above. Never so low that woods hide the units behind them.
        Vector3 turn = _sun.RotationDegrees;
        _sun.RotationDegrees = turn with { X = Math.Max(turn.X, -35) };
        _air.AmbientLightSkyContribution = SkyPart;
        _air.AmbientLightColor = Palette.Shade.Lerp(Palette.Dusk, 0.35f * warm);
    }

    private HourLight Warmed(HourLight hour, float warm) => hour with { Sun = hour.Sun * 1.36f, Colour = hour.Colour.Lerp(Palette.Sun, 0.70f * (1 - warm)), Sky = hour.Sky * 1.28f };

    /// <summary>The light in the middle of an ordinary day, and how high the sun stands then.</summary>
    private (HourLight Light, float Pitch) Noon() => (Warmed(new HourLight(Land.Air.SunEnergy, new Color(Land.Air.SunColour), 1, 1, true), 0), Math.Max(Land.Air.Sun?[0] ?? -44, -35));
}
