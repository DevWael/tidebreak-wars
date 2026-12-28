using Godot;
using static TidebreakWars.Game.Look;

namespace TidebreakWars.Game;

/// <summary>Guns that go by the weather: the ground that they can hit has a red edge. In a storm the edge is faint, because they see nothing.</summary>
public sealed partial class GunEdges(Hud hud) : HudPart(hud)
{
    private const int Around = 72;

    /// <summary>How many guns are drawn, and how many of them see, for the self-test.</summary>
    public (int All, int See) Guns { get; private set; }

    protected override void Paint(Snapshot now)
    {
        Watcher[] all = now.Winner >= 0 ? [] : now.Watchers;
        Guns = (all.Length, all.Count(w => !w.Blind));
        foreach (Watcher gun in all)
        {
            if (Battle.SignAt(gun.Place) is not { } middle || !new Rect2(Vector2.Zero, Size).Grow(1200).HasPoint(middle)) continue;
            Color edge = gun.Blind ? new Color(0.85f, 0.75f, 0.6f, 0.22f) : new Color(Danger, 0.72f + 0.2f * Mathf.Sin((float)Clock * 3));
            Vector2? before = null;
            for (int n = 0; n <= Around; n++)
            {
                Vector2 way = Vector2.FromAngle(n * Mathf.Tau / Around) * gun.Reach;
                var at = new Vector3(gun.Place.X + way.X, 0, gun.Place.Z + way.Y);
                // Several guns beside each other have one edge together.
                bool inside = false;
                foreach (Watcher other in all) if (other != gun && new Vector2(at.X - other.Place.X, at.Z - other.Place.Z).Length() < other.Reach - 0.5f) { inside = true; break; }
                Vector2? point = inside ? null : Battle.SignAt(Battle.OnLand(at.X, at.Z));
                if (before is { } from && point is { } to) { DrawLine(from, to, new Color(Dark, edge.A * 0.5f), 7, true); DrawLine(from, to, edge, gun.Blind ? 2 : 3.4f, true); }
                before = point;
            }
        }
    }
}
