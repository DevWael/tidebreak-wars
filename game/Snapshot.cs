using Godot;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

/// <summary>A shot in the air as the screen shows it.</summary>
/// <param name="Gun">The number of the weapon in the catalogue.</param>
/// <param name="Start">The tick in which it left, and the one in which it lands.</param>
public readonly record struct ShotView(int Gun, int Team, Vector3 From, Vector3 To, int Start, int Land, int Shooter);

/// <summary>A hacker at work on a building.</summary>
/// <param name="Hacker">His slot, or -1 when the player does not know where he is.</param>
/// <param name="Done">He is in, and the building stands still. Otherwise he is breaking in.</param>
/// <param name="Part">How far he has come, or what is left of the link, from 0 to 1.</param>
/// <param name="Ours">He works for the side of the player.</param>
public readonly record struct HackView(int Building, int Hacker, bool Done, float Part, int Ticks, bool Ours);

/// <summary>Somebody who takes a unit over, or leads it already.</summary>
/// <param name="By">The slot of who does it, or -1 when the player does not know where he is.</param>
/// <param name="Part">How far he has come, from 0 to 1.</param>
/// <param name="Ours">He works for the side of the player.</param>
public readonly record struct CharmView(int Unit, int By, bool Done, float Part, bool Ours);

/// <summary>A sandstorm.</summary>
/// <param name="Ours">It hides units of the player's side.</param>
public readonly record struct StormView(Vector3 Place, float Radius, int Since, int Ticks, bool Ours);

/// <summary>The patrol of an own unit.</summary>
/// <param name="Count">How many points it has. 0: it does not patrol.</param>
/// <param name="Start">The cell of the first point.</param>
/// <param name="Next">The number of the point it goes to now.</param>
/// <param name="Back">Without a circle: it is on the way back.</param>
public readonly record struct PatrolView(int Count, bool Circle, int Start, int Next, bool Back);

/// <param name="Types">Of the buildings, one for each weapon.</param>
/// <param name="Left">Ticks until he can strike.</param>
/// <param name="Held">Too little power, the sea or a hacker has stopped the countdown.</param>
/// <param name="Hacked">It was the hacker.</param>
public sealed record PowerState(int Player, int Team, int[] Types, int Left, int Needed, bool Held, bool Hacked = false);

/// <param name="From">The slot of the building it came from, or -1 when it is gone.</param>
/// <param name="Home">Where that building stood when it launched.</param>
/// <param name="Source">Where it stands, or nothing when it is gone.</param>
/// <param name="Health">What is left of a bomber on its way.</param>
/// <param name="At">Where something that moves is now: a beam, a wave or a storm.</param>
/// <param name="Coming">The hits of the next seconds, for what can be seen falling. Landed has all so far, Stopped what was shot down just before it hit.</param>
/// <param name="Turned">The building looks north: see Map.IsTurned.</param>
/// <param name="Washed">How high the sea has been since it hit, in m.</param>
public sealed record StrikeState(int Number, Power Power, int Player, int Team, int Start, int Done, float Washed, int From, Vector3 Home, Vector3? Source, Vector3[] Places, Vector3 At, Hit[] Coming, Hit[] Landed, Hit[] Stopped, Hunter[] Hunters, int Health, bool Turned = false);

