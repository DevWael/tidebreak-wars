namespace TidebreakWars.Game;

/// <summary>What is heard at a distance: the sound itself, nothing, or a distant rumble.</summary>
public enum Afar : byte { Same, Nothing, Rumble }

/// <summary>One thing that can be heard. Its files are Name.wav or .ogg, or Name0, Name1, ... in game/sounds: as many as there are.</summary>
/// <param name="Level">In dB. All files are equally loud (tools/sounds/level.py), so this alone decides what stands out.</param>
/// <param name="Gap">In thousandths of a second: so soon after itself it does not begin again at the same place. Shorter than the time between two shots.</param>
/// <param name="Else">What is played when there is no file of that name.</param>
public sealed record SoundRow(string Name, Weight Weight, int Gap, float Level, string Else = "", Afar Afar = Afar.Same);

/// <summary>
/// All sounds of a match that are no speech, no music and no loop. docs/sound.md says how to add files. A weapon can have
/// sounds of its own without a row here: shot_ID and impact_ID (weapons.csv), launch_ID and strike_ID (powers.csv).
/// </summary>
public static class SoundTable
{
    public static readonly SoundRow[] Rows =
    [
        // Shots
        new("rifle", Weight.Near, 90, -3, Afar: Afar.Nothing),
        new("bolt", Weight.Near, 40, -1, "lance"),
        new("lance", Weight.Near, 40, 1, Afar: Afar.Rumble),
        new("naval", Weight.Near, 40, 1, Afar: Afar.Rumble),
        new("missile", Weight.Near, 40, 0, Afar: Afar.Rumble),
        new("rocket", Weight.Near, 40, 1, "missile", Afar.Rumble),
        new("torpedo", Weight.Near, 40, 0),
        new("laser", Weight.Near, 80, -3),
        new("flak", Weight.Near, 150, 0),           // two rounds in one sound, and a volley has four
        // Where they land
        new("ping", Weight.Small, 110, -7, Afar: Afar.Nothing),
        new("hit", Weight.Near, 70, -2, Afar: Afar.Nothing),
        new("splash", Weight.Small, 70, -2, Afar: Afar.Nothing),
        new("blast", Weight.Near, 70, 2, "explode", Afar.Rumble),
        new("flame", Weight.Near, 300, -2, Afar: Afar.Nothing),
        new("freeze", Weight.Near, 300, -3, Afar: Afar.Nothing),
        new("power_down", Weight.Near, 400, -2, "zap", Afar.Nothing),
        new("dome_hit", Weight.Near, 90, -4, "ping", Afar.Nothing),
        new("dome_down", Weight.Near, 400, 2, "zap"),
        new("far", Weight.Far, 220, 0),             // all of them from far away
        // Losses. Only buildings and bridges are heard: units fall too often. "fall" is a house.
        new("explode", Weight.Near, 60, 3, Afar: Afar.Rumble),
        new("eruption", Weight.Near, 900, 7, "explode"),
        new("aground", Weight.Near, 900, 6, "explode"),
        new("foghorn", Weight.Near, 4000, 5, "explode"),
        new("sink", Weight.Near, 60, 3, "explode"),
        new("fall", Weight.Small, 120, -4, Afar: Afar.Nothing),
        // Walls: they borrow until they have sounds of their own
        new("wall_down", Weight.Near, 90, 4, "explode", Afar.Rumble),
        new("wall_up", Weight.Near, 500, -2, "raise", Afar.Nothing),
        new("gate", Weight.Small, 700, -5, "lock", Afar.Nothing),
        // Units at work
        new("lock", Weight.Own, 40, 1),
        new("boost", Weight.Own, 40, 1),
        // The special abilities, one for each way of working: tools/sounds/abilities.py, Battle.Abilities.cs. Ten at once are one that is a little louder.
        new("ability_surge", Weight.Near, 350, -4, "boost", Afar.Nothing),
        new("ability_ram", Weight.Near, 400, -2, "boost", Afar.Nothing),
        new("ability_quick", Weight.Near, 400, -5, "boost", Afar.Nothing),
        new("ability_salvo", Weight.Near, 450, -3, "boost", Afar.Nothing),
        new("ability_over", Weight.Near, 450, -4, "boost", Afar.Nothing),
        new("ability_jam", Weight.Near, 700, -5, "zap", Afar.Nothing),
        new("ability_sweep", Weight.Near, 900, -6, "sonar", Afar.Nothing),
        new("ability_jink", Weight.Near, 350, -5, "boost", Afar.Nothing),
        new("ability_burner", Weight.Near, 500, -3, "boost", Afar.Nothing),
        new("ability_steam", Weight.Near, 700, -4, "boost", Afar.Nothing),
        new("ability_head", Weight.Near, 450, -4, "boost", Afar.Nothing),
        new("ability_bay", Weight.Near, 600, -5, "boost", Afar.Nothing),
        new("ability_lock", Weight.Near, 350, -2, "lock", Afar.Nothing),
        new("ability_dig", Weight.Near, 700, -8, "lock", Afar.Nothing),
        new("ability_silent", Weight.Near, 600, -4, "dive", Afar.Nothing),
        new("ability_wipe", Weight.Near, 600, -6, "lock", Afar.Nothing),
        new("ability_magazine", Weight.Near, 400, -2, "boost", Afar.Nothing),
        new("promote", Weight.Own, 900, -4),
        new("leap", Weight.Near, 90, -2, "boost", Afar.Nothing),
        new("dig", Weight.Near, 300, -4, "capture", Afar.Nothing),
        new("dig_up", Weight.Near, 200, -1, "blast", Afar.Nothing),
        new("charm", Weight.Near, 400, -1, "lock"),
        new("charm_off", Weight.Near, 300, -2, "lock"),
        new("copy", Weight.Near, 200, -3, "lock", Afar.Nothing),
        new("copy_gone", Weight.Near, 120, -2, "ping", Afar.Nothing),
        new("storm", Weight.Small, 4200, -3, Afar: Afar.Nothing),
        new("drums", Weight.Small, 3900, -7, Afar: Afar.Nothing),
        new("hook", Weight.Near, 900, -4, "capture", Afar.Nothing),
        new("lift", Weight.Near, 200, -2, "lock", Afar.Nothing),
        new("drop", Weight.Near, 200, 0, "blast", Afar.Nothing),
        new("ice_step", Weight.Small, 350, -8, "ping", Afar.Nothing),
        new("charge", Weight.Near, 300, -5, "lock", Afar.Nothing),
        new("magnet", Weight.Near, 300, -1, "capture", Afar.Nothing),
        new("magnet_off", Weight.Near, 300, -3, "ping", Afar.Nothing),
        new("mirror", Weight.Near, 250, -4, "ping", Afar.Nothing),
        new("raise", Weight.Near, 300, -3, "capture", Afar.Nothing),
        // A new building: servo and latch of NATO, hammer and steam of the Soviet Union (tools/sounds/site.py)
        new("site_servo", Weight.Small, 700, -7, "raise", Afar.Nothing),
        new("site_latch", Weight.Small, 130, -11, "lock", Afar.Nothing),
        new("site_slam", Weight.Small, 120, -8, "hit", Afar.Nothing),
        new("site_steam", Weight.Small, 500, -9, "freeze", Afar.Nothing),
        new("ambush", Weight.Near, 300, -3, "copy", Afar.Nothing),
        new("flare", Weight.Near, 300, -1, "missile", Afar.Rumble),
        new("breaks", Weight.Near, 300, 0, "blast", Afar.Rumble),
        new("boat_down", Weight.Small, 500, -4, "capture", Afar.Nothing),
        new("settles", Weight.Near, 400, -3, "capture", Afar.Nothing),
        new("weld", Weight.Small, 300, -3, Afar: Afar.Nothing),
        new("bell", Weight.Small, 4000, -9, "", Afar.Nothing), // a village runs home: tools/sounds/life.py
        new("horn", Weight.Big, 700, -4, "", Afar.Same), // ships greet a victory: tools/sounds/horns.py
        new("truck_horn", Weight.Big, 250, -7, "", Afar.Same), // and vehicles, where the sea is out
        new("capture", Weight.Near, 400, -2),
        new("zap", Weight.Small, 700, -1),
        new("dive", Weight.Small, 400, -3),
        new("sonar", Weight.Small, 1500, -9),
        new("passby", Weight.Small, 1500, -5),
        // Weapons of mass destruction
        // The giants: tools/sounds/giants.py makes them.
        new("giant_begun", Weight.Big, 0, 5, "thunder"),
        new("giant_wakes_longlight", Weight.Big, 0, 5, "gates"),
        new("giant_wakes_domna", Weight.Big, 0, 5, "gates"),
        new("giant_step", Weight.Near, 60, 5, "blast"),
        new("giant_wade", Weight.Near, 60, 3, "splash"),
        new("giant_hammer", Weight.Near, 200, 3, "blast"),
        new("giant_part", Weight.Big, 100, 4, "explode"),
        new("giant_falls", Weight.Big, 400, 5, "sink"),
        new("giant_down", Weight.Big, 400, 8, "blast"),
        new("giant_light", Weight.Big, 200, 4, "rail"),
        new("giant_erupts", Weight.Big, 200, 5, "blast"),
        new("launch", Weight.Big, 40, 5),
        new("gates", Weight.Big, 40, 4, "launch"),
        new("hammer", Weight.Big, 40, 6, "blast"),
        new("thunder", Weight.Big, 120, 3, "blast"),
        new("rail", Weight.Big, 40, 4, "lance"),
        new("nuke", Weight.Big, 0, 7, "blast"),
        new("wave", Weight.Big, 0, 5),
        new("alarm", Weight.Warning, 0, -4, "siren"),
        // The tide, news and buttons: they have no place on the map
        new("siren", Weight.Warning, 0, -3),
        new("alert", Weight.Warning, 0, -5),
        new("taken", Weight.Warning, 0, -5),
        new("lost", Weight.Warning, 0, -5),
        new("arrive", Weight.Own, 500, -7),
        new("select", Weight.Own, 0, -2),
        new("order", Weight.Own, 0, -2),
        new("attack", Weight.Own, 0, -2, "order"),
        new("deny", Weight.Own, 0, -2),
        new("click", Weight.Small, 0, -2),
        new("chalk", Weight.Small, 120, -15),       // while somebody draws the plan: never louder than this
        new("chalkoff", Weight.Small, 120, -14),
    ];

    private static readonly Dictionary<string, SoundRow> _rows = Rows.ToDictionary(r => r.Name);
    public static SoundRow? Find(string name) => _rows.GetValueOrDefault(name);
}
