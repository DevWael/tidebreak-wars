using Godot;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

// Who wades, and what frightens the gulls. SeaLife.cs draws it.
public partial class Battle
{
    private SeaLife _seaLife = null!;
    internal SeaLife SeaLife => _seaLife;
    /// <summary>For the self-test: how much mist of the morning lies on the water.</summary>
    internal float Dawn => _terrain.Dawn;
    internal Vector4 CloudShade => _terrain.CloudShade;

    /// <summary>Rings and small waves around soldiers, tanks and walkers in shallow water, and splashes when they are seen from near.</summary>
    private void DrawWading(int i, UnitType type, Vector3 place, float heading, float level, float delta)
    {
        if (Now.Kind[i] is Mover.Ship or Mover.Air or Mover.Fixed || Now.OnIce[i]) return;
        if (place.Y > level + 0.6f) return;
        float deep = level - LandAt(place);
        if (deep is < 0.06f or > 1.6f || !Now.Sees(place)) return;
        bool foot = Now.Kind[i] == Mover.Foot;
        float half = foot ? 1.5f : type.Reach / 1000f * 0.85f, wide = foot ? 1.4f : half * 0.55f, pace = Now.Moving[i] ? 1 : 0;
        _seaLife.Wade(place, heading, level, deep, wide, half, pace * (foot ? 0.45f : 1), i * 0.618f % 1);
        if (pace == 0 || foot || _zoom > 170 || Random.Shared.NextSingle() > delta * 9 || !Camera.IsPositionInFrustum(place)) return;
        Vector3 ahead = new(Mathf.Sin(heading), 0, Mathf.Cos(heading)), side = new Vector3(ahead.Z, 0, -ahead.X) * (Random.Shared.NextSingle() < 0.5f ? 1 : -1);
        _effects.BowSpray(new Vector3(place.X, level + 0.1f, place.Z) + ahead * half * (Random.Shared.NextSingle() < 0.6f ? 0.9f : -0.8f) + side * wide * 0.7f, ahead, side, 0.45f + 0.35f * Math.Min(1, deep));
    }

    // Three ask for the ground under each unit in each picture, one right after the other.
    private (float X, float Z, float Y, int Changes) _landAt = (float.NaN, 0, 0, 0);
    private float LandAt(Vector3 place)
    {
        if (_landAt.X != place.X || _landAt.Z != place.Z || _landAt.Changes != _terrain.Land.Changes) _landAt = (place.X, place.Z, _terrain.Land.HeightAt(place.X, place.Z), _terrain.Land.Changes);
        return _landAt.Y;
    }

    private void EndSea(float level) => _seaLife.End(_focus, _zoom, level, _weather.Now.Strength < 0.3f && (_night?.Dark ?? 0) < 0.6f);
}
