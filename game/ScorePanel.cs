using Godot;
using static TidebreakWars.Game.Look;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

/// <summary>Points, vents and army size of all teams.</summary>
public sealed partial class ScorePanel(Hud hud) : HudPart(hud)
{
    protected override double Rests => 0.05;
    private const int WideBox = 430, High = 122;

    private const int Row = 26, Head = 34;

    private const float Top = 12;
    /// <summary>Where it ends, or 0 when there is nothing to show.</summary>
    public float Bottom => Sides.Many ? Top + Head + Sides.Count * Row + 8 : Battle.Base != null || Battle.Mission != null ? 0 : 12 + High;
    /// <summary>What it says of each team, for the self-test: its name as it is written, and how wide that is with the room it has.</summary>
    public IReadOnlyList<(int Side, string Name, float Wide, float Room, bool Out)> Rows => _rows;
    private readonly List<(int Side, string Name, float Wide, float Room, bool Out)> _rows = [];

    protected override void Paint(Snapshot now)
    {
        if (Sides.Many) { PaintTeams(now); return; }
        if (Battle.Base != null || Battle.Mission != null) return; // there the base counts, not points
        var box = new Rect2(16, 12, WideBox, Bottom - 12);
        Box(this, box);
        Turn(this, box);
        Area(box);
        // Whoever watches a match of friends reads their names.
        string[] name = Battle.LooksOn ? [Sides.FullName(0), Sides.FullName(1)] : [T("YOU"), T("ENEMY")];
        // Who comes to the table of a friend plays on the second side: his own row is the first one all the same.
        int first = Battle.LooksOn ? 0 : Sides.Own;
        _rows.Clear();
        int[] size = [.. name.Select(n => Menu.Letters(n, Kit.Text, 130, Title))];
        float x = box.Position.X + 20, right = box.End.X - 20, vents = x + Math.Max(74, Enumerable.Range(0, 2).Max(n => Wide(name[n], size[n], Title)) + 14), army = vents + Math.Max(Dots(now) ? Math.Max(64, now.Owner.Length * 20) : 84, Wide(T("VENTS"), Kit.Small, Title)) + 12;
        Plain(this, new Vector2(vents, box.Position.Y + 26), T("VENTS"), Kit.Small, Quiet, font: Title);
        Plain(this, new Vector2(army, box.Position.Y + 26), T("ARMY"), Kit.Small, Quiet, font: Title);
        string points = T($"POINTS, {Battle.Match.PointsToWin:N0} WIN");
        if (Wide(points, Kit.Small, Title) > right - army - Wide(T("ARMY"), Kit.Small, Title) - 12) points = T($"{Battle.Match.PointsToWin:N0} WIN");
        Plain(this, new Vector2(right, box.Position.Y + 26), points, Shrunk(points, Kit.Small, right - army - Wide(T("ARMY"), Kit.Small, Title) - 12, Title), Quiet, HorizontalAlignment.Right, Title);
        for (int row = 0; row < 2; row++)
        {
            int team = row == 0 ? first : 1 - first;
            float y = box.Position.Y + 54 + row * 42;
            _rows.Add((team, name[row], 0, 0, false));
            Plain(this, new Vector2(x, y), name[row], size[row], Sides.Ink(Sides.Colour(team)), font: Title);
            // A flame for each vent on the map, lit for those that this side holds.
            int held = now.Owner.Count(o => o == team);
            if (!Dots(now)) { Icon(this, "vent", new Vector2(vents + 8, y - 8), 20, Sides.Colour(team)); Plain(this, new Vector2(vents + 22, y), T($"{held} of {now.Owner.Length}"), Kit.Small, Kit.Quiet, font: Strong); }
            else for (int v = 0; v < now.Owner.Length; v++) Icon(this, "vent", new Vector2(vents + 8 + v * 20, y - 8), 20, v < held ? Sides.Colour(team) : new Color(1, 1, 1, 0.13f));
            // Of the enemy only what is in sight is known.
            bool all = team == now.Eyes || now.Open || now.Winner >= 0;
            Counted(new Vector2(army, y), now.Army[team], all, Kit.Quiet);
            Plain(this, new Vector2(right, y), $"{now.Score[team]:N0}", Kit.Title, Ink, HorizontalAlignment.Right, Title);
            Bar(this, new Rect2(x, y + 7, right - x, 6), now.Score[team] / (float)Battle.Match.PointsToWin, Sides.Colour(team));
        }
        Button(new Rect2(box.Position, box.Size.X, High), _ => { }, new Tip(P(Battle.Match.PointsToWin, $"First to {Battle.Match.PointsToWin:N0} point wins", $"First to {Battle.Match.PointsToWin:N0} points wins"), T("Each vent gives 1 point a second.")));
    }

    /// <summary>A number of units or buildings. Of the enemy only what is in sight is known.</summary>
    /// <returns>How much room it takes. An eye behind the number says that there may be more.</returns>
    private float Counted(Vector2 at, int number, bool all, Color colour, bool ends = false)
    {
        string text = $"{number}";
        float wide = Wide(text, Kit.Small, Strong), eye = all ? 0 : 24;
        float from = ends ? at.X - wide - eye : at.X;
        Plain(this, new Vector2(from, at.Y), text, Kit.Small, colour, font: Strong);
        if (!all) Icon(this, "eye", new Vector2(from + wide + 14, at.Y - 6), 18, Quiet);
        return wide + eye;
    }

