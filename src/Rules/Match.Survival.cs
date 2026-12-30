namespace TidebreakWars.Rules;

/// <summary>How a part of a wave comes.</summary>
public enum WaveKind : byte { Land, Sea, Air }

/// <summary>One part of a wave: some units that start together and go for one player.</summary>
/// <param name="From">Where it starts: a place that the player does not see.</param>
/// <param name="Side">The side it comes from, clockwise: 0 is north, 2 east, 4 south, 6 west.</param>
/// <param name="Against">The player it goes for.</param>
/// <param name="Units">What comes, and how many of each.</param>
/// <param name="Squads">Soldiers that the hovercraft of a landing put ashore: one squad for each of so many boats.</param>
public sealed record WaveGroup(WaveKind Kind, int From, int Side, int Against, WavePart[] Units, WavePart? Squads = null)
{
    public int Count => Units.Sum(u => u.Count) + (Squads?.Count ?? 0);
}

/// <param name="Type">The unit, as a number in the catalogue.</param>
/// <param name="From">Where this kind of unit starts: the slow ones nearer than the quick ones, so that they arrive together.</param>
public sealed record WavePart(int Type, int Count, int From);

/// <summary>What a level of survival means.</summary>
/// <param name="Money">What the first wave is worth, in brine-fire.</param>
/// <param name="First">Seconds before the first wave.</param>
/// <param name="Break">Seconds between two waves.</param>
public readonly record struct SurvivalLevel(int Money, int First, int Break)
{
    public static SurvivalLevel Of(BotLevel level) => level switch
    {
        BotLevel.Easy => new(700, 270, 80),
        BotLevel.Medium => new(1150, 240, 70),
        BotLevel.Hard => new(1500, 210, 60),
        _ => new(2300, 180, 50),
    };
}

/// <summary>Where a match of survival stands.</summary>
public sealed partial class Survival
{
    /// <summary>So many waves are a victory. Then the player may go on without end.</summary>
    public const int Goal = 20;
    /// <summary>A wave is over after this time at the latest. Whoever is left of it fights on beside the next one.</summary>
    public const int Longest = 180 * Tide.TicksPerSecond;
    /// <summary>So many units of the waves are there at the same time. The others wait until there is room.</summary>
    public const int MostAtOnce = 240, MostWhenRich = 400;

    /// <summary>The number of the wave that is there, or that comes next.</summary>
    public int Wave { get; internal set; } = 1;
    /// <summary>The wave is there. Otherwise it is a break to build in.</summary>
    public bool Fights { get; internal set; }
    /// <summary>The tick in which the break ends, or the wave at the latest.</summary>
    public int Until { get; internal set; }
    /// <summary>How many waves are over.</summary>
    public int Survived { get; internal set; }
    /// <summary>The goal is reached. From then on the match can only end as a victory.</summary>
    public bool Won => Survived >= Goal;
    /// <summary>The parts of the wave that comes next or is there: everybody may know them.</summary>
    public readonly List<WaveGroup> Groups = [];
    /// <summary>Units of the waves that are still there, and those that still wait for their turn.</summary>
    public int Left { get; internal set; }
    public int Waiting { get; internal set; }

    internal readonly List<(int Type, int From, int Against, int Squad)> Coming = []; // in the order in which they start
    // For each slot, while a unit of the waves has it: whose unit it is, whom it goes for, the squad on board (or -1), and where and when it last got on.
    internal readonly int[] Id, Against, Squad, AtX, AtY, Since, Goals;
    internal Random64 Dice;
    internal int LastSide = -1;

    internal Survival(int slots, ulong seed)
    {
        (Id, Against, Squad, AtX, AtY, Since, Goals) = (new int[slots], new int[slots], new int[slots], new int[slots], new int[slots], new int[slots], new int[slots]);
        Array.Fill(Id, -1);
        Dice = new Random64(seed * 0x9E3779B97F4A7C15UL + 20);
        for (int n = 0; n < 8; n++) Dice.Next(2);
    }
}

// Survival: one player, alone or with a computer as a friend, against waves. Player 0 is the one it is about, and the
// last player of the set-up owns the waves: he has no base and no money, and the rules themselves lead his units.
//
// What ends a wave: all of it is beaten, or its time is up. Without the time one unit that hides or is stuck would stop
// the match for good, and somebody could leave a harmless one alive and build in peace. So nothing waits for anybody.
public sealed partial class Match
{
    private const int LookEvery = 2 * Tide.TicksPerSecond;
    private const int Away = 170_000;               // mm: so far from every building of the player a wave starts, or further
    private const int TooMany = 220_000;            // a wave worth more than this is more than has room at once
    private const int LookAgain = 10 * Tide.TicksPerSecond;
    private const int Travel = 62;                  // seconds that a unit needs from its start to the base
    private const int Idle = 30 * Tide.TicksPerSecond; // who gets nowhere for so long tries another way, and after twice as long he is gone
    private const int Ashore = 110_000;             // mm from its goal: here a boat puts its soldiers ashore

    /// <summary>The waves, or null in every other match.</summary>
    public Survival? Survival { get; private set; }
    private int Raider => Players.Length - 1;       // the player who owns the waves

    /// <summary>Whether a player owns the waves of a match of survival, or is led by a mission: he has no base.</summary>
    public bool IsRaider(int player) => (Setup.Survival || Setup.Isle) && player == Raider || IsBaseless(player);

