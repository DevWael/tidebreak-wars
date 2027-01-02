namespace TidebreakWars.Rules;

// One key for a whole group, and the wall of fire. docs/abilities.md.
public sealed partial class World
{
    private readonly List<int> _begun = [];
    private int[] _need = [];

    /// <summary>
    /// Who of a group uses his ability at one key. A boost is for everybody. Where the work of one does for all around him only as many
    /// begin as there is work for, and the others stay ready for the next key: ten crews do not weld at the same scratch.
    /// </summary>
    private void UseInTurn(int[] units)
    {
        _begun.Clear();
        if (!Has(units[0], Wit.Turns)) { foreach (int i in units) UseAbility(i); return; }
        foreach (int i in units)
        {
            Ability ability = TypeOf(i).Ability;
            if (Tick < AbilityReady[i] && !ability.Holds) continue;
            bool needed = ability.Effect switch
            {
                Effect.Mend => TakesWork(i, ability),
                Effect.Flare => _begun.Count == 0 || FlarePlace(i) >= 0,
                Effect.Sweep or Effect.Storm or Effect.Crate => !IsDoneBeside(i, ability),
                _ => TypeOf(i).Jams == 0 || !IsDoneBeside(i, ability),
            };
            if (!needed) continue;
            int before = AbilityReady[i];
            UseAbility(i);
            if (AbilityReady[i] != before) _begun.Add(i);
        }
    }

    /// <summary>Somebody of this turn, or of his side a moment ago, does the same so near that a second one would add little.</summary>
    private bool IsDoneBeside(int i, Ability ability)
    {
        int reach = (TypeOf(i).Jams > 0 ? TypeOf(i).Jams : ability.Radius) * 6 / 10;
        foreach (int other in _begun) if (TypeOf(other).Ability.Effect == ability.Effect && DistanceBetween(i, other) < Square(reach)) return true;
        if (ability.Effect == Effect.Crate) return Fields.Any(f => f.Helps && f.Side == Team[i] && Square(X[i] - f.X) + Square(Y[i] - f.Y) < Square(reach));
        for (int other = 0; other < Count; other++)
            if (other != i && Alive[other] && Team[other] == Team[i] && TypeOf(other).Ability == ability && Tick < _boostUntil[other] && DistanceBetween(i, other) < Square(reach)) return true;
        return false;
    }

    /// <summary>Gives a crew its share of what is broken around it, and says whether there was any left for it.</summary>
    private bool TakesWork(int i, Ability ability)
    {
        if (_begun.Count == 0)
        {
            if (_need.Length < Count) _need = new int[Count + 64];
            for (int other = 0; other < Count; other++) _need[other] = Alive[other] ? Math.Max(0, TypeOf(other).Health * 100 - Health[other]) : 0;
        }
        int each = ability.Amount * ability.Lasts / Tide.TicksPerSecond;
        bool found = false;
        for (int other = 0; other < Count; other++)
        {
            if (_need[other] <= 0 || !IsMendable(i, other) || FarFrom(other, X[i], Y[i], ability.Radius) >= ability.Radius) continue;
            _need[other] -= each * 100;
            found = true;
        }
        return found;
    }

    // ---- When a crew asks for it by itself ----

    /// <summary>A ship of its side was just hit near it by somebody whom nobody sees: then somebody is down there, or creeps along the shore.</summary>
    private bool WasHitByNobody(int i, int radius)
    {
        if (Kind[i] != Mover.Ship) return false;
        for (int other = 0; other < Count; other++)
        {
            if (!Alive[other] || Team[other] != Team[i] || Kind[other] is not (Mover.Ship or Mover.Hover) || Tick - _lastHit[other] > 2 * Tide.TicksPerSecond || _attacker[other] is not (>= 0 and var who)) continue;
            if (Alive[who] && Team[who] != Team[i] && TypeOf(who).Dives + TypeOf(who).Stealth > 0 && !Shows(i, who) && DistanceBetween(i, other) < Square(radius * 7 / 10) && !IsSearched(i, X[other], Y[other])) return true;
        }
        return false;
    }