/// <summary>
/// What the player knows of the match after a tick, and nothing more: an enemy out of sight is not Alive here and leaves
/// no number behind. The drawing side only reads this, never the running rules, so nothing can give him away.
/// </summary>
public sealed partial class Snapshot
{
    private readonly Map _map;
    private readonly Sightlines _grid; // of sight: cells of 4 m
    public const int Capacity = Match.MostThings;
    public readonly Vector3[] Place = new Vector3[Capacity];
    public readonly float[] Heading = new float[Capacity];
    public readonly bool[] Alive = new bool[Capacity], Caught = new bool[Capacity], Settled = new bool[Capacity], Winged = new bool[Capacity], Plugged = new bool[Capacity], Carried = new bool[Capacity], Moving = new bool[Capacity];
    public readonly float[] Health = new float[Capacity];
    public readonly bool[] Lamps = new bool[Capacity]; // light in its windows: see NightView
    public readonly int[] Type = new int[Capacity]; // its number in the catalogue
    public readonly Mover[] Kind = new Mover[Capacity]; // how it moves
    public readonly byte[] Player = new byte[Capacity], Team = new byte[Capacity];
    public readonly int[] Id = new int[Capacity]; // orders name units by this number, not by their slot
    public readonly int[] Destination = new int[Capacity];
    // The orders of the player's own units: the present one with its place and the slot of its target, and what comes after it.
    public readonly OrderKind[] Order = new OrderKind[Capacity];
    public readonly int[] Goal = new int[Capacity], Target = new int[Capacity];
    // What it was told, when that is something that goes on: a patrol is one attack-move after another. With it the points of the patrol, and the slot of the friend that it escorts.
    public readonly OrderKind[] Told = new OrderKind[Capacity];
    public readonly PatrolView[] Patrols = new PatrolView[Capacity];
    public readonly int[] Ward = new int[Capacity];
    public readonly bool[] WaitsForTide = new bool[Capacity]; // the order goes on when the sea allows
    public readonly (OrderKind Kind, int Cell, int Target)[][] Plan = [.. Enumerable.Range(0, Capacity).Select(_ => Array.Empty<(OrderKind, int, int)>())];
    public readonly Stance[] Stances = new Stance[Capacity];
    public readonly bool[] Locked = new bool[Capacity], Auto = new bool[Capacity], Cares = new bool[Capacity];
    public readonly int[] AbilityReady = new int[Capacity];
    /// <summary>Where the abilities would work for whose key the mouse asks: places and radii in mm.</summary>
    public readonly List<(int X, int Y, int Radius)> WorksAt = [];
    /// <summary>Its ability could do nothing for anybody now: World.IsWasted.</summary>
    public readonly bool[] AbilityWasted = new bool[Capacity];
    public readonly int[] Aim = new int[Capacity]; // the unit it shoots at, or -1
    // Of buildings: whether it stands on sea legs, floats, is stopped by the sea or without power, makes something, and since when it stands.
    public readonly bool[] Legs = new bool[Capacity], Floats = new bool[Capacity], Asleep = new bool[Capacity], Works = new bool[Capacity];
    /// <summary>A defence that wants power and has none: it is off. Only of what is in sight.</summary>
    public readonly bool[] Unpowered = new bool[Capacity];
    public readonly int[] Born = new int[Capacity];
    /// <summary>How far a base is unfolded, from 0 to 1, and whether it is on its way back into a vehicle. Every other building is 1.</summary>
    public readonly float[] Unfolded = new float[Capacity];
    public readonly bool[] FoldsUp = new bool[Capacity];
    /// <summary>What is left in each salvage field, from 0 to 1, or -1 when the player does not see it now.</summary>
    public float[] Fields = [];
    public readonly List<Vector3> Wrecks = []; // those in sight that can be collected, now or when the water goes
    /// <summary>What is left of each bridge, from 0 to 1, and whether it carries. Everybody hears when one falls.</summary>
    public float[] BridgeHealth = [];
    public bool[] BridgeStands = [];
    public int[] Owner = [];                // of each vent of the map
    /// <summary>The side that has brought a vent as far as Capture says, from 0 to 1. The next one has to undo that first.</summary>
    public int[] Taker = [];
    public float[] Capture = [];
    public bool[] Contested = [];
    public readonly int[] Score, Army, LostInBattle, LostToWater, VentsTaken; // of each side
    /// <summary>The sides that have lost while others go on, and whether the player himself has.</summary>
    public readonly bool[] Out;
    public bool PlayerOut;
    /// <summary>MatchSetup.Leader: the cell of his main building, or -1.</summary>
    public int LeaderCell = -1;
    /// <summary>So many things still keep him alive.</summary>
    public int LeaderLeft;
    /// <summary>The same for each player: one can fall while his team fights on.</summary>
    public readonly bool[] Fallen = new bool[World.MostPlayers];
    /// <summary>Who sits here has given up, and his team plays on.</summary>
    public bool GaveUp { get; private set; }
    private int _own; // the side of the player, or in a replay the one whose sight is shown
    /// <summary>The side whose sight this is.</summary>
    public int Eyes => _own;
    private bool _replay;
    public bool[] Found = [];              // vents the player has seen
    public PlaceView[] Places = [];        // places to capture
    public readonly ulong[] InSight, Known; // see Vision
    /// <summary>An enemy building that is out of sight. Everything about it is as the player saw it last, also when it is gone by now.</summary>
    public readonly bool[] Remembered = new bool[Capacity];
    /// <summary>Shows everything: development pictures, and the end of a match.</summary>
    public bool Open;
    /// <summary>Shots in the air that the player sees. Their places are on the ground, in m; the drawing side gives them their height.</summary>
    public readonly List<ShotView> Shots = [];
    // Of aircraft: volleys left, whether it stands on its field, and how it leans in a turn.
    public readonly int[] Ammo = new int[Capacity];
    public readonly bool[] Landed = new bool[Capacity];
    /// <summary>Of a jet that has dropped everything: the cell of the pad it flies home to, else -1. And how far it has loaded there, from 0 to 1.</summary>
    public readonly int[] FliesTo = new int[Capacity];
    public readonly float[] Loaded = new float[Capacity];
    public readonly int[] Figures = new int[Capacity]; // how many of a squad are left
    public readonly bool[] Swims = new bool[Capacity], Active = new bool[Capacity], Jammed = new bool[Capacity]; // infantry in deep water; its ability works now; a drone that an enemy jams
    /// <summary>Of a submarine: whether it is under water, and why not. Silent: it does all it can to stay hidden.</summary>
    public readonly Depth[] Depths = new Depth[Capacity];
    public readonly bool[] Silent = new bool[Capacity];
    /// <summary>The level of a crew, from 0 to 3, and how far it is on the way to the next one, from 0 to 1.</summary>
    public readonly int[] Rank = new int[Capacity];
    public readonly float[] Learned = new float[Capacity];
    /// <summary>An own unit that hides, and that the enemy has found all the same. Its crew hears it.</summary>
    public readonly bool[] Exposed = new bool[Capacity];
    /// <summary>Links of hackers that the player knows of: to his own buildings, from his own hackers, and what he sees.</summary>
    public readonly List<HackView> Hacks = [];
    /// <summary>For an enemy building in sight: ticks until its new passwords are old, and whether a jammer that the player sees keeps hackers out.</summary>
    public readonly int[] Passwords = new int[Capacity];
    public readonly bool[] Sealed = new bool[Capacity];
    /// <summary>What a unit suffers from: a bit for each look of a condition, and how much of its speed is gone, from 0 to 1.</summary>
    public readonly int[] Ails = new int[Capacity];
    public readonly float[] Drag = new float[Capacity];
    /// <summary>Of a dome: what is left in its store, from 0 to 1, and whether it stands. It does not while it charges from nothing.</summary>
    public readonly float[] Store = new float[Capacity];
    public readonly bool[] Dome = new bool[Capacity];
    /// <summary>What a beam has gained on its target, and a building by its neighbours, in percent.</summary>
    public readonly int[] Heat = new int[Capacity], Gain = new int[Capacity];
    /// <summary>A gun that lies under the ground now.</summary>
    public readonly bool[] Down = new bool[Capacity];
    /// <summary>Whether a unit jumps, climbs or digs now, how far it has come, from 0 to 1, where it comes down, and ticks until then.</summary>
    public readonly Crossing[] Crosses = new Crossing[Capacity];
    public readonly float[] Crossed = new float[Capacity];
    public readonly Vector3[] Landing = new Vector3[Capacity];
    public readonly int[] DownIn = new int[Capacity];
    /// <summary>Of own units: ticks until the next jump, and until a copy fades. An enemy copy is told by nothing.</summary>
    public readonly int[] CrossRest = new int[Capacity], CopyLeft = new int[Capacity];
    /// <summary>It lies still and is hard to see; it walks on the water; it belongs to the player, but an enemy leads it.</summary>
    public readonly bool[] Lies = new bool[Capacity], OnIce = new bool[Capacity], Lent = new bool[Capacity];
    /// <summary>Of enemies: ticks until somebody can take it over again.</summary>
    public readonly int[] CharmRest = new int[Capacity];
    public readonly List<CharmView> Charms = [];
    public readonly List<StormView> Storms = [];
    public bool Suffers(int i, ConditionLook look) => (Ails[i] & 1 << (int)look) != 0;
    /// <summary>What lies in each gold field, from 0 to 1, as the side of the player saw it last.</summary>
    public float[] Gold = [];
    /// <summary>Of a gold truck: how full it is, from 0 to 1. What it is doing the player knows only of his own.</summary>
    public readonly float[] Load = new float[Capacity];
    /// <summary>For each unit the crane that it hangs on, plus one.</summary>
    public readonly byte[] OnCrane = new byte[Capacity];
    /// <summary>For each bridge that is a crane the side that holds it, or -1.</summary>
    public int[] CraneHolders = [];
    public readonly TruckJob[] Hauls = new TruckJob[Capacity];
    /// <summary>What percent of its income an oil refinery earns.</summary>
    public readonly int[] OilShare = new int[Capacity];
    public readonly List<Event> Events = [];
    /// <summary>What everybody knows of the weapons of mass destruction: who has some, and how long they still need.</summary>
    public readonly List<PowerState> Powers = [];
    /// <summary>Strikes on their way or at work. Everybody sees where they will hit.</summary>
    public readonly List<StrikeState> Strikes = [];
    public int Count, Tick, Winner, LeadChanges;
    /// <summary>The waves of a match of survival, or null.</summary>
    public WaveView? Wave { get; private set; }
    /// <summary>What the player has to do now in a mission, or null.</summary>
    public GoalView? Duty { get; private set; }
    /// <summary>In a mission for two: the goal of the friend.</summary>
    public GoalView? FriendDuty { get; private set; }
    /// <summary>In a sharp battle: what the second and the third star count, now.</summary>
    public int[] Counts { get; private set; } = [];
    /// <summary>For each thing of the mission whose colour it wears, or of a parcel whether it is open and of a lever whether somebody pulls it, and the slot of who carries it.</summary>
    public (int Owner, int Carrier)[] Things { get; private set; } = [];
    /// <summary>Whom a mission calls something else than his type.</summary>
    public readonly Dictionary<int, string> Called = [];
    /// <summary>What the fourth campaign adds, or null.</summary>
    public VillageView? Village { get; private set; }
    /// <summary>What a mission shows him for a moment: the clouds are open there.</summary>
    public Vector3? Sight { get; private set; }
    /// <summary>The harbour that the match is about, or null in every other match.</summary>
    public HarbourView? Harbour { get; private set; }

