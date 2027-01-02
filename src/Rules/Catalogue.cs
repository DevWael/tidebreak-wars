namespace TidebreakWars.Rules;

/// <summary>How something moves, and nothing else. What it is, is its number in the <see cref="Catalogue"/>.</summary>
/// <remarks>
/// Fixed never moves and never minds the sea: a building. Foot walks, wades and swims, but cannot shoot while it swims.
/// Air flies over everything. Tank is the old name for Land.
/// </remarks>
public enum Mover { Land, Hover, Ship, Fixed, Foot, Air, Tank = Land }

/// <summary>How something crosses what is in its way, in a straight line. Leap: through the air. Climb: slowly up and down cliffs. Dig: under the ground. Haul: a magnet of the enemy pulls it.</summary>
public enum Crossing : byte { None, Leap, Climb, Dig, Haul, Lift }

/// <summary>What it moves on, which decides how it likes each kind of ground.</summary>
public enum Tread : byte { Foot, Wheels, Tracks, Hover, Keel }

public enum Armour : byte { Infantry, Light, Heavy, Hull, Air }

public enum DamageType : byte { Bullet, Ap, He, Fire, Energy }

/// <summary>What a type is for. A union has one of most kinds, so code asks for the role and not for a name.</summary>
public enum Role : byte { None, Command, Power, Extractor, Barracks, Factory, Yard, Airfield, Tech, Turret, AntiAir, Rifles, Rockets, Engineer, Scout, Raider, Tank, Artillery, Flak, Warship, Submarine, Fighter, Bomber, Drone, Support, Missile, Spy, Silo, NationalWeapon, Defence, Warrior, BaseVehicle, Vehicle, GoldRefinery, GoldTruck, OilRefinery, Vessel, Flyer, Transport, GiantDock, Giant, Isle, Thief }

/// <summary>What a building is made for. Ground: land, and with sea legs any water. Water: it floats, and needs water that is always deep. Vent: right on a vent.</summary>
public enum Ground : byte { None, Ground, Water, Vent }

/// <summary>The parts of the build menu. None: it cannot be built.</summary>
public enum Tab : byte { None, Structures, Defences, Infantry, Vehicles, Aircraft, Ships }