    private void StartSurvival()
    {
        if (!HasBases || Players.Length < 2 || Setup.Players[Raider].Side == Setup.Players[0].Side || Setup.Players.SkipLast(1).Any(p => p.Side != Setup.Players[0].Side) || Setup.Shared && Setup.Players[Raider].Computer == null)
            throw new ArgumentException("Survival is one side with bases against the last player, who owns the waves", nameof(Setup));
        Survival = new Survival(World.X.Length, Setup.Seed);
        Survival.Until = LevelOfWaves.First * Tide.TicksPerSecond;
    }

    private SurvivalLevel LevelOfWaves => SurvivalLevel.Of(Setup.Players[Raider].Computer ?? BotLevel.Medium);

    /// <summary>What a wave is worth in brine-fire: it grows faster and faster, and every fifth is a great one.</summary>
    public int WorthOfWave(int wave)
    {
        wave = Math.Min(wave, 200);
        long worth = (long)LevelOfWaves.Money * wave * (8 + wave) / 9;
        if (IsGreat(wave)) worth = worth * 14 / 10;
        // Money without end is worth more than one factory can spend, so the waves are clearly larger, and on
        // the higher levels they grow away from him: at wave 20 it is 2.3 times on Medium, 3.0 on Hard and 3.7 on Admiral.
        if (Setup.UnlimitedMoney) worth = worth * (51 + wave * (int)(Setup.Players[Raider].Computer ?? BotLevel.Medium)) / 30;
        return (int)Math.Min(worth * ForSoMany(Math.Max(1, Defenders)) / 8, 3_000_000);
    }

    /// <summary>How large a wave is for so many defenders, in eighths of that for one. Two help each other, but with three and four the ways between them get long. Measured: docs/survival.md.</summary>
    private int ForSoMany(int defenders) => IsShared && defenders > 2 ? 6 * defenders + 5 : 9 * defenders - 1;

    public static bool IsGreat(int wave) => wave % 5 == 0;

    private int Defenders { get { int count = 0; for (int p = 0; p < Raider; p++) if (!Players[p].Out && !IsDown(p)) count++; return count; } }

    /// <summary>What the player gets when he calls the next wave now, in brine-fire: something for each second he gives away. With unlimited money: how many percent everything he has is repaired.</summary>
    public int RewardForCalling
    {
        get
        {
            if (Survival is not { Fights: false } waves) return 0;
            int seconds = Math.Max(0, waves.Until - World.Tick) / Tide.TicksPerSecond;
            if (IsShared && waves.Wave > 1) seconds = Math.Min(seconds, LevelOfWaves.Break); // a break that waits for the water is not paid for
            return Setup.UnlimitedMoney ? Math.Min(50, seconds) : seconds * (6 + Math.Min(waves.Wave, 30));
        }
    }

    /// <summary>What each defender gets for a wave of which nothing is left.</summary>
    public static int RewardForWave(int wave) => 200 + 50 * Math.Min(wave, 40);

    /// <summary>The player does not want to wait.</summary>
    private void CallWave(Command order)
    {
        if (IsShared) { CallShared(order); return; }
        if (Survival is not { Fights: false } waves || order.Player != 0 || waves.Until <= World.Tick || waves.Groups.Count == 0) return;
        PayAndCall(waves);
    }

    private void PayAndCall(Survival waves)
    {
        int reward = RewardForCalling;
        for (int p = 0; p < Raider; p++)
        {
            if (Players[p].Out) continue;
            if (!Setup.UnlimitedMoney) Players[p].Earn(reward, World.Tick, Source.Waves);
            else for (int i = 0; i < World.Count; i++) if (Owns(p, i)) World.Mend(i, reward * 100);
        }
        waves.Until = World.Tick;
    }

    /// <summary>After the goal the player may stop whenever he likes, and has won.</summary>
    private void EndSurvival(Command order)
    {
        if (IsShared) StopShared(order);
        else if (Survival is { Won: true } && order.Player == 0) Winner = Setup.Players[0].Side;
    }

    private void RunSurvival()
    {
        if (Survival is not { } waves) return;
        int tick = World.Tick;
        if (!waves.Fights)
        {
            if (IsPlanning(waves)) PlanPart(waves);
            else if (waves.Groups.Count == 0) PlanWave(waves);
            // He sees early when a part has to come from elsewhere, because he has built or looks there now.
            else if (tick % (IsShared ? LookEvery : LookAgain) == 0 && waves.Until - tick > 25 * Tide.TicksPerSecond) Refit(waves);
            if (IsShared) StartWhenAllWant(waves);
            if (tick >= waves.Until && (!IsShared || IsLinedUp(waves))) Launch(waves);
        }
        if (waves.Fights && tick % 10 == 0) Release(waves);
        if (tick % LookEvery != 0) return;
        Lead(waves);
        if (!waves.Fights) return;
        bool beaten = waves.Left == 0 && waves.Coming.Count == 0;
        if (!beaten && tick < waves.Until) return;
        waves.Survived = waves.Wave;
        if (beaten && !Setup.UnlimitedMoney) for (int p = 0; p < Raider; p++) if (!Players[p].Out) Players[p].Earn(RewardForWave(waves.Wave), tick, Source.Waves);
        if (beaten && IsShared) for (int g = 0; g < waves.Groups.Count; g++) for (int p = 0; p < Raider; p++) if ((waves.Taken[g] >> p & 1) != 0) waves.Held[p]++;
        Tell(EventKind.WaveOver, waves.Wave, beaten ? 1 : 0);
        waves.Wave++;
        waves.Fights = false;
        waves.Coming.Clear();
        waves.Waiting = 0;
        waves.Groups.Clear();
        waves.Until = tick + LevelOfWaves.Break * Tide.TicksPerSecond;
        if (TrialOf(waves.Wave) == WaveTrial.Landing) { if (HighWater(waves.Until) is >= 0 and var high) waves.Until = high; else waves.LandsAt = -waves.Wave; } // without water it is a wave like others
        PlanWave(waves);
    }

