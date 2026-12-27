namespace TidebreakWars.Rules;

// King of the harbour. The computer sends a part of its army there: at low water who drives and walks, at high water ships and
// hovercraft, and at every time as many as it takes against those it knows of. While the harbour is its own a guard is enough. The
// more an enemy has on his clock, the more it risks. What is needed at home stays there, and comes back when the base is attacked.
public sealed partial class Builder
{
    /// <param name="From">The tick from which it goes there.</param>
    /// <param name="Share">How much of the army that home can spare it sends, in percent.</param>
    /// <param name="Least">Strength of the smallest group that goes.</param>
    /// <param name="Sure">What it wants there, in percent of what it knows of the others.</param>
    private sealed record HarbourHabits(int From, int Share, int Least, int Sure);

    private HarbourHabits AtHarbour => _level switch
    {
        BotLevel.Easy => new(5 * Minute, 40, 2, 70),
        BotLevel.Medium => new(7 * Minute / 2, 55, 3, 100),
        BotLevel.Hard => new(5 * Minute / 2, 70, 4, 115),
        _ => new(2 * Minute, 80, 4, 120),
    };

    private const int StaysOpenFor = 50 * Second;   // a harbour that closes sooner after they arrive is not worth the way
    private const int HarbourGuard = 4;             // strength that stays when it knows of nobody near
    private const long InHarbour = 26_000L * 26_000, AroundHarbour = 90_000L * 90_000;
    private int _harbourWaits = -1;                 // since when it does not dare to go

    /// <summary>Whether the sea is worth more to it than usual: ships hold the harbour at high water.</summary>
    private bool FightsAtSea => _match.Harbour != null && Map.Clock.Speed != SeaSpeed.LowWater;

    /// <summary>How near somebody is to the ten minutes, in percent.</summary>
    private int HarbourPart(int side) => _match.Harbour is { } harbour ? (int)(harbour.Held[side] * 100L / Harbour.Goal) : 0;

    /// <summary>What speaks for fighting a player because of the harbour: he holds it, or has held it for long.</summary>
    private int HarbourAppeal(int player) => _match.Harbour is not { } harbour ? 0 : HarbourPart(_world.SideOf(player)) + (harbour.Holder == _world.SideOf(player) ? 60 : 0);

    /// <summary>The harbour that counts when they get there. Whoever has nobody at the old one no longer goes there.</summary>
    private int HarbourToGo(Harbour harbour) => harbour.NextCell >= 0 && harbour.MovesAt - _world.Tick < (_mine.Exists(i => _role[i] == Post.Harbour) ? Math.Min(80 * Second, TimeFor(Base, harbour.NextCell, _mine.Where(i => _role[i] == Post.Harbour)) + 10 * Second) : Harbour.Notice) ? harbour.NextCell : harbour.Cell;

    private void SeekHarbour()
    {
        if (_match.Harbour is not { } harbour) return;
        HarbourHabits habits = AtHarbour;
        int tick = _world.Tick, cell = HarbourToGo(harbour), threat = 0;
        for (int side = 0; side < harbour.Held.Length; side++) if (side != _side && !_match.IsOut(side)) threat = Math.Max(threat, HarbourPart(side) + (harbour.Holder == side ? 10 : 0));
        foreach (int i in _mine) if (_role[i] == Post.Harbour && _world.Aim[i] < 0 && _world.Health[i] < _world.TypeOf(i).Health * 35) (_role[i], _sentAt[i], _way[i]) = (Post.Army, tick - Minute, -1);
        int[] there = [.. _mine.Where(i => _role[i] == Post.Harbour)];
        // First the own base. Nobody new leaves it while somebody is there.
        if (tick >= habits.From && !_match.LacksCommand(_player) && !_match.IsInAlarm(_player) && !Enemies().Any(e => _world.TypeOf(e.Unit) is { IsBuilding: false, Damage: > 0, Jet: false } && View.CanSee(e.Unit) && IsAtBuilding(e.Cell, mine: true)))
            there = Reinforce(harbour, habits, cell, there, threat);
        // They go in, come back in when a fight has led them away, and wait at the shore for their time.
        int[] free = [.. there.Where(i => _world.Aim[i] < 0 && _world.Order[i] == OrderKind.None && tick - _sentAt[i] > 5 * Second && Far(_world.CellOf(i), cell) > InHarbour && CanHold(i, cell))];
        foreach (IGrouping<Mover, int> part in free.GroupBy(i => _world.Kind[i]))
        {
            foreach (int i in part) (_sentAt[i], _way[i]) = (tick, cell);
            Give(OrderKind.AttackMove, cell, part, cautious: true);
        }
        // On the way to the old one when it moves: they turn round.
        int[] astray = [.. there.Where(i => _way[i] >= 0 && _way[i] != cell && _world.Aim[i] < 0 && _world.Order[i] == OrderKind.AttackMove && CanHold(i, cell))];
        foreach (int i in astray) (_sentAt[i], _way[i]) = (tick, cell);
        if (astray.Length > 0) Give(OrderKind.AttackMove, cell, astray, cautious: true);
    }

