namespace TidebreakWars.Rules;

/// <summary>How something moves, and nothing else. What it is, is its number in the <see cref="Catalogue"/>.</summary>
/// <remarks>Fixed never moves and never minds the sea: a building. Tank is the old name for Land.</remarks>
public enum Mover { Land, Hover, Ship, Fixed, Tank = Land }

/// <summary>What it moves on, which decides how it likes each kind of ground.</summary>
public enum Tread : byte { Foot, Wheels, Tracks, Hover, Keel }

public enum Armour : byte { Infantry, Light, Heavy, Hull, Air }

public enum DamageType : byte { Bullet, Ap, He, Fire, Energy }

/// <summary>The one special thing a unit can do (F). Lock Down: more range, no movement. Surge Boost: a few fast seconds.</summary>
public enum Ability : byte { None, LockDown, SurgeBoost }

/// <summary>What a building is made for. Ground: land, and with sea legs any water. Water: it floats, and needs water that is always deep. Vent: right on a vent.</summary>
public enum Ground : byte { None, Ground, Water, Vent }

/// <summary>The parts of the build menu. None: it cannot be built.</summary>
public enum Tab : byte { None, Structures, Defences, Infantry, Vehicles, Aircraft, Ships }

/// <summary>All numbers of one type of unit: one row of data/game/units.csv. A building is a unit that never moves.</summary>
public sealed class UnitType
{
    public readonly int Index;
    public readonly string Id, Name, Faction, Model;
    public readonly Mover Mover;
    public readonly Armour Armour;
    /// <summary>Soldiers walk, heavy vehicles have tracks and light ones wheels.</summary>
    public Tread Tread => Mover switch { Mover.Hover => Tread.Hover, Mover.Land => Armour == Armour.Infantry ? Tread.Foot : Armour == Armour.Heavy ? Tread.Tracks : Tread.Wheels, _ => Tread.Keel };
    public readonly Ability Ability;
    public readonly int Cost;               // brine-fire
    public readonly int Health;             // hit points
    public readonly int Speed;              // mm per tick
    public readonly int Turn;               // how quickly the hull turns, in 1/1000 per tick
    public readonly int Sight;              // mm
    public readonly DamageType DamageType;
    public readonly int Damage;             // one shot or volley; 0 for a unit without a weapon
    public readonly int Reload;             // ticks
    public readonly int Range;              // mm
    public readonly int HitChance;          // percent, against a moving target
    /// <summary>How much it likes to shoot at each armour class, in percent. 0: its weapon cannot hit that at all.</summary>
    public readonly int[] Prefers;
    // A hull is a row of circles, so a ship is long and narrow instead of round.
    public readonly int Radius;             // mm
    public readonly int[] Hull;             // where the circles are, in mm from the middle
    public readonly int Reach;              // from the middle to the bow, in mm
    // Only for buildings.
    public readonly int Wide, Deep;         // the ground it covers, in cells of the map
    public readonly int Power;              // what it makes, or below 0 what it uses
    public readonly int Income;             // what it earns, in brine-fire a minute
    public readonly Ground StandsOn;
    public bool OnWater => StandsOn == Ground.Water;
    public bool OnVent => StandsOn == Ground.Vent;
    public readonly int BuildRange;         // new buildings may stand this near to it, in mm from wall to wall
    // How it is made.
    public readonly Tab Tab;                // where the build menu shows it
    public readonly int BuildTicks;         // with enough power
    public readonly int Supply;             // what it counts for in the army
    /// <summary>The buildings that make it: any one of them will do. The buildings that its side must have: all of them. Numbers in the catalogue.</summary>
    public int[] MadeBy { get; internal set; } = [];
    public int[] Needs { get; internal set; } = [];
    /// <summary>What this building makes, in the order of the table.</summary>
    public int[] Makes { get; internal set; } = [];
    /// <summary>Something it makes cannot swim, so it has to stand where the ground falls dry.</summary>
    public bool MakesLandUnits { get; internal set; }
    /// <summary>A player lives as long as one of these stands: what makes buildings or units.</summary>
    public bool IsCore => Makes.Length > 0;
    public bool IsBuilding => Mover == Mover.Fixed;

    internal UnitType(int index, Row row)
    {
        Index = index;
        (Id, Name, Faction, Model) = (row.Text("id"), row.Text("name"), row.Text("faction"), row.Text("model"));
        (Mover, Armour, Ability) = (row.Choice<Mover>("mover"), row.Choice<Armour>("armour"), row.Choice<Ability>("ability"));
        (Cost, Health) = (row.Number("cost", 1), row.Number("health", 1));
        (Speed, Turn, Sight) = (row.Parts("speed_mm_s", Tide.TicksPerSecond), row.Number("turn"), row.Number("sight_m") * 1000);
        (DamageType, Damage) = (row.Choice<DamageType>("damage_type"), row.Number("damage"));
        (Reload, Range, HitChance) = (row.Parts("reload_ms", 1000 / Tide.TicksPerSecond), row.Number("range_m") * 1000, row.Number("hit_percent"));
        if (Damage > 0 && (Reload == 0 || Range == 0)) throw row.Wrong("damage", "a weapon needs a reload time and a range");
        Prefers = [.. Enum.GetNames<Armour>().Select(a => row.Number("prefer_" + a.ToLowerInvariant()))];
        (Radius, Hull, Reach) = (row.Number("radius_mm", 1), row.Numbers("hull_mm"), row.Number("reach_mm", 1));
        (Wide, Deep, Power) = ((row.Number("width_m") * 1000 + Map.CellSize - 1) / Map.CellSize, (row.Number("depth_m") * 1000 + Map.CellSize - 1) / Map.CellSize, row.Numbers("power")[0]);
        (Income, BuildRange, StandsOn) = (row.Number("income"), row.Number("build_range_m") * 1000, row.Choice<Ground>("stands_on"));
        (Tab, BuildTicks, Supply) = (row.Choice<Tab>("tab"), row.Parts("build_ms", 1000 / Tide.TicksPerSecond), row.Number("supply"));
        if (IsBuilding != (Speed == 0) || IsBuilding != (Wide * Deep > 0) || IsBuilding != (StandsOn != Ground.None)) throw row.Wrong("mover", "a building is fixed, has no speed and covers some ground, and nothing else does");
    }
}

