using TidebreakWars.Rules;

namespace TidebreakWars.Saves;

/// <summary>
/// A match that can be saved at any moment between two ticks. Take hold of it with <see cref="Begin"/> before its first
/// tick. A loaded match goes on exactly as the saved one would have, computers included. See docs/saves.md.
/// </summary>
public sealed class MatchState
{
    public Match Match { get; }
    /// <summary>How many orders of the whole match, of players and computers, were given before the state that was loaded. A replay goes on with the next one of <see cref="Match.Log"/>.</summary>
    public int OrdersBefore { get; private set; }
    private readonly Origin _origin;
    private readonly bool _replay;

    private MatchState(Match match, bool replay)
    {
        (Match, _replay) = (match, replay);
        _origin = new Origin(match);
    }

    /// <param name="replay">The match was made with replay: true, so no computer thinks in it.</param>
    public static MatchState Begin(Match match, bool replay = false) => new(match, replay);

    /// <summary>The whole state in bytes, not packed. Nothing may change the match meanwhile; reading it is fine.</summary>
    /// <param name="orders">Without them it is smaller, for a replay that has the orders already.</param>
    /// <exception cref="NotSupportedException">Somebody has added something that cannot be saved. The tests find it first.</exception>
    public byte[] Save(bool orders = true)
    {
        // The head has a pen of its own, because it is read before there is a match with numbers for its objects.
        var pen = new Pen();
        MatchSetup setup = Match.Setup;
        Form<MatchSetup>.The.Write(pen, ref setup);
        pen.Byte(_replay ? (byte)1 : (byte)0);
        pen.Long((long)_origin.Total);
        pen.Long((long)Match.Fingerprint());
        pen.Int(Match.Log.Count);
        var body = new Pen(_origin) { Hollow = orders ? null : Match.Log };
        Match match = Match;
        Form<Match>.The.Write(body, ref match);
        return [.. pen.Written, .. body.Written];
    }

    /// <summary>Makes the match again as it was saved.</summary>
    /// <param name="watch">Nobody thinks in it: it goes on with the orders that somebody gives it from a log.</param>
    /// <param name="types">The table of units, when the match had another one than the game.</param>
    /// <param name="fresh">A match with the same set-up before its first tick, which becomes the loaded one. Making it is most of the work, so who loads often has one ready. It can be used once.</param>
    /// <exception cref="BrokenSaveException">The bytes are not the state of a match of this version.</exception>
    public static MatchState Load(ReadOnlyMemory<byte> bytes, bool watch = false, Catalogue? types = null, MatchState? fresh = null)
    {
        try
        {
            var from = new Reading(bytes);
            MatchSetup setup = null!;
            Form<MatchSetup>.The.Read(from, ref setup);
            if (setup?.Players is not { Length: > 0 } players || players.Contains(null)) throw new BrokenSaveException("Nobody plays in this match");
            bool replay = from.Byte() == 1;
            long total = from.Long(), print = from.Long();
            int orders = from.Int();
            MatchState state = fresh ?? new MatchState(new Match(setup, replay, types), replay);
            state.OrdersBefore = orders;
            if ((long)state._origin.Total != total) throw new BrokenSaveException("A new match with this set-up does not begin as the saved one did");
            Match match = state.Match;
            var rest = new Reading(bytes[^from.Left..], state._origin);
            Form<Match>.The.Read(rest, ref match);
            if (rest.Left != 0) throw new BrokenSaveException($"{rest.Left} bytes are too many");
            if (!ReferenceEquals(match, state.Match)) throw new BrokenSaveException("The match is another one");
            if ((long)match.Fingerprint() != print) throw new BrokenSaveException("The match is not the one that was saved");
            if (watch) state.SendComputersAway();
            return state;
        }
        // Whatever goes wrong with wild numbers is the fault of the file.
        catch (Exception problem) when (problem is not (BrokenSaveException or OutOfMemoryException)) { throw new BrokenSaveException($"{problem.GetType().Name}: {problem.Message}"); }
    }

    private void SendComputersAway()
    {
        Match match = Match;
        Fields.At<Match, List<Bot>>("_bots")(ref match).Clear();
        Fields.At<Match, List<Builder>>("_builders")(ref match).Clear();
        Fields.At<Match, List<MissionPilot>>("_pilots")(ref match).Clear();
        Fields.At<Match, List<PowerMind>>("_minds")(ref match).Clear();
        Fields.At<Match, List<BoonMind>>("_boonMinds")(ref match).Clear();
    }

    /// <summary>The way to the first thing in which two matches are not the same, or null: "World.Health[12] is 100 and 90". It looks at everything, not only at what a fingerprint counts.</summary>
    public static string? Difference(Match one, Match other) => Form<Match>.The.Differs(new Twins(), ref one, ref other) is { } way ? way.TrimStart('.') : null;
}
