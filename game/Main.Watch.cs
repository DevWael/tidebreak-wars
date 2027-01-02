using Godot;
using TidebreakWars.Rules;
using TidebreakWars.Saves;
using TidebreakWars.Together;

namespace TidebreakWars.Game;

// Watching a match of friends, and taking over the army of a computer in it. docs/evening.md
public partial class Main
{
    /// <summary>Through whose eyes somebody looks who has just come in to watch.</summary>
    private static int FirstEyes(Session session) => Battle.EyesOf(session)[0];

    private int _wantsEyes = -1;

    private void BeginWatching(Battle battle)
    {
        if (battle.Together is not { } session) return;
        battle.EyesWanted += LookThrough;
        if (session.Watches) battle.LookOn();
    }

    /// <summary>The same match through other eyes. The match itself, its state and its turns stay; only what is drawn of it is made anew.</summary>
    private void LookThrough(int player)
    {
        if (_loading || _battle is not { Together: { } session } old) return;
        // A tick is played just now: in the next picture then.
        _wantsEyes = old.CanHandOn ? -1 : player;
        if (_wantsEyes >= 0) return;
        MatchState state = old.State;
        Chronicle chronicle = old.Chronicle;
        Past past = old.PastUntil(state.Match.World.Tick);
        IReadOnlyDictionary<int, string> persons = Sides.Persons;
        _staysTogether = _jumping = true; // the session and the names stay, and nothing is kept as a replay yet
        try
        {
            EndBattle(keeps: false);
            Battle.Player = (byte)player;
            Sides.Persons = persons;
            Begin(new Battle(state, chronicle: chronicle) { Together = session });
            _battle!.Know(past);
            Enter();
            _battle.LookOn();
            _battle.LookFromWhere(old);
        }
        finally { _staysTogether = _jumping = false; }
    }

    private Session? _offered;

    // Whoever comes into a match that runs chooses his army before he sees anything of it.
    private void OfferArmies(Battle battle, Session session)
    {
        if (_offered == session || !battle.LooksOn || !session.Watches || _screen != null) return;
        _offered = session;
        if (session.Code == null && !session.Open || !session.FreeArmies.Any() && !session.Open || battle.Now.Winner >= 0) return;
        var page = new ArmyChoice(battle, session);
        page.Closed += () => { if (_screen == page) Close(); };
        page.Left += () => { if (_screen == page) LeaveOpen(); };
        Show(page, () => { if (session.Open && !session.MayWatch) LeaveOpen(); else Close(); });
    }

    // He wanted no army, and nobody may only look on here.
    private void LeaveOpen() { ShowHome(); ShowTogether(); }

    /// <summary>In every picture: somebody may have got the army that he has asked for.</summary>
    private void FollowWatching(Session session)
    {
        if (_battle is not { CanHandOn: true } battle) return;
        OfferArmies(battle, session);
        if (_wantsEyes is >= 0 and var eyes) { _wantsEyes = -1; if (battle.LooksOn && battle.Eyes.Contains(eyes)) { LookThrough(eyes); return; } }
        if (session.TakeArmy() is not (>= 0 and var army)) return;
        if (_screen is ArmyChoice) Close();
        if (army != Battle.Player) LookThrough(army);
        Sides.Persons = session.Persons.ToDictionary(p => p.Player, p => p.Name);
        _battle.TakeArmy();
    }
}
