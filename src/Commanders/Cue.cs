namespace TidebreakWars.Commanders;

/// <summary>
/// Something about one enemy that the player has just seen or heard. <see cref="Talk"/> notes when it was last and first so.
/// The names in lines.csv are these with hyphens: LostAir is lost-air.
/// </summary>
public enum Cue : byte
{
    /// <summary>Shots between him and the player, where the player sees both sides.</summary>
    Fight,
    /// <summary>The same, and an aircraft or drone of the player is shot at.</summary>
    OurAircraft,
    /// <summary>The same, and a tank of his takes part; on both sides a tank.</summary>
    HisTanks, TankBattle,
    /// <summary>The player shoots from the land at something of his that swims.</summary>
    ShoreGuns,
    /// <summary>The player has three boats or more, and one of them has just fought him.</summary>
    ManyBoats,
    /// <summary>In sight: something that flies, swims, drives on tracks or wheels, dives, or can lay a bridge of floats and does it.</summary>
    Air, Boats, Tanks, Submarine, Rig,
    /// <summary>In sight: two or more of his vehicles on ground that the Flood covers.</summary>
    TanksOnSand,
    /// <summary>The player knows a factory or shipyard of his.</summary>
    Yard,
    /// <summary>He has the weapon of mass destruction of his country. Everybody is told that.</summary>
    WeaponStands,
    /// <summary>His side holds more vents than the player's, or one close to the home of the player. Everybody hears who takes a vent.</summary>
    MoreVents, FarVent,
    /// <summary>He took a vent or a building from the player, or destroyed one.</summary>
    TookOurs,
    /// <summary>The player saw it fall: anything, three vehicles, ships or aircraft that the player's side shot at almost the same time, or one of a kind. A bridge of the map counts too.</summary>
    LostOne, LostMany, LostAir, LostBoat, LostFast, LostExtractor, LostBridge, Drowned,
    /// <summary>The player did something well: see <see cref="Talk"/>.</summary>
    Deed,
    /// <summary>The player struck without a fight before, or with something that hides.</summary>
    Quiet,
    /// <summary>Three units of the player crossed water, on a bridge or hovering.</summary>
    Crossing,
    /// <summary>The player repaired as much as one and a half whole units after a fight.</summary>
    Repaired,
    /// <summary>His side has lost its last building while others fight on. Everybody hears that.</summary>
    Out,
    /// <summary>He is ahead, or behind, as far as the player can know.</summary>
    Ahead, Behind,
}
