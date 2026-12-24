using Godot;
using static TidebreakWars.Game.Look;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

/// <summary>The tide clock at the top: the phase of the sea and the time to the next one.</summary>
public sealed partial class TideClock(Hud hud) : HudPart(hud)
{
    private static readonly Color[] PhaseColour = [new("e7c98f"), new("8fdcf5"), new("4fb4f0"), new("8fdcf5")];

    protected override void Paint(Snapshot now)
    {
        TidePhase phase = Tide.Phase(now.Tick);
        int left = Tide.TicksToNextPhase(now.Tick) + Tide.TicksPerSecond - 1;
        var box = new Rect2(Size.X / 2 - 300, 14, 600, 92);
        Box(this, box);
        Area(box);
        bool urgent = left < 11 * Tide.TicksPerSecond && phase is TidePhase.Ebb or TidePhase.Flood && left < 11 * Tide.TicksPerSecond;
        Text(this, box.Position + new Vector2(18, 40), phase.ToString().ToUpper(), 32, PhaseColour[(int)phase]);
        string next = phase switch { TidePhase.Ebb => "Sea returns in", TidePhase.Rising => "Flood in", TidePhase.Flood => "Sea leaves in", _ => "Ebb in" };
        Text(this, box.Position + new Vector2(582, 40), Minutes(left), 32, urgent && Clock % 0.6 < 0.3 ? Bad : Ink, HorizontalAlignment.Right);
        Text(this, box.Position + new Vector2(494, 38), next, 20, Quiet, HorizontalAlignment.Right);
        float x = box.Position.X + 18, full = 564;
        int[] length = [90, 60, 90, 60];
        for (int p = 0; p < 4; p++)
        {
            float width = full * length[p] / 300f;
            bool on = p == (int)phase;
            var part = new Rect2(x, box.Position.Y + 54, width - 4, 24);
            DrawRect(part, on ? PhaseColour[p] : new Color(1, 1, 1, 0.12f));
            DrawString(Letters, part.Position + new Vector2(0, 18), ((TidePhase)p).ToString(), HorizontalAlignment.Center, width - 4, 16, on ? new Color("06121a") : Quiet);
            x += width;
        }
        float marker = box.Position.X + 18 + full * (now.Tick % Tide.Cycle) / Tide.Cycle;
        DrawRect(new Rect2(marker - 2, box.Position.Y + 49, 4, 34), Gold);
    }
}
