using Godot;
using static TidebreakWars.Game.Look;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

/// <summary>The allies who can be asked for help, beside the small map: a button for all of them, and their pictures to ask only one.</summary>
public sealed partial class AllyPanel(Hud hud) : HudPart(hud)
{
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
        Button(key, _ => Battle.AskAlly(Battle.Everybody), new Tip("Ask for help", "Then click an enemy or a place. The same again takes it back.", Act.AskAllies));
        foreach (int p in allies)
        {
            key = _keys[p] = new Rect2(key.Position + new Vector2(0, Side + Gap), key.Size);
            Color colour = Sides.ColourOf(p);
            Nation? nation = Nation.Find(Battle.Match.Setup.Players[p].Country);
            if (nation != null) CommanderFace.Draw(this, nation, key.Grow(-2)); else Icon(this, "person", key.GetCenter(), 28, colour);
            bool chosen = Battle.Asking == p;
            DrawRect(key, chosen ? Gold : Hovers(key) ? Ink : colour, false, chosen ? 4 : 3);
            Button(key, _ => Battle.AskAlly(p), new Tip(nation?.Name ?? "Ally", "Asks only this ally."));
        }
    }
}
