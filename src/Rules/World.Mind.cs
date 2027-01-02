namespace TidebreakWars.Rules;

// How a unit thinks for itself between orders. There is no list of moves for each situation. Twice a second a unit
// near the enemy looks at the places it could stand, works out what it would destroy and what it would lose at each
// one, and takes the best. Keeping a ship out of reach of tanks, pulling a hurt tank out of the line, circling,
// closing in for a kill, or giving up a chase before the sea returns all come out of the same sum.
public sealed partial class World
{
    private const int MindEvery = 10;               // ticks between thoughts
    private const int NearLimit = 48;               // enemies one unit keeps an eye on
    private const int Settle = 4 * Tide.TicksPerSecond; // how long a new place is expected to stay useful
    private const int CalmNerve = 500;

    /// <summary>Whether a unit may use its ability by itself.</summary>
    public readonly bool[] Auto;
    /// <summary>0 to 1000: how bold a unit is right now. Losses near it lower this and victories raise it.</summary>
    public readonly int[] Nerve;
    private readonly int[] _march, _step, _contact, _lastSeen, _fought, _noLock, _attacker, _pending, _landing, _inReach;
    private readonly int[] _character;              // the nerve it returns to: some units are bolder than others
    private readonly bool[] _ownLock;               // the unit locked itself down, so it may unlock itself

    // What the unit that is thinking sees: one entry for each enemy near it.
    private readonly int[] _seen = new int[NearLimit];
    private readonly long[] _prize = new long[NearLimit], _threat = new long[NearLimit];
    private readonly int[] _theirReach = new int[NearLimit], _myReach = new int[NearLimit], _least = new int[NearLimit];
    private readonly int[] _hears = new int[NearLimit]; // for a submarine: from how far each of them would find it
    private bool _dives, _silent;                   // the unit that is thinking can hide under water, and does its best to
    private bool _hacks;                            // it is a hacker
    private int _seenCount, _crusher;                // _crusher: a tank that is about to drive over the infantry that is thinking
    private long _caution;                          // weight of a loss against a gain, in 1/1000
    private bool _gathers;                          // the enemy is stronger than those who are here, and more of its group are coming

    // 16 directions, 1000 long. The second half is the first half turned round, so both teams think alike.
    internal static readonly int[] WayX = [1000, 924, 707, 383, 0, -383, -707, -924, -1000, -924, -707, -383, 0, 383, 707, 924];
    internal static readonly int[] WayY = [0, 383, 707, 924, 1000, 924, 707, 383, 0, -383, -707, -924, -1000, -924, -707, -383];

    /// <summary>Shots that are about to land, so units do not all fire at something that is already lost.</summary>
    private void CountPending()
    {
        CountLanding();
        Array.Clear(_pending, 0, Count);
        for (int i = 0; i < Count; i++)
            if (Alive[i] && Aim[i] >= 0 && _reload[i] <= 12 && !IsCopy(i) && Types.GunFor(Type[i], Body(Aim[i])) != null) _pending[Aim[i]] += Blow(i, Aim[i]) * HitChance(i, Aim[i]) / 100;
    }


    /// <summary>What a unit destroys each second when it fires at an enemy, in brine-fire. Finishing off is worth the most.</summary>
    private long Prize(int i, int enemy)
    {
        if (Blow(i, enemy) == 0) return 0;
        int left = Math.Max(1, Health[enemy] - Math.Max(0, _pending[enemy] - (Aim[i] == enemy ? Blow(i, enemy) : 0)));
        int shots = (left + Blow(i, enemy) - 1) / Blow(i, enemy);
        // Never nothing: a rifle does little to a building, but it does not ignore it.
        return Math.Max(1, (long)(TypeOf(enemy).Cost + CargoCost(enemy)) * HitChance(i, enemy) * Tide.TicksPerSecond / (100 * shots * ReloadOf(i, Types.GunFor(Type[i], Body(enemy))!)));
    }

