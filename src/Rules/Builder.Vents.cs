namespace TidebreakWars.Rules;

// An extractor pays for itself in two minutes. Half of those that a computer lost fell sooner, and nearly all of them where one had fallen just before: whoever shot the first one
// still stood there. So a place where one did not pay for itself is left alone for a while, and among the others it takes one where it knows of no enemies. docs/clever.md.
public sealed partial class Builder
{
    private const int PaysBack = 2 * Minute;
    private const int Shuns = 2 * Minute;           // so long nothing is built where one did not pay for itself

    private readonly int[] _pumpsSince;             // for each vent: since when an extractor of its own stands there, or -1
    private readonly int[] _shuns;                  // for each vent: until when it is left alone

    private void NoteVents()
    {
        if (!Has(Thought.Shuns)) return;
        for (int v = 0; v < _pumpsSince.Length; v++)
        {
            bool stands = _match.Extractors[v] is >= 0 and var i && _world.Player[i] == _player;
            if (stands && _pumpsSince[v] < 0) _pumpsSince[v] = _world.Tick;
            else if (!stands && _pumpsSince[v] >= 0)
            {
                if (_world.Tick - _pumpsSince[v] < PaysBack) _shuns[v] = _world.Tick + Shuns;
                _pumpsSince[v] = -1;
            }
        }
    }

    /// <summary>Whether a free vent is worth an extractor now. Whoever has none at all takes what there is.</summary>
    private bool IsWorthIt(int vent) => !Has(Thought.Shuns) || Count(_extractor) == 0 || _shuns[vent] <= _world.Tick && !Guarded(Map.Vents[vent].Cell);

    /// <summary>How far a vent is for it, as a square. One to which the enemy has no longer way counts as further off: of two that are about as near it takes the quiet one first.</summary>
    private long WayToVent(int cell)
    {
        long own = Far(Base, cell);
        if (!Has(Thought.Quiet) || EnemyHome(cell) is not (>= 0 and var home)) return own;
        return own * (100 + Math.Min(100, own * 100 / Math.Max(1, Far(home, cell)))) / 100;
    }
}
