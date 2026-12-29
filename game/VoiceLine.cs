using Godot;
using static TidebreakWars.Game.Look;

namespace TidebreakWars.Game;

/// <summary>What a voice says, written above the card of the units: only for a player who hears another language than the one he reads.</summary>
public sealed partial class VoiceLine(Hud hud) : HudPart(hud)
{
    protected override void Paint(Snapshot now)
    {
        Voices voices = Battle.Voices;
        (string text, bool announcer, double until) = voices.Written;
        float left = (float)(until - voices.Clock);
        if (left <= 0 || text == "") return;
        const int size = Kit.Small;
        Rect2 units = Hud.Part<SelectionPanel>().Card;
        float wide = Wide(text, size, Strong) + 34, strength = Math.Min(1, left / 0.5f);
        var box = new Rect2(Size.X / 2 - wide / 2, units.Position.Y - GroupBar.High - 50, wide, 34);
        Part(this, box, new Color(Dark, 0.84f * strength), new Color(announcer ? Brass : Line, strength * 0.8f));
        Plain(this, new Vector2(Size.X / 2, box.Position.Y + 24), text, size, new Color(announcer ? Gold : Ink, strength), HorizontalAlignment.Center, Strong);
    }
}
