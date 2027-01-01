using Godot;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

// Who rides goes his own way after his squad, and wind comes from under a skirt. Part of --only=weight.
public partial class SelfTest
{
    private void CheckWays(UnitModels units, Catalogue types, Camera3D camera, float dt)
    {
        UnitType bikes = types.All.First(t => t.Id == "wind-rider"), skiff = types.All.First(t => t.Id == "skiff-lancer");
        float pace = bikes.Speed * Tide.TicksPerSecond / 1000f, farthest = 0, sharpest = 0, left = 0, near = 9;
        var squad = new Vector3(-10, 0, 0);
        var was = new List<(Vector3 Wheel, Vector3 Way, float Pace, float Hard)>();
        // Ahead, straight back on the same way, and then it stands: the hardest that a squad can ask of them.
        for (int n = 0; n < 30 * 7; n++)
        {
            bool moves = n is >= 30 and < 120;
            if (moves) squad.X += (n < 75 ? 1 : -1) * pace * dt;
            units.Begin(camera, dt);
            units.Draw(6, bikes, 0, 0, squad, Basis.Identity, n < 75 ? Mathf.Pi / 2 : -Mathf.Pi / 2, null, moves ? 1 : 0, 0, bikes.Figures, (_, _) => 0);
            units.End();
            var now = units.BikesOf(6, bikes).ToList();
            foreach ((Vector3 wheel, Vector3 way, float speed, _) in now) (farthest, left) = (Math.Max(farthest, wheel.DistanceTo(squad)), n == 209 ? Math.Max(left, speed) : left);
            if (now.Count == 2 && was.Count == 2)
                for (int k = 0; k < 2; k++) sharpest = Math.Max(sharpest, now[k].Way.AngleTo(was[k].Way) / dt);
            if (now.Count == 2) near = Math.Min(near, now[0].Wheel.DistanceTo(now[1].Wheel));
            was = now;
        }
        float ends = was.Count == 2 ? was.Max(w => w.Wheel.DistanceTo(squad)) : 99;
        Check("bikes ride around in a curve when their squad turns back, stay near it and near nobody's wheels, and stand still beside it in the end", sharpest is > 1 and < 4.2f && farthest < 14 && near > 0.7f && ends < 5 && left < 0.1f,
            $"{sharpest:F1} rad/s, at most {farthest:F1} m away, {near:F1} m from each other, {ends:F1} m at the end at {left:F2} m/s");

        float full = 0, empty = 1;
        for (int n = 0; n < 30 * 6; n++)
        {
            units.Begin(camera, dt);
            units.Draw(7, skiff, 0, 0, new Vector3(0, 0, Math.Clamp((n - 30) * 0.3f, 0, 12)), Basis.Identity, 0, null, 0, 0);
            units.End();
            if (n is > 30 and < 70) full = Math.Max(full, units.SkirtOf(7));
            empty = units.SkirtOf(7);
        }
        Check("the skirt of a hovercraft fills when it goes and sinks when it stands", full > 0.9f && empty < 0.1f, $"{full:F2}, then {empty:F2}");
    }
}
