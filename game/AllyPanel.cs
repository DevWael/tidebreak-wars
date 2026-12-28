using Godot;
using static TidebreakWars.Game.Look;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

/// <summary>The allies who can be asked for help, beside the small map: a button for all of them, and their pictures to ask only one.</summary>
public sealed partial class AllyPanel(Hud hud) : HudPart(hud)
{
    protected override double Rests => 0.05;
    private const float Side = 46, Gap = 6;

    /// <summary>Where the buttons are, for the self-test: the one for all under -1.</summary>
    public IReadOnlyDictionary<int, Rect2> Keys => _keys;
    private readonly Dictionary<int, Rect2> _keys = [];

    protected override void Paint(Snapshot now)
    {
        _keys.Clear();
        if (!Battle.HasHelpers || now.Winner >= 0) return;
        int[] allies = [.. Enumerable.Range(0, now.Helpers.Length).Where(p => now.Helpers[p])];
        var at = new Vector2(Hud.MapFrame.Position.X - Side - 14, Hud.MapFrame.Position.Y);
        var box = new Rect2(at, new Vector2(Side + 8, (allies.Length + 1) * (Side + Gap) + 2));
        Box(this, box);
        Area(box);
        Rect2 key = _keys[Battle.Everybody] = new Rect2(at + new Vector2(4, 4), new Vector2(Side, Side));
        bool all = Battle.Asking == Battle.Everybody;
        KeyBox(this, key, Hovers(key), all);
        Icon(this, "call", key.GetCenter() - new Vector2(4, 0), 27, all ? Dark : Ink);
        KeyName(this, Act.AskAllies, key, new Vector2(key.End.X - 4, key.End.Y - 5), 24, all ? Dark : Gold, HorizontalAlignment.Right, 15);
        Button(key, _ => Battle.AskAlly(Battle.Everybody), new Tip(T("Ask for help"), T("Then click an enemy or a place. Again: take it back."), Act.AskAllies));
        foreach (int p in allies)
        {
            key = _keys[p] = new Rect2(key.Position + new Vector2(0, Side + Gap), key.Size);
            Color colour = Sides.ColourOf(p);
            Nation? nation = Nation.Find(Battle.Match.Setup.Players[p].Country);
            if (nation != null) CommanderFace.Draw(this, nation, key.Grow(-2)); else Icon(this, "person", key.GetCenter(), 28, colour);
            bool chosen = Battle.Asking == p;
            DrawRect(key, chosen ? Gold : Hovers(key) ? Ink : colour, false, chosen ? 4 : 3);
            if (now.Marks.Exists(m => m.Player == p)) Sign(key, now.Marks.Find(m => m.Player == p).Kind, AllyMarks.ColourOf(p));
            Button(key, _ => Battle.AskAlly(p), new Tip(nation?.Name ?? T("Ally"), T("Asks only this ally.")));
        }
    }

    /// <summary>What the mark of an ally on the map says, small on his picture.</summary>
    private void Sign(Rect2 key, MarkKind kind, Color colour)
    {
        Vector2 middle = key.End - new Vector2(9, 9);
        if (kind == MarkKind.Asks) { AllyMarks.Alarm(this, middle, 20, colour); return; }
        DrawCircle(middle, 12, Dark, true, -1, true);
        if (kind == MarkKind.There) { AllyMarks.Flag(this, middle + new Vector2(-4, 7), 15, colour); return; }
        for (int n = 0; n < 2; n++) DrawPolyline([middle + new Vector2(n * 6 - 6, -5), middle + new Vector2(n * 6 - 1, 0), middle + new Vector2(n * 6 - 6, 5)], colour, 2.4f, true);
    }
}
