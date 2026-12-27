using TidebreakWars.Rules;

namespace TidebreakWars.Saves;

/// <summary>
/// All that is needed to see a match again: how it was set up and every order of everybody. The orders of the computers are
/// kept and not thought out again: that is quicker, and a replay does not depend on how a computer thinks.
/// </summary>
public sealed class Recording
{
    public MatchSetup Setup = null!;
    public (int Tick, Command Command)[] Orders = [];
    public Chronicle Chronicle = new();
    /// <summary>The last tick, and the fingerprint after it.</summary>
    public int Ticks;
    public ulong Last;

    /// <summary>Only between two ticks. The orders are copied, so the match can go on.</summary>
    public static Recording Of(Match match, Chronicle chronicle) => new()
    {
        Setup = match.Setup, Orders = [.. match.Log], Ticks = match.World.Tick, Last = match.Fingerprint(),
        Chronicle = new Chronicle { Moments = [.. chronicle.Moments], Prints = [.. chronicle.Prints] },
    };

    /// <summary>Whether this is the same match as another one and was played on from its end.</summary>
    public bool GoesOnFrom(Recording older) =>
        older.Ticks <= Ticks && older.Orders.Length <= Orders.Length && Things.Difference(older.Setup, Setup) == null
        && Things.Difference(older.Orders, Orders[..older.Orders.Length]) == null && (older.Orders.Length == Orders.Length || Orders[older.Orders.Length].Tick >= older.Ticks);

    /// <summary>Whether it can be played at all. What an order asks for is looked at by the rules.</summary>
    internal bool MakesSense()
    {
        if (Setup?.Players is not { Length: > 0 and <= World.MostPlayers } players || players.Any(p => p is null) || Ticks < 0 || Orders == null || Chronicle is not { Moments: not null, Prints: not null } || !MapFile.All.Any(m => m.Title == Setup.Map)) return false;
        for (int n = 0, last = 0; n < Orders.Length; last = Orders[n++].Tick)
            if (Orders[n] is not { Command: { Units: not null } command } || Orders[n].Tick < last || Orders[n].Tick > Ticks || command.Player >= players.Length || !Enum.IsDefined(command.Kind)) return false;
        return Chronicle.Moments.All(m => m.Tick >= 0 && m.Tick <= Ticks && Enum.IsDefined(m.Kind) && (uint)m.Player < (uint)players.Length);
    }
}

/// <summary>Gives the orders of a recording to a match in which nobody thinks.</summary>
/// <param name="next">The number of the first order that is not in the match yet: <see cref="MatchState.OrdersBefore"/>.</param>
public sealed class Projector(Recording recording, int next = 0)
{
    public Recording Recording => recording;
    private int _next = next;

    /// <summary>One tick, with all orders of that moment.</summary>
    public void Step(Match match)
    {
        while (_next < recording.Orders.Length && recording.Orders[_next].Tick == match.World.Tick) match.Give(recording.Orders[_next++].Command);
        match.Step();
    }

    /// <summary>The match at its start, and who plays it.</summary>
    public static (MatchState State, Projector Projector) Begin(Recording recording) => (MatchState.Begin(new Match(recording.Setup, replay: true), replay: true), new Projector(recording));
}
