using TidebreakWars.NewCoast;

namespace TidebreakWars.Game;

public partial class Main
{
    /// <summary>The page on which the player draws a coast.</summary>
    /// <param name="title">Of a coast that is there, or nothing for an empty paper.</param>
    internal void ShowOwn(string? title)
    {
        // One that is only known from its title, because its file is gone, becomes one of his again.
        OwnShelf.Entry? entry = title == null ? null : OwnShelf.WithTitle(title) ?? (OwnCoast.Of(title) is { } drawing ? new OwnShelf.Entry(OwnShelf.NewId(), "", drawing) : null);
        var page = new OwnScreen(entry);
        // The coast that is chosen stays chosen when he has drawn on it, also when he only goes back.
        bool chosen = title != null && title == MatchChoice.Map;
        page.Done += done => { if ((done ?? (chosen ? page.First : null)) is { } map) MatchChoice.SetMap(map); ShowStart(); };
        Show(page, page.Leave);
    }

    // For development pictures.
    private void PreviewOwn(string name)
    {
        OwnShelf.Again(empty: true);
        Drawing drawing = name is "own-empty" or "own-new" ? new Drawing() : name == "own-faults" ? OwnSample.Torn : OwnSample.Ten;
        string title = OwnCoast.TitleOf(drawing);
        if (name is "own-start" or "own-all")
        {
            OwnShelf.Save("one", drawing, null);
            MatchChoice.SetMap(title);
            ShowStart();
            if (name == "own-all") ((SetupScreen)_screen!).OpenOwn();
            return;
        }
        ShowOwn(name == "own-empty" ? null : title);
        if (name == "own-high") ((OwnScreen)_screen!).Paper.Flooded = true;
        if (name == "own-new") ((OwnScreen)_screen!).OpenNew();
    }
}

/// <summary>Drawings for pictures and for the self-test.</summary>
internal static class OwnSample
{
    private static Stroke S(Brush brush, int size, params int[] at) => new(brush, size, Fair.None, [.. Enumerable.Range(0, at.Length / 2).Select(n => new Peg(at[2 * n] * 2, at[2 * n + 1] * 2))]);

    /// <summary>Ten rough strokes: the first picture of docs/own-coast.md.</summary>
    public static readonly Drawing Ten = new()
    {
        Name = "Hook Island", Climate = 0, Places = 4, // no text
        Strokes =
        [
            S(Brush.Flats, 5, 24, 30, 46, 22, 74, 34, 78, 62, 56, 78, 28, 70), S(Brush.Land, 5, 22, 26, 40, 24, 52, 30), S(Brush.Land, 5, 76, 34, 80, 52, 74, 70), S(Brush.Land, 5, 26, 62, 34, 74, 50, 80),
            S(Brush.Sea, 4, 50, 44, 58, 52, 54, 60), S(Brush.Sea, 2, 2, 48, 24, 46, 48, 50), S(Brush.Cliff, 3, 36, 18, 44, 26), S(Brush.Cliff, 3, 84, 42, 76, 52), S(Brush.Wood, 3, 32, 68, 40, 80), S(Brush.Wood, 3, 70, 28, 76, 34),
        ],
    };

    /// <summary>Islands without a way between them.</summary>
    public static readonly Drawing Torn = new() { Name = "Four Rocks", Climate = 3, Places = 4, Strokes = [S(Brush.Land, 5, 22, 22, 30, 26), S(Brush.Land, 5, 78, 24), S(Brush.Flats, 5, 24, 40, 24, 60), S(Brush.Land, 5, 22, 78, 32, 74), S(Brush.Land, 4, 78, 80), S(Brush.Cliff, 2, 30, 20, 40, 30)] }; // no text
}
