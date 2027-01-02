using Godot;
using static TidebreakWars.Game.Look;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

/// <summary>What a button says when the mouse rests on it.</summary>
/// <param name="Act">The key for it is shown at the right.</param>
/// <param name="Card">More about a unit or a building, in an order that the eye finds.</param>
public sealed record Tip(string Title, string Text, Act? Act = null, TipCard? Card = null);

/// <param name="Facts">Numbers with their signs, in one row: price, time and so on.</param>
/// <param name="Lines">A short name and what it says.</param>
/// <param name="State">What matters now: why it cannot be ordered, or whether it will be in time.</param>
/// <param name="Foot">What the mouse buttons do.</param>
/// <param name="Drowns">Which of the lines gets the sign that the sea is in the way, or -1.</param>
/// <param name="Makes">What comes out of a building, as pictures: a list of names is a wall that nobody reads.</param>
/// <param name="Opens">The building that is missing: then the state stands large beside its picture, before all else.</param>
public sealed record TipCard((string Icon, string Text, Color Colour)[] Facts, (string Name, string Text, Color Colour)[] Lines, string State, Color StateColour, string Foot, int Drowns = -1, UnitType? Opens = null, UnitType[]? Makes = null);

/// <summary>A small panel next to the button under the mouse.</summary>
public sealed partial class Tooltip(Hud hud) : HudPart(hud)
{
    private const float Rest = 0.35f, Most = 372, Side = 16;
    private static readonly Color Soft = Kit.Quiet;

    /// <summary>The text shown now, for the self-test.</summary>
    public string Said { get; private set; } = "";
    /// <summary>Where it stands, for the self-test.</summary>
    public Rect2 Placed { get; private set; }

