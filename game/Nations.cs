using Godot;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

/// <summary>What the screen says and shows about a country. Its numbers are in data/game/countries.csv, its paint in Paint.cs.</summary>
/// <param name="Specialty">One or two words.</param>
/// <param name="About">One line with a wink, about the commander or the army, never about a people.</param>
/// <param name="Strong">The tide and the place in which it is at its best.</param>
/// <param name="Weak">What it has to be careful with.</param>
/// <param name="Weapon">Its weapon of mass destruction, in a few words.</param>
public sealed record Nation(string Id, string Name, string Specialty, string About, string Strong, string Weak, string Weapon)
{
    private Texture2D? _flag;

    /// <summary>The flag in its own proportions. It is never cropped, turned or mirrored.</summary>
    public Texture2D Flag => _flag ??= GD.Load<Texture2D>($"res://assets/flags/{Id}.webp");

    public Union Union => Country.Find(Id)!.Union;

    /// <summary>What it does better, with the numbers that the rules have now.</summary>
    public string Gift
    {
        get
        {
            Bonus bonus = Country.Find(Id)!.Bonus;
            var gifts = new List<string>();
            void Add(int percent, string words) { if (percent != 100) gifts.Add(string.Format(words, Math.Abs(percent - 100))); }
            Add(bonus.Aircraft, "Aircraft cost {0}% less");
            Add(bonus.Sight, "Units see {0}% further");
            Add(bonus.Reach, "Ships and turrets reach {0}% further");
            if (bonus.FieldRepair > 0) gifts.Add("Vehicles repair themselves when left in peace");
            Add(bonus.Vents, "Extractors pay {0}% more");
            Add(bonus.BoatPace, "Ships and hovercraft are {0}% faster");
            Add(bonus.HeavyDamage, "Tanks do {0}% more damage");
            Add(bonus.Units, "Every unit costs {0}% less");
            Add(bonus.Factories, "Factories make units {0}% faster");
            Add(bonus.Buildings, "Buildings cost {0}% less");
            if (bonus.Wading > 0) gifts.Add("Tanks wade at full speed");
            Add(bonus.Legs, "Sea legs, the stilts under buildings, cost {0}% less");
            Add(bonus.LightPace, "Light vehicles are {0}% faster");
            Add(bonus.BoatPrice, "Hovercraft cost {0}% less");
            return string.Join(". ", gifts);
        }
    }

    /// <summary>The unit that only this country has, or nothing.</summary>
    public UnitType? Own => Catalogue.Standard.All.FirstOrDefault(u => u.Army == Id && !u.IsBuilding && u.MadeBy.Length > 0);
    public string OwnUnit => Own?.Name ?? "";

    /// <summary>Whether its weapon can be built already.</summary>
    public bool Armed => Power.All.FirstOrDefault(p => p.Country == Id) is { } power && Catalogue.Standard[Catalogue.Standard.Find(power.Id)].MadeBy.Length > 0;

    // The order of the table of the rules.
    public static readonly Nation[] All =
    [
        new("usa", "United States", "Air power", "Sees you before you have finished breakfast.", "Open sea at Flood", "Narrow channels", "Hammer from Orbit: heavy rods fall from space along a line"),
        new("france", "France", "Artillery", "The answer arrives before the question.", "High ground, at every tide", "Fights at short range", "Force de Frappe: three missiles, three targets"),
        new("germany", "Germany", "Armour and engineering", "It runs. If it does not run, it repairs itself.", "Dry flats, for as long as Ebb lasts", "Rising water, when its tanks are far out", "Thunder Gun: twelve heavy shells, you steer them"),
        new("pakistan", "Pakistan", "Air defence and brine", "The tea is hot, and nothing uninvited stays in the sky.", "Quiet matches, behind its extractors", "Vents far away from its base", "Monsoon: a storm of lightning, worse over water"),
        new("ukraine", "Ukraine", "Steppe raiders", "There and gone before the wheat stands still.", "Ebb, on the open flats", "Turrets", "Sunflower: a burning beam from orbit, you steer it"),
        new("russia", "Russia", "Heavy firepower", "Few words, large shells.", "Ebb, and a straight attack with tanks", "Fast boats", "Tsar Bomb: the largest blast, from a slow bomber"),
        new("china", "China", "Mass production", "The next one is already on its way.", "Long matches", "Saving: its money is soon spent", "Dragon Rain: sixty rockets over a wide area"),
        new("egypt", "Egypt", "Crossings", "No water has stopped its engineers yet.", "Rising and falling water, when others wait", "The middle of Flood", "High Dam: a wall of water sweeps over the low land"),
        new("north-korea", "North Korea", "Raids from the sea", "Where the shore ends, its road begins.", "Rising water, when its boats come in", "Slow tank battles", "Ash Storm: volcanic ash that blinds and grinds down"),
        new("iran", "Iran", "Swarms", "One is a nuisance. Twenty are a plan.", "Flood, with attacks from many sides", "Weapons that hit a whole group", "Thousand Wings: drones that hunt in an area"),
    ];

    /// <summary>The nation with an id, or null for a player without a country.</summary>
    public static Nation? Find(string? id) => All.FirstOrDefault(n => n.Id == id);

    public static string NameOf(Union union) => union == Union.Nato ? "NATO and partners" : "Soviet Union and allies";
}
