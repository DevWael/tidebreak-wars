namespace TidebreakWars.Rules;

/// <summary>Where a mission stands. Its text is in <see cref="MissionPlan"/>; here is only what changes.</summary>
public sealed class Mission
{
    /// <summary>For each event: the tick in which it happened last, or -1, how often it did, and since when all that it waits for is so.</summary>
    public readonly int[] Happened, Times, Since;
    /// <summary>The goal now, as a number in the plan, or -1, and the tick in which it was given.</summary>
    public int Goal { get; internal set; } = -1;
    public int GoalSince { get; internal set; }
    /// <summary>In a mission for two: the goal of the second person. In every other one it stays -1.</summary>
    public int Second { get; internal set; } = -1;
    public int SecondSince { get; internal set; }
    public readonly bool[] Done;
    /// <summary>The fight is over and only the last words are missing.</summary>
    public bool Peace { get; internal set; }
    /// <summary>The event whose words say why it is lost, or -1: he had nobody left.</summary>
    public int LostBy { get; internal set; } = -1;
    /// <summary>The light of a giant that sleeps is out.</summary>
    public bool Dark { get; internal set; }
    /// <summary>Shots that were heard since the last window, and how many windows are lit where somebody sleeps.</summary>
    public int Noise { get; internal set; }
    public int Windows { get; internal set; }
    /// <summary>What the player had to pay so far.</summary>
    public int Paid { get; internal set; }
    internal readonly List<MissionUnit> Units = [];
    /// <summary>For each thing of the plan the tick in which it was opened, or -1, and the last one that was.</summary>
    internal readonly int[] Opened;
    internal int LastOpened = -1;
    /// <summary>How many have come with each name.</summary>
    internal readonly int[] Came;

    internal Mission(MissionPlan plan)
    {
        (Happened, Times, Since, Done) = (new int[plan.Events.Length], new int[plan.Events.Length], new int[plan.Events.Length], new bool[plan.Goals.Length]);
        Opened = new int[plan.Things?.Length ?? 0];
        Came = new int[Match.TagsOf(plan).Length];
        Array.Fill(Opened, -1);
        Array.Fill(Happened, -1);
        Array.Fill(Since, -1);
    }
}

/// <summary>Somebody whom the mission has sent, and what it wants of him.</summary>
/// <param name="tag">The number of his name in <see cref="Match.TagsOf"/>, or -1.</param>
internal sealed class MissionUnit(int id, int tag)
{
    public readonly int Id = id, Tag = tag;
    public MissionTask Task;
    public int Cell = -1, X, Y, Since, Target = -1;
    /// <summary>See <see cref="MissionGroup"/>.</summary>
    public int Least;
    public bool Blind, Bold;
}

// Missions: a match with a story. The file of the mission says what stands where, what has to be so, and what happens then.
// It gives its orders to the world itself and not to the log, so a replay goes through the same again.
public sealed partial class Match
{
    private const int MissionLooks = 5;             // ticks between two looks at what has happened
    private const int MissionLeads = Tide.TicksPerSecond;
    private const long MissionThere = 18_000L * 18_000;

    /// <summary>The mission, or null in every other match.</summary>
    public Mission? Mission { get; private set; }
    /// <summary>What the file of it says.</summary>
    public MissionPlan? MissionPlan => MissionPlan.Find(Setup.Mission);

    /// <summary>The level that the player chose. Partners may have another one.</summary>
    public BotLevel MissionLevel => Setup.Players.First(p => p.Side != 0).Computer ?? BotLevel.Medium;

    /// <summary>Somebody in a mission who has no base: the mission leads what he has.</summary>
    private bool IsBaseless(int player) => Mission != null && !MissionPlan!.Players[player].Base;

    /// <summary>No enemy has a base that somebody could go for: computers stay near their own and wait until they are asked.</summary>
    internal bool IsSiege => Survival != null || Isle != null || Mission != null && MissionPlan!.Players.All(p => p.Side == 0 || !p.Base);

    /// <summary>A place to capture that nobody can take yet, as its number, or -1.</summary>
    public int Locked => Mission != null && MissionPlan!.Lock is { } shut && Landmarks.Length > 0 && !HasHappened(shut.Until) ? Nearest(shut.Place, Landmarks.Select(l => l.Cell)) : -1;

