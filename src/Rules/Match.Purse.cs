namespace TidebreakWars.Rules;

/// <summary>Who gets the money when it does not reach for all that is ordered.</summary>
internal enum Purse : byte
{
    /// <summary>One thing after the other: what earns, then the base, then the army and the defences by turns.</summary>
    Turns,
    /// <summary>As it was for all before 0.27, and is for computers: everybody takes what is there, so all of it crawls.</summary>
    Everybody,
}

// When money is short, ten things that share it all crawl and nothing comes for minutes. So one of them gets it until it is ready: first a new
// main building, then what earns, then the other buildings of the base, because they are what makes the money and the army of later. All else goes by
// turns: the least of what its building has had since money got short and what the thing still costs. So cheap things come first, and many cheap
// squads never keep a tank waiting for ever. (Without the base in front a beginner had fewer extractors and lost his wins on Easy: docs/arrive-together.md.)
public sealed partial class Match
{
    private const int Short = 60;               // money below which only one goes on: about what a base with work everywhere spends in a second

    /// <summary>The place in the queue of the one job that gets the money now, or -1 while there is enough for all.</summary>
    private int NextToPay(int p)
    {
        PlayerState player = Players[p];
        if (player.Purse == Purse.Everybody || player.Money >= Short || UnlimitedMoney) return -1;
        _lines.Clear();
        _busy.Clear();
        int best = -1, least = int.MaxValue, start = int.MaxValue;
        for (int n = 0; n < player.Queue.Count; n++)
        {
            Job job = player.Queue[n];
            if (!TakesItsTurn(p, job) || job.Ready || job.Work >= WorkIn(job.Type) || StopOf(p, job) != JobState.Working) continue;
            _lines.Add((n, LineOf(job)));
        }
        // Who has just begun to ask starts with as much as the one who has had the least, not with a claim to all that the others got before.
        player.Had.RemoveAll(h => !_lines.Exists(l => l.Line == h.Line));
        foreach ((int line, int money) in player.Had) start = Math.Min(start, money);
        if (start == int.MaxValue) start = 0;
        foreach ((int n, int line) in _lines)
        {
            Job job = player.Queue[n];
            int at = player.Had.FindIndex(h => h.Line == line);
            if (at < 0) { at = player.Had.Count; player.Had.Add((line, start)); }
            int turn = IsRebuilt(p, job.Type) ? -2_000_000 : Earns(job.Type) ? PriceOf(p, job.Type) - job.Paid - 1_000_000 : World.Types[job.Type].Tab == Tab.Structures ? PriceOf(p, job.Type) - job.Paid - 500_000 : player.Had[at].Money + PriceOf(p, job.Type) - job.Paid; // a new main building, what brings money, the other buildings of the base, and then all else by turns
            if (turn < least) (best, least) = (n, turn);
        }
        return best;
    }

    private readonly List<(int Job, int Line)> _lines = [];

    private void NoteTurn(PlayerState player, Job job, int paid)
    {
        int line = LineOf(job), at = player.Had.FindIndex(h => h.Line == line);
        if (at >= 0) player.Had[at] = (line, player.Had[at].Money + paid);
    }

    private bool Earns(int type) => World.Types[type] is var made && (made.Income > 0 || made.Role is Role.GoldRefinery or Role.GoldTruck or Role.OilRefinery);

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
