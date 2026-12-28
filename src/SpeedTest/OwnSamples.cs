using TidebreakWars.NewCoast;

/// <summary>Twenty coasts as players might draw them, good ones and silly ones. For tests, pictures and matches.</summary>
public static class OwnSamples
{
    // Points in hundredths of the paper.
    private static Stroke S(Brush brush, int size, Fair fair, int side, params int[] at)
    {
        var line = new Spot[at.Length / 2];
        for (int n = 0; n < line.Length; n++) line[n] = new(at[2 * n] * side / 100, at[2 * n + 1] * side / 100);
        return new Stroke(brush, size, fair, line);
    }

    private static Drawing Of(string name, string climate, int paper, int places, Fair fair, params (Brush Brush, int Size, int[] At)[] strokes)
    {
        int side = Drawing.Papers[paper] / Spot.Step;
        return new Drawing { Name = name, Wide = side, High = side, Climate = Array.IndexOf(Drawing.Climates, climate), Places = places, Strokes = [.. strokes.Select(s => S(s.Brush, s.Size, fair, side, s.At))] };
    }

    public static readonly Drawing[] All =
    [
        // The ten rough strokes of the first picture.
        Of("Ten strokes", "coral", 1, 4, Fair.None,
            (Brush.Flats, 5, [24, 30, 46, 22, 74, 34, 78, 62, 56, 78, 28, 70]), (Brush.Land, 5, [22, 26, 40, 24, 52, 30]), (Brush.Land, 5, [76, 34, 80, 52, 74, 70]), (Brush.Land, 5, [26, 62, 34, 74, 50, 80]),
            (Brush.Sea, 4, [50, 44, 58, 52, 54, 60]), (Brush.Sea, 2, [2, 48, 24, 46, 48, 50]), (Brush.Cliff, 3, [36, 18, 44, 26]), (Brush.Cliff, 3, [84, 42, 76, 52]), (Brush.Wood, 3, [32, 68, 40, 80]), (Brush.Wood, 3, [70, 28, 76, 34])),
        Of("Two shores", "storm", 0, 2, Fair.Half, (Brush.Land, 5, [0, 8, 50, 14, 100, 6]), (Brush.Flats, 4, [0, 36, 40, 30, 70, 36]), (Brush.Cliff, 2, [40, 4, 60, 20]), (Brush.Wood, 3, [80, 8, 92, 14])),
        Of("Ring", "desert", 1, 4, Fair.Quarters, (Brush.Land, 5, [18, 50, 24, 26, 50, 18]), (Brush.Flats, 5, [40, 40, 50, 36]), (Brush.Cliff, 3, [30, 30, 36, 24])),
        Of("Mainland", "autumn", 1, 4, Fair.None, (Brush.Land, 5, [0, 10, 100, 10]), (Brush.Land, 5, [0, 30, 100, 26]), (Brush.Land, 5, [0, 50, 100, 44]), (Brush.Flats, 5, [0, 74, 50, 66, 100, 68]), (Brush.Cliff, 3, [30, 4, 38, 30]), (Brush.Cliff, 3, [66, 6, 60, 26]), (Brush.Wood, 4, [10, 40, 20, 44]), (Brush.Wood, 4, [84, 30, 90, 40])),
        Of("Eight islands", "coral", 2, 8, Fair.Quarters, (Brush.Flats, 5, [18, 32, 32, 18]), (Brush.Land, 5, [18, 34, 18, 36]), (Brush.Land, 5, [36, 18, 38, 18]), (Brush.Flats, 4, [32, 32, 50, 50]), (Brush.Land, 4, [50, 50])),
        Of("River", "delta", 1, 4, Fair.Half, (Brush.Land, 5, [0, 10, 100, 10]), (Brush.Land, 5, [0, 30, 100, 30]), (Brush.Land, 5, [0, 50, 100, 50]), (Brush.Sea, 3, [0, 58, 24, 48, 50, 50]), (Brush.Flats, 3, [30, 46, 36, 52]), (Brush.Wood, 4, [20, 20, 30, 24])),
        Of("Fjords", "north", 1, 4, Fair.Sides, (Brush.Land, 5, [10, 0, 10, 100]), (Brush.Land, 5, [30, 0, 30, 100]), (Brush.Land, 4, [44, 0, 44, 30]), (Brush.Cliff, 4, [26, 40, 26, 60]), (Brush.Flats, 4, [46, 40, 50, 60]), (Brush.Sea, 3, [50, 80, 34, 76])),
        Of("Crater", "ash", 1, 4, Fair.Quarters, (Brush.Land, 5, [16, 50, 24, 24, 50, 16]), (Brush.Land, 5, [34, 50, 38, 38, 50, 34]), (Brush.Cliff, 3, [34, 44, 38, 38]), (Brush.Flats, 5, [50, 50])),
        Of("Six in a row", "storm", 2, 6, Fair.Ends, (Brush.Land, 5, [0, 6, 100, 6]), (Brush.Land, 5, [0, 22, 100, 22]), (Brush.Flats, 4, [0, 38, 30, 36, 60, 40, 100, 36]), (Brush.Flats, 5, [30, 50, 36, 50]), (Brush.Flats, 5, [70, 50, 74, 50]), (Brush.Cliff, 3, [33, 6, 33, 24]), (Brush.Cliff, 3, [66, 6, 66, 24])),
        Of("Peninsula", "autumn", 1, 4, Fair.None, (Brush.Land, 5, [0, 50, 30, 46, 60, 54, 88, 48]), (Brush.Land, 4, [30, 40, 60, 44]), (Brush.Flats, 5, [20, 28, 60, 26, 90, 30]), (Brush.Flats, 4, [30, 72, 80, 70]), (Brush.Cliff, 2, [50, 46, 56, 60]), (Brush.Wood, 3, [36, 40, 42, 42])),

        // And silly ones.
        Of("Nothing", "coral", 0, 4, Fair.None),
        Of("One lake", "storm", 1, 4, Fair.None, (Brush.Land, 5, [10, 10, 90, 10, 90, 36, 10, 36, 10, 62, 90, 62, 90, 90, 10, 90]), (Brush.Land, 5, [0, 0, 100, 0, 100, 100, 0, 100, 0, 0]), (Brush.Land, 5, [0, 24, 100, 24, 100, 50, 0, 50, 0, 76, 100, 76]), (Brush.Sea, 5, [48, 50, 54, 52])),
        Of("Only islands", "delta", 1, 4, Fair.None, (Brush.Land, 4, [20, 20]), (Brush.Land, 4, [80, 24]), (Brush.Land, 4, [22, 78]), (Brush.Land, 4, [78, 80]), (Brush.Land, 3, [50, 50]), (Brush.Land, 2, [50, 20]), (Brush.Land, 2, [30, 50])),
        Of("Snake", "desert", 1, 4, Fair.None, (Brush.Land, 4, [12, 12, 88, 14, 86, 36, 14, 38, 14, 62, 86, 62, 88, 88, 12, 88])),
        Of("All land", "autumn", 0, 4, Fair.None, (Brush.Land, 5, [0, 0, 100, 0, 100, 20, 0, 20, 0, 40, 100, 40, 100, 60, 0, 60, 0, 80, 100, 80, 100, 100, 0, 100])),
        Of("All hills", "north", 0, 4, Fair.None, (Brush.Cliff, 5, [0, 0, 100, 0, 100, 20, 0, 20, 0, 40, 100, 40, 100, 60, 0, 60, 0, 80, 100, 80, 100, 100, 0, 100])),
        Of("All flats", "ash", 0, 4, Fair.None, (Brush.Flats, 5, [0, 0, 100, 0, 100, 20, 0, 20, 0, 40, 100, 40, 100, 60, 0, 60, 0, 80, 100, 80, 100, 100, 0, 100])),
        Of("Wall", "desert", 1, 4, Fair.None, (Brush.Land, 5, [0, 26, 100, 26]), (Brush.Land, 5, [0, 46, 100, 46]), (Brush.Land, 5, [0, 66, 100, 66]), (Brush.Cliff, 3, [50, 0, 50, 100])),
        Of("Scribble", "coral", 1, 6, Fair.None, (Brush.Land, 1, [10, 10, 40, 80, 60, 10, 90, 80, 20, 40, 80, 40, 30, 90, 50, 20]), (Brush.Flats, 2, [20, 80, 80, 20, 10, 50, 90, 60]), (Brush.Cliff, 0, [50, 10, 50, 90]), (Brush.Wood, 1, [10, 90, 90, 90])),
        Of("Full wood", "delta", 0, 2, Fair.None, (Brush.Wood, 5, [20, 20, 80, 20, 80, 50, 20, 50, 20, 80, 80, 80])),
    ];
}
