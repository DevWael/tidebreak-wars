namespace TidebreakWars.Rules;

// Soldiers in houses, as the computer uses them, and how it clears a house that somebody else holds. It knows what a player
// knows: whom it sees at a window. All of it asks what a type can do (fire, shells against walls, people on foot), never for a name.
public sealed partial class Builder
{
    /// <param name="From">The tick from which it puts guards into houses.</param>
    /// <param name="Most">Into how many houses at the same time.</param>
    /// <param name="Squads">Soldiers for each of them.</param>
    /// <param name="Storms">Whether its soldiers go in to throw others out.</param>
    private sealed record HouseHabits(int From, int Most, int Squads, bool Storms);

    private HouseHabits InHouses => _level switch
    {
        BotLevel.Easy => new(7 * Minute, 1, 1, false),
        BotLevel.Medium => new(4 * Minute, 2, 2, true),
        BotLevel.Hard => new(3 * Minute, 3, 2, true),
        _ => new(5 * Minute / 2, 4, 2, true),
    };

    /// <summary>For the match tool: the players who do not use houses, to see what it is worth.</summary>
    internal static Func<Match, byte, bool>? Homeless;

    private const int Covers = 50_000;              // mm: what lies this near to a house can be held from it
    private const long NearHouse = 220_000;         // mm: enemies this near make guards worth it
    private const int BoredAfter = 2 * Minute;      // guards who had no enemy near for so long go back to the army
    private const int WorthGuarding = 3, NearWindow = 22_000;
    private int[] _standing = [];                   // for each house what it is worth because of the ground: a ford or a bridge beside it, a town around it
    private int[] _wanted = [];                     // for each house when an enemy was last known near it
    private int _housed;                            // how many of the soldiers it knows of were seen in houses, in percent
    private int _housesAt;                          // when it looks for the next house

    private void UseHouses()
    {
        if (Map.Houses.Length == 0 || !_shelters) return;
        CountHoused();
        ClearHouses(InHouses);
        TakeCover();
        GuardHouses(InHouses);
    }

    private void CountHoused()
    {
        int inside = 0, all = 0;
        foreach ((int enemy, _) in Enemies()) if (_world.Kind[enemy] == Mover.Foot && View.CanSee(enemy)) { all++; if (_world.IsInside(enemy)) inside++; }
        if (all > 0) _housed = (_housed * 7 + 100 * inside / all) / 8;
    }

    /// <summary>What fire is worth more, because those whom it should burn sit in houses.</summary>
    private long OutOfHouses(Weapon gun, UnitType enemy, long gain) => _housed == 0 || !World.FitsInside(enemy) ? gain : gun.DamageType == DamageType.Fire || gun.Flushes ? gain * (100 + _housed) / 100 : gain * (100 - _housed / 3) / 100;

    // ---- Guards ----

    /// <summary>What the ground around a house is worth, once for a match.</summary>
    private int[] MeasureHouses()
    {
        var worth = new int[Map.Houses.Length];
        foreach (House house in Map.Houses)
        {
            int middle = Map.CellAt(house.X, house.Y), ford = 0;
            for (int y = -20; y <= 20; y += 4)
                for (int x = -20; x <= 20; x += 4)
                    if (OnMap(middle % Map.Width + x, middle / Map.Width + y) && middle + y * Map.Width + x is var cell && Map.IsTidal(cell) && !Map.IsBarred(Mover.Land, cell)) ford++;
            bool bridge = Map.Bridges.Any(b => b.FarFrom(house.X, house.Y) < Covers);
            int town = Map.Houses.Count(h => Square(h.X - house.X) + Square(h.Y - house.Y) < Square(60_000));
            worth[house.Index] = (bridge ? 3 : 0) + (ford >= 12 ? 2 : 0) + (town >= 4 ? 1 : 0);
        }
        return worth;
        static long Square(long of) => of * of;
    }

    /// <summary>What it is worth now, with everything of its own that it covers.</summary>
    private int WorthOf(House house)
    {
        int middle = Map.CellAt(house.X, house.Y), worth = _standing[house.Index];
        foreach (int i in _buildings) if (_world.TypeOf(i).OnVent && Far(_world.CellOf(i), middle) < (long)Covers * Covers) worth += 3;
        for (int v = 0; v < Map.Vents.Length; v++) if (_match.Owner[v] == _side && Far(Map.Vents[v].Cell, middle) < (long)Covers * Covers) worth += 2;
        foreach (Landmark place in _match.Landmarks) if (_match.HolderOf(place) == _side && Far(place.Cell, middle) < (long)Covers * Covers) worth += place.IsFort ? 4 : 3;
        return worth;
    }

