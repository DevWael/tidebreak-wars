namespace TidebreakWars.Rules;

// Hackers stop enemy buildings from afar. A link takes some seconds to set up, is short, and shows where the hacker is.
// Then the building gets new passwords, so nobody can hold it down for ever. Any hit on the hacker, and a jammer beside the
// building, cut the link.
public sealed partial class World
{
    public const int BreakInTicks = 4 * Tide.TicksPerSecond, HackTicks = 15 * Tide.TicksPerSecond, PasswordTicks = 25 * Tide.TicksPerSecond;

    // Of a building: until when it stands still, whose work that is (an id), and when it can be hacked again.
    private readonly int[] _hackedUntil, _hackedBy, _passwords;
    private bool _hasHackers;

    /// <summary>A hacker of the enemy has stopped a building: it makes, earns, powers and shoots nothing.</summary>
    public bool IsHacked(int i) => Tick < _hackedUntil[i];
    /// <summary>The slot of the hacker who holds a building, or -1.</summary>
    public int HackerOf(int i) => IsHacked(i) ? SlotOf(_hackedBy[i]) : -1;
    /// <summary>Ticks until a hacked building works again, and until one that was hacked can be hacked again. 0: at once.</summary>
    public int HackLeft(int i) => Math.Max(0, _hackedUntil[i] - Tick);
    public int PasswordsLeft(int i) => Math.Max(0, _passwords[i] - Tick);
    /// <summary>A building does nothing: the sea stands around it, somebody has hacked it, a pulse has switched it off, or it unfolds or folds up.</summary>
    public bool IsStopped(int i) => Offline[i] || IsHacked(i) || _stunned[i] || _folds[i] != 0;
    /// <summary>How far a hacker has come with breaking in, from 0 to 1000.</summary>
    public int BreakInOf(int i) => TypeOf(i).Hacks > 0 && Aim[i] >= 0 ? Math.Min(1000, _work[i] * 1000 / BreakInTicks) : 0;
    /// <summary>A friend of the building jams every signal around it.</summary>
    public bool IsSealed(int building) => SpoilsAim(building);
    /// <summary>Whether somebody can break into a building now.</summary>
    public bool CanBeHacked(int building) => Kind[building] == Mover.Fixed && Tick >= _hackedUntil[building] && Tick >= _passwords[building] && !IsSealed(building);

    private bool IsPrey(int i, int target) => TypeOf(i).Hacks > 0 && Team[target] != Team[i] && Kind[target] == Mover.Fixed;
    private bool Reaches(int i, int target) => DistanceTo(target, X[i], Y[i]) <= TypeOf(i).Hacks;
    /// <summary>It has nothing to shoot with, so on an attack-move it goes no further than it is safe.</summary>
    private bool KeepsBack(int i) => TypeOf(i).Guards > 0 || TypeOf(i).Hacks > 0 || TypeOf(i).Helps;
    /// <summary>It walks by itself. A friend that brushes past and pushes it aside does not count.</summary>
    private bool Walks(int i) => IsMoving(i) && !StopsToFight(i);
    /// <summary>How near somebody has to be to see a hacker who covers his tracks.</summary>
    public const int CoverSight = 8000;
    internal bool Covers(int hacker) => Has(hacker, Wit.Obeys);
    internal bool IsCovered(int hacker) => TypeOf(hacker).Ability.Effect == Effect.Hide && IsActive(hacker);