    /// <summary>The computer of a partner has as many units as the mission wants, with those that are being made.</summary>
    /// <param name="ordered">What it has ordered besides, of each type.</param>
    internal bool HasEnough(int player, int[]? ordered = null) => Mission != null && MissionPlan!.Players[player].Most is { } most
        && ArmySize(player) + Players[player].Queue.Count(j => !World.Types[j.Type].IsBuilding && World.Types[j.Type].Upgrade == null) + (ordered?.Sum() ?? 0) >= most.At(MissionLevel);

    /// <summary>A place of the mission as a cell.</summary>
    public int PlaceOf(string name) => name == "isle" && FootOfIsle() is >= 0 and var foot ? foot : MissionPlan!.Places[name == "opened" ? MissionPlan.Things![Mission!.LastOpened].At! : name] is var at ? Map.CellAt(at[0] * 1000, at[1] * 1000) : -1;

    /// <summary>All names of units in a mission, in the order of the file.</summary>
    internal static string[] TagsOf(MissionPlan plan) => [.. plan.Groups.Select(g => g.Tag).Where(t => t != "").Distinct()];

    /// <summary>Where the mark of a goal stands: a place, or whoever has that name. -1: he is not there.</summary>
    public int SpotOfGoal(string at)
    {
        if (MissionPlan!.Places.ContainsKey(at)) return PlaceOf(at);
        if (at == "parcels") return MissionPlan.Things!.Where((t, n) => t.Opens && !IsOpened(n)).Select(t => PlaceOf(t.At!)).DefaultIfEmpty(-1).First();
        if (at == "chairs") return NextChair();
        int slot = SlotOfGoal(at);
        return slot < 0 ? -1 : World.CellOf(slot);
    }

    /// <summary>Where the goal was that was done last, as a cell, or -1. A building that had its mark is gone, but it stood where the file put it.</summary>
    public int SpotOfLastDone()
    {
        if (Mission is not { } mission) return -1;
        MissionPlan plan = MissionPlan!;
        int last = -1;
        for (int n = 0; n < plan.Events.Length; n++) if (mission.Happened[n] >= 0 && plan.Events[n].Do.Any(d => d.Done != null) && (last < 0 || mission.Happened[n] >= mission.Happened[last])) last = n;
        if (last < 0 || plan.Goals.First(g => g.Id == plan.Events[last].Do.Last(d => d.Done != null).Done).At is not { } at) return -1;
        return SpotOfGoal(at) is >= 0 and var spot ? spot : plan.Groups.FirstOrDefault(g => g.Tag == at) is { } group && World.Types[World.Types.Find(group.Type)].IsBuilding ? PlaceOf(group.At) : -1;
    }

    /// <summary>Who has the mark of a goal: of several the first one who is still an enemy, or simply the first. -1: nobody, or it is a place.</summary>
    public int SlotOfGoal(string at) => MissionPlan!.Places.ContainsKey(at) || at is "parcels" or "chairs" ? -1 : Those(at).Where(i => World.Team[i] == 1).Concat(Those(at)).DefaultIfEmpty(-1).First();

    /// <summary>The slots of all whom the mission calls something else than their type, with that name.</summary>
    public IEnumerable<(int Slot, string Name)> NamedUnits()
    {
        if (Mission == null) yield break;
        string[] tags = TagsOf(MissionPlan!);
        MissionGroup[] named = [.. MissionPlan!.Groups.Where(g => g.Name != null)];
        if (named.Length == 0) yield break;
        foreach (MissionUnit unit in Mission.Units)
            if (unit.Tag >= 0 && Array.Find(named, g => g.Tag == tags[unit.Tag]) is { Name: { } name } && World.SlotOf(unit.Id) is >= 0 and var slot) yield return (slot, name);
    }

