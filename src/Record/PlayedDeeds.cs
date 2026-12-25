using TidebreakWars.Rules;

namespace TidebreakWars.Record;

/// <summary>
/// What somebody did in a match that its end no longer shows. A <see cref="Witness"/> counts it. A match without a witness
/// has none of it, so nobody can say that it did not happen. A new one is a new property that is null at first.
/// </summary>
public sealed record PlayedDeeds
{
    /// <summary>How often the own team took a vent while the sea was out, and while it was in.</summary>
    public int EbbVents { get; init; }
    public int FloodVents { get; init; }
    /// <summary>Enemy units shot down at Ebb and at Flood. Drones that only live for a moment do not count.</summary>
    public int EbbKills { get; init; }
    public int FloodKills { get; init; }
    /// <summary>The most vents that the own team held from the first to the last moment of one Flood.</summary>
    public int HeldFlood { get; init; }
    /// <summary>The most enemy buildings destroyed in one Flood.</summary>
    public int FloodRaid { get; init; }
    /// <summary>The most own buildings that worked at the same time with the sea around them, at Flood.</summary>
    public int AtSea { get; init; }
    /// <summary>Wrecks of lost units that were collected.</summary>
    public int Wrecks { get; init; }
    /// <summary>The highest level of an own crew, from 0 to 3.</summary>
    public int TopRank { get; init; }
    /// <summary>Enemy buildings that own engineers took.</summary>
    public int Captured { get; init; }
    /// <summary>Own buildings that were destroyed or taken. Sold ones do not count.</summary>
    public int BuildingsLost { get; init; }
    /// <summary>The most points that the own team was behind. Always 0 with bases.</summary>
    public int Behind { get; init; }
    /// <summary>Weapons of mass destruction that were fired, by the player and by his enemies.</summary>
    public int Strikes { get; init; }
    public int EnemyStrikes { get; init; }

    internal bool MakesSense => EbbVents >= 0 && FloodVents >= 0 && EbbKills >= 0 && FloodKills >= 0 && HeldFlood >= 0 && FloodRaid >= 0 && AtSea >= 0 && Wrecks >= 0
        && TopRank is >= 0 and <= World.Ranks && Captured >= 0 && BuildingsLost >= 0 && Behind >= 0 && Strikes >= 0 && EnemyStrikes >= 0;
}
