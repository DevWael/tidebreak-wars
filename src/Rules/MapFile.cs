using System.Buffers.Binary;
using System.IO.Compression;
using System.Text.Json;

namespace TidebreakWars.Rules;

/// <summary>One kind of ground: a row of data/game/ground.csv. Speeds are in percent of what the unit can do at best.</summary>
/// <param name="Speed">For feet, wheels, tracks, hovercraft and keels. 0: it cannot go there at all.</param>
/// <param name="Tall">How high the trees stand, in mm. Nobody sees through them, and who stands between them is only seen from near.</param>
/// <param name="Cover">How much less soldiers suffer here, in percent.</param>
/// <param name="Wet">Speed for a while after the sea has left it, in percent of the speed on dry ground. Hovercraft do not mind.</param>
/// <param name="Dries">How long that takes, in ticks.</param>
/// <param name="Rule">What it does, in the words that the player reads. Empty when it does nothing special.</param>
public sealed record GroundKind(string Id, string Name, int[] Speed, int Tall, int Cover, int Wet, int Dries, string Rule)
{
    /// <summary>A flat roof or the walk on a wall: only soldiers get up, and they stand on top of it.</summary>
    public bool IsRoof => Cover > 0 && Speed[(int)Tread.Tracks] == 0;
    public static readonly GroundKind[] All = [.. Row.Read(Catalogue.BuiltIn("ground.csv")).Select(r => new GroundKind(r.Text("id"), r.Text("name"), [r.Number("foot"), r.Number("wheels"), r.Number("tracks"), r.Number("hover"), r.Number("keel")], r.Number("tall_m") * 1000, r.Number("cover"), r.Number("wet"), r.Number("dries_s") * Tide.TicksPerSecond, r.Text("rule")))];
}

/// <summary>Where one side starts. All places are in mm.</summary>
/// <param name="Land">The middle of its high ground, where the command structure stands.</param>
/// <param name="Sea">Where its ships start.</param>
/// <param name="Harbour">The middle of the water where a yard fits.</param>
/// <param name="Front">The side towards the enemy: turrets and new units go there.</param>
/// <param name="LandReach">How far the base goes from its middle, in cells.</param>
/// <param name="SeaReach">The same for the harbour.</param>
public sealed record StartPlace(int[] Land, int[] Sea, int[] Harbour, int[] Front, int LandReach, int SeaReach);

/// <summary>A group of vents. With two start places it is a pair, or a single one in the middle; with more it has any number, and one with as many as there are start places belongs to them in their order.</summary>
/// <param name="Places">The choices, of which the seed of the match takes one: a place for each name.</param>
/// <param name="Cell">Where units are sent, when that is not the cell of the place: x and y. The vent in the middle of the practice map lies between four cells.</param>
public sealed record VentPlan(string[] Names, int[][][] Places, int[]? Cell = null);

/// <summary>A fortress: a name, its middle in mm, and how far it goes from there, in cells. The rules only keep the list so far.</summary>
/// <param name="Great">The one of the map that is worth a war.</param>
/// <param name="Gates">The middle of each gate.</param>
/// <param name="Weak">Where it can be entered when the tide allows it.</param>
public sealed record FortPlace(string Name, int[] Place, int Reach, bool Great = false, int[][]? Gates = null, WeakSide[]? Weak = null);

/// <summary>A place where a fortress is open in one phase of the tide.</summary>
/// <param name="Phase">Ebb, Rising, Flood or Falling.</param>
public sealed record WeakSide(int[] Place, string Phase);