    private readonly List<int> _rigs = []; // only while it reads
    private static readonly (int X, int Y)[] Around = [.. Enumerable.Range(0, 8).Select(n => ((int)(5000 * Mathf.Sin(n * Mathf.Pi / 4)), (int)(5000 * Mathf.Cos(n * Mathf.Pi / 4))))];

    public Snapshot(Match match)
    {
        int sides = match.World.Sides;
        _own = match.World.SideOf(Battle.Player);
        (Score, Army, LostInBattle, LostToWater, VentsTaken, Out) = (new int[sides], new int[sides], new int[sides], new int[sides], new int[sides], new bool[sides]);
        (_map, _grid) = (match.World.Map, match.World.Views[_own].Land);
        (InSight, Known) = (new ulong[_grid.High * _grid.Words], new ulong[_grid.High * _grid.Words]);
    }

    /// <summary>For a replay: the sight of a team, or of everybody.</summary>
    /// <param name="side">The team, or -1.</param>
    public void ShowReplay(int side) => (_replay, Open, _own) = (true, side < 0, side < 0 ? Sides.Own : side);

    /// <param name="before">The snapshot of the last tick: what is remembered comes from there.</param>
    public void Read(Match match, Snapshot? before = null)
    {
        if (_ahead != (match.World.Tick, Open, _own)) ReadWorld(match, before);
        _ahead = null;
        // What happened is taken last and only by the thread that draws: others listen to it first.
        TeamView view = match.World.Views[_own];
        bool all = Open || match.Winner >= 0 && !_replay;
        foreach (Event happened in match.World.Events) if (all || view.Notices(happened)) Events.Add(happened);
        match.World.Events.Clear();
    }

    private (int Tick, bool Open, int Own)? _ahead;

    /// <summary>The same beside the drawing, in the thread of the tick and right after it: with many units it was a fifth of the work of the picture that shows a tick. What happened stays for <see cref="Read"/>.</summary>
    public void ReadAhead(Match match, Snapshot before)
    {
        _ahead = null;
        ReadWorld(match, before);
        _ahead = (match.World.Tick, Open, _own);
    }

