using Godot;
using static TidebreakWars.Game.Look;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

// The wild land on the small map: where it will be dangerous, the lava while it flows, and the new ground that is left.
public sealed partial class Minimap
{
    private sealed class Field { public Image? Picture; public ImageTexture? Texture; public Rect2 Where; public int Shown = -1; }
    private Field[] _fields = [];

    /// <summary>What has been painted of the first upheaval, for the self-test: how many cells.</summary>
    public int LavaShown => _fields.Length == 0 ? 0 : _fields[0].Shown;

    private void PaintFields(Snapshot now, Vector2 corner, Vector2 scale)
    {
        if (Battle.Match.Wild.Dunes.Length > 0) { PaintDunes(now, corner, scale); return; }
        Upheaval[] all = Battle.Match.Wild.All;
        if (_fields.Length != all.Length) _fields = [.. all.Select(_ => new Field())];
        for (int n = 0; n < all.Length; n++)
        {
            Upheaval one = all[n];
            Field field = _fields[n];
            if (now.Tick < one.From || one.Cells.Length == 0) { field.Shown = -1; continue; }
            bool cold = now.Tick >= one.Until;
            int since = now.Tick - one.From, many = cold ? int.MaxValue : since / (2 * Tide.TicksPerSecond);
            if (many != field.Shown) { Fill(field, one, since, cold); field.Shown = many; }
            DrawTextureRect(field.Texture, new Rect2(corner + field.Where.Position * scale, field.Where.Size * scale), false);
        }
    }

    /// <summary>Soft sand in the gates: which of them is buried now.</summary>
    private void PaintDunes(Snapshot now, Vector2 corner, Vector2 scale)
    {
        WildClock wild = Battle.Match.Wild;
        if (_fields.Length == 0) _fields = [.. wild.Dunes.Select(Field)];
        for (int n = 0; n < _fields.Length; n++)
            if (wild.Lies(n, now.Tick) is > 0 and var lies) DrawTextureRect(_fields[n].Texture, new Rect2(corner + _fields[n].Where.Position * scale, _fields[n].Where.Size * scale), false, new Color(1, 1, 1, lies / 1000f));

        Field Field(Dune dune)
        {
            int left = dune.Cells.Min(c => c % Map.Width), right = dune.Cells.Max(c => c % Map.Width), top = dune.Cells.Min(c => c / Map.Width), low = dune.Cells.Max(c => c / Map.Width);
            Image picture = Image.CreateEmpty(right - left + 1, low - top + 1, false, Image.Format.Rgba8);
            for (int k = 0; k < dune.Cells.Length; k++)
                if (dune.IsDeep[k]) picture.SetPixel(dune.Cells[k] % Map.Width - left, dune.Cells[k] / Map.Width - top, k > 0 && dune.Cells[k] == dune.Cells[k - 1] + 1 && dune.Tops[k] < dune.Tops[k - 1] ? new Color("a8693c") : new Color("f0cd98"));
            return new Field { Picture = picture, Texture = Handed.Texture(picture), Where = new Rect2(left * 2, top * 2, (right - left + 1) * 2, (low - top + 1) * 2) };
        }
    }

    /// <summary>One point for each cell. Fresh lava glows, old lava is dark, and cold lava is black ground with light on its northern side.</summary>
    private void Fill(Field field, Upheaval one, int since, bool cold)
    {
        int left = one.Cells.Min(c => c % Map.Width), right = one.Cells.Max(c => c % Map.Width), top = one.Cells.Min(c => c / Map.Width), low = one.Cells.Max(c => c / Map.Width);
        float cell = Map.CellSize / 1000f;
        field.Where = new Rect2(left * cell, top * cell, (right - left + 1) * cell, (low - top + 1) * cell);
        field.Picture ??= Image.CreateEmpty(right - left + 1, low - top + 1, false, Image.Format.Rgba8);
        for (int n = 0; n < one.Cells.Length && one.When[n] <= since; n++)
        {
            float age = (since - one.When[n]) / (float)Tide.TicksPerSecond;
            Color colour = one.Kind == WildKind.Ship ? new Color("7a3a2a") : one.Kind == WildKind.Fire && age > WildPlan.FireStays ? new Color("4a443c") : one.Kind == WildKind.Slide ? new Color("77716b").Lightened(one.Cells[n] % 3 == 0 ? 0.12f : 0) : cold ? new Color("3a3437").Lightened(one.Cells[n] % 3 == 0 ? 0.08f : 0) : new Color("ffb04a").Lerp(new Color("b0341a"), Mathf.Clamp(age / 60, 0, 1));
            field.Picture.SetPixel(one.Cells[n] % Map.Width - left, one.Cells[n] / Map.Width - top, colour);
        }
        if (field.Texture == null) field.Texture = Handed.Texture(field.Picture); else field.Texture.Update(field.Picture);
    }