/// <summary>All numbers of one type of unit: one row of data/game/units.csv. A building is a unit that never moves.</summary>
public sealed class UnitType
{
    public readonly int Index;
    public readonly string Id, Name, Model;
    /// <summary>What a player should know, from data/game/words.txt: what it does, which enemies it is strong and weak against (only names), and what the sea does to it. Empty when nobody has written it.</summary>
    public string Job { get; internal set; } = "";
    public string Strong { get; internal set; } = "";
    public string Weak { get; internal set; } = "";
    public string Sea { get; internal set; } = "";
    /// <summary>What none of its weapons can aim at, in names for a player: "aircraft", or "anything on the ground". Empty without a weapon, and when there is nothing.</summary>
    public string CannotAttack
    {
        get
        {
            if (Guns.Length == 0) return "";
            string[] names = ["soldiers", "vehicles", "tanks", "ships", "aircraft"];
            Armour[] never = [.. ((ReadOnlySpan<Armour>)[Armour.Infantry, Armour.Light, Armour.Heavy, Armour.Hull, Armour.Air]).ToArray().Where(a => Hits[(int)a] == 0)];
            if (never.Length == 4) return never.Contains(Armour.Air) ? "anything that is not a ship" : "anything on the ground";
            return string.Join(", ", never.Select(a => names[(int)a]));
        }
    }
    /// <summary>The union it belongs to: nato or soviet.</summary>
    public readonly string Army;
    public readonly Role Role;
    public readonly Mover Mover;
    public readonly Armour Armour;
    /// <summary>Soldiers walk, heavy vehicles have tracks and light ones wheels.</summary>
    public Tread Tread => Mover switch { Mover.Hover => Tread.Hover, Mover.Foot => Tread.Foot, Mover.Land => Armour == Armour.Heavy ? Tread.Tracks : Tread.Wheels, _ => Tread.Keel };
    public readonly Ability Ability;
    public readonly int Cost;               // brine-fire
    public readonly int Health;             // hit points
    public readonly int Speed;              // mm per tick
    public readonly int Turn;               // how quickly the hull turns, in 1/1000 per tick
    public readonly int Sight;              // mm
    /// <summary>Its weapons: none, one or two. It fires one at a time, the one that does most to its target.</summary>
    public readonly Weapon[] Guns;
    // Of its first weapon.
    public readonly int Damage;             // one shot or volley; 0 for a unit without a weapon
    public readonly int Reload;             // ticks
    public readonly int Range;              // mm
    public readonly int HitChance;          // percent, against a moving target
    /// <summary>How much it likes to shoot at each armour class, in percent. 0: its weapons cannot hit that at all.</summary>
    public readonly int[] Prefers;
    /// <summary>The same with the guns of the small ones that it carries.</summary>
    public int[] Hits { get; internal set; } = [];
    // Traits: small rules that any unit can have.
    /// <summary>Soldiers or drones in a group that counts as one unit. The fewer are left, the less it does.</summary>
    public readonly int Figures = 1;
    /// <summary>It drives over enemy infantry.</summary>
    public readonly bool Crushes;
    /// <summary>It captures and repairs buildings, and repairs machines.</summary>
    public readonly bool Repairs;
    /// <summary>For aircraft: m above the ground. A jet cannot stand in the air: it circles, and lands on an airfield.</summary>
    public readonly int Height;
    public readonly bool Jet;
    /// <summary>Volleys that it carries. Then it has to land and load again, which takes this many ticks. 0: it never runs out.</summary>
    public readonly int Ammo, RearmTicks;
    /// <summary>For an airfield: how many aircraft have a place on it.</summary>
    public readonly int Pads;
    /// <summary>It works only for so many ticks, like a drone with a small battery. 0: for ever.</summary>
    public readonly int Life;
    /// <summary>It shoots down one guided missile or rocket that would hit it, and then needs so many ticks. 0: it cannot.</summary>
    public readonly int Shield;
    /// <summary>It does that for everybody around it as well, in this circle, in mm. 0: only for itself.</summary>
    public readonly int Guards;
    /// <summary>It only protects others: it cannot hurt anything on the ground, nor jets.</summary>
    public bool OnlyProtects => Guards > 0 && Guns.All(g => g.Ceiling is > 0 and < 50);
    /// <summary>Tanks and trucks this near to it ride out the Flood, in mm, as long as it stands still.</summary>
    public readonly int Carries;
    /// <summary>For a gold truck: how much it carries, in brine-fire.</summary>
    public readonly int Holds;
    /// <summary>What it repairs of itself in a second when nobody hits it, in 1/10000 of its health.</summary>
    public readonly int Mends;
    /// <summary>Enemies see it only from this near, in mm, or when it has just fired. 0: as everybody else.</summary>
    public readonly int Stealth;
    /// <summary>A submarine: in deep water nobody finds it from further than this, in mm. 0: it cannot dive.</summary>
    public readonly int Dives;
    /// <summary>For a submarine under water: from how far sonar hears it, in percent of what the sonar reaches.</summary>
    public readonly int Loud = 100;
    /// <summary>A submarine without a gun: it can only hurt what floats.</summary>
    public bool OnlySinks => Dives > 0 && Guns.All(g => g.Flight == Flight.Torpedo);
    /// <summary>It hears submarines under water from this far, in mm.</summary>
    public readonly int Sonar;
    /// <summary>It breaks into enemy buildings from this far and stops them for a while, in mm. 0: it cannot.</summary>
    public readonly int Hacks;
    /// <summary>A spy: he looks like a soldier of the enemy and robs his buildings, see World.Spies.cs. ComesBack: he comes out again afterwards.</summary>
    public readonly bool ComesBack;
    /// <summary>For a spy: how many tenths of a second he works at a door.</summary>
    public readonly int Opens;
    public bool Robs => Opens > 0;
    /// <summary>For who walks: in deep water nobody finds him from further than this, in mm, but sonar does. Fins: how fast he swims, in percent.</summary>
    public readonly int Sinks, Fins;
    /// <summary>Each shot is one of its drones, which does not come back. So a group of four has four shots.</summary>
    public readonly bool OneWay;
    /// <summary>Enemy drones this near to it fail and fall, and missiles at its friends miss more often, in mm. 0: it does not.</summary>
    public readonly int Jams;
    /// <summary>Something without a crew that flies: what jamming brings down.</summary>
    public bool IsDrone => Mover == Mover.Air && (Uncrewed || Role is Role.Scout or Role.Drone);
    /// <summary>It can only be made when there is a free place on an airfield.</summary>
    public bool NeedsPad => Ammo > 0 && Mover == Mover.Air;
    /// <summary>A dome this wide swallows shells and rockets from outside, in mm, until so many hit points are used up. It gets back Refill of them in a second.</summary>
    public readonly int Dome, Store, Refill;
    /// <summary>What it does to every enemy this near to it, in mm.</summary>
    public readonly Condition? Aura;
    public readonly int AuraReach;
    /// <summary>It gives this part of each hit back, in percent, to whoever stands within so many mm.</summary>
    public readonly int Returns, ReturnsWithin;
    /// <summary>It lies under the ground when it does not shoot, and takes only this part of the damage then, in percent.</summary>
    public readonly int Buried;
    /// <summary>Soldiers walk in here and come out of the next one that the player has.</summary>
    public readonly bool Tunnel;
    /// <summary>It crosses what is in its way in a straight line, up to this far, in mm: see World.Crossings.cs.</summary>
    public readonly Crossing Crosses;
    public readonly int CrossReach;
    /// <summary>It stands still, and then enemies see it only from this near, in mm, or when it has just fired.</summary>
    public readonly int Still;
    /// <summary>No tank drives over it, although it walks.</summary>
    public readonly bool Stout;
    /// <summary>It takes over an enemy crew, or with Calls an enemy drone, from this far, in mm: see World.Charms.cs.</summary>
    public readonly int Charms;
    public readonly bool Calls;
    /// <summary>Nobody takes it over.</summary>
    public readonly bool Loyal;
    /// <summary>Friends this near behind it, in mm, take so many percent less of a shot from the front.</summary>
    public readonly int Screen, Screens;
    /// <summary>What it does for every friend this near to it, in mm.</summary>
    public readonly Condition? Cheer;
    public readonly int CheerReach;
    /// <summary>Water freezes under its feet: it walks and shoots there as on land.</summary>
    public readonly bool Skates;
    /// <summary>It shoots while it drives past, and never stops for it.</summary>
    public readonly bool Rides;
    /// <summary>With Still: while it stands, the enemy sees a tree, a rock or a wreck in its place.</summary>
    public readonly bool Poses;
    /// <summary>The first shot after it has lain still does so many percent more.</summary>
    public readonly int Ambush;
    /// <summary>Those of its kind that stand this near to each other join their armour, in mm: each neighbour takes Joint percent off a direct shot, up to World.MostJoined.</summary>
    public readonly int Joins, Joint;
    /// <summary>Shallow water freezes around it into a road, and stays for a while: see World.Vehicles.cs.</summary>
    public readonly bool Paves;
    /// <summary>It throws so many percent of a beam, a bolt of light or lightning back to where it came from.</summary>
    public readonly int Mirrors;
    /// <summary>It swims with so many percent of its speed, and takes a quarter more damage there. 0: water changes nothing.</summary>
    public readonly int Swims;
    /// <summary>It stands on the bottom of the sea and not on the water. Only for the eye.</summary>
    public readonly bool Stilts;
    /// <summary>Its player can have one at a time. It is too heavy for a magnet.</summary>
    public readonly bool Single;
    /// <summary>It repairs the machines of friends this near to it, in mm, by so much of their health in a second, in 1/10000.</summary>
    public readonly int Tends, Tending;
    /// <summary>At speed it stands on wings, and what swims passes below: see World.Vessels.cs.</summary>
    public readonly bool Foils;
    /// <summary>It sits down on ground that falls dry, takes only so many percent of a hit there, and shoots in so many percent of the time.</summary>
    public readonly int Settles, SettledReload = 100;
    /// <summary>A ship that gives its power to a base this near to it, in mm.</summary>
    public readonly int Plugs;
    /// <summary>When it breaks, so many ships of this type sail on. -1: it does not.</summary>
    public int Breaks { get; internal set; } = -1;
    public readonly int Parts;
    /// <summary>It makes boats of this type, up to so many at a time, one in so many ticks. -1: it does not.</summary>
    public int Boats { get; internal set; } = -1;
    public readonly int BoatCount, BoatTicks;
    internal readonly string BreaksId = "", BoatsId = "";
    /// <summary>It lies where somebody has laid it and waits: no army, and nothing to give orders to.</summary>
    public bool IsSnare => Mover == Mover.Ship && Life > 0;
    /// <summary>A ship that nobody can buy: a snare, a small boat, a part of one that broke. It is no loss of its own and leaves nothing to collect.</summary>
    public bool IsFree => Mover == Mover.Ship && Tab == Tab.None;
    /// <summary>The building that its ability puts up beside it, or -1.</summary>
    public int Raises { get; internal set; } = -1;
    internal readonly string RaisesId = "";
    /// <summary>It pulls enemies out of their line. What it does alone is little: the others hit whom it holds.</summary>
    public bool Pulls { get { foreach (Weapon gun in Guns) if (gun.Pulls) return true; return false; } }
    // ---- Aircraft of the big arsenal: see World.Flight.cs and the files that it names ----
    /// <summary>It flies so low that hills and cliffs hide it. Pops: it stands there and only comes up to shoot.</summary>
    public readonly bool Low, Pops;
    /// <summary>It never stands still and never lands: it goes round a place this far from it, in mm, with its guns to the side.</summary>
    public readonly int Circles;
    /// <summary>So many percent of the shots at it miss, because it is too fast.</summary>
    public readonly int Dodges;
    /// <summary>It shows everything this near to its way, in mm, for a while after it has passed.</summary>
    public readonly int Photo;
    /// <summary>On its way to a target its engine is off, and then only radar, scouts and whoever is this near see it, in mm.</summary>
    public readonly int Glides;
    /// <summary>What its fire does while there is water below it, in percent.</summary>
    public readonly int OverWater = 100;
    /// <summary>A long row of small ones: what hits several at once hurts it twice as much.</summary>
    public readonly bool Chain;
    /// <summary>What it is while it stands on the ground: a type that everything on the ground can hit. -1: it cannot land. Set by the catalogue.</summary>
    public int Grounded { get; internal set; } = -1;
    /// <summary>What it carries on its back and lets out, how many, and how far from it they fight, in mm: see World.Broods.cs.</summary>
    public int Brood { get; internal set; } = -1;
    public readonly int BroodSize, BroodReach;
    /// <summary>It lifts vehicles that count for so much in an army, carries them away and lets them fall: see World.Lifts.cs.</summary>
    public readonly int Lifts;
    /// <summary>It carries others inside, up to so many places: see World.Transports.cs. 0: nobody gets in.</summary>
    public readonly int Seats;
    /// <summary>On the ground it repairs friends this near to it, in mm.</summary>
    public readonly int Serves;
    /// <summary>It has no crew, so jamming brings it down.</summary>
    public readonly bool Uncrewed;
    internal readonly string GroundedId = "", BroodId = "";
    /// <summary>It has no weapon and helps those who have one, by what it does to friends or enemies near it.</summary>
    public bool Helps => Mover != Mover.Fixed && Guns.Length == 0 && (Charms > 0 || Cheer != null || Aura != null || Jams > 0 || Tends > 0 || Ability.Effect is Effect.Decoys or Effect.Storm);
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
    public readonly int BuildRange;         // for a base building: new buildings stand in this circle around it, in mm from middle to middle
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
    public bool IsCore => Makes.Length > 0 && Role != Role.GiantDock;
    /// <summary>A walking fortress, one for each player in a match: see World.Giants.cs. OfGiants: that, or where it is built.</summary>
    public bool IsGiant => Role == Role.Giant;
    public bool OfGiants => Role is Role.Giant or Role.GiantDock;
    /// <summary>A part of the walking island: see World.Isle.cs.</summary>
    public bool IsOfIsle => Role == Role.Isle;
    /// <summary>A player is not out as long as he has one of these: what makes something, or a vehicle that becomes a base.</summary>
    public bool KeepsAlive => IsCore || Role == Role.BaseVehicle;
    public bool IsBuilding => Mover == Mover.Fixed;
    /// <summary>It is no unit but an upgrade: it stands in the build menu and in the queue like one, and never on the map.</summary>
    public readonly Upgrade? Upgrade;
    /// <summary>It belongs to a place that can be captured, see Landmark: nobody builds, sells or takes it by itself.</summary>
    public bool IsOfPlace => IsBuilding && Army == "none";
    /// <summary>A gun that somebody has put up for a while. It cost nothing, so it cannot be sold.</summary>
    public bool IsForNow => (IsBuilding || IsSnare) && Life > 0;

