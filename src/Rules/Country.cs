namespace TidebreakWars.Rules;

/// <summary>What a country does better than the others. Percent of what everybody else has, where nothing else is said.</summary>
/// <param name="Speed">How fast all its buildings work.</param>
/// <param name="Price">What units, buildings and sea legs cost.</param>
/// <param name="Income">What extractors, salvage and the command structure pay.</param>
/// <param name="Repair">How fast repairs go. Their price for each hit point stays the same.</param>
/// <param name="Factories">How fast units are made. Buildings are not.</param>
/// <param name="Vents">What extractors pay.</param>
/// <param name="BoatPrice">What hovercraft and other small boats cost.</param>
/// <param name="Reach">The range of long guns: everything that reaches 70 m or more, ships and turrets included.</param>
/// <param name="HeavyDamage">What tanks and other heavy vehicles do with a shot.</param>
/// <param name="LightPace">The speed of light vehicles, on land and as hovercraft. Whoever moves faster is also harder to hit: without that the first at a place would only be the first to be shot at.</param>
/// <param name="BoatPace">The speed of everything that swims: ships and hovercraft.</param>
/// <param name="Sight">How far units see. Buildings see as far as everybody's.</param>
/// <param name="FieldRepair">What vehicles that are left in peace repair of themselves in a second, in 1/10000 of their health.</param>
/// <param name="Wading">1: land vehicles are as fast in shallow water as on dry land.</param>
/// <param name="Legs">What sea legs cost.</param>
/// <param name="Units">What everything that moves costs.</param>
/// <param name="Aircraft">What everything that flies costs.</param>
/// <param name="Defences">What the buildings on the page Defences cost, without weapons of mass destruction.</param>
/// <param name="DefenceTaken">What a hit takes from these.</param>
/// <param name="FootPace">The speed of soldiers, not of warriors: each of these has a pace of its own.</param>
/// <param name="Infantry">What everything on the page Infantry costs.</param>
/// <param name="Drones">What attack drones and those who send them cost.</param>
/// <param name="Damage">What everything that shoots does with a shot. No country has it: it belongs to the level of a computer.</param>
/// <param name="Taken">What a hit takes from units, and half as far below 100 for buildings. This too belongs to the level.</param>
/// <param name="Buildings">What the buildings on the page Structures cost. Weapons of mass destruction cost everybody the same.</param>
public sealed record Bonus(int Speed = 100, int Price = 100, int Income = 100, int Repair = 100, int Factories = 100, int Vents = 100, int BoatPrice = 100, int Reach = 100,
    int HeavyDamage = 100, int LightPace = 100, int BoatPace = 100, int Sight = 100, int FieldRepair = 0, int Wading = 0, int Legs = 100, int Units = 100, int Buildings = 100, int Aircraft = 100, int Damage = 100, int Taken = 100,
    int Defences = 100, int DefenceTaken = 100, int FootPace = 100, int Infantry = 100, int Drones = 100)
{
    public static readonly Bonus None = new();

    /// <summary>
    /// The same with what a computer gets for its level. Easy gets nothing: it fights with what a person has. The others
    /// build faster and earn more, each level more than the one below, and Hard and Admiral have tougher crews. The menu says so.
    /// </summary>
    public Bonus With(BotLevel? level) => level switch
    {
        BotLevel.Medium => this with { Speed = Speed * 110 / 100, Income = Income * 115 / 100 }, // no tougher crews: with 10% less damage the Soviet Union won 62 of 100 instead of 50
        BotLevel.Hard => this with { Taken = Taken * 65 / 100, Damage = Damage * 110 / 100, Speed = Speed * 130 / 100, Income = Income * 130 / 100 },
        BotLevel.Admiral => this with { Taken = Taken * 50 / 100, Damage = Damage * 120 / 100, Speed = Speed * 150 / 100, Income = Income * 150 / 100 },
        _ => this,
    };

    /// <summary>Reads "factories=110 sight=115".</summary>
    internal static Bonus Read(Row row, string column)
    {
        Bonus bonus = None;
        foreach (string part in row.Text(column).Split(' ', StringSplitOptions.RemoveEmptyEntries))
        {
            string[] pair = part.Split('=');
            if (pair.Length != 2 || !int.TryParse(pair[1], out int to) || to < 0) throw row.Wrong(column, $"'{part}' is not a name with a whole number");
            bonus = pair[0] switch
            {
                "speed" => bonus with { Speed = to }, "price" => bonus with { Price = to }, "income" => bonus with { Income = to }, "repair" => bonus with { Repair = to },
                "factories" => bonus with { Factories = to }, "vents" => bonus with { Vents = to }, "boat_price" => bonus with { BoatPrice = to }, "reach" => bonus with { Reach = to },
                "heavy_damage" => bonus with { HeavyDamage = to }, "light_pace" => bonus with { LightPace = to }, "boat_pace" => bonus with { BoatPace = to },
                "sight" => bonus with { Sight = to }, "field_repair" => bonus with { FieldRepair = to }, "wading" => bonus with { Wading = to }, "legs" => bonus with { Legs = to },
                "units" => bonus with { Units = to }, "buildings" => bonus with { Buildings = to }, "aircraft" => bonus with { Aircraft = to },
                "defences" => bonus with { Defences = to }, "defence_taken" => bonus with { DefenceTaken = to }, "foot_pace" => bonus with { FootPace = to },
                "infantry" => bonus with { Infantry = to }, "drones" => bonus with { Drones = to },
                _ => throw row.Wrong(column, $"there is no bonus '{pair[0]}'"),
            };
        }
        return bonus;
    }
}

