namespace TidebreakWars.Rules;

/// <summary>What the walking island does now.</summary>
/// <remarks>Sleeps: an island like any other. Rises: it stands up. Walks. Stands: it is where it wanted to go and waits for low water. Kneels: it goes down. Sits: soldiers and tanks can go up. Shakes: it is about to stand up. Tramples: it stands over a base.</remarks>
public enum IsleState : byte { Sleeps, Rises, Walks, Stands, Kneels, Sits, Shakes, Tramples }

/// <summary>What the parts of the walking island are.</summary>
public enum IslePart : byte { Gun, Hangar, Yard, Shield, Leg, Heart }

/// <summary>A place that will be hit: everybody sees it before. A ring, or with a second place a line that burns.</summary>
/// <param name="From">The tick from which it shows, and the one in which it is hit.</param>
/// <param name="Part">The number of the part that shoots.</param>
public readonly record struct IsleMark(int X, int Y, int ToX, int ToY, int Reach, int From, int At, int Part)
{
    public bool IsLine => X != ToX || Y != ToY;
}

/// <summary>What a level means for the walking island.</summary>
/// <param name="Speed">How fast it walks, in mm a tick.</param>
/// <param name="Tough">What its parts take, in percent of the table, for one player.</param>
/// <param name="Money">What its yard and its hangar send with the first tide, in brine-fire, for one player.</param>
/// <param name="Guns">Ticks between two salvos of a gun.</param>
/// <param name="Harm">What its salvos and its burning line do, in percent.</param>
public readonly record struct IsleLevel(int Speed, int Tough, int Money, int Guns, int Harm)
{
    public static IsleLevel Of(BotLevel level) => level switch
    {
        BotLevel.Easy => new(58, 28, 700, 30 * Tide.TicksPerSecond, 45),
        BotLevel.Medium => new(68, 75, 2600, 18 * Tide.TicksPerSecond, 85),
        BotLevel.Hard => new(72, 195, 5200, 15 * Tide.TicksPerSecond, 100),
        _ => new(76, 310, 9500, 12 * Tide.TicksPerSecond, 120),
    };
}

/// <summary>
/// How the walking island is built. All places are in mm from its middle: to its left side, and ahead. The model in tools/blender/isle.py and
/// game/IsleModel.cs have the same numbers.
/// </summary>
public static class IslePlan
{
    /// <summary>Its outline is an oval, half as wide and half as long as this.</summary>
    public const int Wide = 112_000, Long = 72_000;
    /// <summary>From the ground to its lower terrace while it kneels, and to its belly while it stands.</summary>
    public const int Deck = 17_000, Stands = 30_000;
    /// <summary>The peak in the middle, with the heart in it. Nobody drives there.</summary>
    public const int PeakAhead = -12_000, PeakWide = 42_000, PeakLong = 27_000;
    /// <summary>Half as wide as a ramp, and how far it reaches from the middle of the island.</summary>
    public const int RampHalf = 8_000, RampEnd = 112_000, SideRampEnd = 146_000, RampTop = 60_000, SideRampTop = 92_000;
    /// <summary>The ramps in front lie this far to each side, and those at the sides this far ahead.</summary>
    public const int RampSide = 34_000, SideRampAhead = -34_000;

    public static readonly (IslePart Kind, string Type, int Side, int Ahead)[] Parts =
    [
        (IslePart.Gun, "isle-gun", 66_000, 32_000), (IslePart.Gun, "isle-gun", -66_000, 32_000), (IslePart.Gun, "isle-gun", 90_000, -2_000), (IslePart.Gun, "isle-gun", -90_000, -2_000), (IslePart.Gun, "isle-gun", 0, -56_000),
        (IslePart.Hangar, "isle-hangar", 0, 52_000), (IslePart.Yard, "isle-yard", -58_000, -24_000), (IslePart.Shield, "isle-shield", 58_000, -24_000),
        // The legs have no fixed place: they are where their feet are. Their order is that of Feet.
        (IslePart.Leg, "isle-leg", 0, 0), (IslePart.Leg, "isle-leg", 0, 0), (IslePart.Leg, "isle-leg", 0, 0), (IslePart.Leg, "isle-leg", 0, 0), (IslePart.Leg, "isle-leg", 0, 0), (IslePart.Leg, "isle-leg", 0, 0),
        (IslePart.Heart, "isle-heart", 0, PeakAhead),
    ];
    public const int FirstLeg = 8, Heart = 14;
    /// <summary>Where the feet rest, and where the legs join the island.</summary>
    public static readonly (int Side, int Ahead)[] Feet = [(112_000, 84_000), (-112_000, 84_000), (148_000, 0), (-148_000, 0), (112_000, -84_000), (-112_000, -84_000)];
    public static readonly (int Side, int Ahead)[] Hips = [(80_000, 46_000), (-80_000, 46_000), (102_000, 0), (-102_000, 0), (80_000, -46_000), (-80_000, -46_000)];
    /// <summary>Three legs stand while the other three are lifted.</summary>
    public static readonly int[][] Groups = [[0, 3, 4], [1, 2, 5]];