    /// <summary>A flame for each vent has room only on the small maps. On the others a number says it.</summary>
    private static bool Dots(Snapshot now) => now.Owner.Length <= 9;

    /// <summary>More than two teams: a row for each with its sign, its name and what is known of it. Who is out is struck through.</summary>
    private void PaintTeams(Snapshot now)
    {
        _rows.Clear();
        bool bases = Battle.Base != null;
        var box = new Rect2(16, Top, WideBox, Bottom - Top);
        Box(this, box);
        Turn(this, box);
        Area(box);
        float x = box.Position.X + 20, right = box.End.X - 16, vents = x + 190, army = x + 262, y = box.Position.Y + 24, up = Language.IsEnglish ? 0 : 3;
        string teams = P(Sides.Count, $"{now.Out.Count(o => !o)} OF {Sides.Count} TEAM", $"{now.Out.Count(o => !o)} OF {Sides.Count} TEAMS");
        Plain(this, new Vector2(x, y - up), teams, Shrunk(teams, Kit.Small, vents - x - 8, Title), Quiet, font: Title);
        Plain(this, new Vector2(vents, y - up), T("VENTS"), Shrunk(T("VENTS"), Kit.Small, army - vents - 6, Title), Quiet, font: Title);
        Plain(this, new Vector2(army, y - up), T("ARMY"), Kit.Small, Quiet, font: Title);
        string goal = bases ? T("BASE") : T($"{Battle.Match.PointsToWin:N0} WIN");
        Plain(this, new Vector2(right, y - up), goal, Shrunk(goal, Kit.Small, right - army - Wide(T("ARMY"), Kit.Small, Title) - 16, Title), Quiet, HorizontalAlignment.Right, Title);
        var stands = new int[Sides.Count];
        if (bases) for (int i = 0; i < now.Count; i++) if (now.Kind[i] == Mover.Fixed && (now.Alive[i] || now.Remembered[i])) stands[now.Team[i]]++;
        foreach (int side in Enumerable.Range(0, Sides.Count).OrderBy(s => s == Sides.Own ? 0 : 1))
        {
            y += Row;
            bool gone = now.Out[side], own = side == Sides.Own;
            float strength = gone ? 0.45f : 1;
            var row = new Rect2(box.Position.X + 6, y - 18, box.Size.X - 12, Row - 1);
            if (own) DrawRect(row, new Color(Sides.Colour(side), 0.14f));
            Sides.Draw(this, new Vector2(x + 3, y - 6), 7.5f, side, strength);
            string name = Sides.Name(side);
            float room = vents - x - 26;
            int size = Kit.Small;
            while (size > 13 && Wide(name, size, Title) > room) size--;
            Plain(this, new Vector2(x + 18, y), name, size, new Color(own ? Ink : Sides.Colour(side).Lightened(0.35f), strength), font: Title);
            _rows.Add((side, name, Wide(name, size, Title), room, gone));
            string tip = own ? T($"{Sides.FullName(side)}: you") : Sides.FullName(side);
            Button(row, _ => { }, new Tip(tip, gone ? T("This team has lost everything.") : string.Join(T(", ", "list"), Sides.NationsOf(side).Select(n => T(n.Name))) + "." + (bases ? ""
                : $" {P(Battle.Match.PointsToWin, $"The first to {Battle.Match.PointsToWin:N0} point wins.", $"The first to {Battle.Match.PointsToWin:N0} points wins.")} {T("Each vent earns one a second.")}")));
            if (gone)
            {
                DrawRect(new Rect2(x + 16, y - 7, Wide(name, size, Title) + 4, 1.6f), new Color(Ink, 0.8f));
                Plain(this, new Vector2(right, y), T("OUT"), Kit.Small, Bad, HorizontalAlignment.Right, Title);
                continue;
            }
            int held = now.Owner.Count(o => o == side);
            Icon(this, "vent", new Vector2(vents + 7, y - 6), 17, held > 0 ? Sides.Colour(side) : new Color(1, 1, 1, 0.2f));
            Plain(this, new Vector2(vents + 20, y), $"{held}", Kit.Small, held > 0 ? Ink : Quiet, font: Strong);
            bool all = side == now.Eyes || now.Open || now.Winner >= 0;
            float taken = Counted(new Vector2(army, y), now.Army[side], all, Kit.Quiet);
            if (bases)
            {
                if (stands[side] > 0) Counted(new Vector2(right, y), stands[side], all, Ink, true);
                else Plain(this, new Vector2(right, y), T("not found"), Shrunk(T("not found"), Kit.Small, right - army - taken - 10, Strong), Quiet, HorizontalAlignment.Right, Strong);
                continue;
            }
            Plain(this, new Vector2(right, y), $"{now.Score[side]:N0}", Kit.Text, Ink, HorizontalAlignment.Right, Title);
            Bar(this, new Rect2(x, y + 4, right - x, 2.5f), now.Score[side] / (float)Battle.Match.PointsToWin, Sides.Colour(side));
        }
    }
}