    /// <summary>The slots of all who look like something else than their type, with their model.</summary>
    public IEnumerable<(int Slot, string Model)> DressedUnits()
    {
        if (Mission == null || !MissionPlan!.Groups.Any(g => g.Model != null)) yield break;
        string[] tags = TagsOf(MissionPlan);
        foreach (MissionUnit unit in Mission.Units)
            if (unit.Tag >= 0 && MissionPlan.Groups.FirstOrDefault(g => g.Tag == tags[unit.Tag])?.Model is { } model && World.SlotOf(unit.Id) is >= 0 and var slot && World.Alive[slot]) yield return (slot, model);
    }

    /// <summary>Whose colour a thing of the mission wears.</summary>
    public int OwnerOf(MissionThing thing) => thing.Then is { } then && HasHappened(then) ? 0 : thing.Player;

    /// <summary>Whether a parcel of the mission is open, by its number among the things.</summary>
    public bool IsOpened(int thing) => Mission!.Opened[thing] >= 0;

    /// <summary>The slot of who carries a parcel, or -1.</summary>
    public int CarrierOf(MissionThing thing) => thing.On == null ? -1 : Those(thing.On).DefaultIfEmpty(-1).First();

    /// <summary>Whether somebody of the player's stands at a lever, or nobody has to any more.</summary>
    public bool IsPulled(MissionThing lever) => lever.Then is { } then && HasHappened(then) || Count("own", lever.At, null) > 0;

    // The sea moves while somebody stands at one of them.
    private void PullLevers(MissionPlan plan)
    {
        if (plan.Things?.Any(t => t.Type == MissionThing.Lever) != true) return;
        bool moves = plan.Things.Any(t => t.Type == MissionThing.Lever && IsPulled(t));
        if (moves != Map.Clock.HoldLeft(World.Tick) > 0) return;
        World.HoldSea(moves ? 0 : 10 * Tide.Cycle);
    }

    // One at a time, so that everybody hears what was in it.
    private void OpenParcels(Mission mission, MissionPlan plan)
    {
        if (mission.LastOpened >= 0 && World.Tick - mission.Opened[mission.LastOpened] < 12 * Tide.TicksPerSecond) return;
        for (int n = 0; n < mission.Opened.Length; n++)
        {
            if (mission.Opened[n] >= 0 || !plan.Things![n].Opens || Count("own", plan.Things[n].At, null) == 0) continue;
            (mission.Opened[n], mission.LastOpened) = (World.Tick, n);
            return;
        }
    }

    /// <summary>Where the clouds are open now because the mission wants it seen, as a cell, or -1.</summary>
    public int LookOfMission()
    {
        if (Mission is not { Peace: false } mission) return -1;
        MissionPlan plan = MissionPlan!;
        for (int n = 0; n < plan.Events.Length; n++)
            if (mission.Happened[n] >= 0)
                foreach (MissionDeed deed in plan.Events[n].Do)
                    if (deed.Look != null && World.Tick - mission.Happened[n] < deed.Seconds * Tide.TicksPerSecond) return PlaceOf(deed.Look);
        return -1;
    }

    /// <summary>The player has to look for the place of the goal himself, still.</summary>
    public bool IsHidden(MissionGoal goal) => goal.Hidden is { } hidden && World.Tick - SinceOf(goal) < hidden.At(MissionLevel) * Tide.TicksPerSecond;

    /// <summary>How many ticks are left for a goal with a clock: until the sea is so, or until its seconds are over. 0: it has none.</summary>
    public int TicksOfGoal(MissionGoal goal) => goal.Until is { } phase ? Map.Clock.TicksUntil(phase, World.Tick)
        : goal.Seconds is { } seconds ? Math.Max(1, SinceOf(goal) + seconds.At(MissionLevel) * Tide.TicksPerSecond - World.Tick) : 0;

    private void BeginMission()
    {
        MissionPlan plan = MissionPlan ?? throw new ArgumentException($"There is no mission '{Setup.Mission}'", nameof(Setup));
        if (!HasBases || plan.Players.Length != Setup.Players.Length) throw new ArgumentException("A mission is started with the set-up that its plan makes", nameof(Setup));
        Mission = new Mission(plan);
        foreach (MissionThing thing in plan.Things ?? []) if (!thing.IsSmall) Map.Block(World.Types[World.Types.Find(thing.Type)], PlaceOf(thing.At!), true);
    }

