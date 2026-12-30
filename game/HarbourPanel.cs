using Godot;
using static TidebreakWars.Game.Look;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

/// <summary>King of the harbour: a strip below the tide clock with the time of each team. The one whose clock runs is lit. A click shows the harbour.</summary>
public sealed partial class HarbourPanel(Hud hud) : HudPart(hud)
{
    protected override double Rests => 0.05;
    private const float High = 42, Edge = 8, Sign_ = 46, MostWide = 150;

    /// <summary>Where it ends, or the end of the tide clock when there is no harbour.</summary>
    public float Bottom => Hud.Part<TideClock>().Box.End.Y + (Battle.Now.Harbour is null ? 0 : 6 + High);
    /// <summary>What it says of each team, for the self-test, and the strip itself.</summary>
    public IReadOnlyList<(int Side, string Time, Rect2 Box)> Rows => _rows;
    private readonly List<(int Side, string Time, Rect2 Box)> _rows = [];
    public Rect2 Strip { get; private set; }
    /// <summary>When it moves, as it is written, or nothing.</summary>
    public string Moves { get; private set; } = "";

    protected override void Paint(Snapshot now)
    {
        _rows.Clear();
        Moves = "";
        if (now.Harbour is not { } harbour) return;
        int[] sides = [.. Enumerable.Range(0, Sides.Count).OrderBy(s => s == Sides.Own ? 0 : 1)];
        Moves = harbour.Next >= 0 ? Minutes(harbour.MovesIn + Tide.TicksPerSecond - 1) : "";
        float moves = Moves == "" ? 0 : 78, room = Hud.Part<TideClock>().Main.Size.X - Sign_ - moves - Edge, each = Math.Min(MostWide, room / sides.Length), wide = Sign_ + each * sides.Length + moves + Edge;
        var box = Strip = new Rect2(Size.X / 2 - wide / 2, Hud.Part<TideClock>().Box.End.Y + 6, wide, High);
        Box(this, box);
        Turn(this, box);
        bool blinks = harbour.Contested, lit = Hud.Alarms.Lights(AlarmKind.Harbour); // gold, and still
        Icon(this, "anchor", box.Position + new Vector2(25, High / 2), 26, blinks ? Gold : harbour.Holder >= 0 ? Sides.Colour(harbour.Holder).Lightened(0.15f) : Ink);
        for (int n = 0; n < sides.Length; n++)
        {
            int side = sides[n];
            var cell = new Rect2(box.Position.X + Sign_ + n * each, box.Position.Y + 5, each - 4, High - 10);
            bool runs = harbour.Holder == side, out_ = now.Out[side], near = harbour.Held[side] >= Harbour.Goal * 9 / 10;
            float strength = out_ ? 0.4f : 1;
            Color colour = Sides.Colour(side);
            Part(this, cell, new Color(colour, runs ? 0.38f : 0.10f), runs ? blinks ? Gold : colour.Lightened(0.2f) : null, 2);
            string time = Minutes(harbour.Held[side]);
            int size = each > 60 ? Kit.Text : Kit.Small;
            float words = Wide(time, size, Title), whole = 20 + words, x = cell.GetCenter().X - whole / 2;
            Sides.Draw(this, new Vector2(x + 7, cell.Position.Y + 14), 6.5f, side, strength);
            Plain(this, new Vector2(x + 20, cell.Position.Y + 14 + size * 0.36f), time, size, new Color(lit && near && runs ? Hud.Alarms.Red : Ink, strength), font: Title);
            var bar = new Rect2(cell.Position.X + 5, cell.End.Y - 5, cell.Size.X - 10, 3);
            DrawRect(bar, new Color(1, 1, 1, 0.14f));
            DrawRect(bar with { Size = new Vector2(bar.Size.X * Math.Min(1, harbour.Held[side] / (float)Harbour.Goal), 3) }, new Color(colour, strength));
            _rows.Add((side, time, cell));
        }
        if (Moves != "")
        {
            // An arrow, and when it goes.
            float x = box.End.X - moves;
            Icon(this, "right", new Vector2(x + 12, box.Position.Y + High / 2), 18, Quiet);
            Plain(this, new Vector2(x + 25, box.Position.Y + High / 2 + 8), Moves, Kit.Text, Ink, font: Title);
        }
        Rect2 turns = Seen(new Rect2(box.End.X - moves, box.Position.Y, moves, box.Size.Y)); // the arrow leads to the next harbour, all the rest to this one
        Vector2 At(int cell) => new Vector2(Map.CentreX(cell), Map.CentreY(cell)) / 1000;
        Button(box, press => Battle.LookAt(At(harbour.Next >= 0 && Moves != "" && turns.HasPoint(press.Position) ? harbour.Next : harbour.Cell)), new Tip(T("King of the harbour"), T("The first team with 10:00 wins.")));
    }
}
