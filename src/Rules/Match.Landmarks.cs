namespace TidebreakWars.Rules;

// Places to capture: who takes them, and what they do for whoever holds them. A match without them (MatchSetup.Landmarks)
// asks nothing of this and stays as it was.
//
// Soldiers take a place by standing there, as everybody takes a vent, and engineers do it three times as fast. So the player needs no new
// order, one rule holds for both, and nobody loses a crew for it. Nobody can destroy a place, or the reason to go out
// there would be gone after the first bombs. The guns of a fort can be shot down: that is how one gets in.
public sealed partial class Match
{
    public const int LandmarkRadius = 16_000;   // mm: who stands this near takes it
    public const int TakeWork = 12 * Tide.TicksPerSecond;
    private const int CrewWork = 3;             // a crew of engineers counts for three squads. More than one squad does not make it quicker
    private const int TakeEvery = 4;            // ticks between two looks at who stands where
    private const int GunBack = 90 * Tide.TicksPerSecond;   // until a gun that was shot down stands again
    private const int GunQuiet = 60_000;        // mm: not while enemies are this near
    private const int GunComes = 30 * Tide.TicksPerSecond;  // a new owner gets the missing ones one by one, so that the others have time to answer
    private const int GunStarts = 50;           // percent of its health
    private const int FortSight = 100_000, FortressSight = 140_000;
    private const int HealAll = 100, HealNear = 500;        // soldiers with a hospital, in 1/10000 of their health in a second
    private const int FortMends = 250, FortressMends = 400; // the same for everybody at a fort
    public const int ListenEvery = 60 * Tide.TicksPerSecond, ShowsFor = 10 * Tide.TicksPerSecond;
    public const int ListenReach = 70_000;

    /// <summary>The places of this match that can be captured. Empty when the set-up leaves them out.</summary>
    public Landmark[] Landmarks { get; private set; } = [];
    private int _fortGun = -1, _rigEarns, _farSight; // from units.csv
    private int _marksFrom;                     // the first number of their lights
    private int[] _marked = [];                 // for each place and player: what stands there now, see TakeLandmarks

    private void LayLandmarks()
    {
        if (!HasBases || !Setup.Landmarks || Map.Plan.Starts.Length <= 2) return;
        Landmarks = LandmarkPlan.Lay(Map, World.Types, [.. Enumerable.Range(0, Players.Length).Select(World.StartOf)], Setup.Seed);
        (_fortGun, _rigEarns, _farSight) = (World.Types.Find("fort-gun"), World.Types[World.Types.Find("oil-rig")].Income, World.Types[World.Types.Find("lighthouse")].Sight);
        _marksFrom = World.X.Length + 500_000;
        _marked = new int[Landmarks.Length * Players.Length];
        foreach (Bridge bridge in Map.Bridges) if (bridge.Plan.Crane) bridge.Holder = -1;
        for (int n = 0; n < Landmarks.Length; n++) Landmarks[n].NextLook = ListenEvery;
        foreach (Landmark place in Landmarks) if (place.Kind == LandmarkKind.Lighthouse) World.AddBeacon(Map.CentreX(place.Cell), Map.CentreY(place.Cell));
    }

    /// <summary>The side that holds a place, or -1.</summary>
    public int HolderOf(Landmark place) => place.Owner < 0 ? -1 : Setup.Players[place.Owner].Side;

    /// <summary>Whether something new would stand in the way of whoever takes a place, or where a gun of a fort stands.</summary>
    private bool IsAtLandmark(UnitType building, int cell)
    {
        foreach (Landmark place in Landmarks)
        {
            if (Covers(place.Cell, LandmarkRadius)) return true;
            foreach (int post in place.Posts) if (Covers(post, 4000)) return true;
        }
        return false;
        bool Covers(int at, int room) => Math.Abs(Map.CentreX(at) - Map.MiddleX(building, cell)) < room + building.Wide * Map.CellSize / 2 && Math.Abs(Map.CentreY(at) - Map.MiddleY(building, cell)) < room + building.Deep * Map.CellSize / 2;
    }

    private void RunLandmarks()
    {
        if (Landmarks.Length == 0) return;
        int tick = World.Tick;
        if (tick % TakeEvery == 0) TakeLandmarks();
        if (tick % Tide.TicksPerSecond == 0)
            for (int n = 0; n < Landmarks.Length; n++)
            {
                Landmark place = Landmarks[n];
                if (place.Owner >= 0 && Players[place.Owner].Out) FindHeir(place);
                if (place.IsFort) ManGuns(place);
                int sight = place.Kind switch { LandmarkKind.Fortress => FortressSight, LandmarkKind.Fort => FortSight, LandmarkKind.Lighthouse => _farSight, _ => 30_000 };
                if (place.Owner < 0) continue;
                World.Views[HolderOf(place)].Light(_marksFrom + n, Map.CentreX(place.Cell), Map.CentreY(place.Cell), TeamView.Tower, sight, tick + Tide.TicksPerSecond + 1);
                if (place.Kind == LandmarkKind.RadioMast && tick >= place.NextLook) Listen(n);
            }
        if (tick % MendEvery == 0) MendAtLandmarks();
    }