    private void StartMission()
    {
        foreach (MissionGroup group in MissionPlan!.Units ?? []) Send(group, quietly: true);
        SetTruce();
    }

    private void RunMission()
    {
        if (Mission is not { } mission || Winner >= 0) return;
        int tick = World.Tick;
        Listen(mission);
        SetTruce();
        mission.Units.RemoveAll(u => World.SlotOf(u.Id) is not (>= 0 and var slot) || !World.Alive[slot]);
        if (tick % MissionLooks == 0)
        {
            MissionPlan plan = MissionPlan!;
            OpenParcels(mission, plan);
            PullLevers(plan);
            LightLamps(mission, plan);
            SetChairs(mission, plan);
            for (int n = 0; n < plan.Events.Length && Winner < 0; n++) Watch(mission, plan, n);
        }
        KeepAlive(mission);
        if (tick % MissionLeads == 0) FollowStorm(mission);
        if (tick % MissionLeads == 0) ShowGiant(mission);
        if (tick % MissionLeads == 0 && !mission.Peace) foreach (MissionUnit unit in mission.Units) Lead(unit);
    }

    /// <summary>A giant that the goal marks is seen by the player wherever it walks: the ring followed it over empty ground, and nobody knew what was meant.</summary>
    private void ShowGiant(Mission mission)
    {
        if (mission.Goal < 0 || MissionPlan!.Goals[mission.Goal] is not { At: { } at } goal || MissionPlan.Places.ContainsKey(at) || IsHidden(goal)) return;
        foreach (int i in Those(at))
            if (World.Team[i] != 0 && World.TypeOf(i).IsGiant) World.Views[0].Light(World.X.Length + 790_000, World.X[i], World.Y[i], TeamView.FromAbove, GiantShows, World.Tick + MissionLeads + 1);
    }

    private const int GiantShows = 40_000;

    /// <summary>After everything else: whether the player has anything left with which he can go on.</summary>
    private void EndOfMission()
    {
        if (Mission is not { Peace: false } || Winner >= 0 || MissionPlan!.IsSharp) return; // a sharp battle says itself when it is lost
        if (MissionPlan.IsTwo ? GoesOn() : IsBaseless(0) ? Count("own", null, null) > 0 : HasCore(0)) return;
        Players[0].Out = true;
        if (MissionPlan.IsTwo) Players[MissionPlan.Friend].Out = true;
        Winner = 1;
    }

    // ---- What happens ----

    private void Watch(Mission mission, MissionPlan plan, int n)
    {
        MissionEvent what = plan.Events[n];
        int tick = World.Tick;
        if (mission.Times[n] >= Math.Max(what.Times, 1) || what.Until is { } until && HasHappened(until)) return;
        if (mission.Happened[n] >= 0 && tick - mission.Happened[n] < (what.Every?.At(MissionLevel) ?? 0) * Tide.TicksPerSecond) return;
        // When the fight is over nothing else begins: only what comes after the event that ended it.
        if (mission.Peace && !(what.When ?? []).Any(q => q.After is { } id && plan.Events.First(e => e.Id == id).Do.Any(d => d.Peace))) return;
        foreach (MissionQuestion question in what.When ?? []) if (!IsSo(mission, question)) { mission.Since[n] = -1; return; }
        if (mission.Since[n] < 0) mission.Since[n] = tick;
        if (tick - mission.Since[n] < (what.Wait?.At(MissionLevel) ?? 0) * Tide.TicksPerSecond) return;
        (mission.Happened[n], mission.Since[n]) = (tick, -1);
        mission.Times[n]++;
        for (int d = 0; d < what.Do.Length; d++) Do(mission, plan, n, d);
    }

    private bool HasHappened(string id) => Mission!.Happened[Array.FindIndex(MissionPlan!.Events, e => e.Id == id)] >= 0;

