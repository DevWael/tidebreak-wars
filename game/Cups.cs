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
        Way.Survival => "wave", Way.Harbour => "anchor", Way.Vents => "vent", Way.Mission => "folder", Way.Computers => "gear", Way.Tournament => "best", Way.Sharp => "clock", _ => "attack", // no text
    };

    private static readonly Dictionary<string, Texture2D?> _coasts = [];

    /// <summary>The coast of a match as a small picture, or null for one that nobody keeps a picture of.</summary>
    public static Texture2D? Coast(string map)
    {
        if (_coasts.TryGetValue(map, out Texture2D? known) && (known == null || GodotObject.IsInstanceValid(known))) return known;
        return _coasts[map] = MapFile.All.FirstOrDefault(m => m.Title == map) is { } plan ? Handed.Texture(MapCard.Paint(plan.Id, 1.2f)) : null;
    }
}

/// <summary>One line for the whole evening: at the left everybody with his cups, the best first, and then each match with its coast and the flags of those who won it.</summary>
public sealed partial class EveningStrip : Control
{
    private Evening _evening;
    private readonly ulong _me;
    private readonly double _since = Time.GetTicksMsec() / 1000.0;
    private readonly int _new;
    private readonly bool _people;

    /// <param name="fresh">So many of the last matches come in while one looks.</param>
    /// <param name="people">Whether everybody stands on it with his cups, or only the matches.</param>
    public EveningStrip(Evening evening, ulong me, int fresh = 0, bool people = true) => (_evening, _me, _new, _people) = (evening, me, fresh, people);

    internal void Show(Evening evening) { _evening = evening; QueueRedraw(); }
    /// <summary>For the self-test: what stands on it.</summary>
    internal IEnumerable<(string Name, int Cups)> Standings => Ranked.Select(f => (f.Name, _evening.CupsOf(f.Key)));
    private IEnumerable<Companion> Ranked => _evening.Friends.OrderByDescending(f => _evening.CupsOf(f.Key));

    public override void _Ready() => (MouseFilter, TextureFilter, ClipContents) = (MouseFilterEnum.Ignore, TextureFilterEnum.LinearWithMipmaps, true);
    public override void _Process(double delta) { if (_new > 0 && Time.GetTicksMsec() / 1000.0 - _since < 1.6) QueueRedraw(); }

    public override void _Draw()
    {
        Look.Turn(this);
        DrawRect(new Rect2(Vector2.Zero, Size), new Color(0.012f, 0.035f, 0.055f, 0.86f));
        DrawRect(new Rect2(0, Size.Y - 2, Size.X, 2), new Color(Menu.Gold, 0.5f));
        float comes = _new > 0 ? Mathf.Clamp((float)(Time.GetTicksMsec() / 1000.0 - _since - 0.35) / 0.6f, 0, 1) : 1;

        // Everybody has a plate. From five people on they stand in two rows.
        Companion[] all = _people ? [.. Ranked] : [];
        int rows = all.Length > 4 ? 2 : 1, columns = (all.Length + rows - 1) / rows, most = all.Select(f => _evening.CupsOf(f.Key)).DefaultIfEmpty().Max();
        float gap = 10, high = (Size.Y - 14 - gap * (rows - 1)) / rows, wide = Math.Clamp((Size.X * 0.62f) / Math.Max(1, columns) - gap, 120, 250), x = 10;
        for (int n = 0; n < all.Length; n++) Plate(all[n], new Rect2(x + n % columns * (wide + gap), 6 + n / columns * (high + gap), wide, high), most);
        x += columns * (wide + gap) + (_people ? 8 : 0);

        // The matches: as many as fit, the last one at the end.
        float side = Size.Y - 14, tile = side * 1.5f;
        int room = Math.Max(1, (int)((Size.X - x - 6 + 8) / (tile + 8)));
        if (!_people) x = (Size.X - Math.Min(room, _evening.Games.Length) * (tile + 8) + 8) / 2;
        foreach ((Played game, int at) in _evening.Games.TakeLast(room).Select((g, n) => (g, n)))
        {
            bool last = _new > 0 && at == Math.Min(room, _evening.Games.Length) - 1;
            Match(game, new Rect2(x, 6, tile, side), last ? comes : 1);
            x += tile + 8;
        }
        Look.Straight(this);
    }

