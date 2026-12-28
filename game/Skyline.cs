using Godot;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

/// <summary>
/// How high everything on a map is: ground, trees, houses and buildings, one number for each four metres. The camera of the first and of
/// the last minute asks it, so that it flies through nothing and sees what it looks at. FilmSet does the same for a film, where only a
/// part of the map counts and what moves is known.
/// </summary>
public sealed class Skyline
{
    private const float Cell = 4;
    private readonly float[] _top;
    private readonly int _wide, _high;
    private readonly Landscape _land;
    public readonly float Level;

    /// <param name="level">Of the sea, in m.</param>
    /// <param name="buildings">Where they stand, how far they go to each side, and their highest point, in m.</param>
    public Skyline(Landscape land, float level, IEnumerable<(Vector3 Place, float Half, float Top)> buildings)
    {
        (_land, Level, _wide, _high) = (land, level, (int)(land.MapWide / Cell) + 1, (int)(land.MapHigh / Cell) + 1);
        _top = new float[_wide * _high];
        Parallel.For(0, _high, row =>
        {
            for (int column = 0; column < _wide; column++)
            {
                float most = level;
                for (int n = 0; n < 4; n++) most = Math.Max(most, land.HeightAt((column + 0.25f + 0.5f * (n % 2)) * Cell, (row + 0.25f + 0.5f * (n / 2)) * Cell));
                _top[row * _wide + column] = most;
            }
        });
        foreach (Landscape.Thing thing in land.Things)
        {
            (float half, float tall) = Flora.Of(land.Id, thing) is (string kind, float large) ? (PlantShapes.Of(kind).Wide * large * 0.4f, PlantShapes.Of(kind).High * large) : (3.5f * thing.Size, Tall(thing.Name) * thing.Size);
            if (tall > 1.5f) Stand(thing.X, thing.Z, half, land.HeightAt(thing.X, thing.Z) - thing.Sink + tall);
        }
        foreach ((Vector3 place, float half, float top) in buildings) Stand(place.X, place.Z, half, top);
    }

    // The models themselves may only be asked by the main thread, and a few metres more do no harm here.
    private static float Tall(string name) => name == "stone" ? 1 : new[] { "light", "tower", "mill", "mast", "citadel", "keep", "drum", "watch", "bastion", "apartments", "crane" }.Any(name.Contains) ? 24 : 9;

    private void Stand(float x, float z, float half, float top)
    {
        for (int row = Math.Max(0, (int)((z - half) / Cell)); row <= Math.Min(_high - 1, (int)((z + half) / Cell)); row++)
            for (int column = Math.Max(0, (int)((x - half) / Cell)); column <= Math.Min(_wide - 1, (int)((x + half) / Cell)); column++)
                _top[row * _wide + column] = Math.Max(_top[row * _wide + column], top);
    }

    public float TopAt(float x, float z)
    {
        int column = (int)(x / Cell), row = (int)(z / Cell);
        return x < 0 || z < 0 || column >= _wide || row >= _high ? Math.Max(Level, _land.HeightAt(x, z)) : _top[row * _wide + column];
    }

    /// <summary>Whether nothing stands between two places.</summary>
    /// <param name="spare">How near to the second one it no longer matters, in m: the thing itself stands there.</param>
    public bool Sees(Vector3 eye, Vector3 place, float spare)
    {
        Vector3 way = place - eye;
        float far = way.Length();
        for (float at = 3; at < far - spare; at += 3)
            if (eye + way * (at / far) is var here && here.Y < TopAt(here.X, here.Z)) return false;
        return true;
    }
}
