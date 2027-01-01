using Godot;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

// --lives=4: only how a building lives while it stands there: so many pictures from near and as many from the height of play, a second and a half apart. --busy: it works. --loaded=0.9: how far
// a great weapon is loaded. See docs/bases-work.md and tools/base_life.py.
public partial class Inspect
{
    private async Task Lives(UnitType type, int one, Action<float, float, float> see, Action<float> above, float side, int count)
    {
        async Task Rest(float seconds) { int until = World.Tick + Mathf.RoundToInt(seconds * Tide.TicksPerSecond); while (World.Tick < until) await Frame(); }
        if (GetWindow() is { Size.X: > 700 } window) (window.MinSize, window.Size) = (Vector2I.Zero, new Vector2I(640, 360)); // enough, and quick
        bool busy = OS.GetCmdlineUserArgs().Contains("--busy");
        while ((World.Tick - World.Born[one]) / (float)Tide.TicksPerSecond < 9) { _battle.WorksForShow = busy ? one : -1; await Frame(); }
        see(side, 16, 0.86f);
        for (int n = 0; n < count; n++) { await Take($"{type.Id}-near-{n + 1}"); await Rest(1.5f); }
        above(95);
        for (int n = 0; n < 3; n++) await Frame();
        for (int n = 0; n < count; n++) { await Take($"{type.Id}-play-{n + 1}"); await Rest(1.5f); }
        _battle.WorksForShow = -1;
    }
}
