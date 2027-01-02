using Godot;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

/// <summary>
/// The area that a weapon of mass destruction can hurt, in the shape of that weapon: circles, a line, or a way with arrows.
/// The same drawing shows what the player aims at and what everybody is warned of.
/// </summary>
public sealed partial class TargetArea(Terrain terrain, Color colour) : Node3D
{
    private readonly List<Spot> _spots = [];

    /// <param name="places">Where it is aimed: see Match.AimAt.</param>
    /// <param name="hits">The tick of the first hit. It decides how high a wave will be.</param>
    /// <param name="moved">Where something that is steered is now.</param>
    /// <param name="left">From 1 to 0: what is left until the first hit. Below 0 there is no clock and no sign.</param>
    public void Show(Power power, IReadOnlyList<Vector3> places, int hits, float level, float strength, float turn, Vector3? moved = null, float left = -1, float yaw = 0)
    {
        bool line = power.Aim is Aim.Line or Aim.Way;
        Vector3[] middles = moved is { } now ? [now] : line ? [places[0]] : [.. places.Distinct()];
        while (_spots.Count < middles.Length) { var spot = new Spot(terrain, Spot.Kind.Target, colour); _spots.Add(spot); AddChild(spot); }
        for (int n = middles.Length; n < _spots.Count; n++) _spots[n].Hide();
        Visible = true;
        if (line)
        {
            var top = new Vector2(1000, 1000);
            if (power.Works == Works.Wave) top = new Vector2(Match.TopOfWave(terrain.Tides, power, hits, 0), Match.TopOfWave(terrain.Tides, power, hits + power.Lasts, power.Length)) / 1000;
            _spots[0].ShowLine(places[0], places[1], power.Aim == Aim.Way, power.Inner / 1000f, power.Outer / 1000f, level, strength, turn, top);
            Sign(0, places[0].Lerp(places[1], power.Aim == Aim.Way ? 0.16f : 0.5f), Math.Clamp(power.Outer / 1000f * 0.62f, 9, 17));
            return;
        }
        // What falls all over a circle has no middle where it is worst.
        float inner = power.Spread > 0 ? 3 : power.Inner / 1000f;
        for (int n = 0; n < middles.Length; n++) _spots[n].Show(middles[n], inner, power.Reach / 1000f, level, strength, turn);
        for (int n = 0; n < middles.Length; n++) Sign(n, middles[n], Math.Clamp(power.Reach / 1000f * 0.30f, 8, 17));

        void Sign(int n, Vector3 at, float size) => _spots[n].Sign(left < 0 ? null : SignOf(power), at, size, yaw, left);
    }

    /// <summary>The white sign that stands for a weapon on its button, on the ground and on the small map.</summary>
    public static string NameOf(Power power) => power.Nuclear ? "nuclear" : power.Id; // no text

    private static readonly Dictionary<int, Texture2D> _signs = [];
    /// <summary>The same with smaller pictures of itself, because it lies flat on the ground far away.</summary>
    private static Texture2D SignOf(Power power)
    {
        if (_signs.TryGetValue(power.Index, out Texture2D? ready)) return ready;
        Image image = Icons.Drawn(Icons.Shape(NameOf(power)), 168), wide = Image.CreateEmpty(192, 192, false, image.GetFormat());
        wide.BlitRect(image, new Rect2I(0, 0, image.GetWidth(), image.GetHeight()), new Vector2I((192 - image.GetWidth()) / 2, (192 - image.GetHeight()) / 2)); // nothing of it touches the edge
        wide.GenerateMipmaps();
        return _signs[power.Index] = ImageTexture.CreateFromImage(wide);
    }
}
