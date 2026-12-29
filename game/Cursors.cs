using Godot;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

/// <summary>The mouse pointer says what a click will do, and whether the sea will be in the way.</summary>
public static class Cursors
{
    public enum Shape { Arrow, Unit, Move, Attack, AttackMove, Reverse, Place, Blocked, Floods, Dries, Turn, Sell, Repair, Patrol, Circle, Escort, Wall, Chalk }

    private const string Edge = "stroke='#06121a' stroke-linejoin='round' stroke-linecap='round'";

    /// <summary>The shape now in use.</summary>
    public static Shape Now { get; private set; } = Shape.Arrow;
    public static bool Later { get; private set; }
    private static readonly Dictionary<(Shape, bool, int), ImageTexture> _made = [];
    private static (Shape, bool, int) _set;

    /// <param name="later">A small plus: the order waits behind the others.</param>
    public static void Show(Shape shape, bool later = false)
    {
        (Now, Later) = (shape, later);
        if (DisplayServer.GetName() == "headless") return;
        // A Mac enlarges the pointer by itself on a fine screen, other systems do not.
        int points = OS.GetName() == "macOS" ? 32 : Math.Clamp((int)(32 * DisplayServer.WindowGetSize().Y / 1080f) / 4 * 4, 24, 96);
        if (_set == (shape, later, points)) return;
        _set = (shape, later, points);
        if (!_made.TryGetValue(_set, out ImageTexture? picture)) picture = _made[_set] = Handed.Texture(Icons.Drawn(Drawing(shape, later), points));
        Input.SetCustomMouseCursor(picture, Input.CursorShape.Arrow, shape == Shape.Arrow ? new Vector2(2, 2) * points / 24 : Vector2.One * points / 2);
    }

    /// <summary>Where a menu can be drawn on, and has the pointer of a cross, that is a piece of chalk from now on.</summary>
    public static void TakeChalk()
    {
        if (DisplayServer.GetName() == "headless") return;
        int points = OS.GetName() == "macOS" ? 32 : Math.Clamp((int)(32 * DisplayServer.WindowGetSize().Y / 1080f) / 4 * 4, 24, 96); // no text
        Input.SetCustomMouseCursor(Handed.Texture(Icons.Drawn(Drawing(Shape.Chalk, false), points)), Input.CursorShape.Cross, Vector2.One * points / 2);
    }

    /// <summary>Gives the normal pointer of the computer back.</summary>
    public static void Leave()
    {
        (Now, Later) = (Shape.Arrow, false);
        _set = default;
        Input.SetCustomMouseCursor(null);
    }

    /// <summary>Four arrows that point at the middle.</summary>
    private static string Arrows(string colour) => string.Concat(((int[])[0, 90, 180, 270]).Select(turn =>
        $"<path transform='rotate({turn} 12 12)' d='M12 9.6L8.4 4.4h7.2z' fill='{colour}' {Edge} stroke-width='1'/>"));

    private static string Cross(string colour) => Twice("<circle cx='12' cy='12' r='6.4'/><path d='M12 2v6M12 16v6M2 12h6M16 12h6'/>", colour);

    // First wider and dark, then thin and bright, so that it is clear on sand and on water.
    private static string Twice(string shape, string colour) =>
        $"<g fill='none' {Edge} stroke-width='4.2'>{shape}</g><g fill='none' stroke='{colour}' stroke-width='2' stroke-linecap='round'>{shape}</g>";

    /// <summary>A small sign at the lower right.</summary>
    private static string Badge(string icon, string colour) =>
        $"<circle cx='18.4' cy='18.4' r='5.4' fill='#06121a'/><g transform='translate(13.9 13.9) scale(.375)'>{Icons.Shape(icon).Replace("#fff", colour)}</g>";

    private static string Tooled(string icon, string colour) => $"<g transform='translate(1.5 1.5) scale(.875)'>{Icons.Shape(icon).Replace("stroke='#fff'", "stroke='#06121a'").Replace("stroke-width='2.2'", "stroke-width='5'")}{Icons.Shape(icon).Replace("#fff", colour)}</g>";

    public static string Drawing(Shape shape, bool later) => shape switch
    {
        Shape.Unit => Twice("<path d='M4 8.5V4h4.5M15.5 4H20v4.5M20 15.5V20h-4.5M8.5 20H4v-4.5'/>", "#8ff0a8"),
        Shape.Move => Arrows("#7df08f"),
        Shape.Attack => Cross("#ff5a48"),
        Shape.AttackMove => Cross("#ff9d3c") + "<circle cx='12' cy='12' r='2' fill='#ff9d3c'/>",
        Shape.Reverse => Arrows("#7fc8ff"),
        Shape.Place => Arrows("#f5b041"),
        Shape.Blocked => Twice("<circle cx='12' cy='12' r='7.5'/><path d='M6.9 6.9l10.2 10.2'/>", "#c2ccd2"),
        Shape.Floods => Arrows("#ff5a48") + Badge("wave", "#8fdcf5"),
        Shape.Dries => Arrows("#ff5a48") + Badge("anchor", "#f0d28a"),
        Shape.Sell => Tooled("sell", "#f5b041"),
        Shape.Repair => Tooled("repair", "#7df08f"),
        // The tip of the stick is the point that counts.
        Shape.Chalk => "<g transform='translate(12 12) rotate(45)'><rect x='-2.600' y='-11' width='5.200' height='11' rx='1.600' fill='#f4f1e6' stroke='#06121a' stroke-width='1.400'/><rect x='-2.600' y='-11' width='5.200' height='4.200' rx='1.600' fill='#8fc3f0' stroke='#06121a' stroke-width='1'/></g>",
        Shape.Wall => Tooled("wall", "#7df08f"),
        // A dot in the middle says which point is meant.
        Shape.Patrol => Twice("<path d='M4 7.500h15M15.500 3.500l4 4-4 4M20 16.500H5M8.500 12.500l-4 4 4 4'/>", "#f5d76e") + "<circle cx='12' cy='12' r='1.700' fill='#f5d76e'/>",
        Shape.Circle => Twice("<path d='M19.500 12a7.500 7.500 0 1 1-2.300-5.400M18.500 2.500v5h-5'/>", "#f5d76e") + "<circle cx='12' cy='12' r='1.700' fill='#f5d76e'/>",
        Shape.Escort => Twice("<path d='M8.500 3.500L3.500 5.500v6.500c0 4.200 2 6.700 5 8.500M15.500 3.500l5 2v6.500c0 4.200-2 6.700-5 8.500'/>", "#5cf07a") + "<circle cx='12' cy='12' r='2.200' fill='#5cf07a' stroke='#06121a'/>",
        Shape.Turn => Twice("<path d='M5 12a7 7 0 1 1 2.5 5.4M5 7v5h5'/>", "#eaf4f8"),
        _ => $"<path d='M2.5 2l15.5 9.4-6.8 1.5-3.7 6z' fill='#eaf4f8' {Edge} stroke-width='1.3'/>",
    } + (later && shape is not (Shape.Floods or Shape.Dries) ? "<circle cx='19' cy='19' r='4.6' fill='#06121a'/><path d='M19 16.4v5.2M16.4 19h5.2' fill='none' stroke='#eaf4f8' stroke-width='1.6' stroke-linecap='round'/>" : "");
}
