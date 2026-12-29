namespace TidebreakWars.Rules;

/// <summary>What the better computers think of besides the rest. Each one can be left out, to measure what it is worth: docs/clever.md.</summary>
[Flags]
internal enum Thought
{
    None = 0,
    /// <summary>What it has seen of the enemy counts for more than what the enemy could have besides.</summary>
    Believes = 1,
    All = -1,
}

// Which computer has which thoughts. Many others were tried and brought nothing: docs/clever.md has the list, with the numbers.
public sealed partial class Builder
{
    /// <summary>For the match tool: the thoughts that a player has. In the game nobody sets it.</summary>
    internal static Func<Match, byte, Thought?>? ThinksOf;

    private readonly Thought _thoughts;

    // Missions were weighed without them.
    private static Thought Of(Match match, byte player, BotLevel level) => ThinksOf?.Invoke(match, player) ?? (match.Setup.Mission == null && level >= BotLevel.Hard ? Thought.All : Thought.None);

    /// <summary>For tests.</summary>
    internal Thought Thoughts => _thoughts;

    internal int WorthNow(UnitType unit) { Consider(); return Worth(unit); }

    private bool Has(Thought thought) => (_thoughts & thought) != 0;

    /// <summary>
    /// How much counts of what an enemy could have and nobody has seen, in percent. With 100 it built a little against everything, and too little
    /// against what was there. With 40 it wins less, with 4 about as much. Not 0: then it would be helpless against the first thing it has not seen.
    /// </summary>
    private int Imagined => Has(Thought.Believes) ? 15 : 100;
}
