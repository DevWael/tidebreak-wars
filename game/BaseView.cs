using TidebreakWars.Rules;

namespace TidebreakWars.Game;

/// <summary>A job of the player as the screen shows it.</summary>
/// <param name="Maker">The slot of the building that makes it.</param>
/// <param name="Share">How much of it is done, from 0 to 1.</param>
public readonly record struct JobView(int Type, int Maker, JobState State, float Share, int TicksLeft);

/// <summary>
/// What the player owns besides units: money, power, the queue, and what can be built now and why not. Filled between two
/// ticks, because the rules may only be asked while they stand still.
/// </summary>
public sealed class BaseView(Match match)
{
    private const int AskEvery = 5; // ticks until every type was asked again

    private readonly Catalogue _types = match.World.Types;
    public int Money { get; private set; }
    /// <summary>Nobody runs out of money in this match.</summary>
    public bool Unlimited => match.UnlimitedMoney;
    public int Income { get; private set; }
    public int PowerMade { get; private set; }
    public int PowerUsed { get; private set; }
    public bool LowPower => PowerUsed > PowerMade;
    /// <summary>What the own plants would make that stand still now: robbed, hacked or stunned.</summary>
    public int PowerGone { get; private set; }
    /// <summary>A defence of the player has no power.</summary>
    public bool DefenceOut { get; private set; }
    /// <summary>Ticks until the power that a spy has cut is back.</summary>
    public int DarkFor { get; private set; }
    public int Supply { get; private set; }
    public IReadOnlyList<JobView> Jobs => _jobs;
    private readonly List<JobView> _jobs = [];
    // For each type: why it cannot be ordered, what is missing, who would make it (a slot) and how long it would take.
    public Lack[] Lack { get; } = new Lack[match.World.Types.Kinds.Count];
    public int[] Missing { get; } = new int[match.World.Types.Kinds.Count];
    public int[] Maker { get; } = new int[match.World.Types.Kinds.Count];
    public int[] Ticks { get; } = new int[match.World.Types.Kinds.Count];
    /// <summary>What each type costs this player.</summary>
    public int[] Price { get; } = [.. match.World.Types.Kinds.Select(t => match.PriceOf(Battle.Player, t.Index))];
    /// <summary>An upgrade that the player has already.</summary>
    public bool Has(int type) => _types[type].Upgrade is { } upgrade && match.World.HasUpgrade(Battle.Player, upgrade);
    // For each own building, by slot.
    public int[] Rally { get; } = new int[Snapshot.Capacity];
    public bool[] Repairing { get; } = new bool[Snapshot.Capacity];
    public bool[] Offline { get; } = new bool[Snapshot.Capacity];
    /// <summary>Ticks until a building that somebody has hacked works again.</summary>
    public int[] Hacked { get; } = new int[Snapshot.Capacity];
    public bool[] NoPower { get; } = new bool[Snapshot.Capacity];
    public bool[] Legs { get; } = new bool[Snapshot.Capacity];
    /// <summary>Of a base building: whether it can fold up now, and if not, why.</summary>
    public Site[] FoldState { get; } = new Site[Snapshot.Capacity];
    private int _asked = -AskEvery, _buildings;
    /// <summary>The command structure of the player's union, and whether he has lost his last one and has to build it anew.</summary>
    public int Command { get; } = match.Own(Battle.Player, Role.Command);
    public bool LacksCommand { get; private set; }
    /// <summary>The base vehicle that a friend has to send, because nothing of his own is left that could build a command structure. Otherwise -1.</summary>
    public int Rescue { get; private set; } = -1;

    /// <summary>What the menu offers on each page, in the order of the table, and the upgrades behind all units: so every unit is on the first leaf.</summary>
    private UnitType[] AllOf(Tab tab) => [.. _types.Kinds.Where(t => t.Tab == tab && t.MadeBy.Length > 0 && match.IsFor(Battle.Player, t.Index)).OrderBy(t => t.Upgrade != null)];

