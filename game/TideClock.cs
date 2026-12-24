using Godot;
using static TidebreakWars.Game.Look;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

/// <summary>The tide clock at the top: the phase of the sea, the time to the next one, and how high the water stands through the whole cycle.</summary>
public sealed partial class TideClock(Hud hud) : HudPart(hud)
{
    private static readonly Color[] PhaseColour = [new("e7c98f"), new("8fdcf5"), new("4fb4f0"), new("8fdcf5")];
    private static readonly int[] Begins = [0, Tide.RisingAt, Tide.FloodAt, Tide.FallingAt, Tide.Cycle];

    public Rect2 Box => new(Size.X / 2 - 300, 12, 600, 114);

    protected override void Paint(Snapshot now)
    {
        Rect2 box = Box;
        Look.Box(this, box);
        Area(box);
        TidePhase phase = Tide.Phase(now.Tick);
        int left = Tide.TicksToNextPhase(now.Tick) + Tide.TicksPerSecond - 1;
        bool urgent = left < 11 * Tide.TicksPerSecond && phase is TidePhase.Ebb or TidePhase.Flood && left < 11 * Tide.TicksPerSecond;
        Plain(this, box.Position + new Vector2(20, 41), phase.ToString().ToUpper(), 35, PhaseColour[(int)phase], font: Title);
        // What it means for the player, in a few words.
        string means = phase switch { TidePhase.Ebb => "The flats are dry", TidePhase.Rising => "Get tanks to high ground", TidePhase.Flood => "Ships can cross the flats", _ => "Get ships to deep water" };
        Plain(this, box.Position + new Vector2(34 + Wide(phase.ToString().ToUpper(), 35, Title), 40), means, 17, Quiet);
        string next = phase switch { TidePhase.Ebb => "Sea returns in", TidePhase.Rising => "Flood in", TidePhase.Flood => "Sea leaves in", _ => "Ebb in" };
        Color colour = urgent && Clock % 0.6 < 0.3 ? Bad : Ink;
        string time = Minutes(left);
        Plain(this, box.Position + new Vector2(580, 41), time, 35, colour, HorizontalAlignment.Right, Title);
        Plain(this, box.Position + new Vector2(568 - Wide(time, 35, Title), 40), next, 19, urgent ? Bad : Quiet, HorizontalAlignment.Right);

        var bar = new Rect2(box.Position.X + 20, box.Position.Y + 76, 560, 24);
        DrawRect(bar, new Color(0, 0, 0, 0.45f));
        float at = now.Tick % Tide.Cycle / (float)Tide.Cycle;
        // The height of the water: flat, up, flat, down.
        float X(int tick) => bar.Position.X + bar.Size.X * tick / Tide.Cycle;
        float low = bar.End.Y - 4, high = bar.Position.Y + 3;
        Vector2[] line = [new(X(0), low), new(X(Tide.RisingAt), low), new(X(Tide.FloodAt), high), new(X(Tide.FallingAt), high), new(X(Tide.Cycle), low)];
        DrawColoredPolygon([.. line, bar.End, new Vector2(bar.Position.X, bar.End.Y)], new Color("2e9be0", 0.42f));
        DrawPolyline(line, new Color(Sea, 0.9f), 2, true);
        for (int p = 0; p < 4; p++)
        {
            bool on = p == (int)phase;
            var part = new Rect2(X(Begins[p]), bar.Position.Y, X(Begins[p + 1]) - X(Begins[p]), bar.Size.Y);
            if (on) DrawRect(part, new Color(PhaseColour[p], 0.30f));
            if (p > 0) DrawRect(new Rect2(part.Position.X - 1, part.Position.Y, 2, part.Size.Y), new Color(0, 0, 0, 0.55f));
            // The names stand above the water, so that neither the curve nor the marker runs through them.
            Plain(this, new Vector2(part.GetCenter().X, bar.Position.Y - 11), ((TidePhase)p).ToString().ToUpper(), 16, on ? PhaseColour[p] : Quiet, HorizontalAlignment.Center, Strong);
        }
        DrawRect(bar, new Color(Line, 0.6f), false, 1);
        float marker = bar.Position.X + bar.Size.X * at;
        DrawRect(new Rect2(marker - 4, bar.Position.Y - 3, 8, bar.Size.Y + 6), new Color(Gold, 0.25f));
        DrawRect(new Rect2(marker - 1.5f, bar.Position.Y - 3, 3, bar.Size.Y + 6), Gold);
        DrawColoredPolygon([new(marker - 6, bar.Position.Y - 7), new(marker + 6, bar.Position.Y - 7), new(marker, bar.Position.Y + 1)], Gold);
    }
}
