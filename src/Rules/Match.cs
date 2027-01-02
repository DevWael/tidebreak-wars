namespace TidebreakWars.Rules;

/// <summary>
/// A match. With bases (Match.Bases.cs) each side builds, earns and tries to destroy the other's base. Without them it
/// is the race of stage 2: vents lie on the flats: dry land at Ebb, sea at Flood. A held vent earns a point a
/// second, and the first side to reach the limit wins. Fresh units arrive every half minute for every player.
/// </summary>
public sealed partial class Match
{
    private Map Map => World.Map;
    public const int VentRadius = 16_000;           // mm
    public const int CaptureTime = 6 * Tide.TicksPerSecond;
    public const int ReinforceEvery = 30 * Tide.TicksPerSecond;
    public const int ArmyLimit = 36;                // only here, where units are free. Whoever pays for his army may have as many as he likes
    /// <summary>What a match with bases has room for, units and buildings of all players together. Nobody should ever get there; if so, factories wait.</summary>
    public const int MostThings = 4000;
    private const int KeptForBuildings = 100;
    public const int LimitStep = 6;                 // the army limit moves with the size of the waves
    // Every reinforcement wave has the same units for every player.
    private static readonly string[] Units = ["halberd", "skiff-lancer", "lamplighter"];
    private static readonly int[] Wave = [0, 0, 1, 2], Start = [10, 6, 5]; // Units in each wave, and how many of each at the start

    public readonly MatchSetup Setup;
    public readonly World World;
    /// <summary>The side that holds each vent of the map, or -1.</summary>
    public readonly int[] Owner;
    /// <summary>The side that has brought a vent as far as Capture says: whoever comes next has to undo that first. -1 when nobody was there yet.</summary>
    public readonly int[] Taker;
    /// <summary>How far each vent is captured by its Taker, from 0 to CaptureTime.</summary>
    public readonly int[] Capture;
    public readonly bool[] Contested;
    public readonly int[] Points;      // of each side, in ticks: 20 are one point
    public readonly int[] VentsTaken;
    public readonly List<(int Tick, Command Command)> Log = [];
    public int Winner { get; private set; } = -1;
    public int LeadChanges { get; private set; }
    public IReadOnlyList<Bot> Bots => _bots;
    internal Roads Roads { get; private set; } = null!;
    private readonly List<Bot> _bots = [];
    private readonly List<Builder> _builders = []; // the computer players of a match with bases
    private readonly List<PowerMind> _minds = [];  // how they deal with weapons of mass destruction
    private int _leader = -1;
    private readonly int _first;                   // the player who is served first: the seed decides, so no side has the edge
    private readonly int[] _extra;                  // units more or fewer in each wave, for each player
    private readonly int[] _types;                 // Units, as numbers in the catalogue

    public int PointsToWin => Setup.PointsToWin;
    /// <summary>The place of a player in the order in which they are served. Computer players draw their dice by it, not by their number.</summary>
    internal int TurnOf(int player) => (player - _first + Players.Length) % Players.Length;