    private bool IsSo(Mission mission, MissionQuestion q)
    {
        int seconds = (q.Seconds?.At(MissionLevel) ?? 0) * Tide.TicksPerSecond;
        if ((q.Near ?? q.Alive) != null)
        {
            int count = Count(q.Alive ?? q.Who, q.Near, q.Type, q.Reach, q.Out);
            return count >= (q.Least ?? 0) && count <= (q.Most ?? int.MaxValue);
        }
        if (q.Vent != null) return Owner[Nearest(q.Vent, World.Map.Vents.Select(v => v.Cell))] == q.Side;
        if (q.Place != null) return Landmarks.Length > 0 && HolderOf(Landmarks[Nearest(q.Place, Landmarks.Select(l => l.Cell))]) == q.Side;
        if (q.Tide != null) return Map.Clock.Phase(World.Tick) == q.Tide;
        if (q.Money is { } money) return Players[0].Money >= money.At(MissionLevel);
        if (q.Not != null) return !HasHappened(q.Not);
        if (q.Counts is { } counts) return CountOf(counts, q.Of) is var so && so >= (q.Least ?? 0) && so <= (q.Most ?? int.MaxValue);
        if (q.Isle is { } does) return World.Isle?.State == does;
        if (q.Opened is { } opened) return mission.Opened.Count(t => t >= 0) >= opened;
        return mission.Happened[Array.FindIndex(MissionPlan!.Events, e => e.Id == q.After)] is >= 0 and var at && World.Tick - at >= seconds;
    }

    private bool IsAt(string place, int i) => Map.Between(World.CellOf(i), PlaceOf(place)) is var far && far <= MissionPlan!.Places[place][2] * 1000L * (MissionPlan.Places[place][2] * 1000L);

    private int Nearest(string place, IEnumerable<int> cells)
    {
        int middle = PlaceOf(place), best = -1, n = 0;
        long least = long.MaxValue;
        foreach (int cell in cells) { if (Map.Between(cell, middle) is var far && far < least) (least, best) = (far, n); n++; }
        return best;
    }

    /// <summary>How many of somebody there are, in a place or everywhere. Buildings and gold trucks only count when they are asked for by name.</summary>
    private int Count(string who, string? place, string? type, int around = 0, bool outside = false)
    {
        bool someone = around > 0 && place != null && !MissionPlan!.Places.ContainsKey(place);
        int count = 0, middle = place == null ? -1 : someone ? SpotOfGoal(place) : PlaceOf(place), kind = type == null ? -1 : World.Types.Find(type);
        if (someone && middle < 0) return 0; // he is not there any more
        long reach = place == null ? 0 : (someone ? around : MissionPlan!.Places[place][2]) * 1000L;
        foreach (int i in Those(who))
        {
            if (kind >= 0 ? World.Type[i] != kind : who is "own" or "ours" or "theirs" or "first" or "second" && (World.Kind[i] == Mover.Fixed || TypeAt(i).IsForNow || TypeAt(i).IsOfPlace || TypeAt(i).Role == Role.GoldTruck)) continue;
            if (outside && World.IsAboard(i)) continue;
            if (middle < 0 || Map.Between(World.CellOf(i), middle) <= reach * reach) count++;
        }
        return count;
    }

    /// <summary>The slots of all who have a name.</summary>
    public int[] UnitsOf(string tag) => [.. Those(tag)];

    private IEnumerable<int> Those(string who)
    {
        int tag = who is "own" or "ours" or "theirs" or "first" or "second" || who.StartsWith("player:") ? -1 : Array.IndexOf(TagsOf(MissionPlan!), who);
        if (tag >= 0)
        {
            foreach (MissionUnit unit in Mission!.Units) if (unit.Tag == tag && World.SlotOf(unit.Id) is >= 0 and var slot && World.Alive[slot]) yield return slot;
            yield break;
        }
        int player = who is "own" or "first" ? 0 : who == "second" ? MissionPlan!.Friend : who.StartsWith("player:") ? int.Parse(who.AsSpan(7)) : -1;
        bool both = who == "own" && MissionPlan!.IsTwo;
        for (int i = 0; i < World.Count; i++) if (World.Alive[i] && (both ? MissionPlan!.IsPerson(World.Player[i]) : player >= 0 ? World.Player[i] == player : World.Team[i] == (who == "ours" ? 0 : 1))) yield return i;
    }

