using Godot;
using static TidebreakWars.Game.Look;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

/// <summary>The latest news at the left. A click shows the place and selects the units it is about, a right-click takes it away. An arrow at the edge of the screen points to what just happened out of sight.</summary>
public sealed partial class AlertList(Hud hud) : HudPart(hud)
{
    private const int Most = 5, High = 40, WideCard = 400;
    private const double Stays = 14;

    /// <summary>The cards as they are drawn now, for the self-test.</summary>
    public IReadOnlyList<(Alert Alert, Rect2 Box)> Cards => _cards;
    private readonly List<(Alert Alert, Rect2 Box)> _cards = [];

    protected override void Paint(Snapshot now)
    {
        _cards.Clear();
        double clock = Battle.Alerts.Clock;
        float y = Hud.Part<ScorePanel>().Bottom + 12;
        foreach (Alert alert in Battle.Alerts.Newest.Where(a => clock - a.Last < Stays || a == Battle.Alerts.Shown).OrderBy(a => a.Kind == AlertKind.TideRisk ? 0 : 1).Take(Most))
        {
            float age = (float)(clock - alert.Born), old = (float)(clock - alert.Last);
            float strength = alert == Battle.Alerts.Shown ? 1 : Mathf.Clamp((float)(Stays - old) / 1.5f, 0, 1), slide = 1 - Mathf.Clamp(age / 0.18f, 0, 1);
            var box = new Rect2(16 - slide * 60, y, WideCard, High);
            y += High + 6;
            _cards.Add((alert, box));
            bool hot = Hovers(box);
            Part(this, box, new Color(Back, (hot ? 0.96f : 0.84f) * strength), new Color(hot || alert == Battle.Alerts.Shown ? Ink : Line, (hot ? 0.6f : 0.35f) * strength));
            // New bad news flashes for a moment.
            if (!alert.Good && age < 1.6f && age % 0.4f < 0.2f) DrawRect(box, new Color(alert.Colour, 0.30f));
            DrawRect(new Rect2(box.Position, 4, High), new Color(alert.Colour, strength));
            Icon(this, alert.Icon, box.Position + new Vector2(24, High / 2f), 21, new Color(alert.Colour, strength));
            float room = WideCard - 96;
            int size = 18;
            while (size > 13 && Wide(alert.Text, size) > room) size--;
            Plain(this, box.Position + new Vector2(44, 26), alert.Text, size, new Color(Ink, strength));
            string ago = old < 2 ? "now" : $"{(int)old} s";
            Plain(this, box.Position + new Vector2(WideCard - 12, 26), ago, 15, new Color(Quiet, strength), HorizontalAlignment.Right);
            Button(box, press => { if (press.ButtonIndex == MouseButton.Right) Battle.Alerts.Drop(alert); else Battle.LookInto(alert); });
        }
        PointTheWay(clock);
    }

    /// <summary>An arrow at the edge for the newest bad news that is not on the screen.</summary>
    private void PointTheWay(double clock)
    {
        Alert? alert = Battle.Alerts.Newest.FirstOrDefault(a => !a.Good && clock - a.Last < 6);
        if (alert == null) return;
        Vector3 place = alert.Place;
        bool behind = Battle.Camera.IsPositionBehind(place);
        Vector2 middle = Size / 2, at = Battle.Camera.UnprojectPosition(place);
        if (!behind && new Rect2(Vector2.Zero, Size).HasPoint(at)) return;
        Vector2 way = (behind ? middle - at : at - middle).Normalized();
        // On an oval, clear of the panels in the corners.
        Vector2 edge = middle + way * new Vector2(middle.X - 390, middle.Y - 210);
        float beat = 0.6f + 0.4f * Mathf.Sin((float)Clock * 7);
        Vector2 side = way.Orthogonal();
        Vector2[] arrow = [edge + way * 34, edge + side * 14, edge + way * 8, edge - side * 14];
        DrawPolyline([.. arrow, arrow[0]], new Color(0, 0, 0, 0.6f), 6, true);
        DrawColoredPolygon(arrow, new Color(alert.Colour, beat));
        DrawCircle(edge - way * 22, 17, new Color(Dark, 0.85f), true, -1, true);
        Icon(this, alert.Icon, edge - way * 22, 20, new Color(alert.Colour, beat));
    }
}
