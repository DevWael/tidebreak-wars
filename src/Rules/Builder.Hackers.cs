namespace TidebreakWars.Rules;

// Hackers of the computer: where they go, and who goes for those of the enemy.
public sealed partial class Builder
{
    private readonly Dictionary<int, (int Cell, int Until)> _refused = []; // for each hacker, by id: where he did not go when he was sent. Only looked up

    private int _nextHacker;                        // one that is lost is not replaced at once

    /// <summary>How many it wants. They open the way through turrets, so they come with an army that has something to open.</summary>
    private int HackersWanted => _level == BotLevel.Easy || Me.Supply < 20 || _world.Tick < _nextHacker ? 0 : _level >= BotLevel.Hard && Me.Supply > 45 ? 2 : 1;

    /// <summary>
    /// A hacker goes with an attack and stops what stands in its way. While the army is at home it looks for something that
    /// nobody guards: an extractor pays the one who has hacked it.
    /// </summary>
    private void SendHackers()
    {
        int[] hackers = [.. _mine.Where(i => _world.TypeOf(i).Hacks > 0)];
        if (hackers.Length == 0) return;
        int[] away = [.. _mine.Where(i => _role[i] == Post.Attacker && _world.Kind[i] is Mover.Land or Mover.Foot or Mover.Hover)];
        int front = away.Length == 0 ? -1 : Map.CellAt((int)away.Average(i => (long)_world.X[i]), (int)away.Average(i => (long)_world.Y[i]));
        var taken = new HashSet<int>();                             // only asked, never gone through
        foreach (int i in hackers) if (_way[i] >= 0) taken.Add(_way[i]);
        foreach (int hacker in hackers)
        {
            if (_world.Aim[hacker] >= 0) continue;                  // it is at work
            // He has not gone, because the sea would cut him off there. Something else comes first for a while.
            if (_way[hacker] >= 0 && _world.Order[hacker] == OrderKind.None && Far(_world.CellOf(hacker), _way[hacker]) > 95_000L * 95_000)
            {
                _refused[_world.IdOf(hacker)] = (_way[hacker], _world.Tick + 45 * Second);
                _way[hacker] = -1;
            }
            int here = _world.CellOf(hacker), old = _way[hacker], best = -1;
            var refused = _refused.GetValueOrDefault(_world.IdOf(hacker), (-1, 0));
            long most = 0;
            foreach ((int enemy, int at) in Enemies())
            {
                UnitType type = _world.TypeOf(enemy);
                if (at == refused.Item1 && _world.Tick < refused.Item2) continue;
                if (!type.IsBuilding || at != old && taken.Contains(at) || _world.PasswordsLeft(enemy) > 0 && View.CanSee(enemy)) continue;
                // With the army it works on what the army meets. Alone it stays away from everybody who could catch it.
                long far = Far(here, at), army = front < 0 ? long.MaxValue : Far(front, at);
                bool along = army < 110_000L * 110_000 && far > army / 2; // never in front of it
                int danger = 0, friends = 0;
                foreach ((int other, int there) in Enemies()) if (!_world.TypeOf(other).IsBuilding && _world.TypeOf(other).Damage > 0 && Far(there, at) < 80_000L * 80_000) danger += _world.TypeOf(other).Cost;
                if (along) friends = away.Where(i => Far(_world.CellOf(i), at) < 110_000L * 110_000).Sum(i => _world.TypeOf(i).Cost);
                if (danger > friends || !along && (!type.OnVent || !IsNear(at) && far > 200_000L * 200_000)) continue;
                long worth = (long)type.Cost * World.HackValue(type) / (60 + Numbers.Sqrt(far) / 1000) * (at == old ? 14 : 10) / 10 * (along ? 2 : 1);
                if (worth > most) (most, best) = (worth, at);
            }
            if (best >= 0)
            {
                if (best == old && _world.Order[hacker] != OrderKind.None) continue;
                taken.Add(best);
                (_way[hacker], _sentAt[hacker]) = (best, _world.Tick);
                // On an attack-move it goes no further than it is safe, and picks what is worth most when it is there.
                Give(OrderKind.AttackMove, best, [hacker], cautious: true);
            }
            // Nothing to do: behind the army, or at home.
            else if (_world.Tick - _sentAt[hacker] > 8 * Second && Far(here, front < 0 ? _world.Map.Front(_start) : front) > 45_000L * 45_000)
            {
                (_way[hacker], _sentAt[hacker]) = (-1, _world.Tick);
                Give(OrderKind.AttackMove, front < 0 ? _world.Map.Front(_start) : front, [hacker], cautious: true);
            }
        }
    }

    /// <summary>The enemy hacker that holds one of its buildings, when the link has shown him: the nearest guards go for him before all others.</summary>
    private void CatchHackers()
    {
        foreach (int building in _buildings)
        {
            if (_world.HackerOf(building) is not (>= 0 and var hacker) || !View.CanSee(hacker)) continue;
            int at = _world.CellOf(hacker);
            int[] guards = [.. _mine.Where(i => _role[i] != Post.Attacker && _world.Types.Blow(_world.Type[i], _world.Type[hacker]) > 0 && !_world.TypeOf(i).Jet && MayGo(i, at) && Far(_world.CellOf(i), at) < 140_000L * 140_000)
                .OrderBy(i => Numbers.Sqrt(Far(_world.CellOf(i), at)) / Math.Max(1, _world.SpeedOf(i))).Take(3)];
            if (guards.Length == 0) continue;
            foreach (int i in guards) _sentAt[i] = _world.Tick;
            _match.Give(new Command(_player, OrderKind.Attack, -1, _world.IdOf(hacker), [.. guards.Select(_world.IdOf)], Cautious: true));
        }
    }
}
