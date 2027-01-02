namespace TidebreakWars.Rules;

/// <summary>What a place to capture is. The forts and fortresses are those of the map; the others are laid out by the seed.</summary>
public enum LandmarkKind : byte { OilRig, Lighthouse, Hospital, RadioMast, Fort, Fortress, Crane }

/// <summary>
/// A neutral place that soldiers take and that does something for whoever holds it. It cannot be built, sold or destroyed:
/// see docs/rules.md. Match.Landmarks.cs runs them, and LandmarkPlan.cs decides where they are.
/// </summary>
/// <param name="cell">Where one stands to take it. For a building it is the middle of that.</param>
/// <param name="name">What the player reads.</param>
/// <param name="reach">How far it repairs or heals, in mm.</param>
/// <param name="posts">For a fort: the cells where its guns stand.</param>
public sealed class Landmark(LandmarkKind kind, int cell, string name, int reach, int[] posts)
{
    public readonly LandmarkKind Kind = kind;
    public readonly int Cell = cell, Reach = reach;
    public readonly string Name = name;
    /// <summary>The cells of the guns.</summary>
    public readonly int[] Posts = posts;
    /// <summary>The player who holds it, or -1.</summary>
    public int Owner { get; internal set; } = -1;
    /// <summary>The player who is taking it, or -1, and how far he is, from 0 to Match.TakeWork.</summary>
    public int Taker { get; internal set; } = -1;
    public int Taken { get; internal set; }
    /// <summary>Two sides stand there, so nobody gets on with it.</summary>
    public bool Contested { get; internal set; }
    /// <summary>For each gun its id, or -1 while there is none, and the tick from which a new one can come.</summary>
    internal readonly int[] Guns = [.. posts.Select(_ => -1)], GunFrom = new int[posts.Length];
    /// <summary>For a radio mast: when it listens next.</summary>
    public int NextLook { get; internal set; }

    public bool IsFort => Kind is LandmarkKind.Fort or LandmarkKind.Fortress;
    /// <summary>For a crane: its number among the bridges of the map, or -1.</summary>
    public int Bridge { get; init; } = -1;
    /// <summary>The id of its building in units.csv, or null for a fort: that is a part of the map.</summary>
    public string? Building => BuildingOf(Kind);
    public static string? BuildingOf(LandmarkKind kind) => kind switch { LandmarkKind.OilRig => "oil-rig", LandmarkKind.Lighthouse => "lighthouse", LandmarkKind.Hospital => "field-hospital", LandmarkKind.RadioMast => "radio-mast", _ => null };
}