    /// <summary>The work of a hacker: what it was ordered to do, or what is worth most within its reach.</summary>
    private void Hack(int i)
    {
        if (Order[i] == OrderKind.None && HasMore(i)) NextWaypoint(i);
        if (Order[i] == OrderKind.Attack)
        {
            int prey = _target[i];
            if (prey < 0 || !Knows(i, prey) || !IsPrey(i, prey)) { _target[i] = Aim[i] = -1; _work[i] = 0; Halt(i); NextWaypoint(i); return; }
            // With more to do it goes on when the building has new passwords.
            if (_plan[i].Count > 0 && !IsHacked(prey) && PasswordsLeft(prey) > 0) { (_target[i], Aim[i], _work[i]) = (-1, -1, 0); Halt(i); NextWaypoint(i); return; }
            // In the water it cannot work, so it swims on to dry land.
            if (!Shows(i, prey) || !Reaches(i, prey) || IsSwimming(i))
            {
                (Aim[i], _work[i]) = (-1, 0);
                if ((Tick + _beat[i]) % 20 == 0 && !_queued[i] && !IsMoving(i)) Follow(i);
                return;
            }
            if (IsMoving(i)) { _path[i].Clear(); _next[i] = 0; _goal[i] = -1; }
            Aim[i] = prey;
        }
        else
        {
            bool may = Order[i] is OrderKind.None or OrderKind.AttackMove && Stances[i] != Stance.HoldFire && !IsSwimming(i);
            if (Aim[i] >= 0 && (!may || !Shows(i, Aim[i]) || !Reaches(i, Aim[i]) || HackerOf(Aim[i]) != i && !CanBeHacked(Aim[i]))) (Aim[i], _work[i]) = (-1, 0);
            if (may && Aim[i] < 0 && (Tick + _beat[i]) % 20 == 0) Aim[i] = WorthHacking(i);
            if (Aim[i] < 0) return;
        }
        int target = Aim[i];
        FaceTowards(i, X[target] - X[i], Y[target] - Y[i]);
        if (IsHacked(target)) return;
        // Whoever walks or is under fire has to start again, and so has everybody when the passwords are new.
        if (Walks(i) || Tick - _lastHit[i] < 2 || !CanBeHacked(target)) { _work[i] = 0; return; }
        if (_work[i]++ == 0) Note(EventKind.Hacking, target, i);
        if (_work[i] < BreakInTicks) return;
        _work[i] = 0;
        (_hackedBy[target], _hackedUntil[target], _passwords[target]) = (IdOf(i), Tick + HackTicks, Tick + HackTicks + PasswordTicks);
        if (!IsCovered(i) && Views.Count > 0) Views[Team[target]].ShotBy(i);
        Note(EventKind.Hacked, target, i);
    }

    /// <summary>What a hacker with nothing else to do breaks into: weapons of mass destruction first, then turrets, money and power.</summary>
    private int WorthHacking(int i)
    {
        int best = -1;
        long most = 0;
        for (int other = 0; other < Count; other++)
        {
            if (!Alive[other] || !IsPrey(i, other) || !Shows(i, other) || !Reaches(i, other) || !CanBeHacked(other)) continue;
            bool taken = false;
            for (int friend = 0; friend < Count && !taken; friend++) taken = friend != i && Alive[friend] && Team[friend] == Team[i] && TypeOf(friend).Hacks > 0 && Aim[friend] == other;
            long worth = taken ? 0 : TypeOf(other).Cost * HackValue(TypeOf(other)) / 100 * 1000 / (1000 + DistanceTo(other, X[i], Y[i]) / 100);
            if (worth > most) (most, best) = (worth, other);
        }
        return best;
    }

    /// <summary>What it is worth to stop a kind of building for a while, in percent of its price.</summary>
    internal static int HackValue(UnitType type) => type.Role is Role.Silo or Role.NationalWeapon ? 150 : type.Damage > 0 ? 300 : type.Income > 0 ? 200 : type.Power > 0 ? 250 : type.IsCore ? 100 : 60;

    /// <summary>A link ends with the hacker, when somebody hits him or jams the building, or when his time is up. Until then it can be traced.</summary>
    private void HoldLinks()
    {
        if (!_hasHackers) return;
        for (int i = 0; i < Count; i++)
        {
            if (!Alive[i] || Kind[i] != Mover.Fixed) continue;
            if (_hackedUntil[i] == Tick) { Note(EventKind.HackOver, i, -1); continue; }
            if (!IsHacked(i)) continue;
            int hacker = HackerOf(i);
            if (hacker >= 0 && Aim[hacker] == i && !Walks(hacker) && Tick - _lastHit[hacker] >= 2 && Reaches(hacker, i) && !IsSealed(i))
            {
                if (!IsCovered(hacker) && Views.Count > 0 && Tick % WorkEvery == 0) Views[Team[i]].ShotBy(hacker);
                continue;
            }
            // It works again in the next tick.
            (_hackedUntil[i], _passwords[i]) = (Tick + 1, Tick + PasswordTicks);
        }
    }
}
