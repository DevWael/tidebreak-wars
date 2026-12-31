using Godot;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

/// <summary>What the screen says and shows about a country. Its numbers are in data/game/countries.csv, its paint in Paint.cs.</summary>
/// <param name="Specialty">One or two words.</param>
/// <param name="About">One line with a wink, about the commander or the army, never about a people.</param>
/// <param name="Weapon">Its weapon of mass destruction, in a few words.</param>
public sealed record Nation(string Id, string Name, string Specialty, string About, string Weapon)
{
    private Texture2D? _flag;

    /// <summary>The flag in its own proportions. It is never cropped, turned or mirrored.</summary>
    public Texture2D Flag => _flag ??= GD.Load<Texture2D>($"res://assets/flags/{Id}.webp");

    public Union Union => Country.Find(Id)!.Union;

    /// <summary>A number below this is only there for the balance: nobody can feel it, so it is no advantage and is not shown.</summary>
    private const int Felt = 5;

    /// <summary>What it does better, with the numbers that the rules have now, each with its sign. Two of them, the largest, and only what one can feel.</summary>
    public IReadOnlyList<(string Icon, string Words)> Gifts
    {
        get
        {
            Bonus bonus = Country.Find(Id)!.Bonus;
            var gifts = new List<(string, string)>();
            var sizes = new List<(int Percent, int At)>();
            void Add(string icon, int percent, Func<int, string> words) { if (Math.Abs(percent - 100) is >= Felt and var size) { sizes.Add((size, gifts.Count)); gifts.Add((icon, words(size))); } }
            Add("plane", bonus.Aircraft, n => T($"Aircraft cost {n}% less")); // no text
            Add("eye", bonus.Sight, n => T($"Units see {n}% further")); // no text
            Add("gun", bonus.Reach, n => T($"Ships and turrets reach {n}% further")); // no text
            if (bonus.FieldRepair > 0) gifts.Add(("repair", T("Vehicles repair themselves"))); // no text
            Add("vent", bonus.Vents, n => T($"Extractors pay {n}% more")); // no text
            Add("ship", bonus.BoatPace, n => T($"Ships and hovercraft are {n}% faster")); // no text
            Add("tank", bonus.HeavyDamage, n => T($"Tanks do {n}% more damage")); // no text
            Add("person", bonus.Units, n => T($"Every unit costs {n}% less")); // no text
            Add("gear", bonus.Factories, n => T($"Factories make units {n}% faster")); // no text
            Add("base", bonus.Buildings, n => T($"Buildings cost {n}% less")); // no text
            if (bonus.Wading > 0) gifts.Add(("wave", T("Tanks wade at full speed"))); // no text
            Add("legs", bonus.Legs, n => T($"Sea legs cost {n}% less")); // no text
            Add("faster", bonus.LightPace, n => T($"Light vehicles are {n}% faster")); // no text
            Add("ship", bonus.BoatPrice, n => T($"Hovercraft cost {n}% less")); // no text
            Add("repair", bonus.Repair, n => T($"Repairs go {n}% faster")); // no text
            Add("shield", bonus.Defences, n => T($"Defences cost {n}% less")); // no text
            Add("shield", bonus.DefenceTaken, n => T($"Defences take {n}% less damage")); // no text
            Add("faster", bonus.LightPrice, n => T($"Light vehicles cost {n}% less")); // no text
            Add("person", bonus.Infantry, n => T($"Infantry costs {n}% less")); // no text
            Add("thousand-wings", bonus.Drones, n => T($"Drones cost {n}% less")); // no text
            foreach ((_, int at) in sizes.OrderBy(s => s.Percent).Take(gifts.Count - 2).OrderByDescending(s => s.At).ToArray()) gifts.RemoveAt(at);
            // Who has only one of them has the other in its own unit.
            if (Own is { Guns: [var weapon, ..] } own && gifts.Count < 2)
                gifts.Add(own.Guards > 0 ? ("shield", T($"{own.Name} stops missiles nearby")) : weapon.Volley > 1 && own.Role == Role.Drone ? (Sign, T($"{own.Name} sends {weapon.Volley} drones at once")) : ("gun", T($"{own.Name} shoots {weapon.Range * bonus.Reach / 100_000} m far"))); // no text
            return gifts;
        }
    }

