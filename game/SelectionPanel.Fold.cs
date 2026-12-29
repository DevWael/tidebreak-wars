using Godot;
using static TidebreakWars.Game.Look;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

// What stands on the card of a base vehicle and of a base building: the button that turns the one into the other.
public sealed partial class SelectionPanel
{
    /// <summary>Where units have their ability: the button to find a place for the base, and how far it is with that.</summary>
    private void PaintUnfold(Snapshot now, Rect2 box, UnitType type)
    {
        UnitType becomes = Battle.Match.World.Types[Battle.Match.BaseOf(type.Index)];
        bool looks = Battle.Unfolding >= 0, hot = Hovers(box);
        string key = Keys.Short(Act.Ability);
        Part(this, box, Kit.Steel, looks ? Sea : hot ? Gold.Lightened(0.4f) : Gold, 2);
        var head = new Rect2(box.Position + new Vector2(2, 2), box.Size.X - 4, 32);
        DrawRect(head, looks ? Kit.Lit : hot ? Gold.Lightened(0.2f) : Gold);
        Color ink = looks ? Ink : Dark;
        Icon(this, "base", head.Position + new Vector2(19, 16), 21, ink);
        Plain(this, head.Position + new Vector2(36, 25), T("UNFOLD"), Shrunk(T("UNFOLD"), Kit.Text, head.Size.X - 50 - CapWide(key, most: 90), Title), ink, font: Title);
        float cap = CapWide(key, most: 90);
        Look.Cap(this, new Vector2(head.End.X - cap - 7, head.Position.Y + 4), key, most: 90);
        Lines(this, box.Position + new Vector2(12, 54), T($"Becomes a {becomes.Name}."), box.Size.X - 22, Kit.Small, Ink, 2);
        Plain(this, box.Position + new Vector2(12, box.Size.Y - 12), P(World.FoldTicks / Tide.TicksPerSecond, $"Takes {World.FoldTicks / Tide.TicksPerSecond} second", $"Takes {World.FoldTicks / Tide.TicksPerSecond} seconds"), Kit.Small, Soft, font: Strong);
        Button(box, _ => Battle.Do(Act.Ability), new Tip(T("Unfold"), T("Click a place. It drives there and becomes a base."), Act.Ability));
        _shown[Act.Ability] = Seen(box);
    }

    /// <summary>At the foot of the card of a base building.</summary>
    private void PaintFoldUp(Snapshot now, Rect2 box, int unit)
    {
        var strip = new Rect2(box.Position.X, box.End.Y - 32, box.Size.X, 32);
        bool up = now.FoldsUp[unit], busy = now.Unfolded[unit] < 1, can = up || Battle.WhyNotFoldUp(unit) == null;
        Part(this, strip, new Color(1, 1, 1, Hovers(strip) && can ? 0.16f : 0.07f), new Color(Line, can ? 0.9f : 0.4f));
        if (busy) DrawRect(new Rect2(strip.Position, strip.Size with { X = strip.Size.X * now.Unfolded[unit] }), new Color(Sea, 0.35f));
        string key = Keys.Short(Act.Ability), text = up ? T("STAY HERE") : T("FOLD UP");
        Icon(this, "base", strip.Position + new Vector2(18, 16), 19, can ? Ink : Quiet);
        float cap = CapWide(key, most: 70);
        Look.Cap(this, new Vector2(strip.End.X - cap - 7, strip.Position.Y + 4), key, most: 70);
        string left = busy ? T($"{Math.Ceiling((up ? now.Unfolded[unit] : 1 - now.Unfolded[unit]) * World.FoldTicks / Tide.TicksPerSecond)} s") : "";
        Plain(this, strip.Position + new Vector2(36, 23), text, Shrunk(text, Kit.Small, strip.Size.X - 52 - cap - (left == "" ? 0 : Wide(left, Kit.Small, Strong) + 8), Title), can ? Ink : Quiet, font: Title);
        if (left != "") Plain(this, new Vector2(strip.End.X - cap - 16, strip.Position.Y + 23), left, Kit.Small, Sea, HorizontalAlignment.Right, Strong);
        Button(strip, _ => Battle.Do(Act.Ability), new Tip(up ? T("Stay here") : T("Fold up"), up ? T("The base unfolds again.") : T("The base becomes a vehicle. You cannot build until it unfolds."), Act.Ability));
        _shown[Act.Ability] = Seen(strip);
    }
}
