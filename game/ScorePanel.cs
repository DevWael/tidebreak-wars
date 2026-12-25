using Godot;
using static TidebreakWars.Game.Look;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

/// <summary>Points, vents and army size of all teams.</summary>
public sealed partial class ScorePanel(Hud hud) : HudPart(hud)
{
    private const int WideBox = 430, High = 122;

    private const int Row = 26, Head = 34;

    private float Top => Battle.Base == null ? 12 : Hud.Part<ResourcePanel>().Bottom + 6;
    /// <summary>Where it ends, or the panel above it when there is nothing to show.</summary>
    public float Bottom => Sides.Many ? Top + Head + Sides.Count * Row + 8 : Battle.Base != null ? 0 : 12 + High;
    /// <summary>What it says of each team, for the self-test: its name as it is written, and how wide that is with the room it has.</summary>
    public IReadOnlyList<(int Side, string Name, float Wide, float Room, bool Out)> Rows => _rows;
    private readonly List<(int Side, string Name, float Wide, float Room, bool Out)> _rows = [];

    protected override void Paint(Snapshot now)
    {
        if (Sides.Many) { PaintTeams(now); return; }
        if (Battle.Base != null) return; // there the base counts, not points
        var box = new Rect2(16, 12, WideBox, Bottom - 12);
        Box(this, box);
        Area(box);
        string[] name = ["YOU", "ENEMY"];
        float x = box.Position.X + 20, right = box.End.X - 20, vents = x + 74, army = vents + (Dots(now) ? Math.Max(64, now.Owner.Length * 20) : 84) + 12;
        Plain(this, new Vector2(vents, box.Position.Y + 26), "VENTS", 17, Quiet, font: Title);
        Plain(this, new Vector2(army, box.Position.Y + 26), "ARMY", 17, Quiet, font: Title);
        Plain(this, new Vector2(right, box.Position.Y + 26), $"POINTS, {Battle.Match.PointsToWin:N0} WIN", 17, Quiet, HorizontalAlignment.Right, Title);
        for (int team = 0; team < 2; team++)
        {
            float y = box.Position.Y + 54 + team * 42;
            Plain(this, new Vector2(x, y), name[team], 23, Sides.Colour(team), font: Title);
            // A flame for each vent on the map, lit for those that this side holds.
            int held = now.Owner.Count(o => o == team);
            if (!Dots(now)) { Icon(this, "vent", new Vector2(vents + 8, y - 8), 20, Sides.Colour(team)); Plain(this, new Vector2(vents + 22, y), $"{held} of {now.Owner.Length}", 19, new Color("c9dae2"), font: Strong); }
            else for (int v = 0; v < now.Owner.Length; v++) Icon(this, "vent", new Vector2(vents + 8 + v * 20, y - 8), 20, v < held ? Sides.Colour(team) : new Color(1, 1, 1, 0.13f));
            // Of the enemy only what is in sight is known.
            bool all = team == Sides.Own || now.Open || now.Winner >= 0;
            Plain(this, new Vector2(army, y), $"{now.Army[team]}{(all ? "" : " seen")}", 19, new Color("c9dae2"), font: Strong);
            Plain(this, new Vector2(right, y), $"{now.Score[team]:N0}", 28, Ink, HorizontalAlignment.Right, Title);
            Bar(this, new Rect2(x, y + 7, right - x, 6), now.Score[team] / (float)Battle.Match.PointsToWin, Sides.Colour(team));
        }
        Button(new Rect2(box.Position, box.Size.X, High), _ => { }, new Tip($"First to {Battle.Match.PointsToWin:N0} points wins", "Each vent that a side holds earns one point a second."));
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
        Area(box);
        float x = box.Position.X + 20, right = box.End.X - 16, vents = x + 190, army = x + 262, y = box.Position.Y + 24;
        Plain(this, new Vector2(x, y), $"{now.Out.Count(o => !o)} OF {Sides.Count} TEAMS", 16, Quiet, font: Title);
        Plain(this, new Vector2(vents, y), "VENTS", 16, Quiet, font: Title);
        Plain(this, new Vector2(army, y), "ARMY", 16, Quiet, font: Title);
        Plain(this, new Vector2(right, y), bases ? "BASE" : $"{Battle.Match.PointsToWin:N0} WIN", 16, Quiet, HorizontalAlignment.Right, Title);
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
            string tip = $"{Sides.FullName(side)}{(own ? ": you" : "")}";
            Button(row, _ => { }, new Tip(tip, gone ? "This team has lost everything." : string.Join(", ", Sides.NationsOf(side).Select(n => n.Name)) + (bases ? ". Of the others it says only what you have seen." : $". The first to {Battle.Match.PointsToWin:N0} points wins. Each vent earns one a second.")));
            if (gone)
            {
                DrawRect(new Rect2(x + 16, y - 7, Wide(name, size, Title) + 4, 1.6f), new Color(Ink, 0.8f));
                Plain(this, new Vector2(right, y), "OUT", 18, Bad, HorizontalAlignment.Right, Title);
                continue;
            }
            int held = now.Owner.Count(o => o == side);
            Icon(this, "vent", new Vector2(vents + 7, y - 6), 17, held > 0 ? Sides.Colour(side) : new Color(1, 1, 1, 0.2f));
            Plain(this, new Vector2(vents + 20, y), $"{held}", 18, held > 0 ? Ink : Quiet, font: Strong);
            bool all = own || now.Open || now.Winner >= 0;
            Plain(this, new Vector2(army, y), $"{now.Army[side]}{(all ? "" : " seen")}", 17, new Color("c9dae2"), font: Strong);
            if (bases) { Plain(this, new Vector2(right, y), stands[side] == 0 ? "not found" : $"{stands[side]}{(all ? "" : " seen")}", 17, stands[side] == 0 ? Quiet : Ink, HorizontalAlignment.Right, Strong); continue; }
            Plain(this, new Vector2(right, y), $"{now.Score[side]:N0}", 21, Ink, HorizontalAlignment.Right, Title);
            Bar(this, new Rect2(x, y + 4, right - x, 2.5f), now.Score[side] / (float)Battle.Match.PointsToWin, Sides.Colour(side));
        }
    }
}