    protected override void Paint(Snapshot now)
    {
        Said = "";
        if (Hud.TipShown is not { } shown || Hud.TipAge < Rest) return;
        (string title, string text, Act? act, TipCard? card) = shown.Tip;
        title = T(title);
        string key = act is { } a ? Keys.Name(a) : "";
        Said = $"{title} {key}";
        float cap = key == "" ? 0 : CapWide(key) + 14;
        float wide = card != null ? Math.Max(Most, Wide(title.Caps(), Kit.Text, Title) + cap + 2 * Side) : Math.Max(Wide(title.Caps(), Kit.Text, Title) + cap, text == "" ? 0 : Math.Min(Most - 2 * Side, Wide(text, Kit.Small))) + 2 * Side;
        // First how high everything is, then where it goes.
        float high = Put(default, false);
        float y = shown.Box.Position.Y > Size.Y / 2 ? shown.Panel.Position.Y - high - 8 : shown.Box.End.Y + 8;
        var box = new Rect2(Mathf.Clamp(shown.Box.GetCenter().X - wide / 2, 8, Size.X - wide - 8), y, wide, high);
        // The bar of the power stands before the cards: a card at the mouse keeps free of it.
        Rect2 panel = shown.Panel;
        PowerBar bar = Hud.Part<PowerBar>();
        bool ofBar = PowerBar.In(Battle) && shown.Box == bar.Box, column = ofBar || panel.End.X > Size.X - 40 && panel.Size.Y > 300;
        if (column && PowerBar.In(Battle)) panel = panel.Merge(new Rect2(Math.Min(Hud.MapFrame.Position.X, bar.Reach.Position.X), panel.Position.Y, 1, 1));
        if (column)
        {
            // Under the build menu when there is room, as a part of the same column, so that it hides nothing that matters.
            // Otherwise beside it, level with the picture that it explains.
            if (!ofBar && panel.End.Y + 6 + high < Size.Y - 8) box = new Rect2(panel.End.X - wide, panel.End.Y + 6, wide, high);
            else box.Position = new Vector2(panel.Position.X - wide - 8, Mathf.Clamp(shown.Box.GetCenter().Y - 60, 8, Size.Y - high - 8));
        }
        // The strip with what the mouse does now stays free.
        if (Hud.Part<SelectionPanel>().Strip is { } strip && strip.Grow(6).Intersects(box)) box.Position = new Vector2(box.Position.X, Math.Max(8, strip.Position.Y - 6 - high));
        Placed = box;
        Box(this, box);
        if (column && box.End.X < shown.Box.Position.X)
        {
            // It points at what it is about.
            float tip = Mathf.Clamp(shown.Box.GetCenter().Y, box.Position.Y + 24, box.End.Y - 24);
            DrawColoredPolygon([new(box.End.X - 3, tip - 11), new(box.End.X + 9, tip), new(box.End.X - 3, tip + 11)], Kit.Corner);
        }
        Turn(this, box);
        Put(box.Position, true);

        // Lays everything out from the top and says how high it is.
        float Put(Vector2 at, bool draws)
        {
            float x = at.X + Side, top = at.Y + 14, room = wide - 2 * Side;
            if (draws)
            {
                Plain(this, new Vector2(x, top + 22), title.Caps(), Kit.Text, Ink, font: Title);
                if (key != "") Look.Cap(this, new Vector2(at.X + wide - Side - cap + 14, top + 1), key);
            }
            top += 32;
            if (text != "") top = Words(new Vector2(x, top), text, room, Kit.Small, Soft, draws) + 4;
            if (card == null) return top - at.Y + 12;

            if (card.Opens is { } missing)
            {
                var photo = new Rect2(x, top + 6, 124, 78);
                if (draws) { Photo(this, missing, photo, Colors.White); DrawRect(photo, Kit.Corner, false, 1.5f); }
                float left = photo.Size.X + 14, tall = Tall(card.State, room - left, Kit.Text);
                Words(new Vector2(x + left, photo.Position.Y + Math.Max(0, (photo.Size.Y - tall) / 2)), card.State, room - left, Kit.Text, Ink, draws);
                top = Math.Max(photo.End.Y, photo.Position.Y + tall) + 10;
            }
            float each = x;
            if (draws && card.Facts.Length > 0)
            {
                DrawRect(new Rect2(x, top + 3, room, 1), new Color(Line, 0.6f));
                foreach ((string icon, string value, Color colour) in card.Facts)
                {
                    Icon(this, icon, new Vector2(each + 10, top + 24), 21, colour);
                    Plain(this, new Vector2(each + 25, top + 31), value, Kit.Text, colour, font: Title);
                    each += Wide(value, Kit.Text, Title) + 44;
                }
                DrawRect(new Rect2(x, top + 43, room, 1), new Color(Line, 0.6f));
            }
            top += card.Facts.Length > 0 ? 52 : 4;
            const float names = 130;
            int letters = card.Lines.Length <= 3 ? Kit.Text : Kit.Small; // few lines are read from a sofa
            for (int n = 0; n < card.Lines.Length; n++)
            {
                (string name, string says, Color colour) = (T(card.Lines[n].Name).Caps(), card.Lines[n].Text, card.Lines[n].Colour);
                if (draws) Plain(this, new Vector2(x, top + letters - 2), name, Shrunk(name, Kit.Small, names - 6, Title), colour, font: Title);
                if (draws && n == card.Drowns) Icon(this, "drowns", new Vector2(x + names - 16, top + 10), 18, colour);
                top = Words(new Vector2(x + names, top), says, room - names, letters, Ink, draws) + 6;
            }
            if (card.Makes is { Length: > 0 } makes)
            {
                // Rows that are as full as each other: seven stand as four and three.
                const float between = 6;
                int rows = (makes.Length + 4) / 5, many = Math.Max(4, (makes.Length + rows - 1) / rows);
                var tile = new Vector2((room - (many - 1) * between) / many, (room - (many - 1) * between) / many * 0.66f);
                for (int n = 0; n < makes.Length && draws; n++)
                {
                    var photo = new Rect2(new Vector2(x, top + 4) + new Vector2(n % many, n / many) * (tile + new Vector2(between, between)), tile);
                    Photo(this, makes[n], photo, Colors.White);
                    DrawRect(photo, new Color(Line, 0.6f), false, 1);
                }
                top += 4 + rows * (tile.Y + between) + 4;
            }
            if (card.State != "" && card.Opens == null)
            {
                float ends = Words(new Vector2(x + 12, top + 9), card.State, room - 20, Kit.Small, card.StateColour, false) + 5;
                if (draws)
                {
                    Part(this, new Rect2(x, top + 4, room, ends - top), new Color(card.StateColour, 0.13f), new Color(card.StateColour, 0.45f));
                    Words(new Vector2(x + 12, top + 9), card.State, room - 20, Kit.Small, card.StateColour, true);
                }
                top = ends + 10;
            }
            if (card.Foot != "") top = Words(new Vector2(x, top + 2), card.Foot, room, Kit.Small, Soft, draws);
            return top - at.Y + 14;
        }
    }

    /// <summary>Text in lines from a corner on. Gives back where it ends.</summary>
    private float Words(Vector2 at, string text, float room, int size, Color colour, bool draws)
    {
        if (draws) Lines(this, at + new Vector2(0, size - 1), text, room, size, colour);
        return at.Y + Tall(text, room, size);
    }
}
