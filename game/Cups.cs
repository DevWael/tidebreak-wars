using Godot;
using TidebreakWars.Rules;
using TidebreakWars.Together;

namespace TidebreakWars.Game;

/// <summary>The score of an evening in signs: who has how many cups, and which match gave them. docs/evening.md</summary>
internal static class Cups
{
    /// <summary>A cup on its foot, standing around a point.</summary>
    public static void Draw(CanvasItem on, Vector2 middle, float high, Color gold)
    {
        float u = high / 20;
        Vector2 At(float x, float y) => middle + new Vector2(x, y) * u;
        Color dark = gold.Darkened(0.38f), light = gold.Lightened(0.45f);
        on.DrawArc(At(-6.3f, -5), 3.4f * u, Mathf.Pi * 0.5f, Mathf.Pi * 1.55f, 14, dark, 1.7f * u, true);
        on.DrawArc(At(6.3f, -5), 3.4f * u, -Mathf.Pi * 0.55f, Mathf.Pi * 0.5f, 14, dark, 1.7f * u, true);
        on.DrawColoredPolygon([At(-6.4f, -9.5f), At(6.4f, -9.5f), At(6, -3), At(3.6f, 1.6f), At(1.3f, 3), At(1.3f, 6), At(4.4f, 7.6f), At(4.4f, 9.6f), At(-4.4f, 9.6f), At(-4.4f, 7.6f), At(-1.3f, 6), At(-1.3f, 3), At(-3.6f, 1.6f), At(-6, -3)], gold);
        on.DrawLine(At(-3.9f, -7.6f), At(-3.4f, -2.6f), light, 1.7f * u, true);
        on.DrawLine(At(-6.4f, -9.5f), At(6.4f, -9.5f), light, 1.3f * u, true);
    }

    public static string SignOf(Way way) => way switch
    {
        Way.Survival => "wave", Way.Isle => "legs", Way.Harbour => "anchor", Way.Vents => "vent", Way.Mission => "folder", Way.Computers => "gear", Way.Tournament => "best", Way.Sharp => "clock", _ => "attack", // no text
    };

    private static readonly Dictionary<string, Texture2D?> _coasts = [];

    /// <summary>The coast of a match as a small picture, or null for one that nobody keeps a picture of.</summary>
    public static Texture2D? Coast(string map)
    {
        if (_coasts.TryGetValue(map, out Texture2D? known) && (known == null || GodotObject.IsInstanceValid(known))) return known;
        return _coasts[map] = MapFile.All.FirstOrDefault(m => m.Title == map) is { } plan ? Handed.Texture(MapCard.Paint(plan.Id, 1.2f)) : null;
    }
}

/// <summary>The matches of an evening in one line, each with its cup and the flags of those who won it.</summary>
public sealed partial class EveningStrip(Evening evening, ulong me) : Control
{
    public override void _Ready() => (MouseFilter, TextureFilter, ClipContents) = (MouseFilterEnum.Ignore, TextureFilterEnum.LinearWithMipmaps, true);

    // As many as fit, the last one at the end.
    public override void _Draw()
    {
        Look.Turn(this);
        float side = Size.Y, tile = Math.Clamp(Size.X / Math.Max(1, evening.Games.Length) - 6, side * 0.72f, side), x = 0;
        foreach (Played game in evening.Games.TakeLast(Math.Max(1, (int)((Size.X + 6) / (tile + 6)))))
        {
            Match(game, new Rect2(x, 0, tile, side));
            x += tile + 6;
        }
        Look.Straight(this);
    }

    // The cup, and below it the flag of who has won it. The coast would be too small to be known again.
    private void Match(Played game, Rect2 box)
    {
        Companion[] won = [.. game.Won.Select(evening.Find).OfType<Companion>()];
        bool mine = game.Won.Contains(me);
        DrawRect(box, new Color(mine ? Menu.Gold.Darkened(0.72f) : new Color("0f2733"), 0.9f));
        DrawRect(box.Grow(-0.75f), new Color(mine ? Menu.Gold : Look.Brass, 0.7f), false, 1.5f);
        float u = box.Size.Y / 100, middle = box.GetCenter().X;
        Look.Icon(this, Cups.SignOf(game.Way), box.Position + new Vector2(13, 14), 17, Menu.Quiet);
        Cups.Draw(this, new Vector2(middle, box.Position.Y + 28 * u), 38 * u, won.Length > 0 ? Menu.Gold : new Color("44525b"));
        if (won.Length == 0) return;
        int columns = won.Length switch { 1 => 1, <= 4 => 2, _ => 3 }, rows = (won.Length + columns - 1) / columns;
        float room = 46 * u, wide = Math.Min((box.Size.X - 12) / columns - 4, (room / rows - 4) * 1.5f), high = wide / 1.5f, top = box.Position.Y + 52 * u + (room - rows * (high + 4) + 4) / 2 - 2;
        for (int n = 0; n < won.Length; n++)
        {
            int row = n / columns, inRow = Math.Min(columns, won.Length - row * columns);
            var at = new Rect2(middle + (n % columns - inRow / 2f) * (wide + 4) + 2, top + row * (high + 4), wide, high);
            if (Nation.Find(won[n].Country) is { } nation) Look.Unmirrored(this, nation.Flag, at, Colors.White);
            DrawRect(at, won[n].Colour >= 0 ? Sides.Shade(won[n].Colour) : Menu.Quiet, false, rows > 2 ? 1.5f : 2.5f);
        }
    }
}
