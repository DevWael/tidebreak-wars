using TidebreakWars.NewCoast;

namespace TidebreakWars.Rules;

// Besides the maps in data/maps there are as many as there are numbers: coasts that the game draws itself, see src/NewCoast and docs/new-coast.md.
// For everything else in the rules such a coast is a map like the others. Its title is "New Coast VERSION.NUMBER".
// And there are those that a player has drawn himself, "Own Coast CODE": docs/own-coast.md.
public static partial class MapFile
{
    private static readonly Lock _door = new();
    private static readonly Dictionary<string, MapPlan> _coasts = [];

    /// <summary>Whether there is a map with this title. It costs nothing, also for a coast that nobody has drawn yet.</summary>
    public static bool Knows(string? title) => All.Any(m => m.Title == title) || Coast.Knows(title);

    /// <summary>A coast that another version of the game has drawn: with its number this one draws other land, so nothing that happened there can be shown or go on.</summary>
    public static bool IsGone(string title) => (Coast.IsTitle(title) || OwnCoast.IsTitle(title)) && !Coast.Knows(title);

    /// <summary>The plan of a map when it is there at once: nothing for a coast that has to be drawn first. For the menu, which must not stop.</summary>
    public static MapPlan? PlanIfReady(string title)
    {
        if (All.FirstOrDefault(m => m.Title == title) is { } plan) return plan;
        lock (_door) return _coasts.GetValueOrDefault(title);
    }

    // Which map made by hand has the climate of a coast.
    private static readonly Dictionary<string, string> _alike = new()
    {
        ["storm"] = "storm-coast", ["desert"] = "salt-coast", ["delta"] = "great-delta", ["north"] = "fjords", ["coral"] = "coral", ["autumn"] = "estuary", ["ash"] = "ember",
    };
    private static readonly Dictionary<string, string> _climates = [];

    /// <summary>For what depends on the climate, such as the weather and the people: the id of a map made by hand on which it is the same. Such a map is like itself.</summary>
    public static string Alike(string id)
    {
        if (!Coast.Knows(id)) return id;
        if (PlanIfReady(id) == null) OfCoast(id);
        lock (_door) return _climates[id];
    }

    /// <summary>The plan of a map by its id.</summary>
    internal static MapPlan OfId(string id) => All.FirstOrDefault(m => m.Id == id) ?? Plan(id);

    /// <summary>The number of start places, without drawing a coast for it.</summary>
    public static int PlacesOf(string title) => Coast.Knows(title) ? Coast.PlacesOf(title) : Plan(title).Starts.Length;

    /// <summary>The plan of a coast. The first time it takes some seconds, because the land has to be drawn.</summary>
    private static MapPlan? OfCoast(string title)
    {
        if (!Coast.Knows(title)) return Laid(title)?.Plan;
        lock (_door) if (_coasts.TryGetValue(title, out MapPlan? known)) return known;
        Coast coast = Coast.Of(title);
        var plan = Checked(new MapPlan(title, "", false, false,
            [.. coast.Starts.Select(s => new StartPlace(s.Land, s.Sea, s.Harbour, s.Front, 42, 24))], [.. coast.Vents.Select(v => new VentPlan(v.Names, v.Places))], [.. coast.Salvage], Wet: true,
            Bridges: [.. coast.Bridges.Select(b => new BridgePlan(b.Name, b.From, b.To, b.Wide, b.Deck))],
            Forts: [.. coast.Forts.Select(f => new FortPlace(f.Name, f.Place, f.Reach, f.Great, f.Gates, [new WeakSide(f.Weak, nameof(TidePhase.Ebb))]))]) { Id = title });
        lock (_door)
        {
            _climates[title] = _alike[coast.Climate];
            return _coasts[title] = plan;
        }
    }

    private static (int, int, short[], byte[])? ReadCoast(string id)
    {
        if (!Coast.Knows(id)) return Laid(id) is { } laid ? (laid.Wide, laid.High, laid.Ground, laid.Kind) : null;
        Coast coast = Coast.Of(id);
        return (coast.Wide, coast.High, coast.Ground, coast.Kind);
    }
}
