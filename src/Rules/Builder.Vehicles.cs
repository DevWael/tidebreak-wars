namespace TidebreakWars.Rules;

// Vehicles with a trick, as the computer sees them. All of it asks for traits, so a new row in units.csv needs no line here.
public sealed partial class Builder
{
    /// <summary>What a mirror takes from a duel, and what it adds to it for the other side: a part of the light goes back to where it came from.</summary>
    private void Mirrored(UnitType unit, UnitType enemy, ref long gain, ref long loss)
    {
        if ((unit.Mirrors | enemy.Mirrors) == 0) return;
        if (unit.Mirrors > 0 && _world.Types.GunFor(enemy.Index, unit.Index) is { IsLight: true } theirs) (gain, loss) = (gain + Returned(enemy, theirs, unit), loss * (100 - unit.Mirrors) / 100);
        if (enemy.Mirrors > 0 && _world.Types.GunFor(unit.Index, enemy.Index) is { IsLight: true } ours) (loss, gain) = (loss + Returned(unit, ours, enemy), gain * (100 - enemy.Mirrors) / 100);

        // The price of what somebody loses by his own light in a minute, for each brine-fire that the mirror costs, in 1/1000.
        long Returned(UnitType who, Weapon gun, UnitType mirror) =>
            _world.Types.Harm(gun, who.Index) * (long)gun.Volley * mirror.Mirrors / 100 * 60 * Second / gun.Reload * who.Cost / who.Health * 10 / mirror.Cost;
    }

    /// <summary>A magnet holds one of its units: whoever is near goes for the magnet, for then it is free.</summary>
    private void FreeHeld()
    {
        if (_level == BotLevel.Easy) return;
        foreach (Hold hold in _world.Holdings)
            if (_world.SlotOf(hold.Unit) is >= 0 and var held && _world.Player[held] == _player && _world.SlotOf(hold.By) is >= 0 and var by && View.CanSee(by)) Catch(by, 80_000, 4, attackers: true);
    }

    // ---- Over the road that somebody freezes ----

    private const int MostBehind = 6;
    private int _ahead = -1; // the id of the one who freezes the road for them

    /// <summary>The tanks at home that could go behind somebody who freezes a road. They need all of the time that the sea stays.</summary>
    private int[] FollowersOf(int ahead)
    {
        SeaClock clock = _world.Map.Clock;
        if (_level < BotLevel.Medium || clock.Still || clock.Phase(_world.Tick) is not (TidePhase.Flood or TidePhase.Rising)) return [];
        (_ahead, int here) = (_world.IdOf(ahead), _world.CellOf(ahead));
        return [.. _mine.Where(i => _role[i] == Post.Army && _world.Kind[i] == Mover.Land && _world.TypeOf(i) is { Damage: > 0, Single: false } && _world.TypeOf(i).Speed * 10 >= _world.TypeOf(ahead).Speed * 9
            && _world.Order[i] == OrderKind.None && _world.Aim[i] < 0 && _world.Health[i] > _world.TypeOf(i).Health * 70 && Far(_world.CellOf(i), here) < 90_000L * 90_000).OrderBy(i => Far(_world.CellOf(i), here)).ThenBy(i => i).Take(MostBehind)];
    }

    private void Follow(int[] units)
    {
        foreach (int i in units) (_role[i], _sentAt[i]) = (Post.Follower, _world.Tick);
        _match.Give(new Command(_player, OrderKind.Escort, -1, _ahead, [.. units.Select(_world.IdOf)]));
    }

    /// <summary>When the one in front is gone or goes home, those behind him are an army again. The rules bring them out of the water in time.</summary>
    private void FollowRoads()
    {
        int ahead = _ahead < 0 ? -1 : _world.SlotOf(_ahead);
        if (ahead >= 0 && _role[ahead] == Post.Raider && _world.Player[ahead] == _player) return;
        _ahead = -1;
        int[] late = [.. _mine.Where(i => _role[i] == Post.Follower)];
        foreach (int i in late) _role[i] = Post.Army;
        if (late.Length > 0) Give(OrderKind.AttackMove, _world.Map.Front(_start), late, cautious: true);
    }

    // ---- In an ambush ----

    /// <summary>Whoever shoots best out of an ambush waits at the own vent that is nearest to the enemy: one at each, and about half of them. A single one too: in an attack it is a tank like others.</summary>
    private void LieInWait()
    {
        if (_level < BotLevel.Medium) return;
        int[] kind = [.. _mine.Where(i => _world.TypeOf(i).Ambush > 0)];
        if (kind.Length == 0) return;
        foreach (int i in kind)
            if (_role[i] == Post.Waiter && (_world.Health[i] < _world.TypeOf(i).Health * 50 || Array.FindIndex(_world.Map.Vents, v => v.Cell == _way[i]) is var v && (v < 0 || _match.Owner[v] != _side))) { _role[i] = Post.Army; Give(OrderKind.Retreat, -1, [i]); }
        // Whoever helped somebody else in between goes back.
        foreach (int i in kind)
            if (_role[i] == Post.Waiter && _world.Order[i] == OrderKind.None && _world.Aim[i] < 0 && Far(_world.CellOf(i), _way[i]) > 40_000L * 40_000) Give(OrderKind.Move, _way[i], [i], cautious: true);
        if (kind.Count(i => _role[i] == Post.Waiter) >= (kind.Length + 1) / 2) return;
        int first = Array.FindIndex(kind, i => _role[i] == Post.Army && _world.Order[i] == OrderKind.None && _world.Aim[i] < 0 && _world.Health[i] > _world.TypeOf(i).Health * 75);
        if (first < 0) return;
        int best = -1, home = EnemyHome(Base);
        for (int v = 0; v < _world.Map.Vents.Length; v++)
        {
            int cell = _world.Map.Vents[v].Cell;
            if (_match.Owner[v] != _side || Far(cell, Base) < 60_000L * 60_000 || !_world.Map.NeverCloses(Mover.Land, cell) || !CanReach(cell, false) || kind.Any(i => _role[i] == Post.Waiter && _way[i] == cell)) continue;
            if (best < 0 || home >= 0 && Far(cell, home) < Far(best, home)) best = cell;
        }
        if (best < 0) return;
        int free = kind[first];
        (_role[free], _way[free]) = (Post.Waiter, best);
        // Beside it, on the side to its own base: who takes the vent comes from the other one.
        int dx = Math.Sign(Base % Map.Width - best % Map.Width) * 5, dy = Math.Sign(Base / Map.Width - best / Map.Width) * 5, beside = best + dx + dy * Map.Width;
        Give(OrderKind.Move, OnMap(best % Map.Width + dx, best / Map.Width + dy) && _world.Map.CanPark(Mover.Land, beside) ? beside : best, [free], cautious: true);
    }
}