    private void Do(Mission mission, MissionPlan plan, int n, int d)
    {
        MissionDeed deed = plan.Events[n].Do[d];
        if (deed.Say != null) Tell(EventKind.MissionSaid, n, d);
        if (deed.Goal != null)
        {
            int goal = Array.FindIndex(plan.Goals, g => g.Id == deed.Goal);
            if (deed.For is null or 0) (mission.Goal, mission.GoalSince) = (goal, World.Tick);
            if (plan.IsTwo && deed.For is null or 1) (mission.Second, mission.SecondSince) = (goal, World.Tick);
            Tell(EventKind.GoalGiven, goal, deed.For is { } one ? one + 1 : 0);
        }
        if (deed.Done != null)
        {
            int goal = Array.FindIndex(plan.Goals, g => g.Id == deed.Done);
            mission.Done[goal] = true;
            int whose = (mission.Goal == goal ? 1 : 0) | (mission.Second == goal ? 2 : 0);
            if ((whose & 1) != 0) mission.Goal = -1;
            if ((whose & 2) != 0) mission.Second = -1;
            if (whose != 0) Tell(EventKind.GoalDone, goal, whose == 2 ? 2 : plan.IsTwo && whose == 1 ? 1 : 0);
        }
        if (deed.Send is { } group) Send(group, quietly: false);
        DoLight(mission, deed);
        if (deed.Sits) SitDown(World.Isle!);
        if (deed.Calm is { } calm) World.HoldSea(calm.At(MissionLevel) * Tide.TicksPerSecond);
        if (deed.Skip is { } skip) World.SkipSea(skip.At(MissionLevel) * Tide.TicksPerSecond);
        if (deed.Mines != null) World.LayLine((byte)deed.Player, deed.Sea, PlaceOf(deed.Mines), PlaceOf(deed.To!));
        if (deed.Order != null)
        {
            int cell = deed.To == null ? -1 : PlaceOf(deed.To);
            int[] who = [.. Those(deed.Order)];
            foreach (MissionUnit unit in mission.Units) if (World.SlotOf(unit.Id) is >= 0 and var slot && who.Contains(slot)) { (unit.Task, unit.Cell, unit.Since) = (deed.Task, cell, World.Tick); Tell(unit, slot); }
        }
        if (deed.Gone != null)
            foreach (int i in Those(deed.Gone).ToArray())
            {
                if (deed.At != null && !IsAt(deed.At, i)) continue;
                // Who leaves has not fallen.
                if (Array.IndexOf(TagsOf(plan), deed.Gone) is >= 0 and var name) mission.Came[name]--;
                World.TakeAway(i);
            }
        if (deed.Join != null)
        {
            int[] joined = [.. Those(deed.Join)];
            foreach (int i in joined) World.Join(i, (byte)deed.Player);
            // From now on the player leads them.
            foreach (MissionUnit unit in mission.Units) if (World.SlotOf(unit.Id) is >= 0 and var slot && plan.IsPerson(World.Player[slot])) Release(unit, slot, joined.Contains(slot));
        }
        if (deed.Pay is { } price) { int sum = Math.Min(price.At(MissionLevel), Players[0].Money); Players[0].Money -= sum; mission.Paid += sum; }
        if (deed.Give is { } gift) Players[deed.Player].Money += gift.At(MissionLevel);
        if (deed.Look != null) World.Views[0].Light(World.X.Length + 700_000 + n * 100 + d, Map.CentreX(PlaceOf(deed.Look)), Map.CentreY(PlaceOf(deed.Look)), TeamView.FromAbove, plan.Places[deed.Look][2] * 1000, World.Tick + deed.Seconds * Tide.TicksPerSecond);
        if (deed.Ask) Ask(new Command(0, OrderKind.AskAllies, PlaceOf(deed.At!), -1, [], Type: deed.Player));
        if (deed.Take != null && Landmarks.Length > 0) GivePlace(Landmarks[Nearest(deed.Take, Landmarks.Select(l => l.Cell))], deed.Player);
        if (deed.Peace)
        {
            (mission.Peace, mission.Goal, mission.Second) = (true, -1, -1);
            int[] enemies = [.. Enumerable.Range(0, World.Count).Where(i => World.Alive[i] && World.Team[i] == 1 && World.Kind[i] != Mover.Fixed)];
            foreach (int i in enemies)
            {
                World.Give(new Command(World.Player[i], OrderKind.SetStance, (int)Stance.HoldFire, -1, [World.IdOf(i)]));
                // Whoever is on his way with weapons shoots all the same, so that order ends too: he stops where he stands.
                if (World.Order[i] is OrderKind.AttackMove or OrderKind.Attack or OrderKind.ForceFire) World.Give(new Command(World.Player[i], OrderKind.Move, World.CellOf(i), -1, [World.IdOf(i)]));
            }
        }
        if (deed.End == null) return;
        if (deed.End == "lost") mission.LostBy = n;
        Winner = deed.End == "won" ? 0 : 1;
    }

