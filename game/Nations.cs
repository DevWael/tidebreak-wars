using Godot;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

/// <summary>What the screen says and shows about a country. Its numbers are in data/game/countries.csv, its paint in Paint.cs.</summary>
/// <param name="Specialty">One or two words.</param>
/// <param name="About">One line with a wink, about the commander or the army, never about a people.</param>
/// <param name="Gift">What it does better, as the rules have it.</param>
/// <param name="Shines">The tide it likes, and what it has to be careful with.</param>
public sealed record Nation(string Id, string Name, string Specialty, string About, string Gift, string Shines)
{
    private Texture2D? _flag;

    /// <summary>The flag in its own proportions. It is never cropped, turned or mirrored.</summary>
    public Texture2D Flag => _flag ??= GD.Load<Texture2D>($"res://assets/flags/{Id}.webp");

    public Union Union => Country.Find(Id)!.Union;

    // The order of the table of the rules.
    public static readonly Nation[] All =
    [
        new("usa", "United States", "Air power", "Sees you before you have finished breakfast.", "Units see 15% further", "Likes open sea at Flood. Careful in narrow channels."),
        new("france", "France", "Artillery", "The answer arrives before the question.", "Ships and turrets reach 10% further", "Likes high ground at every tide. Careful when somebody gets close."),
        new("germany", "Germany", "Armour and engineering", "It runs. If it does not run, it repairs itself.", "Vehicles repair themselves when left in peace", "Likes a long Ebb. Careful with the last tank on the flats."),
        new("saudi-arabia", "Saudi Arabia", "Air defence and wealth", "Pays on time, and shoots down what comes uninvited.", "Extractors pay 10% more", "Likes a quiet Flood behind its extractors. Careful with far vents."),
        new("malaysia", "Malaysia", "Jungle and coast", "Where the shore ends, its road begins.", "Ships and hovercraft are 10% faster", "Likes Rising, when boats come in with the sea. Careful in a slow tank fight."),
        new("russia", "Russia", "Heavy firepower", "Few words, large shells.", "Tanks do 10% more damage", "Likes Ebb and straight lines. Careful with fast boats."),
        new("china", "China", "Mass production", "The next one is already on its way.", "Factories make units 10% faster", "Likes long matches. Careful with its money."),
        new("egypt", "Egypt", "Crossings", "No water has stopped its engineers yet.", "Tanks do not slow down in shallow water", "Likes Rising and Falling, when others wait. Careful at full Flood."),
        new("libya", "Libya", "Desert raiders", "There and gone before the dust settles.", "Light vehicles are 15% faster", "Likes Ebb and open flats. Careful with turrets."),
        new("iran", "Iran", "Swarms", "One is a nuisance. Twenty are a plan.", "Hovercraft cost 15% less", "Likes Flood and many ways in. Careful with weapons that hit everybody at once."),
    ];

    /// <summary>The nation with an id, or null for a player without a country.</summary>
    public static Nation? Find(string? id) => All.FirstOrDefault(n => n.Id == id);

    public static string NameOf(Union union) => union == Union.Nato ? "NATO and partners" : "Soviet Union and allies";
}
