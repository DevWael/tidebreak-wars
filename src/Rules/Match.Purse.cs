namespace TidebreakWars.Rules;

/// <summary>Who gets the money when it does not reach for all that is ordered.</summary>
internal enum Purse : byte
{
    /// <summary>One thing after the other: what is nearest to ready is finished first, then another building has its turn.</summary>
    Turns,
    /// <summary>As it was before 0.26: everybody takes what is there, so all of it crawls.</summary>
    Everybody,
}

// When money is short, ten things that share it all crawl and nothing comes for minutes. So one of them gets it, the one that has the
// least left to pay, and is ready soon; then it is the turn of the other buildings, so that many cheap squads never keep a tank waiting for ever.
public sealed partial class Match
{
    private const int Short = 60;               // money below which only one goes on: about what a base with work everywhere spends in a second

    /// <summary>The place in the queue of the one job that gets the money now, or -1 while there is enough for all.</summary>
    private int NextToPay(int p)
    {
        PlayerState player = Players[p];
        if (player.Purse == Purse.Everybody || player.Money >= Short || UnlimitedMoney) return -1;
        for (int round = 0; round < 2; round++)
        {
            int best = -1, least = int.MaxValue;
            _busy.Clear();
            for (int n = 0; n < player.Queue.Count; n++)
            {
                Job job = player.Queue[n];
                if (!TakesItsTurn(p, job) || job.Ready || job.Work >= WorkIn(job.Type) || StopOf(p, job) != JobState.Working) continue;
                int left = IsRebuilt(p, job.Type) ? -1 : PriceOf(p, job.Type) - job.Paid; // nothing goes before a new main building
                if (left >= least || left >= 0 && player.Served.Contains(LineOf(job))) continue;
                (best, least) = (n, left);
            }
            if (best >= 0) return best;
            player.Served.Clear(); // everybody has had something
        }
        return -1;
    }

    /// <summary>The line of a building in which a job stands: its main one, or the one beside it.</summary>
    private int LineOf(Job job) => job.Maker * 2 + (IsBeside(job.Type, job.Maker) ? 1 : 0);

    /// <summary>Whether a building works on a job now or on others before it. To be asked for each job of the queue in its order.</summary>
    private bool TakesItsTurn(int p, Job job)
    {
        if (job.Ready && (IsGuest(job.Type, job.Maker) || World.Types[job.Type].OnVent && !HasFreeVent(p))) return false; // it only waits here for its place and is in nobody's way
        (int, bool) line = (job.Maker, IsBeside(job.Type, job.Maker));
        int before = 0;
        foreach ((int, bool) other in _busy) if (other == line) before++;
        if (before >= Players[p].AtOnce) return false;
        _busy.Add(line);
        return true;
    }

    /// <summary>What keeps a building from a job, besides money.</summary>
    private JobState StopOf(int p, Job job)
    {
        if (World.IsStopped(World.SlotOf(job.Maker))) return JobState.Waiting;
        if (job.Work > 0) return JobState.Working;
        UnitType type = World.Types[job.Type];
        if (Missing(p, job.Type) >= 0) return JobState.NeedsBuilding;
        if (type is { IsBuilding: false, Upgrade: null } && World.FreeSlots <= KeptForBuildings) return JobState.MapFull;
        return type.NeedsPad && World.FreePads(p) <= Players[p].Queue.Count(j => j.Work > 0 && World.Types[j.Type].NeedsPad) ? JobState.NoPad : JobState.Working;
    }
}