    /// <summary>An upgrade, as the build menu and the queue see it.</summary>
    internal UnitType(int index, Upgrade upgrade, int[] madeBy)
    {
        (Index, Upgrade, Id, Name, Model, Army, Job) = (index, upgrade, upgrade.Id, upgrade.Name, upgrade.Id, upgrade.Army, upgrade.Text);
        (Mover, Armour, Ability, Guns, Prefers, Hits, Hull) = (Mover.Air, Armour.Air, Ability.None, [], new int[Enum.GetValues<Armour>().Length], new int[Enum.GetValues<Armour>().Length], [0]);
        (Cost, BuildTicks, Tab, MadeBy) = (upgrade.Cost, upgrade.BuildTicks, upgrade.Tab, madeBy);
        (Health, Speed, Radius, Reach) = (1, 1, 1, 1);
    }

    internal UnitType(int index, Row row, Weapon[] weapons, Ability[] abilities, Condition[] conditions)
    {
        Index = index;
        (Id, Name, Army, Model) = (row.Text("id"), row.Text("name"), row.Text("army"), row.Text("model"));
        (Role, Mover, Armour) = (row.Choice<Role>("role"), row.Choice<Mover>("mover"), row.Choice<Armour>("armour"));
        Ability = row.Text("ability") == "" ? Ability.None : abilities.FirstOrDefault(a => a.Id == row.Text("ability")) ?? throw row.Wrong("ability", $"'{row.Text("ability")}' is not in abilities.csv");
        Guns = [.. new[] { "weapon", "weapon2" }.Where(c => row.Text(c) != "").Select(c => weapons.FirstOrDefault(w => w.Id == row.Text(c)) ?? throw row.Wrong(c, $"'{row.Text(c)}' is not in weapons.csv"))];
        (Cost, Health) = (row.Number("cost", 1), row.Number("health", 1));
        (Speed, Turn, Sight) = (row.Parts("speed_mm_s", Tide.TicksPerSecond), row.Number("turn"), row.Number("sight_m") * 1000);
        if (Guns.Length > 0) (Damage, Reload, Range, HitChance) = (Guns[0].Damage * Guns[0].Volley, Guns[0].Reload, Guns[0].Range, Guns[0].HitChance);
        Prefers = [.. Enum.GetValues<Armour>().Select(a => Guns.Length == 0 ? 0 : Guns.Max(g => g.Prefers[(int)a]))];
        Hits = Prefers;
        foreach (string trait in row.Text("traits").Split(' ', StringSplitOptions.RemoveEmptyEntries))
        {
            string[] parts = trait.Split('=');
            int amount = 0;
            if (parts[0] is "aura" or "cheers" && parts.Length == 2 && parts[1].Split(':') is [var what, var metres] && int.TryParse(metres, out int wide))
            {
                Condition does = conditions.FirstOrDefault(c => c.Id == what) ?? throw row.Wrong("traits", $"'{what}' is not in effects.csv");
                if (parts[0] == "aura") (Aura, AuraReach) = (does, wide * 1000); else (Cheer, CheerReach) = (does, wide * 1000);
                continue;
            }
            if (parts[0] is "breaks" or "boats" && parts.Length == 2 && parts[1].Split(':') is [var made, var number] && int.TryParse(number, out int many) && many > 0)
            {
                if (parts[0] == "breaks") (BreaksId, Parts) = (made, many); else (BoatsId, BoatCount) = (made, many);
                continue;
            }
            if (parts[0] == "raises" && parts.Length == 2) { RaisesId = parts[1]; continue; }
            if (parts[0] == "grounded" && parts.Length == 2) { GroundedId = parts[1]; continue; }
            if (parts[0] == "brood" && parts.Length == 2 && parts[1].Split(':') is [var young, var size] && int.TryParse(size, out int howMany)) { (BroodId, BroodSize) = (young, howMany); continue; }
            if (parts.Length > 2 || parts.Length == 2 && !int.TryParse(parts[1], out amount)) throw row.Wrong("traits", $"'{trait}' is not a trait with a whole number");
            switch (parts[0])
            {
                case "figures": Figures = Math.Max(1, amount); break;
                case "crushes": Crushes = true; break;
                case "repairs": Repairs = true; break;
                case "flies": Height = amount; break;
                case "jet": Jet = true; break;
                case "ammo": Ammo = amount; break;
                case "rearm": RearmTicks = amount * Tide.TicksPerSecond; break;
                case "pads": Pads = amount; break;
                case "shield": Shield = amount * Tide.TicksPerSecond; break;
                case "shield_ms": Shield = amount * Tide.TicksPerSecond / 1000; break; // for lasers that are quicker than a second
                case "guards": Guards = amount * 1000; break;
                case "carries": Carries = amount * 1000; break;
                case "mends": Mends = amount; break;
                case "holds": Holds = amount; break;
                case "stealth": Stealth = amount * 1000; break;
                case "dives": Dives = amount * 1000; break;
                case "quiet": Loud = amount; break;
                case "sonar": Sonar = amount * 1000; break;
                case "hacks": Hacks = amount * 1000; break;
                case "robs": Opens = amount; break;
                case "comesback": ComesBack = true; break;
                case "sinks": Sinks = amount * 1000; break;
                case "fins": Fins = amount; break;
                case "lasts": Life = amount * Tide.TicksPerSecond; break;
                case "oneway": OneWay = true; break;
                case "dome": Dome = amount * 1000; break;
                case "store": Store = amount; break;
                case "refill": Refill = amount; break;
                case "aura" or "cheers": break; // ID:METRES, read above
                case "leaps": (Crosses, CrossReach) = (Crossing.Leap, amount * 1000); break;
                case "climbs": (Crosses, CrossReach) = (Crossing.Climb, amount * 1000); break;
                case "digs": (Crosses, CrossReach) = (Crossing.Dig, amount * 1000); break;
                case "still": Still = amount * 1000; break;
                case "stout": Stout = true; break;
                case "charms": Charms = amount * 1000; break;
                case "calls": (Charms, Calls) = (amount * 1000, true); break;
                case "loyal": Loyal = true; break;
                case "screen": Screen = amount * 1000; break;
                case "screens": Screens = amount; break;
                case "skates": Skates = true; break;
                case "rides": Rides = true; break;
                case "poses": Poses = true; break;
                case "ambush": Ambush = amount; break;
                case "joins": Joins = amount * 1000; break;
                case "joint": Joint = amount; break;
                case "paves": Paves = true; break;
                case "mirrors": Mirrors = amount; break;
                case "swims": Swims = amount; break;
                case "stilts": Stilts = true; break;
                case "single": Single = true; break;
                case "tends": Tends = amount * 1000; break;
                case "tending": Tending = amount; break;
                case "foils": Foils = true; break;
                case "settles": Settles = amount; break;
                case "settled_reload": SettledReload = amount; break;
                case "plugs": Plugs = amount * 1000; break;
                case "boat_s": BoatTicks = amount * Tide.TicksPerSecond; break;
                case "returns": Returns = amount; break;
                case "returns_m": ReturnsWithin = amount * 1000; break;
                case "buried": Buried = amount; break;
                case "tunnel": Tunnel = true; break;
                case "jams": Jams = amount * 1000; break;
                case "low": Low = true; break;
                case "pops": Low = Pops = true; break;
                case "circles": Circles = amount * 1000; break;
                case "dodges": Dodges = amount; break;
                case "photo": Photo = amount * 1000; break;
                case "glides": Glides = amount * 1000; break;
                case "overwater": OverWater = amount; break;
                case "chain": Chain = true; break;
                case "launches": BroodReach = amount * 1000; break;
                case "lifts": Lifts = amount; break;
                case "seats": Seats = amount; break;
                case "serves": Serves = amount * 1000; break;
                case "uncrewed": Uncrewed = true; break;
                default: throw row.Wrong("traits", $"there is no trait '{parts[0]}'");
            }
        }
        if (Guards > 0 && Shield == 0) throw row.Wrong("traits", "who guards others needs a time to recharge: shield=SECONDS or shield_ms");
        if (Dome > 0 != (Store > 0 && Refill > 0)) throw row.Wrong("traits", "a dome needs store=HIT POINTS and refill=HIT POINTS a second");
        if (Screen > 0 != Screens is > 0 and <= 100) throw row.Wrong("traits", "who covers others needs screen=METRES and screens=PERCENT");
        if (Crosses != Crossing.None && (CrossReach == 0 || Mover is Mover.Air or Mover.Fixed)) throw row.Wrong("traits", "who jumps, climbs or digs needs a reach, and stands on the ground");
        if ((Poses || Ambush > 0) && Still == 0) throw row.Wrong("traits", "who looks like something else or waits for somebody needs still=METRES");
        if (Joins > 0 != Joint is > 0 and < 30) throw row.Wrong("traits", "who joins its armour needs joins=METRES and joint=PERCENT, below 30");
        if (Tends > 0 != Tending > 0) throw row.Wrong("traits", "who repairs others needs tends=METRES and tending=1/10000 a second");
        if ((Foils || Settles > 0 || Plugs > 0 || BreaksId != "" || BoatsId != "") && Mover != Mover.Ship) throw row.Wrong("traits", "wings, settling, power from the sea, parts and boats are for ships");
        if (Settles > 100 || SettledReload is < 1 or > 100 || SettledReload < 100 && Settles == 0) throw row.Wrong("traits", "who settles needs settles=PERCENT of a hit, and settled_reload=PERCENT of the time");
        if (BoatsId != "" != BoatTicks > 0) throw row.Wrong("traits", "who makes boats needs boats=ID:NUMBER and boat_s=SECONDS");
        if ((Robs || Sinks > 0 || Fins > 0) && Mover != Mover.Foot || ComesBack && !Robs) throw row.Wrong("traits", "who robs, sinks or has fins walks, and only who robs comes back");
        if (Mirrors > 100 || Swims > 100) throw row.Wrong("traits", "mirrors and swims are percent");
        if ((Paves || Swims > 0 || Stilts) && Mover != Mover.Hover) throw row.Wrong("traits", "who freezes the sea, swims or wades on long legs goes everywhere: hover");
        if (Skates && Mover != Mover.Foot) throw row.Wrong("traits", "only who walks makes ice with his feet");
        if (Mover != Mover.Air && (Low || Circles > 0 || Dodges > 0 || Photo > 0 || Glides > 0 || Chain || GroundedId != "" || BroodId != "" || Lifts > 0)) throw row.Wrong("traits", "this is only for aircraft");
        if (Seats > 0 && (Jet || Mover is not (Mover.Air or Mover.Ship))) throw row.Wrong("traits", "who carries others inside sails, or stands in the air");
        if (Circles > 0 && (!Jet || Ammo > 0)) throw row.Wrong("traits", "who circles for ever is a jet without ammo, because it never lands");
        if ((BroodId != "") != (BroodReach > 0)) throw row.Wrong("traits", "who carries small ones needs brood=ID:HOW MANY and launches=METRES");
        if (Dodges > 95 || Pops && Jet || Serves > 0 && GroundedId == "") throw row.Wrong("traits", "dodges is at most 95, only who stands in the air pops up, and who serves lands for it");
        if (Returns > 0 != ReturnsWithin > 0) throw row.Wrong("traits", "who pays back needs returns=PERCENT and returns_m=METRES");
        (Radius, Hull, Reach) = (row.Number("radius_mm", 1), row.Numbers("hull_mm"), row.Number("reach_mm", 1));
        (Wide, Deep, Power) = ((row.Number("width_m") * 1000 + Map.CellSize - 1) / Map.CellSize, (row.Number("depth_m") * 1000 + Map.CellSize - 1) / Map.CellSize, row.Numbers("power")[0]);
        (Income, BuildRange, StandsOn) = (row.Number("income"), row.Number("build_range_m") * 1000, row.Choice<Ground>("stands_on"));
        (Tab, BuildTicks, Supply) = (row.Choice<Tab>("tab"), row.Parts("build_ms", 1000 / Tide.TicksPerSecond), row.Number("supply"));
        if (Dives > 0 && Mover != Mover.Ship) throw row.Wrong("traits", "only what sails can dive");
        if (Loud is < 1 or > 100 || Loud < 100 && Dives == 0) throw row.Wrong("traits", "quiet is for submarines, from 1 to 100 percent");
        if ((Mover == Mover.Air) != (Height > 0)) throw row.Wrong("traits", "aircraft fly at some height, and nothing else does");
        if (IsBuilding != (Speed == 0) || IsBuilding != (Wide * Deep > 0) || IsBuilding != (StandsOn != Ground.None)) throw row.Wrong("mover", "a building is fixed, has no speed and covers some ground, and nothing else does");
    }
}

