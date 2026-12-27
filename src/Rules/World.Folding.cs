namespace TidebreakWars.Rules;

// A base building that unfolds out of its vehicle, or folds up into it again. For the time that takes it is a building
// that stands still. Match.BaseVehicle has the rules around it.
public sealed partial class World
{
    /// <summary>How long a base takes to unfold, and to fold up.</summary>
    public const int FoldTicks = 10 * Tide.TicksPerSecond;
    private readonly int[] _folds;                  // of a building: the tick in which it has unfolded, below 0 that in which it has folded up, or 0

    /// <summary>A base that unfolds or folds up: it makes, powers and earns nothing yet.</summary>
    public bool IsFolding(int i) => _folds[i] != 0;
    /// <summary>It is on its way back into a vehicle.</summary>
    public bool FoldsUp(int i) => _folds[i] < 0;
    /// <summary>Ticks until it has unfolded or folded up.</summary>
    public int FoldLeft(int i) => _folds[i] == 0 ? 0 : Math.Max(0, Math.Abs(_folds[i]) - Tick);
    /// <summary>How far a base is unfolded, from 0 to 1000. Every other building is so altogether.</summary>
    public int UnfoldedOf(int i) => _folds[i] == 0 ? 1000 : _folds[i] > 0 ? 1000 - FoldLeft(i) * 1000 / FoldTicks : FoldLeft(i) * 1000 / FoldTicks;

    /// <summary>Lets a base unfold or fold up. One that turns round on half of the way has only that half to go back.</summary>
    internal void Fold(int i, bool up)
    {
        if (_folds[i] != 0 && FoldsUp(i) == up) return;
        int left = _folds[i] == 0 ? FoldTicks : FoldTicks - FoldLeft(i);
        _folds[i] = up ? -(Tick + left) : Tick + left;
    }

    /// <summary>A building that has just been put there begins to unfold, or it goes on with that for a new owner.</summary>
    internal void BeginFold(int i, int state) => _folds[i] = state;
    internal int FoldState(int i) => _folds[i];
}
