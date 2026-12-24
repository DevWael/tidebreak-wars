using Godot;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

/// <summary>What the screen says and shows about a country. Its numbers are in data/game/countries.csv, its paint in Paint.cs.</summary>
/// <param name="Specialty">One or two words.</param>
/// <param name="About">One line with a wink, about the commander or the army, never about a people.</param>
/// <param name="Shines">The tide it likes, and what it has to be careful with.</param>
/// <param name="Weapon">Its weapon of mass destruction, in a few words.</param>
public sealed record Nation(string Id, string Name, string Specialty, string About, string Shines, string Weapon)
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
            Add(bonus.Legs, "sea legs cost {0}% less");
            Add(bonus.LightPace, "Light vehicles are {0}% faster");
            Add(bonus.BoatPrice, "Hovercraft cost {0}% less");
            foreach (UnitType own in Catalogue.Standard.All) if (own.Army == Id && !own.IsBuilding && own.MadeBy.Length > 0) gifts.Insert(0, "Own unit: " + own.Name);
            return string.Join(", ", gifts);
        }
    }

    /// <summary>Whether its weapon can be built already.</summary>
    public bool Armed => Power.All.FirstOrDefault(p => p.Country == Id) is { } power && Catalogue.Standard[Catalogue.Standard.Find(power.Id)].MadeBy.Length > 0;

    // The order of the table of the rules.
    public static readonly Nation[] All =
    [
        new("usa", "United States", "Air power", "Sees you before you have finished breakfast.", "Likes open sea at Flood. Careful in narrow channels.", "Hammer from Orbit: heavy rods fall along a line"),
        new("france", "France", "Artillery", "The answer arrives before the question.", "Likes high ground at every tide. Careful when somebody gets close.", "Force de Frappe: three missiles, three targets"),
        new("germany", "Germany", "Armour and engineering", "It runs. If it does not run, it repairs itself.", "Likes a long Ebb. Careful with the last tank on the flats.", "Thunder Gun: twelve shells that you lead"),
        new("saudi-arabia", "Saudi Arabia", "Air defence and wealth", "Pays on time, and shoots down what comes uninvited.", "Likes a quiet Flood behind its extractors. Careful with far vents.", "Desert Sun: a burning beam that you lead"),
        new("malaysia", "Malaysia", "Jungle and coast", "Where the shore ends, its road begins.", "Likes Rising, when boats come in with the sea. Careful in a slow tank fight.", "Monsoon: a storm of lightning, worse over water"),
        new("russia", "Russia", "Heavy firepower", "Few words, large shells.", "Likes Ebb and straight lines. Careful with fast boats.", "Tsar Bomb: the largest blast, from a slow bomber"),
        new("china", "China", "Mass production", "The next one is already on its way.", "Likes long matches. Careful with its money.", "Dragon Rain: sixty rockets over a wide area"),
        new("egypt", "Egypt", "Crossings", "No water has stopped its engineers yet.", "Likes Rising and Falling, when others wait. Careful at full Flood.", "High Dam: a wall of water sweeps the lowland"),
        new("libya", "Libya", "Desert raiders", "There and gone before the dust settles.", "Likes Ebb and open flats. Careful with turrets.", "Ghibli: a sandstorm that blinds and grinds down"),
        new("iran", "Iran", "Swarms", "One is a nuisance. Twenty are a plan.", "Likes Flood and many ways in. Careful with weapons that hit everybody at once.", "Thousand Wings: drones that hunt in an area"),
    ];

    /// <summary>The nation with an id, or null for a player without a country.</summary>
    public static Nation? Find(string? id) => All.FirstOrDefault(n => n.Id == id);

    public static string NameOf(Union union) => union == Union.Nato ? "NATO and partners" : "Soviet Union and allies";
}
