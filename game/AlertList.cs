using Godot;
using static TidebreakWars.Game.Look;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

/// <summary>The latest news at the left. A click shows the place and selects the units it is about, a right-click takes it away. An arrow at the edge of the screen points to what just happened out of sight.</summary>
public sealed partial class AlertList(Hud hud) : HudPart(hud)
{
    private const int Most = 3, High = 29, WideCard = 336;
    private const double Stays = 12, StaysShort = 6; // seconds; short for good news and for what is usual in a fight

    /// <summary>The cards as they are drawn now, for the self-test.</summary>
    public IReadOnlyList<(Alert Alert, Rect2 Box)> Cards => _cards;
    private readonly List<(Alert Alert, Rect2 Box)> _cards = [];

    protected override void Paint(Snapshot now)
    {
        _cards.Clear();
        double clock = Battle.Alerts.Clock;
        float y = Hud.LeftBottom + 12;
        // What is usual in a fight has one quiet card for each kind: the newest.
        var usual = new HashSet<AlertKind>();
        foreach (Alert alert in Battle.Alerts.Newest.Where(a => a == Battle.Alerts.Shown || clock - a.Last < StayOf(a) && !IsOver(a) && (!Usual(a) || usual.Add(a.Kind))).OrderBy(a => a.Kind == AlertKind.TideRisk ? 0 : a.Good ? 4 : Heavy(a) ? 1 : a.Kind == AlertKind.Attacked ? 3 : 2).Take(Most))
        {
            float age = (float)(clock - alert.Born), old = (float)(clock - alert.Last);
            float strength = alert == Battle.Alerts.Shown ? 1 : Mathf.Clamp((float)(StayOf(alert) - old) / 1.5f, 0, 1), slide = 1 - Mathf.Clamp(age / 0.18f, 0, 1);
            // The gravest news is the largest, and it stands first.
            bool heavy = Heavy(alert), first = heavy && _cards.Count == 0;
            float high = first ? High + 6 : High;
            var box = new Rect2(16 - slide * 60, y, WideCard, high);
            y += high + 4;
            _cards.Add((alert, box));
            bool hot = Hovers(box);
            // Bad news has a coloured card, good news a quiet one.
            // Grave news has a touch of red, the rest only a line at its side.
            Color back = heavy ? Dark.Lerp(alert.Colour, 0.2f) : Back;
            Part(this, box, new Color(back, (hot ? 0.98f : heavy ? 0.94f : 0.72f) * strength), new Color(hot || alert == Battle.Alerts.Shown ? Ink : heavy ? alert.Colour : Line, (hot ? 0.8f : heavy ? 0.7f : 0.25f) * strength), 1);
            // Grave news flashes twice.
            if (heavy && age < 0.8f && age % 0.4f < 0.2f) DrawRect(box, new Color(alert.Colour, 0.30f));
            DrawRect(new Rect2(box.Position, 3, high), new Color(alert.Colour, strength));
            bool named = Sides.Many && alert.Side >= 0;
            if (named) Sides.Draw(this, box.Position + new Vector2(19, high / 2f), first ? 9 : 7.5f, alert.Side, strength);
            else Icon(this, Battle.Alerts.IconOf(alert), box.Position + new Vector2(19, high / 2f), first ? 20 : 16, new Color(alert.Colour, strength));
            string ago = old < 2 ? "now" : $"{(int)old} s";
            bool jumps = alert == Battle.Alerts.Next(Battle.Seconds);
            string key = Keys.Short(Act.LastEvent);
            float side = jumps ? CapWide(key, 13, 80) : Wide(ago, 14), room = WideCard - 50 - side;
            int size = first ? 17 : 15;
            while (size > Least && Wide(alert.Text, size, Strong) > room) size--;
            Plain(this, box.Position + new Vector2(35, high / 2 + size * 0.34f), alert.Text, size, new Color(heavy ? Colors.White : new Color("d6e4ea"), strength), font: heavy ? Strong : Letters);
            // The key that goes there, or how old it is.
            if (jumps) Cap(this, new Vector2(box.End.X - side - 9, box.GetCenter().Y - 11.5f), key, 13, 80);
            else Plain(this, new Vector2(box.End.X - 12, box.GetCenter().Y + 5), ago, 14, new Color(Quiet, strength), HorizontalAlignment.Right);
            Button(box, press => { if (press.ButtonIndex == MouseButton.Right) Battle.Alerts.Drop(alert); else Battle.LookInto(alert); });
        }
        PointTheWay(clock);
    }

    /// <summary>Something is gone or will be: more than a skirmish.</summary>
    private static bool Heavy(Alert alert) => alert.Kind is AlertKind.BuildingLost or AlertKind.VentLost or AlertKind.BaseAttacked or AlertKind.Strike or AlertKind.EnemyPower or AlertKind.TideRisk or AlertKind.Capturing or AlertKind.AllyOut;

    /// <summary>What happens all the time in a fight.</summary>
    private static bool Usual(Alert alert) => alert.Kind is AlertKind.Lost or AlertKind.Attacked or AlertKind.Drowned;

    private static double StayOf(Alert alert) => alert.Good || Usual(alert) ? StaysShort : Stays;

    /// <summary>A shortage that is over is no news any more.</summary>
    private bool IsOver(Alert alert) => alert.Kind == AlertKind.NoMoney && Battle.Base?.Jobs.Any(j => j.State == JobState.NoMoney) != true || alert.Kind == AlertKind.NoPower && Battle.Base?.LowPower != true;

    /// <summary>An arrow at the edge for the newest bad news that is not on the screen.</summary>
    private void PointTheWay(double clock)
    {
        Alert? alert = Battle.Alerts.Newest.FirstOrDefault(a => !a.Good && a.Kind is not (AlertKind.NoMoney or AlertKind.NoPower or AlertKind.Lost) && clock - a.Last < 6); // a shortage has no place
        if (alert == null) return;
        Vector3 place = alert.Place;
        bool behind = Battle.Camera.IsPositionBehind(place);
        Vector2 middle = Size / 2, at = Battle.Camera.UnprojectPosition(place);
        if (!behind && new Rect2(Vector2.Zero, Size).HasPoint(at)) return;
        Vector2 way = (behind ? middle - at : at - middle).Normalized();
        // At the edge of the view, or of the panel that stands there.
        float reach = Math.Min((middle.X - 52) / Math.Max(0.001f, Math.Abs(way.X)), (middle.Y - 52) / Math.Max(0.001f, Math.Abs(way.Y)));
        while (reach > 160 && Hud.IsUnderPanel(new Rect2(middle + way * reach - Vector2.One * 46, Vector2.One * 92))) reach -= 14;
        Vector2 edge = middle + way * reach;
        float beat = 0.85f + 0.15f * Mathf.Sin((float)Clock * 7);
        Vector2 side = way.Orthogonal();
        Vector2[] arrow = [edge + way * 34, edge + side * 14, edge + way * 8, edge - side * 14];
        DrawPolyline([.. arrow, arrow[0]], new Color(0, 0, 0, 0.6f), 6, true);
        DrawColoredPolygon(arrow, new Color(alert.Colour, beat));
        DrawCircle(edge - way * 22, 17, new Color(Dark, 0.85f), true, -1, true);
        Icon(this, Battle.Alerts.IconOf(alert), edge - way * 22, 20, new Color(alert.Colour, beat));
    }
}