    /// <summary>What a page has. Its upgrades leave it together, when the last one is there: so nothing changes its place before.</summary>
    public int[] Offers(Tab tab) => _offers[(int)tab] ??= Gather(tab);
    private readonly int[]?[] _offers = new int[]?[Enum.GetValues<Tab>().Length]; // until the next tick: six pages ask in every paint of the menu

    private int[] Gather(Tab tab)
    {
        UnitType[] all = AllOf(tab);
        bool done = all.All(t => t.Upgrade == null || Has(t.Index));
        return [.. all.Where(t => t.Upgrade == null || !done).Select(t => t.Index)];
    }

    private const int Steady = 3 * Tide.TicksPerSecond;
    private readonly Dictionary<(int Type, int Maker), int> _broke = []; // when a job had no money the last time

    /// <summary>
    /// While money is short one job gets it, coin by coin, and the others get what is left over now and then. The screen shows neither: the one
    /// works, and says when it is paid for, and the others wait.
    /// </summary>
    private JobView InTurn(PlayerState player, Job job, JobView view)
    {
        if (job.State is not (JobState.NoMoney or JobState.Working)) return view;
        int tick = match.World.Tick;
        if (player.Turn == (job.Type, job.Maker) && player.Income > 0)
            return view with { State = JobState.Working, TicksLeft = Math.Max(view.TicksLeft, (int)((match.PriceOf(Battle.Player, job.Type) - job.Paid) * 60L * Tide.TicksPerSecond / player.Income)) };
        if (job.State == JobState.NoMoney) { _broke[(job.Type, job.Maker)] = tick; return view; }
        return player.Turn != null && _broke.TryGetValue((job.Type, job.Maker), out int since) && tick - since is >= 0 and < Steady ? view with { State = JobState.NoMoney } : view;
    }

    /// <summary>What a type of building makes in this match.</summary>
    public int[] Makes(UnitType type) => [.. match.Offers(Battle.Player, type.Index)];

    // What came in during the last minute and a half. The rules count the last half minute, and there every truck that unloads makes the number three times as large
    // and, half a minute later, small again: nobody knew any more what he earns. Only the eye sees this one: the computers and the rules keep theirs.
    private const int Window = 90;
    private readonly Queue<(int Second, long Earned)> _purse = [];

    private int Calm(PlayerState player, int tick)
    {
        int second = tick / Tide.TicksPerSecond;
        if (_purse.Count > 0 && second < _purse.Last().Second) _purse.Clear(); // a replay went back
        if (_purse.Count == 0) _purse.Enqueue((second - Window, player.Earned - player.Income * (long)Window / 60)); // at the start, and in a loaded match
        if (second > _purse.Last().Second) _purse.Enqueue((second, player.Earned));
        while (_purse.Count > 2 && _purse.ElementAt(1).Second <= second - Window) _purse.Dequeue();
        (int from, long had) = _purse.Peek();
        return (int)Math.Max(0, (player.Earned - had) * 60 / Math.Max(30, second - from) + 5) / 10 * 10;
    }

