namespace TidebreakWars.Rules;

// Places to capture. The computer sends a few soldiers to what is free, with somebody to protect them, leaves a squad behind and
// comes to help when somebody else stands there. What it knows is what a player knows: who holds which place is told to
// everybody, who guards it only shows to who has looked.
public sealed partial class Builder
{
    /// <param name="From">The tick from which it thinks of places.</param>
    /// <param name="Parties">To how many places it sends somebody at the same time.</param>
    /// <param name="Squads">Soldiers for each of them.</param>
    /// <param name="Escort">Strength that goes with them when it knows of nobody there.</param>
    /// <param name="Takes">Whether it also takes what an enemy holds.</param>
    /// <param name="Help">How far away the army helps a place of its own, in m.</param>
    private sealed record PlaceHabits(int From, int Parties, int Squads, int Escort, bool Takes, int Help);

    private PlaceHabits OnPlaces => _level switch
    {
        BotLevel.Easy => new(5 * Minute, 1, 1, 0, false, 0),
        BotLevel.Medium => new(3 * Minute, 1, 2, 0, true, 350),
        BotLevel.Hard => new(2 * Minute, 2, 2, 2, true, 500),
        _ => new(3 * Minute / 2, 3, 2, 2, true, 700),
    };

    private int[] _placeWait = [], _placeSent = [], _placeFailed = [];  // for each place: until when it leaves it alone, when the party left that is under way (0: none), and how many failed in a row
    private int _helped;                            // when the army last went to help a place

    private void SeekPlaces()
    {
        Landmark[] places = _match.Landmarks;
        if (places.Length == 0) return;
        if (_placeWait.Length == 0) (_placeWait, _placeSent, _placeFailed) = (new int[places.Length], new int[places.Length], new int[places.Length]);
        PlaceHabits habits = OnPlaces;
        int parties = 0;
        for (int n = 0; n < places.Length; n++) if (LeadParty(n, habits)) parties++;
        // First the own base.
        if (Enemies().Any(e => _world.TypeOf(e.Item1) is { IsBuilding: false, Damage: > 0 } && View.CanSee(e.Item1) && IsAtBuilding(e.Item2, mine: true))) return;
        if (_level > BotLevel.Easy) HelpPlaces(habits);
        if (_world.Tick < habits.From || parties >= habits.Parties || _many && Ruined || _match.LacksCommand(_player)) return;
        SendParty(habits);
    }

    private int[] PartyOf(int n) => [.. _mine.Where(i => _role[i] == Post.Taker && _way[i] == _match.Landmarks[n].Cell)];

    /// <summary>Looks after those who were sent to a place. True while they are still busy with it.</summary>
    private bool LeadParty(int n, PlaceHabits habits)
    {
        Landmark place = _match.Landmarks[n];
        int[] party = PartyOf(n), squads = [.. party.Where(i => _world.Kind[i] == Mover.Foot)];
        int tick = _world.Tick;
        bool ours = _match.HolderOf(place) == _side;
        if (ours) (_placeSent[n], _placeFailed[n]) = (0, 0);
        if (party.Length == 0)
        {
            if (_placeSent[n] > 0) GiveUp(); // all of them fell
            return false;
        }
        if (ours && place.Taken == 0 && !place.Contested)
        {
            // Done. One squad stays, unless the sea comes here; the others are free again.
            int guard = _level > BotLevel.Easy && Map.NeverCloses(Mover.Land, place.Cell) && squads.Length > 0 ? squads[0] : -1;
            foreach (int i in party) if (i != guard) Release(i);
            return false;
        }
        if (ours) return false; // the guard fights, and the army helps
        if (squads.Length == 0 || tick - _placeSent[n] > 7 * Minute)
        {
            // Nobody is left who could take it, or they never got there.
            foreach (int i in party) Release(i);
            GiveUp();
            return false;
        }
        int rest = squads.Min(i => Metres(_world.CellOf(i), place.Cell)) * 1000 / 180;
        if (place.Taken == 0 && !IsDryFrom(place.Cell, tick + rest))
        {
            // The sea is faster than they are.
            foreach (int i in party) Release(i);
            (_placeSent[n], _placeWait[n]) = (0, tick + Minute);
            return false;
        }
        foreach (int i in party) if (_world.Aim[i] < 0 && _world.Health[i] < _world.TypeOf(i).Health * 30) Release(i);
        party = [.. party.Where(i => _role[i] == Post.Taker)];
        int[] astray = [.. party.Where(i => _world.Order[i] == OrderKind.None && _world.Aim[i] < 0 && tick - _sentAt[i] > 6 * Second && Far(_world.CellOf(i), place.Cell) > 13_000L * 13_000)];
        foreach (IGrouping<bool, int> part in astray.GroupBy(i => _world.Kind[i] == Mover.Foot))
        {
            foreach (int i in part) _sentAt[i] = tick;
            Give(OrderKind.AttackMove, place.Cell, part, cautious: !part.Key);
        }
        return true;

        // Each time that it goes wrong it waits longer.
        void GiveUp() => (_placeSent[n], _placeWait[n], _placeFailed[n]) = (0, tick + (_level >= BotLevel.Hard ? 2 : 4) * Minute * Math.Min(4, 1 + _placeFailed[n]), _placeFailed[n] + 1);
        void Release(int i) => (_role[i], _way[i], _sentAt[i]) = (Post.Army, -1, tick);
    }

