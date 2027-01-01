using Godot;

namespace TidebreakWars.Game;

/// <summary>
/// The shock waves of large blasts. The two strongest of the moment are known to all shaders: trees and reeds bend away as
/// the front runs past them and swing back (plant.gdshader), and a ridge with foam runs over the sea (water.gdshader).
/// It follows the clock of the match.
/// </summary>
public static class Shock
{
    private const int Most = 2;
    private const float Swings = 3.2f; // seconds that a tree goes on swinging after the front has passed
    private record struct Wave(Vector3 Place, float Size, float Age, bool On);
    private static readonly Wave[] _waves = new Wave[Most];
    private static readonly string[] _air = ["shock_one", "shock_two"], _sea = ["shock_one_sea", "shock_two_sea"];
    private static bool _any;

    /// <summary>How far the front in the air has run after some seconds, in m, for a blast of this size.</summary>
    public static float Run(float size, float age) => Speed(size) * age + 8 * size;
    private static float Speed(float size) => 60 + 90 * Math.Min(1, size);
    /// <summary>How far it can be felt, in m.</summary>
    public static float Reach(float size) => 330 * Mathf.Sqrt(size);

    /// <summary>A blast sends its shock over land and sea. Call it once for each blast that the player sees.</summary>
    /// <param name="size">1 for the nuclear missile, about 0.3 for a large building, 0.15 for a ship, 0.06 for a heavy bomb.</param>
    /// <param name="hot">Whether it sets fire to things.</param>
    public static void Send(Vector3 place, float size, bool hot = true)
    {
        if (Fresh.Count < 24) Fresh.Add((place, size, hot));
        size = Mathf.Clamp(size, 0.02f, 1.4f);
        // It takes the place of the weaker one, if that is not stronger than itself.
        int least = Left(_waves[0]) <= Left(_waves[1]) ? 0 : 1;
        if (Left(_waves[least]) <= size) _waves[least] = new Wave(place, size, 0, true);
    }

    /// <summary>Those that nobody has felt yet: Battle.Felt.cs takes them.</summary>
    public static readonly List<(Vector3 Place, float Size, bool Hot)> Fresh = [];

    /// <summary>How far the ridge in the sea has run after some seconds, in m.</summary>
    public static float Swims(float size, float age) => Math.Clamp(age / SeaLasts(size), 0, 1) is var part ? Reach(size) * 0.85f * (1 - (1 - part) * (1 - part)) : 0;

    private static float Left(Wave wave) => wave.On ? wave.Size * Mathf.Clamp(1 - wave.Age / Lasts(wave.Size), 0, 1) : 0;
    private static float Lasts(float size) => Math.Max(Reach(size) / Speed(size) + Swings, SeaLasts(size));
    private static float SeaLasts(float size) => 1.4f + 7.3f * Mathf.Sqrt(size);

    /// <summary>Call it for every picture.</summary>
    /// <param name="delta">Seconds of the match since the last one.</param>
    public static void Show(float delta)
    {
        bool any = false;
        for (int n = 0; n < Most; n++)
        {
            ref Wave wave = ref _waves[n];
            if (!wave.On) continue;
            wave.Age += delta;
            if (wave.Age > Lasts(wave.Size)) { wave.On = false; continue; }
            any = true;
            Tell(n, wave);
        }
        if (!any && !_any) return;
        for (int n = 0; n < Most; n++) if (!_waves[n].On) Tell(n, default);
        _any = any;
    }

    /// <summary>A new match begins.</summary>
    public static void Clear()
    {
        Fresh.Clear();
        for (int n = 0; n < Most; n++) { _waves[n] = default; Tell(n, default); }
        _any = false;
    }

    private static void Tell(int n, Wave wave)
    {
        // The wave in the sea is slower than the one in the air, and slows down more.
        float part = wave.On ? wave.Age / SeaLasts(wave.Size) : 1, ring = Reach(wave.Size) * 0.85f * (1 - (1 - part) * (1 - part)), wide = 3 + 9 * Mathf.Sqrt(wave.Size);
        float high = wave.On && part < 1 ? Mathf.Min(1, 0.30f + 0.8f * Mathf.Sqrt(wave.Size)) * Mathf.Pow(1 - part, wave.Size > 0.5f ? 1 : 1.7f) * Mathf.SmoothStep(0, 0.06f, part) : 0;
        // In the shader: place x and z, how far the front has run, how strong it is where it begins; the same for the sea, with how wide the ridge is, and the speed in the air.
        RenderingServer.GlobalShaderParameterSet(Telling.Name(_air[n]), new Vector4(wave.Place.X, wave.Place.Z, wave.On ? Run(wave.Size, wave.Age) : 0, wave.On ? Mathf.Min(1, 0.25f + 0.85f * Mathf.Sqrt(wave.Size)) : 0));
        RenderingServer.GlobalShaderParameterSet(Telling.Name(_sea[n]), new Vector4(ring, wide, high, Speed(wave.Size)));
    }
}
