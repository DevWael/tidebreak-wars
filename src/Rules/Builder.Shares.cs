namespace TidebreakWars.Rules;

// Several computers against a team. When each one follows the other, both stay with the same enemy for the whole match, and he has no chance while his friend is
// hardly touched. So Easy and Medium take an enemy each. From Hard on they strike together, but only one of them chooses, and he may choose anew. docs/clever.md.
public sealed partial class Builder
{
    private const int Joins = 450;                  // points for an enemy whom an ally fights
    private const int Leaves = -300;                // the same for Easy and Medium, as long as he is not falling

    /// <summary>What it counts, in points, that an ally fights an enemy already.</summary>
    private int Joining(int ally, int enemy, int own)
    {
        if (!Has(Thought.Shares) || IsPerson(ally) || _match.Setup.Mission != null) return Joins; // a person is helped at any level
        if (_level < BotLevel.Hard) return _world.Tick > 8 * Minute && _power[enemy] * 3 < own ? Joins : Leaves;
        return ally < _player ? Joins : 0;
    }
}
