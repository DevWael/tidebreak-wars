using Godot;
using static TidebreakWars.Game.Look;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

/// <summary>The control groups above the unit card: number, main type, how many, and their health. A click selects a group, a second one goes there, Shift adds it.</summary>
public sealed partial class GroupBar(Hud hud) : HudPart(hud)
{
    public const int High = 38;
    private const int WideTab = 92;

    /// <summary>The tabs as they are drawn now, for the self-test.</summary>
    public IReadOnlyList<(int Number, Rect2 Box)> Tabs => _tabs;
    private readonly List<(int Number, Rect2 Box)> _tabs = [];
    private int _lastGroup = -1;
    private double _lastClick = -1;

    protected override void Paint(Snapshot now)
    {
        _tabs.Clear();
        Rect2 card = Hud.Part<SelectionPanel>().Card;
        Vector2 at = new(card.Position.X, card.Position.Y - High - 8);
        for (int n = 1; n <= 10; n++)
        {
            int number = n % 10; // as on the keyboard, the 0 comes last
            if (Battle.GroupMembers(number) is not { Length: > 0 } units) continue;
            var box = new Rect2(at, WideTab, High);
            at.X += WideTab + 6;
            _tabs.Add((number, box));
            bool chosen = Battle.Selected.Count == units.Length && units.All(Battle.Selected.Contains);
            float hit = Mathf.Clamp(1 - (float)units.Min(Battle.SinceHit) / 2, 0, 1);
            Part(this, box, new Color(Hovers(box) ? new Color("1c3543") : Back, 0.92f), chosen ? Good : Line, chosen ? 2 : 1);
            if (hit > 0) DrawRect(box.Grow(-1), new Color(Danger, 0.45f * hit * (0.6f + 0.4f * Mathf.Sin((float)Clock * 16))));
            // A group that was just made lights up.
            float made = Battle.GroupMade.Number == number ? Mathf.Clamp(1 - (float)(Battle.Seconds - Battle.GroupMade.At) / 0.9f, 0, 1) : 0;
            if (made > 0) { DrawRect(box.Grow(-1), new Color(Good, 0.4f * made)); DrawRect(box.Grow((1 - made) * 9), new Color(Good, made), false, 2); }
            Plain(this, box.Position + new Vector2(9, 24), $"{number}", 21, chosen ? Good : Gold, font: Title);
            int main = units.GroupBy(i => now.Type[i]).MaxBy(g => g.Count())!.Key;
            Icon(this, Icons.Of(Battle.Match.World.Types[main]), box.Position + new Vector2(37, 16), 23, Ink);
            Plain(this, box.Position + new Vector2(WideTab - 8, 23), $"{units.Length}", 18, Ink, HorizontalAlignment.Right, Strong);
            // The bar is the health of all together, the notch that of the weakest.
            float all = units.Average(i => now.Health[i]), least = units.Min(i => now.Health[i]);
            var bar = new Rect2(box.Position + new Vector2(6, High - 8), WideTab - 12, 4);
            Bar(this, bar, all, OfHealth(all));
            if (least < all - 0.05f) DrawRect(new Rect2(bar.Position.X + bar.Size.X * least - 1, bar.Position.Y - 2, 2, 8), OfHealth(least));
            if (Battle.Alerts.Newest.Any(a => a.Kind == AlertKind.TideRisk && a.Units.Overlaps(units)))
            {
                Vector2 corner = box.Position + new Vector2(WideTab - 6, 0);
                DrawCircle(corner, 11, Dark, true, -1, true);
                Icon(this, "wave", corner, 15, Clock % 0.6 < 0.3 ? Danger : Sea);
            }
            else if (hit > 0)
            {
                Vector2 corner = box.Position + new Vector2(WideTab - 6, 0);
                DrawCircle(corner, 11, Dark, true, -1, true);
                Icon(this, "attack", corner, 15, Danger);
            }
            Button(box, press =>
            {
                bool again = _lastGroup == number && (press.DoubleClick || Clock - _lastClick < 0.4);
                (_lastGroup, _lastClick) = (number, Clock);
                Battle.PickGroup(number, add: press.ShiftPressed, jump: again);
            }, new Tip($"Group {number}", "Click selects it, a second click goes there, Shift adds it."));
        }
    }
}