    private const long Soon = 85_000;

    /// <summary>His side sees an armed enemy whom the friends around him will meet in a few seconds.</summary>
    private bool MeetsSoon(int i)
    {
        foreach (int enemy in InSight(Team[i])) if (Alive[enemy] && TypeOf(enemy).Damage > 0 && !IsUp(enemy) && DistanceBetween(i, enemy) < Soon * Soon) return true;
        return false;
    }

    /// <summary>Missiles fly at friends whom a jammer covers only with full power.</summary>
    private bool WouldSpoil(int i)
    {
        long near = TypeOf(i).Jams, far = near * TypeOf(i).Ability.Range / 100;
        int worth = 0;
        foreach (Shot shot in Shots)
        {
            if (shot.Team == Team[i] || shot.Target < 0 || Types.Weapons[shot.Gun].Flight != Flight.Missile || !Alive[shot.Target] || Team[shot.Target] != Team[i]) continue;
            long square = DistanceBetween(i, shot.Target);
            if (square >= near * near && square < far * far && !SpoilsAim(shot.Target)) worth += TypeOf(shot.Target).Cost;
        }
        return worth >= 1000;
    }

    // ---- The wall of fire ----

    private const int RocketEvery = 4;                // ticks between two rockets
    private readonly int[] _wallX, _wallY;          // the middle of the wall that it fires now
    private readonly int[] _wallWayX, _wallWayY;    // and which way it runs, in 1/1000
    private Weapon? _wallRocket;

    /// <summary>Where the wall stands: across the way to whom it aims at, or to where most enemies are, and without any enemy as far ahead as it throws.</summary>
    private (int X, int Y, long Worth) WallPlace(int i)
    {
        Ability ability = TypeOf(i).Ability;
        if (Aim[i] is >= 0 and var aim && Alive[aim] && !IsUp(aim) && DistanceBetween(i, aim) < Square(ability.Reach)) return (X[aim], Y[aim], WorthAt(X[aim], Y[aim]));
        (int x, int y, long most) = (X[i] + FaceX[i] * (ability.Reach / 1400), Y[i] + FaceY[i] * (ability.Reach / 1400), 0);
        foreach (int enemy in InSight(Team[i]))
        {
            if (!Alive[enemy] || IsUp(enemy) || IsFalling(enemy) || DistanceBetween(i, enemy) is var far && (far > Square(ability.Reach) || far < Square(12_000))) continue;
            if (WorthAt(X[enemy], Y[enemy]) is var worth && worth > most) (x, y, most) = (X[enemy], Y[enemy], worth);
        }
        return (x, y, most);

        long WorthAt(int atX, int atY)
        {
            long worth = 0, dx = atX - X[i], dy = atY - Y[i], length = Math.Max(1, Numbers.Sqrt(dx * dx + dy * dy));
            foreach (int enemy in InSight(Team[i]))
            {
                if (!Alive[enemy] || IsUp(enemy) || IsFalling(enemy) || TypeOf(enemy).Damage == 0) continue;
                long ex = X[enemy] - atX, ey = Y[enemy] - atY, along = (ex * dx + ey * dy) / length, across = (ex * dy - ey * dx) / length;
                if (Math.Abs(along) < 7_000 && Math.Abs(across) < ability.Radius + 3_000) worth += TypeOf(enemy).Cost;
            }
            return worth;
        }
    }