    /// <param name="replay">The orders of the computer players come from a log, so nobody thinks for them.</param>
    /// <param name="types">Another table of units, for tests and experiments.</param>
    public Match(MatchSetup setup, bool replay = false, Catalogue? types = null)
    {
        Setup = setup;
        Players = [.. setup.Players.Select(p => new PlayerState(UnlimitedMoney ? Plenty : setup.StartMoney, p.BonusIn(setup.Mode)))];
        var map = new Map(setup.Map, setup.Seed, setup.Mode, setup.Sea);
        if (MissionPlan.Find(setup.Mission) is { SeaFrom: > 0 } begins) map.Clock.Begin(begins.SeaFrom); else if (setup.SeaFrom > 0) map.Clock.Begin(setup.SeaFrom);
        _firstStrikeAt = AfterHighWater(map.Clock);
        World = new World(setup.Seed, HasBases ? MostThings : setup.Players.Length > 6 ? 800 : 500, HasBases ? WorldSettings.WithBases : WorldSettings.Match, types, [.. setup.Players.Select(p => p.Side)], map, [.. Players.Select(p => p.Bonus)], Seating.Deal(setup, map.Plan)) { Sky = new WeatherClock(setup.Weather, setup.Seed, map.Plan.Id), Day = new DayClock(setup.Hour) };
        World.MoneyIsFree = UnlimitedMoney;
        if (MissionPlan != null) Array.Fill(World.Wits, Wit.All & ~(Wit.Passes | Wit.Room | Wit.Musters | Wit.HelpsFar | Wit.Shelters | Wit.LeavesFire | (MissionPlan.IsSharp ? Wit.Queues : 0))); // missions are laid out by hand, and some became harder with it: docs/battle-look.md, docs/player.md, docs/veteran.md
        if (MissionPlan is { } laid)
        {
            // Whom the story moves goes right to where the story says, and so does everybody in a sharp battle. Where something has to be brought to a
            // place, ships of people do not spread out either: The Last One Home counts the boats within 38 m of its quay. In The Stove for two
            // (Tight) faultless pilots lost 4 of 24 plays on Medium when vehicles found themselves room, and none before. docs/drills.md
            bool brings = laid.Goals.Any(g => g.Need != null || g.Carry != null);
            for (int p = 0; p < Players.Length; p++)
            {
                bool person = !laid.IsSharp && (p == 0 || p == laid.Friend);
                if (!person || brings) World.Wits[p] &= ~Wit.Berths;
                if (!person || laid.Tight) World.Wits[p] &= ~Wit.Parks;
            }
        }
        for (int p = 0; p < Players.Length; p++) if (setup.Players[p].Computer != null) (World.Wits[p], Players[p].Purse) = (World.Wits[p] & ~(Wit.Closes | Wit.Insists | Wit.Lands), Purse.Everybody); // the first two cost computers matches on Storm Coast: docs/arrive-together.md
        int vents = World.Map.Vents.Length;
        (Owner, Taker, Capture, Contested) = (new int[vents], new int[vents], new int[vents], new bool[vents]);
        Array.Fill(Owner, -1);
        Array.Fill(Taker, -1);
        (Points, VentsTaken) = (new int[World.Sides], new int[World.Sides]);
        _debt = new int[World.X.Length];
        _oilShare = new int[World.X.Length];
        // A weaker or stronger wave, as the menu says: Easy gets a tank less and may have 30 units, Admiral a unit more and 42.
        _extra = [.. setup.Players.Select(p => p.Computer is { } level ? Skill.Of(level).Extra : 0)];
        _types = [.. Units.Select(World.Types.Find)];
        Extractors = new int[vents];
        Fields = new int[World.Map.Salvage.Length];
        Array.Fill(Extractors, -1);
        Array.Fill(Fields, FieldFull);
        LayLandmarks();
        LayGold();
        LayHarbour();
        WakeLand();
        int drawn = World.Random(setup.Players.Length);
        _first = setup.First ?? drawn;
        if (setup.Survival) StartSurvival();
        if (setup.Isle) StartIsle();
        if (setup.Mission != null) BeginMission();
        if (MissionPlan?.Isle != null) StartIsle();
        StartBoons();
        if (HasBases) { StartBases(); StartAids(); }
        else for (int kind = 0; kind < Start.Length; kind++)
            for (int n = 0; n < Start[kind]; n++)
                for (int p = 0; p < setup.Players.Length; p++) Add(kind, (byte)((_first + p) % setup.Players.Length));
        if (Mission != null) StartMission();
        World.OpenEyes(setup.MapKnown, light: !HasBases);
        if (HasBases) OpenAidEyes();
        if (HasBases)
        {
            if (!replay) for (byte player = 0; player < setup.Players.Length; player++) if (setup.Players[player].Computer is { } level && !IsRaider(player)) { _builders.Add(new Builder(this, player, level, setup.Seed)); _minds.Add(new PowerMind(this, player, level, setup.Seed)); if (HasBoons) _boonMinds.Add(new BoonMind(this, player, level, setup.Seed)); }
            return;
        }
        // Among friends a computer may have to lead an army later. Made only then, its ways would go along with every state: 73 MB on a large coast, and nobody could ever come back.
        if (replay || setup.Players.Count(p => p.Computer == null) is var persons && persons == setup.Players.Length && persons < 2) return;
        Roads = new Roads(World.Map);
        for (byte player = 0; player < setup.Players.Length; player++)
            if (setup.Players[player].Computer is { } level) _bots.Add(new Bot(this, player, level, setup.Seed));
    }

