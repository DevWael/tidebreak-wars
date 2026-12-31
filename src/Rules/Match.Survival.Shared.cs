namespace TidebreakWars.Rules;

/// <summary>What is special about a wave of survival with several persons. Each asks for something that has to be prepared together.</summary>
/// <remarks>Fist: most of it goes for one of them. Landing: everything comes over the sea, at high water, on two shores. Raid: most of it flies, to whoever has the fewest guns against aircraft. Giant: one walks with it.</remarks>
public enum WaveTrial : byte { None, Fist, Landing, Raid, Giant }

public sealed partial class Survival
{
    /// <summary>The trials are known so many waves ahead.</summary>
    public const int Ahead = 2;
    /// <summary>For each part of the wave who has said that it is his, one bit for each player.</summary>
    public readonly int[] Taken = new int[16];
    /// <summary>Who does not want to wait for the next wave, and who wants to stop after the victory: one bit for each player.</summary>
    public int Ready { get; internal set; }
    public int Stops { get; internal set; }
    /// <summary>Whom a fist or a raid goes for, or -1.</summary>
    public int Focus { get; internal set; } = -1;
    /// <summary>Persons without a base. They keep what they have left, and a base vehicle brings them back.</summary>
    public readonly bool[] Down = new bool[World.MostPlayers];
    /// <summary>For each player: the parts of beaten waves that were his, and what he has given to friends, in brine-fire.</summary>
    public readonly int[] Held = new int[World.MostPlayers], Gave = new int[World.MostPlayers];
    /// <summary>Parts of the next wave that still have to find their way in: one in each tick, because that is long work and all computers do it.</summary>
    internal readonly List<(int Kind, int Money, int Against)> Plans = [];
    internal int LinedUp;                           // so many parts have looked at their places, now that the wave is due
    internal int LandsAt;                           // the wave of the next landing, or of the last one; below 0 when there was no water for it
}

// Survival of several persons (docs/survival.md): everybody has a part of the wave of his own, some waves are a trial that one has
// to prepare together, whoever loses his base plays on with what he has left, and friends give each other money and units.
// Nothing of this runs for one person, alone or with a computer as a friend.
public sealed partial class Match
{
    private const int LongestWait = 240 * Tide.TicksPerSecond;  // so much longer a break can be, so that a landing meets the high water
    private const int UsualWave = 100 * Tide.TicksPerSecond;    // what a wave takes when it goes well, to foresee the sea
    private const int MostParts = 6;                            // more nobody can share out in a break

    /// <summary>Several persons hold the shore together.</summary>
    public bool IsShared => Setup.Shared && Survival != null;

    private bool IsPerson(int player) => (uint)player < (uint)Raider && Setup.Players[player].Computer == null && !Players[player].Out;

    /// <summary>All persons who play, one bit for each.</summary>
    public int Persons { get { int all = 0; for (int p = 0; IsShared && p < Raider; p++) if (IsPerson(p)) all |= 1 << p; return all; } }

    /// <summary>Whether somebody has no base any more, but still plays.</summary>
    public bool IsDown(int player) => IsShared ? Survival!.Down[player] : IsFriendDown(player);

    // ---- Trials ----

    /// <summary>What is special about a wave. Landings follow the sea, so they are only known <see cref="Survival.Ahead"/> waves before.</summary>
    public WaveTrial TrialOf(int wave) => !IsShared || wave < 1 ? WaveTrial.None : wave == Survival!.LandsAt ? WaveTrial.Landing : (wave % 10) switch
    {
        3 => WaveTrial.Fist,
        2 when wave > 10 => WaveTrial.Raid,
        5 or 0 when wave > 10 && HasGiants && Own(Raider, Role.Giant) is >= 0 and var giant && !IsForbidden(giant) => WaveTrial.Giant,
        _ => WaveTrial.None,
    };

    /// <summary>Whom a wave is meant for before all others, as far as one can know it now, or -1.</summary>
    public int FocusOf(int wave)
    {
        if (wave == Survival!.Wave && Survival.Groups.Count > 0) return Survival.Focus;
        return TrialOf(wave) switch { WaveTrial.Fist => InLine(wave), WaveTrial.Raid => WithoutGuns(), _ => -1 };
    }

    /// <summary>Everybody in turn, and the seed says who is the first.</summary>
    private int InLine(int wave)
    {
        for (int n = 0, from = (int)(Setup.Seed % (ulong)Raider) + wave / 10; n < Raider; n++) if ((from + n) % Raider is var p && Stands(p)) return p;
        return -1;
    }

    private bool Stands(int player) => !Players[player].Out && HeartOf(player) >= 0;