    private void Plate(Companion one, Rect2 box, int most)
    {
        int cups = _evening.CupsOf(one.Key);
        bool leads = cups == most && cups > 0;
        Color colour = one.Colour >= 0 ? Sides.Shade(one.Colour) : Menu.Quiet;
        DrawRect(box, new Color(colour, 0.16f));
        DrawRect(new Rect2(box.Position, new Vector2(5, box.Size.Y)), colour);
        if (one.Key == _me) DrawRect(box.Grow(-0.75f), new Color(Menu.Sea, 0.8f), false, 1.5f);
        bool low = box.Size.Y < 56;
        float face = low ? 0 : box.Size.Y * 0.8f;
        if (!low && Nation.Find(one.Country) is { } nation) CommanderFace.Draw(this, nation, new Rect2(box.Position.X + 5, box.Position.Y, face, box.Size.Y));
        float left = box.Position.X + face + 14, room = box.End.X - left - 6;
        if (low)
        {
            string number = $"{cups}";
            Look.Plain(this, new Vector2(left, box.GetCenter().Y + 7), one.Name, Menu.Letters(one.Name, 20, room - 58, Look.Strong), leads ? Menu.Gold : Menu.Ink, font: Look.Strong);
            Look.Plain(this, new Vector2(box.End.X - 8, box.GetCenter().Y + 9), number, 26, leads ? Menu.Gold : Menu.Ink, HorizontalAlignment.Right, Look.Title);
            Cups.Draw(this, new Vector2(box.End.X - 42, box.GetCenter().Y), 22, cups > 0 ? Menu.Gold : new Color("5c6b74"));
            return;
        }
        Look.Plain(this, new Vector2(left, box.Position.Y + box.Size.Y * 0.36f), one.Name, Menu.Letters(one.Name, 24, room, Look.Title), leads ? Menu.Gold : Menu.Ink, font: Look.Title);
        float y = box.Position.Y + box.Size.Y * 0.70f, step = 24;
        if (cups * step <= room) for (int n = 0; n < Math.Max(cups, 1); n++) Cups.Draw(this, new Vector2(left + 10 + n * step, y), 26, cups > 0 ? Menu.Gold : new Color("44525b"));
        else
        {
            Cups.Draw(this, new Vector2(left + 10, y), 28, Menu.Gold);
            Look.Plain(this, new Vector2(left + 30, y + 11), $"{cups}", 32, Menu.Gold, font: Look.Title);
        }
    }

    private void Match(Played game, Rect2 box, float strength)
    {
        if (strength <= 0) return;
        if (strength < 1) box = box.Grow(18 * (1 - strength));
        if (Cups.Coast(game.Map) is { } picture)
        {
            Vector2 size = picture.GetSize(), part = box.Size / Math.Max(box.Size.X / size.X, box.Size.Y / size.Y);
            Look.Unmirrored(this, picture, box, new Color(0.8f, 0.8f, 0.8f, strength), new Rect2((size - part) / 2, part));
        }
        else CoastSign.Chart(this, box, null);
        // The flags of who won, and nothing for a match that all have lost.
        Companion[] won = [.. game.Won.Select(_evening.Find).OfType<Companion>()];
        float band = box.Size.Y * 0.46f;
        DrawRect(new Rect2(box.Position.X, box.End.Y - band, box.Size.X, band), new Color(Menu.Dark, 0.78f * strength));
        float flag = band * 0.62f, wide = Math.Min(flag * 1.5f, (box.Size.X - 34) / Math.Max(1, won.Length) - 4), x = box.Position.X + 30, y = box.End.Y - band / 2;
        Cups.Draw(this, new Vector2(box.Position.X + 16, y), band * 0.66f, won.Length > 0 ? new Color(Menu.Gold, strength) : new Color("5c6b74") { A = strength });
        foreach (Companion one in won)
        {
            var at = new Rect2(x, y - wide / 3, wide, wide / 1.5f);
            if (Nation.Find(one.Country) is { } nation) Look.Unmirrored(this, nation.Flag, at, new Color(1, 1, 1, strength));
            DrawRect(at, new Color(one.Colour >= 0 ? Sides.Shade(one.Colour) : Menu.Quiet, strength), false, 2.5f);
            x += wide + 4;
        }
        var sign = box.Position + new Vector2(17, 16);
        DrawCircle(sign, 13, new Color(Menu.Dark, 0.8f * strength), true, -1, true);
        Look.Icon(this, Cups.SignOf(game.Way), sign, 17, new Color(Menu.Ink, strength));
        DrawRect(box.Grow(-0.75f), new Color(Look.Brass, 0.7f * strength), false, 1.5f);
    }
}
