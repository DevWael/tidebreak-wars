namespace TidebreakWars.Rules;

/// <summary>How a shot gets to its target.</summary>
/// <remarks>
/// Instant, Beam: there at once. Bolt, Shell: fast and straight. Rocket, Bomb: flies to a place, so whoever has moved on is
/// not there any more. Missile, Torpedo, Drone: follows its target. Flame: short and wide.
/// </remarks>
public enum Flight : byte { Instant, Bolt, Shell, Rocket, Missile, Torpedo, Bomb, Drone, Flame, Beam }

/// <summary>A weapon: one row of data/game/weapons.csv. Several types of unit may carry the same one.</summary>
public sealed class Weapon
{
    public readonly int Index;
    public readonly string Id, Name;
    public readonly DamageType DamageType;
    public readonly int Damage;             // of one shot, in hit points
    public readonly int Volley;             // shots at each loading
    public readonly int Spacing;            // ticks between two shots of a volley
    public readonly int Reload;             // ticks
    public readonly int Range, Least;       // mm: how far it reaches, and how near is too near
    public readonly int HitChance;          // percent, against a moving target
    /// <summary>Points of hit chance that it loses while its unit moves. 100: the unit has to stand still to fire.</summary>
    public readonly int Moving;
    public readonly Flight Flight;
    public readonly int Speed;              // mm per tick; 0: there at once
    public readonly int Blast;              // mm: everybody in this circle is hurt. 0: only the target
    public readonly int Scatter;            // mm: how far a shot may land from where it was aimed
    /// <summary>How much it likes to shoot at each armour class, in percent. 0: it cannot hit that at all.</summary>
    public readonly int[] Prefers;

    /// <summary>For what can shoot at aircraft: how high it reaches, in m. A rifle hits a drone but no jet.</summary>
    public readonly int Ceiling;

    /// <summary>It follows its target and hits it wherever it has gone.</summary>
    public bool Follows => Flight is Flight.Missile or Flight.Torpedo or Flight.Drone;
    /// <summary>It flies slowly enough to be shot down on its way.</summary>
    public bool CanBeStopped => Flight is Flight.Rocket or Flight.Missile or Flight.Drone;

    internal Weapon(int index, Row row)
    {
        Index = index;
        (Id, Name, DamageType, Flight) = (row.Text("id"), row.Text("name"), row.Choice<DamageType>("damage_type"), row.Choice<Flight>("flight"));
        (Damage, Volley, Spacing) = (row.Number("damage", 1), row.Number("volley", 1), row.Parts("spacing_ms", 1000 / Tide.TicksPerSecond));
        Reload = row.Parts("reload_ms", 1000 / Tide.TicksPerSecond);
        (Range, Least) = (row.Number("range_m", 1) * 1000, row.Number("least_m") * 1000);
        (HitChance, Moving) = (row.Number("hit_percent", 1), row.Number("moving"));
        (Speed, Blast, Scatter) = (row.Parts("speed_mm_s", Tide.TicksPerSecond), row.Number("blast_mm"), row.Number("scatter_mm"));
        Prefers = [.. Enum.GetNames<Armour>().Select(a => row.Number("prefer_" + a.ToLowerInvariant()))];
        Ceiling = row.Number("ceiling_m");
        if ((Ceiling > 0) != (Prefers[(int)Armour.Air] > 0)) throw row.Wrong("ceiling_m", "what shoots at aircraft needs to know how high it reaches");
        if (Blast == 0 && Flight is Flight.Rocket or Flight.Bomb) throw row.Wrong("blast_mm", "what flies to a place needs a blast");
        if (Reload == 0) throw row.Wrong("reload_ms", "a weapon needs a reload time");
        if (Spacing * (Volley - 1) >= Reload && Volley > 1) throw row.Wrong("spacing_ms", "the volley takes longer than the reload");
        if (Prefers.All(p => p == 0)) throw row.Wrong("prefer_infantry", "it has to hit something");
    }

    /// <summary>How long a shot flies, in ticks.</summary>
    public int FlightTicks(int distance) => Speed == 0 ? 0 : Math.Max(1, (distance + Speed / 2) / Speed);
}

/// <summary>How an ability is used. Hold: on until it is let go, and the unit cannot move. Burst: some seconds, at once. Place: it needs a place.</summary>
public enum AbilityUse : byte { None, Hold, Burst, Place }

/// <summary>What an ability does besides changing the numbers of its unit.</summary>
/// <remarks>
/// Smoke: nobody sees through a cloud. Blind: weapons in a circle do not fire. Mend: repairs everybody near. Sweep: shows
/// everything in a circle, hidden units too. Barrage: shots walk along a line. Pulse: machines near it stand still.
/// Hide: it cannot be seen while it stands.
/// </remarks>
public enum Effect : byte { None, Smoke, Blind, Mend, Sweep, Barrage, Pulse, Hide, Ram, Decoys, Dive, Hack }

/// <summary>The one special thing a unit can do (F): one row of data/game/abilities.csv.</summary>
public sealed class Ability
{
    /// <summary>What a unit without one has.</summary>
    public static readonly Ability None = new();
    public readonly string Id = "none", Name = "", Text = "";
    public readonly AbilityUse Use;
    public readonly Effect Effect;
    public readonly int Setup, Lasts, Rest;     // ticks: to get ready or let go, how long it works, and until it can be used again
    public readonly int Reach, Radius;          // mm: how far away the place may be, and how wide the effect is
    // While it works, in percent of the normal numbers. Taken: the damage the unit takes. Hit: points of hit chance more.
    public readonly int Speed = 100, Range = 100, Damage = 100, Reload = 100, Taken = 100, Hit;
    public readonly int Amount;                 // of the effect: see World.Abilities.cs
    /// <summary>Whether units use it by themselves until the player says otherwise.</summary>
    public readonly bool Auto;

    private Ability() { }

    internal Ability(Row row)
    {
        (Id, Name, Text) = (row.Text("id"), row.Text("name"), row.Text("text"));
        (Use, Effect) = (row.Choice<AbilityUse>("use"), row.Choice<Effect>("effect"));
        (Setup, Lasts, Rest) = (row.Parts("setup_ms", 1000 / Tide.TicksPerSecond), row.Parts("lasts_ms", 1000 / Tide.TicksPerSecond), row.Parts("rest_ms", 1000 / Tide.TicksPerSecond));
        (Reach, Radius) = (row.Number("reach_m") * 1000, row.Number("radius_m") * 1000);
        (Speed, Range, Damage, Reload, Taken, Hit) = (row.Number("speed"), row.Number("range"), row.Number("damage"), row.Number("reload", 1), row.Number("taken"), row.Number("hit"));
        (Amount, Auto) = (row.Number("amount"), row.Number("auto") > 0);
        if (Use == AbilityUse.None) throw row.Wrong("use", "say how it is used");
        if (Use == AbilityUse.Place && Reach == 0) throw row.Wrong("reach_m", "a place needs a reach");
    }

    /// <summary>It is a stand: on until it is let go.</summary>
    public bool Holds => Use == AbilityUse.Hold;
}
