using Godot;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

// Development only: what tools/hand.py and tools/two.py need from the game. Without TIDE_JUMPS nothing of it does anything.
public partial class Main
{
    // The file that says how many seconds the match shall play ahead without a picture. With ".dark" behind its name nothing is drawn but what ".look" asks for, and that one goes when the picture is there.
    private static readonly string Jumps = OS.IsDebugBuild() ? OS.GetEnvironment("TIDE_JUMPS") : "";
    private ulong _says;
    private int _lit, _jumpEnds = -1;

    /// <summary>The clock of a match with friends when tools/two.py lets both programs stand still between two looks. That time does not count, or each would take the other for gone.</summary>
    internal static readonly Func<long>? HandClock = Jumps.Length == 0 ? null : AwakeClock();

    private static Func<long> AwakeClock()
    {
        object door = new();
        long last = System.Environment.TickCount64, awake = last;
        return () => { lock (door) { long now = System.Environment.TickCount64; awake += Math.Min(now - last, 1000); last = now; return awake; } };
    }

    private void Jump()
    {
        if (Jumps.Length == 0) return;
        if (Time.GetTicksMsec() > _says) { _says = Time.GetTicksMsec() + 2000; GD.Print($"HAND {_says / 1000} s, frame {Engine.GetProcessFrames()}, drawn {Engine.GetFramesDrawn()}, tick {_battle?.Now.Tick}, {RenderingServer.RenderLoopEnabled}"); }
        if (!System.IO.File.Exists(Jumps + ".look")) _lit = 0;
        else if (++_lit == 3) System.IO.File.Delete(Jumps + ".look"); // two whole pictures: the second shows what the first has changed
        if (System.IO.File.Exists(Jumps + ".dark")) GetViewport().Disable3D = !(RenderingServer.RenderLoopEnabled = _lit is 1 or 2); // the loop alone does not hold it back: some pages draw all the same
        if (_battle is not { Paused: false } battle || !System.IO.File.Exists(Jumps)) { _jumpEnds = -1; return; }
        if (battle.Together is not { } friends)
        {
            battle.SkipTo(battle.Match.World.Tick + (int)(System.IO.File.ReadAllText(Jumps).ToFloat() * Tide.TicksPerSecond));
            System.IO.File.Delete(Jumps);
            return;
        }
        // With friends nobody can run ahead: the match itself goes as fast as both computers can, and then as before.
        if (_jumpEnds < 0) _jumpEnds = battle.Now.Tick + (int)(System.IO.File.ReadAllText(Jumps).ToFloat() * Tide.TicksPerSecond);
        if (battle.Now.Tick < _jumpEnds && battle.Now.Winner < 0) { if (friends.Percent != 1600) friends.SetPace(1600, false); return; }
        friends.SetPace(100, false);
        System.IO.File.Delete(Jumps);
        _jumpEnds = -1;
    }
}
