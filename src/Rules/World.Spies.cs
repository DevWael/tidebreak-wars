namespace TidebreakWars.Rules;

// Spies. To an enemy a spy looks like a simple soldier of his own, so nobody shoots at him and no computer knows of him: for
// the rules he is hidden (TeamView.FoundWithin). The mask falls when somebody sees through it, at a door, on a wall, by a hit,
// and when he stands around too long. Then everybody sees him for a while.
public sealed partial class World
{
    /// <summary>What it takes to rob a building, how long everybody sees a spy without his mask, and how long new locks hold.</summary>
    public const int BareTicks = 10 * Tide.TicksPerSecond, LockTicks = 120 * Tide.TicksPerSecond;
    /// <summary>From how far a scout sees through a mask, and a turret, in mm.</summary>
    public const int ScoutSeesThrough = 35_000, TurretSeesThrough = 14_000;
    /// <summary>Who stands still this near to an enemy building for this long gives himself away.</summary>
    public const int LoiterReach = 30_000, LoiterTicks = 8 * Tide.TicksPerSecond, LoiterWarns = 3 * Tide.TicksPerSecond;
    /// <summary>So long somebody has to look before he sees through a mask: time to turn round.</summary>
    public const int LookTicks = 3 * Tide.TicksPerSecond / 2;
    /// <summary>Without his mask he runs, in percent of his speed.</summary>
    public const int RunsAway = 150;
    /// <summary>Every so often the mask slips for a moment: that is the hint for whoever looks well.</summary>
    public const int SlipEvery = 6 * Tide.TicksPerSecond, SlipTicks = Tide.TicksPerSecond / 2;
    /// <summary>So long somebody who was in the water leaves wet footsteps.</summary>
    public const int WetTicks = 20 * Tide.TicksPerSecond;

    private bool _hasSpies;                     // most matches have none
    private readonly int[] _bareUntil;          // of a spy: until when everybody sees who he is
    private readonly int[] _loiters;            // of a spy: ticks that he has stood beside an enemy building
    private readonly int[] _looks;              // of a spy: ticks that somebody who sees through masks has looked at him
    private readonly int[] _wetAt;              // of a spy: the tick after the last one in the water
    private readonly int[] _locksUntil;         // of a building: until when nobody can rob it again

    /// <summary>Buildings that were robbed in this step, and by whom, as a slot. The match does what follows.</summary>
    internal readonly List<(int Building, int Spy)> Thefts = [];

    public bool IsSpy(int i) => TypeOf(i).Robs;
    /// <summary>An enemy sees one of his own soldiers in him.</summary>
    public bool IsMasked(int i) => _hasSpies && TypeOf(i).Robs && Tick >= _bareUntil[i];
    /// <summary>How near he is to being found out by somebody who looks at him, or because he stands around, from 0 to 1000.</summary>
    public int LookedAt(int i) => IsMasked(i) ? Math.Clamp(Math.Max(_looks[i] * 1000 / LookTicks, (_loiters[i] - LoiterTicks + LoiterWarns) * 1000 / LoiterWarns), 0, 1000) : 0;
    /// <summary>Ticks until he has his mask on again.</summary>
    public int BareLeft(int i) => Math.Max(0, _bareUntil[i] - Tick);
    /// <summary>His mask slips in this tick: whoever looks at him sees it. Each has a rhythm of his own.</summary>
    public bool Slips(int i) => IsMasked(i) && (Tick + _beat[i]) % SlipEvery < SlipTicks;
    /// <summary>How often his mask has slipped between two ticks.</summary>
    public int SlipsBetween(int i, int from, int to) => (to + _beat[i]) / SlipEvery - (from + _beat[i]) / SlipEvery;
    /// <summary>He was in the water a moment ago, and his feet are wet.</summary>
    public bool IsWet(int i) => _wetAt[i] > 0 && Tick - _wetAt[i] < WetTicks && !IsSwimming(i);
    /// <summary>He swims below the water, where only sonar and who is very near find him.</summary>
    public bool IsSunk(int i) => TypeOf(i).Sinks > 0 && IsSwimming(i);
    private int RobTicksOf(int i) => TypeOf(i).Opens * Tide.TicksPerSecond / 10;
    /// <summary>How far a theft is, from 0 to 1000.</summary>
    public int RobberyOf(int i) => TypeOf(i).Robs && AtDoor(i) ? Math.Min(1000, _work[i] * 1000 / RobTicksOf(i)) : 0;
    /// <summary>Ticks until the new locks of a building are old.</summary>
    public int LocksLeft(int building) => Math.Max(0, _locksUntil[building] - Tick);
    public bool CanBeRobbed(int building) => Tick >= _locksUntil[building] && LootAt(building) != Loot.None && _folds[building] == 0;

    /// <summary>What a building gives in this match. Where money has no end nobody steals it.</summary>
    public Loot LootAt(int building) => Match.LootOf(TypeOf(building)) is var loot && loot == Loot.Money && MoneyIsFree ? Loot.None : loot;
    internal bool MoneyIsFree { get; set; }