    /// <summary>What the places earn. It goes into the same purse as the income of buildings, see Pump.</summary>
    private void PumpLandmarks()
    {
        foreach (Landmark place in Landmarks)
            if (place is { Kind: LandmarkKind.OilRig, Owner: >= 0 and var owner }) Players[owner].Owe(_rigEarns * Players[owner].Bonus.Income / 100 * 100, Source.Places);
    }

    private void TakeLandmarks()
    {
        // For each place and player: his work there (0: no soldiers), or -1 when he only has something there that stops others.
        Array.Clear(_marked);
        for (int i = 0; i < World.Count; i++)
        {
            if (!World.Alive[i] || World.Kind[i] is Mover.Fixed or Mover.Air or Mover.Ship || !World.Holds(i)) continue;
            bool soldiers = World.Kind[i] == Mover.Foot && (!IsRaider(World.Player[i]) || Mission != null && World.Team[i] == 0); // the waves hold nothing, they only stop others
            if (!soldiers && World.TypeOf(i).Damage == 0) continue;
            for (int n = 0; n < Landmarks.Length; n++)
            {
                long dx = Map.CentreX(Landmarks[n].Cell) - World.X[i], dy = Map.CentreY(Landmarks[n].Cell) - World.Y[i];
                if (dx * dx + dy * dy > (long)LandmarkRadius * LandmarkRadius) continue;
                ref int work = ref _marked[n * Players.Length + World.Player[i]];
                work = Math.Max(work == 0 ? -1 : work, !soldiers ? -1 : World.TypeOf(i).Repairs ? CrewWork : 1);
            }
        }
        int locked = Locked;
        for (int n = 0; n < Landmarks.Length; n++) if (n != locked) Take(n, _marked.AsSpan(n * Players.Length, Players.Length));
    }

    private void Take(int n, Span<int> there)
    {
        Landmark place = Landmarks[n];
        int holder = HolderOf(place), taker = -1, side = -1;
        bool several = false;
        for (int k = 0; k < there.Length; k++)
        {
            int p = (_first + k) % there.Length;
            if (there[p] == 0) continue;
            several |= side >= 0 && side != Setup.Players[p].Side;
            side = Setup.Players[p].Side;
            // Of allies the one who is quicker, and he who has begun goes on.
            if (side != holder && there[p] > 0 && (taker < 0 || there[p] > there[taker] || there[p] == there[taker] && p == place.Taker)) taker = p;
        }
        place.Contested = several && taker >= 0;
        if (several) return;
        if (taker < 0) { place.Taken = Math.Max(0, place.Taken - TakeEvery); if (place.Taken == 0) place.Taker = -1; return; }
        int work = there[taker] * TakeEvery;
        if (place.Taken > 0 && Setup.Players[place.Taker].Side != side) { place.Taken = Math.Max(0, place.Taken - work); return; } // what another has begun is undone first
        place.Taker = taker;
        place.Taken += work;
        if (place.Taken < TakeWork) return;
        GivePlace(place, taker);
        Tell(EventKind.PlaceTaken, n, taker, Map.CentreX(place.Cell), Map.CentreY(place.Cell));
    }

    /// <summary>A place has a new master, or none. The guns that still stand change sides with it.</summary>
    private void GivePlace(Landmark place, int player)
    {
        (place.Owner, place.Taker, place.Taken, place.Contested) = (player, -1, 0, false);
        if (place.Bridge >= 0) Map.Bridges[place.Bridge].Holder = HolderOf(place);
        // What it hears belongs to who holds it: it begins to listen for him.
        place.NextLook = World.Tick + ListenEvery / 4;
        int missing = 0;
        for (int g = 0; g < place.Posts.Length; g++)
        {
            int gun = World.SlotOf(place.Guns[g]), health = gun >= 0 ? World.Health[gun] : 0;
            if (gun >= 0) World.TakeAway(gun);
            place.Guns[g] = -1;
            if (player < 0) continue;
            if (gun >= 0) PutGun(place, g, health);
            else place.GunFrom[g] = World.Tick + GunComes * ++missing;
        }
    }

    /// <summary>For tests and pictures: a player has a place from now on, with its guns.</summary>
    public void HandTo(Landmark place, int player) { GivePlace(place, player); Array.Fill(place.GunFrom, World.Tick); }

    /// <summary>The one who held it is out. An ally goes on with it, or it is free again.</summary>
    private void FindHeir(Landmark place)
    {
        int heir = -1;
        for (int k = 0; k < Players.Length && heir < 0; k++) if ((_first + k) % Players.Length is var p && !Players[p].Out && Setup.Players[p].Side == HolderOf(place)) heir = p;
        GivePlace(place, heir);
    }