    /// <summary>Ticks that three legs are in the air. When it runs they are quicker.</summary>
    public static int LiftFor(int act) => act == 3 ? 33 : 50;

    /// <summary>What its parts take and what it has to spend against so many players, in percent of what it has against one. The second player brings the most: two can do two things at once.</summary>
    public static int ToughFor(int players) => players switch { 1 => 100, 2 => 200, 3 => 220, _ => 250 };
    public static int MoneyFor(int players) => players switch { 1 => 100, 2 => 185, 3 => 190, _ => 210 };

    /// <summary>So many parts have to be gone until its rock breaks off, and until its heart lies open.</summary>
    public const int Breaks = 5, Opens = 9;

    /// <summary>From its last hit until it lies in the sea, and until the match is over.</summary>
    public const int DropsAfter = 168, FallsFor = 17 * Tide.TicksPerSecond;
    public const int RisesFor = 14 * Tide.TicksPerSecond, KneelsFor = 10 * Tide.TicksPerSecond, ShakesFor = 12 * Tide.TicksPerSecond;

    /// <summary>How far a place is from the middle in the measure of the oval, in 1/1000: 1000 is the rim.</summary>
    public static int Oval(int side, int ahead) => Numbers.Sqrt(((long)side * side * 1_000_000 / ((long)Wide * Wide)) + ((long)ahead * ahead * 1_000_000 / ((long)Long * Long)));

    private static bool InPeak(int side, int ahead) => (long)side * side * 1000 / ((long)PeakWide * PeakWide) + (long)(ahead - PeakAhead) * (ahead - PeakAhead) * 1000 / ((long)PeakLong * PeakLong) < 1000;

    /// <summary>How far along a ramp a place lies, from 0 at its foot to 1000 at its top, or -1 beside the ramps. Edge: it is the wall of a ramp.</summary>
    public static int OnRamp(int side, int ahead, out bool edge)
    {
        edge = false;
        int off, along;
        if (ahead > RampTop && ahead < RampEnd && Math.Abs(Math.Abs(side) - RampSide) is var a && a < RampHalf + 2500) (off, along) = (a, (RampEnd - ahead) / ((RampEnd - RampTop) / 1000));
        else if (Math.Abs(side) > SideRampTop && Math.Abs(side) < SideRampEnd && Math.Abs(ahead - SideRampAhead) is var b && b < RampHalf + 2500) (off, along) = (b, (SideRampEnd - Math.Abs(side)) / ((SideRampEnd - SideRampTop) / 1000));
        else return -1;
        edge = off >= RampHalf;
        return Math.Clamp(along, 0, 1000);
    }

    /// <summary>Whether a place on the kneeling island is closed: the cliff around it, the walls of the ramps, the peak and what stands on it.</summary>
    public static bool IsWall(int side, int ahead)
    {
        int ramp = OnRamp(side, ahead, out bool edge), oval = Oval(side, ahead);
        if (ramp >= 0) return edge && (ramp > 120 || oval < 1010);
        if (oval > 1010) return false;
        if (oval > 900) return true;
        if (InPeak(side, ahead)) return true;
        foreach ((IslePart kind, _, int s, int a) in Parts)
        {
            if (kind is IslePart.Leg or IslePart.Heart) continue;
            long dx = side - s, dy = ahead - a;
            if (kind == IslePart.Hangar ? Math.Abs(dx) < 18_000 && Math.Abs(dy) < 9_000 : dx * dx + dy * dy < 7_000L * 7_000) return true;
        }
        return false;
    }

    /// <summary>How high the ground of the kneeling island is over the flats at a place, in mm, or -1 beside it.</summary>
    public static int HeightAt(int side, int ahead) => OnRamp(side, ahead, out _) is >= 0 and var ramp ? Deck * ramp / 1000 : Oval(side, ahead) < 1010 ? Deck : -1;
}

/// <summary>The walking island of a match. All of it is saved and counts in the fingerprint. The rules are in World.Isle.cs and Match.Isle.cs, the words in docs/walking-island.md.</summary>
public sealed class Isle
{
    /// <summary>Whose it is: the last player, who has nothing else.</summary>
    public byte Player { get; internal set; }
    public IsleLevel Level { get; internal set; }
    /// <summary>For how many players it is made.</summary>
    public int Defenders { get; internal set; }