/// <summary>Every type of unit in the game. A type is its number in this list, which is its row in the table.</summary>
public sealed class Catalogue
{
    /// <summary>
    /// The special unit that a country has instead of one of its union: a row with the id of the country as its army, for the
    /// same role, that moves in the same way. The type itself when there is none. Its own warrior, vehicle, ship and aircraft of the big arsenal come on top of the others.
    /// </summary>
    public int InsteadOf(int type, string? country)
    {
        if (type >= _types.Length) return type;
        UnitType usual = _types[type];
        if (string.IsNullOrEmpty(country) || usual.IsBuilding || usual.Role is Role.Warrior or Role.Vehicle or Role.Vessel or Role.Flyer or Role.Transport || usual.Army == country) return type;
        foreach (UnitType own in _types) if (own.Army == country && own.Role == usual.Role && own.Mover == usual.Mover) return own.Index;
        return type;
    }

    /// <summary>The table that is built into the program.</summary>
    public static readonly Catalogue Standard = new(BuiltIn("units.csv"), BuiltIn("damage.csv"));

    private readonly UnitType[] _types, _kinds;     // the units, and the same with the upgrades after them
    /// <summary>What a player can buy once for all his units: data/game/upgrades.csv.</summary>
    public readonly Upgrade[] Upgrades;
    private readonly int[] _against, _blow;
    private readonly Weapon?[] _gun;
    private readonly int[] _harm;
    public readonly Weapon[] Weapons;
    public readonly Ability[] Abilities;
    /// <summary>What a unit can suffer from (effects.csv), and who makes his neighbours better (bonds.csv).</summary>
    public readonly Condition[] Conditions;
    public readonly Bond[] Bonds;

