namespace TidebreakWars.Rules;

// The computer uses the same two orders as a player: a patrol between its extractors, scouts who go round, and escorts for
// those who cannot look after themselves. Easy does not do it. Whoever goes round, or along with a runner, still belongs to the
// army: an attack, a raid or a defence takes him at any time. When they were kept apart, NATO missed its few Skiff Lancers more
// than the Soviet Union its Mules, and won only 77 of 200 matches.
public sealed partial class Builder
{
    private const int Watchmen = 2;                 // how many go round between the extractors
    private const int MostStops = 4;
    private const int WatchFrom = 8;                // strength of the army from which it can spare somebody
    private int _watched;                           // which extractors the patrol goes to, as one number

    private readonly List<int> _asked = [];         // whom it has just sent on patrol. Orders count from the next tick on

    private void Queue(OrderKind kind, int[] units, params ReadOnlySpan<int> cells)
    {
        int[] ids = [.. units.Select(_world.IdOf)];
        for (int n = 0; n < cells.Length; n++) _match.Give(new Command(_player, kind, cells[n], -1, ids, Queue: n > 0));
    }

    private void Release(IEnumerable<int> units)
    {
        int[] all = [.. units];
        if (all.Length == 0) return;
        foreach (int i in all) (_role[i], _way[i], _sentAt[i]) = (Post.Army, -1, _world.Tick);
        Give(OrderKind.None, -1, all);
    }

    /// <summary>Quick units that fight at every tide, and that nobody has sent anywhere.</summary>
    private int[] Spare() => [.. _mine.Where(i => _role[i] == Post.Army && _world.TypeOf(i) is { Damage: > 0, OneWay: false, Jet: false } type && (_world.Kind[i] == Mover.Hover || type.IsDrone)
        && _sentAt[i] != _world.Tick && !_asked.Contains(i) && _world.OrderOf(i) == OrderKind.None && _world.Aim[i] < 0 && _world.Health[i] > type.Health * 70)];

    /// <summary>Two quick units go round between its extractors, so raiders and hackers do not come unseen.</summary>
    private void Watch()
    {
        if (_level == BotLevel.Easy) return;
        _asked.Clear();
        int[] watchmen = [.. _mine.Where(i => _role[i] == Post.Army && _world.OrderOf(i) == OrderKind.Patrol && _world.TypeOf(i).Damage > 0)];
        int[] hurt = [.. watchmen.Where(i => _world.Health[i] < _world.TypeOf(i).Health * 45)]; // for repairs
        Release(hurt);
        watchmen = [.. watchmen.Except(hurt)];
        int[] stops = Stops();
        if (stops.Length < 2) { Release(watchmen); return; }
        if (watchmen.Length < Watchmen && Strength(_mine.Where(i => _role[i] == Post.Army)) >= WatchFrom)
        {
            int[] more = [.. Spare().OrderBy(i => Far(_world.CellOf(i), stops[0])).Take(Watchmen - watchmen.Length)];
            if (more.Length > 0) (watchmen, _watched) = ([.. watchmen, .. more], 0); // they start together
        }
        if (watchmen.Length == 0) return;
        int now = stops.Aggregate(17, (sum, cell) => unchecked(sum * 31 + cell));
        if (now == _watched && watchmen.All(i => _world.OrderOf(i) == OrderKind.Patrol)) return;
        _watched = now;
        _asked.AddRange(watchmen);
        Queue(OrderKind.Patrol, watchmen, stops);
    }

    /// <summary>Its extractors that quick units can reach, one after the other from the base on.</summary>
    private int[] Stops()
    {
        int region = _world.Map.Region(Mover.Hover, _world.Map.Front(_start)), from = Base;
        var left = new List<int>();
        foreach (int b in _buildings) if (_world.TypeOf(b).OnVent) left.Add(MiddleOf(b, _world.X[b], _world.Y[b]));
        var stops = new List<int>();
        while (left.Count > 0 && stops.Count < MostStops)
        {
            int next = left.MinBy(cell => Far(from, cell));
            left.Remove(next);
            if (Far(Base, next) < 40_000L * 40_000 || !Reached(next)) continue; // the one in the base sees everybody anyway
            stops.Add(from = next);
        }
        return [.. stops];

        // The ground under the building is closed, so somewhere beside it.
        bool Reached(int cell)
        {
            foreach (int beside in (ReadOnlySpan<int>)[10, -10, 10 * Map.Width, -10 * Map.Width])
                if (Map.InGrid(cell + beside) && _world.Map.Region(Mover.Hover, cell + beside) == region) return true;
            return false;
        }
    }

