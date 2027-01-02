using Godot;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

// Where the ray of the lighthouse meets the ground: it cuts on behind its target, the ground along its way glows and bursts one piece after the other, and its current runs off to all sides.
// Only for the eye: the rules know the one shot. docs/giants-two.md.
public partial class Battle
{
    private const float Before = 14, Behind = 26; // m along its way that are cut, before and behind what it hits

    private void RayBurns(Vector3 from, Vector3 to, Color colour)
    {
        Vector3 way = (to - from) with { Y = 0 };
        if (way.LengthSquared() < 1) return;
        way = way.Normalized();
        Vector3 begin = On(to - way * Before), end = On(to + way * Behind);
        float now = Now.Tick / (float)Tide.TicksPerSecond;
        if (BedAt(to.X, to.Z) > WaterLevel - 0.3f) Strikes.Marks.Tear(begin, end, 5.5f, now, 0.6f, 15);
        for (int n = 0; n < 9; n++)
        {
            float far = n / 8f;
            Vector3 at = On(begin.Lerp(end, far));
            bool wet = BedAt(at.X, at.Z) < WaterLevel - 0.3f;
            double wait = 0.06 + 0.045 * n;
            if (wet)
            {
                // Water boils along its way.
                _plumes.Puff(Plumes.Of.Spray, at, Vector3.Up * (13 - 6 * far), 2.6f, 2.4f, 1.5f, Plumes.Foam, 0, (float)wait, brake: 0.7f);
                _plumes.Puff(Plumes.Of.Smoke, at, Vector3.Up * 6, 2.6f, 3.2f, 3.4f, new Color(0.86f, 0.90f, 0.94f, 0.55f), 2, (float)wait + 0.1f);
                continue;
            }
            _plumes.Puff(Plumes.Of.Blast, at + Vector3.Up * 1.5f, Vector3.Up * (9 - 4 * far), 3.4f - 1.4f * far, 1.6f, 0.9f, Plumes.Soot with { A = 0.5f }, 2, (float)wait);
            _plumes.Scatter(at, 1.6f, 13, 3, Clods, 0.6f, 0.8f, (float)wait);
        }
        Soon(0.05, () =>
        {
            for (int n = 0; n < 6; n++)
            {
                float turn = n * 1.047f + to.X;
                _effects.Lightning(to + Vector3.Up * 3, On(to + new Vector3(Mathf.Sin(turn), 0, Mathf.Cos(turn)) * (11 + 5 * (n % 3))) + Vector3.Up * 0.6f, 0.9f, 2);
            }
            _effects.Glow(to + Vector3.Up * 2, 34, colour * 0.8f, 0.35f);
            _effects.Glow(to + Vector3.Up * 2, 13, new Color(2.2f, 2.3f, 2.5f), 0.5f);
        });
        Shock.Send(to, 0.09f);
        Quake(to, 0.4f);
        _plumes.Pillar(to + Vector3.Up, 1.5f, 13, 0.5f, 0.6f, 4, new Color(0.60f, 0.66f, 0.74f));
    }
}
