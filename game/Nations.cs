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
            Add(bonus.Aircraft, T("Aircraft cost {0}% less"));
            Add(bonus.Sight, T("Units see {0}% further"));
            Add(bonus.Reach, T("Ships and turrets reach {0}% further"));
            if (bonus.FieldRepair > 0) gifts.Add(T("Vehicles repair themselves"));
            Add(bonus.Vents, T("Extractors pay {0}% more"));
            Add(bonus.BoatPace, T("Ships and hovercraft are {0}% faster"));
            Add(bonus.HeavyDamage, T("Tanks do {0}% more damage"));
            Add(bonus.Units, T("Every unit costs {0}% less"));
            Add(bonus.Factories, T("Factories make units {0}% faster"));
            Add(bonus.Buildings, T("Buildings cost {0}% less"));
            if (bonus.Wading > 0) gifts.Add(T("Tanks wade at full speed"));
            Add(bonus.Legs, T("Sea legs cost {0}% less"));
            Add(bonus.LightPace, T("Light vehicles are {0}% faster"));
            Add(bonus.BoatPrice, T("Hovercraft cost {0}% less"));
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
        new("usa", N("United States"), N("Air power"), N("Sees you before you have finished breakfast."), N("High water"), N("Narrow channels"), N("Orbital Uplink: metal rods from space")),
        new("france", N("France"), N("Artillery"), N("The answer arrives before the question."), N("High ground"), N("Fights at short range"), N("Submarine Pen: three missiles")),
        new("germany", N("Germany"), N("Armour and engineering"), N("It runs. If it does not run, it repairs itself."), N("Low water"), N("When the sea comes"), N("Thunder Gun: twelve big shells")),
        new("pakistan", N("Pakistan"), N("Air defence and money"), N("The tea is hot, and nothing uninvited stays in the sky."), N("Long matches"), N("Vents far from its base"), N("Monsoon Tower: lightning storm")),
        new("ukraine", N("Ukraine"), N("Steppe raiders"), N("There and gone before the wheat stands still."), N("Low water"), N("Turrets"), N("Sunflower Array: beam from space")),
        new("russia", N("Russia"), N("Heavy firepower"), N("Few words, large shells."), N("Low water, tank attacks"), N("Fast boats"), N("Bomber Base: the strongest bomb")),
        new("china", N("China"), N("Mass production"), N("The next one is already on its way."), N("Long matches"), N("Runs out of money"), N("Dragon Battery: sixty rockets")),
        new("egypt", N("Egypt"), N("Crossings"), N("No water has stopped its engineers yet."), N("When the sea moves"), N("High water"), N("High Dam Sluice: giant wave")),
        new("north-korea", N("North Korea"), N("Raids from the sea"), N("Where the shore ends, its road begins."), N("When the sea comes"), N("Slow tank battles"), N("Ash Mast: ash storm")),
        new("iran", N("Iran"), N("Swarms"), N("One is a nuisance. Twenty are a plan."), N("High water, many attacks"), N("Weapons that hit groups"), N("Drone Hive: many drones")),
    ];

    /// <summary>The nation with an id, or null for a player without a country.</summary>
    public static Nation? Find(string? id) => All.FirstOrDefault(n => n.Id == id);

    public static string NameOf(Union union) => union == Union.Nato ? T("NATO and partners") : T("Soviet Union and allies");
}
