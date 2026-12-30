using Godot;
using static TidebreakWars.Game.Look;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

// The panel for several persons. It is read in two seconds, so it has pictures and numbers: whose face it is that the part comes for, from which
// side, what it brings, and whose flag stands on it. A side that nobody has taken is bright and its flag beats; a taken one rests.
public sealed partial class WavePanel
{
    private float RowHigh => Battle.Now.Wave?.Shared == null ? Row : 54;

    private void PaintPart(WaveView wave, WaveGroup group, Rect2 row)
    {
        int part = Array.IndexOf(wave.Groups, group);
        int[] taken = Battle.TakenBy(part);
        bool open = taken.Length == 0 && !wave.Fights;
        float beat = open ? 0.5f + 0.5f * Mathf.Sin((float)Clock * 2.6f) : 0, rest = open || Hovers(row) ? 1 : 0.62f;
        Color colour = WaveView.ColourOf(group.Kind);
        Part(this, row, new Color(open ? Gold : colour, Hovers(row) ? 0.22f : open ? 0.12f + 0.06f * beat : 0.04f), open ? new Color(Gold, 0.35f + 0.35f * beat) : null);

        // For whom.
        var face = new Rect2(row.Position + new Vector2(4, 4), new Vector2(row.Size.Y - 8, row.Size.Y - 8));
        DrawFace(group.Against, face, rest);

        // From where: an arrow at the edge of a small compass, as it stands on the small map.
        Vector2 middle = new(face.End.X + 33, row.GetCenter().Y), from = Vector2.FromAngle(group.Side * Mathf.Pi / 4 - Mathf.Pi / 2);
        if (Language.Rtl) from.X = -from.X; // north-east stays at the right
        DrawArc(middle, 19, 0, Mathf.Tau, 32, new Color(Quiet, 0.45f * rest), 1.4f, true);
        Icon(this, WaveView.IconOf(group.Kind), middle, 20, new Color(colour, rest));
        Vector2 tip = middle + from * 13, back = middle + from * 25, side = from.Orthogonal() * 7;
        DrawColoredPolygon([tip, back + side, back - side], new Color(colour, rest));

        // What: the picture of each kind with its number.
        float x = middle.X + 31, end = row.End.X - 52;
        WavePart[] parts = [.. group.Units.Append(group.Squads).OfType<WavePart>()];
        int room = Math.Max(1, (int)((end - x) / 51)), shown = parts.Length <= room ? parts.Length : room;
        foreach (WavePart one in parts.OrderByDescending(p => p.Count * Battle.Match.World.Types[p.Type].Cost).Take(shown))
        {
            var box = new Rect2(x, row.Position.Y + 5, 47, row.Size.Y - 10);
            DrawRect(box, new Color(0, 0, 0, 0.35f));
            if (Portrait(Battle.Match.World.Types[one.Type]) is { } picture)
            {
                Vector2 size = picture.GetSize();
                float high = Math.Min(size.Y, size.X * box.Size.Y / box.Size.X), wide = Math.Min(size.X, size.Y * box.Size.X / box.Size.Y);
                Unmirrored(this, picture, box, new Color(1, 1, 1, rest), new Rect2((size.X - wide) / 2, (size.Y - high) / 2, wide, high));
            }
            string count = $"{one.Count}";
            float plate = Wide(count, Kit.Small, Title) + 8;
            DrawRect(new Rect2(box.End.X - plate, box.End.Y - 20, plate, 20), new Color(Dark, 0.85f));
            Plain(this, new Vector2(box.End.X - 4, box.End.Y - 4), count, Kit.Small, new Color(Ink, rest), HorizontalAlignment.Right, Title);
            x += 51;
        }

        string title = group.Against == Battle.Player ? T($"{WaveView.WordOf(group.Kind)} from the {WaveView.SideOf(group)}") : T($"{WaveView.WordOf(group.Kind)} from the {WaveView.SideOf(group)}, against {Sides.PlayerName(group.Against)}");
        string units = string.Join(T(", ", "list"), parts.Select(u => T(Battle.Match.World.Types[u.Type].Name) is var name && Language.IsEnglish ? $"{u.Count} {name}" : $"{name} ×{u.Count}"));
        _said.Add($"{title}: {units}");
        Vector2 place = new Vector2(Map.CentreX(group.From), Map.CentreY(group.From)) / 1000;
        Button(row, _ => Battle.LookAt(place), new Tip(title, units));

        // Whose.
        var key = new Rect2(row.End.X - 48, row.Position.Y + 3, 45, row.Size.Y - 6);
        KeyBox(this, key, Hovers(key) && !wave.Fights, taken.Contains(Battle.Player), !wave.Fights);
        if (open) Icon(this, "flag", key.GetCenter(), 25 + 3 * beat, new Color(Gold, 0.55f + 0.45f * beat));
        for (int n = 0; n < taken.Length; n++) AllyMarks.Flag(this, new Vector2(key.GetCenter().X - 6 + (n - (taken.Length - 1) / 2f) * 10, key.End.Y - 8), 30, Sides.ColourOf(taken[n]));
        _sides[part] = key;
        Button(key, _ => Battle.TakeSide(part), new Tip(taken.Length == 0 ? T("Take this side") : string.Join(T(", ", "list"), taken.Select(Sides.PlayerName)), ""));
    }

    /// <summary>Two cards: the number of a later wave, a picture of what is special about it, and the face of the one it is meant for.</summary>
    private void PaintAhead(SharedView plan, Rect2 row)
    {
        // A line for each: signs alone were a riddle.
        float each = (row.Size.Y - 4) / 2;
        for (int n = 1; n < plan.Ahead.Length && n <= 2; n++)
        {
            (int next, WaveTrial kind, int focus) = plan.Ahead[n];
            bool great = Match.IsGreat(next), special = kind != WaveTrial.None || great;
            var card = new Rect2(row.Position.X, row.Position.Y + (n - 1) * (each + 4), row.Size.X, each);
            Color shade = special ? Kit.Warning : Quiet;
            Part(this, card, new Color(shade, special ? 0.16f : 0.06f), new Color(shade, special ? 0.6f : 0.25f));
            string wave = T($"WAVE {next}"), told = kind != WaveTrial.None ? SharedView.NameOf(kind, focus) : great ? T("Great wave") : "";
            _said.Add(told == "" ? $"{next}: {wave}" : $"{next}: {told}");
            float line = card.GetCenter().Y + 6, x = card.Position.X + 12, end = card.End.X - 10;
            Plain(this, new Vector2(x, line), wave, Kit.Small, shade, font: Title);
            x += Wide(wave, Kit.Small, Title) + 16;
            if (focus >= 0) DrawFace(focus, new Rect2(end - each + 4, card.Position.Y + 2, each - 4, each - 4), 1);
            else if (kind != WaveTrial.None || great) Icon(this, SharedView.IconOf(kind), new Vector2(end - 10, card.GetCenter().Y), 20, shade);
            if (told != "") Plain(this, new Vector2(x, line), told, Shrunk(told, Kit.Small, end - each - 4 - x, Strong), Ink, font: Strong);
        }
    }

    private void DrawFace(int player, Rect2 box, float strength)
    {
        if (Sides.NationOf(player) is { } nation) CommanderFace.Draw(this, nation, box); else Icon(this, "person", box.GetCenter(), box.Size.Y * 0.7f, Ink);
        if (strength < 1) DrawRect(box, new Color(Dark, 1 - strength));
        DrawRect(box, Sides.ColourOf(player), false, 3);
    }
}