/// <summary>The two unions. A side of a match can hold countries of both when alliances are free.</summary>
public enum Union : byte { Nato, Soviet }

/// <summary>A country that a player can choose: one row of data/game/countries.csv. Its name, flag and colours belong to the drawing side.</summary>
public sealed class Country
{
    /// <summary>All of them, in the order of the table.</summary>
    public static readonly IReadOnlyList<Country> All = Read(Catalogue.BuiltIn("countries.csv"));

    public readonly int Index;
    public readonly string Id;
    public readonly Union Union;
    public readonly Bonus Bonus;

    private Country(int index, Row row) => (Index, Id, Union, Bonus) = (index, row.Text("id"), row.Choice<Union>("union"), Bonus.Read(row, "bonus"));

    /// <param name="table">The text of countries.csv. Experiments pass their own.</param>
    public static Country[] Read(string table) => [.. Row.Read(table).Select((row, n) => new Country(n, row))];

    /// <summary>The country with an id, or null when there is none: an old saved choice may name one.</summary>
    public static Country? Find(string? id) { for (int c = 0; c < All.Count; c++) if (All[c].Id == id) return All[c]; return null; }

    public static IEnumerable<Country> Of(Union union) => All.Where(c => c.Union == union);
}

/// <summary>The numbers of every type of unit for one player: those of the table, with the bonus of his country. Worked out once, before the match.</summary>
internal sealed class Edge
{
    private const int LongGun = 70_000;     // mm
    public readonly int[] Speed, Range, Damage, Sight, Price, Mends, Pace, Taken; // Pace: the speed in percent of the table. Damage in percent, Mends as in Bonus.FieldRepair
    public readonly bool Wades;

    public Edge(Catalogue types, Bonus bonus)
    {
        int[] Each(Func<UnitType, int> value) => [.. types.All.Select(value)];
        Pace = Each(t => (IsLight(t) ? bonus.LightPace : 100) * (IsBoat(t) ? bonus.BoatPace : 100) / 100 * (t.Tab == Tab.Infantry && t.Role != Role.Warrior ? bonus.FootPace : 100) / 100);
        Speed = Each(t => t.Speed * Pace[t.Index] / 100);
        _reach = bonus.Reach;
        Range = Each(t => Reach(t.Range));
        Damage = Each(t => (t.Mover == Mover.Land && t.Armour == Armour.Heavy ? bonus.HeavyDamage : 100) * bonus.Damage / 100);
        Taken = Each(t => t.IsBuilding ? (100 + bonus.Taken) / 2 * (IsDefence(t) ? bonus.DefenceTaken : 100) / 100 : bonus.Taken);
        Sight = Each(t => t.IsBuilding ? t.Sight : (int)((long)t.Sight * bonus.Sight / 100));
        Price = Each(t => t.Cost * bonus.Price / 100 * (t.IsBuilding ? t.Tab == Tab.Structures ? bonus.Buildings : 100 : bonus.Units * (t.Mover == Mover.Air ? bonus.Aircraft : 100) / 100) / 100 * (IsBoat(t) && t.Armour == Armour.Light ? bonus.BoatPrice : 100) / 100);
        Price = Each(t => Price[t.Index] * (IsDefence(t) ? bonus.Defences : t.Tab == Tab.Infantry ? bonus.Infantry : 100) / 100 * (t.Role == Role.Drone ? bonus.Drones : 100) / 100);
        Price = [.. Price, .. types.Upgrades.Select(u => u.Cost)];
        Mends = Each(t => t.Mends + (IsVehicle(t) ? bonus.FieldRepair : 0));
        Wades = bonus.Wading > 0;
    }

    /// <summary>A type is faster from now on, in percent.</summary>
    public void Hasten(int type, int percent) => (Speed[type], Pace[type]) = (Speed[type] * percent / 100, Pace[type] * percent / 100);

    private readonly int _reach;

    /// <summary>The range of a weapon for this player: only long guns gain by it.</summary>
    public int Reach(int range) => range >= LongGun ? (int)((long)range * _reach / 100) : range;

    private static bool IsDefence(UnitType type) => type.IsBuilding && type.Tab == Tab.Defences && type.Role is not (Role.Silo or Role.NationalWeapon);
    private static bool IsVehicle(UnitType type) => type.Mover is Mover.Land or Mover.Hover && type.Armour is Armour.Light or Armour.Heavy && !type.IsBuilding;
    private static bool IsLight(UnitType type) => IsVehicle(type) && type.Armour == Armour.Light;
    private static bool IsBoat(UnitType type) => type.Mover is Mover.Hover or Mover.Ship;
}
