using TidebreakWars.Rules;
using TidebreakWars.Saves;

namespace TidebreakWars.Together;

/// <summary>Somebody who watches asks for the army of a computer.</summary>
/// <param name="Player">The army.</param>
/// <param name="Yes">Who has agreed already.</param>
public sealed record Asking(int Player, string Name, int[] Yes);

// The part of one computer that only watches a match: it gets the turns and never says anything but a question. docs/evening.md
public sealed partial class Session
{
    /// <summary>I have no army in this match and only watch it.</summary>
    public bool Watches { get; private set; }
    /// <summary>A question that all who play have to answer, or null.</summary>
    public Asking? Asking { get; private set; }
    /// <summary>I have got this army just now, or -1. The game takes it once.</summary>
    public int TakeArmy() => Interlocked.Exchange(ref _army, -1);
    private int _army = -1;

    /// <summary>Who watches asks for the army of a computer. The referee knows whether it can be had.</summary>
    public void Ask(int player) { lock (_door) if (Watches && Stage == Stage.Playing) _up?.Send(new Parcel(Word.Ask).Num(player)); }
    /// <summary>One of those who play says yes or no.</summary>
    public void Answer(bool yes) { lock (_door) if (!Watches && Asking != null) _up?.Send(new Parcel(Word.Answer).Num(Asking.Player).Yes(yes)); }

    /// <summary>The armies that somebody who watches could have: those that a computer leads for good.</summary>
    public IEnumerable<int> FreeArmies => Setup is not { Mission: null } setup || Table?.Running != null ? [] : Enumerable.Range(0, setup.Players.Length - (setup.AgainstOne ? 1 : 0)).Where(p => PersonOf(p) == null && setup.Players[p].Computer != null || PersonOf(p) is { Presence: Presence.Led }).Where(p => BoundTo < 0 || setup.Players[p].Side == BoundTo);

    private void HearWatch(ref Unpacking from)
    {
        bool state = from.Yes(), goesOn = from.Yes();
        int host = from.Num(-1, World.MostPlayers - 1);
        MatchSetup setup = Post.Setup(ref from, true, _drawing);
        Person[] persons = Post.ReadPersons(ref from);
        (int percent, int paused) = (from.Num(50, 1600), from.Num(-1, World.MostPlayers - 1));
        MustBePlain(setup, null);
        if (persons.Any(p => p.Player >= setup.Players.Length)) throw new BadParcelException("Nobody has this number");
        goesOn &= Setup != null && Stage is Stage.Playing or Stage.Loading && Setup.Seed == setup.Seed;
        (Setup, Player, Watches, Persons, Percent, _real, PausedBy, _windowSince, HostNumber, Asking) = (setup, -1, true, persons, percent, percent, paused, -1, host, null);
        if (goesOn)
        {
            _wantsState = _repairs = false;
            if (Stage == Stage.Playing) _up!.Send(new Parcel(Word.Loaded));
            _news.Enqueue(new News(NewsKind.NewHost, host));
        }
        else
        {
            _turns.Clear();
            _mine.Clear();
            _asked.Clear();
            (_first, _done, _ownFrom, _wantsState, _repairs, _holds, _resume, Stage) = (0, 0, 0, state, false, false, -1, Stage.Loading);
            if (!state) _arrival = new Arrival(setup, -1, null, 0, new Chronicle(), false);
        }
        (_lost, _heirSince, _heir) = (-1, -1, -1);
        _tried.Clear();
        Note($"I watch, {(goesOn ? "with a new host" : state ? "with a state" : "from the start")}");
    }

    private void HearAsking(ref Unpacking from)
    {
        int player = from.Num(-1, World.MostPlayers - 1);
        if (player < 0) { Asking = null; return; }
        string name = from.Text(Post.MostName);
        var yes = new int[from.Num(0, World.MostPlayers)];
        for (int n = 0; n < yes.Length; n++) yes[n] = from.Byte();
        Asking = new Asking(player, name, yes);
    }

    // All have said yes, so I stand in the list of those who play.
    private void LookForArmy()
    {
        if (!Watches || Setup == null || Persons.FirstOrDefault(p => p.Key == _me.Print) is not { } own) return;
        (Watches, Player, _ownFrom, _army, _holds, _resume) = (false, own.Player, _first + _turns.Count, own.Player, false, -1); // nothing is held back any more from a change of the host
        Note($"the army {own.Player} is mine");
    }
}
