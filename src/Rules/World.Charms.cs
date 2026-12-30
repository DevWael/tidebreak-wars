namespace TidebreakWars.Rules;

// Taking over: somebody leads an enemy unit as long as he lives and stays near. One rule for hypnotists, who need a crew that
// looks at them, and for those who call enemy drones. The unit keeps its id, so it is in the groups of its owner when it comes back.
public sealed partial class World
{
    private const int CharmTicks = 3 * Tide.TicksPerSecond; // of looking, before it obeys
    private const int CharmRest = 10 * Tide.TicksPerSecond; // so long after it is free nobody takes it again
    private const int CharmLeash = 150;                     // percent of the reach, within which it goes on obeying

    private readonly int[] _charmedBy;                      // the id of who leads it, plus 1, or 0
    private readonly byte[] _native;                        // the player it belongs to. Only means something while somebody leads it
    private readonly int[] _charmFrom;                      // the tick from which somebody can take it
    private readonly int[] _lure;                           // of a charmer: the id of the one it leads or works on, plus 1, or 0
    private readonly int[] _lured;                          // and the ticks it has worked on it
    private bool _hasCharmers;

    /// <summary>The unit that leads another one, or -1 when it obeys its own player.</summary>
    public int CharmerOf(int i) => _charmedBy[i] == 0 ? -1 : SlotOf(_charmedBy[i] - 1);
    public bool IsCharmed(int i) => _charmedBy[i] != 0;
    /// <summary>The player to whom a unit belongs, also while somebody else leads it.</summary>
    public int NativeOf(int i) => _charmedBy[i] != 0 ? _native[i] : Player[i];
    /// <summary>Whom a charmer leads or works on, or -1, and how far it has come with it, from 0 to 1000.</summary>
    public int LureOf(int i) => _lure[i] == 0 ? -1 : SlotOf(_lure[i] - 1);
    public int LuredOf(int i) => LureOf(i) is >= 0 and var who && _charmedBy[who] == IdOf(i) + 1 ? 1000 : _lured[i] * 1000 / CharmTicks;

    /// <summary>Ticks until somebody can take it over again.</summary>
    public int CharmRestOf(int i) => Math.Max(0, _charmFrom[i] - Tick);

    /// <summary>Whether one unit could take another over, wherever the two are: it needs a crew, or for those who call drones none. Nobody takes buildings, jets or whoever is loyal.</summary>
    public bool CanBeCharmed(int by, int i) => TypeOf(by).Charms > 0 && IsCharmable(TypeOf(by), TypeOf(i)) && Team[by] != Team[i] && _charmedBy[i] == 0 && Tick >= _charmFrom[i] && _landsAt[i] == 0;

    /// <summary>The same for two types.</summary>
    public static bool IsCharmable(UnitType by, UnitType type) => by.Charms > 0 && !type.IsBuilding && !type.Loyal && (by.Calls ? type.IsDrone : type.Mover != Mover.Air);

    /// <summary>What a hypnotist does in place of fighting: he goes where he was sent, looks at somebody and leads him.</summary>
    private void Entrance(int i)
    {
        if (Order[i] == OrderKind.None && HasMore(i)) NextWaypoint(i);
        int lure = LureOf(i);
        bool leads = lure >= 0 && CharmerOf(lure) == i;
        if (Order[i] == OrderKind.Attack)
        {
            int prey = _target[i];
            if (leads && prey != lure) LetGo(lure);         // he was sent for another one
            if (prey < 0 || !Knows(i, prey) || !CanBeCharmed(i, prey)) { _target[i] = -1; Halt(i); NextWaypoint(i); }
            else if (!Shows(i, prey) || DistanceBetween(i, prey) >= Square(TypeOf(i).Charms) || IsSwimming(i))
            {
                Aim[i] = -1;
                if ((Tick + _beat[i]) % 20 == 0 && !_queued[i]) Follow(i);
                return;
            }
            else if (IsMoving(i)) { _path[i].Clear(); _next[i] = 0; _goal[i] = -1; }
        }
        Aim[i] = lure >= 0 && !leads && Shows(i, lure) ? lure : -1; // he stands still while he works on somebody, and walks when he leads him
    }

    private static long Square(long far) => far * far;

    /// <summary>Goes over all who take others over: they look for somebody, work on him, and hold him or lose him.</summary>
    private void RunCharms()
    {
        if (!_hasCharmers) return;
        for (int i = 0; i < Count; i++)
        {
            if (Alive[i] && _charmedBy[i] != 0 && !IsHeld(i)) LetGo(i);
            if (!Alive[i] || TypeOf(i).Charms == 0) continue;
            int lure = LureOf(i);
            if (lure >= 0 && CharmerOf(lure) == i)
            {
                // Whoever has lost a unit sees who did it, all the time.
                if (Views.Count > 0 && Tick % WorkEvery == 0) Views[SideOf(_native[lure])].Expose(i);
                continue;
            }
            if (!CanCharm(i) || Stances[i] == Stance.HoldFire && Order[i] != OrderKind.Attack || Tick - _lastHit[i] < 2) { (_lure[i], _lured[i]) = (0, 0); continue; }
            if (lure < 0 || !CanBeCharmed(i, lure) || !Shows(i, lure) || DistanceBetween(i, lure) >= Square(TypeOf(i).Charms) * 11 / 10)
            {
                (_lure[i], _lured[i]) = (0, 0);
                if ((Tick + _beat[i]) % WorkEvery != 0 || WorthCharming(i) is not (>= 0 and var next)) continue;
                _lure[i] = IdOf(next) + 1;
                if (TypeOf(i).Guns.Length == 0 && _step[i] >= 0) StopStep(i); // he was only stepping aside
                continue;
            }
            if (TypeOf(i).Guns.Length == 0 && Walks(i)) { _lured[i] = 0; continue; } // he has to stand and look at him
            if (_lured[i] == 0) Note(EventKind.Charming, lure, i);
            if (Views.Count > 0 && Tick % WorkEvery == 0) Views[Team[lure]].Expose(i);
            if (++_lured[i] < CharmTicks) continue;
            _lured[i] = 0;
            if (IsCopy(lure)) { _lure[i] = 0; Fade(lure); continue; } // nobody is in there
            byte native = Player[lure];
            ChangeHands(lure, Player[i]);
            (_charmedBy[lure], _native[lure]) = (IdOf(i) + 1, native);
            if (Views.Count > 0) Views[SideOf(native)].Expose(i);
            if (Order[i] == OrderKind.Attack) { _target[i] = -1; Halt(i); NextWaypoint(i); }
            Note(EventKind.Charmed, lure, i);
        }
    }

