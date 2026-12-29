namespace TidebreakWars.NewCoast;

/// <summary>
/// The coast of the walking island (docs/walking-island.md), drawn like one of a player: deep sea in the north, wide flats in the middle, and a shore with four start places in the south, and a rock with a fifth one far out.
/// So whoever looks north, as the camera does at first, sees it come.
/// </summary>
public static class SkerryBay
{
    // Points in percent of the paper.
    private static Stroke S(Brush brush, int size, params int[] at)
    {
        var line = new Peg[at.Length / 2];
        for (int n = 0; n < line.Length; n++) line[n] = At(at[2 * n], at[2 * n + 1]);
        return new Stroke(brush, size, Fair.None, line);
    }

    private static Peg At(int x, int y) => new(x * 200 / 100, y * 200 / 100);

    public static readonly Drawing Drawing = new()
    {
        Name = "Skerry Bay", Wide = 200, High = 200, Climate = Array.IndexOf(Drawing.Climates, "storm"), Places = 5, Luck = 3,
        Strokes =
        [
            // The flats: a broad tongue in the middle, and what falls dry before each base.
            S(Brush.Flats, 5, 22, 60, 50, 50, 78, 60), S(Brush.Flats, 5, 28, 70, 72, 70), S(Brush.Flats, 5, 50, 42, 50, 64),
            // The shore, and two capes that close the bay.
            S(Brush.Land, 5, 4, 60, 10, 80, 26, 90, 50, 94, 74, 90, 90, 80, 96, 60), S(Brush.Land, 5, 0, 98, 100, 98), S(Brush.Land, 4, 6, 48, 8, 60), S(Brush.Land, 4, 94, 48, 92, 60),
            S(Brush.Land, 4, 38, 84, 62, 84),
            S(Brush.Cliff, 3, 2, 42, 4, 52), S(Brush.Cliff, 3, 98, 42, 96, 52), S(Brush.Cliff, 3, 44, 98, 56, 98), S(Brush.Cliff, 2, 0, 88, 6, 96), S(Brush.Cliff, 2, 100, 88, 94, 96),
            // A rock far out, where nobody starts: the rules want a place for the island too.
            S(Brush.Land, 3, 92, 9, 93, 11), S(Brush.Cliff, 1, 97, 5, 96, 13),
            S(Brush.Wood, 3, 24, 98, 34, 97), S(Brush.Wood, 3, 66, 97, 76, 98), S(Brush.Wood, 2, 50, 86, 50, 90), S(Brush.Wood, 2, 3, 68, 4, 76), S(Brush.Wood, 2, 97, 68, 96, 76),
        ],
        Starts = [At(16, 72), At(35, 84), At(65, 84), At(84, 72), At(92, 10)],
        Forts = [],
    };

    public static readonly string Title = OwnCoast.TitleOf(Drawing);
}