    /// <summary>For the screen: the places on which the ability of a unit would work now, each with its radius in mm.</summary>
    public void WorksAt(int i, List<(int X, int Y, int Radius)> places)
    {
        Ability ability = TypeOf(i).Ability;
        switch (ability.Effect)
        {
            case Effect.Flare: if (FlarePlace(i) is >= 0 and var lit) places.Add((X[lit], Y[lit], ability.Radius)); break;
            case Effect.FireWall:
                (int x, int y, _) = WallPlace(i);
                long dx = x - X[i], dy = y - Y[i], length = Math.Max(1, Numbers.Sqrt(dx * dx + dy * dy));
                for (int n = -3; n <= 3; n++) places.Add((InMap((int)(x - dy * n * ability.Radius / 3 / length), Map.Wide), InMap((int)(y + dx * n * ability.Radius / 3 / length), Map.High), EmberReach));
                break;
            case Effect.None when TypeOf(i).Jams > 0: places.Add((X[i], Y[i], TypeOf(i).Jams * ability.Range / 100)); break;
            case Effect.Mend or Effect.Sweep or Effect.Decoys or Effect.Storm or Effect.Crate or Effect.GreatLight: places.Add((X[i], Y[i], ability.Radius)); break;
        }
    }

    /// <summary>Where a wall of its side stands or grows already, the next one makes it longer: to one end, then to the other.</summary>
    private void RaiseWall(int i)
    {
        (int x, int y, _) = WallPlace(i);
        long dx = x - X[i], dy = y - Y[i], length = Math.Max(1, Numbers.Sqrt(dx * dx + dy * dy));
        int wide = 2 * TypeOf(i).Ability.Radius + 3_000;
        (_wallX[i], _wallY[i], _wallWayX[i], _wallWayY[i]) = (x, y, (int)(-dy * 1000 / length), (int)(dx * 1000 / length));
        // It goes on in the line of the first one.
        for (int other = 0; other < Count; other++) if (Stands(other, x, y)) { (x, y, _wallWayX[i], _wallWayY[i]) = (_wallX[other], _wallY[other], _wallWayX[other], _wallWayY[other]); break; }
        for (int n = 1; n < 6 && Walled(_wallX[i], _wallY[i]); n++)
        {
            long off = (n + 1) / 2 * (long)wide * (n % 2 == 1 ? 1 : -1);
            (_wallX[i], _wallY[i]) = (InMap((int)(x + _wallWayX[i] * off / 1000), Map.Wide), InMap((int)(y + _wallWayY[i] * off / 1000), Map.High));
        }

        bool Walled(int atX, int atY) { for (int other = 0; other < Count; other++) if (Stands(other, atX, atY)) return true; return false; }
        bool Stands(int other, int atX, int atY) => other != i && Alive[other] && Team[other] == Team[i] && TypeOf(other).Ability.Effect == Effect.FireWall && _boostUntil[other] > 0 && Tick < _boostUntil[other] + 8 * Tide.TicksPerSecond && Square(_wallX[other] - atX) + Square(_wallY[other] - atY) < Square(wide * 2 / 3);
    }

    /// <summary>One rocket after the other, from the middle to both ends, so that one sees the wall grow.</summary>
    private void RunFireWalls()
    {
        for (int i = 0; i < Count; i++)
        {
            if (!Alive[i] || Tick >= _boostUntil[i] || TypeOf(i).Ability is not { Effect: Effect.FireWall } ability || _stunned[i]) continue;
            int gone = Tick - (_boostUntil[i] - ability.Lasts), number = gone / RocketEvery;
            if (gone % RocketEvery != 0 || number >= ability.Amount) continue;
            Weapon rocket = _wallRocket ??= Array.Find(Types.Weapons, w => w.Id == "wall-rocket")!;
            long off = (number + 1) / 2 * (2L * ability.Radius / (ability.Amount - 1)) * (number % 2 == 0 ? 1 : -1);
            int x = InMap((int)(_wallX[i] + _wallWayX[i] * off / 1000), Map.Wide), y = InMap((int)(_wallY[i] + _wallWayY[i] * off / 1000), Map.High);
            Shots.Add(new Shot(rocket.Index, IdOf(i), Team[i], PowerOf(i), -1, -1, X[i], Y[i], x, y, Tick, Tick + Math.Max(12, rocket.FlightTicks(Numbers.Sqrt((x - (long)X[i]) * (x - (long)X[i]) + (y - (long)Y[i]) * (y - (long)Y[i])))), true));
            if (KeepEvents) Events.Add(new Event(EventKind.GroundShot, i, rocket.Index, x, y));
        }
    }
}
