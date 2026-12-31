using Godot;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

// The weather comes over the map with a face that one sees: the wind before the rain throws up dust over the land and spray over the sea along one long line, and the
// birds fly up in front of it. Lightning of the weather goes down somewhere in the view, never beside a unit, so nobody takes it for a weapon. Only for the eye.
public partial class Battle
{
    private float _gusts;
    private double _fled = -100;

    private void DrawStorm(float delta)
    {
        if (delta <= 0) return;
        if (_weather.Face is { } face)
        {
            var way = new Vector3(face.Way.X, 0, face.Way.Y);
            float ahead = face.At - 20 - new Vector2(_focus.X, _focus.Z).Dot(face.Way), wide = Math.Min(190, 40 + 1.3f * _zoom);
            if (Math.Abs(ahead) < wide)
            {
                for (_gusts = Math.Min(14, _gusts + delta * 170); _gusts > 1; _gusts--)
                {
                    float across = _plumes.Any(-wide, wide);
                    Vector3 at = _focus + way * (ahead + 9 * Mathf.Sin(across * 0.045f) + 5 * Mathf.Sin(across * 0.13f + 1) + _plumes.Any(-5, 5)) + new Vector3(-way.Z, 0, way.X) * across;
                    if (at.X < 0 || at.Z < 0 || at.X > _terrain.Land.MapWide || at.Z > _terrain.Land.MapHigh) continue;
                    float bed = BedAt(at.X, at.Z);
                    if (bed > WaterLevel - 0.2f) _effects.Front(at with { Y = bed }, way, 1.5f, 0.8f);
                    else if (_plumes.Any(0, 1) < 0.3f) _effects.Tear(at with { Y = WaterLevel }, way, true);
                }
                if (ahead > -40 && _clock > _fled + 60) { _fled = _clock; _seaLife.Scare(_focus + way * (ahead + 30), 80); }
            }
        }
        if (_weather.Strikes is >= 0 and var number) GoesDown(new Random(number));
    }

    private void GoesDown(Random luck)
    {
        for (int tries = 0; tries < 12; tries++)
        {
            float turn = luck.NextSingle() * Mathf.Tau, far = Math.Min(110, 0.7f * _zoom) * Mathf.Sqrt(0.08f + 0.92f * luck.NextSingle());
            Vector3 at = On(_focus + new Vector3(Mathf.Sin(turn), 0, Mathf.Cos(turn)) * far);
            if (at.X < 5 || at.Z < 5 || at.X > _terrain.Land.MapWide - 5 || at.Z > _terrain.Land.MapHigh - 5 || StandsBeside(at, 16)) continue;
            bool wet = at.Y < WaterLevel;
            at.Y = Math.Max(at.Y, WaterLevel);
            _effects.Lightning(at + new Vector3(luck.NextSingle() * 24 - 12, 62, luck.NextSingle() * 24 - 12), at, 1.8f, 3);
            if (wet) _plumes.Surge(at, Vector3.Right, 0.6f); else if (Now.Knows(at)) Strikes.Marks.Burn(StrikeMarks.Kind.Heat, at, 3.2f, Now.Tick / (float)Tide.TicksPerSecond, 40);
            return;
        }
    }

    private bool StandsBeside(Vector3 at, float near)
    {
        for (int i = 0; i < Now.Count; i++) if (Now.Alive[i] && new Vector2(Now.Place[i].X - at.X, Now.Place[i].Z - at.Z).LengthSquared() < near * near) return true;
        return false;
    }
}