/// <summary>Every type of unit in the game. A type is its number in this list, which is its row in the table.</summary>
public sealed class Catalogue
{
    /// <summary>The table that is built into the program.</summary>
    public static readonly Catalogue Standard = new(BuiltIn("units.csv"), BuiltIn("damage.csv"));

    private readonly UnitType[] _types;
    private readonly int[] _against, _blow;

    /// <param name="units">The text of units.csv. Tests and experiments pass their own.</param>
    public Catalogue(string units, string damage)
    {
        _types = [.. Row.Read(units).Select((row, n) => new UnitType(n, row))];
        if (_types.DistinctBy(t => t.Id).Count() < _types.Length) throw new FormatException("Two units have the same id");
        Row[] made = [.. Row.Read(units)];
        foreach (UnitType type in _types)
        {
            int[] Named(string column) => [.. made[type.Index].Text(column).Split(' ', StringSplitOptions.RemoveEmptyEntries).Select(Find)];
            (type.MadeBy, type.Needs) = (Named("made_by"), Named("needs"));
            if (type.MadeBy.Length > 0 && type.BuildTicks == 0) throw made[type.Index].Wrong("build_ms", "it is made, so it takes time");
        }
        foreach (UnitType type in _types) type.Makes = [.. _types.Where(t => t.MadeBy.Contains(type.Index)).Select(t => t.Index)];
        foreach (UnitType type in _types) type.MakesLandUnits = type.Makes.Any(t => _types[t].Mover == Mover.Land);
        Row[] rows = [.. Enum.GetNames<DamageType>().Select(name => Row.Read(damage).First(r => r.Text("type") == name.ToLowerInvariant()))];
        string[] armour = [.. Enum.GetNames<Armour>().Select(a => a.ToLowerInvariant())];
        _against = [.. from a in _types from b in _types select a.Damage == 0 || a.Prefers[(int)b.Armour] == 0 ? 0
            : rows[(int)a.DamageType].Number(armour[(int)b.Armour]) * (b.IsBuilding ? rows[(int)a.DamageType].Number("structure") : 100) / 100];
        _blow = [.. _against.Select((percent, n) => percent * _types[n / _types.Length].Damage)];
    }

    /// <summary>The text of a table that is built into the program.</summary>
    public static string BuiltIn(string file)
    {
        using var reader = new StreamReader(typeof(Catalogue).Assembly.GetManifestResourceStream(file)!);
        return reader.ReadToEnd();
    }

    public int Count => _types.Length;
    public UnitType this[int type] => _types[type];
    public IReadOnlyList<UnitType> All => _types;

    public int Find(string id)
    {
        int type = Array.FindIndex(_types, t => t.Id == id);
        return type >= 0 ? type : throw new KeyNotFoundException($"There is no unit '{id}' in units.csv");
    }

    /// <summary>Percent of its damage that one type does to another. 0 when it cannot shoot at it.</summary>
    public int Against(int type, int enemy) => _against[type * _types.Length + enemy];

    /// <summary>What one hit takes away, in 1/100 of a hit point.</summary>
    public int Blow(int type, int enemy) => _blow[type * _types.Length + enemy];
}

/// <summary>A row of a table with a line of headings. There are no quotes: a cell never holds a comma.</summary>
internal sealed class Row(string[] head, string[] cells)
{
    public static List<Row> Read(string table)
    {
        string[] lines = table.Split('\n', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries), head = lines[0].Split(',');
        return [.. lines.Skip(1).Select(line => line.Split(',') is var cells && cells.Length == head.Length ? new Row(head, cells) : throw new FormatException($"{cells.Length} cells instead of {head.Length}: {line}"))];
    }

    public FormatException Wrong(string column, string why) => new($"{cells[0]}, {column}: {why}");

    public string Text(string column)
    {
        int at = Array.IndexOf(head, column);
        return at >= 0 ? cells[at] : throw Wrong(column, "there is no such column");
    }

    public int Number(string column, int least = 0)
    {
        if (!int.TryParse(Text(column), System.Globalization.NumberStyles.None, null, out int number)) throw Wrong(column, $"'{Text(column)}' is not a whole number");
        return number >= least ? number : throw Wrong(column, $"must be {least} or more");
    }

    /// <summary>A number that must divide without a rest, so that the table never says something else than the game does.</summary>
    public int Parts(string column, int part) => Number(column) % part == 0 ? Number(column) / part : throw Wrong(column, $"must be a multiple of {part}");

    public int[] Numbers(string column) => Text(column) == "" ? [] : [.. Text(column).Split(' ').Select(t => int.TryParse(t, out int number) ? number : throw Wrong(column, $"'{t}' is not a whole number"))];

    public T Choice<T>(string column) where T : struct, Enum =>
        Enum.TryParse(Text(column).Replace("-", ""), true, out T choice) && Enum.IsDefined(choice) ? choice : throw Wrong(column, $"'{Text(column)}' is not one of {string.Join(", ", Enum.GetNames<T>())}");
}