    // ---- Who comes, and how he is led ----

    private void Send(MissionGroup group, bool quietly)
    {
        int type = World.Types.Find(group.Type), count = group.Count?.At(MissionLevel) ?? 1, cell = PlaceOf(group.At), tag = Array.IndexOf(TagsOf(MissionPlan!), group.Tag);
        for (int n = 0; n < count && World.FreeSlots > KeptForBuildings; n++)
        {
            int i = World.Add(type, (byte)group.Player, cell, group.Legs, quietly);
            if (i < 0) return;
            if (group.Health is { } health) World.Health[i] = World.Health[i] / 100 * health.At(MissionLevel);
            if (!MissionPlan!.IsPerson(group.Player)) World.Auto[i] = true;
            var unit = new MissionUnit(World.IdOf(i), tag) { Task = group.Order, Cell = group.To == null ? -1 : PlaceOf(group.To), X = World.X[i], Y = World.Y[i], Since = World.Tick };
            (unit.Least, unit.Blind, unit.Bold) = (group.Least, group.Blind, group.Bold);
            Mission mission = Mission!;
            mission.Units.Add(unit);
            if (group.Tag != "") mission.Came[tag]++;
            Settle(group, i, quietly);
            Tell(unit, i);
        }
    }

    /// <summary>Gives a unit the order that belongs to its task.</summary>
    private void Tell(MissionUnit unit, int i)
    {
        if (World.Kind[i] == Mover.Fixed) return;
        // Who stands does not go for the giant that it sees either.
        if (World.TypeOf(i).IsGiant && unit.Task is MissionTask.Stand or MissionTask.Move) SetStance(i, unit.Task == MissionTask.Stand ? Stance.HoldGround : Stance.Guard);
        if (unit.Task == MissionTask.Stand) { World.Give(new Command(World.Player[i], OrderKind.None, -1, -1, [unit.Id])); return; }
        if (unit.Task is MissionTask.Move or MissionTask.Attack or MissionTask.Hold) World.Give(new Command(World.Player[i], unit.Task == MissionTask.Move ? OrderKind.Move : OrderKind.AttackMove, unit.Cell, -1, [unit.Id]));
        else if (unit.Task == MissionTask.Hunt) Hunt(unit, i, other: false);
        else if (unit.Task == MissionTask.Inside && Map.Houses.Where(h => World.RoomFor(World.Team[i], h.Index) > 0).MinBy(h => h.Cells.Min(c => Map.Between(c, unit.Cell))) is { } house)
            World.Give(new Command(World.Player[i], OrderKind.Enter, house.Cells[0], -1, [unit.Id]));
    }

