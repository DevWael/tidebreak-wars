namespace TidebreakWars.Rules;

/// <summary>How a shot gets to its target.</summary>
/// <remarks>
/// Instant, Beam: there at once. Lightning too, and it can jump on. Bolt, Shell: fast and straight. Rocket, Bomb: flies to a place, so whoever has moved on is
/// not there any more. Missile, Torpedo, Drone: follows its target. Flame: short, and
/// it touches everybody on its way, for a stream of cold as well. Lob: a shell that falls from very high up, so no laser stops it.
/// </remarks>
public enum Flight : byte { Instant, Bolt, Shell, Rocket, Missile, Torpedo, Bomb, Drone, Flame, Beam, Lightning, Lob }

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

    /// <summary>What a hit does to its target besides the damage: see effects.csv.</summary>
    public readonly Condition? Puts;
    /// <summary>To how many others a hit goes on, over so many mm from one to the next, and how much of the damage each of them gets, in percent of the one before.</summary>
    public readonly int Arcs, Over, Keeps;
    /// <summary>It goes on from each one to the next, like lightning. Otherwise it splits at the first, and all others get the same.</summary>
    public readonly bool Jumps;
    /// <summary>Each shot at the same target does so many percent more than the one before, up to Hottest.</summary>
    public readonly int Heats, Hottest;
    /// <summary>Cover does not help against it: it gets into woods, houses and trenches.</summary>
    public readonly bool Flushes;
    /// <summary>A blade: its reach counts from the hull or the walls of the target.</summary>
    public readonly bool Edge;
    /// <summary>What it does to whoever can dive, in percent: a charge that goes off beside the hull deep down.</summary>
    public readonly int Hunts = 100;
    /// <summary>What it does to buildings, turrets too, in percent of what it would do without this.</summary>
    public readonly int Razes = 100;
    /// <summary>Its drones fly home when they have struck. Only for the eye.</summary>
    public readonly bool ComesBack;

    /// <summary>It goes through everybody on its line, as far as it reaches, and is half of Blast wide to each side.</summary>
    public readonly bool Pierces;
    /// <summary>It hits every enemy around whoever fires it, as far as it reaches.</summary>
    public readonly bool Around;
    /// <summary>The last part of Reload, in ticks: it has to aim at the same target for so long, standing, and everybody sees the line.</summary>
    public readonly int Charge;
    /// <summary>Whoever it puts into its condition is pulled to it, over water and cliffs, and let go when the condition ends or whoever pulls is gone.</summary>
    public readonly bool Pulls;
    /// <summary>The ground burns for so many ticks where it hits, and takes so many percent of a shot in a second from every enemy on it.</summary>
    public readonly int Embers, Burns;
    /// <summary>Its blast hurts nobody of its own side.</summary>
    public readonly bool Spares;

    /// <summary>Light and lightning: a mirror throws it back.</summary>
    public bool IsLight => DamageType == DamageType.Energy && Flight is Flight.Beam or Flight.Lightning or Flight.Bolt;

    /// <summary>Light that rain, dust and fog weaken. Lightning does not care.</summary>
    public bool IsLaser => DamageType == DamageType.Energy && Flight is Flight.Beam or Flight.Bolt;

    /// <summary>It leaves a field on the ground where it hits, this wide, in mm, for so many ticks: whoever is an enemy there gets into the condition. See World.Fields.cs.</summary>
    public readonly Condition? Leaves;
    public readonly int LeavesWide, LeavesFor;

    /// <summary>It follows its target and hits it wherever it has gone.</summary>
    public bool Follows => Flight is Flight.Missile or Flight.Torpedo or Flight.Drone;
    /// <summary>It comes from the front and not from above, so a shield stops it.</summary>
    public bool IsDirect => Flight is Flight.Instant or Flight.Beam or Flight.Bolt or Flight.Shell or Flight.Missile;
    /// <summary>It flies slowly enough to be shot down on its way.</summary>
    public bool CanBeStopped => Flight is Flight.Rocket or Flight.Missile or Flight.Drone;
    /// <summary>A dome swallows it. Light, lightning, bullets and what swims pass.</summary>
    public bool CanBeSwallowed => Flight is Flight.Shell or Flight.Rocket or Flight.Missile or Flight.Bomb or Flight.Drone or Flight.Lob;

    internal Weapon(int index, Row row, Condition[] conditions)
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
        if (Blast == 0 && Flight is Flight.Rocket or Flight.Bomb or Flight.Lob or Flight.Flame) throw row.Wrong("blast_mm", "what flies to a place needs a blast");
        if (Reload == 0) throw row.Wrong("reload_ms", "a weapon needs a reload time");
        if (Spacing * (Volley - 1) >= Reload && Volley > 1) throw row.Wrong("spacing_ms", "the volley takes longer than the reload");
        if (Prefers.All(p => p == 0)) throw row.Wrong("prefer_infantry", "it has to hit something");
        if (row.Or("effect") is not "" and var puts) Puts = conditions.FirstOrDefault(c => c.Id == puts) ?? throw row.Wrong("effect", $"'{puts}' is not in effects.csv");
        foreach (string trait in row.Or("traits").Split(' ', StringSplitOptions.RemoveEmptyEntries))
        {
            string[] parts = trait.Split('=');
            int amount = 0;
            if (parts[0] == "leaves" && parts.Length == 2 && parts[1].Split(':') is [var what, var wide, var seconds] && int.TryParse(wide, out int metres) && int.TryParse(seconds, out int lasts))
            {
                (Leaves, LeavesWide, LeavesFor) = (conditions.FirstOrDefault(c => c.Id == what) ?? throw row.Wrong("traits", $"'{what}' is not in effects.csv"), metres * 1000, lasts * Tide.TicksPerSecond);
                continue;
            }
            if (parts.Length > 2 || parts.Length == 2 && !int.TryParse(parts[1], out amount)) throw row.Wrong("traits", $"'{trait}' is not a trait with a whole number");
            switch (parts[0])
            {
                case "jumps": (Arcs, Jumps) = (amount, true); break;
                case "splits": Arcs = amount; break;
                case "over": Over = amount * 1000; break;
                case "keeps": Keeps = amount; break;
                case "heats": Heats = amount; break;
                case "hottest": Hottest = amount; break;
                case "returns": ComesBack = true; break;
                case "flushes": Flushes = true; break;
                case "edge": Edge = true; break;
                case "pierces": Pierces = true; break;
                case "around": Around = true; break;
                case "charge_ms": Charge = amount * Tide.TicksPerSecond / 1000; break;
                case "pulls": Pulls = true; break;
                case "embers": Embers = amount * Tide.TicksPerSecond; break;
                case "burns": Burns = amount; break;
                case "spares": Spares = true; break;
                case "hunts": Hunts = amount; break;
                case "razes": Razes = amount; break;
                default: throw row.Wrong("traits", $"there is no trait '{parts[0]}'");
            }
        }
        if (Arcs > 0 != (Over > 0 && Keeps > 0) || Over > World.BucketSize) throw row.Wrong("traits", $"what jumps or splits needs over=METRES, up to {World.BucketSize / 1000}, and keeps=PERCENT");
        if (Charge >= Reload) throw row.Wrong("traits", "charging is the last part of the reload time");
        if (Pulls && (Puts == null || Blast > 0)) throw row.Wrong("traits", "who pulls one needs an effect that holds it");
        if (Embers > 0 != Burns > 0) throw row.Wrong("traits", "what sets the ground on fire needs embers=SECONDS and burns=PERCENT");
        if (Pierces && Blast == 0) throw row.Wrong("blast_mm", "what goes through everybody needs a width");
        if (Heats > 0 != Hottest > 0) throw row.Wrong("traits", "what heats up needs hottest=PERCENT");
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
/// Hide: it cannot be seen while it stands. Decoys: copies of the units around that hurt nobody. Storm: sand that hides friends and slows enemies.
/// Magazine: a full magazine more, so the next shot comes at once. Raise: puts up the building that the unit raises.
/// Flare: a light over the building it was sent to, or over the nearest enemy one within reach of its gun.
/// SetDown: an aircraft lands and repairs itself. Crate: a box of ammunition for everybody near. LetGo: what it carries falls.
/// GreatLight: nobody near it can aim. Eruption: burning rocks fall where most enemies stand. See World.Giants.cs.
/// </remarks>
public enum Effect : byte { None, Smoke, Blind, Mend, Sweep, Barrage, Pulse, Hide, Ram, Decoys, Dive, Hack, Storm, Magazine, Raise, Flare, SetDown, Crate, LetGo, GreatLight, Eruption, FireWall }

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
