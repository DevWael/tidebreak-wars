using Godot;
using TidebreakWars.Together;

namespace TidebreakWars.Game;

/// <summary>The plan of a tournament: every match as a box with its two people, the winner in gold, and lines to where he goes next. docs/evening.md</summary>
public sealed partial class TourneyPlan(Tourney tourney, Func<ulong, (string Name, string Country, int Colour)> who) : Control
{
    public override void _Ready() => (MouseFilter, TextureFilter) = (MouseFilterEnum.Ignore, TextureFilterEnum.LinearWithMipmaps);
    public override void _Process(double delta) => QueueRedraw(); // the match that comes next breathes

    private int RoundOf(int duel) => tourney.Duels[duel] is var d && d.FromA < 0 && d.FromB < 0 ? 0 : 1 + Math.Max(d.FromA < 0 ? 0 : RoundOf(d.FromA), d.FromB < 0 ? 0 : RoundOf(d.FromB));

    public override void _Draw()
    {
        Look.Turn(this);
        int count = tourney.Duels.Length, next = tourney.Next, rounds = tourney.IsRound ? 1 : 1 + RoundOf(count - 1);
        int[] round = [.. Enumerable.Range(0, count).Select(n => tourney.IsRound ? 0 : rounds - 1 - Depth(n))];
        float crown = 130, gap = tourney.IsRound ? 0 : 34, wide = Math.Min(340, (Size.X - crown - gap * rounds) / rounds), row = Math.Clamp(Size.Y / Math.Max(1, round.GroupBy(r => r).Max(g => g.Count())) - 12, 52, 84);
        float left = (Size.X - crown - rounds * (wide + gap)) / 2; // it stands in the middle
        var place = new Vector2[count];                      // the middle of the left edge
        foreach (int n in Enumerable.Range(0, count).OrderBy(n => round[n]))
        {
            Duel duel = tourney.Duels[n];
            int[] same = [.. Enumerable.Range(0, count).Where(m => round[m] == round[n])];
            float y = (Array.IndexOf(same, n) + 0.5f) * Size.Y / same.Length;
            // In the middle of those it comes from.
            float[] from = [.. new[] { duel.FromA, duel.FromB }.Where(f => f >= 0).Select(f => place[f].Y)];
            if (from.Length == 2) y = from.Average();
            place[n] = new Vector2(left + round[n] * (wide + gap), y);
        }
        foreach (int n in Enumerable.Range(0, count))
            foreach (int from in (ReadOnlySpan<int>)[tourney.Duels[n].FromA, tourney.Duels[n].FromB])
            {
                if (from < 0) continue;
                Vector2 a = place[from] + new Vector2(wide, 0), b = place[n] + new Vector2(0, from == tourney.Duels[n].FromA ? -row / 4 : row / 4);
                Color line = tourney.Duels[from].Won >= 0 ? Menu.Gold : new Color("4d6472");
                float middle = b.X - gap / 2;
                DrawPolyline([a, new(middle, a.Y), new(middle, b.Y), b], line, 2.5f, true);
            }
        for (int n = 0; n < count; n++) Box(tourney.Duels[n], new Rect2(place[n] - new Vector2(0, row / 2), wide, row), n == next);

        // The cup at the end, over the one who has won it.
        float at = left + rounds * (wide + gap) + crown / 2;
        var cup = new Vector2(at, tourney.IsRound ? Size.Y / 2 : place[count - 1].Y);
        if (!tourney.IsRound) DrawLine(place[count - 1] + new Vector2(wide, 0), cup - new Vector2(44, 0), tourney.Champion >= 0 ? Menu.Gold : new Color("4d6472"), 2.5f, true);
        Cups.Draw(this, cup - new Vector2(0, tourney.Champion >= 0 ? 14 : 0), 66, tourney.Champion >= 0 ? Menu.Gold : new Color("44525b"));
        if (tourney.Champion >= 0 && who(tourney.People[tourney.Champion]) is var best) Look.Plain(this, cup + new Vector2(0, 46), best.Name, Menu.Letters(best.Name, 24, crown - 6, Look.Title), Menu.Gold, HorizontalAlignment.Center, Look.Title);
        Look.Straight(this);
    }

    // How many matches lie between this one and the last.
    private int Depth(int duel) => Array.FindIndex(tourney.Duels, d => d.FromA == duel || d.FromB == duel) is >= 0 and var after ? 1 + Depth(after) : 0;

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