    /// <summary>Guns that were shot down come back when it is quiet.</summary>
    private void ManGuns(Landmark place)
    {
        for (int g = 0; g < place.Posts.Length; g++)
        {
            if (place.Guns[g] >= 0 && World.SlotOf(place.Guns[g]) < 0) (place.Guns[g], place.GunFrom[g]) = (-1, World.Tick + GunBack);
            if (place.Owner < 0 || place.Guns[g] >= 0 || World.Tick < place.GunFrom[g] || place.Taken > 0 || place.Contested || HasEnemyNear(place)) continue;
            PutGun(place, g, World.Types[_fortGun].Health * GunStarts);
        }
    }

    private bool HasEnemyNear(Landmark place)
    {
        for (int i = 0; i < World.Count; i++)
        {
            if (!World.Alive[i] || World.Team[i] == HolderOf(place) || World.TypeOf(i).Damage == 0 || World.Kind[i] is Mover.Fixed or Mover.Air) continue;
            long dx = Map.CentreX(place.Cell) - World.X[i], dy = Map.CentreY(place.Cell) - World.Y[i];
            if (dx * dx + dy * dy < (long)GunQuiet * GunQuiet) return true;
        }
        return false;
    }

    private void PutGun(Landmark place, int g, int health)
    {
        if (World.FreeSlots <= KeptForBuildings / 2) return;
        int gun = World.Add(_fortGun, (byte)place.Owner, place.Posts[g], quietly: true);
        if (gun < 0) return;
        World.Health[gun] = health;
        place.Guns[g] = World.IdOf(gun);
    }

    private void MendAtLandmarks()
    {
        Span<bool> heals = stackalloc bool[World.Sides];
        heals.Clear();
        foreach (Landmark place in Landmarks) if (place is { Kind: LandmarkKind.Hospital, Owner: >= 0 }) heals[HolderOf(place)] = true;
        for (int i = 0; i < World.Count; i++)
        {
            if (!World.Alive[i] || World.Kind[i] == Mover.Fixed || World.IsAboard(i) || World.Health[i] >= World.TypeOf(i).Health * 100 || World.Quiet(i) < 5 * Tide.TicksPerSecond) continue;
            bool soldiers = World.Kind[i] == Mover.Foot;
            int share = soldiers && heals[World.Team[i]] ? HealAll : 0;
            foreach (Landmark place in Landmarks)
            {
                if (place.Owner < 0 || HolderOf(place) != World.Team[i] || !(place.IsFort || soldiers && place.Kind == LandmarkKind.Hospital)) continue;
                long dx = Map.CentreX(place.Cell) - World.X[i], dy = Map.CentreY(place.Cell) - World.Y[i];
                if (dx * dx + dy * dy < (long)place.Reach * place.Reach) share = Math.Max(share, place.Kind switch { LandmarkKind.Hospital => HealNear, LandmarkKind.Fort => FortMends, _ => FortressMends });
            }
            if (share > 0) World.Mend(i, share * MendEvery / Tide.TicksPerSecond);
        }
    }

    /// <summary>A radio mast finds the dearest group of enemies that its side does not see, and shows it for a moment.</summary>
    private void Listen(int n)
    {
        Landmark place = Landmarks[n];
        int side = HolderOf(place), best = -1;
        TeamView view = World.Views[side];
        long most = 0;
        place.NextLook = World.Tick + ListenEvery;
        // Who hides so well that light alone does not show him is left out: a ring around nothing would give him away.
        // The middle of the group is the unit with most around it. Only every third is asked when there are many.
        var hidden = new List<int>();
        for (int i = 0; i < World.Count; i++) if (World.Alive[i] && World.Team[i] != side && World.Kind[i] is not (Mover.Fixed or Mover.Air) && !World.IsUnder(i) && !view.CanSee(i) && view.FoundWithin(i) == int.MaxValue) hidden.Add(i);
        int step = 1 + hidden.Count / 200;
        for (int k = 0; k < hidden.Count; k += step)
        {
            long worth = 0;
            foreach (int other in hidden) if (World.DistanceBetween(hidden[k], other) < (long)ListenReach * ListenReach) worth += World.TypeOf(other).Cost;
            if (worth > most) (most, best) = (worth, hidden[k]);
        }
        if (best < 0) return;
        view.Light(_marksFrom + Landmarks.Length + n, World.X[best], World.Y[best], TeamView.FromAbove, ListenReach, World.Tick + ShowsFor);
        Tell(EventKind.PlaceShows, n, side, World.X[best], World.Y[best]);
    }

    private void AddLandmarks(ref Hash hash)
    {
        foreach (Landmark place in Landmarks)
        {
            hash.Add((long)place.Cell << 32 | (uint)place.Owner);
            hash.Add((long)place.Taken << 32 | (uint)place.Taker);
            hash.Add((long)place.NextLook << 1 | (place.Contested ? 1L : 0));
            for (int g = 0; g < place.Guns.Length; g++) hash.Add((long)place.Guns[g] << 32 | (uint)place.GunFrom[g]);
        }
    }
}