    /// <summary>Its middle in mm, and where its front looks, 1000 long.</summary>
    public int X { get; internal set; }
    public int Y { get; internal set; }
    public int FaceX { get; internal set; }
    public int FaceY { get; internal set; } = 1000;
    public IsleState State { get; internal set; }
    /// <summary>The tick in which it began to do that.</summary>
    public int Since { get; internal set; }
    /// <summary>1: it comes. 2: its rock has broken off. 3: its heart lies open and it runs. Turned: the tick in which that began.</summary>
    public int Act { get; internal set; } = 1;
    public int Turned { get; internal set; }
    /// <summary>The tick in which its heart went out, or 0.</summary>
    public int FellAt { get; internal set; }

    /// <summary>The tick in which it took its first step, or 0: until then it looked like an island.</summary>
    public int WalkedAt { get; internal set; }

    /// <summary>The ids of its parts, in the order of IslePlan.Parts, and the tick in which each was lost, or 0.</summary>
    public readonly int[] Parts = new int[IslePlan.Parts.Length], Lost = new int[IslePlan.Parts.Length];
    /// <summary>Where each part was when it was lost: there it lies for the rest of the match.</summary>
    public readonly int[] LostX = new int[IslePlan.Parts.Length], LostY = new int[IslePlan.Parts.Length];
    /// <summary>Where the island was when its rock broke off, or a tick of 0. The rock lies there for the rest of the match.</summary>
    public int BrokeAt { get; internal set; }
    public int BrokeX { get; internal set; }
    public int BrokeY { get; internal set; }
    public int BrokeFaceX { get; internal set; }
    public int BrokeFaceY { get; internal set; }
    public int BrokeLift { get; internal set; }
    // Each foot: where it stands or comes down, where it was, and the tick in which it was lifted, or 0 while it stands.
    public readonly int[] FootX = new int[6], FootY = new int[6], FromX = new int[6], FromY = new int[6], Lifted = new int[6];
    /// <summary>The group of feet that is next, and the tick from which it may be lifted.</summary>
    public int Turn { get; internal set; }
    public int NextStep { get; internal set; }

    /// <summary>Where it kneels next, or where the base stands to which it goes.</summary>
    public int GoalX { get; internal set; }
    public int GoalY { get; internal set; }
    /// <summary>It does not kneel any more before it is there.</summary>
    public bool Ashore { get; internal set; }
    /// <summary>For each gun the tick from which it can fire again, and the same for the burning line.</summary>
    public readonly int[] Loaded = new int[5];
    public int EyesAt { get; internal set; }
    /// <summary>What will be hit, and when.</summary>
    public readonly List<IsleMark> Marks = [];
    /// <summary>The cells that it closes while it kneels, or none.</summary>
    internal readonly List<int> Walls = [];
    public bool Walled => Walls.Count > 0;
    internal int StompAt;
    /// <summary>One bit for each person among several who has no base any more. He plays on, and a friend can give him a new one.</summary>
    public int Down { get; internal set; }
    /// <summary>In a mission: it sits down for good and does nothing any more.</summary>
    public bool Rests { get; internal set; }

    public bool Has(int part) => Lost[part] == 0;
    public int Gone { get { int gone = 0; for (int n = 0; n < IslePlan.Heart; n++) if (Lost[n] != 0) gone++; return gone; } }
    public int LegsGone { get { int gone = 0; for (int n = 0; n < 6; n++) if (Lost[IslePlan.FirstLeg + n] != 0) gone++; return gone; } }
    public bool IsOpen => Act == 3;
    /// <summary>One can drive up on it, or could a moment ago.</summary>
    public bool IsDown => State is IsleState.Sits or IsleState.Shakes;

    /// <summary>How high it stands at a tick, from 0 while it kneels to 1000.</summary>
    public int Lift(int tick) => State switch
    {
        IsleState.Sleeps or IsleState.Sits or IsleState.Shakes => 0,
        IsleState.Rises => Math.Clamp((tick - Since) * 1000 / IslePlan.RisesFor, 0, 1000),
        IsleState.Kneels => 1000 - Math.Clamp((tick - Since) * 1000 / IslePlan.KneelsFor, 0, 1000),
        _ => 1000,
    };

    /// <summary>A place of the map as the island sees it: to its left side and ahead, in mm.</summary>
    public (int Side, int Ahead) Local(int x, int y)
    {
        long dx = x - X, dy = y - Y;
        return ((int)((dx * FaceY - dy * FaceX) / 1000), (int)((dx * FaceX + dy * FaceY) / 1000));
    }

    /// <summary>And back.</summary>
    public (int X, int Y) Place(int side, int ahead) => (X + (int)(((long)FaceX * ahead + (long)FaceY * side) / 1000), Y + (int)(((long)FaceY * ahead - (long)FaceX * side) / 1000));
}
