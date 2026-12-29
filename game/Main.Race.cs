using TidebreakWars.Rules;
using TidebreakWars.Together;
using Phase = TidebreakWars.Together.Stage; // the game has a stage of its own

namespace TidebreakWars.Game;

// A sharp battle for all at the same time: everybody plays it alone on his own computer, and the session stays at the table meanwhile.
// So the battle is a normal one, and this file holds the session until the player is back. docs/evening.md
public partial class Main
{
    /// <summary>The table to which the player goes back from his battle, or null.</summary>
    internal Session? Racing { get; private set; }

    /// <summary>Everybody goes into his battle, or this one comes a little later.</summary>
    private void RunRace(Session session)
    {
        Racing = session;
        session.Breathe();
        _keeper?.QueueFree();
        AddChild(_keeper = new HouseKeeper(session));
        LoadMatch(session.Race!.Plan.Setup(BotLevel.Medium));
    }

    private void LookRace()
    {
        if (Racing is not { } session) return;
        session.Look();
        if (_loading) return; // when the world stands
        if (session.Stage is Phase.Loading or Phase.Playing)
        {
            // The race was over while his battle was built, and the next match has begun already.
            Racing = null;
            EndBattle(keeps: false);
            RunTogether(session);
        }
        else if (session.Stage != Phase.Table)
        {
            Refusal why = session.Refusal;
            LeaveRace();
            ShowHome();
            ShowTogether(why);
        }
        else if (!session.Races) BackFromRace(); // the clock is over, or everybody is done
        else if (_battle != null) session.BeInRace(RacerState.Plays);
    }

    /// <returns>Whether there was a table to go back to.</returns>
    private bool BackFromRace()
    {
        if (Racing is not { } session) return false;
        session.BeInRace(RacerState.Sits);
        Racing = null; // it belongs to the table again
        EndBattle(keeps: _battle is { Now.Winner: >= 0 });
        ShowTable(session);
        return true;
    }

    private void LeaveRace()
    {
        Racing?.Dispose();
        Racing = null;
    }

    /// <summary>A battle of the race is over: it counts at once, and one key begins it anew.</summary>
    private bool ShowRaceResult(Battle battle)
    {
        if (Racing is not { } session || battle.Race != session) return false;
        Campaign.Keep(battle);
        if (battle.Now.Winner == battle.Side) session.Try(System.Numerics.BitOperations.PopCount((uint)battle.Match.Stars), battle.Now.Tick / Tide.TicksPerSecond);
        var result = new ResultScreen(battle, [], []);
        result.Again += Retry;
        result.Home += () => BackFromRace();
        Show(result);
        return true;
    }
}