    private void Mind(int i)
    {
        Nerve[i] += Math.Sign(_character[i] - Nerve[i]) * 4;
        OrderKind order = Order[i];
        if (Stances[i] == Stance.HoldFire && (order == OrderKind.AttackMove || Locked[i])) CarryOn(i);
        bool free = order is OrderKind.None or OrderKind.AttackMove && Stances[i] != Stance.HoldFire;
        bool bursts = TypeOf(i).Ability.Use == AbilityUse.Burst && Auto[i];
        if (!free && !bursts) return;               // it does exactly what it was told
        if (TypeOf(i).Guns.Length == 0 && LureOf(i) is >= 0 and var lure && CharmerOf(lure) != i) return; // a hypnotist who has found somebody looks away for nobody
        if (IsMasked(i) && order == OrderKind.None) return; // whoever plays another man waits where he was told to
        LookAround(i);
        bool contact = _seenCount > 0;
        if (contact)
        {
            if (Tick - _lastSeen[i] > 5 * Tide.TicksPerSecond) _contact[i] = Tick;
            _lastSeen[i] = Tick;
        }
        if (Aim[i] >= 0 || Tick - _lastHit[i] < MindEvery) _fought[i] = Tick;
        if (bursts) ConsiderBurst(i);
        if (!free || TurnsRound(i)) return;
        if (LandsToMend(i) && CareForItself(i) || TypeOf(i).Lifts > 0 && MindLift(i)) return;
        if (TypeOf(i).Brood >= 0) { KeepOff(i); return; }
        if (contact && TypeOf(i).Pops && Lurk(i)) return;
        if (IsAirship(i) && !Locked[i]) { if (!Bombard(i)) CarryOn(i); return; }
        if (TypeOf(i).Rides && order == OrderKind.AttackMove) { CarryOn(i); return; } // it shoots while it rides past
        // An attack that only looks at the enemy is no attack: after a while it goes on, whatever it costs.
        // Who only protects others does not have to shoot, so it may wait.
        if (contact && order == OrderKind.AttackMove && !Locked[i] && !KeepsBack(i) && !_gathers && Tick - Math.Max(_contact[i], _fought[i]) > 8 * Tide.TicksPerSecond) contact = false;
        if (_within[i] != 0 && order == OrderKind.None) return; // a window is the best place there is
        // A hacker at work stays where he is, and that is his post now, unless somebody comes who can hurt him.
        if (_hacks && Aim[i] >= 0 && _step[i] < 0)
        {
            _guard[i] = -1;
            if (!contact || Judge(X[i], Y[i]).Loss == 0) return;
        }
        if (Answer(i)) return;
        if (!contact) { CarryOn(i); return; }
        if (Locked[i] && !_ownLock[i]) return;      // the player wants it here
        if (_crusher >= 0 && Dodge(i, _crusher) || _step[i] >= 0 && _dodged[i] - Tick > 3 * Tide.TicksPerSecond) return;
        ChoosePlace(i);
    }

