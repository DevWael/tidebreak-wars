using Godot;
using static TidebreakWars.Game.Look;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

/// <summary>A small plate above each vent: its name, who holds it, and who is taking it.</summary>
public sealed partial class VentLabels(Hud hud) : HudPart(hud)
{
    /// <summary>Where the plates stand now. The lines at the mouse keep clear of them.</summary>
    public IReadOnlyList<Rect2> Boxes => _boxes;
    private readonly List<Rect2> _boxes = [];
    /// <summary>What it says of each vent in sight, for the self-test.</summary>
    public IReadOnlyDictionary<int, string> Said => _said;
    private readonly Dictionary<int, string> _said = [];
    private readonly Dictionary<int, (int Owner, double Since)> _held = [];
    /// <summary>For so long the plate stands there when a vent has a new owner.</summary>
    private const double Told = 5;

    protected override void Paint(Snapshot now)
    {
        _boxes.Clear();
        _said.Clear();
        for (int v = 0; v < now.Owner.Length; v++)
        {
            if (!now.Found[v]) continue;
            Vector3 foot = Battle.VentPlace(v), place = foot + Vector3.Up * (now.Contested[v] || now.Capture[v] is > 0 and < 1 ? 46 : 34); // room for the units that fight for it
            if (!Hud.Sight.See(place, out Vector2 at) || !Hud.Sight.See(foot + Vector3.Up * 6, out Vector2 ground)) continue;
            if (!new Rect2(Vector2.Zero, Size).HasPoint(ground)) continue; // a vent out of sight needs no name
            int owner = now.Owner[v];
            Color colour = owner < 0 ? Ink : Sides.Colour(owner);
            float capture = now.Capture[v];
            int taker = now.Taker[v];
            bool changes = capture > 0 && !(owner == taker && capture >= 1);
            string name = T(Battle.Match.World.Map.Vents[v].Name).Caps();
            string state = now.Contested[v] ? T("Contested") : changes ? taker == Sides.Own ? T("You are taking it") : T($"{Sides.Enemy(taker)} is taking it") : owner == Sides.Own ? T("Yours") : owner < 0 ? T("Free") : Sides.Many ? Sides.FullName(owner) : T("Enemy");
            int shown = Sides.Many ? changes ? taker : owner : -1; // whose sign stands in front of the words
            _said[v] = state;
            // Its plate is there under the mouse, with Alt, and while something happens to it. Else the light and the small map say enough.
            if (!_held.TryGetValue(v, out var held) || held.Owner != owner) _held[v] = held = (owner, _held.ContainsKey(v) ? Clock : -100);
            bool words = Battle.ShowsNames(foot, Match.VentRadius / 1000f);
            if (!changes && !now.Contested[v] && Clock - held.Since > Told && !words) continue;
            if (!words) name = state = ""; // then the sign and the bar say enough
            float low = Language.IsEnglish ? 0 : 5; // letters with more above and below their line
            float wide = !words ? 64 : Math.Max(Wide(name, Kit.Small, Title), Wide(state, Kit.Mark) + (shown >= 0 ? 18 : 0)) + 46;
            var box = new Rect2(at.X - wide / 2, at.Y - 30, wide, words ? (changes || now.Contested[v] ? 52 : 44) + low : changes || now.Contested[v] ? 48 : 40);
            // The whole name stays on the screen, and never half under a panel.
            box.Position = box.Position.Clamp(new Vector2(8, 8), Size - box.Size - new Vector2(8, 8));
            if (Hud.IsUnderPanel(box)) continue;
            _boxes.Add(box);
            DrawLine(new Vector2(box.GetCenter().X, box.End.Y), ground, new Color(colour, 0.6f), 2, true);
            Color edge = now.Contested[v] ? Gold : colour;
            Part(this, box, new Color(Dark, 0.80f), new Color(edge, owner < 0 && !now.Contested[v] ? 0.35f : 0.85f), 1.4f);
            Corners(this, box);
            Icon(this, "vent", new Vector2(box.Position.X + (words ? 18 : wide / 2), box.Position.Y + (words ? 21 : 19)), 25, owner < 0 ? new Color(Ink, 0.55f) : colour);
            Plain(this, box.Position + new Vector2(35, 19), name, Kit.Small, Ink, font: Title);
            if (shown >= 0) Sides.Draw(this, box.Position + (words ? new Vector2(42, 30.5f + low) : new Vector2(11, 11)), 5.5f, shown);
            Plain(this, box.Position + new Vector2(shown >= 0 ? 53 : 35, 36 + low), state, Kit.Mark, now.Contested[v] ? Gold : Quiet);
            if (!changes && !now.Contested[v]) continue;
            // The bar fills towards the side that is taking the vent.
            var bar = new Rect2(box.Position.X + 6, box.End.Y - 9, wide - 12, 5);
            DrawRect(bar, new Color(1, 1, 1, 0.14f));
            if (taker < 0) continue; // two armies came in the same moment, and nobody has begun to take it
            if (Sides.Many) { DrawRect(bar with { Size = new Vector2(bar.Size.X * capture, 5) }, Sides.Colour(taker)); continue; }
            if (taker == Sides.Own) capture = -capture;
            float middle = bar.GetCenter().X, half = bar.Size.X / 2;
            DrawRect(capture < 0 ? new Rect2(middle + capture * half, bar.Position.Y, -capture * half, 5) : new Rect2(middle, bar.Position.Y, capture * half, 5), Sides.Colour(taker));
            DrawRect(new Rect2(middle - 0.75f, bar.Position.Y - 1, 1.5f, 7), new Color(1, 1, 1, 0.6f));
        }
    }
}
