using Godot;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

// Ember: where the ground of a base has torn open, a thin breath of steam rises, and at night it glows. A building closes the crack. See LandPlan.Base.cs.
public partial class Battle
{
    private bool[]? _closed; // of each crack: somebody has built on it
    private double _nextClosed;

    private void DrawHome(float delta)
    {
        foreach (Vector3 spring in _terrain.Land.Worked.Springs) if (_zoom < 260 && OnView(spring, 8) && (Fog == null || Fog.Bares(spring))) _effects.Breathe(spring, 2 * delta);
        IReadOnlyList<Vector3> fires = _terrain.Land.Worked.Fires;
        if (fires.Count == 0) return;
        _closed ??= new bool[fires.Count];
        if (_clock >= _nextClosed || _clock < _nextClosed - 2)
        {
            _nextClosed = _clock + 1;
            Array.Clear(_closed);
            for (int i = 0; i < Now.Count; i++)
            {
                if (!Now.Alive[i] || Now.Kind[i] != Mover.Fixed) continue;
                float reach = Match.World.Types[Now.Type[i]].Reach / 1000f + 6;
                for (int n = 0; n < fires.Count; n++) if (new Vector2(fires[n].X - Now.Place[i].X, fires[n].Z - Now.Place[i].Z).LengthSquared() < reach * reach) _closed[n] = true;
            }
        }
        if (_zoom > 260) return;
        for (int n = 0; n < fires.Count; n++) if (Burns(n) && OnView(fires[n], 6)) _effects.Breathe(fires[n], delta);
    }

    private void LightHome(NightView night)
    {
        IReadOnlyList<Vector3> fires = _terrain.Land.Worked.Fires;
        for (int n = 0; n < fires.Count; n++)
            if (night.Shows(fires[n], 16) && Burns(n)) night.Glow(fires[n], 15, Steam * (0.62f + 0.07f * Mathf.Sin((float)_clock * 1.7f + n)));
    }

    private bool Burns(int n) => _closed?[n] != true && (Fog == null || Fog.Bares(_terrain.Land.Worked.Fires[n]));
}