    /// <summary>Notes every enemy that matters: near enough to fight, or shooting at a friend close by.</summary>
    private void LookAround(int i)
    {
        _seenCount = 0;
        bool careful = Has(i, Wit.Careful);
        _crusher = -1;
        _silent = IsSilent(i);
        _hacks = TypeOf(i).Hacks > 0;
        _dives = TypeOf(i).Dives > 0 && !(Tick < _upUntil[i] && IsDeep(CellOf(i), Tick)); // while its gun works everybody sees it
        int bx = X[i] / BucketSize, by = Y[i] / BucketSize, mine = TypeOf(i).Cost;
        int post = Order[i] != OrderKind.None ? PostOf(i) : _guard[i] >= 0 ? _guard[i] : CellOf(i);
        long reach = RangeOf(i), notice = reach + (Stances[i] == Stance.Aggressive ? 60_000 : 20_000);
        long friends = Strength(i), foes = 0, beside = friends, behind = 0;
        int comrades = 0;                           // friends close by, who will likely do as this one does
        for (int y = Math.Max(0, by - 4); y <= Math.Min(BucketsY - 1, by + 4); y++)
            for (int x = Math.Max(0, bx - 4); x <= Math.Min(BucketsX - 1, bx + 4); x++)
                for (int other = _bucketHead[y * BucketsX + x]; other >= 0; other = _bucketNext[other])
                {
                    if (other == i) continue;
                    long square = DistanceBetween(i, other);
                    if (square > 100_000L * 100_000) continue;
                    if (Team[other] == Team[i]) { if (square < 60_000L * 60_000) friends += Strength(other); if (_host[other] == _host[i] && _host[i] != 0) if (square < 45_000L * 45_000) beside += Strength(other); else behind += Strength(other); if (square < 35_000L * 35_000 && Kind[other] != Mover.Fixed) comrades++; continue; }
                    if (!Shows(i, other)) continue;
                    bool jams = TypeOf(other).Jams > 0 && TypeOf(i).IsDrone;
                    int range = jams ? JamsWithin(other) : ReachOf(other, i);
                    if (Kind[i] == Mover.Foot && !TypeOf(i).Stout && TypeOf(other).Crushes && _moved[other] && square < 22_000L * 22_000 && ComesAt(other, i)) _crusher = other;
                    int victim = Aim[other];
                    bool helps = victim == i || other == _attacker[i] && Tick - _lastHit[i] < 100 || victim >= 0 && DistanceBetween(i, victim) < 30_000L * 30_000;
                    bool matters = square < notice * notice || square < (range + 8000L) * (range + 8000L) || helps && Stances[i] != Stance.HoldGround;
                    if (square < 80_000L * 80_000) foes += Strength(other);
                    if (!matters || _seenCount == NearLimit) continue;
                    int n = _seenCount++;
                    _seen[n] = other;
                    if (_dives) _hears[n] = FindsWithin(other, i, TypeOf(i).Dives * Gloom.Finds / 100, dived: true);
                    _theirReach[n] = Kind[other] == Mover.Land && IsCaught(other) || IsSwimming(other) || IsHacked(other) ? 0 : range; // swamped tanks, swimmers and hacked turrets cannot fire
                    _myReach[n] = Types.GunFor(Type[i], Body(other)) is { } mineGun ? BaseReach(i, mineGun) : 0;
                    _least[n] = Types.GunFor(Type[i], Body(other)) is { Least: > 0 } far && Has(i, Wit.StepsBack) ? far.Least + 1500 : 0;
                    // Something it can never reach from its post is a danger but no target, so it does not hang about for it.
                    _prize[n] = post >= 0 && Beyond(post, X[other], Y[other], ReachOf(i, other) + Leash(i)) ? 0 : Prize(i, other) * (helps ? 5 : 4) / 4;
                    int blow = Blow(other, i), shots = blow == 0 ? 0 : Math.Max(1, (Health[i] + blow - 1) / blow);
                    _threat[n] = blow == 0 ? 0 : mine * (long)Tide.TicksPerSecond * 1000 / (shots * ReloadOf(other, Types.GunFor(Type[other], Body(i))!));
                    if (jams) _threat[n] = mine * 1000L * JammedLoss / 100 * 4; // it would fall, and could do nothing there
                }
        // How soon an enemy would destroy this unit is known. How likely it is to pick this one depends on how many it
        // can choose from. Friends close by think alike, so a unit counts on most of them to come along.
        for (int n = 0; n < _seenCount; n++)
        {
            int enemy = _seen[n], others = Math.Max(0, _inReach[enemy] - (DistanceBetween(i, enemy) < (long)_theirReach[n] * _theirReach[n] ? 1 : 0));
            int share = 1_000_000 / (1000 + Math.Max(others * 1000, careful ? 0 : comrades * 750));
            _threat[n] = _threat[n] * (Aim[enemy] == i ? 400 + share * 6 / 10 : share) / 1_000_000;
        }
        // Against poor odds a loss counts for more, and so it does for a unit that has seen its friends die.
        long odds = 2000 * foes / Math.Max(1, foes + friends);
        _caution = Math.Clamp(700 * odds / 1000, 300, 1500) * (1500 - Nerve[i]) / 1000 * (Stances[i] == Stance.Aggressive ? 65 : 100) / 100;
        _gathers = Order[i] == OrderKind.AttackMove && behind * 10 > beside * 3 && foes * 10 > beside * 7 && Tick - _contact[i] < 20 * Tide.TicksPerSecond && Has(i, Wit.Gathers) && !Hurries(i);
        if (_gathers) _caution = _caution * 3 / 2;
        // Whoever is hurt can be repaired, but only if he comes back.
        if (friends > Strength(i)) _caution += _caution * 2 * (100 - Health[i] / TypeOf(i).Health) / 100;
    }