    private void ReadWorld(Match match, Snapshot? before)
    {
        WorksAt.Clear();
        World world = match.World;
        TeamView view = world.Views[_own];
        bool all = Open || match.Winner >= 0 && !_replay;
        view.Vision.Seen.CopyTo(InSight);
        view.Vision.Found.CopyTo(Known);
        if (all) { Array.Fill(InSight, ulong.MaxValue); Array.Fill(Known, ulong.MaxValue); }
        Count = world.Count;
        Tick = world.Tick;
        Winner = _replay ? -1 : match.Winner; // at its end a replay stands still, and one can go back
        LeadChanges = match.LeadChanges;
        Array.Clear(Army);
        float water = Battle.SeaAt(world.Map.Clock, Tick);
        world.ListRigs(_rigs);
        _beds.Look(world.Map);
        for (int i = 0; i < Count; i++)
        {
            bool guise = !all && LooksLikeAFriend(world, view, i) && !view.CanSee(i);
            Alive[i] = all ? world.Alive[i] : guise || view.CanSee(i);
            Team[i] = world.Team[i];
            Spies[i] = SpyLook.None;
            Remembered[i] = false;
            Lent[i] = world.Alive[i] && world.IsCharmed(i) && world.NativeOf(i) == Battle.Player && world.Player[i] != Battle.Player;
            if (!all && !guise && !view.HasMet(i)) continue;
            Type[i] = world.Type[i];
            Kind[i] = world.Kind[i];
            Player[i] = world.Player[i];
            Id[i] = world.IdOf(i);
            Remembered[i] = !all && !Alive[i] && Kind[i] == Mover.Fixed && view.Remembers(i); // who sees everything sees too that it is gone
            if (Remembered[i]) Recall(match, i, before);
            if (!Alive[i]) continue;
            // A unit gets the number of what was lost long ago, perhaps of a gun without power. Three snapshots take turns, so what one forgets to wipe flickers.
            if (Kind[i] != Mover.Fixed) (Legs[i], Floats[i], Asleep[i], Unpowered[i], Works[i], FoldsUp[i], Unfolded[i], Born[i]) = (false, false, false, false, false, false, 0, 0);
            CopyLeft[i] = Team[i] == _own ? world.CopyLeft(i) : 0;
            if (Kind[i] != Mover.Fixed && CopyLeft[i] == 0 && !world.IsYoung(i) && !guise) Army[Team[i]]++;
            int cell = world.CellOf(i);
            OnCrane[i] = (byte)(world.CraneOf(i) + 1);
            float ground = world.Map.HasHigh && world.Map.PassesBelow(Kind[i], cell) ? Landscape.Of(world.Map).HeightAt(world.X[i] / 1000f, world.Y[i] / 1000f) : GroundAt(world.Map, world.X[i], world.Y[i]);
            if (world.Map.IsFrozen(cell, Tick)) ground = Math.Max(ground, water + Map.IceTop / 1000f);
            if (world.SinkingOf(i) is > 0 and var sunk) ground -= sunk / 1000f * (Kind[i] == Mover.Foot ? 1.5f : 2.4f); // quicksand
            // Who breaks through the ice goes down slowly, as long as he lives.
            else if (Kind[i] == Mover.Land && world.Map.IsIce(cell)) ground = Math.Max(ground, water - 0.5f - 2.6f * (1 - world.Health[i] / (world.TypeOf(i).Health * 100f)));
            // On the floats of a rig it goes up and down with the sea.
            if (Carried[i] = world.IsCarried(i, _rigs)) ground = Math.Max(ground, water + Pontoons.High);
            float height = Kind[i] switch { Mover.Tank => ground, Mover.Hover => OnHover(world, i, ground, water), Mover.Foot => OnFoot(world, i, ground, cell, water), Mover.Fixed => ReadBuilding(match, i, ground, water), Mover.Air => 0, _ => Math.Max(ground, water - 1.1f) };
            if (Kind[i] is Mover.Land or Mover.Hover or Mover.Ship) height = OnTheWay(world, i, height, water);
            Joined[i] = world.JoinedOf(i);
            Place[i] = new Vector3(world.X[i] / 1000f, height, world.Y[i] / 1000f);
            ReadFlyer(world, i, water, before);
            Heading[i] = Mathf.Atan2(world.FaceX[i], world.FaceY[i]);
            if ((Housed[i] = world.HousedIn(i)) >= 0) Place[i] = Place[i].Lerp(Place[i] with { X = world.X[Housed[i]] / 1000f, Z = world.Y[Housed[i]] / 1000f }, DrivesIn[i] = Mathf.Min(1, world.HousedFor(i) / DriveInTicks)); // it drives through the gate
            if ((Within[i] = world.HouseOf(i)) >= 0) Place[i] = AtWindow(world.Map, Within[i], Place[i]);
            Health[i] = world.Health[i] / (world.TypeOf(i).Health * 100f);
            Caught[i] = world.IsCaught(i) && world.TypeOf(i).Settles == 0 && !world.IsLifted(i) || world.SinkingOf(i) > 0;
            Winged[i] = world.TypeOf(i).Foils && world.IsOnFoils(i);
            (Settled[i], Plugged[i]) = (world.TypeOf(i).Settles > 0 && world.Alive[i] && world.IsSettled(i), world.TypeOf(i).Plugs > 0 && world.Alive[i] && world.IsPluggedIn(i));
            if (Kind[i] == Mover.Hover) Floats[i] = world.LaysFloats(i);
            Lamps[i] = world.HasLamps(i);
            Robbed[i] = Kind[i] == Mover.Fixed && match.Thefts.Count > 0 && match.IsDark(Player[i]);
            Swims[i] = world.IsSwimming(i);
            Lies[i] = world.IsLying(i);
            CrossRest[i] = Team[i] == _own ? world.CrossRestOf(i) : 0;
            CharmRest[i] = world.CharmRestOf(i);
            Active[i] = world.IsActive(i);
            Jammed[i] = world.IsJammed(i);
            Rank[i] = world.Rank[i];
            Learned[i] = Team[i] == _own && world.NextRankAt(i) is > 0 and var next ? Math.Min(1, world.DeedsOf(i) / (float)next) : 0;
            (Depths[i], Silent[i]) = (world.DepthOf(i), world.IsSilent(i));
            Exposed[i] = Team[i] == _own && view.FoundWithin(i) < int.MaxValue && world.IsSeenByEnemy(i);
            Figures[i] = world.FiguresOf(i);
            Ammo[i] = world.Ammo[i];
            Landed[i] = world.Air[i] == AirState.Landed && world.TypeOf(i).Jet;
            bool empty = world.TypeOf(i) is { Jet: true, Ammo: > 0 } && Ammo[i] == 0;
            FliesTo[i] = empty && world.PadPlace(i) is var (padX, padY) ? world.Map.CellAt(padX, padY) : -1;
            Loaded[i] = empty && Landed[i] ? Math.Clamp((world.Tick - world.AirSince[i]) / (float)Math.Max(1, world.TypeOf(i).RearmTicks), 0, 1) : 0;
            Moving[i] = world.TypeOf(i).Jet ? !Landed[i] : world.IsMoving(i);
            Destination[i] = world.Destination(i);
            bool mine = Player[i] == Battle.Player;
            Order[i] = mine ? world.Order[i] : OrderKind.None;
            Goal[i] = mine ? world.GoalOf(i) : -1;
            Target[i] = mine ? world.TargetOf(i) : -1;
            Told[i] = mine ? world.OrderOf(i) : OrderKind.None;
            Patrols[i] = Told[i] == OrderKind.Patrol ? ReadPatrol(world, i) : default;
            Ward[i] = Told[i] == OrderKind.Escort ? world.WardOf(i) : -1;
            WaitsForTide[i] = mine && world.WaitsForTide(i);
            Plan[i] = mine ? world.PlanOf(i) : [];
            Stances[i] = world.Stances[i];
            Locked[i] = world.Locked[i];
            Auto[i] = world.Auto[i];
            Cares[i] = world.Cares[i];
            AbilityReady[i] = world.AbilityReady[i];
            if (mine && Battle.AsksWhere is { } asks && asks.Contains(Id[i]) && AbilityReady[i] <= Tick) world.WorksAt(i, WorksAt);
            AbilityWasted[i] = mine && world.IsWasted(i); // it looks at everybody on the map, and only his own buttons tell it
            Aim[i] = world.Aim[i];
            Ails[i] = 0;
            Locks[i] = world.LocksLeft(i);
            if (world.IsSpy(i))
            {
                (Slips[i], Wet[i], Robbery[i]) = (world.Slips(i), world.IsWet(i), world.RobberyOf(i) / 1000f);
                bool known = Team[i] == _own || all || _replay;
                LookedAt[i] = known ? world.LookedAt(i) / 1000f : 0;
                Spies[i] = guise && !_replay ? SpyLook.Guise : world.IsSunk(i) ? SpyLook.Under : world.IsMasked(i) ? SpyLook.Masked : SpyLook.Bare;
                Exposed[i] = known && !_replay && !all && Spies[i] == SpyLook.Bare && world.IsSeenByEnemy(i);
                if (Spies[i] == SpyLook.Guise) PutOnMask(match, i);
            }
            else (Slips[i], Wet[i], Robbery[i], LookedAt[i]) = (false, false, 0, 0);
            Drag[i] = world.DragOf(i) / 100f;
            Heat[i] = world.HeatOf(i);
            if (Kind[i] == Mover.Ship) (Store[i], Dome[i]) = (world.StoreOf(i) / 1000f, world.HasDome(i));
            if (Kind[i] != Mover.Fixed) continue;
            OilShare[i] = match.OilShareOf(i);
            (Store[i], Dome[i], Down[i]) = (world.StoreOf(i) / 1000f, world.HasDome(i), world.IsDown(i));
            (int harder, int farther, _) = world.BondOf(i);
            Gain[i] = harder + farther;
        }
        ReadTransports(world); // who is inside counts in the army, but is not on the field
        foreach (Suffering one in world.Sufferings)
            if (world.SlotOf(one.Unit) is >= 0 and var slot && Alive[slot] && Tick < one.Until) Ails[slot] |= 1 << (int)world.Types.Conditions[one.What].Look;
        if (Owner.Length != match.Owner.Length) (Owner, Taker, Capture, Contested, Found) = (new int[match.Owner.Length], new int[match.Owner.Length], new float[match.Owner.Length], new bool[match.Owner.Length], new bool[match.Owner.Length]);
        for (int v = 0; v < Owner.Length; v++)
        {
            Owner[v] = match.Owner[v];
            // Everybody hears who took a vent. How a fight for it goes, only those who see it know.
            bool watched = all || view.Sees(world.Map.Vents[v].Cell);
            Found[v] = match.MissionPlan?.IsSharp != true && (all || view.Knows(world.Map.Vents[v].Cell)); // in a sharp battle nobody needs one
            if (Owner[v] >= 0 && match.Extractors[v] is >= 0 and var pump && world.Alive[pump]) watched = false; // nobody can take it while an extractor stands there, so a count from before says nothing
            Capture[v] = watched ? match.Capture[v] / (float)Match.CaptureTime : Owner[v] < 0 ? 0 : 1;
            Taker[v] = watched ? match.Taker[v] : Owner[v];
            Contested[v] = watched && match.Contested[v];
        }
        if (match.Landmarks.Length > 0) Places = PlaceView.Of(match, view, all);
        ReadHouses(world, view, all);
        if (Fields.Length != match.Fields.Length) Fields = new float[match.Fields.Length];
        for (int f = 0; f < Fields.Length; f++) Fields[f] = all || view.Sees(world.Map.Salvage[f]) ? match.Fields[f] / (float)Match.FieldFull : -1;
        if (Gold.Length != match.Gold.Length) Gold = new float[match.Gold.Length];
        for (int f = 0; f < Gold.Length; f++) Gold[f] = (all ? match.Gold[f].Left : match.Gold[f].Seen[_own]) / (float)match.Gold[f].Full;
        foreach (Truck truck in match.Trucks)
            if (world.SlotOf(truck.Unit) is >= 0 and var hauler) (Load[hauler], Hauls[hauler]) = (truck.Load / (float)Math.Max(1, world.TypeOf(hauler).Holds), Player[hauler] == Battle.Player ? truck.Job : TruckJob.ToGold);
        if (BridgeStands.Length != world.Bridges.Length) (BridgeHealth, BridgeStands) = (new float[world.Bridges.Length], new bool[world.Bridges.Length]);
        if (world.Map.HasCranes)
        {
            if (CraneHolders.Length != world.Bridges.Length) CraneHolders = new int[world.Bridges.Length];
            for (int n = 0; n < CraneHolders.Length; n++) CraneHolders[n] = Math.Max(-1, world.Map.Bridges[n].Holder);
        }
        for (int n = 0; n < BridgeStands.Length; n++) (BridgeHealth[n], BridgeStands[n]) = (world.Bridges[n] / (World.BridgeHealth * 100f), world.Map.Bridges[n].Stands);
        Wrecks.Clear();
        foreach (Match.Wreck wreck in match.Wrecks)
            if (Tick >= wreck.From && (all || view.Sees(_map.CellAt(wreck.X, wreck.Y)))) Wrecks.Add(new Vector3(wreck.X / 1000f, 0, wreck.Y / 1000f));
        for (int team = 0; team < Score.Length; team++)
        {
            Score[team] = match.Score(team);
            LostInBattle[team] = all || team == _own ? world.LostInBattle[team] : 0;
            LostToWater[team] = all || team == _own ? world.LostToWater[team] : 0;
            VentsTaken[team] = match.VentsTaken[team];
            Out[team] = match.IsOut(team);
        }
        for (int p = 0; p < match.Players.Length; p++) Fallen[p] = match.Players[p].Out;
        PlayerOut = Fallen[Battle.Player];
        GaveUp = match.Players[Battle.Player].GaveUp;
        ReadFriends(match);
        // Where whoever leads the enemies has his main building now, or what else keeps him alive: he may have put up another one far away.
        (LeaderCell, LeaderLeft) = (-1, 0);
        if (match.Setup.Leader is >= 0 and var leads)
            for (int i = 0, most = 0; i < world.Count; i++)
            {
                if (!world.Alive[i] || world.Player[i] != leads || !world.TypeOf(i).KeepsAlive) continue;
                LeaderLeft++;
                if ((world.TypeOf(i).Role == Role.Command ? 2 : 1) is var worth && worth > most) (most, LeaderCell) = (worth, world.CellOf(i));
            }
        Wave = WaveView.Of(match);
        Duty = GoalView.Of(match, Battle.Player);
        FriendDuty = match.FriendOf(Battle.Player) is >= 0 and var friend ? GoalView.Of(match, friend) : null;
        Counts = match.MissionPlan?.Stars is { } stars ? [.. stars.Select(s => match.CountOf(s.Count, s.Of))] : [];
        Things = match.MissionPlan?.Things is { } things ? [.. things.Select((t, n) => (t.Opens ? match.IsOpened(n) ? 1 : 0 : t.Type == MissionThing.Lever ? match.IsPulled(t) ? 1 : 0 : t.Type == MissionThing.Lamp ? match.LampOf(n) : t.Type == MissionThing.Chair ? match.ChairOf(n) : t.Type == MissionThing.Door ? match.IsOpenNow(t) ? 1 : 0 : match.OwnerOf(t), match.CarrierOf(t)))] : [];
        ReadStory(match);
        Village = VillageView.Of(match);
        Called.Clear();
        foreach ((int slot, string name) in match.NamedUnits()) Called[slot] = name;
        Sight = match.LookOfMission() is >= 0 and var sight ? OnGround(match.World.Map, sight) : null;
        Harbour = HarbourView.Of(match);
        ReadFields(world, view, all, water);
        Hacks.Clear();
        for (int i = 0; i < Count; i++)
        {
            if (!Alive[i]) continue;
            if (Kind[i] == Mover.Fixed && Team[i] != _own)
            {
                (Passwords[i], Sealed[i]) = (world.PasswordsLeft(i), false);
                for (int j = 0; j < Count && !Sealed[i]; j++) Sealed[i] = Alive[j] && Team[j] == Team[i] && world.TypeOf(j).Jams > 0 && world.DistanceBetween(i, j) < (long)world.JamsWithin(j) * world.JamsWithin(j);
            }
            if (Kind[i] == Mover.Fixed && world.IsHacked(i))
            {
                int hacker = world.HackerOf(i), left = world.HackLeft(i);
                Hacks.Add(new HackView(i, hacker >= 0 && Alive[hacker] ? hacker : -1, true, left / (float)World.HackTicks, left, Team[i] != _own));
            }
            else if (world.BreakInOf(i) is > 0 and var part && Alive[world.Aim[i]]) Hacks.Add(new HackView(world.Aim[i], i, false, part / 1000f, 0, Team[i] == _own));
        }
        Charms.Clear();
        for (int i = 0; i < Count; i++)
        {
            int by = world.CharmerOf(i);
            // Whose unit it was sees what became of it, as long as he sees it.
            if (by >= 0 && Alive[i]) Charms.Add(new CharmView(i, Alive[by] ? by : -1, true, 1, Team[i] == _own));
            else if (Alive[i] && world.LureOf(i) is >= 0 and var lure && Alive[lure] && world.CharmerOf(lure) < 0 && world.LuredOf(i) > 0) Charms.Add(new CharmView(lure, i, false, world.LuredOf(i) / 1000f, Team[i] == _own));
        }
        Storms.Clear();
        foreach (Storm storm in world.Storms)
        {
            int half = storm.Radius * 3 / 4;
            if (all || storm.Side == _own || view.Vision.Sees(storm.X, storm.Y) || view.Vision.Sees(storm.X + half, storm.Y) || view.Vision.Sees(storm.X - half, storm.Y) || view.Vision.Sees(storm.X, storm.Y + half) || view.Vision.Sees(storm.X, storm.Y - half))
                Storms.Add(new StormView(OnGroundAt(world.Map, storm.X, storm.Y, water), storm.Radius / 1000f, storm.Since, storm.Until - Tick, storm.Side == _own));
        }
        ReadWalls(world, view, all);
        ReadVehicles(world, view, all, water);
        ReadUpgrades(world);
        ReadAllies(match);
        ReadPlans(match);
        ReadBoons(match, view, all, water);
        ReadGiants(match, view, all);
        ReadSpies(match, all);
        ReadIsle(match);
        Shots.Clear();
        foreach (Shot shot in world.Shots)
        {
            (int x, int y) = shot.At(Tick);
            if (!all && shot.Team != _own && !view.Vision.Sees(x, y) && !(shot.Target >= 0 && world.Team[shot.Target] == _own)) continue;
            Shots.Add(new ShotView(shot.Gun, shot.Team, OnGroundAt(world.Map, shot.FromX, shot.FromY, water), OnGroundAt(world.Map, shot.ToX, shot.ToY, water) + (shot.TargetId <= -2 ? Vector3.Up * WallModels.Middle : Vector3.Zero), shot.Start, shot.Land, shot.Shooter));
        }
        Powers.Clear();
        for (int p = 0; p < match.Players.Length; p++)
        {
            int[] types = [.. match.PowersOf(p).Select(i => world.Type[i])];
            if (types.Length > 0) Powers.Add(new PowerState(p, world.SideOf(p), types, match.Countdown(p), Math.Max(match.ChargeNeeded(p), match.Countdown(p)), match.IsHeld(p), match.PowersOf(p).All(world.IsHacked)));
        }
        Strikes.Clear();
        foreach (Strike strike in match.Strikes)
        {
            int from = world.SlotOf(strike.Source);
            Strikes.Add(new StrikeState(strike.Number, strike.Power, strike.Player, world.SideOf(strike.Player), strike.Start, strike.Done, strike.Washed / 1000f, from, new Vector3(strike.From.X / 1000f, 0, strike.From.Y / 1000f),
                from >= 0 ? new Vector3(world.X[from] / 1000f, GroundAt(world.Map, world.X[from], world.Y[from]), world.Y[from] / 1000f) : null, [.. strike.Places.Select(p => new Vector3(p.X / 1000f, GroundAt(world.Map, p.X, p.Y), p.Y / 1000f))],
                new Vector3(strike.X / 1000f, GroundAt(world.Map, strike.X, strike.Y), strike.Y / 1000f), [.. strike.Plan.TakeWhile(h => h.Tick < world.Tick + 4 * Tide.TicksPerSecond)], [.. strike.Landed], [.. strike.Stopped], [.. strike.Hunters], strike.Health, world.Map.IsTurned(world.StartOf(strike.Player))));
        }
    }

