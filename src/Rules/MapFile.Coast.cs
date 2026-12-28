using TidebreakWars.NewCoast;

namespace TidebreakWars.Rules;

// Besides the maps in data/maps there are as many as there are numbers: coasts that the game draws itself, see src/NewCoast and docs/new-coast.md.
// For everything else in the rules such a coast is a map like the others. Its title is "New Coast VERSION.NUMBER".
public static partial class MapFile
{
    private static readonly Lock _door = new();
    private static readonly Dictionary<string, MapPlan> _coasts = [];

    /// <summary>Whether there is a map with this title. It costs nothing, also for a coast that nobody has drawn yet.</summary>
    public static bool Knows(string? title) => All.Any(m => m.Title == title) || Coast.NumberOf(title) != null;

    /// <summary>The number of start places, without drawing a coast for it.</summary>
    public static int PlacesOf(string title) => Coast.NumberOf(title) is { } number ? Coast.PlacesOf(number) : Plan(title).Starts.Length;

    /// <summary>The plan of a coast. The first time it takes some seconds, because the land has to be drawn.</summary>
    private static MapPlan? OfCoast(string title)
    {
        if (Coast.NumberOf(title) is not { } number) return null;
        lock (_door) if (_coasts.TryGetValue(title, out MapPlan? known)) return known;
        Coast coast = Coast.Of(number);
        var plan = Checked(new MapPlan(title, "", false, false,
            [.. coast.Starts.Select(s => new StartPlace(s.Land, s.Sea, s.Harbour, s.Front, 42, 24))], [.. coast.Vents.Select(v => new VentPlan(v.Names, v.Places))], [.. coast.Salvage], Wet: true,
            Bridges: [.. coast.Bridges.Select(b => new BridgePlan(b.Name, b.From, b.To, b.Wide, b.Deck))],
            Forts: [.. coast.Forts.Select(f => new FortPlace(f.Name, f.Place, f.Reach, f.Great, f.Gates, [new WeakSide(f.Weak, nameof(TidePhase.Ebb))]))]) { Id = title });
        lock (_door) return _coasts[title] = plan;
    }

    private static (int, int, short[], byte[])? ReadCoast(string id)
    {
        if (Coast.NumberOf(id) is not { } number) return null;
        Coast coast = Coast.Of(number);
        return (coast.Wide, coast.High, coast.Ground, coast.Kind);
    }
}
