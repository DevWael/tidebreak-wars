using Godot;
using TidebreakWars.Together;

namespace TidebreakWars.Game;

/// <summary>The plan of a tournament: every match as a box with its two people, the winner in gold, and lines to where he goes next. docs/evening.md</summary>
public sealed partial class TourneyPlan(Tourney tourney, Func<ulong, (string Name, string Country, int Colour)> who) : Control
{
    public override void _Ready() => (MouseFilter, TextureFilter) = (MouseFilterEnum.Ignore, TextureFilterEnum.LinearWithMipmaps);
    public override void _Process(double delta) => QueueRedraw(); // the match that comes next breathes

    // In the order from top to bottom: a match stands between the two that it comes from.
    private void Lay(int duel, int depth, List<(int Duel, int Depth)> all)
    {
        Duel it = tourney.Duels[duel];
        if (it.FromA >= 0) Lay(it.FromA, depth + 1, all);
        all.Add((duel, depth));
        if (it.FromB >= 0) Lay(it.FromB, depth + 1, all);
    }

    public override void _Draw()
    {
        Look.Turn(this);
        int count = tourney.Duels.Length, next = tourney.Next;
        var all = new List<(int Duel, int Depth)>();
        if (tourney.IsRound) for (int n = 0; n < count; n++) all.Add((n, 0)); else Lay(count - 1, 0, all);
        // The later a match, the further it stands to the end of the line, and below all of them the cup.
        const float step = 36, foot = 72;
        int most = all.Max(d => d.Depth);
        float each = (Size.Y - foot) / count, row = Math.Clamp(each - 12, 44, 92), wide = Size.X - most * step;
        var place = new Vector2[count]; // the middle of the left edge
        for (int n = 0; n < count; n++) place[all[n].Duel] = new Vector2((most - all[n].Depth) * step, (n + 0.5f) * each);
        for (int n = 0; n < count; n++)
            foreach (int from in (ReadOnlySpan<int>)[tourney.Duels[n].FromA, tourney.Duels[n].FromB])
            {
                if (from < 0) continue;
                Vector2 a = place[from] + new Vector2(step / 2, 0), b = place[n];
                DrawPolyline([a, new(a.X, b.Y), b], tourney.Duels[from].Won >= 0 ? Menu.Gold : new Color("4d6472"), 2.5f, true); // no text
            }
        for (int n = 0; n < count; n++) Box(tourney.Duels[n], new Rect2(place[n] - new Vector2(0, row / 2), wide, row), n == next);

        // The cup, and beside it the one who has won it.
        bool won = tourney.Champion >= 0;
        string best = won ? who(tourney.People[tourney.Champion]).Name : "";
        int letters = Menu.Letters(best, Kit.Title, Size.X - 90, Look.Title);
        float left = (Size.X - (won ? 58 + Look.Wide(best, letters, Look.Title) : 44)) / 2;
        Cups.Draw(this, new Vector2(left + 22, Size.Y - foot / 2 + 4), 44, won ? Menu.Gold : new Color("44525b")); // no text
        if (won) Look.Plain(this, new Vector2(left + 58, Size.Y - foot / 2 + 14), best, letters, Menu.Gold, font: Look.Title);
        Look.Straight(this);
    }

    private void Box(Duel duel, Rect2 box, bool next)
    {
        float light = 0.6f + 0.4f * Mathf.Sin(Time.GetTicksMsec() / 400f);
        DrawRect(box, new Color("0f2733", 0.92f));
        One(duel.A, new Rect2(box.Position, box.Size with { Y = box.Size.Y / 2 }), duel);
        One(duel.B, new Rect2(box.Position + new Vector2(0, box.Size.Y / 2), box.Size with { Y = box.Size.Y / 2 }), duel);
        DrawLine(box.Position + new Vector2(0, box.Size.Y / 2), box.Position + new Vector2(box.Size.X, box.Size.Y / 2), new Color(0, 0, 0, 0.6f), 1.5f);
        DrawRect(box, next ? new Color(Menu.Gold, light) : new Color("4d6472"), false, next ? 3 : 1.5f);
    }

    private void One(int person, Rect2 row, Duel duel)
    {
        if (person < 0) return;
        (string name, string country, int colour) = who(tourney.People[person]);
        bool won = duel.Won == person, lost = duel.Won >= 0 && !won;
        float dim = lost ? 0.42f : 1;
        DrawRect(new Rect2(row.Position, new Vector2(5, row.Size.Y)), new Color(colour >= 0 ? Sides.Shade(colour) : Menu.Quiet, dim));
        var flag = new Rect2(row.Position.X + 13, row.GetCenter().Y - 10, 30, 20);
        if (Nation.Find(country) is { } nation) Look.Unmirrored(this, nation.Flag, flag, new Color(1, 1, 1, dim));
        Look.Plain(this, new Vector2(flag.End.X + 10, row.GetCenter().Y + 7), name, Menu.Letters(name, 21, row.Size.X - 90, Look.Strong), won ? Menu.Gold : new Color(Menu.Ink, dim), font: Look.Strong);
        if (won) Look.Icon(this, "check", new Vector2(row.End.X - 18, row.GetCenter().Y), 18, Menu.Gold);
    }
}