    /// <summary>What an enemy has at a place, as far as it knows: in units of strength.</summary>
    private int DangerAt(int cell)
    {
        int danger = 0;
        foreach ((int at, int more) in _armed) if (Far(at, cell) < 75_000L * 75_000) danger += more;
        return danger;
    }

    /// <summary>The army goes to a place of its side where somebody stands who does not belong there.</summary>
    private void HelpPlaces(PlaceHabits habits)
    {
        int tick = _world.Tick;
        if (tick - _helped < 12 * Second) return;
        foreach (Landmark place in _match.Landmarks)
        {
            if (place.Owner != _player || place.Taken == 0 && !place.Contested) continue;
            int needed = DangerAt(place.Cell) * 13 / 10 + 1, sent = 0;
            var help = new List<int>();
            foreach (int i in _mine.Where(i => _role[i] == Post.Army && _world.TypeOf(i) is { Damage: > 0, Jet: false } && _world.Kind[i] != Mover.Ship && _world.Aim[i] < 0 && tick - _sentAt[i] > 5 * Second && _world.Health[i] > _world.TypeOf(i).Health * 50)
                .OrderBy(i => Far(_world.CellOf(i), place.Cell)).ThenBy(i => i))
            {
                if (sent >= needed * OneStrong || Far(_world.CellOf(i), place.Cell) > (long)habits.Help * habits.Help * 1_000_000) break;
                if (!MayGo(i, place.Cell) || _world.Kind[i] == Mover.Land && !CanCross(_world.CellOf(i), place.Cell, [i])) continue;
                sent += _world.TypeOf(i).Cost;
                help.Add(i);
            }
            if (sent < needed * OneStrong * 2 / 3) continue; // too few would only be lost as well
            foreach (int i in help) _sentAt[i] = tick;
            _helped = tick;
            Give(OrderKind.AttackMove, place.Cell, help, cautious: true);
            return;
        }
    }

    private int WorthOf(Landmark place) => place.Kind switch
    {
        LandmarkKind.OilRig => 100,
        LandmarkKind.Fortress => 160,
        LandmarkKind.Fort => 80,
        LandmarkKind.Hospital => 40 + Math.Min(40, 4 * _mine.Count(i => _world.Kind[i] == Mover.Foot)),
        LandmarkKind.RadioMast => 55,
        LandmarkKind.Crane => 110, // it opens a way at high water, and shuts it for everybody else
        _ => 45,
    };

