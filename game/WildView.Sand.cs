using Godot;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

// A wall of sand goes over the whole map: a front of clouds as high as a tower that roll over each other. Behind it the air is
// full of sand: WeatherView draws that.
public sealed partial class WildView
{
    /// <summary>The wall of sand for the weather: where it goes, and where its front and its back are along that way, in m. Null: none.</summary>
    public (Vector2 Way, float Front, float Back)? WallAt(float tick)
    {
        foreach (Seen seen in _all)
        {
            if (seen.One.Kind != WildKind.Sand || tick < seen.One.From - 20 * Tide.TicksPerSecond || tick > seen.One.Until) continue;
            (int X, int Y, int Tick)[] way = seen.One.Way;
            var goes = new Vector2(Math.Sign(way[^1].X - way[0].X), Math.Sign(way[^1].Y - way[0].Y));
            float front = new Vector2(way[0].X, way[0].Y).Dot(goes) / 1000 + (tick - seen.One.From) * Upheaval.SandSpeed / 1000f;
            return (goes, front, front - Upheaval.SandDeep / 1000f);
        }
        return null;
    }

    private void DrawSand(Seen seen, float now, Vector3 focus)
    {
        if (WallAt(now * Tide.TicksPerSecond) is not var (goes, front, _)) return;
        Vector2 side = goes.Orthogonal();
        float along = new Vector2(focus.X, focus.Z).Dot(goes), across = new Vector2(focus.X, focus.Z).Dot(side), far = front - along;
        seen.Heart = new Vector3(focus.X, 0, focus.Z) + new Vector3(goes.X, 0, goes.Y) * far;
        if (Math.Abs(far) > 420) return;
        // Each cloud keeps its place in the wall. It rises at the front, falls over and is born again at the foot.
        const float wide = 15, reach = 330;
        int first = Mathf.FloorToInt((across - reach) / wide), last = Mathf.CeilToInt((across + reach) / wide), layers = Math.Max(5, Some(14));
        for (int c = first; c <= last; c++)
            for (int k = 0; k < layers; k++)
            {
                int n = c * 41 + k * 7 + 4096;
                float life = 9 + 5 * Luck(n, 0.31f), age = (now / life + Luck(n, 0.77f)) % 1, high = k / (float)layers;
                float bulge = 26 * (Luck(c, 0.41f) - 0.5f) + 18 * Mathf.Sin(c * 0.35f + 1);
                float up = 3 + 62 * high * (0.75f + 0.5f * Luck(c, 0.13f)) + 9 * age, back = bulge - 60 * high * high - 8 - 38 * Luck(n, 0.07f) * (1 - 0.5f * high) + 13 * Mathf.Sin(age * Mathf.Pi);
                Vector2 at = goes * (front + back) + side * ((c + Luck(n, 0.59f) - 0.5f) * wide);
                float ground = Math.Max(0, _terrain.Land.HeightAt(at.X, at.Y)), size = 12 + 12 * Luck(n, 0.23f) + 4 * age;
                Color sand = new Color(0.36f, 0.185f, 0.070f).Lerp(new Color(0.86f, 0.545f, 0.265f), Mathf.Clamp(0.15f + 0.75f * high + 0.35f * (Luck(n, 0.9f) - 0.5f), 0, 1));
                float shown = Mathf.SmoothStep(reach, reach - 60, Math.Abs(at.Dot(side) - across));
                _ash.Cloud(new Vector3(at.X, ground + up, at.Y), size, sand with { A = 0.95f * shown * Mathf.SmoothStep(0, 0.12f, age) * Mathf.SmoothStep(1, 0.72f, age) }, Luck(n, 0.67f), n + now * 0.25f * (Luck(n, 0.4f) - 0.2f), 0, 0.85f);
            }
        // Behind the crest it hangs lower and lower, until it is only haze.
        for (int n = 0, all = Some(110); n < all; n++)
        {
            float age = (now / 16 + Luck(n, 0.19f)) % 1, deep = 40 + 210 * Luck(n, 0.53f);
            Vector2 at = goes * (front - deep) + side * (across + (Luck(n, 0.83f) - 0.5f) * 2 * reach);
            float ground = Math.Max(0, _terrain.Land.HeightAt(at.X, at.Y));
            _ash.Cloud(new Vector3(at.X, ground + 6 + 34 * Mathf.Exp(-deep / 90) + 8 * age, at.Y), 24 + 16 * Luck(n, 0.37f), new Color(0.80f, 0.50f, 0.245f, 0.62f * Mathf.Exp(-deep / 190) * Mathf.SmoothStep(0, 0.2f, age) * Mathf.SmoothStep(1, 0.6f, age)), Luck(n, 0.71f), n + now * 0.05f, 0, 0.25f);
        }
        // Thin sand runs ahead over the ground.
        for (int n = 0, all = Some(90); n < all; n++)
        {
            float age = (now / 2.8f + Luck(n, 0.21f)) % 1;
            Vector2 at = goes * (front + 14 + 46 * age) + side * (across + (Luck(n + (int)(now / 2.8f + Luck(n, 0.21f)) * 17, 0.61f) - 0.5f) * 2 * reach);
            float ground = Math.Max(0, _terrain.Land.HeightAt(at.X, at.Y));
            _ash.Cloud(new Vector3(at.X, ground + 2 + 3 * age, at.Y), 5 + 7 * age, new Color(0.62f, 0.45f, 0.27f, 0.42f * Mathf.SmoothStep(0, 0.2f, age) * Mathf.SmoothStep(1, 0.4f, age)), Luck(n, 0.4f), n, 0, 0.2f);
        }
    }
}
