namespace TidebreakWars.Rules;

/// <summary>How somebody comes: on the ground (hovercraft too), with ships, or through the air.</summary>
public enum Way : byte { None, Land, Sea, Air }

/// <summary>What a rival can expect of a player: it is always the same four things, so that a player understands it.</summary>
public enum Habit : byte { Air, Sea, Rush, Walls }

/// <summary>
/// One match against a player as the computer that lost or won it has seen it. Nothing stands here that its side did not see: see Builder.Memory.cs.
/// All sums are in money, all times in seconds.
/// </summary>
/// <param name="First">When the first real attack reached one of its buildings, or 0 for never.</param>
/// <param name="By">What that attack came with, for the most part.</param>
/// <param name="Land">What came to its buildings on the ground in the whole match. So too Sea and Air. A unit counts once.</param>
/// <param name="Met">All armed units of the player that it has met.</param>
/// <param name="Flew">Those of them that fly. So too Sailed.</param>
/// <param name="Walls">The guns and walls of the player that it has met.</param>
/// <param name="Second">When it saw a second base of the player for the first time, or 0 for never.</param>
/// <param name="Last">What came to its buildings most in the last minutes. When it lost, that is what beat it.</param>
/// <param name="Own">With what it came to the buildings of the player most. When it won, that is what beat him.</param>
/// <param name="Length">How long the match was.</param>
public sealed record Meeting(int First = 0, Way By = Way.None, int Land = 0, int Sea = 0, int Air = 0, int Met = 0, int Flew = 0, int Sailed = 0, int Walls = 0, int Second = 0, Way Last = Way.None, Way Own = Way.None, int Length = 0)
{
    /// <summary>A match in which hardly anything was seen teaches nothing.</summary>
    public const int Little = 2500;

    public bool Teaches => Met + Walls >= Little;

    /// <summary>How clearly a habit showed in this match, from 0 to 100.</summary>
    public int Shows(Habit habit)
    {
        if (!Teaches) return 0;
        long came = (long)Land + Sea + Air;
        return habit switch
        {
            // What came to the door counts for more than what was only seen somewhere.
            Habit.Air => Part(Air * 2L + Flew, came * 2 + Met, 20, 50),
            Habit.Sea => Part(Sea * 2L + Sailed, came * 2 + Met, 15, 45),
            Habit.Rush => First == 0 || By != Way.Land ? 0 : Math.Clamp((Late - First) * 100 / (Late - Early), 0, 100),
            _ => First is > 0 and < Late ? 0 : Part(Walls, (long)Walls + Met, 25, 55),
        };

        static int Part(long part, long all, int from, int to) => all <= 0 ? 0 : (int)Math.Clamp((part * 100 / all - from) * 100 / (to - from), 0, 100);
    }

    private const int Early = 210, Late = 390;      // seconds: from when on a first attack is no rush any more, and before when it certainly is one

    public bool MakesSense => First >= 0 && Land >= 0 && Sea >= 0 && Air >= 0 && Met >= 0 && Flew >= 0 && Sailed >= 0 && Walls >= 0 && Second >= 0 && Length >= 0 && By <= Way.Air && Last <= Way.Air && Own <= Way.Air;
}

/// <summary>
/// What a rival brings along from earlier matches against a player. It is a part of the set-up, so a replay, a save and a film have it, and it is
/// worked out once, before the match. Null, or nothing but zeros, is a match as if they had never met.
/// </summary>
/// <param name="About">The player it is about, by his place in the set-up.</param>
/// <param name="Air">How sure it is that he comes through the air, from 0 to 100. So too Sea, Rush and Walls.</param>
public sealed record Recall(int About, int Air = 0, int Sea = 0, int Rush = 0, int Walls = 0)
{
    /// <summary>So many matches a rival looks back.</summary>
    public const int Back = 3;
    /// <summary>Below this it is no habit, and nothing is said or done.</summary>
    public const int Least = 25;

    public int Of(Habit habit) => habit switch { Habit.Air => Air, Habit.Sea => Sea, Habit.Rush => Rush, _ => Walls };

    /// <summary>What it is surest of, or null when it expects nothing in particular.</summary>
    public Habit? Main => Enum.GetValues<Habit>().MaxBy(Of) is var most && Of(most) >= Least ? most : null;

    /// <summary>
    /// The newest match counts half, the one before a third, the third a sixth. After one match nobody is certain. And whoever wins gets careless:
    /// after each win in a row he prepares less, after a defeat again with all he has. So neither side runs away over many matches.
    /// </summary>
    /// <param name="newest">The last matches, the newest first, and whether the rival won.</param>
    public static Recall? From(int about, IReadOnlyList<(Meeting Seen, bool Won)> newest)
    {
        (Meeting Seen, bool Won)[] known = [.. newest.Where(m => m.Seen.Teaches).Take(Back)];
        if (known.Length == 0) return null;
        int[] weights = [3, 2, 1];
        int sure = known.Length switch { 1 => 70, 2 => 85, _ => 100 }, all = weights.Take(known.Length).Sum(), row = newest.TakeWhile(m => m.Won).Count();
        int care = row switch { 0 => 100, 1 => 80, 2 => 60, _ => 40 };
        int Sure(Habit habit) => known.Select((m, n) => m.Seen.Shows(habit) * weights[n]).Sum() / all * sure / 100 * care / 100 is var s && s >= Least ? s : 0;
        var memory = new Recall(about, Sure(Habit.Air), Sure(Habit.Sea), Sure(Habit.Rush), Sure(Habit.Walls));
        return memory.Main == null ? null : memory;
    }

    /// <summary>Whether this kind of match has a memory at all: one person against computers with bases. Not together with others, not in missions, sharp battles, survival, the challenge of the day and the conquest.</summary>
    public static bool IsFor(MatchSetup setup) => setup is { Mode: MatchMode.Bases, Survival: false, Mission: null, Day: 0, War: 0 } && setup.Players.Count(p => p.Computer == null) == 1;
}
