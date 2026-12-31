namespace TidebreakWars.Rules;

// Whoever has clearly won and waits for dry ground gives the other one eight minutes to build again, and matches went on like that for half an hour. So as long as the sea
// is in the way of his tanks, everything of his that floats or flies goes by itself, and his factories make more of it. docs/clever.md.
public sealed partial class Builder
{
    private const int Wave = 8;                     // the group of a split attack that comes over the water: _wing
    private const int LeastWave = 10;               // strength
    private int _nextWave;

    /// <summary>Whether it finishes somebody and its tanks cannot go there now.</summary>
    private bool WaitsForGround => Has(Thought.Waves) && IsLast && _rival >= 0 && TimeToCross() <= 45 * Second && !OpensByRoad();

    /// <summary>Whether a unit minds neither land nor water. What flies from an airfield has its own orders.</summary>
    private static bool MindsNoSea(UnitType type) => type is { Damage: > 0, IsBuilding: false, Jet: false, OnlySinks: false, OnlyProtects: false, IsGiant: false } && type.Mover is Mover.Hover or Mover.Air;

    private void SendWave()
    {
        if (_world.Tick < _nextWave || !WaitsForGround) return;
        _nextWave = _world.Tick + 4 * Second;
        int[] ready = [.. _mine.Where(i => MindsNoSea(_world.TypeOf(i)) && !Stings(_world.TypeOf(i)) && (_role[i] == Post.Army && !Rests(i) || _role[i] == Post.Attacker && _wing[i] != Wave && _world.Order[i] == OrderKind.None && _world.Aim[i] < 0) && _world.Health[i] > _world.TypeOf(i).Health * 60)];
        if (ready.Length == 0) return;
        int fresh = Strength(ready), all = fresh + Strength(_mine.Where(i => _role[i] == Post.Attacker && _wing[i] == Wave));
        if (fresh < LeastWave || all < FearedThere() || Goal(Base, false, true) is not (>= 0 and var goal)) return;
        foreach (int i in ready) (_role[i], _wing[i], _gathers[i]) = (Post.Attacker, Wave, false);
        Give(OrderKind.AttackMove, goal, ready, cautious: true);
        _attacks++;
    }
}
