namespace TidebreakWars.Rules;

/// <summary>What Medium holds back in its first minutes against a person. Each part can be left out, to measure what it is worth: docs/fair-countries.md.</summary>
[Flags]
internal enum Calm
{
    None = 0,
    /// <summary>Its army stays small.</summary>
    Army = 1,
    /// <summary>It holds fewer vents.</summary>
    Vents = 2,
    /// <summary>It has fewer gold trucks.</summary>
    Trucks = 4,
    /// <summary>It does not hunt gold trucks.</summary>
    Hunts = 8,
    /// <summary>It comes with its first army later.</summary>
    Waits = 16,
    /// <summary>Its raiders stay at home.</summary>
    Raids = 32,
    /// <summary>It leaves the salvage on the sea floor to him: by minute 8 that was a third of all it had earned, and somebody slow had picked up nothing.</summary>
    Salvage = 64,
    All = 127,
}

// Medium against a person. Easy falls to six tanks at minute 7, and Medium stood there with twice the army of somebody slow at minute 8: the largest step of all.
// It knows as much as before and pays the same. Only its first minutes are slower, and it catches up later. Between computers nothing changes, and missions,
// survival and the walking island were weighed with the Medium of before and keep it.
public sealed partial class Builder
{
    internal static int CalmUntil = 12 * Minute;    // from then on it catches up
    internal static int CalmVents = 3, CalmTrucks = 2;
    internal static int CalmArmy = 13;              // strength of its army until then. With 8 somebody slow won 34 of 64, with 11 28, with 13 22, and with 24 more at minute 11 none
    internal static int CalmCatches = 4;            // and what comes on top in each minute after it
    internal static int CalmSteel = 75;             // in percent: what the Soviet side has of that. Its tanks stand a third longer for the same money, and somebody slow with a NATO country won 1 of 31 against them, where a Soviet one won 13 of 33
    internal static int CalmAttack = 10 * Minute;

    private readonly Calm _calm;

    /// <summary>For the match tool: what it holds back. In the game nobody sets it.</summary>
    internal static Func<Match, byte, Calm>? CalmOf;

    internal static bool IsCalm(MatchSetup setup, int player) => setup is { Mission: null, AgainstOne: false } && setup.Players[player] is { Computer: BotLevel.Medium } own && setup.Players.Any(p => p.Computer == null && p.Side != own.Side);

    private bool Holds(Calm part) => (_calm & part) != 0 && _world.Tick < CalmUntil;

    /// <summary>The strength of its army at most. After its slow minutes it does not jump: it grows by more in each minute until nothing holds it any more.</summary>
    private int CalmStrength
    {
        get
        {
            if ((_calm & Calm.Army) == 0) return int.MaxValue;
            return CalmArmy * (_match.Setup.Players[_player].Union == Union.Soviet ? CalmSteel : 100) / 100 + Math.Max(0, _world.Tick - CalmUntil) * CalmCatches / Minute;
        }
    }

    /// <summary>How many extractors it wants at most: one more every two minutes, once its slow minutes are over.</summary>
    private int CalmExtractors(int always) => (_calm & Calm.Vents) == 0 ? always : Math.Min(always, CalmVents + Math.Max(0, _world.Tick - CalmUntil + Minute) / (2 * Minute));
}