    /// <summary>What a unit counts for in a fight: its price times the health it has left.</summary>
    private long Strength(int i) => TypeOf(i).Damage == 0 ? 0 : (long)TypeOf(i).Cost * Health[i] / (TypeOf(i).Health * 100);

    /// <summary>The gain and the loss each second at a place. A target just out of range still pulls a little.</summary>
    /// <param name="stretch">Its reach, in percent of what its weapon has without an ability.</param>
    private (long Gain, long Loss, int Target) Judge(long x, long y, long stretch = 100)
    {
        long gain = 0, loss = 0;
        int target = -1;
        bool hides = _dives && IsDeep(Map.CellAt((int)x, (int)y), Tick);
        for (int n = 0; n < _seenCount; n++)
        {
            long dx = X[_seen[n]] - x, dy = Y[_seen[n]] - y;
            int distance = Numbers.Sqrt(dx * dx + dy * dy);
            long far = distance - _myReach[n] * stretch / 100 + 1000, value = distance < _least[n] ? _prize[n] * distance / (4 * _least[n]) : far <= 0 ? _prize[n] : far < 40_000 ? _prize[n] * 2 * (40_000 - far) / 200_000 : 0;
            if (value > gain) { gain = value; target = far <= 0 && distance >= _least[n] ? _seen[n] : -1; }
            // A few metres of doubt: the enemy moves too.
            // But a turret stays where it is, and a hacker works right at the edge of its reach.
            int doubt = _hacks && Kind[_seen[n]] == Mover.Fixed ? 1000 : 6000;
            long inside = _theirReach[n] + doubt - distance;
            if (inside > 0 && _theirReach[n] > 0) loss += _threat[n] * Math.Min(inside, doubt) / doubt;
            if (hides && distance < _hears[n] + 4000) hides = false;
        }
        // Nobody shoots at what he cannot find. But whoever fires a torpedo shows himself for a moment.
        if (hides) loss = loss * (target >= 0 && !_silent ? 50 : 5) / 100;
        if (_silent) gain /= 5; // it cannot fire now, only get away
        return (gain, loss, target);
    }