    // ---- What comes ----

    // Only while a wave is planned: the ways to each player.
    private readonly Dictionary<(int, Mover, int), (int[] Steps, int[] Reached)> _measuredWays = [];

    private void PlanWave(Survival waves)
    {
        _measuredWays.Clear();
        waves.Groups.Clear();
        if (IsShared) { PlanShared(waves); return; }
        int wave = waves.Wave, worth = WorthOfWave(wave);
        int[] targets = [.. Enumerable.Range(0, Raider).Where(p => !Players[p].Out)];
        if (targets.Length == 0) return;
        int sea = SeaPart(waves, wave), air = AirPart(wave);
        int from = wave < 4 ? 1 : wave < 10 ? 2 : 3;
        if (targets.Length > 1) from = Math.Max(from, 2);
        // Every defender gets his share, and the sides change.
        for (int n = 0, turn = waves.Dice.Next(targets.Length); n < targets.Length; n++)
        {
            int target = targets[(n + turn) % targets.Length], share = worth / targets.Length;
            int parts = Math.Max(1, (from + (n == 0 ? targets.Length - 1 : 0)) / targets.Length);
            int bombs = share * air / 100, rest = share - bombs, boats = rest * sea / 100;
            if (parts == 1 && sea is > 0 and < 100) boats = waves.Dice.Next(100) < sea ? rest : 0;
            int byLand = rest - boats, seaParts = boats == 0 ? 0 : byLand == 0 ? parts : Math.Max(1, parts * boats / rest), landParts = byLand == 0 ? 0 : Math.Max(1, parts - seaParts);
            // Who finds no way on his side comes on the other.
            for (int part = 0; part < landParts; part++) if (!AddGroup(waves, WaveKind.Land, byLand / landParts, target)) AddGroup(waves, WaveKind.Sea, byLand / landParts, target);
            for (int part = 0; part < seaParts; part++) if (!AddGroup(waves, WaveKind.Sea, boats / seaParts, target)) AddGroup(waves, WaveKind.Land, boats / seaParts, target);
            if (bombs > 0 && !AddGroup(waves, WaveKind.Air, bombs, target)) AddGroup(waves, WaveKind.Land, bombs, target);
        }
        ComeInSight(waves);
        _measuredWays.Clear();
    }

    /// <summary>The sea decides who comes: tanks over the dry ground, boats over the high sea. While it moves, both. In percent.</summary>
    private int SeaPart(Survival waves, int wave)
    {
        int sea = Map.Clock.Phase(waves.Until + 40 * Tide.TicksPerSecond) switch { TidePhase.Ebb => 0, TidePhase.Flood => 85, _ => 50 };
        return IsGreat(wave) ? Math.Clamp(sea, 30, 70) : sea;
    }

    private static int AirPart(int wave) => wave >= 5 && (wave % 3 == 0 || wave > 12 && wave % 3 == 1) ? 22 : 0;

    /// <summary>Everything around him is in sight or built up. Then it comes from where he sees it, and at least through the air.</summary>
    private void ComeInSight(Survival waves)
    {
        if (waves.Groups.Count > 0) return;
        int worth = WorthOfWave(waves.Wave), target = Enumerable.Range(0, Raider).FirstOrDefault(p => !Players[p].Out && HeartOf(p) >= 0, 0);
        _anywhere = true;
        if (!AddGroup(waves, WaveKind.Land, worth, target) && !AddGroup(waves, WaveKind.Sea, worth, target)) AddGroup(waves, WaveKind.Air, worth, target);
        _anywhere = false;
    }

    // Only while a wave is planned: it may start in sight and near buildings.
    private bool _anywhere;

    /// <summary>What a part of a wave is made of: the unit, from which wave on it comes, and its share of the money.</summary>
    private static readonly (Role Role, int From, int Share)[] _byLand = [(Role.Rifles, 1, 30), (Role.Raider, 1, 25), (Role.Rockets, 2, 20), (Role.Warrior, 3, 20), (Role.Tank, 4, 45), (Role.Vehicle, 5, 25), (Role.Artillery, 7, 15), (Role.Flak, 8, 10), (Role.Missile, 9, 15), (Role.Support, 11, 5)];
    private static readonly (Role Role, int From, int Share)[] _bySea = [(Role.Raider, 1, 70), (Role.Vessel, 3, 25), (Role.Warship, 5, 30), (Role.Submarine, 12, 8)];
    private static readonly (Role Role, int From, int Share)[] _byAir = [(Role.Drone, 1, 40), (Role.Bomber, 6, 60), (Role.Flyer, 8, 45)];

