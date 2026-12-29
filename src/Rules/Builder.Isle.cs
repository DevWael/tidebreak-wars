namespace TidebreakWars.Rules;

// What a computer does against the walking island (docs/walking-island.md). At low water its tanks and soldiers go out to it and up its ramps, and come home
// before the sea does. At high water its ships, its guns with a long reach and its aircraft work on it, and the others wait at home for who comes out of it.
public sealed partial class Builder
{
    private const long IsleNear = 420_000;          // mm: so near everybody who can reach it at high water goes for it
    private const long IsleMusters = 620_000;       // and so near to go out on foot or on tracks in one low water
    private int _islePart = -1, _islePartAt;        // the part it goes for, and since when
    private int _isleOut, _isleFrom;                // the low water in which its army has set out, and when that was

    private void FightIsle()
    {
        if (_match.Isle is not { } isle || isle.State == IsleState.Sleeps) return;
        int tick = _world.Tick;
        var army = new List<int>();
        var fleet = new List<int>();
        var wings = new List<int>();
        foreach (int i in _mine)
        {
            UnitType type = _world.TypeOf(i);
            if (type.Damage == 0 || type.OnlySinks || type.Helps || _role[i] is not (Post.Army or Post.Attacker or Post.Sailor)) continue;
            if (Strikes(type)) { if (_world.Order[i] == OrderKind.None && _world.Ammo[i] == type.Ammo) wings.Add(i); continue; }
            if (type.Jet) continue;
            if (_world.IdOf(i) % 6 == 5 && isle.Act < 3 && _role[i] == Post.Army && _level > BotLevel.Easy) continue; // the guard of the base
            (_world.Kind[i] is Mover.Ship or Mover.Air ? fleet : army).Add(i);
        }
        int part = PartToFight(isle);
        if (part < 0) return;
        int target = _world.SlotOf(isle.Parts[part]), at = _world.CellOf(target);
        long far = Numbers.Sqrt(Far(Base, Map.CellAt(isle.X, isle.Y)));

        if (wings.Count >= (_level >= BotLevel.Hard ? 3 : 2) && View.CanSee(target)) _match.Give(new Command(_player, OrderKind.Attack, -1, _world.IdOf(target), [.. wings.Select(_world.IdOf)]));
        if (far < IsleNear * 2 || isle.State is IsleState.Sits) Engage(fleet, target, at);

        bool down = isle.State is IsleState.Kneels or IsleState.Sits || isle.State == IsleState.Stands && Map.Clock.TicksUntil(TidePhase.Ebb, tick) < 30 * Second;
        if (isle.Act == 3 && isle.State is IsleState.Walks or IsleState.Tramples && far < IsleNear) { Engage(army, target, at); return; }
        bool leaves = isle.State == IsleState.Shakes || isle.State == IsleState.Sits && Map.Clock.TicksUntil(TidePhase.Rising, tick) is var left && (left > Tide.Cycle / 2 || left < HomeBefore);
        // Before low water it gathers on the shore where the island will be, so that all of them come at once.
        bool gathers = isle.Act < 3 && (isle.State == IsleState.Stands || isle.State == IsleState.Walks && !isle.Ashore) && Map.Clock.TicksUntil(TidePhase.Ebb, tick) < 100 * Second;
        if (gathers && _level > BotLevel.Easy && Muster(isle) is >= 0 and var shore)
        {
            int[] late = [.. army.Where(i => _world.Order[i] == OrderKind.None && _world.Aim[i] < 0 && _world.Health[i] > _world.TypeOf(i).Health * 55 && Far(_world.CellOf(i), shore) > 40_000L * 40_000 && tick - _sentAt[i] > 20 * Second)];
            foreach (int i in late) (_role[i], _sentAt[i]) = (Post.Attacker, tick);
            if (late.Length > 0) Give(OrderKind.AttackMove, shore, late);
            return;
        }
        if (down && !leaves && far < IsleMusters)
        {
            int[] ready = [.. army.Where(i => _role[i] == Post.Attacker || _world.Health[i] > _world.TypeOf(i).Health * 55)];
            if (Strength(ready) < (_level == BotLevel.Easy ? 4 : 6)) return;
            // The quick ones wait for the slow ones, but not for ever.
            int longest = ready.Select(i => TimeTo(i, at)).Where(t => t < 75 * Second).DefaultIfEmpty(0).Max();
            if (isle.State != IsleState.Sits || tick - isle.Since < 60 * Second) ready = [.. ready.Where(i => _level == BotLevel.Easy || _world.Order[i] == OrderKind.Attack || TimeTo(i, at) + 4 * Second >= longest - (_isleOut == isle.Since ? tick - _isleFrom : 0))];
            if (_isleOut != isle.Since && isle.State == IsleState.Sits) (_isleOut, _isleFrom) = (isle.Since, tick);
            foreach (int i in ready) _role[i] = Post.Attacker;
            Engage(ready, target, at);
            return;
        }
        int[] out_ = [.. army.Where(i => _role[i] == Post.Attacker)];
        if (out_.Length == 0) return;
        foreach (int i in out_) (_role[i], _sentAt[i]) = (Post.Army, tick);
        Give(OrderKind.Move, Map.Front(_start), out_);
    }

