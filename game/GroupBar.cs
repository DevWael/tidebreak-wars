using Godot;
using static TidebreakWars.Game.Look;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

/// <summary>The control groups above the unit card: number, main type, how many, and their health. A click selects a group, a second one goes there, Shift adds it.</summary>
public sealed partial class GroupBar(Hud hud) : HudPart(hud)
{
    protected override double Rests => 0.05;
    public const int High = 38;
    private const int WideTab = 116;

    /// <summary>The tabs as they are drawn now, for the self-test.</summary>
    public IReadOnlyList<(int Number, Rect2 Box)> Tabs => _tabs;
    private readonly List<(int Number, Rect2 Box)> _tabs = [];
    private int _lastGroup = -1;
    private double _lastClick = -1;

    protected override void Paint(Snapshot now)
    {
        _tabs.Clear();
        Rect2 card = Hud.Part<SelectionPanel>().Card;
        Vector2 at = new(card.Position.X + 8, card.Position.Y - High + 2); // tabs on the edge of the unit card
        for (int n = 1; n <= 10; n++)
        {
            int number = n % 10; // as on the keyboard, the 0 comes last
            if (Battle.GroupMembers(number) is not { Length: > 0 } units) continue;
            var box = new Rect2(at, WideTab, High);
            at.X += WideTab + 6;
            _tabs.Add((number, box));
            bool chosen = Battle.Selected.Count == units.Length && units.All(Battle.Selected.Contains);
            float hit = Mathf.Clamp(1 - (float)units.Min(Battle.SinceHit) / 2, 0, 1);
            bool drowns = Battle.Alerts.Newest.Any(a => a.Kind == AlertKind.TideRisk && a.Units.Overlaps(units));
            bool lit = drowns ? Hud.Alarms.Lights(AlarmKind.Sea) : hit > 0 && (Hud.Alarms.Lights(AlarmKind.Base) || Hud.Alarms.Lights(AlarmKind.Attack));
            Part(this, box, new Color(chosen ? Kit.Lit : Hovers(box) ? Kit.Steel.Lightened(0.08f) : Kit.Steel, 0.95f), Kit.Corner, 1.5f);
            if (lit) DrawRect(box.Grow(-1), new Color(Danger, (drowns ? 0.4f : 0.45f * hit) * (0.6f + 0.4f * Hud.Alarms.Beat)));
            // A group that was just made lights up.
            float made = Battle.GroupMade.Number == number ? Mathf.Clamp(1 - (float)(Battle.Seconds - Battle.GroupMade.At) / 0.9f, 0, 1) : 0;
            if (made > 0) { DrawRect(box.Grow(-1), new Color(Sea, 0.4f * made)); DrawRect(box.Grow((1 - made) * 9), new Color(Sea, made), false, 2); }
            // The key of the group, what they are, and how many.
            if (Pad.InUse) Plain(this, box.Position + new Vector2(9, 27), Pad.OfGroup(number), Kit.Text, Ink, font: Title); else Look.Cap(this, box.Position + new Vector2(6, 2), Pad.OfGroup(number), Kit.Small);
            int main = units.GroupBy(i => now.Type[i]).MaxBy(g => g.Count())!.Key;
            Icon(this, Icons.Of(Battle.Match.World.Types[main]), box.Position + new Vector2(47, 18), 24, Ink);
            Plain(this, box.Position + new Vector2(WideTab - 8, 26), $"×{units.Length}", Kit.Text, Ink, HorizontalAlignment.Right, Title); // no text
            // Once somebody is hurt: the bar is the health of all together, the notch that of the weakest.
            float all = units.Average(i => now.Health[i]), least = units.Min(i => now.Health[i]);
            var bar = new Rect2(box.Position + new Vector2(5, High - 10), WideTab - 10, 6);
            if (all < 0.995f) Bar(this, bar, all, OfHealth(all));
            if (least < all - 0.05f) DrawRect(new Rect2(bar.Position.X + bar.Size.X * least - 1, bar.Position.Y - 1, 2, 8), OfHealth(least));
            if (drowns)
            {
                Vector2 corner = box.Position + new Vector2(64, 13);
                Icon(this, "wave", corner, 18, lit ? Hud.Alarms.Red : Quiet);
            }
            else if (hit > 0)
            {
                Vector2 corner = box.Position + new Vector2(64, 13);
                Icon(this, "attack", corner, 18, lit ? Danger : Quiet);
            }
            Button(box, press =>
            {
                bool again = _lastGroup == number && (press.DoubleClick || Clock - _lastClick < 0.4);
                (_lastGroup, _lastClick) = (number, Clock);
                Battle.PickGroup(number, add: press.ShiftPressed, jump: again);
            }, new Tip(T($"Group {number}"), T("Click: select. Click twice: go there.")));
        }
    }
}