    /// <param name="units">The text of units.csv. Tests and experiments pass their own.</param>
    /// <param name="weapons">Left out: the weapons and abilities of the game.</param>
    public Catalogue(string units, string damage, string? weapons = null, string? abilities = null)
    {
        Conditions = Condition.Read(BuiltIn("effects.csv"));
        Weapons = [.. Row.Read(weapons ?? BuiltIn("weapons.csv")).Select((row, n) => new Weapon(n, row, Conditions))];
        Abilities = [.. Row.Read(abilities ?? BuiltIn("abilities.csv")).Select(row => new Ability(row))];
        _types = [.. Row.Read(units).Select((row, n) => new UnitType(n, row, Weapons, Abilities, Conditions))];
        if (_types.DistinctBy(t => t.Id).Count() < _types.Length) throw new FormatException("Two units have the same id");
        Row[] made = [.. Row.Read(units)];
        foreach (UnitType type in _types)
        {
            int[] Named(string column) => [.. made[type.Index].Text(column).Split(' ', StringSplitOptions.RemoveEmptyEntries).Select(Find)];
            (type.MadeBy, type.Needs) = (Named("made_by"), Named("needs"));
            // What belongs to a country or to everybody comes out of the same kind of building in both unions.
            if (type.Army is not ("nato" or "soviet")) type.MadeBy = [.. _types.Where(t => type.MadeBy.Any(m => _types[m].Role == t.Role)).Select(t => t.Index)];
            if (type.MadeBy.Length > 0 && type.BuildTicks == 0) throw made[type.Index].Wrong("build_ms", "it is made, so it takes time");
        }
        foreach (UnitType type in _types)
        {
            if (type.RaisesId != "") type.Raises = Find(type.RaisesId);
            if (type.BreaksId != "") type.Breaks = Find(type.BreaksId);
            if (type.BoatsId != "") type.Boats = Find(type.BoatsId);
        }
        foreach (UnitType type in _types)
        {
            if (type.GroundedId != "") type.Grounded = Find(type.GroundedId);
            if (type.BroodId == "") continue;
            type.Brood = Find(type.BroodId);
            type.Hits = [.. type.Prefers.Zip(_types[type.Brood].Prefers, Math.Max)];
        }
        foreach (UnitType type in _types) type.Makes = [.. _types.Where(t => t.MadeBy.Contains(type.Index)).Select(t => t.Index)];
        foreach (UnitType type in _types) type.MakesLandUnits = type.Role == Role.GoldRefinery || type.Makes.Any(t => _types[t].Mover == Mover.Land); // a gold refinery brings a truck
        // A table of a test may know only some of the types.
        Upgrades = [.. Upgrade.Read(BuiltIn("upgrades.csv"), Weapons, Conditions).Where(u => u.MadeBy.Split(' ').Any(m => _types.Any(t => t.Id == m)))];
        foreach (Upgrade upgrade in Upgrades) upgrade.Type = new UnitType(_types.Length + upgrade.Number, upgrade, [.. _types.Where(t => upgrade.MadeBy.Split(' ').Contains(t.Id)).Select(t => t.Index)]);
        _kinds = [.. _types, .. Upgrades.Select(u => u.Type)];
        Bonds = [.. Row.Read(BuiltIn("bonds.csv")).Where(r => _types.Any(t => t.Id == r.Text("giver")) && _types.Any(t => t.Id == r.Text("taker"))).Select(r => new Bond(Find(r.Text("giver")), Find(r.Text("taker")), r.Number("reach_m", 1) * 1000, r.Number("most", 1), r.Number("damage"), r.Number("range"), r.Number("power") > 0))];
        UnitType? about = null;
        foreach (string line in BuiltIn("words.txt").Split('\n', StringSplitOptions.TrimEntries))
        {
            if (line.StartsWith('[')) about = _types.FirstOrDefault(t => t.Id == line[1..^1]);
            else if (about != null && line.IndexOf(": ") is > 0 and var end)
                switch (line[..end])
                {
                    case "job": about.Job = line[(end + 2)..]; break;
                    case "strong": about.Strong = line[(end + 2)..]; break;
                    case "weak": about.Weak = line[(end + 2)..]; break;
                    case "sea": about.Sea = line[(end + 2)..]; break;
                    default: throw new FormatException($"words.txt, {about.Id}: '{line[..end]}' is not job, strong, weak or sea");
                }
        }
        Row[] rows = [.. Enum.GetNames<DamageType>().Select(name => Row.Read(damage).First(r => r.Text("type") == name.ToLowerInvariant()))];
        string[] armour = [.. Enum.GetNames<Armour>().Select(a => a.ToLowerInvariant())];
        int Percent(Weapon gun, UnitType b) => gun.Prefers[(int)b.Armour] == 0 || b.Height > gun.Ceiling ? 0 : rows[(int)gun.DamageType].Number(armour[(int)b.Armour]) * (b.IsBuilding ? rows[(int)gun.DamageType].Number("structure") * gun.Razes / 100 : 100) / 100 * (b.Dives > 0 ? gun.Hunts : 100) / 100;
        _harm = [.. from gun in Weapons from b in _types select Percent(gun, b) * gun.Damage];
        _widest = _types.Max(t => t.Reach + t.Radius);
        _makes = [.. _types.Select((_, n) => _types.Any(t => t.MadeBy.Contains(n)))];
        _widestUsual = _types.Where(t => !t.IsGiant && !t.IsOfIsle).Max(t => t.Reach + t.Radius);
        (_against, _blow, _gun) = (new int[_types.Length * _types.Length], new int[_types.Length * _types.Length], new Weapon?[_types.Length * _types.Length]);
        foreach (UnitType a in _types)
            foreach (UnitType b in _types)
            {
                int at = a.Index * _types.Length + b.Index;
                long best = 0;
                foreach (Weapon gun in a.Guns)
                {
                    int percent = Percent(gun, b);
                    long each = (long)percent * gun.Damage * gun.Volley * 1000 / gun.Reload * gun.Prefers[(int)b.Armour];
                    if (percent > 0 && each > best) (best, _gun[at], _against[at], _blow[at]) = (each, gun, percent, percent * gun.Damage * gun.Volley);
                }
            }
    }