    /// <summary>What the waves have for a role. A country whose own raider drives on wheels lands with the hovercraft of its union.</summary>
    private int Comes(Role role, WaveKind kind)
    {
        if (role is Role.Warrior or Role.Vehicle or Role.Vessel or Role.Flyer) return InTurn(role, Survival!.Wave);
        int type = Own(Raider, role);
        if (kind != WaveKind.Sea || type < 0 || World.Types[type].Mover is Mover.Hover or Mover.Ship) return type;
        type = World.Types.Find(Setup.Players[Raider].Union == Union.Nato ? "nato" : "soviet", role);
        return type >= 0 && World.Types[type].Mover is Mover.Hover or Mover.Ship ? type : -1;
    }

    /// <summary>Each wave brings another one of the warriors, the vehicles, the ships and the new aircraft that fight: its country's own comes as often as those of the union. Dear ships come later.</summary>
    internal int InTurn(Role role, int wave)
    {
        UnitType[] fighters = [.. World.Types.All.Where(t => t.Role == role && t.Damage > 0 && (role != Role.Vessel || t.Prefers[(int)Armour.Heavy] > 0 && t.Cost <= wave * 300) && IsFor(Raider, t.Index))];
        int turn = role == Role.Flyer ? wave / 3 + wave % 3 : wave; // aircraft come in every third wave, and with three kinds it would always be the same one
        return fighters.Length == 0 ? -1 : fighters[turn % fighters.Length].Index;
    }

    private bool AddGroup(Survival waves, WaveKind kind, int money, int target)
    {
        (Role Role, int From, int Share)[] list = kind switch { WaveKind.Land => _byLand, WaveKind.Sea => _bySea, _ => _byAir };
        var kinds = new List<(UnitType Type, int Share)>();
        foreach ((Role role, int from, int share) in list)
            if (waves.Wave >= from && Comes(role, kind) is >= 0 and var type && !IsForbidden(type) && (World.Types[type].Mover == Mover.Air) == (kind == WaveKind.Air)) kinds.Add((World.Types[type], share));
        if (kinds.Count == 0) return false;
        // More than has room at once: then it brings the dear ones and not a crowd of riflemen that never gets there.
        if (WorthOfWave(waves.Wave) > TooMany) for (int k = 0; k < kinds.Count; k++) kinds[k] = (kinds[k].Type, kinds[k].Share * kinds[k].Type.Cost / 100);
        Entries entries = FindEntries(waves, kind, target, kinds.Select(k => k.Type));
        kinds.RemoveAll(k => !entries.Places.ContainsKey(k.Type.Index));
        if (kinds.Count == 0) return false;
        int all = kinds.Sum(k => k.Share), left = money;
        UnitType? squad = kind == WaveKind.Sea && Own(Raider, waves.Wave % 2 == 0 ? Role.Rockets : Role.Rifles) is >= 0 and var foot && !IsForbidden(foot) ? World.Types[foot] : null;
        var units = new List<WavePart>();
        int boats = 0;
        // The dearest first: what is left over goes to the cheaper ones, so that nothing is lost by rounding.
        foreach ((UnitType type, int share) in kinds.OrderByDescending(k => k.Type.Cost).ThenBy(k => k.Type.Index))
        {
            bool carries = squad != null && type.Mover == Mover.Hover;
            int each = type.Cost + (carries ? squad!.Cost : 0), count = (int)Math.Min(left, (long)money * share / all + each / 2) / each;
            if (type == kinds.MinBy(k => k.Type.Cost).Type) count = Math.Max(units.Count == 0 ? 1 : 0, Math.Min((left + each / 2) / each, count * 3));
            if (type.Single) count = Math.Min(count, 1 + waves.Wave / 20); // a land battleship is an event and no crowd
            if (count <= 0) continue;
            left -= count * each;
            if (carries) boats += count;
            units.Add(new WavePart(type.Index, count, entries.Places[type.Index]));
        }
        waves.Groups.Add(new WaveGroup(kind, units[0].From, entries.Side, target, [.. units], boats > 0 ? new WavePart(squad!.Index, boats, units[0].From) : null));
        waves.LastSide = entries.Side;
        return true;
    }

    // ---- Where it comes from ----

    private readonly record struct Entries(int Side, Dictionary<int, int> Places);

    /// <summary>The side of a place as seen from another: 0 is north, 2 east, and so on.</summary>
    private int SideFrom(int cell, int middle)
    {
        long x = cell % Map.Width - middle % Map.Width, y = cell / Map.Width - middle / Map.Width;
        long ax = Math.Abs(x), ay = Math.Abs(y);
        bool slant = ax * 1000 > ay * 414 && ay * 1000 > ax * 414;
        return slant ? y < 0 ? x > 0 ? 1 : 7 : x > 0 ? 3 : 5 : ay >= ax ? y < 0 ? 0 : 4 : x > 0 ? 2 : 6;
    }

    /// <summary>The middle of what a player has: his command structure, or the oldest building that makes something. With nothing left but a base vehicle it is that one: nobody hides from the waves by folding up.</summary>
    private int HeartOf(int player)
    {
        int best = -1;
        for (int i = 0; i < World.Count; i++)
        {
            if (!Owns(player, i) || !TypeAt(i).IsCore) continue;
            bool command = TypeAt(i).Role == Role.Command, was = best >= 0 && TypeAt(best).Role == Role.Command;
            if (best < 0 || command && !was || command == was && World.Born[i] < World.Born[best]) best = i;
        }
        for (int i = 0; best < 0 && i < World.Count; i++) if (Owns(player, i) && TypeAt(i).Role == Role.BaseVehicle && !World.IsAboard(i)) best = i;
        return best;
    }