    private void ChoosePlace(int i)
    {
        Ability ability = TypeOf(i).Ability;
        int here = CellOf(i), speed = SpeedOf(i);
        (long gain, long loss, _) = Judge(X[i], Y[i]);
        long now = gain - loss * _caution / 1000, stay = now + Pull(i, X[i], Y[i]), best = stay;
        int worthIt = Aim[i] >= 0 && Has(i, Wit.Careful) ? 10 : 6; // who has a target and changes his place all the time does not shoot; with 15 and more the dear units of the countries lose too much
        bool holds = Stances[i] is Stance.HoldGround or Stance.HoldFire || Tick < _away[i];
        int place = here;
        if (!holds)
        {
            NoteTheWay(i);
            int post = PostOf(i);
            int turn = (Tick / MindEvery & 1) + (IsTurned(i) ? 8 : 0);
            for (int n = 0; n <= 16; n++)
            {
                // The last one is the place it is already going to, so it does not change its mind for nothing.
                if (n == 16 && _step[i] < 0) break;
                int far = n < 8 ? 10_000 : 22_000, way = IsTurned(i) && Map.Plan.Facing ? (8 - (Tick / MindEvery & 1) - n % 8 * 2) & 15 : (turn + n % 8 * 2) & 15;
                int x = n == 16 ? Map.CentreX(_step[i]) : X[i] + WayX[way] * (far / 1000), y = n == 16 ? Map.CentreY(_step[i]) : Y[i] + WayY[way] * (far / 1000);
                if (post >= 0 && Beyond(post, x, y, Leash(i)) && (n == 16 || Map.Between(post, Map.CellAt(Math.Clamp(x, 0, Map.Width * Map.CellSize - 1), Math.Clamp(y, 0, Map.Height * Map.CellSize - 1))) >= Distance(i, post)))   // who is too far away may always come nearer
                {
                    if (n == 16) continue;
                    far /= 2; // the leash may still allow half the way
                    x = X[i] + WayX[way] * (far / 1000);
                    y = Y[i] + WayY[way] * (far / 1000);
                    if (Beyond(post, x, y, Leash(i))) continue;
                }
                if (x < 2000 || y < 2000 || x >= (Map.Wide - 1) * Map.CellSize || y >= (Map.High - 1) * Map.CellSize) continue;
                int cell = Map.CellAt(x, y);
                if (cell == here) continue;
                int length = n == 16 ? Numbers.Sqrt(Distance(i, cell)) : far, travel = length / speed;
                (long there, long hurt, _) = Judge(x, y);
                // While it drives it keeps firing from about where it is, and is harder to hit.
                long value = ((now + loss * _caution / 8000) * travel + (there - hurt * _caution / 1000) * Settle) / (travel + Settle) + Pull(i, x, y) + (n == 16 ? 8 : 0);
                if (value <= best || !CanStand(i, cell, travel) || !IsClearWay(i, x, y)) continue;
                best = value;
                place = cell;
            }
        }
        if (ability.Holds && ability.Effect != Effect.SetDown && ConsiderLock(i, here, best, loss)) return;
        if (Locked[i] || Tick < _busyUntil[i]) return;
        // Its target is in reach: away from him it goes only to a better place. The goal waits, or it would walk past him without a shot.
        if (place != here && Order[i] == OrderKind.AttackMove && Aim[i] >= 0 && _reload[i] == 0 && !_gathers && Has(i, Wit.Obeys) && Distance(Aim[i], place) > DistanceBetween(i, Aim[i]) && best - Pull(i, Map.CentreX(place), Map.CentreY(place)) <= now + worthIt) place = here;
        if (place == here || best < stay + worthIt + Math.Abs(stay) / 10)
        {
            if (_step[i] >= 0) StopStep(i);
            // Nothing in range and nothing better near it: an attack-move goes on.
            // Who protects others goes no further than he is safe.
            if (Order[i] == OrderKind.AttackMove && Aim[i] < 0) { if ((KeepsBack(i) || _gathers) && WouldSuffer(i)) Wait(i); else CarryOn(i); }
            return;
        }
        if (place == _step[i]) return;
        if (Order[i] == OrderKind.AttackMove && Aim[i] < 0 && !KeepsBack(i) && !_gathers && _march[i] >= 0 && Distance(i, _march[i]) > DistanceTo(_march[i], place)) { CarryOn(i); return; }
        if (Order[i] == OrderKind.None && _guard[i] < 0) _guard[i] = here;
        Step(i, place);
    }

    /// <summary>Whether a unit would come into the reach of an enemy within the next few metres of its way.</summary>
    private bool WouldSuffer(int i)
    {
        (long x, long y) = (X[i], Y[i]);
        if (_march[i] >= 0)
        {
            long dx = Map.CentreX(_march[i]) - x, dy = Map.CentreY(_march[i]) - y, far = Math.Max(1, Numbers.Sqrt(dx * dx + dy * dy)), ahead = Math.Min(far, _hacks ? 2000 : 12_000);
            (x, y) = (x + dx * ahead / far, y + dy * ahead / far);
        }
        return Judge(x, y).Loss > 0;
    }

    /// <summary>Stands still, and goes on with its order later.</summary>
    private void Wait(int i)
    {
        _path[i].Clear();
        _next[i] = 0;
    }

    /// <summary>How far a unit without orders goes from its post.</summary>
    private int Leash(int i) => Tick < _sally[i] ? SallyLeash(i) : Stances[i] == Stance.Aggressive ? 60_000 : 30_000;

    /// <summary>The worth of being nearer to where the unit was sent, or to the place it guards.</summary>
    private long Pull(int i, long x, long y)
    {
        int goal = Order[i] == OrderKind.AttackMove ? _march[i] : _guard[i];
        if (goal < 0) return 0;
        long dx = Map.CentreX(goal) - x, dy = Map.CentreY(goal) - y;
        int distance = Numbers.Sqrt(dx * dx + dy * dy);
        // An attack that hangs back grows more impatient.
        int zeal = Order[i] == OrderKind.AttackMove && (KeepsBack(i) || _gathers) ? 100 : Order[i] == OrderKind.AttackMove ? 400 + Math.Min(1200, (Tick - _contact[i]) * 3) : Stances[i] == Stance.Aggressive ? 300 : 900;
        return -(long)distance * zeal / 1_000_000;
    }