    /// <summary>Who has the least against aircraft, by its price.</summary>
    private int WithoutGuns()
    {
        Span<long> guns = stackalloc long[Raider];
        guns.Clear();
        for (int i = 0; i < World.Count; i++) if (World.Alive[i] && World.Player[i] < Raider && TypeAt(i) is { Jet: false } type && type.Prefers[(int)Armour.Air] > 0) guns[World.Player[i]] += type.Cost;
        int best = -1;
        for (int p = 0; p < Raider; p++) if (Stands(p) && (best < 0 || guns[p] < guns[best])) best = p;
        return best;
    }

    /// <summary>
    /// A landing comes once in ten waves, from the sixth to the ninth of them, and is announced two waves before. So the rules
    /// guess where the sea will be then, and the break before it waits for the high water.
    /// </summary>
    private void ForeseeLanding(Survival waves)
    {
        int wave = waves.Wave + Survival.Ahead, ten = wave / 10;
        if (wave % 10 is < 6 or > 9 || waves.LandsAt != 0 && Math.Abs(waves.LandsAt) / 10 == ten || Map.Clock.Speed == SeaSpeed.LowWater) return;
        int guess = waves.Until + Survival.Ahead * (LevelOfWaves.Break * Tide.TicksPerSecond + UsualWave);
        if (HighWater(guess) >= 0) waves.LandsAt = wave;
    }

    /// <summary>The first moment from a tick on at which a landing finds high water and has it for a while, or -1 when that is too far away.</summary>
    private int HighWater(int from)
    {
        for (int tick = from; tick <= from + LongestWait; tick += 5 * Tide.TicksPerSecond)
            if (Map.Clock.Phase(tick + 40 * Tide.TicksPerSecond) == TidePhase.Flood && Map.Clock.Phase(tick + 110 * Tide.TicksPerSecond) == TidePhase.Flood) return tick;
        return -1;
    }

    // ---- What comes ----

    private void PlanShared(Survival waves)
    {
        Array.Clear(waves.Taken);
        waves.Plans.Clear();
        waves.Ready = 0;
        waves.Focus = -1;
        ForeseeLanding(waves);
        int wave = waves.Wave, worth = WorthOfWave(wave), turn = waves.Dice.Next(Raider);
        int[] targets = [.. Enumerable.Range(0, Raider).Select(n => (n + turn) % Raider).Where(Stands)];
        if (targets.Length == 0) return;
        WaveTrial trial = TrialOf(wave);
        waves.Focus = trial switch { WaveTrial.Fist => InLine(wave), WaveTrial.Raid => WithoutGuns(), _ => -1 };
        int sea = trial == WaveTrial.Landing ? 100 : SeaPart(waves, wave), air = trial switch { WaveTrial.Raid => 60, WaveTrial.Landing or WaveTrial.Fist => 0, _ => AirPart(wave) };
        int bombs = (int)((long)worth * air / 100), rest = worth - bombs;
        // One raid for all, in turn: a part of it for everybody would be a nuisance and no danger.
        if (bombs > 0) Plan(WaveKind.Air, bombs, waves.Focus >= 0 ? waves.Focus : targets[^1]);
        bool two = IsGreat(wave) || trial == WaveTrial.Landing || wave > 10;
        int spare = MostParts - waves.Plans.Count - targets.Length; // parts beyond the one that everybody has
        for (int n = 0; n < targets.Length; n++)
        {
            int target = targets[n], share = rest / targets.Length, parts = 1;
            // The fist: half of what was meant for the others comes on top.
            if (trial == WaveTrial.Fist) share = target == waves.Focus ? (int)((long)rest * (targets.Length + 1) / (2 * targets.Length)) : rest / (2 * targets.Length);
            if (spare > 0 && (trial == WaveTrial.Fist ? target == waves.Focus : two)) { parts = 2; spare--; }
            int boats = parts == 1 ? waves.Dice.Next(100) < sea ? 1 : 0 : sea >= 85 ? 2 : sea <= 15 ? 0 : 1;
            for (int part = 0; part < parts; part++)
            {
                Plan(part < boats ? WaveKind.Sea : WaveKind.Land, share / parts, target);
            }
        }

        void Plan(WaveKind kind, int money, int target) => waves.Plans.Add(((int)kind, money, target));
    }

    /// <summary>The next part finds its way in. Who finds none on his side comes on the other, and aircraft that may not come drive.</summary>
    private void PlanPart(Survival waves)
    {
        (int kind, int money, int target) = waves.Plans[0];
        waves.Plans.RemoveAt(0);
        if (Stands(target) && !AddGroup(waves, (WaveKind)kind, money, target)) AddGroup(waves, (WaveKind)kind == WaveKind.Land ? WaveKind.Sea : WaveKind.Land, money, target);
        if (waves.Plans.Count == 0) ComeInSight(waves);
        _measuredWays.Clear();
    }

