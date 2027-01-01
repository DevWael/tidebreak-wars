using TidebreakWars.Rules;

namespace TidebreakWars.Together;

// Friends go on with a saved match. It is as if the host had been lost and this computer had taken his place: the match stands here at the tick of the
// save, computers lead the armies of the others, and whoever was in it comes back in the way that there is for everybody who was away. docs/together.md
public sealed partial class Session
{
    private bool _saved;                                            // it comes out of a save: nobody has to hear that there is a new host

    /// <summary>Opens a saved match for those who were in it. It stands still until somebody lets it go on.</summary>
    /// <param name="player">My number in it.</param>
    /// <param name="persons">All who were in it, with the prints of their keys.</param>
    /// <param name="tick">The next tick of the match.</param>
    public static Session GoOn(ICarrier carrier, Passport me, MatchSetup setup, int player, IEnumerable<Person> persons, int tick, Settings? settings = null, Func<long>? clock = null, string version = "", ulong? rules = null)
    {
        var session = new Session(carrier, me, settings, clock) { Version = version, Rules = rules ?? Pack.Rules, _saved = true };
        (session.Setup, session.Player, session.PausedBy, session._first, session._done, session.Stage) = (setup, player, player, tick, tick, Stage.Loading);
        // My own key may be another one than in those days. The save is from this computer, so I am who I was.
        Person[] others = [.. persons.Where(p => p.Player != player && p.Key != me.Print).Select(p => p with { Presence = Presence.Led })];
        // Two who have no name yet are "Player" and "Player 2", and stay it whoever of them opens the save.
        session.Persons = [new Person(player, Referee.Apart(me.Name, [.. others.Select(p => p.Name)]), me.Print, Presence.Loading, 0), .. others];
        session.BecomeHost(session._clock(), false);
        session._referee!.Rests = true;
        session.Look();
        return session;
    }
}