    private void GuardHouses(HouseHabits habits)
    {
        int tick = _world.Tick;
        if (_standing.Length == 0) _standing = MeasureHouses();
        var held = new List<int>();
        foreach (int i in _mine)
        {
            if (_role[i] != Post.Keeper) continue;
            int house = Map.HouseAt(_way[i]);
            if (house < 0 || View.KnowsRuin(house) || _world.Health[i] < _world.TypeOf(i).Health * 35 || !_world.IsInside(i) && tick - _sentAt[i] > 3 * Minute) { Dismiss(i); continue; }
            if (!held.Contains(house)) held.Add(house);
            if (_world.IsInside(i) || _world.Order[i] != OrderKind.None || tick - _sentAt[i] < 6 * Second || _world.Burns(house)) continue;
            if (_world.RoomFor(_side, house) == 0) { Dismiss(i); continue; }
            Give(OrderKind.Enter, _way[i], [i]);
        }
        if (tick < habits.From || tick < _housesAt || _many && Ruined || _match.LacksCommand(_player)) return;
        _housesAt = tick + 10 * Second;
        if (_wanted.Length == 0) _wanted = [.. Enumerable.Repeat(-BoredAfter, Map.Houses.Length)];
        foreach (House house in Map.Houses) if (_armed.Exists(a => Far(a.Cell, Map.CellAt(house.X, house.Y)) < NearHouse * NearHouse)) _wanted[house.Index] = tick;
        // A house that covers nothing any more, or where nobody comes, is left.
        foreach (int house in held) if (WorthOf(Map.Houses[house]) < WorthGuarding || tick - _wanted[house] > BoredAfter) foreach (int i in _mine) if (_role[i] == Post.Keeper && Map.HouseAt(_way[i]) == house) Dismiss(i);
        if (held.Count >= habits.Most) return;
        int[] squads = [.. _mine.Where(i => _role[i] == Post.Army && World.FitsInside(_world.TypeOf(i)) && _world.TypeOf(i).Range > 25_000 && _world.Aim[i] < 0 && !_world.IsInside(i) && _world.Health[i] > _world.TypeOf(i).Health * 60)];
        // Most of the soldiers stay with the army.
        int all = _mine.Count(i => _world.Kind[i] == Mover.Foot && _world.TypeOf(i).Damage > 0);
        if (squads.Length < habits.Squads || (held.Count + 1) * habits.Squads * 2 > all) return;
        int best = -1;
        long most = 0;
        foreach (House house in Map.Houses)
        {
            int middle = Map.CellAt(house.X, house.Y), way = Metres(Base, middle);
            if (way > 700 || _wanted[house.Index] != tick || held.Contains(house.Index) || Far(Base, middle) * 8 / 10 > Far(EnemyHome(middle), middle) || View.RoomIn(house.Index) < habits.Squads || !View.Knows(middle)) continue;
            int worth = WorthOf(house);
            if (worth < WorthGuarding || held.Any(h => Far(Map.CellAt(Map.Houses[h].X, Map.Houses[h].Y), middle) < 45_000L * 45_000) || DangerAt(middle) > 2) continue;
            long score = worth * 10_000L / (200 + way) * (_rival >= 0 && Far(HomeOf(_rival), middle) < Far(HomeOf(_rival), Base) ? 3 : 2);
            if (score > most) (most, best) = (score, house.Index);
        }
        if (best < 0) return;
        int goal = Map.CellAt(Map.Houses[best].X, Map.Houses[best].Y);
        if (Map.HouseAt(goal) != best) goal = Map.Houses[best].Cells[0];
        int[] men = [.. squads.OrderBy(i => Far(_world.CellOf(i), goal)).ThenBy(i => i).Take(habits.Squads)];
        foreach (int i in men) (_role[i], _way[i], _sentAt[i]) = (Post.Keeper, goal, tick);
        Give(OrderKind.Enter, goal, men);

        void Dismiss(int i) => (_role[i], _way[i], _sentAt[i]) = (Post.Army, -1, tick);
    }

    /// <summary>Soldiers at home who are shot at beside a house fight from its windows.</summary>
    private void TakeCover()
    {
        if (_level == BotLevel.Easy) return;
        foreach (int i in _mine)
        {
            if (_role[i] != Post.Army || _world.Kind[i] != Mover.Foot || _world.IsInside(i) || _world.GoesInto(i) >= 0 || !World.FitsInside(_world.TypeOf(i)) || _world.TypeOf(i).Range < 25_000 || _world.Aim[i] < 0 && _world.Quiet(i) > 2 * Second) continue;
            int here = _world.CellOf(i), best = -1;
            long nearest = (long)NearWindow * NearWindow;
            foreach (House house in Map.Houses)
            {
                if (Math.Abs(house.X - _world.X[i]) > 2 * NearWindow || Math.Abs(house.Y - _world.Y[i]) > 2 * NearWindow || View.RoomIn(house.Index) == 0 || HasFoes(house.Index)) continue;
                foreach (int window in house.Windows) if (Far(window, here) < nearest) (nearest, best) = (Far(window, here), window);
            }
            if (best >= 0) { _sentAt[i] = _world.Tick; Give(OrderKind.Enter, best, [i]); }
        }
    }

