namespace TidebreakWars.Rules;

/// <summary>What the better computers think of besides the rest. Each one can be left out, to measure what it is worth: docs/clever.md.</summary>
[Flags]
internal enum Thought
{
    None = 0,
    /// <summary>It asks what its whole army cannot answer, and not only which unit is good.</summary>
    Answers = 1,
    /// <summary>What it has seen counts for more than what the enemy could have besides.</summary>
    Believes = 4,
    /// <summary>Power comes before everything else: without it all guns are silent.</summary>
    Lights = 2,
    All = -1,
}

// Which computer has which thoughts.
public sealed partial class Builder
{
    /// <summary>For the match tool: the thoughts that a player has. In the game nobody sets it.</summary>
    internal static Func<Match, byte, Thought?>? ThinksOf;

    private readonly Thought _thoughts;

    private static Thought Of(Match match, byte player, BotLevel level) => ThinksOf?.Invoke(match, player) ?? (match.Setup.Mission != null ? Thought.None : level switch
    {
        BotLevel.Hard or BotLevel.Admiral => Thought.All,
        _ => Thought.None,
    });

    /// <summary>For tests.</summary>
    internal Thought Thoughts => _thoughts;
    internal int GapInTheSky => _gap[0];

    private bool Has(Thought thought) => (_thoughts & thought) != 0;

    /// <summary>How much counts of what an enemy could have and nobody has seen, in percent. With 100 Admiral built against everything a little, and against what came too little.</summary>
    private int Imagined => !Has(Thought.Believes) ? 100 : _level == BotLevel.Admiral ? 15 : 40;

    // ---- An answer ----
    // Which unit is good for its money says nothing about what the army lacks: ten good tanks are worth nothing against one airship
    // that none of them can hit. So what its army can hardly answer counts for more when it chooses the next unit.

    private const int Uncovered = 300;              // percent more that an enemy counts for whom nobody can answer
    private readonly int[] _gap = [100, 100, 100];  // for what flies, swims and stands on the ground: how much it counts, in percent

    private static int RealmOf(UnitType type) => type.Mover switch { Mover.Air => 0, Mover.Ship => 1, _ => 2 };

    /// <summary>Compares for each realm what it expects there with what of its own can fight it.</summary>
    private void FindGaps()
    {
        Array.Fill(_gap, 100);
        if (!Has(Thought.Answers)) return;
        Span<long> expects = stackalloc long[3], covers = stackalloc long[3];
        expects.Clear(); covers.Clear();
        foreach (UnitType enemy in _world.Types.All) if (enemy.Damage > 0) expects[RealmOf(enemy)] += _expects[enemy.Index];
        foreach (UnitType own in _world.Types.All)
        {
            if (_have[own.Index] == 0 || own.Damage == 0) continue;
            for (int realm = 0; realm < 3; realm++)
            {
                if (expects[realm] == 0) continue;
                long share = 0;                     // how well it does there, from 0 to 100
                foreach (UnitType enemy in _world.Types.All)
                {
                    if (_expects[enemy.Index] == 0 || enemy.Damage == 0 || RealmOf(enemy) != realm) continue;
                    long gain = Rate(own, enemy);
                    if (gain > 0) share += _expects[enemy.Index] * 100L * gain / (gain + Rate(enemy, own) + 1);
                }
                covers[realm] += _have[own.Index] * (share / expects[realm]) / 50; // half against half is an even fight
            }
        }
        for (int realm = 0; realm < 2; realm++) if (expects[realm] > 0) _gap[realm] = 100 + (int)(Uncovered * Math.Max(0, expects[realm] - covers[realm]) / expects[realm]);
    }

    // ---- Power ----

    /// <summary>Whether a power plant has to be built now, whatever else is going on.</summary>
    private bool NeedsPower => Has(Thought.Lights) && Me.LowPower && Queued(_plant) == 0 && !HasNoPlace(_plant) && _match.WhyNot(_player, _plant) == Lack.None;
}