    /// <summary>Whether a unit can get to a harbour and hold it for a while before the sea comes, or goes.</summary>
    private bool CanHold(int i, int cell)
    {
        Mover mover = _world.Kind[i];
        if (mover == Mover.Hover) return true;
        int here = _world.CellOf(i), there = _world.Tick + Metres(here, cell) * 1000 / Math.Max(1, _world.SpeedOf(i)) * 5 / 4;
        if (mover != Mover.Foot && Map.Region(mover, here) != Map.Region(mover, cell)) return false;
        // The beacon in the middle never opens, so the ground beside it is asked.
        int beside = cell + 6;
        return !Map.IsClosed(Map.Shore(mover), beside, there) && Map.UntilClosed(Map.Shore(mover), beside, there) > StaysOpenFor;
    }

    /// <summary>More than the guard is free for the war again once the harbour is quiet. Before it moves all stay: they go on to the next one.</summary>
    private int[] Release(int[] there, int more, int cell)
    {
        long spare = (long)more * OneStrong;
        var stay = new List<int>();
        foreach (int i in there)
        {
            int cost = _world.TypeOf(i).Cost;
            if (cost > spare || _world.Aim[i] >= 0 || _world.Order[i] != OrderKind.None || _world.Tick - _sentAt[i] < Minute || Far(_world.CellOf(i), cell) > InHarbour) { stay.Add(i); continue; }
            spare -= cost;
            (_role[i], _way[i]) = (Post.Army, -1);
        }
        return [.. stay];
    }

    /// <returns>All who are for the harbour now.</returns>
    private int[] Reinforce(Harbour harbour, HarbourHabits habits, int cell, int[] there, int threat)
    {
        int tick = _world.Tick, danger = DangerAt(cell), friends = 0;
        for (int i = 0; i < _world.Count; i++) if (_many && _world.Alive[i] && _world.Team[i] == _side && _world.Player[i] != _player && _world.TypeOf(i) is { Damage: > 0, IsBuilding: false, Jet: false } && Far(_world.CellOf(i), cell) < AroundHarbour) friends += _world.TypeOf(i).Cost;
        bool ours = harbour.Holder == _side && !harbour.Contested && cell == harbour.Cell;
        int own = Strength(there.Where(i => CanHold(i, cell) || Far(_world.CellOf(i), cell) < AroundHarbour)), have = own + friends / OneStrong;
        bool urgent = threat >= 60;                 // somebody else is about to win
        int[] ready = [.. _mine.Where(i => (_role[i] == Post.Army || urgent && _role[i] is Post.Attacker or Post.Sailor && _world.Aim[i] < 0) && _world.Kind[i] is not (Mover.Air or Mover.Fixed) && _world.TypeOf(i) is { Damage: > 0, Jet: false, OnlySinks: false, OnlyProtects: false, Dives: 0 }
            && _world.Aim[i] < 0 && _world.Health[i] > _world.TypeOf(i).Health * 60 && CanHold(i, cell)).OrderBy(i => Far(_world.CellOf(i), cell)).ThenBy(i => i)];
        // What home can spare, less what is away already.
        int all = Strength(ready), spare = Math.Max(0, all - NeededAtHome() - (urgent ? 0 : 2)), share = spare * Math.Min(100, habits.Share + (urgent ? 40 : threat / 3)) / 100;
        int wants = Math.Max(ours ? HarbourGuard : habits.Least, danger * habits.Sure / 100) - have;
        // Free or in the hands of others it is worth a real army. The own one only needs a guard, and the others go on.
        if (!ours) wants = Math.Max(wants, Math.Min(share, Largest) - own);
        int most = Math.Min(wants, share);
        if (most <= 0) { if (wants <= 0) _harbourWaits = -1; return ours && harbour.MovesAt < 0 ? Release(there, -wants, cell) : there; }
        // Too few would only be lost. But whoever never dares never wins.
        if (_harbourWaits < 0) _harbourWaits = tick;
        bool enough = have + most >= Math.Max(habits.Least, danger * habits.Sure / 100), late = tick - _harbourWaits > (urgent ? Minute / 2 : 3 * Minute);
        if (!enough && !(late && (have + most) * 2 >= danger)) return there;
        _harbourWaits = -1;
        long sent = 0;
        var go = new List<int>();
        foreach (int i in ready)
        {
            if (sent >= (long)most * OneStrong) break;
            sent += _world.TypeOf(i).Cost;
            go.Add(i);
        }
        foreach (int i in go) (_role[i], _way[i], _sentAt[i], _gathers[i]) = (Post.Harbour, cell, tick, false);
        foreach (IGrouping<Mover, int> part in go.GroupBy(i => _world.Kind[i])) Give(OrderKind.AttackMove, cell, part, cautious: true);
        return [.. there, .. go];
    }
}
