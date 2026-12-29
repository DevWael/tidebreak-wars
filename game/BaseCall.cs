using Godot;
using static TidebreakWars.Game.Look;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

/// <summary>
/// The own base is attacked and the player looks elsewhere: at the edge of the picture stands the building that is hit, with an arrow to it. A press goes there.
/// The voice says it once, and whoever plays without sound lost his base and did not know it (docs/player.md). It is no message: it has no words, stands still,
/// and goes when nobody shoots any more or the place is in the picture. Its red is that of the alarms, one at a time.
/// </summary>
public sealed partial class BaseCall(Hud hud) : HudPart(hud)
{
    /// <summary>So many seconds after the last hit it goes.</summary>
    private const double Lasts = 5;
    private const float Half = 34;

    /// <summary>Where it stands now, for the self-test.</summary>
    public Rect2? Box { get; private set; }

    protected override void Paint(Snapshot now)
    {
        Box = null;
        if (now.Winner >= 0 || Battle.Watching || Newest() is not { } alert || Battle.OnScreen(alert.Place)) return;
        // Asked before it has its own area, or it would have to go out of its own way.
        if (Hud.EdgeTo(alert.Place, Half + 24) is not { } edge) return;
        var box = new Rect2(edge.At - edge.Way * 22 - Vector2.One * Half, Vector2.One * Half * 2);
        Box = box;
        bool lit = Hud.Alarms.Lights(AlarmKind.Base);
        Color colour = lit ? Danger : Quiet;
        Look.Part(this, box, new Color(Dark, 0.9f), colour, lit ? 3 : 2);
        int type = alert.Types.Count > 0 ? alert.Types.Keys.Last() : -1;
        if (type >= 0) Photo(this, Battle.Match.World.Types[type], box.Grow(-4), Colors.White, 0.5f); else Icon(this, "attack", box.GetCenter(), 34, colour);
        GoalPanel.Arrow(this, box.GetCenter() + edge.Way * (Half * 1.15f + 24), edge.Way, 15, colour);
        Button(box, _ => Battle.LookAt(new Vector2(alert.Place.X, alert.Place.Z)));
    }

    private Alert? Newest()
    {
        foreach (Alert alert in Battle.Alerts.Newest)
            if (alert.Kind is AlertKind.BaseAttacked or AlertKind.BuildingLost or AlertKind.Capturing && Battle.Alerts.Clock - alert.Last < Lasts) return alert;
        return null;
    }
}
