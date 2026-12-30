namespace TidebreakWars.Rules;

// Nearly everything that aircraft destroy on the way falls where nobody can hit them, while the same side has more than enough
// against them somewhere else. So who can hit them comes to those who cannot, and these come to meet him.
public sealed partial class Builder
{
    private const long UnderThem = 75_000L * 75_000; // square mm: who is this near to them is in danger
    private const int CoverIn = 40 * Second;        // from further away help comes too late
    private readonly int[] _coversUntil;            // for each unit: how long it is on its way to help or to be helped
    private int _coverAgain;

    /// <summary>For the match tool: how often somebody was called.</summary>
    internal int Covered { get; private set; }

    /// <summary>Looks for its own units under aircraft that they cannot hit, and brings the nearest who can.</summary>
    private void BringCover()
    {
        if (!Has(Thought.Covers) && !Has(Thought.Meets) || _world.Tick < _coverAgain) return;
        List<(int Unit, int At)> left = [.. Enemies().Where(e => _world.Kind[e.Unit] == Mover.Air && _world.TypeOf(e.Unit) is { Damage: > 0, Jet: false, OneWay: false } && View.CanSee(e.Unit))];
        if (left.Count == 0) return;
        _coverAgain = _world.Tick + 4 * Second;
        while (left.Count > 0)
        {
            (int first, int here) = left[0];
            int type = _world.Type[first], danger = 0;
            for (int n = left.Count - 1; n >= 0; n--)
                if (Far(left[n].At, here) < UnderThem) { danger += _world.TypeOf(left[n].Unit).Cost; left.RemoveAt(n); }
            // At its own door the guards do this already.
            if (Far(here, Base) < 130_000L * 130_000) continue;
            int[] prey = [.. _mine.Where(i => IsSoldier(i) && _world.Kind[i] is not (Mover.Ship or Mover.Air) && Far(_world.CellOf(i), here) < UnderThem && !Hits(i, type))];
            if (Strength(prey) < 2) continue;
            int there = MiddleOf(prey), help = 0;
            var called = new List<int>();
            foreach ((int i, int time) in _mine.Where(i => IsSoldier(i) && Hits(i, type) && !Rests(i) && _world.Health[i] > _world.TypeOf(i).Health * 40).Select(i => (i, Time: Metres(_world.CellOf(i), there) * 1000 / Math.Max(1, _world.SpeedOf(i)))).Where(h => h.Time < CoverIn).OrderBy(h => h.Time).ThenBy(h => h.i))
            {
                if (help >= danger * 3 / 2) break;
                if (Far(_world.CellOf(i), here) >= UnderThem && !CanCross(_world.CellOf(i), there, [i])) continue;
                help += _world.TypeOf(i).Cost;
                if (Far(_world.CellOf(i), here) >= UnderThem) called.Add(i);
            }
            // Too few would only fall with them.
            if (called.Count == 0 || help * 3 < danger * 2) continue;
            int[] come = [.. called.Where(i => _coversUntil[i] < _world.Tick)];
            if (Has(Thought.Covers) && come.Length > 0)
            {
                foreach (int i in come) (_coversUntil[i], _sentAt[i]) = (_world.Tick + 10 * Second, _world.Tick);
                Give(OrderKind.AttackMove, there, come, cautious: true);
                Covered++;
                LastTrick = ("cover", _world.Tick, MiddleOf([.. come]), there, come);
            }
            int from = MiddleOf([.. called]);
            int[] go = [.. prey.Where(i => _coversUntil[i] < _world.Tick)];
            if (!Has(Thought.Meets) || go.Length == 0 || !CanCross(there, from, go)) continue;
            foreach (int i in go) (_coversUntil[i], _sentAt[i]) = (_world.Tick + 10 * Second, _world.Tick);
            Give(OrderKind.Move, from, go, cautious: true);
        }

        bool IsSoldier(int i) => _role[i] is Post.Army or Post.Attacker or Post.Raider && _world.TypeOf(i) is { Damage: > 0, Jet: false, OnlySinks: false } && !_world.IsAboard(i);
        bool Hits(int i, int type) => _world.Types.GunFor(_world.Type[i], type) != null;
    }
}