    private void SendParty(PlaceHabits habits)
    {
        int tick = _world.Tick, best = -1;
        long most = 0;
        int[] squads = [.. _mine.Where(i => _world.Kind[i] == Mover.Foot && _world.TypeOf(i).Damage > 0 && _world.Aim[i] < 0 && _world.Health[i] > _world.TypeOf(i).Health * 60 && _role[i] == Post.Army)];
        int[] army = [.. _mine.Where(i => _role[i] == Post.Army && _world.Kind[i] is (Mover.Land or Mover.Hover) && _world.TypeOf(i) is { Damage: > 0, OnlyProtects: false } && _world.Aim[i] < 0 && _world.Health[i] > _world.TypeOf(i).Health * 70)];
        // What is needed at home does not go for a walk.
        int spare = Strength(army) - NeededAtHome() - 3;
        int locked = _match.Locked;
        for (int n = 0; n < _match.Landmarks.Length; n++)
        {
            if (n == locked) continue;
            Landmark place = _match.Landmarks[n];
            int holder = _match.HolderOf(place);
            if (holder == _side || holder >= 0 && !habits.Takes || tick < _placeWait[n] || PartyOf(n).Length > 0 || !View.Knows(place.Cell) && Metres(Base, place.Cell) > 600 && _level < BotLevel.Hard) continue;
            // Easy only thinks of its own side of the map. The others also go for what is a quarter or 40% further for them than for an
            // enemy (these are squares): with a sharp line one of two neighbours would leave the fortress between them to the other.
            if (Far(Base, place.Cell) * (_level switch { BotLevel.Easy => 90, BotLevel.Medium => 64, _ => 50 }) / 100 > Far(EnemyHome(place.Cell), place.Cell)) continue;
            if (IsForAlly(place.Cell, -1) || AllyIsThere(place)) continue;
            int danger = DangerAt(place.Cell);
            if (danger > 0 && Need(danger) > spare) continue;
            int way = Metres(Base, place.Cell), walk = way * 1000 / 180 * 5 / 4;
            // A rig on the flats can only be taken while it is dry. They swim there if they have to.
            if (!IsDryFrom(place.Cell, tick + walk)) continue;
            long worth = WorthOf(place) * 1000L / (250 + way) * (holder < 0 ? 10 : _rival >= 0 && holder == _world.SideOf(_rival) ? 9 : 6) / (10 + danger);
            // First what an enemy can have just as soon; what lies behind the own base does not run away.
            if (holder < 0 && _level > BotLevel.Easy && Far(EnemyHome(place.Cell), place.Cell) * 64 / 100 < Far(Base, place.Cell)) worth = worth * 3 / 2;
            if (worth > most) (most, best) = (worth, n);
        }
        if (best < 0) return;
        int goal = _match.Landmarks[best].Cell;
        int[] men = [.. squads.OrderBy(i => Far(_world.CellOf(i), goal)).ThenBy(i => i).Take(habits.Squads)];
        if (men.Length < habits.Squads) { OrderSquad(); return; }
        int there = DangerAt(goal), strength = there > 0 ? Need(there) : Math.Min(habits.Escort, spare), escort = 0;
        var guards = new List<int>();
        foreach (int i in army.OrderBy(i => Far(_world.CellOf(i), goal)).ThenBy(i => i))
        {
            if (escort >= strength * OneStrong) break;
            if (_world.Kind[i] == Mover.Land && (!CanCross(_world.CellOf(i), goal, [i]) || Map.Region(Mover.Land, _world.CellOf(i)) != Map.Region(Mover.Land, goal))) continue;
            guards.Add(i);
            escort += _world.TypeOf(i).Cost;
        }
        if (there > 0 && escort < strength * OneStrong) { _placeWait[best] = tick + Minute / 2; return; }
        foreach (int i in men.Concat(guards)) (_role[i], _way[i], _sentAt[i]) = (Post.Taker, goal, tick);
        _placeSent[best] = tick;
        Give(OrderKind.AttackMove, goal, men);
        if (guards.Count > 0) Give(OrderKind.AttackMove, goal, guards, cautious: true);

        static int Need(int danger) => 2 + danger * 3 / 2;
    }

    private bool IsDryFrom(int cell, int tick) => Map.NeverCloses(Mover.Land, cell) || !Map.IsClosed(Mover.Land, cell, tick) && !Map.IsClosed(Mover.Land, cell, tick + 40 * Second);

    /// <summary>Allies tell each other where they go.</summary>
    private bool AllyIsThere(Landmark place)
    {
        for (int i = 0; i < _world.Count; i++)
            if (_world.Alive[i] && _world.Team[i] == _side && _world.Player[i] != _player && _world.Kind[i] == Mover.Foot && Far(_world.CellOf(i), place.Cell) < 40_000L * 40_000) return true;
        return false;
    }

    /// <summary>One more squad of riflemen, when it has a barracks with nothing to do and money for it.</summary>
    private void OrderSquad()
    {
        int rifles = _match.Own(_player, Role.Rifles);
        if (rifles < 0 || Me.Money < 2 * _match.PriceOf(_player, rifles) || Me.Queue.Any(j => j.Type == rifles) || _match.WhyNot(_player, rifles) != Lack.None) return;
        _match.Give(new Command(_player, OrderKind.Build, -1, -1, [_match.MakerFor(_player, rifles)], Type: rifles));
    }
}