    /// <summary>Once a second: who has nothing to do goes on with his task.</summary>
    private void Lead(MissionUnit unit)
    {
        int i = World.SlotOf(unit.Id);
        if (i < 0 || !World.Alive[i] || World.Kind[i] == Mover.Fixed || unit.Task is MissionTask.Guard or MissionTask.Inside or MissionTask.Stand || MissionPlan!.IsPerson(World.Player[i]) || World.IsAboard(i)) return;
        // Who never looks at the sea stands where he is when it comes. An order would send him to dry ground first.
        if (unit.Bold && Map.Clock.Phase(World.Tick) == TidePhase.Rising && !Map.NeverCloses(World.Kind[i], World.CellOf(i)))
        {
            if (World.Order[i] != OrderKind.None) World.Give(new Command(World.Player[i], OrderKind.None, -1, -1, [unit.Id]));
            return;
        }
        if (unit.Task == MissionTask.Lamps) { FollowLamps(unit, i); return; }
        if (unit.Task == MissionTask.Serves) { PourTea(unit, i); return; }
        long dx = World.X[i] - unit.X, dy = World.Y[i] - unit.Y;
        if (World.IsFighting(i) || dx * dx + dy * dy > 10_000L * 10_000) (unit.X, unit.Y, unit.Since) = (World.X[i], World.Y[i], World.Tick);
        bool rests = World.Order[i] == OrderKind.None && World.Aim[i] < 0;
        if (unit.Task != MissionTask.Hunt)
        {
            bool there = Map.Between(World.CellOf(i), unit.Cell) < MissionThere;
            if (there && unit.Task == MissionTask.Attack && rests) { unit.Task = MissionTask.Hunt; Hunt(unit, i, other: false); }
            else if (!there && rests && World.Tick - unit.Since > 6 * Tide.TicksPerSecond) { unit.Since = World.Tick; Tell(unit, i); }
            return;
        }
        bool lost = World.SlotOf(unit.Target) is not (>= 0 and var goal) || !World.Alive[goal] || World.Team[goal] == World.Team[i];
        if (rests && (lost || World.Tick - unit.Since > 6 * Tide.TicksPerSecond) || lost && World.Aim[i] < 0) Hunt(unit, i, other: !lost && World.Tick - unit.Since > 25 * Tide.TicksPerSecond);
    }

    /// <summary>Sends a unit to the nearest enemy that it gets to.</summary>
    /// <param name="other">It got nowhere with the last one.</param>
    private void Hunt(MissionUnit unit, int i, bool other)
    {
        int best = -1, before = World.SlotOf(unit.Target);
        long least = long.MaxValue;
        for (int t = 0; t < World.Count; t++)
        {
            if (!World.Alive[t] || World.Team[t] == World.Team[i] || TypeAt(t).IsOfPlace || World.IsAboard(t) || other && t == before || World.Kind[t] == Mover.Air && World.Kind[i] != Mover.Air) continue;
            long far = World.DistanceBetween(i, t);
            if (far < least && (World.Kind[i] != Mover.Ship || WaterNear(i, t) >= 0)) (least, best) = (far, t);
        }
        if (other) unit.Since = World.Tick;
        if (best < 0) return;
        unit.Target = World.IdOf(best);
        World.Give(new Command(World.Player[i], OrderKind.AttackMove, World.Kind[i] == Mover.Ship ? WaterNear(i, best) : World.CellOf(best), -1, [unit.Id]));
    }

    private void AddMission(ref Hash hash)
    {
        if (Mission is not { } mission) return;
        foreach (int[] numbers in (ReadOnlySpan<int[]>)[mission.Happened, mission.Times, mission.Since, mission.Opened]) foreach (int number in numbers) hash.Add(number);
        foreach (int number in (ReadOnlySpan<int>)[mission.Goal, mission.GoalSince, mission.Peace ? 1 : 0, mission.LostBy, mission.Paid, mission.Units.Count]) hash.Add(number);
        if (mission.Dark) hash.Add(1);
        if (MissionPlan!.Quiet != null) { hash.Add(mission.Noise); hash.Add(mission.Windows); }
        if (MissionPlan!.IsTwo) { hash.Add(mission.Second); hash.Add(mission.SecondSince); }
        if (MissionPlan!.IsSharp) foreach (int[] numbers in (ReadOnlySpan<int[]>)[mission.Came, World.Fired]) foreach (int number in numbers) hash.Add(number);
        if (Setup.Weather == WeatherChoice.None) foreach (Spell spell in World.Sky.Spells) { hash.Add((int)spell.Kind); hash.Add(spell.From); hash.Add(spell.Until); }
        foreach (MissionUnit unit in mission.Units) { hash.Add(unit.Id); hash.Add((int)unit.Task); hash.Add(unit.Cell); hash.Add(unit.Target); hash.Add(unit.Since); }
    }
}
