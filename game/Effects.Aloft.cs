using Godot;

namespace TidebreakWars.Game;

// What the air shows of an aircraft: its flame, lines of cloud from its wings, a cone of cloud when it is nearly as fast as sound, and smoke of its tyres.
public partial class Effects
{
    private static readonly Color Cloudy = new(0.93f, 0.96f, 1f);

    /// <summary>The flame of an engine. Call it in every picture.</summary>
    /// <param name="power">0 it only hums, 1 everything it has: then the flame is long and has bright knots in it.</param>
    public void Exhaust(Vector3 place, Vector3 way, float power, float delta, bool near)
    {
        if (delta <= 0) return;
        float long_ = Mathf.Lerp(2.4f, 7.6f, power) * Any(0.94f, 1.06f), blink = delta * 1.4f;
        Add(Kind.Flash, place, -way * long_, Mathf.Lerp(0.38f, 0.66f, power), 0, blink, Colors.White, more: power > 0.5f ? 3 : 2);
        if (power > 0.45f)
        {
            Add(Kind.Light, place - way * 0.3f, Vector3.Zero, 1.1f + 1.1f * power, 0, blink, new Color(1.5f, 0.72f, 0.26f) * (0.30f * power));
            if (near) for (int n = 1; n <= 3; n++) Add(Kind.Light, place - way * (0.9f + n * 1.15f * power), Vector3.Zero, 0.52f - 0.09f * n, 0, blink, new Color(1.5f, 1.35f, 1.9f) * (0.62f * power));
        }
        if (_random.NextSingle() < delta * Mathf.Lerp(9, 22, power)) Add(Kind.Smoke, place - way * (long_ * 0.6f), -way * 3, 0.4f, 0.9f, Any(0.7f, 1.2f), Steam with { A = Mathf.Lerp(0.12f, 0.26f, power) });
    }

    /// <summary>A piece of the thin line that the tip of a wing leaves in wet air or in a hard curve.</summary>
    public void TipLine(Vector3 last, Vector3 here, float strong, float seed, float gone) =>
        Add(Kind.Ribbon, last, here - last, 0.05f + 0.07f * strong, 0.16f, 0.4f + 0.6f * strong, Cloudy with { A = 0.16f + 0.44f * strong }, brake: seed, more: gone);

    /// <summary>For a moment the air around it is so thin that a cone of cloud stands there.</summary>
    /// <param name="size">How wide the cone is, in m.</param>
    public void Cone(Vector3 place, Vector3 way, Vector3 speed, float size)
    {
        Vector3 up = Math.Abs(way.Y) > 0.9f ? Vector3.Right : Vector3.Up, side = way.Cross(up).Normalized(), over = side.Cross(way);
        for (int ring = 0; ring < 3; ring++)
            for (int n = 0, all = Some(9 + 3 * ring); n < all; n++)
            {
                float turn = (n + 0.5f * ring) * Mathf.Tau / all, wide = size * (0.26f + 0.24f * ring);
                Vector3 out_ = side * Mathf.Sin(turn) + over * Mathf.Cos(turn);
                Add(Kind.Smoke, place + out_ * wide - way * ring * size * 0.16f, speed * 0.86f + out_ * 3, size * 0.15f, size * 0.15f, Any(0.28f, 0.42f), Cloudy with { A = 0.34f - 0.07f * ring }, ring * 0.02f, brake: 1.5f);
            }
    }

    /// <summary>Tyres touch the ground: two puffs of blue smoke that stay behind, and a little dust.</summary>
    public void Touches(Vector3 wheel, Vector3 way, float size)
    {
        for (int n = 0, all = Some(9); n < all; n++) Add(Kind.Smoke, wheel + Around(0.15f) - way * n * 0.6f, -way * Any(0, 4) + Vector3.Up * Any(0.6f, 1.8f) + Around(0.7f), 0.6f * size, 2.3f * size, Any(1.1f, 2.1f), new Color(0.88f, 0.90f, 0.95f, 0.8f), n * 0.03f, wheel.Y, 2.4f, 0.3f);
        Add(Kind.Smoke, wheel - way, -way * 2, 0.5f * size, 1.8f * size, 1.3f, DustOf(wheel) with { A = 0.3f }, 0.05f, wheel.Y, 2.6f, 0.2f);
    }

    /// <summary>A small lamp that burns in this picture.</summary>
    public void Burns(Vector3 place, Color colour, float size, float delta) { if (delta > 0) Add(Kind.Light, place, Vector3.Zero, size, 0, delta * 1.4f, colour); }

    /// <summary>The dark line behind one that falls. It stays for seconds, so that one sees from afar how it came down.</summary>
    public void FallLine(Vector3 last, Vector3 here, float size, float seed, float age)
    {
        if (last.DistanceSquaredTo(here) < 0.01f) return;
        Add(Kind.Ribbon, last, here - last, 0.5f * size, 0.9f * size, 3.2f, new Color(0.045f, 0.042f, 0.040f, 0.78f), brake: seed, more: age * 14);
        if (_random.NextSingle() < 0.6f) Add(Kind.Fire, here + Around(0.3f), (here - last) * 4, 0.8f * size, 1.1f * size, Any(0.25f, 0.45f), Colors.White, brake: 1.5f);
    }
}
