namespace TidebreakWars.Rules;

// Matches of more than two players come to an end because computers finish what they begin: an army goes as one and nobody
// follows alone, it takes the roads that the sea never covers at every tide, only those go far who are quick enough, and an
// enemy who is nearly out comes before all others. Easy knows nothing of this, and in a match of two only who has
// unlimited money does: there small attacks one after the other never break a rich enemy.
public sealed partial class Builder
{
    private const int MostRaiders = 6;              // more of them would be missing in the army. Without raids matches are four minutes longer
    private const int Follows = 6;                  // strength of a group that may follow an army that is out there

    private const int Largest = 30;                 // strength of the largest army that it waits for at home
    private const int Enough = 50, Patience = 3 * Minute; // strength at the assembly with which it attacks whatever it expects, and how long it waits there
    private const int LastFew = 4;                  // with so many players left the ways are long, and armies gather before they attack

    private const int Late = 18 * Minute;

    /// <summary>
    /// Whether it is time to decide the match. When few are left and all are about equally strong, everybody who looks for an
    /// enemy of his own keeps all of them alive for ever. So from then on they go for the weakest, together, and stay with him until he is out.
    /// </summary>
    private bool Decides => _presses && _world.Tick > Late && _match.Players.Count(p => !p.Out) is > 2 and <= LastFew;

    /// <summary>Whether only one enemy is left, late in a match on a large map, and it is clearly stronger. Then it goes for what keeps him alive, whatever stands around that.</summary>
    private bool Finishes => _presses && _world.Tick > Late && _rival >= 0 && _match.Players.Where((p, n) => !p.Out && IsEnemy(n)).Count() == 1 && Strength(_mine) * 2 >= _power[_rival] * 3;

    /// <summary>
    /// Against a single enemy small attacks one after the other are enough for most of the match. But whoever is far ahead with them only feeds him:
    /// half of the army stands at home, the rest arrives by threes. So from then on it plays by the rules of this page, until the other has caught up.
    /// </summary>
    private void JudgeTheEnd()
    {
        if (_pressesAlways || !Has(Thought.Ends) || _rival < 0 || _world.Tick < Late) return;
        int own = Strength(_mine), his = _power[_rival];
        _ends = _match.Players.Where((p, n) => !p.Out && IsEnemy(n)).Count() == 1 && (_ends ? own > his : own * 2 >= his * 3);
    }

    /// <summary>With what strength it goes to finish the last enemy: twice his, but never more than it can bring together of its own.</summary>
    internal static int ToFinish(int feared, int own) => Math.Clamp(feared * 2, Enough, Math.Max(Enough, own * 6 / 10));

    private int _waited;                            // tides in which it did not dare to attack

    /// <summary>
    /// The strength it goes with: enough for what it expects there, and the larger part of what it has. With every tide in
    /// which it did not dare it asks for a quarter less, because waiting for ever wins nothing.
    /// </summary>
    private int Dares(int feared, bool sea)
    {
        // A rich one with a full army loses nothing by an attack that fails, because what falls is there again in a minute. So he never sits and waits.
        if (sea) return Math.Min(_army, feared);
        int own = Strength(_mine.Where(i => _role[i] is Post.Army or Post.Attacker && _world.Kind[i] != Mover.Ship && !_world.TypeOf(i).Jet));
        for (int n = 0; n < Math.Min(4, _waited); n++) feared = feared * 3 / 4;
        return Math.Max(_habits.Attack * 2 / 3, Math.Min(Spreads ? Math.Max(Largest, own * (_crowded ? 40 : 65) / 100) : Largest, Math.Max(feared, own * 6 / 10)));
    }

    /// <summary>Whether a group is clearly stronger than all it expects at its rival. Then it goes for what decides the match.</summary>
    private bool IsStronger(int strength) => strength >= 8 && _rival >= 0 && (Finishes || strength * 2 >= FearedThere() * 3);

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
    /// <param name="fresh">Strength of those who are ready.</param>
    /// <param name="size">Together with those who are out there.</param>
    internal static bool IsArmy(int fresh, int size, int needed, bool sea) => sea ? fresh >= Math.Min(Follows, needed) : fresh >= needed || fresh >= Follows && size >= needed;

