using Godot;
using static TidebreakWars.Game.Look;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

/// <summary>Over a transport with somebody in it: the number of places that are taken, in the colour of its owner. Under the mouse, or selected, a dot for each place.</summary>
public sealed partial class TransportLabels(Hud hud) : HudPart(hud)
{
    /// <summary>Where the signs stand now, by the slot of the transport, for the self-test.</summary>
    public IReadOnlyDictionary<int, (Rect2 Box, string Text)> Signs => _signs;
    private readonly Dictionary<int, (Rect2 Box, string Text)> _signs = [];

    /// <summary>Who has the sign that he waits for a transport, for the self-test.</summary>
    public IReadOnlyCollection<int> Waiting => _waiting;
    private readonly HashSet<int> _waiting = [];

    protected override void Paint(Snapshot now)
    {
        _signs.Clear();
        _waiting.Clear();
        bool asks = !Battle.PointerOnScreen && Battle.BoardAdvice() != null;
        for (int i = 0; i < now.Count; i++)
        {
            if (!now.Alive[i] || Battle.Match.World.Types[now.Type[i]] is not { Seats: > 0 } type) continue;
            bool mine = now.Player[i] == Battle.Player, open = mine && (Battle.Selected.Contains(i) || asks && Battle.HoverUnit == i || now.Coming[i] > 0);
            if (now.Cargo[i] > 0 || open) Sign(now, i, type, open);
        }
        foreach (int i in Battle.Selected) if (now.Alive[i] && now.Boards[i] >= 0 && !now.Moving[i]) Waits(now, i);
    }

    /// <summary>He was called into a transport and stands waiting for it. Only while he is selected.</summary>
    private void Waits(Snapshot now, int i)
    {
        if (!Hud.Sight.See(now.Place[i] + Vector3.Up * (UnitModels.HeightOf(Battle.Match.World.Types[now.Type[i]]) + 1), out Vector2 at)) return;
        var box = new Rect2(at.X - 13, at.Y - 52, 26, 26);
        if (box.Position.X < 0 || box.Position.Y < 0 || box.End.X > Size.X || box.End.Y > Size.Y || Hud.IsUnderPanel(box)) return;
        _waiting.Add(i);
        Part(this, box, new Color(Dark, 0.7f), new Color(Gold, 0.5f), 1);
        Icon(this, "aboard", box.GetCenter(), 18, Gold);
    }

    private void Sign(Snapshot now, int i, UnitType type, bool open)
    {
        Vector3 top = now.Place[i] + Vector3.Up * (UnitModels.HeightOf(type) + 3);
        if (!Hud.Sight.See(top, out Vector2 at)) return;
        if (at.X < -40 || at.Y < 0 || at.X > Size.X + 40 || at.Y > Size.Y + 40) return;
        int taken = now.Cargo[i];
        float jump = Mathf.Max(0, 1 - (float)(Battle.Seconds - Battle.BoardedAt(i)) * 4) * 5;
        Color colour = Sides.ColourOf(now.Player[i]);
        string text = $"{taken}";
        float wide = Math.Max(40 + Wide(text, Kit.Text, Title), open ? type.Seats * 9 + 12 : 0), high = 28 + (open ? 12 : 0);
        var box = new Rect2(at.X - wide / 2, at.Y - high - 12 - jump, wide, high);
        if (Hud.IsUnderPanel(box)) return;
        _signs[i] = (box, text);
        Part(this, box, new Color(Dark, 0.88f), new Color(colour, taken > 0 ? 0.95f : 0.5f), 1.5f);
        float left = box.GetCenter().X - (31 + Wide(text, Kit.Text, Title)) / 2;
        Icon(this, "aboard", new Vector2(left + 12, box.Position.Y + 14), 22, colour);
        Plain(this, new Vector2(left + 28, box.Position.Y + 22), text, Kit.Text, taken > 0 ? Ink : Quiet, font: Title);
        if (Sides.Many && Sides.SideOf(now.Player[i]) != Sides.Own) Sides.Draw(this, box.Position + new Vector2(0, 2), 6, Sides.SignOf(Sides.SideOf(now.Player[i])), colour, new Color(0, 0.02f, 0.03f, 0.9f));
        if (!open) return;
        for (int k = 0; k < type.Seats; k++)
        {
            var dot = new Vector2(box.GetCenter().X + (k - (type.Seats - 1) / 2f) * 9, box.End.Y - 8);
            if (k < taken) DrawCircle(dot, 3.4f, colour, true, -1, true); else DrawArc(dot, 3, 0, Mathf.Tau, 14, k < taken + now.Coming[i] ? Gold : Good, 1.6f, true);
        }
    }
}
