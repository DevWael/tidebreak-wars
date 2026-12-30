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

    private int _endsUntil, _judged;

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
        for (int p = 0; p < _match.Players.Length; p++) if (IsEnemy(p) && _world.Tick - LookedAt(HomeOf(p)) > KnowsFor) return;
        long own = 0, theirs = 0;
        for (int i = 0; i < _world.Count; i++)
        {
            if (!_world.Alive[i] && _world.Team[i] == _side || _world.TypeOf(i) is not { Damage: > 0 } type || type.IsOfPlace) continue;
            if (_world.Team[i] == _side) { if (!type.IsBuilding) own += type.Cost; continue; }
            if (!View.HasMet(i) || View.SawFall(i)) continue;
            theirs += Faded(type, _world.Tick - View.LastSeen(i).Tick, View.Remembers(i));
        }
        if (IsWon((int)(own / OneStrong), (int)(theirs / OneStrong), IsLast)) _endsUntil = _world.Tick + EndsFor;
    }

    /// <summary>Whether an army is so much stronger than all that is known of the others that nobody turns the match any more.</summary>
    /// <param name="already">It is finishing. Then a little less will do, or it would turn round before the door.</param>
    internal static bool IsWon(int own, int theirs, bool already) => own >= LeastToEnd && own * 2 >= theirs * (already ? 4 : 5);
}