    /// <summary>Whether this computer plays by the rules of this page.</summary>
    internal bool Presses => _presses;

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
        if (_world.Tick < 8 * Minute || _world.Tick - LookedAt(HomeOf(player)) > 3 * Minute) return 0;
        return Dying(KnownCores(player), player == _rival);
    }

    internal static int Dying(int cores, bool isRival) => cores > 2 ? 0 : isRival ? 450 : 150;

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
            if (friends < 4 || friends * 2 < foes * 3 && !Finishes) continue;
            _match.Give(new Command(_player, OrderKind.Attack, -1, _world.IdOf(enemy), [.. there.Select(_world.IdOf)]));
        }
    }

    private readonly bool[] _gathers;               // attackers on the way to the assembly, or waiting there
    private int _assembly = -1, _assemblyOf = -1, _gatheredSince = -1; // where the army gathers, against whom, and since when somebody waits there

    /// <summary>
    /// Dry ground at some distance from the place to attack, on the side from which the army comes. Whoever arrives alone
    /// falls alone, so all go there first, in groups as they are ready, and attack together. It stays the same as long as
    /// the rival does and nobody drives them away, and always while a group stands there: if it moved, all would begin to gather again.
    /// </summary>
    private int Assembly(int target, int[] units)
    {
        int home = HomeOf(_rival);
        if (_assemblyOf == _rival && _assembly >= 0)
        {
            bool can = CanCross(Base, _assembly, units);
            if (can && Strength(AtAssembly()) >= Few || !Guarded(_assembly) && Suits(Metres(_assembly, target), Metres(_assembly, home), chosen: true)) return can ? _assembly : -1;
        }
        int best = -1, least = int.MaxValue, region = Map.Region(Mover.Land, Base), whole = Metres(Base, target);
        if (whole >= 400)
            foreach (int cell in _match.Camps)
            {
                int left = Metres(cell, target);
                if (!Suits(left, Metres(cell, home), chosen: false) || Metres(Base, cell) is var way && (way + left * 2 >= least || way + left > whole * 3 / 2)) continue;
                if (Map.Region(Mover.Land, cell) != region || Guarded(cell) || !CanCross(Base, cell, units)) continue;
                (least, best) = (way + left * 2, cell);
            }
        if (best != _assembly) _gatheredSince = -1;
        (_assembly, _assemblyOf) = (best, _rival);
        return best;
    }

    private const int Few = 10;                     // strength of a group for which the assembly stays where it is

    /// <summary>
    /// Whether a place is good to gather at: near enough to the target, and outside the base. The target can be a vent far from
    /// it, and then a place that is right for the vent may lie in the middle of his houses, where everybody falls one by one.
    /// </summary>
    /// <param name="chosen">They gather there already. Then it may be a little nearer or further than a new one.</param>
    internal static bool Suits(int toTarget, int toHome, bool chosen) => toHome >= 200 && (chosen ? toTarget is > 150 and < 450 : toTarget is >= 200 and <= 350);

    /// <summary>Those who have arrived where the army gathers.</summary>
    private int[] AtAssembly()
    {
        const long near = 80_000L * 80_000;
        return [.. _mine.Where(i => _role[i] == Post.Attacker && _gathers[i] && _world.Kind[i] != Mover.Ship && Far(_world.CellOf(i), _assembly) < near)];
    }

    private int KnownCores(int player) => Enemies().Count(e => _world.Player[e.Unit] == player && _world.TypeOf(e.Unit).IsCore);

    /// <summary>Those who gather wait at the assembly until enough are there, or until they have waited for long.</summary>
    /// <returns>The idle ones who have to be sent on.</returns>
    private int[] Gather(int[] part)
    {
        if (_assembly < 0 || _assemblyOf != _rival || _rival < 0)
        {
            foreach (int i in part) _gathers[i] = false;
            return part;
        }
        int[] there = AtAssembly();
        if (there.Length == 0) _gatheredSince = -1; else if (_gatheredSince < 0) _gatheredSince = _world.Tick;
        int strength = Strength(there);
        int enough = Math.Clamp(InCover(FearedThere(), HomeOf(_rival), there), 15, Spreads ? Math.Max(Enough, _crowded ? Fist / 2 : Fist) : Enough);
        // To finish somebody it comes with twice what waits there, and all at once: whoever comes with as many as the other has only feeds him.
        if (Finishes && !Spreads) enough = ToFinish(FearedThere(), Strength(_mine.Where(i => _world.Kind[i] != Mover.Ship)));
        if (strength >= enough || strength >= Few && _world.Tick - _gatheredSince > (Finishes ? 3 * Patience : Patience))
        {
            foreach (int i in there) _gathers[i] = false;
            _gatheredSince = -1;
        }
        // Who was stopped on the way goes on to the assembly.
        int[] late = [.. part.Where(i => _gathers[i] && !there.Contains(i))];
        if (late.Length > 0 && CanCross(_world.CellOf(late[0]), _assembly, late)) Give(OrderKind.AttackMove, _assembly, late, cautious: true);
        return [.. part.Where(i => !_gathers[i])];
    }

    /// <summary>What is left of an attack goes back to the assembly and comes again with the next, instead of falling one by one.</summary>
    private bool Regroups(int[] group)
    {
        if (_assembly < 0 || _assemblyOf != _rival || Strength(group) >= 10 || !CanCross(_world.CellOf(group[0]), _assembly, group)) return false;
        foreach (int i in group) _gathers[i] = true;
        Give(OrderKind.AttackMove, _assembly, group, cautious: true);
        return true;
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

    /// <summary>The start place that is nearest to a cell.</summary>
    private int StartNear(int cell)
    {
        int best = 0;
        for (int s = 1; s < Map.Plan.Starts.Length; s++) if (Far(cell, Map.Home(s, Mover.Land)) < Far(cell, Map.Home(best, Mover.Land))) best = s;
        return best;
    }
}