    /// <summary>Whether somebody goes along with a unit already.</summary>
    private bool HasEscort(int unit) => _mine.Any(i => _world.WardOf(i) == unit);

    /// <summary>
    /// Artillery reaches far and falls to the first one who comes near, so on an attack somebody stays with each piece. And who
    /// fetches salvage from the flats gets company when there are enough others.
    /// </summary>
    private void SendEscorts()
    {
        if (_level == BotLevel.Easy) return;
        // Whoever has come home with his friend is free again.
        Release(_mine.Where(i => _world.OrderOf(i) == OrderKind.Escort && _world.WardOf(i) is >= 0 and var friend && _role[friend] is not (Post.Attacker or Post.Runner)));

        int attackers = _mine.Count(i => _role[i] == Post.Attacker), escorts = _mine.Count(i => _role[i] == Post.Attacker && _world.OrderOf(i) == OrderKind.Escort);
        var taken = new HashSet<int>();             // only asked, never gone through. Orders of this look count from the next tick on
        foreach (int gun in _mine)
        {
            if (_role[gun] != Post.Attacker || !NeedsCompany(_world.TypeOf(gun)) || (escorts + 1) * 4 > attackers || HasEscort(gun)) continue;
            int best = _mine.Where(i => _role[i] == Post.Attacker && _world.TypeOf(i) is { Damage: > 0, OneWay: false } type && !NeedsCompany(type) && _world.Kind[i] is Mover.Land or Mover.Hover && _world.SpeedOf(i) * 5 >= _world.SpeedOf(gun) * 4 && !taken.Contains(i) && !_world.HasStanding(i) && _world.Aim[i] < 0
                && _world.DistanceBetween(i, gun) < 60_000L * 60_000 && _world.Health[i] > _world.TypeOf(i).Health * 50).OrderBy(i => _world.DistanceBetween(i, gun)).FirstOrDefault(-1);
            if (best < 0) continue;
            escorts++;
            taken.Add(best);
            GoWith(best, gun);
        }
        foreach (int runner in _mine)
        {
            if (_role[runner] != Post.Runner || _way[runner] < 0 || Far(Base, _way[runner]) < 90_000L * 90_000 || HasEscort(runner)) continue;
            int[] spare = Spare();
            if (spare.Length < 2) break;
            int best = spare.MinBy(i => _world.DistanceBetween(i, runner));
            GoWith(best, runner);
            break; // one at each look: the next one must not get the same company
        }

        void GoWith(int escort, int friend) => _match.Give(new Command(_player, OrderKind.Escort, -1, _world.IdOf(friend), [_world.IdOf(escort)]));
    }

    private static bool NeedsCompany(UnitType type) => type.Role is Role.Artillery or Role.Missile && type.Armour != Armour.Heavy;

    /// <summary>A scout does not fly to one place and back: it goes round over up to three that nobody has seen for long. It turns round before anti-air by itself.</summary>
    private void SendRound(int scout, int first)
    {
        var round = new List<int> { first };
        while (round.Count < 3)
        {
            int best = -1;
            long most = 0;
            for (int n = 0; n < _looked.Length; n++)
            {
                int cell = LookAt(n);
                if (cell < 0 || _world.Tick - _looked[n] < 30 * Second || round.Any(r => Far(r, cell) < 70_000L * 70_000) || Far(round[^1], cell) > 170_000L * 170_000 || Flak(round[^1], cell) > 0) continue;
                long worth = Math.Min(_world.Tick - _looked[n], 180 * Second) / Second * 4 - Numbers.Sqrt(Far(round[^1], cell)) / 500 + 1000;
                if (worth > most) (most, best) = (worth, cell);
            }
            if (best < 0) break;
            round.Add(best);
        }
        Queue(OrderKind.Patrol, [scout], [.. round]);
        if (round.Count > 1) _match.Give(new Command(_player, OrderKind.Patrol, first, -1, [_world.IdOf(scout)], CellEnd: first, Queue: true));
    }
}