    private List<int> Walls() { var walls = new List<int>(); for (int i = 0; i < World.Count; i++) if (World.Alive[i] && World.Kind[i] == Mover.Fixed && World.Player[i] < Raider) walls.Add(i); return walls; }

    /// <summary>
    /// Looks for places from which each type gets to a player: on open ground at that tide, out of sight, and about as far
    /// away as it drives in a minute. All start on the same side, and that is another one than last time when there is a choice.
    /// </summary>
    private Entries FindEntries(Survival waves, WaveKind kind, int target, IEnumerable<UnitType> kinds)
    {
        int heart = HeartOf(target);
        if (heart < 0) return new(0, []);
        int middle = World.CellOf(heart), turn = waves.Dice.Next(8), start = waves.Until;
        List<int> walls = Walls();
        UnitType[] types = [.. kinds];
        var places = new Dictionary<int, int>[8];
        for (int side = 0; side < 8; side++) places[side] = [];
        foreach (UnitType type in types)
        {
            int speed = World.SpeedOf(Raider, type.Index) * Tide.TicksPerSecond / 1000, want = Math.Max(210, speed * Travel); // m
            if (type.Mover == Mover.Air)
            {
                want = Math.Min(want, 600);
                for (int side = 0; side < 8; side++)
                {
                    (int wx, int wy) = _ways[side];
                    int x = Math.Clamp(middle % Map.Width + wx * want * 1000 / Map.CellSize, 2, Map.Wide - 3), y = Math.Clamp(middle / Map.Width + wy * want * 1000 / Map.CellSize, 2, Map.High - 3), cell = y * Map.Width + x;
                    if (IsFarFrom(walls, cell, Away) && SideFrom(cell, middle) == side) places[side][type.Index] = cell;
                }
                continue;
            }
            // The same for all parts of a wave, so it is measured once. Ships differ in how far they shoot.
            var key = (target, type.Mover, type.Mover == Mover.Ship ? type.Index : -1);
            if (!_measuredWays.TryGetValue(key, out var way)) _measuredWays[key] = way = StepsTo(type, target, start, 260);
            bool boat = kind == WaveKind.Sea; // ships too: they float where tanks still wade
            // For each side the place whose way is nearest to the wanted length.
            var off = new int[8];
            Array.Fill(off, int.MaxValue);
            foreach (int cell in way.Reached)
            {
                int far = way.Steps[cell] * 2 * Map.CellSize * 4 / 5 / 1000;
                if (far < want / 2 || !Map.CanPark(type.Mover, cell)) continue;
                if (boat && !Map.IsClosed(Mover.Land, cell, start)) continue; // a landing begins on the water
                int side = SideFrom(cell, middle), wrong = Math.Abs(far - want);
                if (wrong >= off[side] || type.Mover == Mover.Land && Map.UntilClosed(Mover.Land, cell, start) < 60 * Tide.TicksPerSecond || !IsHidden(walls, cell)) continue;
                (off[side], places[side][type.Index]) = (wrong, cell);
            }
        }
        int best = -1, most = 0;
        for (int n = 0; n < 8; n++)
        {
            int side = (n + turn) % 8, worth = places[side].Count * 100 - (side == waves.LastSide ? 60 : 0) - (waves.Groups.Any(g => g.Side == side && g.Against == target) ? 60 : 0);
            if (side == _named && places[side].Count > 0) worth = int.MaxValue;
            if (worth > most) (most, best) = (worth, side);
        }
        return best < 0 ? new(0, []) : new(best, places[best]);
    }

    // Only while a part looks for another place: the side that the player was told. It stays, as long as anything of it can start there: he has built for it.
    private int _named = -1;

    private static readonly (int X, int Y)[] _ways = [(0, -1), (1, -1), (1, 0), (1, 1), (0, 1), (-1, 1), (-1, 0), (-1, -1)];

    private bool IsHidden(List<int> walls, int cell) => _anywhere || !(World.Views.Count > 0 && World.Views[Setup.Players[0].Side].Sees(cell)) && IsFarFrom(walls, cell, Away);

    private bool IsFarFrom(List<int> walls, int cell, long far)
    {
        if (_anywhere) return true;
        foreach (int i in walls) if (Map.Between(cell, World.CellOf(i)) < far * far) return false;
        return true;
    }

    /// <summary>For each cell from which a type gets to a player at a tick without waiting for the sea: how many steps of two cells the way is long, and all those cells. Every second cell is enough, and four times as quick.</summary>
    private (int[] Steps, int[] Reached) StepsTo(UnitType type, int player, int start, int most)
    {
        var steps = new int[Map.Cells];
        var queue = new List<int>();
        Mover mover = type.Mover;
        int reach = mover == Mover.Ship ? World.RangeOf(Raider, type.Index) * 7 / 10 / Map.CellSize : 0;
        int heart = HeartOf(player);
        for (int i = 0; i < World.Count; i++)
        {
            // Tanks go for the heart. Ships go where they can hit something that is not alone at sea.
            if (!Owns(player, i) || World.Kind[i] != Mover.Fixed && i != heart || mover != Mover.Ship && i != heart) continue;
            foreach (int cell in Map.Under(TypeAt(i), World.CellOf(i), mover == Mover.Ship ? reach : 4))
                if (Map.InGrid(cell) && (cell % Map.Width & 1) == 0 && (cell / Map.Width & 1) == 0 && steps[cell] == 0 && IsOpen(cell)) { steps[cell] = 1; queue.Add(cell); }
        }
        for (int at = 0; at < queue.Count; at++)
        {
            int here = queue[at];
            if (steps[here] >= most) break;
            foreach (int step in (ReadOnlySpan<int>)[-1, 1, -Map.Width, Map.Width])
            {
                // The unit comes the other way: from next to here.
                int next = here + 2 * step, between = here + step;
                if (!Map.InGrid(next) || steps[next] > 0 || Math.Abs(next % Map.Width - here % Map.Width) > 2 || !IsOpen(next) || !IsOpen(between) || !Map.CanStep(mover, next, between) || !Map.CanStep(mover, between, here)) continue;
                steps[next] = steps[here] + 1;
                queue.Add(next);
            }
        }
        return (steps, [.. queue]);

        bool IsOpen(int cell) => Map.Has(cell) && !Map.IsBlocked(cell) && !Map.IsBarred(mover, cell) && (mover is Mover.Foot or Mover.Hover ? !Map.IsClosed(mover == Mover.Foot ? Mover.Hover : mover, cell, start)
            : !Map.IsClosed(mover, cell, start) && Map.UntilClosed(mover, cell, start) > Math.Min(80, Travel + 10) * Tide.TicksPerSecond);
    }