    public void Give(Command command)
    {
        if (Diverted?.Invoke(this, command) == true) return;
        Log.Add((World.Tick, command));
        if (command.Kind == OrderKind.Draw) { _drawn.Add(command); return; }
        if (command.Kind == OrderKind.GiveUp) { _giving.Add(command.Player); return; }
        if (IsForBase(command.Kind)) { _baseOrders.Add(command); return; }
        ForgetSettlers(command);
        TellTrucks(command);
        World.Give(command);
    }

    public void Step()
    {
        if (Winner >= 0) return;
        // They look at the same moment and take turns in giving orders first, so no side has the edge.
        Steps.To("computers"); // no text
        for (int n = 0; n < _bots.Count; n++) _bots[(n + _first + World.Tick / Tide.TicksPerSecond / 6) % _bots.Count].Think();
        for (int n = 0; n < _builders.Count; n++) _builders[(n + _first + World.Tick / Tide.TicksPerSecond / 6) % _builders.Count].Think();
        for (int n = 0; n < _pilots.Count; n++) _pilots[n].Think();
        Steps.To("big weapons of computers"); // no text
        for (int n = 0; n < _minds.Count; n++) _minds[(n + _first + World.Tick / Tide.TicksPerSecond / 6) % _minds.Count].Think();
        Steps.To("supplies of computers"); // no text
        for (int n = 0; n < _boonMinds.Count; n++) _boonMinds[(n + _first + World.Tick / Tide.TicksPerSecond / 6) % _boonMinds.Count].Think();
        Steps.To("bases"); // no text
        RunBases();
        RunSurvival();
        RunIsle();
        RunMission();
        Steps.To("big weapons"); // no text
        RunPowers();
        RunWild();
        World.Step();
        Steps.To("the match"); // no text
        foreach ((int building, byte player) in World.Handovers) HandOver(building, player);
        World.Handovers.Clear();
        RunSpies();
        PayForMines();
        HoldVents();
        RunLandmarks();
        RunGold();
        RunOil();
        RunGiants();
        RunCalls();
        RunPlans();
        RunBoons();
        if (Survival != null) { LeaveWrecks(); ForgetTrucks(); EndOfSurvival(); if (Winner < 0) HandOverInSurvival(); }
        else if (Isle != null && Mission == null) { LeaveWrecks(); ForgetTrucks(); EndOfIsle(); }
        else if (Mission != null) { LeaveWrecks(); ForgetTrucks(); HandOver(); EndOfMission(); }
        else if (HasBases) { LeaveWrecks(); ForgetTrucks(); if (Setup.Players.Length > 2) HandOver(); if (!Trial) { RunCollapse(); FindWinner(); } RunHarbour(); ShowLastBuildings(); }
        else { CountPoints(); if (World.Tick % ReinforceEvery == 0) Reinforce(); }
        if (_giving.Count > 0) TakeGivenUp();
    }

    /// <summary>How many units of a type a side has received by now by the rules of the match. Everybody may know this.</summary>
    public int Supplied(int side, int type)
    {
        int kind = Array.IndexOf(_types, type);
        return kind < 0 ? 0 : (Start.Where((_, k) => Sent(k) == kind).Sum() + World.Tick / ReinforceEvery * Wave.Count(w => Sent(w) == kind)) * Setup.Players.Count(p => p.Side == side);
    }

