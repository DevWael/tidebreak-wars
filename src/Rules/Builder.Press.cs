namespace TidebreakWars.Rules;

// Matches of more than two players come to an end because computers finish what they begin. Four things do it: an army goes
// as one and nobody follows alone, it takes the roads that the sea never covers at every tide, it grows with the match, and
// an enemy who is nearly out comes before all others. Easy knows nothing of this.
public sealed partial class Builder
{
    private const int Follows = 6;                  // strength of a group that may follow an army that is out there

    /// <summary>The largest army that it waits for: it grows with the match, because those of the others do too.</summary>
    private int LargestFirst => !_presses ? 30 : Math.Clamp(_world.Tick / Minute * 2, 30, 50);

    private int _waited;                            // tides in which it did not dare to attack

    /// <summary>
    /// The strength it goes with: enough for what it expects there, and the larger part of what it has. With every tide in
    /// which it did not dare it asks for a quarter less, because waiting for ever wins nothing.
    /// </summary>
    private int Dares(int feared, bool sea)
    {
        if (sea) return Math.Min(_army, feared);
        int own = Strength(_mine.Where(i => _role[i] is Post.Army or Post.Attacker && _world.Kind[i] != Mover.Ship && !_world.TypeOf(i).Jet));
        for (int n = 0; n < Math.Min(4, _waited); n++) feared = feared * 3 / 4;
        return Math.Max(_habits.Attack * 2 / 3, Math.Min(LargestFirst, Math.Max(feared, own * 6 / 10)));
    }

    /// <summary>Whether a group is clearly stronger than all it expects at its rival. Then it goes for what decides the match.</summary>
    private bool IsStronger(int strength) => strength >= 8 && _rival >= 0 && strength * 2 >= FearedThere() * 3;

    /// <summary>Whether friends around an attacker are clearly stronger than the enemies there. Then a damaged tank stays: the way home would only cost the victory.</summary>
    private bool IsWinning(int unit, int[] away)
    {
        const long near = 70_000L * 70_000;
        int here = _world.CellOf(unit), foes = 0, friends = 0;
        foreach ((int at, int danger) in _armed) if (Far(at, here) < near) foes += danger * OneStrong;
        if (foes == 0) return false; // then there is time to go home
        foreach (int i in away) if (_world.DistanceBetween(i, unit) < near) friends += _world.TypeOf(i).Cost;
        return friends * 2 >= foes * 3;
    }

    /// <summary>
    /// Whether those who are ready are enough to go. An army that is out there helps those who follow it, but only when they
    /// are a group themselves: one by one they would only be shot one by one.
    /// </summary>
    private bool IsArmy(int[] ready, int size, int needed, bool sea)
    {
        int fresh = Strength(ready);
        if (sea) return fresh >= Math.Min(6, needed);
        return fresh >= needed || fresh >= Math.Max(Follows, needed / 3) && size >= needed;
    }

    /// <summary>How much more speaks for an enemy who is nearly out. Then it does not matter that others go for him too.</summary>
    private int Finishing(int player, int own)
    {
        if (_world.Tick < 8 * Minute || _power[player] * 3 >= own) return 0;
        return 100 + 150 * Math.Min(2, _pressed[player]) + 50 * _failed[player];
    }

    /// <summary>Whether tanks get to its rival at every tide.</summary>
    private bool OpensByRoad() => HasRoad(Base, HomeOf(_rival));

    /// <summary>Whether a way of a sensible length that the sea never covers leads from one place to another.</summary>
    private bool HasRoad(int from, int to)
    {
        if (!Map.NeverCloses(Mover.Land, from) || !Map.NeverCloses(Mover.Land, to)) return false;
        int a = StartNear(from), b = StartNear(to);
        return a == b || _match.Road(a, b) is >= 0 and var road && road <= Math.Max(900, Metres(from, to) * 8 / 5);
    }

    /// <summary>What a slow unit is worth when its rival is far away, in percent: on a long way it comes last and alone.</summary>
    private int Arrives(UnitType unit) => _rival < 0 || unit.Speed >= Walk || Metres(Base, HomeOf(_rival)) < 400 ? 100 : Math.Max(40, unit.Speed * unit.Speed * 100 / (Walk * Walk));

    /// <summary>Whoever is still there takes over the vents of those who are out, two for each, so that the one who wins grows.</summary>
    private int MoreExtractors => !_presses ? 0 : 2 * _match.Players.Count(p => p.Out);

    /// <summary>Where the main body is that a few scattered ones should join, or -1 when they are enough by themselves or alone.</summary>
    private int Main(int[] group)
    {
        if (Strength(group) >= Follows) return -1;
        const long near = 90_000L * 90_000, far = 500_000L * 500_000;
        int best = -1, most = Follows;
        foreach (int i in _mine)
        {
            if (_role[i] != Post.Attacker || _world.Kind[i] == Mover.Ship || _world.DistanceBetween(i, group[0]) is var way && (way < near || way > far)) continue;
            int strength = Strength(_mine.Where(o => _role[o] == Post.Attacker && _world.Kind[o] != Mover.Ship && _world.DistanceBetween(o, i) < near));
            if (strength > most) (most, best) = (strength, _world.CellOf(i));
        }
        return best;
    }

    /// <summary>Whether a unit is too slow for a rival who is far away, while there is somebody at home already and a factory for quicker ones.</summary>
    private bool StaysBehind(UnitType unit) => Arrives(unit) < 50 && Count(_hangar) > 0 && Strength(_mine) > 15;

    /// <summary>Whether it knows of nothing that makes buildings or units and still belongs to its rival: he has begun again somewhere else.</summary>
    private bool Hides() => _rival >= 0 && _world.Tick > 12 * Minute && !Enemies().Exists(e => _world.Player[e.Unit] == _rival && _world.TypeOf(e.Unit) is { IsCore: true, OnWater: false });

    /// <summary>
    /// Tanks do not get to a yard out in the water. When it is the last thing they know of that makes something, those who
    /// float go there.
    /// </summary>
    /// <returns>Those who are left.</returns>
    private int[] Float(int[] group)
    {
        if (!Hides()) return group;
        int[] afloat = [.. group.Where(i => _world.Kind[i] == Mover.Hover)];
        if (Strength(afloat) < 3) return group;
        int here = _world.CellOf(afloat[0]), yard = -1;
        foreach ((int enemy, int at) in Enemies())
            if (_world.Player[enemy] == _rival && _world.TypeOf(enemy) is { IsCore: true, OnWater: true } && (yard < 0 || Far(here, at) < Far(here, yard))) yard = at;
        if (yard < 0) return group;
        Give(OrderKind.AttackMove, yard, afloat, cautious: true);
        return [.. group.Except(afloat)];
    }

    private int StartNear(int cell)
    {
        int best = 0;
        for (int s = 1; s < Map.Plan.Starts.Length; s++) if (Far(cell, Map.Home(s, Mover.Land)) < Far(cell, Map.Home(best, Mover.Land))) best = s;
        return best;
    }
}