    // ---- The wave comes ----

    /// <summary>Parts that cannot start any more where they were planned get another place.</summary>
    private void Refit(Survival waves)
    {
        List<int> walls = Walls();
        for (int n = 0; n < waves.Groups.Count; n++) if (RefitGroup(waves, n, walls) && IsShared) break; // the next one in two seconds: it is long work
        _measuredWays.Clear();
    }

    /// <summary>One part of the wave comes from elsewhere if its place does not fit any more.</summary>
    private bool RefitGroup(Survival waves, int n, List<int> walls)
    {
        WaveGroup group = waves.Groups[n];
        bool fits = !Players[group.Against].Out && (!IsShared || Stands(group.Against)) && group.Units.All(u => World.Types[u.Type].Mover == Mover.Air ? IsFarFrom(walls, u.From, Away) : IsHidden(walls, u.From) && !IsWatched(u.From) && StillOpen(World.Types[u.Type], u.From, waves.Until));
        if (fits) return false;
        waves.Groups.RemoveAt(n);
        int worth = group.Units.Sum(u => World.Types[u.Type].Cost * u.Count) + (group.Squads is { } squads ? World.Types[squads.Type].Cost * squads.Count : 0);
        int target = Players[group.Against].Out || IsShared && !Stands(group.Against) ? Another(group.Against) : group.Against;
        WaveKind other = group.Kind == WaveKind.Land ? WaveKind.Sea : WaveKind.Land;
        // Nothing at all is hidden from him: then it comes from where it was planned.
        _named = target == group.Against ? group.Side : -1;
        if (!AddGroup(waves, group.Kind, worth, target) && !AddGroup(waves, other, worth, target)) waves.Groups.Add(group);
        _named = -1;
        WaveGroup now = waves.Groups[^1];
        waves.Groups.RemoveAt(waves.Groups.Count - 1);
        waves.Groups.Insert(n, now);
        return true;
    }

    private void Launch(Survival waves)
    {
        // It was planned a while ago. The player may have built there meanwhile, or called it at another tide: then it starts elsewhere.
        // With several people the parts have had their look one after the other, in the ticks before.
        waves.Until = World.Tick;
        if (!IsShared) Refit(waves);
        waves.Coming.Clear();
        // One of each kind in turn, so that a part of the wave is never only slow or only quick ones.
        var left = waves.Groups.Select(g => g.Units.Select(u => u.Count).ToArray()).ToArray();
        for (bool more = true; more;)
        {
            more = false;
            for (int g = 0; g < left.Length; g++)
                for (int u = 0; u < left[g].Length; u++)
                {
                    if (left[g][u] == 0) continue;
                    left[g][u]--;
                    more = true;
                    WaveGroup group = waves.Groups[g];
                    bool carries = group.Squads != null && World.Types[group.Units[u].Type].Mover == Mover.Hover;
                    waves.Coming.Add((group.Units[u].Type, group.Units[u].From, group.Against, carries ? group.Squads!.Type : -1));
                }
        }
        CallGiant(waves);
        waves.Fights = true;
        waves.Until = World.Tick + Survival.Longest;
        Tell(EventKind.WaveCame, waves.Wave, waves.Coming.Count);
    }

    private bool StillOpen(UnitType type, int cell, int start) => type.Mover is Mover.Foot || !Map.IsClosed(type.Mover, cell, start) && (type.Mover != Mover.Land || Map.UntilClosed(Mover.Land, cell, start) > 60 * Tide.TicksPerSecond);

    /// <summary>Whether somebody of the defenders is near a place: nobody wants to start in front of his guns.</summary>
    private bool IsWatched(int cell)
    {
        for (int i = 0; i < World.Count; i++) if (World.Alive[i] && World.Player[i] < Raider && TypeAt(i).Damage > 0 && Map.Between(cell, World.CellOf(i)) < 110_000L * 110_000) return true;
        return false;
    }

    /// <summary>With several persons the units of a wave stand in several places, so there is room for more.</summary>
    private int MostOfWaves => Survival.MostAtOnce + (IsShared ? 60 * Math.Max(0, Raider - 2) : 0);