    /// <summary>The height of a soldier: on the ground or a roof, up to his neck in the sea, on the ice under his feet, or somewhere on a jump.</summary>
    private float OnFoot(World world, int i, float ground, int cell, float water)
    {
        UnitType type = world.TypeOf(i);
        Crosses[i] = world.CrossingOf(i);
        OnIce[i] = type.Skates && ground < water - 0.1f && Crosses[i] == Crossing.None;
        if (OnIce[i]) return water + 0.15f;
        if (Crosses[i] == Crossing.None) return Math.Max(ground + RoofOf(world.Map, cell) + (world.IsOnWall(i) ? WallModels.Top : 0), water - (type.Skates || !world.Floats(i) ? 1.9f : 1.2f));
        (int from, int to) = world.CrossingPlaces(i);
        Vector3 start = OnGround(_map, from), end = OnGround(_map, to);
        (start.Y, end.Y) = (Math.Max(start.Y + RoofOf(_map, from), water - 1.9f), Math.Max(end.Y + RoofOf(_map, to), water - 1.9f));
        (Crossed[i], Landing[i], DownIn[i]) = (world.CrossedOf(i) / 1000f, end, world.LandsIn(i));
        if (Crosses[i] != Crossing.Leap) return Math.Max(ground, Math.Min(start.Y, end.Y));
        float part = Crossed[i], high = 5 + 0.16f * start.DistanceTo(end) + 0.35f * Math.Abs(end.Y - start.Y);
        return Math.Max(Mathf.Lerp(start.Y, end.Y, part) + high * 4 * part * (1 - part), ground + Math.Min(1, 6 * part * (1 - part)));
    }

