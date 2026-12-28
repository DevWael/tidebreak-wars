namespace TidebreakWars.Rules;

// Only for the hunt for faults in the match tool: what a unit has in mind, in a few words.
public sealed partial class World
{
    /// <summary>It stands for a good reason: the sea closes the way or has left a ship on the sand, a wall has to fall first, or something holds it.</summary>
    internal bool HasToWait(int i) => Kind[i] == Mover.Ship && Map.IsClosed(Mover.Ship, CellOf(i), Tick) || WaitingForTide(i) || _breach[i] != 0 || _drag[i] >= 100 || _stunned[i] || _hook[i] != 0;

    /// <summary>For whoever looks for the reason why a unit does not get on.</summary>
    internal string MindOf(int i)
    {
        string way = IsMoving(i) ? $"way {_next[i]}/{_path[i].Count} next {Map.CentreX(_path[i][_next[i]].Cell) / 1000.0:F0},{Map.CentreY(_path[i][_next[i]].Cell) / 1000.0:F0} open {_path[i][_next[i]].NotBefore - Tick}" : "no way";
        int near = Enumerable.Range(0, Count).Where(o => o != i && Alive[o] && Kind[o] is not (Mover.Air) && _within[o] == 0 && !IsLifted(o)).OrderBy(o => DistanceBetween(i, o)).FirstOrDefault(-1);
        return $"{X[i] / 1000.0:F1},{Y[i] / 1000.0:F1} {Order[i]} goal {_goal[i]} later {_later[i]} {way}, idle {_idle[i]}, queued {_queued[i]}, step {_step[i]}, stands {_sits[i]}, locked {Locked[i]}, aim {Aim[i]}, slow {_slow[i]}, slips {Math.Max(0, _slip[i] - Tick)}, faces {FaceX[i]},{FaceY[i]}, push {_pushX[i]},{_pushY[i]}, busy {_busyUntil[i] - Tick}, drag {_drag[i]}, {Stances[i]}"
            + (near < 0 ? "" : $", beside {TypeOf(near).Id} {near} of {Player[near]} {Numbers.Sqrt(DistanceBetween(i, near)) / 1000.0:F1} m away {Order[near]} {(IsMoving(near) ? "moving" : "standing")}");
    }
}