    /// <summary>
    /// The wave is due. Each part looks once more whether its place still fits, one part in a tick, because to find another place is long work.
    /// So it starts a third of a second later at most.
    /// </summary>
    private bool IsLinedUp(Survival waves)
    {
        if (IsPlanning(waves)) return false;
        if (waves.LinedUp >= waves.Groups.Count) { waves.LinedUp = 0; return true; }
        waves.Until = World.Tick;
        RefitGroup(waves, waves.LinedUp++, Walls());
        _measuredWays.Clear();
        return false;
    }

    /// <summary>The plan of a wave is not finished yet.</summary>
    private bool IsPlanning(Survival waves) => waves.Plans.Count > 0;

    /// <summary>The giant of a wave goes with the largest part that comes over land.</summary>
    private (int From, int Against) GiantGoesWith(Survival waves)
    {
        int best = 0;
        for (int g = 1; g < waves.Groups.Count; g++) if (waves.Groups[g].Kind == WaveKind.Land && (waves.Groups[best].Kind != WaveKind.Land || waves.Groups[g].Count > waves.Groups[best].Count)) best = g;
        return (waves.Groups[best].From, waves.Groups[best].Against);
    }

    // ---- Who does what ----

    /// <summary>Somebody says that a part of the wave is his, or that it is not any more.</summary>
    private void TakeSide(Command order)
    {
        if (!IsShared || Survival is not { } waves || waves.Fights || order.Player >= Raider || order.Type != waves.Wave || (uint)order.Cell >= (uint)waves.Groups.Count || order.Cell >= waves.Taken.Length) return;
        int me = 1 << order.Player;
        waves.Taken[order.Cell] = order.CellEnd == 0 ? waves.Taken[order.Cell] & ~me : waves.Taken[order.Cell] | me;
    }

    /// <summary>The wave comes at once when all persons want that. Each may change his mind.</summary>
    private void CallShared(Command order)
    {
        if (Survival is not { Fights: false } waves || !IsPerson(order.Player) || waves.Until <= World.Tick || waves.Groups.Count == 0 || IsPlanning(waves)) return;
        int me = 1 << order.Player;
        waves.Ready = order.Cell == 0 ? waves.Ready & ~me : waves.Ready | me;
        StartWhenAllWant(waves);
    }

    /// <summary>The next wave is a landing, and the water is not high yet: it cannot be called to dry ground.</summary>
    public bool WaitsForWater => IsShared && Survival is { Fights: false } waves && TrialOf(waves.Wave) == WaveTrial.Landing && HighWater(World.Tick) != World.Tick;

    private void StartWhenAllWant(Survival waves)
    {
        if (waves.Ready == 0 || waves.Until <= World.Tick || (waves.Ready & Persons) != Persons || waves.Groups.Count == 0 || IsPlanning(waves) || WaitsForWater) return;
        PayAndCall(waves);
    }

    /// <summary>After the goal it ends when all persons want that.</summary>
    private void StopShared(Command order)
    {
        if (Survival is not { Won: true } waves || !IsPerson(order.Player)) return;
        int me = 1 << order.Player;
        waves.Stops = order.Cell == 0 ? waves.Stops & ~me : waves.Stops | me;
        if ((waves.Stops & Persons) == Persons) Winner = Setup.Players[0].Side;
    }

    /// <summary>Whether a computer that plays for somebody who is away should agree now: with all who are there.</summary>
    internal (bool Call, bool Stop) MayAgree(int player)
    {
        if (!IsShared || !IsPerson(player)) return default;
        int led = 0, me = 1 << player;
        for (int p = 0; p < Raider; p++) if (IsPerson(p) && IsLed(p)) led |= 1 << p;
        int others = Persons & ~led; // who decides for himself
        return (others != 0 && !Survival!.Fights && (Survival.Ready & others) == others && (Survival.Ready & me) == 0, others != 0 && Survival!.Won && (Survival.Stops & others) == others && (Survival.Stops & me) == 0);
    }

    // ---- Friends ----

    /// <summary>Whether somebody can give another one something.</summary>
    public bool CanGive(int from, int to) => AreFriends(from, to) || (IsShared || Isle != null) && from != to && (uint)from < (uint)Raider && (uint)to < (uint)Raider && !Players[from].Out && !Players[to].Out;

    private void GiveMoney(Command order)
    {
        if (!CanGive(order.Player, order.Type) || Setup.UnlimitedMoney) return;
        int amount = Math.Min(order.Cell, Players[order.Player].Money);
        if (amount <= 0) return;
        Players[order.Player].Money -= amount;
        Players[order.Type].Money += amount;
        if (Survival != null) Survival.Gave[order.Player] += amount;
        Tell(EventKind.Gift, order.Player, order.Type, amount);
    }