    /// <summary>The same in one line.</summary>
    public string Gift => string.Join(". ", Gifts.Select(g => g.Words));

    /// <summary>What it is best at, as a sign: for whoever does not read.</summary>
    public string Sign => Id switch { "usa" => "plane", "france" => "gun", "germany" => "tank", "pakistan" => "shield", "ukraine" => "faster", "russia" => "bomb", "china" => "person", "egypt" => "bridge", "north-korea" => "ship", _ => "thousand-wings" }; // no text

    /// <summary>Whose picture stands for it beside its flag: of its own things the one that says best how it fights.</summary>
    public UnitType Telling => Catalogue.Standard[Catalogue.Standard.Find(Id switch { "usa" => "sky-carrier", "china" => "clay-guard", "iran" => "simurgh", _ => Own!.Id })]; // no text

    /// <summary>Everything that only this country has, the most special first: its unit, the warrior, the vehicle, the aircraft, the ship, the defence, and the big weapon at the end.</summary>
    public IEnumerable<UnitType> OwnThings => Catalogue.Standard.All.Where(u => u.Army == Id && u.MadeBy.Length > 0).OrderBy(u => u.Role switch { Role.Warrior => 1, Role.Vehicle => 2, Role.Flyer => 3, Role.Vessel => 4, Role.Defence => 5, Role.NationalWeapon => 6, _ => 0 });

    /// <summary>The unit that only this country has, or nothing.</summary>
    public UnitType? Own => Catalogue.Standard.All.FirstOrDefault(u => u.Army == Id && !u.IsBuilding && u.MadeBy.Length > 0);
    public string OwnUnit => Own?.Name ?? "";

    /// <summary>Whether its weapon can be built already.</summary>
    public bool Armed => Power.All.FirstOrDefault(p => p.Country == Id) is { } power && Catalogue.Standard[Catalogue.Standard.Find(power.Id)].MadeBy.Length > 0;

    // The order of the table of the rules.
    public static readonly Nation[] All =
    [
        new("usa", N("United States"), N("Air power"), N("Sees you before you have finished breakfast."), N("Orbital Uplink: metal rods from space")),
        new("france", N("France"), N("Artillery"), N("The answer arrives before the question."), N("Submarine Pen: three missiles")),
        new("germany", N("Germany"), N("Armour and engineering"), N("It runs. If it does not run, it repairs itself."), N("Thunder Gun: twelve big shells")),
        new("pakistan", N("Pakistan"), N("Air defence and money"), N("The tea is hot, and nothing uninvited stays in the sky."), N("Monsoon Tower: lightning storm")),
        new("ukraine", N("Ukraine"), N("Steppe raiders"), N("There and gone before the wheat stands still."), N("Sunflower Array: beam from space")),
        new("russia", N("Russia"), N("Heavy firepower"), N("Few words, large shells."), N("Bomber Base: the strongest bomb")),
        new("china", N("China"), N("Mass production"), N("The next one is already on its way."), N("Dragon Battery: sixty rockets")),
        new("egypt", N("Egypt"), N("Crossings"), N("No water has stopped its engineers yet."), N("High Dam Sluice: giant wave")),
        new("north-korea", N("North Korea"), N("Raids from the sea"), N("Where the shore ends, its road begins."), N("Ash Mast: ash storm")),
        new("iran", N("Iran"), N("Swarms"), N("One is a nuisance. Twenty are a plan."), N("Drone Hive: many drones")),
    ];

    /// <summary>The nation with an id, or null for a player without a country.</summary>
    public static Nation? Find(string? id) { foreach (Nation nation in All) if (nation.Id == id) return nation; return null; }

    public static string NameOf(Union union) => union == Union.Nato ? T("NATO and partners") : T("Soviet Union and allies");
}