    private static PatrolView ReadPatrol(World world, int i)
    {
        (int[] points, bool circle, int next, bool back) = world.PatrolOf(i);
        return new PatrolView(points.Length, circle, points[0], next, back);
    }

    private static Vector3 OnGroundAt(Map map, int x, int y, float water) => new(x / 1000f, Math.Max(GroundAt(map, x, y), water), y / 1000f);

    /// <summary>How high an aircraft is now. It climbs when it leaves its field and comes down on the way to it.</summary>
    /// <param name="deck">The height of the place where it stands, when that is on another aircraft.</param>
    private static float AltitudeOf(World world, int i, float water, float? deck)
    {
        UnitType type = world.TypeOf(i);
        float height = type.Height + 5;     // above the sea at Ebb, so that it does not jump over every bump
        if (!type.Jet) return height * Mathf.SmoothStep(0, 1, Math.Min(1, 0.35f + (world.Tick - world.Born[i]) / 40f));
        (int x, int y)? pad = world.PadPlace(i);
        // On sea legs or floats the field is higher than the ground.
        float floor = height;
        if (deck is { } high) floor = high;
        else if (pad is { } p && world.FieldOf(i) is >= 0 and var field)
        {
            bool floats = world.Legs[field] && world.Map.NeverCloses(Mover.Ship, world.CellOf(field));
            floor = Math.Max(BuildingModels.HeightOf(GroundAt(world.Map, world.X[field], world.Y[field]), water, world.Legs[field] && !floats, floats), Math.Max(GroundAt(world.Map, p.x, p.y), water)) + 1.3f;
        }
        if (world.Air[i] == AirState.Landed) return floor;
        float up = Mathf.SmoothStep(0, 1, Math.Min(1, (world.Tick - world.AirSince[i]) / 50f));
        if (world.Air[i] == AirState.Returning && pad is { } place)
        {
            float far = new Vector2(world.X[i] - place.x, world.Y[i] - place.y).Length() / 1000;
            return Mathf.Lerp(floor, height, Mathf.SmoothStep(2, 75, far));
        }
        // Only a start from the field begins on the ground.
        return pad is { } from && new Vector2(world.X[i] - from.x, world.Y[i] - from.y).Length() < 90_000 && world.AirSince[i] > world.Born[i] ? Mathf.Lerp(floor, height, up) : height;
    }