    private bool Beyond(int cell, long x, long y, long limit)
    {
        long dx = Map.CentreX(cell) - x, dy = Map.CentreY(cell) - y;
        return dx * dx + dy * dy > limit * limit;
    }

    public long DistanceTo(int a, int b) => Map.Between(a, b);

    /// <summary>Free, level, and not about to be cut off by the sea.</summary>
    private bool CanStand(int i, int cell, int travel) => Kind[i] == Mover.Air ? !IsTakenInAir(i, Map.CentreX(cell), Map.CentreY(cell)) :
        Map.CanPark(Kind[i], cell) && Map.EverOpen(Kind[i], cell) && (_finder.ReservedUntil[Team[i]][cell] <= Tick || _reservedBy[Team[i]][cell] == i) &&
        !Map.IsClosed(Kind[i], cell, Tick + travel) && !IsTrapFor(i, cell, Tick + travel);

    /// <summary>Whether a unit can go to a place in a straight line, without a cliff or water in the way.</summary>
    private bool IsClearWay(int i, int x, int y)
    {
        if (Kind[i] == Mover.Air) return true;
        int steps = Math.Max(Math.Abs(x - X[i]), Math.Abs(y - Y[i])) / 1500 + 1, last = CellOf(i);
        for (int n = 1; n <= steps; n++)
        {
            int cell = Map.CellAt(X[i] + (x - X[i]) * n / steps, Y[i] + (y - Y[i]) * n / steps);
            if (cell == last) continue;
            if (!Map.CanStep(Kind[i], last, cell) || Map.IsClosed(Kind[i], cell, Tick)) return false;
            last = cell;
        }
        return true;
    }

    private void Step(int i, int place)
    {
        _onSally[i] = false;
        Release(i);
        Reserve(i, place, 10 * Tide.TicksPerSecond);
        _step[i] = _goal[i] = place;
        Request(i);
    }

    private void StopStep(int i)
    {
        _onSally[i] = false;
        _step[i] = _goal[i] = -1;
        StopWaiting(i);
        _path[i].Clear();
        _next[i] = 0;
    }

    /// <summary>With no enemy near: go on with the attack-move, or go back to the place it guards.</summary>
    private void CarryOn(int i)
    {
        if (Locked[i])
        {
            if (_ownLock[i] && Tick - _lastSeen[i] > 5 * Tide.TicksPerSecond) Unlock(i);
            return;
        }
        if (Order[i] == OrderKind.AttackMove)
        {
            if (_later[i] >= 0 || _march[i] < 0 || _queued[i] || _step[i] < 0 && IsMoving(i)) return;
            _step[i] = -1;
            _left[i] = 0;
            if (Near(i, _march[i], 3000)) { Arrive(i); return; }
            _goal[i] = _march[i];
            Request(i);
            return;
        }
        // It was on its way to help, and nobody needs help any more: others were faster, or somebody stands where it wanted to.
        if (Has(i, Wit.HelpsFar) && _onSally[i] && _step[i] >= 0 && Tick >= _sally[i] && Tick - _lastHit[i] >= Recent && Calls(i).Enemy < 0) StopStep(i);
        int post = _guard[i];
        if (post < 0 || IsMoving(i) || _queued[i] || Tick < _sally[i] || Tick - _lastSeen[i] < (Stances[i] == Stance.Aggressive ? 5 : 3) * Tide.TicksPerSecond) return;
        if (_berth[i] != 0 && Near(i, _berthAt[i], HomeWithin)) { _guard[i] = -1; _nudges[i] = 0; if (!Near(i, _berthAt[i], 2000)) Step(i, _berthAt[i]); return; } // back into the row
        if (Near(i, post, 4000)) { _guard[i] = -1; return; }
        if (CanStand(i, post, Numbers.Sqrt(Distance(i, post)) / SpeedOf(i))) Step(i, post);
        else if (Near(i, post, 12_000)) _guard[i] = -1; // somebody else stands there now
        else if (Has(i, Wit.HelpsFar) && FindBeside(i, post, 10) is >= 0 and var beside) Step(i, _guard[i] = beside); // or whoever helped far away would never come home
    }

