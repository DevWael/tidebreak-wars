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

        // What: the picture of its main part, and beside it how many come in all. The others are in the card at the mouse.
        float x = middle.X + 31;
        WavePart[] parts = [.. group.Units.Append(group.Squads).OfType<WavePart>()];
        if (parts.Length > 0)
        {
            UnitType main = Battle.Match.World.Types[parts.MaxBy(p => p.Count * Battle.Match.World.Types[p.Type].Cost)!.Type];
            var box = new Rect2(x, row.Position.Y + 4, 92, row.Size.Y - 8);
            Photo(this, main, box, new Color(1, 1, 1, rest));
            Plain(this, new Vector2(row.End.X - 60, row.GetCenter().Y + 11), $"{group.Count}", Kit.Page, new Color(open ? Gold : Ink, rest), HorizontalAlignment.Right, Title);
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

    private const float AheadLine = 32;
    /// <summary>A later wave has a line only when it is another one than usual.</summary>
    private static bool IsTold((int Wave, WaveTrial Trial, int Focus) next) => next.Trial != WaveTrial.None || Match.IsGreat(next.Wave);
    private static float AheadHigh(WaveView wave) => wave.Shared == null ? 0 : wave.Shared.Ahead.Skip(1).Take(2).Count(a => IsTold((a.Wave, a.Trial, a.Focus))) * AheadLine + 4;

    /// <summary>Of the next two waves those that are special: the number, what it is, and the face of the one it is meant for.</summary>
    private void PaintAhead(SharedView plan, Vector2 at, float wide)
    {
        const float each = AheadLine - 4;
        for (int n = 1; n < plan.Ahead.Length && n <= 2; n++)
        {
            (int next, WaveTrial kind, int focus) = plan.Ahead[n];
            string wave = T($"WAVE {next}"), told = kind != WaveTrial.None ? SharedView.NameOf(kind, focus) : Match.IsGreat(next) ? T("Great wave") : "";
            _said.Add(told == "" ? $"{next}: {wave}" : $"{next}: {told}");
            if (told == "") continue;
            var card = new Rect2(at, new Vector2(wide, each));
            at.Y += AheadLine;
            Part(this, card, new Color(Kit.Warning, 0.16f));
            float line = card.GetCenter().Y + 6, x = card.Position.X + 12, end = card.End.X - 10;
            Plain(this, new Vector2(x, line), wave, Kit.Small, Kit.Warning, font: Title);
            x += Wide(wave, Kit.Small, Title) + 16;
            if (focus >= 0) DrawFace(focus, new Rect2(end - each + 4, card.Position.Y + 2, each - 4, each - 4), 1);
            else Icon(this, SharedView.IconOf(kind), new Vector2(end - 10, card.GetCenter().Y), 20, Kit.Warning);
            Plain(this, new Vector2(x, line), told, Shrunk(told, Kit.Small, end - each - 4 - x, Strong), Ink, font: Strong);
        }
    }

    private void DrawFace(int player, Rect2 box, float strength)
    {
        if (Sides.NationOf(player) is { } nation) CommanderFace.Draw(this, nation, box); else Icon(this, "person", box.GetCenter(), box.Size.Y * 0.7f, Ink);
        if (strength < 1) DrawRect(box, new Color(Dark, 1 - strength));
        DrawRect(box, Sides.ColourOf(player), false, 3);
    }
}
