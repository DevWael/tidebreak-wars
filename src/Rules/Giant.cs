namespace TidebreakWars.Rules;

/// <summary>What can be shot off a giant. Main is its great weapon, Side the shield of the one and the hammer of the other, Back the drones or the chimneys.</summary>
public enum GiantPart : byte { Main, Side, Back, Leg }

/// <summary>How a giant is built: where its feet stand, how it walks and what its parts take.</summary>
/// <param name="Feet">Where each foot rests, in mm: to the side, and forward.</param>
/// <param name="Groups">Which feet are lifted together, one after the other.</param>
/// <param name="Lift">Ticks that a foot is in the air. Pause: ticks from one group to the next.</param>
/// <param name="Parts">What each part takes, in percent of the health of the whole.</param>
/// <param name="Shield">Hit points of the shield, and how many come back in a second while it stands in deep water.</param>
/// <param name="Close">How near it goes to a building or another giant, in mm from the walls.</param>
/// <param name="Long">How far it reaches when it lies on the ground, in mm.</param>
public sealed record GiantPlan(string Id, (int Side, int Ahead)[] Feet, int[][] Groups, int Lift, int Pause, int[] Parts, int Shield, int Refill, string SideGun, string BackGun, int Close, int Long)
{
    public static readonly GiantPlan[] All =
    [
        // Calm: one leg after the other, across.
        new("longlight", [(15_000, 15_000), (-15_000, 15_000), (15_000, -15_000), (-15_000, -15_000)], [[0], [3], [1], [2]], 22, 27, [24, 20, 16, 26], 4500, 130, "", "keep-drones", 70_000, 58_000),
        // Heavy: three legs at once, and the ground shakes.
        new("domna", [(17_000, 14_000), (-17_000, 14_000), (17_500, 0), (-17_500, 0), (17_000, -14_000), (-17_000, -14_000)], [[0, 3, 4], [1, 2, 5]], 16, 30, [22, 24, 16, 26], 0, 0, "furnace-hammer", "", 15_000, 44_000),
    ];
    public static GiantPlan Of(UnitType type) => Array.Find(All, p => p.Id == type.Id) ?? throw new KeyNotFoundException($"There is no giant '{type.Id}' in GiantPlan.All");
}

/// <summary>A giant in a match, beside what every unit has. All of it is saved and counts in the fingerprint.</summary>
public sealed class Giant
{
    /// <summary>Its number as a unit: see World.IdOf.</summary>
    public int Unit { get; internal set; }
    /// <summary>The tick in which it is awake, and the one in which its fall began, or 0.</summary>
    public int WakesAt { get; internal set; }
    public int FellAt { get; internal set; }
    /// <summary>The direction in which it falls, 1000 long, and the player who has felled it, or -1.</summary>
    public int FallX { get; internal set; }
    public int FallY { get; internal set; }
    public int FelledBy { get; internal set; } = -1;
    /// <summary>What each part still takes, in 1/100 of a hit point. 0: it is gone.</summary>
    public readonly int[] Parts = new int[4];
    /// <summary>The leg that is gone, or -1.</summary>
    public int LostLeg { get; internal set; } = -1;
    /// <summary>What the shield still swallows, in 1/100 of a hit point, and the tick of its last hit.</summary>
    public int Shield { get; internal set; }
    public int ShieldHit { get; internal set; } = -10_000;
    // Each foot: where it stands or comes down, where it was, and the tick in which it was lifted, or 0 while it stands.
    public readonly int[] FootX = new int[6], FootY = new int[6], FromX = new int[6], FromY = new int[6], Lifted = new int[6];
    /// <summary>The group of feet that is next, and the tick from which it may be lifted.</summary>
    public int Turn { get; internal set; }
    public int NextStep { get; internal set; }
    /// <summary>The ticks from which the weapon at its side and the one on its back can fire again, and when they did.</summary>
    public int SideAt { get; internal set; }
    public int BackAt { get; internal set; }
    public int Struck { get; internal set; } = -10_000;
    /// <summary>Where the hammer comes down, or where the eruption falls, in mm.</summary>
    public int AtX { get; internal set; }
    public int AtY { get; internal set; }
    /// <summary>The id of what it walks up to before it goes on, plus 1, or 0.</summary>
    public int Prey { get; internal set; }

    public bool Has(GiantPart part) => Parts[(int)part] > 0;
    public bool Falls => FellAt > 0;
}

/// <summary>A giant that lies on the ground, for the rest of the match. Soldiers find cover behind it.</summary>
/// <param name="Left">The parts that it still had, one bit each.</param>
public readonly record struct GiantWreck(int Type, byte Player, int X, int Y, int FaceX, int FaceY, int FallX, int FallY, int Left, int LostLeg, int Tick);