    /// <summary>What is special about a building. Returns the height of its floor.</summary>
    private float ReadBuilding(Match match, int i, float ground, float water)
    {
        World world = match.World;
        UnitType type = world.TypeOf(i);
        Floats[i] = type.OnWater || world.Legs[i] && world.Map.NeverCloses(Mover.Ship, world.CellOf(i));
        Legs[i] = world.Legs[i] && !Floats[i];
        // The rules know which weapons are off: some are fed by soldiers beside them. Everything else follows the power of its owner.
        bool starved = type.Damage > 0 || type.Dome > 0 ? world.NoPower[i] : type.Power < 0 && match.Players[world.Player[i]].LowPower && !type.OnVent;
        Asleep[i] = world.IsStopped(i) || starved;
        Unpowered[i] = starved && type.Tab == Tab.Defences && !world.IsFolding(i);
        Born[i] = world.Born[i];
        (Unfolded[i], FoldsUp[i]) = (world.UnfoldedOf(i) / 1000f, world.FoldsUp(i));
        Works[i] = false;
        // Who watches a factory sees that it is busy, also the enemy's.
        foreach (Job job in match.Players[world.Player[i]].Queue) if (job.State == JobState.Working && job.Maker == world.IdOf(i)) Works[i] = true;
        return BuildingModels.HeightOf(Floats[i] || Legs[i] ? ground : FloorOf(world.Map, type, i, world.X[i], world.Y[i]), water, Legs[i], Floats[i]);
    }

