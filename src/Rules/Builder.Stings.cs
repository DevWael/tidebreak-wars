namespace TidebreakWars.Rules;

// What flies only once and explodes. With the army it fell to the first flak, or was gone over an extractor. So it waits at home, and goes for one dear thing that its side sees:
// as many as it takes and not one more, and only where hardly anybody shoots at what flies. docs/jobs.md.
public sealed partial class Builder
{
    private const long StingsWithin = 700_000L * 700_000; // square mm from where they wait
    private const int LeastPrey = 900;              // brine-fire: for less they stay
    private int _nextSting;

    private bool Stings(UnitType type) => type is { OneWay: true, Mover: Mover.Air } && Has(Thought.Stings);

    private void SendStings()
    {
        if (!Has(Thought.Stings) || _world.Tick < _nextSting) return;
        _nextSting = _world.Tick + 3 * Second;
        int[] ready = [.. _mine.Where(i => _role[i] == Post.Army && Stings(_world.TypeOf(i)) && _world.Aim[i] < 0 && _world.Order[i] is not OrderKind.Attack)];
        if (ready.Length == 0) return;
        int first = ready[0], from = _world.CellOf(first), best = -1, number = 0;
        UnitType type = _world.TypeOf(first);
        long most = 0;
        foreach ((int enemy, int at) in Enemies())
        {
            UnitType prey = _world.TypeOf(enemy);
            if (!View.CanSee(enemy) || prey.IsOfPlace || prey.Cost < LeastPrey || Far(from, at) > StingsWithin || _world.Types.GunFor(type.Index, prey.Index) is not { } gun) continue;
            long harm = (long)_world.Types.Blow(type.Index, prey.Index) * gun.HitChance / 100 * type.Figures;
            if (harm <= 0) continue;
            int takes = (int)(_world.Health[enemy] / harm) + 1;
            if (takes > ready.Length) continue;
            // What stands on the way takes some of them.
            long worth = prey.Cost * 1000L / (takes * type.Cost + Flak(from, at) / 2);
            if (worth > most) (most, best, number) = (worth, enemy, takes);
        }
        if (best < 0 || most < 1000) return;       // it has to be worth more than those who go
        int[] go = [.. ready.Where(i => _world.Type[i] == type.Index).OrderBy(i => Far(_world.CellOf(i), _world.CellOf(best))).ThenBy(i => i).Take(number)];
        if (go.Length < number) return;
        foreach (int i in go) _sentAt[i] = _world.Tick;
        _match.Give(new Command(_player, OrderKind.Attack, -1, _world.IdOf(best), [.. go.Select(_world.IdOf)]));
    }
}