/// <summary>What a map says about itself in data/maps/NAME.json. docs/maps.md describes the file.</summary>
/// <param name="Starts">2 to 8, in order around the map: the next one in the list is the neighbour.</param>
/// <param name="Title">Its name for the player.</param>
/// <param name="Practice">Only for tests: the player cannot choose it.</param>
/// <param name="Mirror">Both halves are exactly the same when turned. On natural land they only play the same.</param>
/// <param name="Vents">For matches with bases. In the race for vents they are drawn anew on the seabed; see Places.</param>
/// <param name="Salvage">Groups of fields, like those of the vents.</param>
/// <param name="Wet">More sea or more land than usual, on purpose.</param>
/// <param name="Facing">The sides are like left and right hand, with the sea along one edge for both. Otherwise the map is about the same turned half around.</param>
/// <param name="Lands">The environments, for the map card: a name and one line each.</param>
public sealed record MapPlan(string Title, string About, bool Practice, bool Mirror, StartPlace[] Starts, VentPlan[] Vents, int[][][][] Salvage, string[][]? Lands = null, bool Wet = false, bool Facing = false, BridgePlan[]? Bridges = null, FortPlace[]? Forts = null)
{
    public string Id { get; init; } = "";

    /// <summary>The same map with the halves exchanged, for a map of two start places: the first side gets the land of the second. See MatchSetup.Turned.</summary>
    internal MapPlan Turned(int wide, int high)
    {
        if (Starts.Length != 2) throw new ArgumentException($"{Title} has {Starts.Length} start places, and only two can change their land");
        // A place right on the edge between two cells counts to the one behind it, and the turned place has to be in the turned cell.
        static int Across(int at, int size) => size * Map.CellSize - at - (at % Map.CellSize == 0 ? 1 : 0);
        int[] There(int[] p) => [Across(p[0], wide), Facing ? p[1] : Across(p[1], high)];
        int[][] Swapped(int[][] pair) => [.. pair.Reverse().Select(There)];
        return this with
        {
            Starts = [.. Starts.Reverse().Select(s => s with { Land = There(s.Land), Sea = There(s.Sea), Harbour = There(s.Harbour), Front = There(s.Front) })],
            Vents = [.. Vents.Select(v => v with { Names = [.. v.Names.Reverse()], Places = [.. v.Places.Select(Swapped)], Cell = v.Cell == null ? null : [wide - 1 - v.Cell[0], Facing ? v.Cell[1] : high - 1 - v.Cell[1]] })],
            Salvage = [.. Salvage.Select(g => g.Select(Swapped).ToArray())],
            Bridges = Bridges == null ? null : [.. Bridges.Select(b => b with { From = There(b.To), To = There(b.From) })],
            Forts = null,
        };
    }

    /// <summary>The cells of a land in the order that they have when it is turned.</summary>
    internal T[] Turned<T>(T[] cells, int wide) => [.. Facing ? Enumerable.Range(0, cells.Length).Select(c => cells[c - c % wide + wide - 1 - c % wide]) : cells.Reverse()];
}

/// <summary>Maps are files: NAME.json for people, and NAME.land with height and kind of each cell. tools/maps makes them.</summary>
public static class MapFile
{
    public const int MostStarts = 8, MostVents = 48;
    private static readonly JsonSerializerOptions _options = new() { PropertyNameCaseInsensitive = true, UnmappedMemberHandling = System.Text.Json.Serialization.JsonUnmappedMemberHandling.Disallow };

    /// <summary>All maps, by name in the order of the alphabet.</summary>
    public static readonly MapPlan[] All = [.. typeof(MapFile).Assembly.GetManifestResourceNames().Where(n => n.StartsWith("maps/") && n.EndsWith(".json")).Order(StringComparer.Ordinal)
        .Select(n => JsonSerializer.Deserialize<MapPlan>(Catalogue.BuiltIn(n), _options)! with { Id = n[5..^5] }).Select(Checked)];

