using System.Text.Json;

namespace TidebreakWars.Rules;

/// <summary>A place on dry land where an army has room, in m.</summary>
/// <param name="Room">How far it is to the next thing in the way.</param>
/// <param name="Area">How many hundred metres by hundred metres are dry around it at high water. A small number is an island.</param>
/// <param name="Fort">The number of the fort that stands there, or -1.</param>
/// <param name="Homes">How many houses or walls with room for soldiers are near.</param>
internal sealed record Spot(int Id, int X, int Y, int Room, int Area = 0, int Fort = -1, int Homes = 0);

/// <summary>A way from one dry place to another, in seconds of a tank.</summary>
/// <param name="Dry">Over ground that is always dry. 0: there is none.</param>
/// <param name="Low">At low water.</param>
/// <param name="Wet">How many metres of the way at low water the sea takes, and Kind what ground that is. X and Y are the middle of it.</param>
internal sealed record Way(Spot From, Spot To, int Dry, int Low, int X, int Y, int Wet, string Kind)
{
    /// <summary>At high water the two lie on different pieces of land, or the way around is very long.</summary>
    public bool Cut => Dry == 0 && From.Area != To.Area;
}

/// <summary>Where a ship lies beside a dry place, at every hour, and the places at sea that it gets to, in m.</summary>
internal sealed record Dock(Spot Land, int X, int Y, (Spot Sea, int Far)[] Lanes);

/// <summary>What a map has to offer for a field order. tools: "orders ground" finds it and writes data/orders/ground.json.</summary>
internal sealed class CoastGround
{
    public readonly int Number;
    public readonly string Map;
    public readonly Spot[] Dry, Sand, Sea;
    public readonly Dock[] Docks;
    private readonly List<Way>[] _ways;
    private readonly List<(Spot, int)>[] _flats;

    public static readonly CoastGround[] All = Read();

    private static CoastGround[] Read()
    {
        using JsonDocument all = JsonDocument.Parse(Catalogue.BuiltIn("orders/ground.json"));
        return [.. all.RootElement.EnumerateArray().Select((m, n) => new CoastGround(m, n))];
    }

    private CoastGround(JsonElement map, int number)
    {
        int[][] Rows(string name) => [.. map.GetProperty(name).EnumerateArray().Select(r => r.EnumerateArray().Where(v => v.ValueKind == JsonValueKind.Number).Select(v => v.GetInt32()).ToArray())];
        (Number, Map) = (number, map.GetProperty("map").GetString()!);
        Dry = [.. Rows("dry").Select((r, n) => new Spot(n, r[0], r[1], r[2], r[3], r[4], r[5]))];
        Sand = [.. Rows("sand").Select((r, n) => new Spot(n, r[0], r[1], r[2]))];
        Sea = [.. Rows("sea").Select((r, n) => new Spot(n, r[0], r[1], 30))];
        _ways = [.. Dry.Select(_ => new List<Way>())];
        _flats = [.. Dry.Select(_ => new List<(Spot, int)>())];
        foreach (JsonElement way in map.GetProperty("ways").EnumerateArray())
        {
            int[] r = [.. Enumerable.Range(0, 7).Select(k => way[k].GetInt32())];
            string kind = way[7].GetString()!;
            _ways[r[0]].Add(new(Dry[r[0]], Dry[r[1]], r[2], r[3], r[4], r[5], r[6], kind));
            _ways[r[1]].Add(new(Dry[r[1]], Dry[r[0]], r[2], r[3], r[4], r[5], r[6], kind));
        }
        foreach (int[] r in Rows("flats")) _flats[r[0]].Add((Sand[r[1]], r[2]));
        int[][] lanes = Rows("lanes");
        Docks = [.. Rows("docks").Select((r, n) => new Dock(Dry[r[0]], r[1], r[2], [.. lanes.Where(l => l[0] == n).Select(l => (Sea[l[1]], l[2]))]))];
    }

    public IReadOnlyList<Way> From(Spot spot) => _ways[spot.Id];
    public IReadOnlyList<(Spot Sand, int Seconds)> Flats(Spot spot) => _flats[spot.Id];
    public Way? Between(Spot a, Spot b) => _ways[a.Id].FirstOrDefault(w => w.To == b);
}
