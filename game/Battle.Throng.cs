using Godot;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

// Where many stand and fight, the lost make room: they burn shorter and sink sooner, so that one sees who still lives.
// Alone on a plain a wreck lies as long as ever. Only what one sees changes: docs/battle-look.md.
public sealed partial class Battle
{
    private const int Many = 8;            // living ones near a wreck
    private const float Near = 26;         // m
    private const int LookEvery = 10;      // ticks

    /// <summary>Whether so many stand around a place that a wreck would hide them.</summary>
    private bool IsThronged(Vector3 place)
    {
        int there = 0;
        for (int i = 0; i < Now.Count; i++)
            if (Now.Alive[i] && Now.Kind[i] != Mover.Fixed && Math.Abs(Now.Place[i].X - place.X) < Near && Math.Abs(Now.Place[i].Z - place.Z) < Near && ++there >= Many) return true;
        return false;
    }

    /// <summary>Call it after a tick.</summary>
    private void MakeRoom()
    {
        if (Now.Tick % LookEvery != 0) return;
        for (int n = 0; n < _wrecks.Count; n++)
        {
            var one = _wrecks[n];
            // What falls from the sky needs its time, and what the tide has drowned stays, so that one sees what it did.
            if (one.Drowned || one.Type.Mover == Mover.Air || _clock - one.Born < 2 || !IsThronged(one.Place)) continue;
            _wrecks[n] = one with { Born = one.Born - 1.5 * LookEvery / Tide.TicksPerSecond };
        }
        foreach (Breakage.Broken one in _breakage.All)
        {
            if (one.Lives || one.Keeps || one.Tag is not Remains { Type.IsBuilding: false } it || it.Scene.How is not (Ruin.Vehicle or Ruin.Crash) || it.Type.IsGiant) continue;
            float age = (float)(_clock - one.Born), least = Math.Max(age, 5);
            if (age < 3 || one.Stays <= least || !IsThronged(one.Where.Origin)) continue;
            (one.Stays, one.Sinks) = (least, 2.5f);
        }
    }
}