    public void Read()
    {
        Array.Clear(_offers);
        PlayerState player = match.Players[Battle.Player];
        (Money, Income, PowerMade, PowerUsed, Supply) = (player.Money, Calm(player, match.World.Tick), player.PowerMade, player.PowerUsed, player.Supply);
        World world = match.World;
        _jobs.Clear();
        for (int n = 0; n < player.Queue.Count; n++)
            if (player.Queue[n] is var job) _jobs.Add(InTurn(player, job, new JobView(job.Type, world.SlotOf(job.Maker), job.State, match.Progress(job) / 1000f, job.Ready ? 0 : match.TicksLeft(Battle.Player, n))));
        int buildings = 0, gone = 0;
        DefenceOut = false;
        DarkFor = match.DarkLeft(Battle.Player);
        for (int i = 0; i < world.Count; i++)
        {
            if (!world.Alive[i] || world.Player[i] != Battle.Player || world.Kind[i] != Mover.Fixed) continue;
            if (world.TypeOf(i).Power is > 0 and var makes && (DarkFor > 0 || world.IsStopped(i))) gone += makes;
            buildings = buildings * 31 + world.IdOf(i);
            Hacked[i] = world.HackLeft(i);
            if (world.TypeOf(i).Role == Role.Command) FoldState[i] = match.CheckFoldUp(i);
            (Rally[i], Repairing[i], Offline[i], NoPower[i], Legs[i]) = (world.Rally[i], world.Repairing[i], world.Offline[i], world.NoPower[i], world.Legs[i]);
            DefenceOut |= world.NoPower[i];
        }
        PowerGone = gone;
        // A new or lost building changes at once what can be made. Otherwise a fifth of all types is asked in each tick: together they would hold up a picture.
        bool all = buildings != _buildings || world.Tick < _asked || world.Tick - _asked >= AskEvery;
        if (!all && world.Tick == _asked) return;
        (_asked, _buildings) = (world.Tick, buildings);
        LacksCommand = match.LacksCommand(Battle.Player);
        Rescue = LacksCommand && match.WhyNot(Battle.Player, Command) == Rules.Lack.NoMaker ? match.Own(Battle.Player, Role.BaseVehicle) : -1;
        for (int type = all ? 0 : world.Tick % AskEvery; type < _types.Kinds.Count; type += all ? 1 : AskEvery)
        {
            if (_types[type].MadeBy.Length == 0) { Lack[type] = Rules.Lack.NoMaker; continue; }
            Lack[type] = match.WhyNot(Battle.Player, type);
            // Most types belong to other countries and are on no page: nobody has to go through the whole army for them.
            if (Lack[type] == Rules.Lack.Forbidden) { (Missing[type], Maker[type], Ticks[type]) = (-1, -1, -1); continue; }
            Missing[type] = match.Missing(Battle.Player, type);
            bool made = Lack[type] != Rules.Lack.NoMaker;
            Maker[type] = made && match.MakerFor(Battle.Player, type) is >= 0 and var id ? world.SlotOf(id) : -1;
            Ticks[type] = made ? match.TicksFor(Battle.Player, type) : -1;
        }
    }

    /// <summary>The building that is missing before this can be ordered, or -1.</summary>
    public int Wanted(int type) => Lack[type] switch
    {
        Rules.Lack.NoMaker when Rescue >= 0 && _types[type].MadeBy.Contains(Command) => Rescue,
        Rules.Lack.NoMaker when _types[type].MadeBy.Length > 0 => LacksCommand && _types[type].MadeBy.Contains(Command) ? Command : _types[type].MadeBy.FirstOrDefault(m => match.IsFor(Battle.Player, m), _types[type].MadeBy[0]),
        Rules.Lack.NeedsBuilding => Missing[type],
        _ => -1,
    };

    /// <summary>One short line for a greyed picture, or nothing when it can be ordered.</summary>
    public string Why(int type) => Lack[type] switch
    {
        Rules.Lack.OnlyOne when _types[type].Upgrade != null => "", // the tick says it, or the clock
        Rules.Lack.NoMaker when Rescue >= 0 && _types[type].MadeBy.Contains(Command) => T($"Needs {_types[Rescue].Name}"),
        Rules.Lack.NoMaker when LacksCommand && _types[type].MadeBy.Contains(Command) => T($"Needs {_types[Command].Name}"),
        Rules.Lack.Forbidden => T("Not in this match"),
        Rules.Lack.NoMaker => T($"Needs {_types[_types[type].MadeBy.FirstOrDefault(m => match.IsFor(Battle.Player, m), _types[type].MadeBy[0])].Name}"),
        Rules.Lack.NeedsBuilding => T($"Needs {_types[Missing[type]].Name}"),
        Rules.Lack.QueueFull => T("The queue is full"),
        Rules.Lack.OnlyOne => LacksCommand && type == Command ? T("Already ordered") : T("Only one each"),
        _ => "",
    };
}
