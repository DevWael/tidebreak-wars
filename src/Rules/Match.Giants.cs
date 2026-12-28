namespace TidebreakWars.Rules;

// The giants in a match with bases: each player can raise one, once. It is built in the open at a dock of its own, everybody
// hears when that begins and sees where, and whoever breaks the dock before it is done has saved himself. docs/giants.md.
public sealed partial class Match
{
    private const int DockShows = 26_000;           // mm around a dock at work that everybody sees
    private const int ScrapOfPart = 3, ScrapOfWhole = 6; // percent of its price, for a part that was shot off, and for each of the four heaps of the wreck

    private readonly bool[] _raised = new bool[World.MostPlayers]; // who has had his giant
    private readonly int[] _heard = new int[World.MostPlayers];    // the id of the dock whose giant everybody has heard of, plus 1

    public bool HasGiants => HasBases && Setup.Giants;
    /// <summary>Whether a player has had his giant. There is no second one.</summary>
    public bool HasRaised(int player) => _raised[player];

    /// <summary>Whether everybody has heard that a player builds one.</summary>
    public bool GiantBegun(int player) => _heard[player] != 0;

    /// <summary>How far the giant of a dock is, from 0 to 1000, or -1 when none is built there.</summary>
    public int GiantAt(int dock)
    {
        if (World.TypeOf(dock).Role != Role.GiantDock) return -1;
        int id = World.IdOf(dock);
        foreach (Job job in Players[World.Player[dock]].Queue) if (job.Maker == id && World.Types[job.Type].IsGiant) return Progress(job);
        return -1;
    }

    /// <summary>The dock stands: the work begins by itself.</summary>
    private void BeginGiant(byte player, int dock)
    {
        int giant = Own(player, Role.Giant);
        if (giant < 0 || HasTheOne(player, giant)) return;
        for (int i = 0; i < World.Count; i++)
            if (Owns(player, i) && World.Type[i] == dock) { Players[player].Queue.Add(new Job(giant, World.IdOf(i))); return; }
    }

    private void RunGiants()
    {
        if (!HasGiants && World.Giants.Count == 0 && World.Scrap.Count == 0) return;
        foreach ((int type, int x, int y, bool whole) in World.Scrap)
        {
            if (Wrecks.Count == MostWrecks) Wrecks.RemoveAt(0);
            Wrecks.Add(new Wreck(x, y, World.Types[type].Cost * (whole ? ScrapOfWhole : ScrapOfPart) / 100, World.Tick + WreckCools));
        }
        World.Scrap.Clear();
        if (World.Tick % Tide.TicksPerSecond != 0) return;
        for (int p = 0; p < Players.Length; p++)
            foreach (Job job in Players[p].Queue)
            {
                if (job.Work == 0 || !World.Types[job.Type].IsGiant || World.SlotOf(job.Maker) is not (>= 0 and var dock)) continue;
                if (_heard[p] != job.Maker + 1) { _heard[p] = job.Maker + 1; Tell(EventKind.GiantBegun, p, job.Type, World.X[dock], World.Y[dock]); }
                foreach (TeamView view in World.Views)
                    if (view.Team != World.Team[dock]) view.Light(World.X.Length + 800_000 + p, World.X[dock], World.Y[dock], TeamView.FromAbove, DockShows, World.Tick + Tide.TicksPerSecond + 1);
            }
    }

    /// <summary>The last wave of the night, and every tenth one after it, brings a giant. It walks behind the first part and is the last to come out of the dark.</summary>
    private void CallGiant(Survival waves)
    {
        if (!HasGiants || waves.Coming.Count == 0 || (IsShared ? TrialOf(waves.Wave) != WaveTrial.Giant : waves.Wave < Survival.Goal || waves.Wave % 10 != 0)) return;
        if (Own(Raider, Role.Giant) is not (>= 0 and var giant) || IsForbidden(giant)) return;
        (_, int from, int against, _) = waves.Coming[0];
        if (IsShared) (from, against) = GiantGoesWith(waves);
        waves.Coming.Insert(Math.Min(waves.Coming.Count, 6), (giant, from, against, -1));
    }

    private void AddGiants(ref Hash hash)
    {
        for (int p = 0; p < Players.Length; p++) if (_raised[p] || _heard[p] != 0) hash.Add((long)_heard[p] << 8 | (uint)p << 1 | (_raised[p] ? 1u : 0));
    }
}