    private bool CanCharm(int i) => !_stunned[i] && !IsSwimming(i) && _landsAt[i] == 0 && !IsJammed(i) && Tick >= _blindUntil[i] && !IsCopy(i);

    private bool IsHeld(int i) => CharmerOf(i) is >= 0 and var by && CanCharm(by) && LureOf(by) == i && Team[by] == Team[i] && DistanceBetween(by, i) < Square(TypeOf(by).Charms * (long)CharmLeash / 100);

    /// <summary>The enemy worth most within reach whom no friend works on, or -1. An order comes first.</summary>
    private int WorthCharming(int i)
    {
        long reach = Square(TypeOf(i).Charms), most = 0;
        if (Order[i] == OrderKind.Attack && _target[i] is >= 0 and var wanted && CanBeCharmed(i, wanted)) return Shows(i, wanted) && DistanceBetween(i, wanted) < reach ? wanted : -1;
        int best = -1;
        for (int other = 0; other < Count; other++)
        {
            if (!Alive[other] || Team[other] == Team[i] || !IsCharmable(TypeOf(i), TypeOf(other)) || DistanceBetween(i, other) >= reach || !CanBeCharmed(i, other) || !Shows(i, other)) continue;
            bool taken = false;
            for (int friend = 0; friend < Count && !taken; friend++) taken = friend != i && Alive[friend] && Team[friend] == Team[i] && _lure[friend] == IdOf(other) + 1;
            long worth = taken ? 0 : TypeOf(other).Cost * (20L + Health[other] / TypeOf(other).Health);
            if (worth > most) (most, best) = (worth, other);
        }
        return best;
    }

    /// <summary>A unit obeys its own player again.</summary>
    private void LetGo(int i)
    {
        if (SlotOf(_charmedBy[i] - 1) is >= 0 and var by && _lure[by] == IdOf(i) + 1) (_lure[by], _lured[by]) = (0, 0);
        _charmedBy[i] = 0;
        _charmFrom[i] = Tick + CharmRest;
        if (Player[i] != _native[i]) ChangeHands(i, _native[i]);
        Note(EventKind.Freed, i, -1);
    }

    /// <summary>Ends all that a player leads or has lost to others: he is out, and an ally may take his place.</summary>
    /// <param name="heir">Who gets what is his, or -1.</param>
    internal void EndCharms(int player, int heir = -1)
    {
        if (!_hasCharmers) return;
        for (int i = 0; i < Count; i++)
        {
            if (!Alive[i] || _charmedBy[i] == 0) continue;
            if (_native[i] == player) { if (heir >= 0) _native[i] = (byte)heir; else _charmedBy[i] = 0; } // nobody waits for it any more
            else if (Player[i] == player && heir < 0) LetGo(i);
        }
    }

    /// <summary>A unit goes over to another player for good, as a mission wants it.</summary>
    internal void Join(int i, byte player)
    {
        if (_charmedBy[i] != 0) LetGo(i);
        if (Player[i] != player) ChangeHands(i, player);
    }

    /// <summary>The same for somebody who sits in a transport: he stays inside.</summary>
    internal void Hand(int guest, byte player) => Player[guest] = player;

    /// <summary>A unit changes its player where it stands. Whatever it did, and whatever others did with it as a friend or an enemy, is over.</summary>
    internal void ChangeHands(int i, byte player)
    {
        byte before = Team[i];
        if (LureOf(i) is >= 0 and var led && CharmerOf(led) == i) LetGo(led); // whoever leads somebody loses him
        (_lure[i], _lured[i]) = (0, 0);
        Unlock(i);
        Release(i);
        StopWaiting(i);
        _plan[i].Clear();
        Halt(i);
        EndStanding(i);
        ForgetPlans(i);
        Cares[i] = false;
        _later[i] = _target[i] = _guard[i] = _fireAt[i] = _attacker[i] = Aim[i] = -1;
        if (_queued[i])
        {
            Queue<int> queue = _requests[before];
            for (int n = queue.Count; n > 0; n--) if (queue.Dequeue() is var next && next != i) queue.Enqueue(next);
            _queued[i] = false;
        }
        (Player[i], Team[i]) = (player, _sides[player]);
        for (int other = 0; other < Count; other++)
        {
            if (Aim[other] == i) Aim[other] = -1;
            if (_attacker[other] == i) _attacker[other] = -1;
            if (_ward[other] == IdOf(i) + 1) { EndStanding(other); Halt(other); }
            if (_target[other] == i && Alive[other] && Team[other] == Team[i]) { _target[other] = -1; Halt(other); }
        }
        LeaveBoats(i);
        if (Kind[i] != Mover.Air) Reserve(i, CellOf(i), 60);
        if (Views.Count == 0) return;
        Views[before].Lose(i);
    }
}