    /// <summary>Whether a unit can go over to a friend: it is his own, and no giant, no gold truck and nothing that lasts only for a while.</summary>
    public bool CanBeGiven(int i) => World.Alive[i] && TypeAt(i) is { IsBuilding: false, IsGiant: false, IsForNow: false, IsFree: false, Single: false } type && type.Role != Role.GoldTruck && World.NativeOf(i) == World.Player[i] && !World.IsCopy(i) && World.KeeperOf(i) < 0 && World.HolderOf(i) < 0;

    private void GiveUnits(Command order)
    {
        if (!CanGive(order.Player, order.Type)) return;
        int count = 0, worth = 0;
        foreach (int id in order.Units)
        {
            if (World.SlotOf(id) is not (>= 0 and var i) || World.Player[i] != order.Player || !CanBeGiven(i) || World.IsAboard(i) || TypeAt(i).KeepsAlive && !HasMore(order.Player, i)) continue;
            // Who sits in it goes along.
            for (int guest = 0; guest < World.Count; guest++) if (World.Alive[guest] && World.IsAboard(guest) && World.LifterOf(guest) == i && World.Player[guest] == order.Player) { worth += TypeAt(guest).Cost; World.Hand(guest, (byte)order.Type); }
            worth += TypeAt(i).Cost;
            count++;
            Forget(id);
            // A base vehicle becomes one of his own union: with the other one he could build nothing.
            if (TypeAt(i).Role == Role.BaseVehicle && Own(order.Type, Role.BaseVehicle) is >= 0 and var own && own != World.Type[i])
            {
                (int cell, long health, long whole) = (World.CellOf(i), World.Health[i], TypeAt(i).Health);
                World.Remove(i);
                if (World.Add(own, (byte)order.Type, cell) is >= 0 and var now) World.Health[now] = (int)(health * TypeAt(now).Health / whole);
            }
            else World.Join(i, (byte)order.Type);
        }
        if (count == 0) return;
        if (Survival != null) Survival.Gave[order.Player] += worth;
        Tell(EventKind.Gift, order.Player, order.Type, 0, count);
    }

    /// <summary>Whether somebody still has a base or a base vehicle without this one: nobody gives away his last.</summary>
    private bool HasMore(int player, int but)
    {
        for (int i = 0; i < World.Count; i++) if (i != but && Owns(player, i) && TypeAt(i).KeepsAlive) return true;
        return false;
    }

    // ---- Who falls, and the end ----

    /// <summary>It is over when nobody has a base or a vehicle that can become one.</summary>
    private void EndOfShared(Survival waves)
    {
        bool stands = false;
        for (int p = 0; p < Raider; p++) stands |= !Players[p].Out && HasCore(p);
        if (!stands)
        {
            for (int p = 0; p < Raider; p++) Players[p].Out = true;
            Winner = Setup.Players[waves.Won ? 0 : Raider].Side;
            return;
        }
        int before = Defenders;
        for (int p = 0; p < Raider; p++)
        {
            if (!IsPerson(p) || HasCore(p) != waves.Down[p]) continue;
            waves.Down[p] = !waves.Down[p];
            if (waves.Down[p]) while (Players[p].Queue.Count > 0) GiveBack(Players[p], Players[p].Queue.Count - 1);
            Tell(waves.Down[p] ? EventKind.PlayerDown : EventKind.PlayerUp, p, -1);
        }
        HandOver(); // only computers: a person keeps what he has
        if (Defenders < before && !waves.Fights) DropParts(waves);
    }

    /// <summary>Somebody has fallen in a break: what was meant for him does not come. What the others have planned for the rest stays.</summary>
    private void DropParts(Survival waves)
    {
        for (int g = waves.Groups.Count - 1; g >= 0; g--)
        {
            if (Stands(waves.Groups[g].Against)) continue;
            if (waves.Focus == waves.Groups[g].Against) waves.Focus = -1;
            waves.Groups.RemoveAt(g);
            for (int n = g; n < waves.Taken.Length; n++) waves.Taken[n] = n + 1 < waves.Taken.Length ? waves.Taken[n + 1] : 0;
        }
        if (waves.Groups.Count == 0 && !IsPlanning(waves)) PlanWave(waves);
    }

    private void AddShared(ref Hash hash)
    {
        if (!IsShared || Survival is not { } waves) return;
        hash.Add((long)waves.Ready << 32 | (uint)waves.Stops);
        hash.Add((long)waves.Focus << 32 | (uint)waves.LandsAt);
        foreach (int taken in waves.Taken) hash.Add(taken);
        hash.Add(waves.Plans.Count);
        hash.Add(waves.LinedUp);
        for (int p = 0; p < Raider; p++) { hash.Add(waves.Down[p] ? 1 : 0); hash.Add(waves.Held[p]); hash.Add(waves.Gave[p]); }
    }
}