    /// <summary>
    /// Lock Down gives a tank reach and costs it two seconds each way. It locks when the reach is worth more than the
    /// best place it could drive to, and lets go when that is no longer so. Returns true while it is or gets locked.
    /// </summary>
    private bool ConsiderLock(int i, int here, long best, long loss)
    {
        Ability ability = TypeOf(i).Ability;
        if (Tick < _busyUntil[i] || Tick < AbilityReady[i] || IsCaught(i) || IsSwimming(i)) return Locked[i];
        (long gain, _, int target) = Judge(X[i], Y[i], ability.Range);
        long value = gain * ability.Damage / ability.Reload - loss * ability.Taken / 100 * _caution / 1000 + Pull(i, X[i], Y[i]);
        bool leaving = !Map.NeverCloses(Kind[i], here) && IsTrapFor(i, here, Tick + 6 * Tide.TicksPerSecond);
        if (Locked[i])
        {
            int patience = Order[i] == OrderKind.AttackMove ? 20 : 60;
            if (!leaving && (target >= 0 ? value + 10 >= best - Math.Abs(best) / 4 : Tick - _fought[i] < patience)) return true;
            Unlock(i);
            _noLock[i] = Tick + 10 * Tide.TicksPerSecond;
            return true;
        }
        // A trench gives no reach, only cover, and that is worth it as soon as somebody shoots at a squad that would stay here anyway.
        bool trench = ability.Range == 100 && Order[i] == OrderKind.None && Has(i, Wit.Obeys);
        if (!Auto[i] || leaving || target < 0 || Tick < _noLock[i] || value < best + (trench ? 2 + Math.Abs(best) / 10 : 10 + Math.Abs(best) / 2)) return false;
        if (IsTrapFor(i, here, Tick + 20 * Tide.TicksPerSecond)) return false;
        LockDown(i);
        _ownLock[i] = true;
        return true;
    }

    /// <summary>A burst is used when its seconds save or win enough.</summary>
    private void ConsiderBurst(int i)
    {
        Ability ability = TypeOf(i).Ability;
        if (Tick < AbilityReady[i]) return;
        if (ability.Effect == Effect.Mend) { if (WorthMending(i, ability.Radius) > 250) UseAbility(i); return; }
        if (TypeOf(i).Jams > 0) { if (WouldCatch(i) || Has(i, Wit.Turns) && WouldSpoil(i)) UseAbility(i); return; }
        if (ability.Effect == Effect.Sweep) { if (Suspects(i, ability.Radius) || Has(i, Wit.Turns) && WasHitByNobody(i, ability.Radius)) UseAbility(i); return; }
        if (ability.Effect == Effect.Hide) { if (Aim[i] >= 0 && (HackerOf(Aim[i]) == i || _work[i] > BreakInTicks / 2)) UseAbility(i); return; }
        if (ability.Effect == Effect.Dive) { if (WouldEscape(i)) UseAbility(i); return; }
        if (ability.Effect == Effect.Flare) { if (WantsLight(i)) UseAbility(i); return; }
        if (ability.Effect == Effect.Crate) { if (FightersBeside(i, ability.Radius) >= (Has(i, Wit.Turns) ? 2 : 3)) UseAbility(i); return; }
        // First the smoke, then the tanks: both are up before the first shot, and not when the enemy stands beside them.
        if (_seenCount == 0 && !(ability.Effect is Effect.Decoys or Effect.Storm && Has(i, Wit.Turns) && MeetsSoon(i))) return;
        if (ability.Effect == Effect.FireWall) { if (Stances[i] != Stance.HoldFire && Aim[i] >= 0 && WallPlace(i).Worth >= 1100) UseAbility(i); return; }
        // Copies and a storm are for a fight that others have: there must be some near him, and an enemy who may shoot at them.
        if (ability.Effect == Effect.Decoys) { if (WorthCopying(i, ability.Radius) >= 900) UseAbility(i); return; }
        if (ability.Effect == Effect.Storm) { if (WouldHide(i, ability.Radius)) UseAbility(i); return; }
        if (ability.Effect == Effect.Raise) { if (Stances[i] == Stance.HoldFire && Kind[i] == Mover.Ship) return; if (!IsMoving(i) || WouldSuffer(i) || StopsToFight(i)) UseAbility(i); return; } // somebody comes: it needs a gun beside it
        if (ability.Speed > 100)
        {
            if (!IsMoving(i) || StopsToFight(i)) return;
            int ahead = _path[i][Math.Min(_path[i].Count - 1, _next[i] + 14)].Cell;
            (long gain, long loss, _) = Judge(X[i], Y[i]);
            (long there, long hurt, _) = Judge(Map.CentreX(ahead), Map.CentreY(ahead));
            bool free = Order[i] is OrderKind.None or OrderKind.AttackMove or OrderKind.Attack;
            long saved = (loss - hurt) * 5 / 2, won = free ? (there - gain) * 5 / 2 : 0;
            if (saved > 110 || won > 300) UseAbility(i);
        }
        // More fire: worth it when the target lasts longer than two more volleys, or when there are more of them.
        else if (Aim[i] >= 0 && (_inReach[i] > 1 || Health[Aim[i]] > 2 * Blow(i, Aim[i]))) UseAbility(i);
    }

