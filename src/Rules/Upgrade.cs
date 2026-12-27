namespace TidebreakWars.Rules;

/// <summary>What an upgrade does. World.Upgrades.cs has the rules, and the numbers stand in data/game/upgrades.csv.</summary>
/// <remarks>
/// Arc: a hit jumps to one more enemy. Pack: a shield that swallows a part of the first harm. Jets: faster on the water. Fire: the
/// ground burns where a shot lands. Plates: the first hard hits do less. Vests: soldiers fight while they swim. Flares: for
/// a moment no shot hits. Marks: whoever is hit gets a condition of effects.csv. Arms: repairs also in battle. Dust:
/// shots at whoever drives miss. Shock: a hit hurts everybody beside the target. Parts: a lost one gives money back. Nets: who
/// stands still is hard to see. Wing: a small drone that shoots too.
/// </remarks>
public enum Gift : byte { Arc, Pack, Jets, Fire, Plates, Vests, Flares, Marks, Arms, Dust, Shock, Parts, Nets, Wing }

/// <summary>Something that a player buys once and that all his units of some kinds have from then on: one row of data/game/upgrades.csv.</summary>
public sealed class Upgrade
{
    /// <summary>Its place in the table, and its bit in World.Upgrades.</summary>
    public readonly int Number;
    public readonly string Id, Name, Text, Army;
    /// <summary>The page of the build menu: that of the units that get it.</summary>
    public readonly Tab Tab;
    public readonly Gift Gift;
    public readonly int Percent, Amount, Reach, Time;   // Reach in mm, Time in ticks
    public readonly Condition? Puts;
    public readonly Weapon? Gun;
    public readonly int Cost, BuildTicks;
    internal readonly string MadeBy;
    private readonly bool _boats, _armed, _light, _heavy;

    /// <summary>What the build menu and the queue take for a unit, after all real units: Catalogue.Kinds.</summary>
    public UnitType Type { get; internal set; } = null!;

    internal Upgrade(int number, Row row, Weapon[] weapons, Condition[] conditions)
    {
        Number = number;
        (Id, Name, Text, Army, MadeBy) = (row.Text("id"), row.Text("name"), row.Text("text"), row.Text("army"), row.Text("made_by"));
        (Tab, Gift) = (row.Choice<Tab>("tab"), row.Choice<Gift>("gift"));
        (Percent, Amount, Reach, Time) = (row.Number("percent"), row.Number("amount"), row.Number("reach_m") * 1000, row.Parts("time_ms", 1000 / Tide.TicksPerSecond));
        (Cost, BuildTicks) = (row.Number("cost", 1), row.Parts("build_ms", 1000 / Tide.TicksPerSecond));
        if (row.Text("puts") is not "" and var puts) Puts = conditions.FirstOrDefault(c => c.Id == puts) ?? throw row.Wrong("puts", $"'{puts}' is not in effects.csv");
        if (row.Text("weapon") is not "" and var gun) Gun = weapons.FirstOrDefault(w => w.Id == gun) ?? throw row.Wrong("weapon", $"'{gun}' is not in weapons.csv");
        foreach (string word in row.Text("for").Split(' ', StringSplitOptions.RemoveEmptyEntries))
            switch (word)
            {
                case "boats": _boats = true; break;
                case "armed": _armed = true; break;
                case "light": _light = true; break;
                case "heavy": _heavy = true; break;
                default: throw row.Wrong("for", $"'{word}' is not boats, armed, light or heavy");
            }
        if (Gift == Gift.Marks && Puts == null || Gift is Gift.Fire or Gift.Wing && Gun == null) throw row.Wrong("gift", "it needs a condition in puts, or a weapon");
        if (Reach > World.BucketSize && Gift is Gift.Arc or Gift.Shock) throw row.Wrong("reach_m", $"at most {World.BucketSize / 1000}");
    }

    /// <summary>Whether a type of unit gets it. A base vehicle has other things to do.</summary>
    public bool Suits(UnitType type) =>
        !type.IsBuilding && type.Upgrade == null && type.Role is not (Role.BaseVehicle or Role.None) && !type.IsSnare && (_boats ? type.Mover is Mover.Ship or Mover.Hover : type.Tab == Tab)
        && (!_armed || type.Damage > 0) && (!_light || type.Armour == Armour.Light) && (!_heavy || type.Armour == Armour.Heavy)
        && (Gift is not (Gift.Arc or Gift.Shock) || type.Guns.Any(g => g is { Blast: 0, Pierces: false, Around: false } && g.Flight != Flight.Flame)); // a shell with a blast, a rail or a flame hits several anyway

    internal static Upgrade[] Read(string table, Weapon[] weapons, Condition[] conditions) => [.. Row.Read(table).Select((row, n) => new Upgrade(n, row, weapons, conditions))];
}