    /// <summary>A fingerprint of everything that can differ: the world, the vents, the points and what players own.</summary>
    public ulong Fingerprint()
    {
        var hash = new Hash();
        hash.Add((long)World.Fingerprint());
        foreach (int[] numbers in (ReadOnlySpan<int[]>)[Owner, Signed(), Points, VentsTaken]) foreach (int number in numbers) hash.Add(number);
        if (World.Sides > 2) foreach (int taker in Taker) hash.Add(taker);
        foreach (bool contested in Contested) hash.Add(contested ? 1 : 0);
        foreach (PlayerState player in Players)
        {
            hash.Add(player.Money);
            hash.Add(player.Owed);
            hash.Add(player.Charge);
            hash.Add(player.Strikes);
            hash.Add(player.Out ? 1 : 0);
            if (player.GaveUp) hash.Add(7);
            if (player.AtOnce != 1) hash.Add(player.AtOnce); // the usual number leaves the fingerprints of old matches as they were
            foreach (Job job in player.Queue) { hash.Add(job.Type); hash.Add(job.Maker); hash.Add(job.Paid); hash.Add(job.Work); hash.Add((int)job.State); }
        }
        foreach (int field in Fields) hash.Add(field);
        if (HasBases) for (int i = 0; i < World.Count; i++) hash.Add(_debt[i]);
        foreach (Wreck wreck in Wrecks) { hash.Add((long)wreck.X << 32 | (uint)wreck.Y); hash.Add((long)wreck.Amount << 32 | (uint)wreck.From); }
        AddPowers(ref hash);
        AddSurvival(ref hash);
        AddIsle(ref hash);
        AddMission(ref hash);
        AddLandmarks(ref hash);
        AddSettlers(ref hash);
        AddGold(ref hash);
        AddOil(ref hash);
        AddCalls(ref hash);
        AddPlans(ref hash);
        AddBoons(ref hash);
        AddHarbour(ref hash);
        AddGiants(ref hash);
        AddWild(ref hash);
        AddLastStand(ref hash);
        AddCollapse(ref hash);
        AddSpies(ref hash);
        hash.Add(Winner);
        hash.Add(LeadChanges);
        hash.Add(_leader);
        return hash.Value;
    }

    // With two sides a vent is one number, below 0 for side 0. So old matches keep their fingerprints.
    private int[] Signed() => [.. Capture.Select((far, v) => World.Sides == 2 && Taker[v] == 0 ? -far : far)];

    /// <summary>The points of a side.</summary>
    public int Score(int team) => Points[team] / Tide.TicksPerSecond;

    public int ArmySize(int player)
    {
        int size = 0;
        for (int i = 0; i < World.Count; i++) if (World.Alive[i] && World.Player[i] == player && World.Kind[i] != Mover.Fixed && !World.IsCopy(i)) size++;
        return size;
    }

    /// <summary>
    /// What really comes for a unit of a wave. When the sea stands still, ships never reach a vent on the dry seabed, and
    /// tanks never one under water. So tanks come instead of ships at low water, and ships instead of tanks at high water.
    /// </summary>
    private int Sent(int kind) => (Setup.Sea, kind) switch { (SeaSpeed.LowWater, 2) => 0, (SeaSpeed.HighWater, 0) => 2, _ => kind };

    private void Add(int kind, byte player) => World.Add(_types[Sent(kind)], player, World.Map.Home(World.StartOf(player), World.Types[_types[Sent(kind)]].Mover));

    private readonly int[] _standing = new int[MapFile.MostVents + 1]; // for each vent the side that stands there in this tick, or one of these two
    private const int Nobody = -1, Several = -2;

    private const int VentPart = 32_000; // mm
    private bool[] _byVent = []; // for each part of the map whether a vent can be held from somewhere in it. It follows from the map
    private int _ventParts;

