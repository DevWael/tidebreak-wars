namespace TidebreakWars.Rules;

// Several computers against a team. When each one follows the other, both stay with the same enemy for the whole match, and he has no chance while his friend is
// hardly touched. So Easy and Medium take an enemy each. From Hard on they strike together, but only one of them chooses, and he may choose anew. docs/clever.md.
public sealed partial class Builder
{
    private const int Joins = 450;                  // points for an enemy whom an ally fights
    private const int Parts = -300;                // the same for Easy and Medium, as long as he is not falling

    private const int Moods = 400;                  // points at most: more than the nearer way of a neighbour, and less than an army at its own base and somebody falling together

    /// <summary>What it counts, in points, that an ally fights an enemy already.</summary>
    private int Joining(int ally, int enemy, int own)
    {
        if (!Has(Thought.Shares) || IsPerson(ally) || _match.Setup.Mission != null) return Joins; // a person is helped at any level
        if (_level < BotLevel.Hard) return _world.Tick > 8 * Minute && _power[enemy] * 3 < own ? Joins : Parts;
        return ally < _player ? Joins : 0;
    }

    /// <summary>
    /// How much the one who chooses for a team likes to fight an enemy just now, in points. Without it the nearest one is always the best, and he has the whole team against him from the
    /// beginning to the end. It changes with every second tide. Whoever is falling counts for more than this.
    /// </summary>
    private int Mood(int enemy)
    {
        if (!Has(Thought.Shares) || _level < BotLevel.Hard || _match.Setup.Mission != null) return 0;
        int allies = 0, enemies = 0;
        for (int p = 0; p < _match.Players.Length; p++) if (IsAlly(p)) { if (p < _player || IsPerson(p)) return 0; allies++; } else if (_match.Setup.Players[p].Side == _match.Setup.Players[enemy].Side && !_match.Players[p].Out) enemies++;
        if (allies == 0 || enemies < 2) return 0;
        ulong dice = (_match.Setup.Seed * 0x9E3779B97F4A7C15UL + (ulong)(enemy * 31 + _player * 7 + Map.Clock.TidesBefore(_world.Tick) / 2 * 1009)) * 0xD6E8FEB86659FD93UL;
        dice = (dice ^ dice >> 32) * 0xD6E8FEB86659FD93UL;
        return (int)((dice >> 40) % Moods);
    }
}
