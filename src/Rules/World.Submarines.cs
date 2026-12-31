namespace TidebreakWars.Rules;

/// <summary>Where a submarine is now. None: it is no submarine.</summary>
public enum Depth : byte { None, Shallow, Up, Under }

// Submarines hide under water that is deep enough, so the tide decides where they can hide. How near somebody has to be to
// find one is in TeamView.FoundWithin; this file says when it is under water, and who hears further than others.
public sealed partial class World
{
    /// <summary>The water that a submarine needs above the seabed to dive, in mm.</summary>
    public const int DiveDepth = 2500;
    /// <summary>How long it takes to dive, once the water is deep enough and its gun is silent.</summary>
    public const int DiveTicks = 3 * Tide.TicksPerSecond;
    private const int GunKeepsUp = 5 * Tide.TicksPerSecond, RisesIn = 3 * Tide.TicksPerSecond / 2;
    private const int StaysDeepFor = 25 * Tide.TicksPerSecond;  // how far ahead it looks for the falling sea
    private const int DeepSearch = 40;                          // cells: how far it goes by itself to stay hidden

    private readonly int[] _upUntil;        // for a submarine: the tick from which it is under water
    private bool _hasDivers;                // most matches have none for a long time

    /// <summary>Whether a place is deep enough for a submarine to hide. Ice holds it fast at the surface.</summary>
    public bool IsDeep(int cell, int tick) => Map.Clock.Level(tick) - Map.Ground[cell] >= DiveDepth && !Map.IsFrozen(cell, tick);

    /// <summary>Whether a place and everything close to it stays deep at every tide. A unit may stop some metres beside the cell it was sent to.</summary>
    internal bool IsAlwaysDeep(int cell) => IsDeepAround(cell, 0);

    /// <summary>The same for one moment.</summary>
    internal bool IsDeepAround(int cell, int tick)
    {
        foreach (int near in (ReadOnlySpan<int>)[0, -2, 2, -2 * Map.Width, 2 * Map.Width]) if (!Map.InGrid(cell + near) || !IsDeep(cell + near, tick)) return false;
        return true;
    }

    /// <summary>Whether a submarine is under water now.</summary>
    public bool IsUnder(int i) => TypeOf(i).Dives > 0 && Tick >= _upUntil[i];

    /// <summary>Its engine stands still: it is only found from half as near, and does not fire.</summary>
    public bool IsSilent(int i) => IsUnder(i) && TypeOf(i).Ability.Effect == Effect.Dive && IsActive(i);

    /// <summary>What the player is told about it.</summary>
    public Depth DepthOf(int i) => TypeOf(i).Dives == 0 ? Depth.None : IsUnder(i) ? Depth.Under : IsDeep(CellOf(i), Tick) ? Depth.Up : Depth.Shallow;

    /// <summary>Whether a unit is searching for hidden enemies with its ability.</summary>
    public bool IsSweeping(int i) => TypeOf(i).Ability.Effect == Effect.Sweep && IsActive(i);

    /// <summary>How far a unit sees now: a drone on a full sweep sees further.</summary>
    internal int EyesOf(int i) => InWeather(i, IsSweeping(i) ? SightOf(i) * TypeOf(i).Ability.Amount / 100 : _within[i] != 0 ? SightOf(i) * WindowSight / 100 : SightOf(i));

    /// <summary>How near one unit has to be to find another that hides, in mm.</summary>
    /// <param name="near">How near everybody has to be: TeamView.FoundWithin.</param>
    /// <param name="dived">What it would be if that one were under water, for a submarine that looks for a place.</param>
    public int FindsWithin(int i, int hidden, int near, bool dived = false)
    {
        bool under = dived || IsUnder(hidden) || IsSunk(hidden);
        int reach = near;
        if (under && !IsStopped(i)) reach = Math.Max(reach, TypeOf(i).Sonar / 100 * TypeOf(hidden).Loud / (IsSilent(hidden) ? 2 : 1));
        // Radar and scouts notice who comes with his engine off.
        if (TypeOf(hidden).Glides > 0 && TypeOf(i).Role is Role.Tech or Role.Scout && !IsStopped(i)) reach = Math.Max(reach, SightOf(i));
        // A ship listens under water, a drone looks everywhere.
        if (IsSweeping(i) && (under || Kind[i] != Mover.Ship || Kind[hidden] is Mover.Ship or Mover.Hover)) reach = Math.Max(reach, IsSilent(hidden) ? TypeOf(i).Ability.Radius / 2 : TypeOf(i).Ability.Radius);
        return reach;
    }

    /// <summary>Too little water lifts a submarine up, whatever it is doing.</summary>
    private void Surface()
    {
        if (!_hasDivers) return;
        for (int i = 0; i < Count; i++) if (Alive[i] && TypeOf(i).Dives > 0 && !IsDeep(CellOf(i), Tick)) _upUntil[i] = Tick + DiveTicks;
    }

    /// <summary>The gun on its deck only works above the water. Returns whether it has to come up first.</summary>
    private bool RisesToFire(int i, Weapon gun)
    {
        if (TypeOf(i).Dives == 0 || gun.Flight == Flight.Torpedo) return false;
        bool under = IsUnder(i);
        _upUntil[i] = Math.Max(_upUntil[i], Tick + GunKeepsUp);
        if (under) _reload[i] = RisesIn;
        return under;
    }