    /// <summary>Some units of the wave start, twice a second, as long as there is room.</summary>
    private void Release(Survival waves)
    {
        int room = Math.Min(Setup.UnlimitedMoney ? Math.Min(12, Survival.MostWhenRich - waves.Left) : Math.Min(6, MostOfWaves - waves.Left), World.FreeSlots - KeptForBuildings), done = 0;
        for (; done < room && done < waves.Coming.Count; done++)
        {
            (int type, int from, int against, int squad) = waves.Coming[done];
            Enter(waves, type, from, against, squad);
        }
        waves.Coming.RemoveRange(0, done);
        waves.Waiting = waves.Coming.Count;
    }

    private void Enter(Survival waves, int type, int from, int against, int squad)
    {
        int i = World.Add(type, (byte)Raider, from);
        if (i < 0) return;
        waves.Left++;
        Players[Raider].Earn(TypeAt(i).Cost, World.Tick, Source.Waves); // what the waves have cost him: the result compares it
        // Late waves are old hands.
        World.Rank[i] = Math.Clamp(Math.Max((waves.Wave - 12) / 5, WorthOfWave(waves.Wave) / 150_000), 0, World.Ranks);
        World.Auto[i] = true;
        (waves.Id[i], waves.Against[i], waves.Squad[i], waves.AtX[i], waves.AtY[i], waves.Since[i], waves.Goals[i]) = (World.IdOf(i), against, squad, World.X[i], World.Y[i], World.Tick, -1);
        Send(waves, i, other: false);
    }

    // ---- How it is led ----

    /// <summary>Every two seconds: who has nothing to do gets a goal, boats put their soldiers ashore, and nobody stands around for ever.</summary>
    private void Lead(Survival waves)
    {
        waves.Left = World.Breakups.Count(ship => ship.Player == Raider);
        int tick = World.Tick, count = World.Count;
        // Parts of a ship that broke, and boats that have lost their mother, go on for the wave.
        for (int i = 0; i < count; i++)
            if (World.Alive[i] && World.Player[i] == Raider && waves.Id[i] != World.IdOf(i) && TypeAt(i) is { IsFree: true, IsSnare: false } && World.NativeOf(i) == Raider && !World.IsCopy(i) && World.KeeperOf(i) < 0)
                (waves.Id[i], waves.Against[i], waves.Squad[i], waves.AtX[i], waves.AtY[i], waves.Since[i], waves.Goals[i]) = (World.IdOf(i), Another(0), -1, World.X[i], World.Y[i], tick, -1);
        for (int i = 0; i < count; i++)
        {
            if (!World.Alive[i] || World.Player[i] != Raider || waves.Id[i] != World.IdOf(i)) continue;
            waves.Left++;
            if (waves.Squad[i] >= 0) LandSquad(waves, i);
            UnitType type = TypeAt(i);
            // A jet without bombs flies away over the edge of the map. It has no field here.
            if (type.Jet && World.Ammo[i] == 0 && type.Ammo > 0)
            {
                bool gone = World.X[i] < 12_000 || World.Y[i] < 12_000 || World.X[i] > (Map.Wide - 6) * Map.CellSize || World.Y[i] > (Map.High - 6) * Map.CellSize;
                if (gone) Withdraw(waves, i);
                else if (World.Order[i] != OrderKind.Move) World.Give(new Command((byte)Raider, OrderKind.Move, Edge(i), -1, [World.IdOf(i)]));
                continue;
            }
            long dx = World.X[i] - waves.AtX[i], dy = World.Y[i] - waves.AtY[i];
            if (World.IsFighting(i) || !type.Jet && dx * dx + dy * dy > 15_000L * 15_000) (waves.AtX[i], waves.AtY[i], waves.Since[i]) = (World.X[i], World.Y[i], tick);
            int still = tick - waves.Since[i];
            if (still > 2 * Idle) { Withdraw(waves, i); continue; }
            bool lost = waves.Goals[i] >= 0 && World.SlotOf(waves.Goals[i]) < 0 || waves.Goals[i] >= 0 && World.SlotOf(waves.Goals[i]) is var goal && !World.Alive[goal];
            if (lost && World.Aim[i] < 0 || World.Order[i] == OrderKind.None && World.Aim[i] < 0) Send(waves, i, other: false);
            else if (still >= Idle && still < Idle + LookEvery) Send(waves, i, other: true);
        }
    }

    /// <summary>The nearest edge of the map.</summary>
    private int Edge(int i)
    {
        int x = World.X[i] / Map.CellSize, y = World.Y[i] / Map.CellSize, right = Map.Wide - 1 - x, down = Map.High - 1 - y, least = Math.Min(Math.Min(x, y), Math.Min(right, down));
        return least == x ? y * Map.Width : least == y ? x : least == right ? y * Map.Width + Map.Wide - 1 : (Map.High - 1) * Map.Width + x;
    }

    /// <summary>A unit that can do no more leaves. Nobody gets a rank for it.</summary>
    private void Withdraw(Survival waves, int i)
    {
        waves.Left--;
        waves.Id[i] = -1;
        // Nobody shall see it vanish: in sight its crew blows it up.
        World.Remove(i, World.IsSeenByEnemy(i) && !TypeAt(i).Jet ? EventKind.Destroyed : EventKind.Withdrew);
    }

    /// <summary>Whom the units go for that were meant for somebody who has no base any more: the player, or with several persons whoever stands nearest to him.</summary>
    private int Another(int fallen)
    {
        if (!IsShared) return 0;
        int best = 0;
        long least = long.MaxValue;
        for (int p = 0; p < Raider; p++) if (HeartOf(p) is >= 0 and var heart && !Players[p].Out && Map.Between(Map.Home(World.StartOf(fallen), Mover.Land), World.CellOf(heart)) is var far && far < least) (least, best) = (far, p);
        return best;
    }

