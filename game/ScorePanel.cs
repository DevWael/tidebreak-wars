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
        int[] size = [.. name.Select(n => Menu.Letters(n, 23, 130, Title))];
        float x = box.Position.X + 20, right = box.End.X - 20, vents = x + Math.Max(74, Enumerable.Range(0, 2).Max(n => Wide(name[n], size[n], Title)) + 14), army = vents + Math.Max(Dots(now) ? Math.Max(64, now.Owner.Length * 20) : 84, Wide(T("VENTS"), 17, Title)) + 12;
        Plain(this, new Vector2(vents, box.Position.Y + 26), T("VENTS"), 17, Quiet, font: Title);
        Plain(this, new Vector2(army, box.Position.Y + 26), T("ARMY"), 17, Quiet, font: Title);
        string points = T($"POINTS, {Battle.Match.PointsToWin:N0} WIN");
        if (Wide(points, 17, Title) > right - army - Wide(T("ARMY"), 17, Title) - 12) points = T($"{Battle.Match.PointsToWin:N0} WIN");
        Plain(this, new Vector2(right, box.Position.Y + 26), points, Shrunk(points, 17, right - army - Wide(T("ARMY"), 17, Title) - 12, Title), Quiet, HorizontalAlignment.Right, Title);
        for (int team = 0; team < 2; team++)
        {
            float y = box.Position.Y + 54 + team * 42;
            Plain(this, new Vector2(x, y), name[team], size[team], Sides.Ink(Sides.Colour(team)), font: Title);
            // A flame for each vent on the map, lit for those that this side holds.
            int held = now.Owner.Count(o => o == team);
            if (!Dots(now)) { Icon(this, "vent", new Vector2(vents + 8, y - 8), 20, Sides.Colour(team)); Plain(this, new Vector2(vents + 22, y), T($"{held} of {now.Owner.Length}"), 19, new Color("c9dae2"), font: Strong); }
            else for (int v = 0; v < now.Owner.Length; v++) Icon(this, "vent", new Vector2(vents + 8 + v * 20, y - 8), 20, v < held ? Sides.Colour(team) : new Color(1, 1, 1, 0.13f));
            // Of the enemy only what is in sight is known.
            bool all = team == now.Eyes || now.Open || now.Winner >= 0;
            Plain(this, new Vector2(army, y), Counted(now.Army[team], all), 19, new Color("c9dae2"), font: Strong);
            Plain(this, new Vector2(right, y), $"{now.Score[team]:N0}", 28, Ink, HorizontalAlignment.Right, Title);
            Bar(this, new Rect2(x, y + 7, right - x, 6), now.Score[team] / (float)Battle.Match.PointsToWin, Sides.Colour(team));
        }
        Button(new Rect2(box.Position, box.Size.X, High), _ => { }, new Tip(P(Battle.Match.PointsToWin, $"First to {Battle.Match.PointsToWin:N0} point wins", $"First to {Battle.Match.PointsToWin:N0} points wins"), T("Each vent gives 1 point a second.")));
    }

    /// <summary>A number of units or buildings. Of the enemy only what is in sight is known.</summary>
    private static string Counted(int number, bool all) => all ? $"{number}" : P(number, $"{number} seen", $"{number} seen");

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
        Plain(this, new Vector2(x, y - up), teams, Shrunk(teams, 16, vents - x - 8, Title), Quiet, font: Title);
        Plain(this, new Vector2(vents, y - up), T("VENTS"), Shrunk(T("VENTS"), 16, army - vents - 6, Title), Quiet, font: Title);
        Plain(this, new Vector2(army, y - up), T("ARMY"), 16, Quiet, font: Title);
        string goal = bases ? T("BASE") : T($"{Battle.Match.PointsToWin:N0} WIN");
        Plain(this, new Vector2(right, y - up), goal, Shrunk(goal, 16, right - army - Wide(T("ARMY"), 16, Title) - 16, Title), Quiet, HorizontalAlignment.Right, Title);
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
            int size = 19;
            while (size > 13 && Wide(name, size, Title) > room) size--;
            Plain(this, new Vector2(x + 18, y), name, size, new Color(own ? Ink : Sides.Colour(side).Lightened(0.35f), strength), font: Title);
            _rows.Add((side, name, Wide(name, size, Title), room, gone));
            string tip = own ? T($"{Sides.FullName(side)}: you") : Sides.FullName(side);
            Button(row, _ => { }, new Tip(tip, gone ? T("This team has lost everything.") : string.Join(T(", ", "list"), Sides.NationsOf(side).Select(n => T(n.Name))) + "." + (bases ? ""
                : $" {P(Battle.Match.PointsToWin, $"The first to {Battle.Match.PointsToWin:N0} point wins.", $"The first to {Battle.Match.PointsToWin:N0} points wins.")} {T("Each vent earns one a second.")}")));
            if (gone)
            {
                DrawRect(new Rect2(x + 16, y - 7, Wide(name, size, Title) + 4, 1.6f), new Color(Ink, 0.8f));
                Plain(this, new Vector2(right, y), T("OUT"), 18, Bad, HorizontalAlignment.Right, Title);
                continue;
            }
            int held = now.Owner.Count(o => o == side);
            Icon(this, "vent", new Vector2(vents + 7, y - 6), 17, held > 0 ? Sides.Colour(side) : new Color(1, 1, 1, 0.2f));
            Plain(this, new Vector2(vents + 20, y), $"{held}", 18, held > 0 ? Ink : Quiet, font: Strong);
            bool all = side == now.Eyes || now.Open || now.Winner >= 0;
            Plain(this, new Vector2(army, y), Counted(now.Army[side], all), 17, new Color("c9dae2"), font: Strong);
            if (bases) { string base_ = stands[side] == 0 ? T("not found") : Counted(stands[side], all); Plain(this, new Vector2(right, y), base_, Shrunk(base_, 17, right - army - Wide(Counted(now.Army[side], all), 17, Strong) - 10, Strong), stands[side] == 0 ? Quiet : Ink, HorizontalAlignment.Right, Strong); continue; }
            Plain(this, new Vector2(right, y), $"{now.Score[side]:N0}", 21, Ink, HorizontalAlignment.Right, Title);
            Bar(this, new Rect2(x, y + 4, right - x, 2.5f), now.Score[side] / (float)Battle.Match.PointsToWin, Sides.Colour(side));
        }
    }
}