    /// <summary>The text of a table that is built into the program.</summary>
    public static string BuiltIn(string file)
    {
        using var reader = new StreamReader(typeof(Catalogue).Assembly.GetManifestResourceStream(file)!);
        return reader.ReadToEnd();
    }

    public int Count => _types.Length;
    /// <summary>A unit, or behind the last of them an upgrade.</summary>
    public UnitType this[int type] => _kinds[type];
    /// <summary>All that can stand in a queue: the units and then the upgrades. All and Count are only the units.</summary>
    public IReadOnlyList<UnitType> Kinds => _kinds;
    public IReadOnlyList<UnitType> All => _types;

    public int Find(string id)
    {
        for (int t = 0; t < _types.Length; t++) if (_types[t].Id == id) return t;
        throw new KeyNotFoundException($"There is no unit '{id}' in units.csv");
    }

    /// <summary>Percent of its damage that one type does to another. 0 when it cannot shoot at it.</summary>
    public int Against(int type, int enemy) => _against[type * _types.Length + enemy];

    /// <summary>The type with this role in a union, or -1: see UnitType.Role.</summary>
    public int Find(string army, Role role)
    {
        for (int t = 0; t < _types.Length; t++) if (_types[t].Role == role && _types[t].Army == army) return t;
        return -1;
    }

    /// <summary>The weapon that a type uses against another, or null when none of them can hit it.</summary>
    /// <summary>The most that the size of an enemy can add to a range, without giants and what belongs to the walking island, and with them. In mm.</summary>
    public int WidestUsual => _widestUsual;
    public int Widest => _widest;
    private readonly int _widestUsual, _widest;
    private readonly bool[] _makes;
    /// <summary>Whether something is made in it.</summary>
    public bool Makes(int type) => _makes[type];

    public Weapon? GunFor(int type, int enemy) => _gun[type * _types.Length + enemy];

    /// <summary>What one shot of a weapon does to a type, in 1/100 of a hit point. 0: it cannot hit it.</summary>
    public int Harm(Weapon gun, int type) => _harm[gun.Index * _types.Length + type];

    /// <summary>What one volley takes away when all of it hits, in 1/100 of a hit point.</summary>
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

    /// <summary>The same for a column that an older table may not have.</summary>
    public string Or(string column) => Array.IndexOf(head, column) is >= 0 and var at ? cells[at] : "";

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
