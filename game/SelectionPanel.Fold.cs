using Godot;
using static TidebreakWars.Game.Look;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

// What stands on the card of a base vehicle and of a base building: the button that turns the one into the other.
public sealed partial class SelectionPanel
{
    /// <summary>At the foot of the card of a base building.</summary>
    private void PaintFoldUp(Snapshot now, Rect2 box, int unit)
    {
        var strip = new Rect2(box.Position.X, box.End.Y - 30, box.Size.X, 30);
        bool up = now.FoldsUp[unit], busy = now.Unfolded[unit] < 1, can = up || Battle.WhyNotFoldUp(unit) == null;
        Part(this, strip, new Color(1, 1, 1, Hovers(strip) && can ? 0.16f : 0.07f), new Color(Line, can ? 0.9f : 0.4f));
        if (busy) DrawRect(new Rect2(strip.Position, strip.Size with { X = strip.Size.X * now.Unfolded[unit] }), new Color(Sea, 0.35f));
        string key = Keys.Short(Act.Ability), text = up ? T("STAY HERE") : T("FOLD UP");
        Icon(this, "base", strip.Position + new Vector2(18, 15), 19, can ? Ink : Quiet);
        float cap = CapWide(key, most: 70);
        Look.Cap(this, new Vector2(strip.End.X - cap - 7, strip.Position.Y + 2), key, most: 70);
        string left = busy ? T($"{Math.Ceiling((up ? now.Unfolded[unit] : 1 - now.Unfolded[unit]) * World.FoldTicks / Tide.TicksPerSecond)} s") : "";
        Plain(this, strip.Position + new Vector2(36, 22), text, Shrunk(text, Kit.Small, strip.Size.X - 52 - cap - (left == "" ? 0 : Wide(left, Kit.Small, Strong) + 8), Title), can ? Ink : Quiet, font: Title);
        if (left != "") Plain(this, new Vector2(strip.End.X - cap - 16, strip.Position.Y + 22), left, Kit.Small, Sea, HorizontalAlignment.Right, Strong);
        Button(strip, _ => Battle.Do(Act.Ability), new Tip(up ? T("Stay here") : T("Fold up"), up ? T("The base unfolds again.") : T("The base becomes a vehicle. You cannot build until it unfolds."), Act.Ability));
        _shown[Act.Ability] = Seen(strip);
    }
}