    /// <summary>Until the rocks have stopped: everything inside this line is in danger.</summary>
    private void PaintWild(Snapshot now, Vector2 corner, Vector2 scale)
    {
        if (Battle.Upheaval is { HasWall: true } wall) PaintSand(now, wall, corner, scale);
        if (Battle.Upheaval is not { } one || now.Tick >= one.DangerUntil || one.Line.Length == 0 && one.Kind != WildKind.Dunes) return;
        float beat = 0.5f + 0.5f * Mathf.Sin((float)Clock * 5);
        Color line = WildSign.Nature with { A = 0.75f + 0.25f * beat };
        foreach (Vector2[] border in BorderOf(one))
        {
            Vector2[] drawn = [.. border.Select(p => corner + p * scale)];
            DrawColoredPolygon(drawn, new Color(WildSign.Nature, 0.08f + 0.10f * beat));
            DrawPolyline([.. drawn, drawn[0]], line, 2, true);
        }
        (int x, int y) = one.Kind is WildKind.Whirl or WildKind.Ship ? one.At(now.Tick) : (one.X, one.Y);
        Icon(this, WildSign.IconOf(one.Kind), corner + new Vector2(x, y) / 1000 * scale, 17, Colors.White);
    }

    /// <summary>Where the air is full of sand, with a bright line at its front.</summary>
    private void PaintSand(Snapshot now, Upheaval wall, Vector2 corner, Vector2 scale)
    {
        if (now.Tick < wall.From) return;
        Vector2 size = _size, goes = new(Math.Sign(wall.Way[^1].X - wall.Way[0].X), Math.Sign(wall.Way[^1].Y - wall.Way[0].Y));
        // How deep the first corner is says where the front stands along its way.
        float front = wall.InSand(0, 0, now.Tick) / 1000f, back = front - Upheaval.SandDeep / 1000f;
        bool level = goes.X != 0;
        float a = level ? goes.X > 0 ? back : -front : goes.Y > 0 ? back : -front, b = level ? goes.X > 0 ? front : -back : goes.Y > 0 ? front : -back, most = level ? size.X : size.Y;
        (float from, float to) = (Mathf.Clamp(a, 0, most), Mathf.Clamp(b, 0, most));
        if (to <= from) return;
        DrawRect(level ? new Rect2(corner + new Vector2(from, 0) * scale, new Vector2(to - from, size.Y) * scale) : new Rect2(corner + new Vector2(0, from) * scale, new Vector2(size.X, to - from) * scale), new Color(0.86f, 0.62f, 0.32f, 0.34f));
        float at = goes.X + goes.Y > 0 ? b : a;
        if (at > 0 && at < most) DrawLine(corner + (level ? new Vector2(at, 0) : new Vector2(0, at)) * scale, corner + (level ? new Vector2(at, size.Y) : new Vector2(size.X, at)) * scale, new Color("ffd08a"), 2.5f);
    }

    private Upheaval? _bordered;
    private Vector2[][] _border = [];

    /// <summary>The outline of all that is in danger, in m. It is the same as in the rules.</summary>
    private Vector2[][] BorderOf(Upheaval one)
    {
        if (_bordered == one) return _border;
        // The mountain and the shore at its foot are two parts where they do not touch.
        var parts = new List<Vector2[]> { Round(new Vector2(one.X, one.Y) / 1000, one.Reach / 1000f) };
        for (int n = 0; n + 3 < one.Line.Length; n += 2)
        {
            Vector2 from = new Vector2(one.Line[n], one.Line[n + 1]) / 1000, to = new Vector2(one.Line[n + 2], one.Line[n + 3]) / 1000;
            Vector2[] piece = Geometry2D.ConvexHull([.. Round(from, one.Beside / 1000f), .. Round(to, one.Beside / 1000f)])[..^1];
            for (int k = parts.Count - 1; k >= 0; k--)
            {
                if (Geometry2D.IntersectPolygons(parts[k], piece).Count == 0) continue;
                piece = Geometry2D.MergePolygons(parts[k], piece).Where(p => !Geometry2D.IsPolygonClockwise(p)).MaxBy(p => p.Length)!;
                parts.RemoveAt(k);
            }
            parts.Add(piece);
        }
        (_bordered, _border) = (one, [.. parts]);
        return _border;

        static Vector2[] Round(Vector2 middle, float reach) => [.. Enumerable.Range(0, 28).Select(n => middle + Vector2.FromAngle(n * Mathf.Tau / 28) * reach)];
    }
}