    /// <summary>Whether a storm would hide an army: enough friends are near, and more of them than enemies, for those are not blind inside of it.</summary>
    private bool WouldHide(int i, int radius)
    {
        long friends = 0, foes = 0;
        for (int other = 0; other < Count; other++)
            if (Alive[other] && Kind[other] is not (Mover.Fixed or Mover.Air) && DistanceBetween(i, other) < Square(radius) && (Team[other] == Team[i] || Shows(i, other))) if (Team[other] == Team[i]) friends += Strength(other); else foes += Strength(other);
        return friends >= 1500 && friends > 2 * foes && !IsVeiled(i);
    }

    /// <summary>Whether a tank drives towards a unit.</summary>
    private bool ComesAt(int tank, int i)
    {
        long dx = X[i] - X[tank], dy = Y[i] - Y[tank], far = Math.Max(1, Numbers.Sqrt(dx * dx + dy * dy));
        return (_wayX[tank] * dx + _wayY[tank] * dy) / far * 1000 > 850L * Math.Max(1, Numbers.Sqrt((long)_wayX[tank] * _wayX[tank] + (long)_wayY[tank] * _wayY[tank]));
    }

    /// <summary>Infantry jumps out of the way of a tank, but not every time: once in five seconds.</summary>
    private bool Dodge(int i, int tank)
    {
        if (Tick < _dodged[i] || Locked[i] || Stances[i] is Stance.HoldGround or Stance.HoldFire) return false;
        // To the side on which it stands already.
        long side = (long)FaceX[tank] * (Y[i] - Y[tank]) - (long)FaceY[tank] * (X[i] - X[tank]);
        int way = side >= 0 ? 1 : -1, x = X[i] - way * FaceY[tank] * 7, y = Y[i] + way * FaceX[tank] * 7;
        if (x < 2000 || y < 2000 || x >= (Map.Width - 1) * Map.CellSize || y >= (Map.Height - 1) * Map.CellSize) return false;
        int place = Map.CellAt(x, y);
        if (!CanStand(i, place, 40) || !IsClearWay(i, x, y)) return false;
        _dodged[i] = Tick + 5 * Tide.TicksPerSecond;
        if (Order[i] == OrderKind.None && _guard[i] < 0) _guard[i] = CellOf(i);
        Step(i, place);
        return true;
    }

    /// <summary>Everyone near a loss feels it, on both sides.</summary>
    private void Shake(int lost)
    {
        for (int i = 0; i < Count; i++)
            if (Alive[i] && i != lost && DistanceBetween(i, lost) < 40_000L * 40_000 && (Views.Count == 0 || Views[Team[i]].Witnessed(lost)))
                Nerve[i] = Math.Clamp(Nerve[i] + (Team[i] == Team[lost] ? -90 : 60), 100, 900);
    }
}
