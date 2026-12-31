namespace TidebreakWars.Rules;

// Who builds many extractors and few troops wins when nobody comes. An army waits until it has a certain size, and in the first low water that size is
// more than anybody has on land before minute 6. Tanks need three to four minutes for the way, and then guards stand there. So a few quick ones go earlier, only for an extractor that hardly anybody guards, and are home again before the
// water or when they meet more than they can beat. They know what their commander has seen, and no more. docs/clever.md.
public sealed partial class Builder
{
    private const int GreedyUntil = 12 * Minute;    // later everybody has an army
    private const int GreedyFrom = 3;               // extractors that it knows of
    private const int TroopsForEach = 4;            // strength for each of them with which nobody is greedy
    private const int LeastVisit = 4, MostVisit = 14; // strength of those who go
    private const int TurretsCount = 3;             // a turret counts so many times: one or two of them keep a visit away
    private const int VisitReach = 90_000;          // mm: who stands so near guards it

    private int _visits = -1, _visitAgain;          // the cell to which some are on their way, or -1, and when it looks again

    /// <summary>For the match tool: whether it builds no troops yet, as somebody greedy.</summary>
    private bool Hoards => Has(Thought.Greeds) && _world.Tick < 8 * Minute;

    /// <summary>For the match tool and tests: how often it has gone.</summary>
    internal int Punished { get; private set; }

    /// <summary>Whether its rival has many extractors for the troops that it has seen of him.</summary>
    private bool IsGreedy => _rival >= 0 && _world.Tick < GreedyUntil && VentsOf(_rival) is >= GreedyFrom and var vents && FearedThere() <= vents * TroopsForEach;

    private int VentsOf(int player) => Enemies().Count(e => _world.Player[e.Unit] == player && _world.TypeOf(e.Unit).OnVent);

    /// <summary>Sends a few to an extractor of somebody greedy, to the next one when it has fallen, and home.</summary>
    private void Punish()
    {
        if (!_many || Spreads || !Has(Thought.Punishes)) return;
        int[] away = [.. _mine.Where(i => _role[i] == Post.Visitor)];
        if (away.Length > 0) { CallOn(away); return; }
        _visits = -1;
        if (_world.Tick < _visitAgain || GuardsWithGifts || !IsGreedy) return;
        _visitAgain = _world.Tick + 4 * Second;
        int keep = NeededAtHome() * OneStrong;
        int[] ready = [.. _mine.Where(i => _role[i] == Post.Army && !Rests(i) && _world.Kind[i] is not (Mover.Ship or Mover.Air) && _world.TypeOf(i) is { Damage: > 0, Jet: false, OnlySinks: false } && _world.TypeOf(i).Speed >= Quick
            && _world.Aim[i] < 0 && _world.Health[i] > _world.TypeOf(i).Health * 70 && Far(_world.CellOf(i), Base) < 300_000L * 300_000).OrderByDescending(_world.SpeedOf).ThenBy(i => i)];
        if (ready.Sum(i => _world.TypeOf(i).Cost) - keep is var free && free < LeastVisit * OneStrong) return;
        int most = Math.Min(free, MostVisit * OneStrong), sent = 0;
        ready = [.. ready.TakeWhile(i => (sent += _world.TypeOf(i).Cost) <= most)];
        int target = ToVisit(Base, ready);
        if (target < 0) return;
        foreach (int i in ready) _role[i] = Post.Visitor;
        _visits = target;
        Punished++;
        Give(OrderKind.AttackMove, target, ready, cautious: true);
    }

    private void CallOn(int[] group)
    {
        int middle = MiddleOf(group);
        bool stands = Enemies().Exists(e => e.Cell == _visits && _world.TypeOf(e.Unit).OnVent);
        var home = new List<int>();
        if (GuardAt(middle) > Strength(group) || GuardAt(_visits) > Strength(group)) home.AddRange(group);
        else foreach (int i in group) if (_world.Health[i] < _world.TypeOf(i).Health * _character.Home || Drives(i) && IsLastMoment(i)) home.Add(i);
        int[] left = [.. group.Except(home)];
        if (left.Length > 0 && !stands && (_visits = ToVisit(middle, left)) < 0) { home.AddRange(left); left = []; }
        if (home.Count > 0)
        {
            foreach (int i in home) (_role[i], _sentAt[i]) = (Post.Army, _world.Tick);
            Give(OrderKind.Move, Map.Front(_start), home, cautious: true);
            _visitAgain = _world.Tick + 30 * Second;
        }
        int[] idle = [.. left.Where(i => _world.Order[i] == OrderKind.None && _world.Aim[i] < 0 || !stands)];
        if (idle.Length > 0) Give(OrderKind.AttackMove, _visits, idle, cautious: true);
    }

    /// <summary>The extractor of its rival with the least around it, and of several such the nearest, where a group is clearly stronger and from where it still comes home. Or -1.</summary>
    private int ToVisit(int from, int[] units)
    {
        int best = -1, strength = Strength(units);
        long least = long.MaxValue;
        foreach ((int enemy, int at) in Enemies())
        {
            if (_world.Player[enemy] != _rival || !_world.TypeOf(enemy).OnVent || !CanReach(at, false) || GuardAt(at) is var guard && guard * 3 > strength * 2) continue;
            if (units.Any(Drives) && !IsDryFor(at)) continue;
            if ((guard + 2L) * Metres(from, at) is var price && price < least) (least, best) = (price, at);
        }
        return best;

        bool IsDryFor(int at)
        {
            if (Map.Clock.Still) return CanCross(from, at, units);
            return HasRoad(Base, at) || TimeToCross() >= TimeFor(from, at, units) + TimeFor(at, Base, units) + 20 * Second;
        }
    }

    /// <summary>Whether it needs dry ground. What floats does not mind the sea.</summary>
    private bool Drives(int i) => _world.Kind[i] is Mover.Land or Mover.Foot && !_world.Floats(i);

    /// <summary>The strength that it knows of around a place. Turrets count for more.</summary>
    private int GuardAt(int cell)
    {
        long worth = 0;
        foreach ((int enemy, int at) in Enemies())
            if (_world.TypeOf(enemy) is { Damage: > 0 } type && type.Mover != Mover.Ship && Far(at, cell) < (long)VisitReach * VisitReach) worth += type.Cost * (type.IsBuilding ? TurretsCount : 1);
        return (int)(worth / OneStrong);
    }
}
