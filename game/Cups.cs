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

/// <summary>One line for the whole evening: at the left everybody with his cups, the best first, and then each match with its cup and the flags of those who won it.</summary>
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
        // The matches get what they need first: with many of them the plates and the tiles are narrow.
        int games = _evening.Games.Length;
        float gap = 10, side = Size.Y - 14, high = (side - gap * (rows - 1)) / rows, least = rows == 2 ? 150 : 180;
        float rest = Size.X - 20 - columns * (least + gap), tile = Math.Clamp(rest / Math.Max(1, games) - 6, side * 0.72f, Math.Max(side * 0.72f, Math.Min(side, 112)));
        float wide = columns == 0 ? 0 : Math.Clamp((Size.X - 20 - Math.Min(games, 10) * (tile + 6)) / columns - gap, least, 300), x = 10;
        for (int n = 0; n < all.Length; n++) Plate(all[n], new Rect2(x + n % columns * (wide + gap), 6 + n / columns * (high + gap), wide, high), most);
        x += columns * (wide + gap) + (_people ? 8 : 0);

        // The matches: as many as fit, the last one at the end.
        int room = Math.Max(1, (int)((Size.X - x) / (tile + 6)));
        if (!_people) x = (Size.X - Math.Min(room, games) * (tile + 6) + 6) / 2;
        foreach ((Played game, int at) in _evening.Games.TakeLast(room).Select((g, n) => (g, n)))
        {
            bool last = _new > 0 && at == Math.Min(room, games) - 1;
            Match(game, new Rect2(x, 6, tile, side), last ? comes : 1);
            x += tile + 6;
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
        Look.Plain(this, new Vector2(left, box.Position.Y + box.Size.Y * 0.36f), one.Name, Menu.Letters(one.Name, box.Size.Y > 110 ? 30 : 24, room, Look.Title), leads ? Menu.Gold : Menu.Ink, font: Look.Title);
        float y = box.Position.Y + box.Size.Y * 0.70f, step = box.Size.Y > 110 ? 30 : 24;
        if (cups * step <= room) for (int n = 0; n < Math.Max(cups, 1); n++) Cups.Draw(this, new Vector2(left + 12 + n * step, y), step + 2, cups > 0 ? Menu.Gold : new Color("44525b"));
        else
        {
            Cups.Draw(this, new Vector2(left + 10, y), 28, Menu.Gold);
            Look.Plain(this, new Vector2(left + 30, y + 11), $"{cups}", 32, Menu.Gold, font: Look.Title);
        }
    }

    // The cup, and below it the flag of who has won it. The coast would be too small to be known again.
    private void Match(Played game, Rect2 box, float strength)
    {
        if (strength <= 0) return;
        if (strength < 1) box = box.Grow(18 * (1 - strength));
        Companion[] won = [.. game.Won.Select(_evening.Find).OfType<Companion>()];
        bool mine = game.Won.Contains(_me);
        DrawRect(box, new Color(mine ? Menu.Gold.Darkened(0.72f) : new Color("0f2733"), 0.9f * strength));
        DrawRect(box.Grow(-0.75f), new Color(mine ? Menu.Gold : Look.Brass, 0.7f * strength), false, 1.5f);
        float u = box.Size.Y / 100, middle = box.GetCenter().X;
        Look.Icon(this, Cups.SignOf(game.Way), box.Position + new Vector2(13, 14), 17, new Color(Menu.Quiet, strength));
        Cups.Draw(this, new Vector2(middle, box.Position.Y + 28 * u), 38 * u, won.Length > 0 ? new Color(Menu.Gold, strength) : new Color("44525b") { A = strength });
        if (won.Length == 0) return;
        int columns = won.Length switch { 1 => 1, <= 4 => 2, _ => 3 }, rows = (won.Length + columns - 1) / columns;
        float room = 46 * u, wide = Math.Min((box.Size.X - 12) / columns - 4, (room / rows - 4) * 1.5f), high = wide / 1.5f, top = box.Position.Y + 52 * u + (room - rows * (high + 4) + 4) / 2 - 2;
        for (int n = 0; n < won.Length; n++)
        {
            int row = n / columns, inRow = Math.Min(columns, won.Length - row * columns);
            var at = new Rect2(middle + (n % columns - inRow / 2f) * (wide + 4) + 2, top + row * (high + 4), wide, high);
            if (Nation.Find(won[n].Country) is { } nation) Look.Unmirrored(this, nation.Flag, at, new Color(1, 1, 1, strength));
            DrawRect(at, new Color(won[n].Colour >= 0 ? Sides.Shade(won[n].Colour) : Menu.Quiet, strength), false, rows > 2 ? 1.5f : 2.5f);
        }
    }
}