    /// <summary>
    /// Where it can hide it only uses torpedoes by itself. It comes up for its gun when it is ordered to, or on an attack:
    /// whoever lies in wait must not give himself away for a truck on the shore. Once it is found and hit there is nothing to hide.
    /// </summary>
    private bool KeepsHidden(int i, Weapon gun) => gun.Flight != Flight.Torpedo && IsDeep(CellOf(i), Tick) && (Order[i] != OrderKind.AttackMove || IsOnPatrol(i)) && Stances[i] != Stance.Aggressive
        && !(Tick - _lastHit[i] < 5 * Tide.TicksPerSecond && IsSeenByEnemy(i));

    /// <summary>The weapon that a unit fires at a place. A torpedo needs water there.</summary>
    private Weapon GunForPlace(int i, int cell)
    {
        Weapon[] guns = TypeOf(i).Guns;
        return guns.Length > 1 && guns[0].Flight == Flight.Torpedo && Map.IsClosed(Mover.Ship, cell, Tick) ? guns[1] : guns[0];
    }

    /// <summary>
    /// The sea falls, and soon it could not hide here any more: it goes to the nearest place that stays deep. The lookout for
    /// the tide is the same for the crews of players and computers, as that of tanks on the flats.
    /// </summary>
    private void StayDeep(int i)
    {
        if (TypeOf(i).Dives == 0 || Order[i] != OrderKind.None || IsMoving(i) || _queued[i] || Aim[i] >= 0 || Stances[i] == Stance.HoldGround || IsDeep(CellOf(i), Tick + StaysDeepFor)) return;
        // While the sea rises it only has to wait. Not every look: there may be no such place.
        if (Map.Clock.Phase(Tick) == TidePhase.Rising || (Tick + _beat[i]) / 40 % 4 != 0) return;
        if (DeepPlace(i) is >= 0 and var place) { _guard[i] = -1; _berth[i] = 0; Step(i, place); }
    }

    /// <summary>The nearest place not far away where it can hide at every tide, or -1. The harbour of the enemy will do as well.</summary>
    private int DeepPlace(int i)
    {
        int here = !IsTurned(i) ? CellOf(i) : Map.Opposite(CellOf(i)), x = here % Map.Width, y = here / Map.Width, best = -1, nearest = int.MaxValue, region = Map.Region(Mover.Ship, CellOf(i));
        for (int cy = Math.Max(0, y - DeepSearch); cy <= Math.Min(Map.Height - 1, y + DeepSearch); cy += 2)
            for (int cx = Math.Max(0, x - DeepSearch); cx <= Math.Min(Map.Width - 1, x + DeepSearch); cx += 2)
            {
                int far = (cx - x) * (cx - x) + (cy - y) * (cy - y), cell = !IsTurned(i) ? cy * Map.Width + cx : Map.Opposite(cy * Map.Width + cx);
                if (far >= nearest || !IsAlwaysDeep(cell) || Map.Region(Mover.Ship, cell) != region || !CanStand(i, cell, far == 0 ? 0 : Numbers.Sqrt(far) * Map.CellSize / SpeedOf(i))) continue;
                (nearest, best) = (far, cell);
            }
        return best;
    }

    /// <summary>
    /// Whether a side has reason to believe that somebody hides within a distance of a unit: it has met him, does not see him
    /// now, and he cannot have come far since. It asks for nothing that the side does not know.
    /// </summary>
    private bool Suspects(int i, int radius)
    {
        if (Views.Count == 0) return false;
        TeamView view = Views[Team[i]];
        foreach (int other in view.Hiders())
        {
            if (Team[other] == Team[i] || !view.HasMet(other) || view.CanSee(other) || view.SawFall(other) || TypeOf(other).Dives + TypeOf(other).Stealth + StillOf(other) == 0) continue;
            if (Kind[i] == Mover.Ship && Kind[other] is not (Mover.Ship or Mover.Hover)) continue;
            (int x, int y, _, int tick) = view.LastSeen(other);
            int age = Tick - tick;
            if (age > 40 * Tide.TicksPerSecond) continue;
            long dx = X[i] - x, dy = Y[i] - y, reach = radius + Math.Min(15_000, (long)age * TypeOf(other).Speed / 2);
            if (dx * dx + dy * dy < reach * reach && !IsSearched(i, x, y)) return true;
        }
        return false;
    }

    /// <summary>Somebody else of its side sweeps a place already.</summary>
    private bool IsSearched(int i, int x, int y)
    {
        for (int other = 0; other < Count; other++)
        {
            if (other == i || !Alive[other] || Team[other] != Team[i] || !IsSweeping(other)) continue;
            long dx = X[other] - x, dy = Y[other] - y, reach = TypeOf(other).Ability.Radius;
            if (dx * dx + dy * dy < reach * reach) return true;
        }
        return false;
    }

    /// <summary>It is found and they would lose it again if it went silent, and it has nothing better to do: it loads, or it is losing.</summary>
    private bool WouldEscape(int i)
    {
        if (!IsUnder(i) || !IsSeenByEnemy(i)) return false;
        (long gain, long loss, _) = Judge(X[i], Y[i]);
        if (loss == 0 || _reload[i] < 4 * Tide.TicksPerSecond && loss * _caution / 1000 < gain * 3 / 2) return false;
        for (int n = 0; n < _seenCount; n++)
        {
            if (!Beyond(CellOf(i), X[_seen[n]], Y[_seen[n]], FindsWithin(_seen[n], i, TypeOf(i).Dives * Gloom.Finds / 100) / 2 + 3000L)) return false;
        }
        return true;
    }
}