    /// <summary>Gives a unit the next building to go for: mostly the heart of the base, and what is near its way.</summary>
    /// <param name="other">It got nowhere: something else, wherever that is.</param>
    private void Send(Survival waves, int i, bool other)
    {
        int against = waves.Against[i];
        if (Players[against].Out || HeartOf(against) < 0) waves.Against[i] = against = Another(against);
        UnitType type = TypeAt(i);
        int before = World.SlotOf(waves.Goals[i]), best = -1;
        long least = long.MaxValue;
        for (int b = 0; b < World.Count; b++)
        {
            if (!World.Alive[b] || World.Kind[b] != Mover.Fixed || World.Player[b] >= Raider || other && b == before) continue;
            UnitType wall = TypeAt(b);
            // Metres of way. What makes something is worth a longer one, and so is the own target.
            long worth = Numbers.Sqrt(World.DistanceBetween(i, b)) / 1000;
            if (World.Player[b] != against) worth += 1500;
            if (wall.OnVent) worth += 60 + World.IdOf(i) % 4 * 40; // some go for the vents
            if (type.Jet) worth = worth / 4 + waves.Dice.Next(120) - (wall.Role is Role.Power or Role.Extractor or Role.Tech ? 60 : 0);
            else if (!wall.IsCore) worth += 60;
            if (worth >= least || type.Mover == Mover.Ship && WaterNear(i, b) < 0) continue;
            (least, best) = (worth, b);
        }
        if (best < 0 && HeartOf(against) is >= 0 and var heart && World.Kind[heart] != Mover.Fixed && !(other && heart == before) && (type.Mover != Mover.Ship || WaterNear(i, heart) >= 0)) best = heart; // only his base vehicle is left
        if (best < 0) { waves.Goals[i] = -1; return; } // its time runs, and then it leaves
        waves.Goals[i] = World.IdOf(best);
        int cell = type.Mover == Mover.Ship ? WaterNear(i, best) : World.CellOf(best);
        World.Give(new Command((byte)Raider, OrderKind.AttackMove, cell, -1, [World.IdOf(i)]));
    }

    /// <summary>The nearest water to a ship from which it hits a building, or -1.</summary>
    private int WaterNear(int ship, int building)
    {
        int reach = World.RangeOf(ship) * 7 / 10 / Map.CellSize, middle = World.CellOf(building), region = Map.Region(Mover.Ship, World.CellOf(ship)), best = -1;
        long least = long.MaxValue;
        for (int y = -reach; y <= reach; y += 4)
            for (int x = -reach; x <= reach; x += 4)
            {
                int cx = middle % Map.Width + x, cy = middle / Map.Width + y, cell = cy * Map.Width + cx;
                if (x * x + y * y > reach * reach || (uint)cx >= (uint)Map.Wide || (uint)cy >= (uint)Map.High || Map.Region(Mover.Ship, cell) != region || Map.IsClosed(Mover.Ship, cell, World.Tick) || !Map.CanPark(Mover.Ship, cell)) continue;
                long far = Map.Between(cell, World.CellOf(ship));
                if (far < least) (least, best) = (far, cell);
            }
        return best;
    }

    private void LandSquad(Survival waves, int boat)
    {
        int here = World.CellOf(boat);
        if (World.SlotOf(waves.Goals[boat]) is not (>= 0 and var goal) || World.DistanceBetween(boat, goal) > (long)Ashore * Ashore || Map.IsClosed(Mover.Land, here, World.Tick) || Map.IsBarred(Mover.Foot, here)) return;
        int squad = waves.Squad[boat];
        waves.Squad[boat] = -1;
        if (World.FreeSlots > KeptForBuildings) Enter(waves, squad, here, waves.Against[boat], -1);
    }

    /// <summary>The player has lost his last building that makes something: then it is over, whatever a friend still has. It is his match.</summary>
    private void EndOfSurvival()
    {
        if (IsShared) { EndOfShared(Survival!); return; }
        if (HasCore(0)) return;
        Players[0].Out = true;
        Winner = Setup.Players[Survival!.Won ? 0 : Raider].Side;
    }

    /// <summary>A friend who falls in a break makes the next wave smaller, so it is planned again.</summary>
    private void HandOverInSurvival()
    {
        if (IsShared) return;
        int before = Defenders;
        HandOver();
        if (Defenders < before && !Survival!.Fights) PlanWave(Survival);
    }

    private void AddSurvival(ref Hash hash)
    {
        if (Survival is not { } waves) return;
        foreach (int number in (ReadOnlySpan<int>)[waves.Wave, waves.Fights ? 1 : 0, waves.Until, waves.Survived, waves.Left, waves.LastSide, waves.Coming.Count, waves.Groups.Count]) hash.Add(number);
        hash.Add((long)waves.Dice.State);
        foreach (WaveGroup group in waves.Groups) { hash.Add(group.From); hash.Add(group.Count); }
        AddShared(ref hash);
        for (int i = 0; i < World.Count; i++) if (World.Alive[i] && World.Player[i] == Raider) { hash.Add(waves.Goals[i]); hash.Add(waves.Since[i]); hash.Add(waves.Squad[i]); }
    }
}
