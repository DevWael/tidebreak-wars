namespace TidebreakWars.Rules;

// A match that is decided ends soon. Whoever has two thirds of everything won every one of 51 matches, and then needed 8 minutes
// more, because he waited for the next low water and sent a part of his army. So a computer that has clearly won goes to finish:
// on every road that stays dry, with everybody, and to what keeps the other one alive. docs/middle-game.md.
public sealed partial class Builder
{
    private const int EndsFrom = 10 * Minute;       // before that an army is quickly made anew
    private const int EndsFor = 3 * Minute;         // so long it stays with it when it does not see him any more
    private const int KnowsFor = 4 * Minute;        // so long what it has seen of his base counts
    private const int LeastToEnd = 25;              // strength with which one can end a match at all

    private int _endsUntil, _judged, _ownLand, _theirsLeft; // _ownLand: the strength of its side on land. _theirsLeft: what is known of all enemies

    /// <summary>Whether it has clearly won and goes to finish.</summary>
    private bool IsLast => _world.Tick < _endsUntil;

    /// <summary>For tests and the match tool.</summary>
    internal bool IsEnding => IsLast;

    /// <summary>
    /// Looks at what its side has and at what it has seen of all its enemies. It knows only what everybody at the screen could know: whose base it has not
    /// seen for some minutes may have a new army.
    /// </summary>
    private void SeeEnd()
    {
        if (!_many || !Has(Thought.Ends) || _match.IsSiege || _match.Isle != null || _world.Tick < EndsFrom || _world.Tick < _judged) return;
        _judged = _world.Tick + 5 * Second;
        long own = 0, land = 0, theirs = 0;
        for (int i = 0; i < _world.Count; i++)
        {
            if (!_world.Alive[i] && _world.Team[i] == _side || _world.TypeOf(i) is not { Damage: > 0 } type || type.IsOfPlace) continue;
            if (_world.Team[i] == _side) { if (type.IsBuilding) continue; own += type.Cost; if (_world.Kind[i] != Mover.Ship) land += type.Cost; continue; }
            if (!View.HasMet(i) || View.SawFall(i)) continue;
            theirs += Faded(type, _world.Tick - View.LastSeen(i).Tick, View.Remembers(i));
        }
        (_ownLand, _theirsLeft) = ((int)(land / OneStrong), (int)(theirs / OneStrong));
        if (own < LeastToEnd * OneStrong || own < theirs) { _endsUntil = 0; return; } // it has lost its army over it
        for (int p = 0; p < _match.Players.Length; p++) if (IsEnemy(p) && _world.Tick - LookedAt(HomeOf(p)) > KnowsFor) return;
        if (IsWon((int)(own / OneStrong), _theirsLeft, IsLast)) _endsUntil = _world.Tick + EndsFor;
    }

    /// <summary>
    /// Whether hardly anybody is left who could stop its army. Then nobody gathers and waits for the others before the door: one match stood still for six minutes
    /// like that, with 86,000 against nothing.
    /// </summary>
    private bool Sweeps => IsLast && _ownLand >= 4 * _theirsLeft;

    /// <summary>With how many it storms, once it has clearly won.</summary>
    private int ToStorm() => Math.Clamp(FearedThere() * 11 / 10, LeastToStorm, Enough) is var usual && BreaksIn ? ToBreak(FearedThere(), OnLand(), usual) : usual;
    private const int LeastToStorm = 15;
    private const int StormsAfter = Minute;         // and so long those who are there wait for the others. What falls is there again soon, and he cannot replace what he loses

    /// <summary>Whether an army is so much stronger than all that is known of the others that nobody turns the match any more.</summary>
    /// <param name="already">It is finishing. Then a little less will do, or it would turn round before the door.</param>
    internal static bool IsWon(int own, int theirs, bool already) => own >= LeastToEnd && own * 2 >= theirs * (already ? 4 : 5);
}
