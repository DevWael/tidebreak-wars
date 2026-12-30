namespace TidebreakWars.Rules;

// Spies of the computer, and how it finds those of others. It knows of a masked spy only what a person can see: that the mask
// of somebody slips. Then it sends a scout, and without one a squad that shoots at the place.
public sealed partial class Builder
{
    /// <summary>A switch of the match tool, to see what spies are worth: whose computer makes none.</summary>
    internal static Func<Match, int, bool>? WithoutSpies;

    private int _nextSpy;                           // one that is lost is not replaced at once
    private const int SpyRest = 150 * Second;
    private readonly int[] _saw;                    // for each unit: how often it has seen a mask slip
    private int _sawAt;                             // when it last looked for that

    /// <summary>How often a mask has to slip before its eyes before it believes it. Easy never does.</summary>
    private int Believes => _level switch { BotLevel.Easy => int.MaxValue, BotLevel.Medium => 5, BotLevel.Hard => 4, _ => 3 };

    private int SpiesWanted => _level < BotLevel.Hard || !_match.HasSpies || Me.Supply < 16 || _world.Tick < _nextSpy || WithoutSpies?.Invoke(_match, _player) == true ? 0 : 1;

    /// <summary>What a theft is worth to it, compared with the others.</summary>
    private int WorthRobbing(Loot what) => what switch { Loot.Clock => 180, Loot.Unit => 130, Loot.Power => 120, Loot.Money => _match.UnlimitedMoney ? 0 : 110, Loot.Eyes => 70, Loot.Map => 60, _ => 0 };

    /// <summary>A spy goes for the building that is worth most and guarded least, as far as it knows.</summary>
    private void SendSpies()
    {
        foreach (int spy in _mine)
        {
            if (!_world.TypeOf(spy).Robs || _world.RobberyOf(spy) > 0 || _world.Order[spy] == OrderKind.Move && _world.IsMoving(spy) && _world.Tick - _sentAt[spy] < 60 * Second) continue;
            int here = _world.CellOf(spy), going = _world.TargetOf(spy), best = -1;
            bool onTheWay = going >= 0 && _world.Tick - _sentAt[spy] < 90 * Second;
            long most = 0, now = 0;
            foreach ((int enemy, int at) in Enemies())
            {
                if (_world.Kind[enemy] != Mover.Fixed || _world.LootAt(enemy) is var loot && WorthRobbing(loot) == 0 || View.CanSee(enemy) && !_world.CanBeRobbed(enemy) || at == _way[spy] && !onTheWay || !MayGo(spy, at)) continue;
                int danger = 1;
                foreach ((int other, int there) in Enemies())
                {
                    long far = Far(there, at);
                    if (_world.TypeOf(other).Damage > 0 && far < 30_000L * 30_000 || _world.TypeOf(other).Role == Role.Scout && far < 45_000L * 45_000) danger++;
                }
                long worth = 1_000_000L * WorthRobbing(loot) * (onTheWay ? 100 : 80 + _dice.Next(41)) / 100 / (200 + Numbers.Sqrt(Far(here, at)) / 1000) / (danger * danger);
                if (enemy == going) now = worth;
                if (worth > most) (most, best) = (worth, enemy);
            }
            if (onTheWay && (best < 0 || best == going || most < now * 2)) continue; // another door has to be much better
            if (best < 0) { _way[spy] = -1; continue; }
            (_way[spy], _sentAt[spy]) = (_world.CellOf(best), _world.Tick);
            int water = _world.TypeOf(spy).Sinks > 0 && !onTheWay ? WaterBeside(_world.CellOf(best), here) : -1;
            if (water >= 0) Give(OrderKind.Move, water, [spy]);
            _match.Give(new Command(_player, OrderKind.Attack, -1, _world.IdOf(best), [_world.IdOf(spy)], Queue: water >= 0));
        }
    }

    /// <summary>The deep water nearest to a door, so that a diver comes up beside it, or -1.</summary>
    private int WaterBeside(int door, int from)
    {
        (int x, int y) = (_world.Map.CentreX(door), _world.Map.CentreY(door));
        for (int far = 30_000; far <= 110_000; far += 20_000)
        {
            int best = -1;
            foreach ((int across, int down) in (ReadOnlySpan<(int, int)>)[(10, 0), (7, 7), (0, 10), (-7, 7), (-10, 0), (-7, -7), (0, -10), (7, -7)])
            {
                (int px, int py) = (x + far / 10 * across, y + far / 10 * down);
                if (px < 0 || py < 0 || px >= _world.Map.Width * Map.CellSize || py >= _world.Map.Height * Map.CellSize) continue;
                int cell = _world.Map.CellAt(px, py);
                if (_world.IsDeep(cell, _world.Tick) && (best < 0 || Far(cell, from) < Far(best, from))) best = cell;
            }
            if (best >= 0) return best;
        }
        return -1;
    }

    /// <summary>Whoever walks through its base with a mask that slips is looked at from near.</summary>
    private void CatchSpies()
    {
        int from = Math.Max(_sawAt, _world.Tick - 6 * Second);
        _sawAt = _world.Tick;
        if (!_match.HasSpies || _level == BotLevel.Easy) return;
        for (int i = 0; i < _world.Count; i++)
        {
            if (!_world.TypeOf(i).Robs || _world.Team[i] == _side) continue;
            if (!_world.Alive[i] || _world.IsAboard(i)) { _saw[i] = 0; continue; }
            if (View.CanSee(i)) { if (IsAtBuilding(_world.CellOf(i), mine: true)) Catch(i, 140_000, 3, attackers: false); continue; }
            if (!_world.IsMasked(i) || _world.IsSunk(i) || !View.Vision.Sees(_world.X[i], _world.Y[i])) continue;
            int at = _world.CellOf(i);
            if (!_buildings.Any(b => Far(_world.CellOf(b), at) < 60_000L * 60_000)) continue; // a lonely man out there is nothing to look at twice
            _saw[i] += _world.SlipsBetween(i, from, _world.Tick);
            if (_saw[i] < Believes) continue;
            _saw[i] = 0; // it looks again before it sends the next
            int scout = _mine.Where(s => _world.TypeOf(s).Role == Role.Scout).OrderBy(s => Far(_world.CellOf(s), at)).FirstOrDefault(-1);
            if (scout >= 0 && Far(_world.CellOf(scout), at) < 400_000L * 400_000)
            {
                (_way[scout], _sentAt[scout]) = (at, _world.Tick);
                Give(OrderKind.Move, at, [scout]);
                continue;
            }
            int[] guards = [.. _mine.Where(g => _role[g] != Post.Attacker && _world.TypeOf(g) is { Damage: > 0, Jet: false } type && type.Guns[0].Blast == 0 && _world.Kind[g] is Mover.Foot or Mover.Land or Mover.Hover && Far(_world.CellOf(g), at) < 70_000L * 70_000)
                .OrderBy(g => Far(_world.CellOf(g), at)).Take(2)];
            if (guards.Length == 0) continue;
            foreach (int g in guards) _sentAt[g] = _world.Tick;
            Give(OrderKind.ForceFire, at, guards);
        }
    }
}