    /// <summary>For the match tool: who has hit him last, or -1.</summary>
    internal int AttackerOf(int i) => _attacker[i];

    private bool AtDoor(int i) => Order[i] == OrderKind.Attack && _target[i] >= 0 && Team[_target[i]] != Team[i] && IsAtWork(i, _target[i]);

    /// <summary>Everybody sees him for a while from now on.</summary>
    private void Unmask(int i, int ticks = BareTicks)
    {
        if (IsMasked(i)) Note(EventKind.Unmasked, i, Player[i]);
        _bareUntil[i] = Math.Max(_bareUntil[i], Tick + ticks);
        (_loiters[i], _looks[i]) = (0, 0);
    }

    /// <summary>What a spy does with an order: he goes to the door of an enemy building and works on its lock.</summary>
    private void Rob(int i)
    {
        Aim[i] = -1;
        if (Order[i] == OrderKind.None && HasMore(i)) NextWaypoint(i);
        if (Order[i] != OrderKind.Attack) { _work[i] = 0; return; }
        int target = _target[i];
        if (target < 0 || !Knows(i, target) || !HasWorkAt(i, target) || Shows(i, target) && !CanBeRobbed(target)) { _target[i] = -1; _work[i] = 0; Halt(i); NextWaypoint(i); return; }
        if (!Shows(i, target) || !IsAtWork(i, target) || IsSwimming(i) && !TypeOf(target).OnWater && !Legs[target])
        {
            _work[i] = 0;
            if ((Tick + _beat[i]) % 20 == 0 && !_queued[i] && !IsMoving(i)) Follow(i);
            return;
        }
        if (IsMoving(i)) { _path[i].Clear(); _next[i] = 0; _goal[i] = -1; }
        FaceTowards(i, X[target] - X[i], Y[target] - Y[i]);
        Unmask(i);
        if (Tick - _lastHit[i] < Tide.TicksPerSecond / 2) return; // under fire his hands shake
        if (++_work[i] < RobTicksOf(i)) return;
        _work[i] = 0;
        _locksUntil[target] = Tick + LockTicks;
        Thefts.Add((target, i));
        _target[i] = -1;
        Halt(i);
        NextWaypoint(i);
        if (!TypeOf(i).ComesBack) Destroy(i, EventKind.Used);
    }

    /// <summary>What gives a spy away, once in every tick.</summary>
    private void RunSpies()
    {
        if (!_hasSpies) return;
        for (int i = 0; i < Count; i++)
        {
            if (!Alive[i] || !TypeOf(i).Robs) continue;
            if (IsAboard(i)) { _loiters[i] = 0; continue; }
            if (IsSwimming(i)) _wetAt[i] = Tick + 1;
            if (IsSunk(i)) { _loiters[i] = 0; continue; }
            _loiters[i] = IsMoving(i) || AtDoor(i) || !IsBesideEnemy(i) ? 0 : _loiters[i] + 1;
            _looks[i] = IsSeenThrough(i) ? Math.Min(LookTicks, _looks[i] + 1) : Math.Max(0, _looks[i] - 1);
            if (Tick - _lastHit[i] < 2 || IsOnWall(i) || _loiters[i] >= LoiterTicks || _looks[i] >= LookTicks) Unmask(i);
        }
    }

    private bool IsBesideEnemy(int i)
    {
        for (int b = 0; b < Count; b++) if (Kind[b] == Mover.Fixed && Alive[b] && Team[b] != Team[i] && !TypeOf(b).IsOfPlace && FarFrom(b, X[i], Y[i], LoiterReach) < LoiterReach) return true;
        return false;
    }

    /// <summary>From how far a unit sees through a mask now, in mm.</summary>
    public int SeesThrough(int i) => IsStopped(i) || IsAboard(i) ? 0 : TypeOf(i).Role == Role.Scout ? IsSweeping(i) ? Math.Max(ScoutSeesThrough, TypeOf(i).Ability.Radius) : ScoutSeesThrough
        : Kind[i] == Mover.Fixed && TypeOf(i).Damage > 0 && !TypeOf(i).IsOfPlace && !NoPower[i] ? TurretSeesThrough : 0;

    private bool IsSeenThrough(int i)
    {
        for (int other = 0; other < Count; other++)
        {
            if (!Alive[other] || Team[other] == Team[i] || SeesThrough(other) is not (> 0 and var reach) || DistanceBetween(i, other) >= (long)reach * reach) continue;
            if (Views.Count == 0 || Views[Team[other]].Vision.Sees(X[i], Y[i])) return true;
        }
        return false;
    }

    private void AddSpies(ref Hash hash)
    {
        for (int i = 0; i < Count; i++)
            if ((_bareUntil[i] | _loiters[i] | _looks[i] | _wetAt[i] | _locksUntil[i]) != 0) { hash.Add((long)_bareUntil[i] << 32 | (uint)(_loiters[i] << 8 | _looks[i])); hash.Add((long)_wetAt[i] << 32 | (uint)_locksUntil[i]); }
    }
}