    private void FindParts(Vent[] vents)
    {
        _ventParts = World.Map.Width * Map.CellSize / VentPart + 1;
        _byVent = new bool[_ventParts * (World.Map.Height * Map.CellSize / VentPart + 1)];
        for (int part = 0; part < _byVent.Length; part++)
        {
            int left = part % _ventParts * VentPart, top = part / _ventParts * VentPart;
            foreach (Vent vent in vents)
            {
                long dx = vent.X - Math.Clamp(vent.X, left, left + VentPart), dy = vent.Y - Math.Clamp(vent.Y, top, top + VentPart);
                _byVent[part] |= dx * dx + dy * dy <= (long)VentRadius * VentRadius;
            }
        }
    }

    private void HoldVents()
    {
        Vent[] vents = World.Map.Vents;
        if (_byVent.Length == 0) FindParts(vents);
        Span<int> standing = _standing.AsSpan(0, Owner.Length);
        standing.Fill(Nobody);
        for (int i = 0; i < World.Count; i++)
        {
            if (!World.Alive[i] || World.Kind[i] is Mover.Fixed or Mover.Air) continue;
            int x = World.X[i], y = World.Y[i];
            if (!_byVent[y / VentPart * _ventParts + x / VentPart] || !World.Holds(i)) continue; // most are nowhere near one
            for (int v = 0; v < standing.Length; v++)
            {
                long dx = vents[v].X - x, dy = vents[v].Y - y;
                if (dx is > VentRadius or < -VentRadius || dx * dx + dy * dy > (long)VentRadius * VentRadius) continue;
                standing[v] = standing[v] == Nobody || standing[v] == World.Team[i] ? World.Team[i] : Several;
            }
        }
        for (int v = 0; v < Owner.Length; v++)
        {
            Vent vent = vents[v];
            if (Extractors[v] >= 0 && World.Alive[Extractors[v]]) { Contested[v] = false; continue; } // whoever wants it has to destroy the extractor
            int side = standing[v];
            bool several = side == Several;
            Contested[v] = several;
            if (!several && side >= 0)
            {
                // What another side has done is undone first.
                if (Taker[v] == side) Capture[v] = Math.Min(Capture[v] + 1, CaptureTime);
                else if (Capture[v] > 0) Capture[v]--;
                else (Taker[v], Capture[v]) = (side, 1);
                int owner = Capture[v] == CaptureTime ? Taker[v] : -1;
                if (owner >= 0 && owner != Owner[v])
                {
                    Owner[v] = owner;
                    VentsTaken[owner]++;
                    if (World.KeepEvents) World.Events.Add(new Event(EventKind.VentTaken, v, owner, vent.X, vent.Y));
                }
            }
        }
    }

    private void CountPoints()
    {
        foreach (int owner in Owner) if (owner >= 0) Points[owner]++;
        int most = Points.Max(), leader = Points.Count(p => p == most) > 1 ? _leader : Array.IndexOf(Points, most);
        if (leader != _leader) { if (_leader >= 0) LeadChanges++; _leader = leader; }
        int goal = PointsToWin * Tide.TicksPerSecond;
        if (most < goal) return;
        int[] first = [.. Enumerable.Range(0, Points.Length).Where(side => Points[side] == most)];
        Winner = first.Length > 1 ? first[World.Random(first.Length)] : first[0];
    }

    private void Reinforce()
    {
        for (int p = 0; p < Setup.Players.Length; p++)
        {
            byte player = (byte)((_first + p) % Setup.Players.Length);
            if (Players[player].Out) continue; // his side has given up
            int room = ArmyLimit + _extra[player] * LimitStep - ArmySize(player);
            for (int n = Math.Max(0, -_extra[player]); n < Wave.Length + Math.Max(0, _extra[player]); n++)
            {
                // The extra unit is a different one each time.
                int kind = n < Wave.Length ? Wave[n] : World.Tick / ReinforceEvery % Units.Length;
                if (room-- > 0) Add(kind, player);
            }
        }
    }
}