    /// <summary>A building as it was when it was last in sight. Only the sea around it goes on, because everybody knows the tide.</summary>
    private void Recall(Match match, int i, Snapshot? before)
    {
        World world = match.World;
        (int x, int y, int health, _) = world.Views[_own].LastSeen(i);
        float ground = GroundAt(world.Map, x, y);
        if (before != null && before.Id[i] == Id[i] && (before.Alive[i] || before.Remembered[i])) (Heading[i], Legs[i], Floats[i]) = (before.Heading[i], before.Legs[i], before.Floats[i]);
        else (Heading[i], _) = (Mathf.Atan2(world.FaceX[i], world.FaceY[i]), ReadBuilding(match, i, ground, 0));
        if (!Legs[i] && !Floats[i]) ground = FloorOf(world.Map, world.TypeOf(i), i, x, y);
        (Unfolded[i], FoldsUp[i]) = (1, false);
        Place[i] = new Vector3(x / 1000f, BuildingModels.HeightOf(ground, Battle.SeaAt(world.Map.Clock, Tick), Legs[i], Floats[i]), y / 1000f);
        Health[i] = health / (world.TypeOf(i).Health * 100f);
        (Asleep[i], Unpowered[i], Works[i], Born[i], Aim[i]) = (true, false, false, 0, -1); // whether it has power now nobody knows
    }

    /// <summary>The same order with the ids of the units instead of their slots, as the rules want it. A strike and a drawing have places there.</summary>
    public Command WithIds(Command order) => order.Kind is OrderKind.Strike or OrderKind.Draw ? order : order with { Units = [.. order.Units.Select(i => Id[i])], Target = order.Target < 0 || order.Kind == OrderKind.LayMines ? order.Target : Id[order.Target] };

    /// <summary>Whether the player has ever seen a place.</summary>
    public bool Sees(Vector3 place) => SeesAt((int)(place.X * 1000), (int)(place.Z * 1000));
    public bool Knows(Vector3 place) => KnowsAt((int)(place.X * 1000), (int)(place.Z * 1000));
    /// <param name="cell">A cell of the Map.</param>
    public bool Knows(int cell) => KnowsAt(_map.CentreX(cell), _map.CentreY(cell));

    private bool SeesAt(int x, int y)
    {
        int cell = _grid.CellAt(x, y), column = cell % _grid.Wide;
        return (InSight[cell / _grid.Wide * _grid.Words + column / 64] >> column % 64 & 1) != 0;
    }

    private bool KnowsAt(int x, int y)
    {
        int cell = _grid.CellAt(x, y), column = cell % _grid.Wide;
        return (Known[cell / _grid.Wide * _grid.Words + column / 64] >> column % 64 & 1) != 0;
    }

    /// <summary>Height of what is under a unit as it is drawn, in m: the ground, or the road of a bridge.</summary>
    /// <summary>The ground under a building: the floor lies on its highest place, and a foundation fills what is lower. On flat ground both are the ground in the middle.</summary>
    public static (float Floor, float Low) BedOf(Map map, UnitType type, int x, int y)
    {
        float middle = GroundAt(map, x, y), low = middle, high = middle;
        for (int across = -2; across <= 2; across++)
            for (int along = -2; along <= 2; along++)
            {
                float here = GroundAt(map, x + across * (type.Wide * Map.CellSize / 4 - 200), y + along * (type.Deep * Map.CellSize / 4 - 200));
                (low, high) = (Math.Min(low, here), Math.Max(high, here));
            }
        return high - low < 0.9f ? (middle, middle) : (high - 0.15f, low);
    }

    public static float GroundAt(Map map, int x, int y) => map.OnIsle is { } isle && isle.HeightAt(x, y) is >= 0 and var deck ? IsleView.Raised(map, isle, x, y, deck) : map.BridgeAt(map.CellAt(x, y)) is >= 0 and var bridge && map.Bridges[bridge] is { Stands: true, Plan.Crane: false } ? map.Bridges[bridge].Plan.Deck / 1000f : Landscape.Of(map).HeightAt(x / 1000f, y / 1000f);

    /// <summary>The height of a flat roof on which soldiers stand, in m above the ground. 0 where there is no house.</summary>
    public static float RoofOf(Map map, int cell) => map.KindAt(cell).IsRoof ? map.HouseAt(cell) is >= 0 and var house && house < _ruined.Length && _ruined[house] ? 1.2f : 6.5f : 0;

    /// <summary>The middle of a cell, on the ground.</summary>
    public static Vector3 OnGround(Map map, int cell) =>
        new(map.CentreX(cell) / 1000f, map.IsIce(cell) ? Map.IceTop / 1000f : GroundAt(map, map.CentreX(cell), map.CentreY(cell)), map.CentreY(cell) / 1000f);
}