    private bool HasFoes(int house) => Enemies().Exists(e => _world.HouseOf(e.Unit) == house && View.CanSee(e.Unit));

    // ---- Clearing ----

    /// <summary>
    /// Enemies at the windows of a house where it has somebody near: fire goes first and drives them out, then what breaks
    /// walls, and when neither is there, soldiers go in, but only when they are enough.
    /// </summary>
    private void ClearHouses(HouseHabits habits)
    {
        int tick = _world.Tick;
        var known = new List<(int House, int Unit, long Fists)>();
        foreach ((int enemy, _) in Enemies())
        {
            if (!View.CanSee(enemy) || _world.HouseOf(enemy) is not (>= 0 and var house)) continue;
            int at = known.FindIndex(k => k.House == house);
            if (at < 0) known.Add((house, enemy, _world.Fists(enemy))); else known[at] = known[at] with { Fists = known[at].Fists + _world.Fists(enemy) };
        }
        foreach ((int number, int enemy, long fists) in known)
        {
            House house = Map.Houses[number];
            int middle = Map.CellAt(house.X, house.Y);
            int[] near = [.. _mine.Where(i => _role[i] is Post.Army or Post.Attacker or Post.Taker && _world.TypeOf(i) is { Damage: > 0, Jet: false } && Far(_world.CellOf(i), middle) < 90_000L * 90_000 && _world.TargetOf(i) != enemy && _world.GoesInto(i) < 0 && tick - _sentAt[i] > 4 * Second)];
            // Nobody follows into the fire.
            if (near.Length == 0 || _world.Burns(number) || _mine.Exists(i => _world.TargetOf(i) is >= 0 and var foe && _world.HouseOf(foe) == number && HasFire(i, foe))) continue;
            int[] burn = [.. near.Where(i => HasFire(i, enemy) && MayGo(i, middle)).Take(2)];
            if (burn.Length > 0) { Aim(burn, enemy); continue; }
            // How much of its wall each of them breaks in a second.
            int[] guns = house.IsWall ? [] : [.. near.Where(i => _world.Kind[i] is Mover.Land or Mover.Hover && Breaks(i, enemy) >= 25 && MayGo(i, middle)).OrderBy(i => Far(_world.CellOf(i), middle)).ThenBy(i => i)];
            int left = _world.Houses[number] / 100, each = 0;
            int[] sent = [.. guns.TakeWhile(i => (each += Breaks(i, enemy)) < left / 8 + 60)];
            if (sent.Length > 0 && sent.Sum(i => Breaks(i, enemy)) * 25 > left) { Aim(sent, enemy); continue; }
            if (!habits.Storms) continue;
            int[] men = [.. near.Where(i => World.FitsInside(_world.TypeOf(i)) && Far(_world.CellOf(i), middle) < 45_000L * 45_000 && _world.Health[i] > _world.TypeOf(i).Health * 40).OrderBy(i => Far(_world.CellOf(i), middle)).ThenBy(i => i).Take(house.Room)];
            if (men.Sum(_world.Fists) < fists * (_level >= BotLevel.Hard ? 17 : 22) / 10) continue;
            foreach (int i in men) _sentAt[i] = tick;
            Give(OrderKind.Enter, _world.CellOf(enemy), men);
        }

        void Aim(IEnumerable<int> units, int enemy)
        {
            int[] all = [.. units];
            foreach (int i in all) _sentAt[i] = tick;
            _match.Give(new Command(_player, OrderKind.Attack, -1, _world.IdOf(enemy), [.. all.Select(_world.IdOf)], Cautious: true));
        }
    }

    private bool HasFire(int i, int enemy) => _world.Types.GunFor(_world.Type[i], _world.Type[enemy]) is { } gun && (gun.DamageType == DamageType.Fire || gun.Flushes || gun.Embers > 0);

    /// <summary>What a unit takes from the walls in a second while it shoots at somebody inside, in hit points.</summary>
    private int Breaks(int i, int enemy) => _world.Types.GunFor(_world.Type[i], _world.Type[enemy]) is { } gun ? (int)(_world.Types.Harm(gun, _command) * (long)gun.Volley * Second / gun.Reload / 100) : 0;
}
