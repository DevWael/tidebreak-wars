using Godot;
using static TidebreakWars.Game.Look;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

/// <summary>Over a house with somebody in it: a small house in the colour of its owner and the number of squads. Under the mouse a dot for each place, full or free.</summary>
public sealed partial class HouseLabels(Hud hud) : HudPart(hud)
{
    /// <summary>Where the signs stand now, by the number of the house, for the self-test.</summary>
    public IReadOnlyDictionary<int, (Rect2 Box, string Text)> Signs => _signs;
    private readonly Dictionary<int, (Rect2 Box, string Text)> _signs = [];

    protected override void Paint(Snapshot now)
    {
        _signs.Clear();
        if (now.Houses.Length == 0) return;
        bool men = Battle.Selected.Any(i => World.FitsInside(Battle.Match.World.Types[now.Type[i]]));
        int under = Battle.PointerOnScreen || Battle.DragBox != null || Battle.Placing >= 0 ? -1 : Battle.HouseUnder(Hud.Mouse);
        for (int n = 0; n < now.Houses.Length; n++)
        {
            HouseView house = now.Houses[n];
            bool pointed = n == under && men && !house.Ruin;
            if (house.Ours + house.Foes > 0 || pointed) Sign(now, n, house, pointed);
        }
    }

    private void Sign(Snapshot now, int n, HouseView house, bool pointed)
    {
        Vector3 roof = Battle.RoofOf(n) + Vector3.Up * 3;
        if (Battle.Camera.IsPositionBehind(roof)) return;
        Vector2 at = Battle.Camera.UnprojectPosition(roof);
        int count = house.Ours + house.Foes, all = Battle.Match.World.Map.Houses[n].Room;
        if (at.X < -40 || at.Y < 0 || at.X > Size.X + 40 || at.Y > Size.Y + 40) return;
        // It jumps a little when somebody goes in or it is hit.
        float jump = Mathf.Max(0, 1 - (float)(Battle.Seconds - Battle.HouseNews(n)) * 4) * 5;
        Color colour = house.Holder < 0 ? Ink : Sides.ColourOf(house.Holder);
        string text = $"{(house.Stormed ? $"{house.Ours}:{house.Foes}" : count)}";
        float wide = 44 + (count > 0 ? Wide(text, 24, Title) : 0), high = 34 + (pointed ? 13 : 0);
        wide = Math.Max(wide, pointed ? all * 11 + 14 : 0);
        var box = new Rect2(at.X - wide / 2, at.Y - 36 - jump - (pointed ? 13 : 0), wide, high);
        if (Hud.IsUnderPanel(box)) return;
        _signs[n] = (box, text);
        bool chosen = Battle.Selected.Any(i => now.Within[i] == n);
        Color edge = house.Stormed && Clock % 0.4 < 0.2 ? Gold : chosen ? Good : colour;
        Part(this, box, new Color(Dark, 0.88f), new Color(edge, count > 0 ? 0.95f : 0.5f), chosen || house.Stormed ? 2.2f : 1.5f);
        float left = count > 0 ? box.GetCenter().X - (34 + Wide(text, 24, Title)) / 2 : box.GetCenter().X - 13;
        Icon(this, "shelter", new Vector2(left + 13, box.Position.Y + 15), 26, colour);
        if (count > 0) Plain(this, new Vector2(left + 31, box.Position.Y + 24), text, 24, Ink, font: Title);
        if (count > 0) Bar(this, new Rect2(box.Position.X + 4, box.Position.Y + 28, wide - 8, 3.5f), house.Well, OfHealth(house.Well));
        if (house.Holder >= 0 && Sides.Many && Sides.SideOf(house.Holder) != Sides.Own) Sides.Draw(this, box.Position + new Vector2(0, 2), 6, Sides.SignOf(Sides.SideOf(house.Holder)), colour, new Color(0, 0.02f, 0.03f, 0.9f));
        if (!pointed) return;
        for (int k = 0; k < all; k++)
        {
            var dot = new Vector2(box.GetCenter().X + (k - (all - 1) / 2f) * 11, box.End.Y - 8);
            bool taken = k < all - house.Room;
            if (taken) DrawCircle(dot, 4, colour, true, -1, true); else DrawArc(dot, 3.6f, 0, Mathf.Tau, 14, house.Burns ? Bad : Good, 1.8f, true);
        }
    }
}