    /// <summary>A map with a mistake in its file must not get as far as a match.</summary>
    internal static MapPlan Checked(MapPlan plan)
    {
        string? wrong = plan.Starts == null || plan.Vents == null || plan.Salvage == null ? "needs starts, vents and salvage" :
            plan.Starts.Length is < 2 or > MostStarts ? $"has {plan.Starts.Length} start places, and 2 to {MostStarts} are possible" :
            plan.Starts.Any(s => s.Land == null || s.Sea == null || s.Harbour == null || s.Front == null) ? "has a start place without land, sea, harbour or front" :
            plan.Vents.Any(g => g.Names.Length == 0 || g.Places.Length == 0 || g.Places.Any(p => p.Length != g.Names.Length)) ? "has a group of vents with a choice that does not have one place for each name" :
            plan.Salvage.Any(g => g.Length == 0 || g[0].Length == 0 || g.Any(p => p.Length != g[0].Length)) ? "has a group of salvage that is empty or has choices of different length" :
            plan.Starts.Length == 2 && (plan.Vents.Any(g => g.Names.Length > 2) || plan.Salvage.Any(g => g[0].Length > 2)) ? "has two start places, so a group is a pair or one thing in the middle" :
            plan.Starts.Length > 2 && (plan.Mirror || plan.Facing) ? "has more than two start places, so it can be neither a mirror nor facing" :
            plan.Forts?.Any(f => f.Weak?.Any(w => !Enum.GetNames<TidePhase>().Contains(w.Phase)) == true) == true ? "has a fort with a weak side in a phase that the tide does not have" :
            plan.Vents.Sum(g => g.Names.Length) > MostVents ? $"has more than {MostVents} vents" : null;
        return wrong == null ? plan : throw new FormatException($"The map {plan.Id} {wrong}");
    }

    /// <summary>Whether every place of a plan lies on its land. One in metres, or on another map, would end up in a corner without a word.</summary>
    internal static void CheckPlaces(MapPlan plan, int wide, int high)
    {
        IEnumerable<int[]> places = [.. plan.Starts.SelectMany(s => new[] { s.Land, s.Sea, s.Harbour, s.Front }), .. plan.Vents.SelectMany(v => v.Places).SelectMany(p => p), .. plan.Salvage.SelectMany(g => g).SelectMany(p => p),
            .. (plan.Forts ?? []).SelectMany(f => (int[][])[f.Place, .. f.Gates ?? [], .. (f.Weak ?? []).Select(w => w.Place)])];
        foreach (int[] place in places)
            if (place is not [>= 0 and var x, >= 0 and var y] || x >= wide * Map.CellSize || y >= high * Map.CellSize || x < 1000 && y < 1000)
                throw new FormatException($"The map {plan.Id} has something at [{string.Join(", ", place)}], and that is not on its land. Places are x and y in mm");
    }

    public static MapPlan Plan(string title) => All.FirstOrDefault(m => m.Title == title) ?? throw new ArgumentException($"There is no map '{title}'", nameof(title));

    /// <summary>Height in mm and kind of ground of each cell, row by row.</summary>
    public static (int Wide, int High, short[] Ground, byte[] Kind) Read(string id)
    {
        using Stream file = typeof(MapFile).Assembly.GetManifestResourceStream($"maps/{id}.land")!;
        var head = new byte[8];
        file.ReadExactly(head);
        int wide = BinaryPrimitives.ReadUInt16LittleEndian(head.AsSpan(4)), high = BinaryPrimitives.ReadUInt16LittleEndian(head.AsSpan(6));
        if (!head.AsSpan(0, 4).SequenceEqual("LAND"u8) || wide is < 64 or > Map.MostWide || high is < 64 or > Map.MostHigh || (wide | high) % 2 != 0) throw new FormatException($"{id}.land is no map, or its size is not an even number from 64 to {Map.MostWide}");
        var body = new byte[wide * high * 3];
        using (var packed = new GZipStream(file, CompressionMode.Decompress)) packed.ReadExactly(body);
        var ground = new short[wide * high];
        for (int cell = 0; cell < ground.Length; cell++)
        {
            short step = BinaryPrimitives.ReadInt16LittleEndian(body.AsSpan(cell * 2)); // the difference to the cell on the left
            ground[cell] = (short)(step + (cell % wide == 0 ? 0 : ground[cell - 1]));
        }
        return (wide, high, ground, body[(ground.Length * 2)..]);
    }
}
