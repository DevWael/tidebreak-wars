using Godot;
using TidebreakWars.Together;

namespace TidebreakWars.Game;

/// <summary>The small signs that players choose for themselves: as a letter in a line of text, on a plate in their colour, and on the pennant below their flag. Their shapes: Crest.Shapes.cs. docs/own-name.md</summary>
public static partial class Crest
{
    private static Font? _font;
    /// <summary>It has the crests as letters, and stands behind all other fonts.</summary>
    internal static Font Font => _font ??= GD.Load<Font>("res://fonts/Crests.ttf");
    public static int Count => Shapes.Length;
    /// <summary>For our tests.</summary>
    internal static string NameOf(int crest) => Shapes[crest].Name;
    /// <summary>Somebody with a newer game may have one that is not there yet.</summary>
    public static bool IsThere(int crest) => crest >= 0 && crest < Count;

    private static readonly Dictionary<(int, Color, int), Texture2D> _plates = [];
    private static readonly Dictionary<(int, Color), Texture2D> _cloth = [];

    // White on a light colour cannot be seen.
    private static string InkOn(Color ground) => ground.Luminance > 0.42f ? "#06131c" : "#ffffff";
    private static string Path(int crest, string ink) => $"<path fill='{ink}' stroke='none' fill-rule='evenodd' d='{Shapes[crest].Outline}'/>"; // no text

    /// <summary>A plate in a colour with the crest on it.</summary>
    /// <param name="points">How many points of the screen it covers.</param>
    public static Texture2D Plate(int crest, Color colour, int points)
    {
        points = Math.Clamp((points + 7) / 8 * 8, 16, 256);
        if (_plates.TryGetValue((crest, colour, points), out Texture2D? ready)) return ready;
        string shapes = $"<rect x='.5' y='.5' width='23' height='23' rx='3.4' fill='#{colour.ToHtml(false)}' stroke='#{colour.Lightened(0.35f).ToHtml(false)}' stroke-width='.9'/>" // no text
            + (IsThere(crest) ? $"<g transform='translate(3.1 3.1) scale(.742)'>{Path(crest, InkOn(colour))}</g>" : ""); // no text
        return _plates[(crest, colour, points)] = Handed.Texture(Icons.Drawn(shapes, points));
    }

    public static void Draw(CanvasItem on, int crest, Rect2 box, Color colour, float strength = 1) =>
        Look.Unmirrored(on, Plate(crest, colour, (int)(box.Size.Y * on.GetViewportTransform().Scale.X)), box, new Color(1, 1, 1, strength));

    /// <summary>The cloth of a pennant, three parts wide and two high: the crest stands near the pole, where the cloth is whole.</summary>
    public static Texture2D Cloth(int crest, Color colour)
    {
        if (_cloth.TryGetValue((crest, colour), out Texture2D? ready)) return ready;
        string ink = InkOn(colour), svg = $"<svg xmlns='http://www.w3.org/2000/svg' width='288' height='192' viewBox='0 0 36 24'><rect width='36' height='24' fill='#{colour.ToHtml(false)}'/>" // no text
            + $"<path d='M{string.Join("L", Flags.Edge().Select(p => FormattableString.Invariant($"{p.X * 36:0.##} {p.Y * 24:0.##}")))}Z' fill='none' stroke='{ink}' stroke-width='2.2' opacity='.85'/>" + (IsThere(crest) ? $"<g transform='translate(3.4 3.1) scale(.74)'>{Path(crest, ink)}</g>" : "") + "</svg>"; // no text
        var image = new Image();
        image.LoadSvgFromString(svg);
        image.GenerateMipmaps();
        return _cloth[(crest, colour)] = ImageTexture.CreateFromImage(image);
    }

    /// <summary>A name without its crest, for what would else look for it among the texts of the game: a mark that nobody sees stands before it.</summary>
    internal static string Plain(string called) => Called.NameOf(called) is var name && (name == "" || name.Any(Language.IsRight)) ? name : '\u200E' + name;

    /// <summary>A name with its plate before it. Nothing in the name is taken for a text of the game.</summary>
    public static (CrestPlate Plate, Label Name) Write(Node into, string called, int size, Color ink, Color colour, float high = 0)
    {
        var plate = new CrestPlate(Called.CrestOf(called), colour) { CustomMinimumSize = Vector2.One * (high > 0 ? high : Kit.Letters(size) * 1.3f) };
        into.AddChild(plate);
        Label label = Menu.Heading(into, "", size, ink);
        label.Text = Called.NameOf(called).Caps();
        return (plate, label);
    }
}

/// <summary>The crest of somebody on a plate in his colour, in a menu.</summary>
public sealed partial class CrestPlate(int crest, Color colour) : Control
{
    public int Crest => crest;
    public override void _Ready() => (MouseFilter, TextureFilter, SizeFlagsVertical) = (MouseFilterEnum.Ignore, TextureFilterEnum.LinearWithMipmaps, SizeFlags.ShrinkCenter);
    public override void _Draw() { if (crest >= 0) Game.Crest.Draw(this, crest, new Rect2((Size - Vector2.One * Math.Min(Size.X, Size.Y)) / 2, Vector2.One * Math.Min(Size.X, Size.Y)), colour); }
}
