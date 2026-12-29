using Godot;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

// What the rows of the set-up and of the table together share: a face with its flag and name, and one disc for the colour and the start place.
public abstract partial class ChoiceScreen
{
    /// <summary>A disc as on the map: the colour, and in it the number of the place. A flag while the place is open, a die while both are.</summary>
    /// <param name="places">Whether there are places to choose on this map.</param>
    internal static void PaintDisc(CanvasItem on, Rect2 room, int? colour, int? start, bool places = true, bool mine = false)
    {
        Vector2 middle = room.GetCenter();
        float reach = Math.Clamp(room.Size.Y * 0.40f, 14, 21);
        if (colour == null && start == null) { Look.Icon(on, "chance", middle, reach * 1.7f, Open); return; }
        Color shade = colour is { } c ? Sides.Shade(c) : Open, ink = shade.Luminance > 0.42f ? Menu.Dark : Colors.White;
        on.DrawCircle(middle, reach, mine ? Colors.White : Menu.Dark, true, -1, true);
        on.DrawCircle(middle, reach - 2.5f, shade, true, -1, true);
        int size = (int)(reach * 1.2f);
        if (start is { } n) Look.Plain(on, middle + new Vector2(0, size * 0.36f), $"{n + 1}", size, ink, HorizontalAlignment.Center, Look.Strong);
        else if (places) Look.Icon(on, "flag", middle, reach * 1.05f, ink);
    }

    /// <summary>The field of a row for the colour and the start place. A press opens one list with both: Pick0 to Pick7 and PickRandom, Spot1 to Spot8 and SpotRandom.</summary>
    /// <param name="places">How many start places can be chosen, or 0.</param>
    /// <param name="random">Whether the colour may be left to chance.</param>
    /// <param name="colours">Who has a colour, and whether it can be taken.</param>
    /// <param name="starts">The same for a start place, and the colour of who has it.</param>
    private protected Button DiscField(HBoxContainer row, string name, float wide, bool on, string whose, int? colour, int? start, int places, bool random,
        Func<int, (string Who, bool On)> colours, Func<int, (string Who, bool On, int? Colour)> starts, Action<int?> setColour, Action<int?> setStart, bool mine = false) =>
        Field(row, name, wide, on, (on, room) => PaintDisc(on, room, colour, start, places > 0, mine), under =>
        {
            Line[] shades = [.. random ? [new Line("PickRandom", T("Random"), "", true, colour == null, (on, room) => PaintDisc(on, room, null, null), () => Take(setColour, null))] : Array.Empty<Line>(), // no text
                .. Enumerable.Range(0, Sides.Colours).Select(c => (c, Has: colours(c))).Select(o => new Line($"Pick{o.c}", Sides.ColourNames[o.c], o.Has.Who, o.Has.On, colour == o.c, (on, room) => PaintDisc(on, room, o.c, null, false), () => Take(setColour, o.c)))]; // no text
            Line[] spots = places == 0 ? [] : [new Line("SpotRandom", T("Random"), "", true, start == null, (on, room) => PaintDisc(on, room, colour, null), () => Take(setStart, null)), // no text
                .. Enumerable.Range(0, places).Select(p => (p, Has: starts(p))).Select(o => new Line($"Spot{o.p + 1}", T($"Place {o.p + 1}"), o.Has.Who, o.Has.On, start == o.p, (on, room) => PaintDisc(on, room, start == o.p ? colour : o.Has.Colour, o.p), () => Take(setStart, o.p)))]; // no text
            OpenParts(under, (T($"Colour: {whose}"), 3, shades), (T("Start place"), 3, spots));
        });

    private void Take(Action<int?> set, int? what) { CloseList(); set(what); }

    /// <summary>One person or computer of a row: the small face of the commander with the flag in its corner, and the name.</summary>
    /// <param name="called">What the row says, when it is not the name of the country.</param>
    internal sealed partial class FaceKey(Nation? nation, string? called) : SetupScreen.Tile
    {
        /// <summary>The cups of tonight, or nothing. Without a number the cup alone: he has won the last evening.</summary>
        public Func<(bool Cup, int? Number)>? Won { get; init; }

        protected override void Paint()
        {
            var face = new Rect2(3, 3, (Size.Y - 6) * 1.05f, Size.Y - 6);
            if (nation == null) Look.Icon(this, "chance", face.GetCenter(), face.Size.Y * 0.8f, Menu.Ink);
            else
            {
                CommanderFace.Draw(this, nation, face);
                float high = Math.Clamp(face.Size.Y * 0.42f, 18, 26);
                SetupScreen.DrawFlag(this, nation.Flag, new Rect2(face.End.X - high * 0.5f, face.End.Y - high, high * 1.5f, high));
            }
            float left = face.End.X + (nation == null ? 14 : 28 + Math.Max(0, face.Size.Y - 50) * 0.2f), right = Size.X - (Disabled ? 8 : 30);
            (bool cup, int? number) = Won?.Invoke() ?? (false, null);
            if (cup)
            {
                Color gold = number == 0 ? new Color("5c6b74") : Menu.Gold;
                if (number is { } cups) { Look.Plain(this, new Vector2(right - 4, Size.Y / 2 + 9), $"{cups}", 26, number == 0 ? Menu.Quiet : gold, HorizontalAlignment.Right, Look.Title); right -= 26; }
                Cups.Draw(this, new Vector2(right - 14, Size.Y / 2), 24, gold);
                right -= 34;
            }
            string whole = Shown(called ?? nation?.Name ?? T("Surprise"));
            int most = Size.Y >= 60 ? 24 : 20;
            string[] lines = Look.Wide(whole, 15, Look.Strong) > right - left ? InTwo(whole, right - left) : [whole];
            if (lines.Length > 1) for (int n = 0; n < lines.Length; n++) Look.Plain(this, new Vector2(left, Size.Y / 2 - 3 + n * 17), lines[n], Menu.Letters(lines[n], 15, right - left, Look.Strong, true), Menu.Ink, font: Look.Strong);
            else Look.Plain(this, new Vector2(left, Size.Y / 2 + most * 0.36f), whole, Menu.Letters(whole, most, right - left, Look.Strong, true), Menu.Ink, font: Look.Strong);
            if (!Disabled) Look.Icon(this, "right", new Vector2(Size.X - 16, Size.Y / 2), 18, IsHovered() ? Colors.White : Menu.Sea);
        }
    }
}
