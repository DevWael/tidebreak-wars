namespace TidebreakWars.Rules;

// Matches of more than two players come to an end because computers finish what they begin. Four things do it: an army goes
// as one and nobody follows alone, it takes the roads that the sea never covers at every tide, it grows with the match, and
// an enemy who is nearly out comes before all others. Easy knows nothing of this.
public sealed partial class Builder
{
    internal static int[] Knobs = (Environment.GetEnvironmentVariable("KNOBS") ?? "").Split(',', StringSplitOptions.RemoveEmptyEntries).Select(int.Parse).ToArray();
    internal static int Knob(int n, int normal) => Knobs.Length > n && Knobs[n] >= 0 ? Knobs[n] : normal;
    private static int MostRaiders => Knob(0, 6);              // more of them would be missing in the army
    private const int Follows = 6;                  // strength of a group that may follow an army that is out there

    /// <summary>The largest army that it waits for: it grows with the match, because those of the others do too.</summary>
    private int LargestFirst => !_presses ? 30 : Math.Clamp(_world.Tick / Minute * 2, 30, Knob(4, 50));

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
        return Math.Max(_habits.Attack * 2 / 3, Math.Min(LargestFirst, Math.Max(feared, own * (Knob(11, 0) == 1 && own * 2 >= feared * 3 ? 3 : 6) / 10)));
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
        return fresh >= needed || fresh >= Math.Max(Follows, needed / Knob(2, 3)) && size >= needed;
    }

    /// <summary>How much more speaks for an enemy who is nearly out. Then it does not matter that others go for him too.</summary>
    private int Finishing(int player, int own)
    {
        if (_world.Tick < 8 * Minute || _power[player] * 3 >= own) return 0;
        return 100 + 150 * Math.Min(2, _pressed[player]) + 50 * _failed[player];
    }

    /// <summary>
    /// What speaks for an enemy who has hardly anything left that makes buildings or units, as far as it has seen lately.
    /// Whoever fights him already does not let go for anybody: a base that is left alone for five minutes stands again.
    /// </summary>
    private int Dying(int player)
    {
        if (Knob(13, 1) == 0 || _world.Tick < 8 * Minute || _world.Tick - LookedAt(HomeOf(player)) > 3 * Minute) return 0;
        int cores = 0;
        foreach ((int enemy, int _) in Enemies()) if (_world.Player[enemy] == player && _world.TypeOf(enemy).IsCore) cores++;
        return cores > 2 ? 0 : player == _rival ? 450 : 150;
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

    /// <summary>
    /// What it needs to make tanks and has lost, or -1. With some income that comes before one more extractor: on a large map
    /// there is always a free vent, and money without a factory wins nothing.
    /// </summary>
    private int Missing()
    {
        if (Count(_extractor) < Knob(1, 4)) return -1;
        foreach (int type in (ReadOnlySpan<int>)[_hangar, _match.Own(_player, Role.Tech)])
            if (Count(type) + Queued(type) == 0 && _match.WhyNot(_player, type) == Lack.None) return type;
        return -1;
    }

    /// <summary>Whoever is still there takes over the vents of those who are out, two for each, so that the one who wins grows.</summary>
    private int MoreExtractors => !_presses ? 0 : Knob(3, 2) * _match.Players.Count(p => p.Out);

    /// <summary>Where the main body is that a few scattered ones should join, or -1 when they are enough by themselves or alone.</summary>
    private int Main(int[] group)
    {
        if (Strength(group) >= Follows) return -1;
        const long near = 90_000L * 90_000, far = 500_000L * 500_000;
        int best = -1, most = Follows;
        foreach (int i in _mine)
        {
            if (_role[i] != Post.Attacker || _gathers[i] || _world.Kind[i] == Mover.Ship || _world.DistanceBetween(i, group[0]) is var way && (way < near || way > far)) continue;
            int strength = Strength(_mine.Where(o => _role[o] == Post.Attacker && _world.Kind[o] != Mover.Ship && _world.DistanceBetween(o, i) < near));
            if (strength > most) (most, best) = (strength, _world.CellOf(i));
        }
        return best;
    }

    /// <summary>
    /// Attackers who stand at something that makes buildings or units, and are clearly stronger than those who defend it,
    /// shoot at that and not at whatever is nearest. Everything else can be built again as long as it stands.
    /// </summary>
    private void Storm(int[] away)
    {
        const long near = 65_000L * 65_000;
        foreach ((int enemy, int at) in Enemies())
        {
            if (_world.Player[enemy] != _rival || !_world.TypeOf(enemy).IsCore || !View.CanSee(enemy)) continue;
            int[] there = [.. away.Where(i => _role[i] == Post.Attacker && Far(_world.CellOf(i), at) < near && _world.Order[i] != OrderKind.Attack && _world.Types.GunFor(_world.Type[i], _world.Type[enemy]) != null)];
            if (there.Length == 0) continue;
            int friends = Strength(away.Where(i => _role[i] == Post.Attacker && Far(_world.CellOf(i), at) < near)), foes = 0;
            foreach ((int cell, int danger) in _armed) if (Far(cell, at) < near) foes += danger;
            if (friends < 4 || friends * 2 < foes * 3) continue;
            _match.Give(new Command(_player, OrderKind.Attack, -1, _world.IdOf(enemy), [.. there.Select(_world.IdOf)]));
        }
    }

    private readonly bool[] _gathers;               // attackers on the way to the assembly, or waiting there
    private int _assembly = -1, _assemblyOf = -1, _gatheredSince = -1; // where the army gathers, against whom, and since when somebody waits there

    /// <summary>
    /// Dry ground at some distance from the place to attack, on the side from which the army comes. Whoever arrives alone
    /// falls alone, so all go there first, in groups as they are ready, and attack together. It stays the same as long as
    /// the rival does and nobody drives them away.
    /// </summary>
    private int Assembly(int target, int[] units)
    {
        if (_assemblyOf == _rival && _assembly >= 0 && !Guarded(_assembly) && Metres(_assembly, target) is > 150 and < 450) return CanCross(Base, _assembly, units) ? _assembly : -1;
        int best = -1, least = int.MaxValue, region = Map.Region(Mover.Land, Base), whole = Metres(Base, target);
        if (whole >= 400)
            foreach (int cell in _match.Camps)
            {
                int left = Metres(cell, target);
                if (left is < 200 or > 350 || Metres(Base, cell) is var way && (way + left * 2 >= least || way + left > whole * 3 / 2)) continue;
                if (Map.Region(Mover.Land, cell) != region || Guarded(cell) || !CanCross(Base, cell, units)) continue;
                (least, best) = (way + left * 2, cell);
            }
        if (best != _assembly) _gatheredSince = -1;
        (_assembly, _assemblyOf) = (best, _rival);
        return best;
    }

    /// <summary>Those who gather wait at the assembly until enough are there, or until they have waited for long.</summary>
    /// <returns>The idle ones who have to be sent on.</returns>
    private int[] Gather(int[] part)
    {
        if (_assembly < 0 || _assemblyOf != _rival || _rival < 0)
        {
            foreach (int i in part) _gathers[i] = false;
            return part;
        }
        const long near = 80_000L * 80_000;
        int[] there = [.. _mine.Where(i => _role[i] == Post.Attacker && _gathers[i] && _world.Kind[i] != Mover.Ship && Far(_world.CellOf(i), _assembly) < near)];
        if (there.Length == 0) _gatheredSince = -1; else if (_gatheredSince < 0) _gatheredSince = _world.Tick;
        int strength = Strength(there);
        if (strength >= Math.Clamp(FearedThere(), 15, Knob(8, 30)) || strength >= 10 && _world.Tick - _gatheredSince > Knob(9, 120) * Second)
        {
            foreach (int i in there) _gathers[i] = false;
            _gatheredSince = -1;
        }
        // Who was stopped on the way goes on to the assembly.
        int[] late = [.. part.Where(i => _gathers[i] && !there.Contains(i))];
        if (late.Length > 0 && CanCross(_world.CellOf(late[0]), _assembly, late)) Give(OrderKind.AttackMove, _assembly, late, cautious: true);
        return [.. part.Where(i => !_gathers[i])];
    }

    /// <summary>Whether the way home is so long that a damaged unit does more where it is. Only a wreck turns round then.</summary>
    private bool IsTooFar(int unit) => Knob(10, 0) == 1 && _world.Health[unit] >= _world.TypeOf(unit).Health * 12 && Far(_world.CellOf(unit), Base) > 500_000L * 500_000;

    /// <summary>What is left of an attack goes back to the assembly and comes again with the next, instead of falling one by one.</summary>
    private bool Regroups(int[] group)
    {
        if (Knob(12, 1) == 0 || _assembly < 0 || _assemblyOf != _rival || Strength(group) >= 10 || !CanCross(_world.CellOf(group[0]), _assembly, group)) return false;
        foreach (int i in group) _gathers[i] = true;
        Give(OrderKind.AttackMove, _assembly, group, cautious: true);
        return true;
    }

    /// <summary>Whether a unit is an attack drone that is kept for a swarm.</summary>
    private bool Swarms(int unit) => _presses && Knob(15, 1) == 1 && _world.Tick > SwarmsFrom && _world.TypeOf(unit) is { IsDrone: true, Damage: > 0 };

    private const int SwarmsFrom = 14 * Minute;
    private const int InTime = 20 * Second;         // a swarm is large enough to destroy its target in this time

    /// <summary>
    /// Neither tanks nor turrets hit a drone, but with an army they die of whatever they meet first. So they wait until enough
    /// are together to destroy one of the buildings that make things, and then all fly at that one, and on to the next. Each
    /// battery that they know of on the way asks for some more of them.
    /// </summary>
    private void Swarm()
    {
        foreach (int i in _mine) if (_role[i] == Post.Swarm && _world.Order[i] == OrderKind.None && _world.Tick - _sentAt[i] > 2 * Second) _role[i] = Post.Army;
        int[] ready = [.. _mine.Where(i => _role[i] == Post.Army && Swarms(i) && _world.Health[i] > _world.TypeOf(i).Health * 60)];
        if (ready.Length < 3) return;
        const long near = 150_000L * 150_000;
        int middle = ready.MaxBy(i => ready.Count(o => _world.DistanceBetween(i, o) < near));
        ready = [.. ready.Where(i => _world.DistanceBetween(i, middle) < near)];
        UnitType drone = _world.TypeOf(middle);
        int from = _world.CellOf(middle), best = -1, fewest = int.MaxValue;
        foreach ((int enemy, int at) in Enemies())
        {
            if (_world.Player[enemy] != _rival || _world.TypeOf(enemy) is not { IsCore: true } type || _world.Types.GunFor(drone.Index, type.Index) is not { } gun) continue;
            long blow = _world.Types.Blow(drone.Index, type.Index) * (long)gun.HitChance / 100 * (drone.OneWay ? drone.Figures : Math.Max(1, InTime / gun.Reload));
            if (blow <= 0) continue;
            int needed = (int)((type.Health * 100 + blow - 1) / blow) + Flak(from, at) / Knob(16, 450);
            if (needed < fewest) (fewest, best) = (needed, enemy);
        }
        if (best < 0 || fewest > ready.Length) return;
        foreach (int i in ready) (_role[i], _sentAt[i]) = (Post.Swarm, _world.Tick);
        _match.Give(new Command(_player, OrderKind.Attack, -1, _world.IdOf(best), [.. ready.Select(_world.IdOf)]));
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
