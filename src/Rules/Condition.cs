namespace TidebreakWars.Rules;

/// <summary>What the player sees of a condition.</summary>
public enum ConditionLook { Frost, Ice, Sparks, Cable, Dust, Mark, Drums, Grip, Shelter, Supply, Light, Mine }

/// <summary>
/// Something that a unit can be in for a while, mostly bad: cold, frozen, switched off, held, marked, or carried along by drums. One row of data/game/effects.csv. A
/// weapon puts its target into one (weapons.csv, effect), and somebody everybody near him (units.csv, aura=ID:METRES for enemies and cheers=ID:METRES for friends).
/// </summary>
public sealed class Condition
{
    public readonly int Index;
    public readonly string Id, Name, Text;
    /// <summary>How long it lasts, and for how long after that the same unit cannot get it again, in ticks.</summary>
    public readonly int Lasts, Rest;
    /// <summary>It grows with each hit, and is full after so many. 0: it is full at once.</summary>
    public readonly int Steps;
    /// <summary>What becomes of it when it is full.</summary>
    public Condition? Then { get; internal set; }
    // When it is full. Speed: percent of the normal one. Reload: percent of the time to load. Taken: percent of the damage it takes otherwise.
    public readonly int Speed, Reload, Taken;
    /// <summary>It does nothing at all: a building does not work, a unit does not move or shoot.</summary>
    public readonly bool Stops;
    /// <summary>What it takes from aircraft in a second, in percent of their health: they fall.</summary>
    public readonly int Fells;
    public readonly ConditionLook Look;
    private readonly bool[] _on;
    private readonly bool _buildings;

    internal Condition(int index, Row row)
    {
        Index = index;
        (Id, Name, Text) = (row.Text("id"), row.Text("name"), row.Text("text"));
        (Lasts, Rest, Steps) = (row.Parts("lasts_ms", 1000 / Tide.TicksPerSecond), row.Parts("rest_ms", 1000 / Tide.TicksPerSecond), row.Number("steps"));
        (Speed, Reload, Taken, Stops, Fells) = (row.Number("speed"), row.Number("reload", 1), row.Number("taken"), row.Number("stops") > 0, row.Number("fells"));
        Look = row.Choice<ConditionLook>("look");
        string[] on = row.Text("on").Split(' ');
        _on = [.. Enum.GetNames<Armour>().Select(a => on.Contains(a.ToLowerInvariant()))];
        _buildings = on.Contains("structure");
        if (Lasts == 0) throw row.Wrong("lasts_ms", "it has to last");
        if (Steps > 0 != (row.Text("then") != "")) throw row.Wrong("then", "what grows becomes something else in the end, and nothing else does");
    }

    public bool Works(UnitType type) => type.IsBuilding ? _buildings : _on[(int)type.Armour] && !type.Jet;

    internal static Condition[] Read(string table)
    {
        List<Row> rows = Row.Read(table);
        Condition[] all = [.. rows.Select((row, n) => new Condition(n, row))];
        for (int n = 0; n < all.Length; n++) if (rows[n].Text("then") is not "" and var then) all[n].Then = all.FirstOrDefault(c => c.Id == then) ?? throw rows[n].Wrong("then", $"'{then}' is not in effects.csv");
        return all;
    }
}

/// <summary>Somebody who makes a building near him better: one row of data/game/bonds.csv.</summary>
/// <param name="Reach">How near the giver has to be, in mm from middle to middle.</param>
/// <param name="Most">How many givers count.</param>
/// <param name="Damage">What each of them adds to a shot, in percent.</param>
/// <param name="Range">What each of them adds to the range, in percent.</param>
/// <param name="Power">With one of them it works without power.</param>
public sealed record Bond(int Giver, int Taker, int Reach, int Most, int Damage, int Range, bool Power);