    /// <summary>The time that it leaves for the way home. A weak player forgets it.</summary>
    private int HomeBefore => _level == BotLevel.Easy ? 0 : 15 * Second;

    private int TimeTo(int unit, int cell) => Numbers.Sqrt(Far(_world.CellOf(unit), cell)) / Math.Max(1, _world.TypeOf(unit).Speed);

    /// <summary>Dry ground of its own that is nearest to where the island kneels, or -1.</summary>
    private int Muster(Isle isle)
    {
        int best = -1, goal = Map.CellAt(isle.GoalX, isle.GoalY), home = Map.Front(_start), region = Map.Region(Mover.Land, home);
        long least = long.MaxValue;
        for (int y = 6; y < Map.High - 6; y += 6)
            for (int x = 6; x < Map.Wide - 6; x += 6)
            {
                int cell = y * Map.Width + x;
                long far = Far(cell, goal);
                if (far >= least || far < 190_000L * 190_000 || Far(cell, home) > 330_000L * 330_000 || Map.Region(Mover.Land, cell) != region || !Map.NeverCloses(Mover.Land, cell) || !Map.CanPark(Mover.Land, cell)) continue;
                (least, best) = (far, cell);
            }
        return best;
    }

    private void Engage(IEnumerable<int> units, int target, int at)
    {
        int id = _world.IdOf(target);
        int[] go = [.. units.Where(i => _world.Health[i] > 0 && (_world.Order[i] != OrderKind.Attack || _world.Tick - _sentAt[i] > 20 * Second) && _world.Aim[i] < 0 && MayFight(i, target))];
        if (go.Length == 0) return;
        foreach (int i in go) _sentAt[i] = _world.Tick;
        _match.Give(new Command(_player, OrderKind.Attack, -1, id, [.. go.Select(_world.IdOf)]));
    }

    private bool MayFight(int unit, int target) => _world.Types.Blow(_world.Type[unit], _world.Type[target]) > 0;

    /// <summary>One part for all of them: the open heart before all, then what is near to them, hurt or worth much. Two computers begin on two sides.</summary>
    private int PartToFight(Isle isle)
    {
        int slot(int n) => _world.SlotOf(isle.Parts[n]);
        if (isle.IsOpen && slot(IslePlan.Heart) >= 0) return _islePart = IslePlan.Heart;
        if (_islePart >= 0 && slot(_islePart) >= 0 && _world.Tick - _islePartAt < 60 * Second) return _islePart;
        int best = -1, home = Base;
        long least = long.MaxValue;
        for (int n = 0; n < IslePlan.Heart; n++)
        {
            if (slot(n) is not (>= 0 and var i)) continue;
            long worth = Numbers.Sqrt(Far(home, _world.CellOf(i))) / 1000 + _world.Health[i] / _world.TypeOf(i).Health * 2;
            worth -= IslePlan.Parts[n].Kind switch { IslePart.Gun => 60, IslePart.Yard => 70, IslePart.Shield => 50, IslePart.Hangar => 20, _ => 0 };
            if (worth < least) (least, best) = (worth, n);
        }
        (_islePart, _islePartAt) = (best, _world.Tick);
        return best;
    }
}
