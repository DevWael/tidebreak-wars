using Godot;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

/// <summary>
/// The pictures of units and buildings in the colour that the player has. Each was taken once, in blue, and that blue is a colour which nothing else in it has:
/// so it is found by its hue and painted over, beside the game while a match loads. Until one is ready the blue one is shown.
/// </summary>
public static class CoatPictures
{
    private static readonly Dictionary<string, Texture2D> _ready = [];
    private static readonly Lock _door = new();
    private static Color? _coat; // of the pictures that are ready. Nothing: blue, as they were taken
    private static int _round;

    /// <summary>A match begins: the pictures of everything that can be built in it are painted. Blue needs nothing.</summary>
    public static void Paint(Color coat, bool blue, IEnumerable<UnitType> types)
    {
        int round;
        lock (_door)
        {
            if (blue ? _coat == null : _coat == coat) return;
            (_coat, round) = (blue ? null : coat, ++_round);
            _ready.Clear();
        }
        if (blue) return;
        (string Name, Rect2 Box)[] all = [.. types.Where(t => ResourceLoader.Exists(FileOf(t.Model))).Select(t => (t.Model, PortraitFrames.Of(t.Model) ?? new Rect2(0, 0, 1, 1))).Distinct()];
        Beside.Slowly("coat pictures", () => // no text
        {
            foreach ((string name, Rect2 box) in all)
            {
                if (Volatile.Read(ref _round) != round) return;
                // Read from the file, and not asked of the engine: that one is shared with what the menus show, and when one thread lets go of it while the other gets it, the program ends. docs/hunt.md
                using Image? image = Blue(FileOf(name));
                if (image == null) { GD.PushError($"{name}: its picture cannot be read, so it stays blue"); continue; }
                image.Convert(Image.Format.Rgba8);
                byte[] points = image.GetData();
                Over(points, image.GetWidth(), image.GetHeight(), box, coat);
                Image made = Image.CreateFromData(image.GetWidth(), image.GetHeight(), false, Image.Format.Rgba8, points);
                ImageTexture texture = Handed.Texture(made);
                lock (_door) if (_round == round) _ready[name] = texture;
                Handed.Leave(made);
            }
        });
    }

    /// <summary>A large picture with an army of the player in it: coat_picture.gdshader.</summary>
    public static void Dress(CanvasItem picture, MatchSetup setup)
    {
        Sides.Choose(setup);
        if (Sides.IsBlue(Battle.Player)) return;
        Color coat = Sides.CoatOf(Sides.Own, Battle.Player);
        var paint = new ShaderMaterial { Shader = GD.Load<Shader>("res://coat_picture.gdshader") };
        paint.SetShaderParameter("coat", new Vector3(coat.R, coat.G, coat.B));
        picture.Material = paint;
    }

    /// <summary>The match is over: in the menus everything is blue again.</summary>
    public static void Leave() { lock (_door) { _coat = null; _round++; _ready.Clear(); } }

    private static string FileOf(string name) => $"res://assets/portraits/{name}.webp";

    /// <summary>
    /// The picture as it lies in the import of the engine: a head of 52 bytes, the length, and then a webp. Nothing of the engine is asked that somebody else may hold too, and the graphics card has to give nothing back.
    /// The pictures have to be imported without loss and without small copies (compress/mode=0), which the self-test "starts" looks at.
    /// </summary>
    internal static Image? Blue(string file)
    {
        const string key = "\npath=\"";
        string import = Godot.FileAccess.GetFileAsString(file + ".import");
        int from = import.IndexOf(key, StringComparison.Ordinal);
        if (from < 0) return null;
        from += key.Length;
        byte[] all = Godot.FileAccess.GetFileAsBytes(import[from..import.IndexOf('"', from)]);
        if (all.Length < 68 || !all.AsSpan(0, 4).SequenceEqual("GST2"u8) || BitConverter.ToInt32(all, 36) != 2) return null;
        int length = BitConverter.ToInt32(all, 52);
        var image = new Image();
        return length > 0 && 56 + length <= all.Length && image.LoadWebpFromBuffer(all[56..(56 + length)]) == Error.Ok ? image : null;
    }

    public static Texture2D? Of(string name)
    {
        if (_coat == null) return null;
        lock (_door) return _ready.GetValueOrDefault(name);
    }

    /// <summary>Paints what is blue. Light and wear stay, for only the hue goes.</summary>
    internal static void Over(Span<byte> points, int wide, int high, Rect2 box, Color coat)
    {
        float most = Math.Max(coat.R, Math.Max(coat.G, coat.B)), bright = 0.62f + 0.38f * most;
        (float cr, float cg, float cb) = (coat.R / most, coat.G / most, coat.B / most);
        int left = Math.Max(0, (int)((box.Position.X - 0.02f) * wide)), right = Math.Min(wide, (int)((box.End.X + 0.02f) * wide)), top = Math.Max(0, (int)((box.Position.Y - 0.03f) * high)), low = Math.Min(high, (int)((box.End.Y + 0.03f) * high));
        for (int y = top; y < low; y++)
        {
            // The sky is the same from one edge to the other, so the edge tells what is sky in this row.
            int edge = (y * wide + 4) * 4;
            (float sr, float sg, float sb) = (points[edge], points[edge + 1], points[edge + 2]);
            for (int at = (y * wide + left) * 4, end = (y * wide + right) * 4; at < end; at += 4)
            {
                float r = points[at], g = points[at + 1], b = points[at + 2];
                if (b <= g || b <= r || b < 24) continue;
                float part = Mathf.SmoothStep(0.20f, 0.30f, (b - g) / b) * Mathf.SmoothStep(0.20f, 0.36f, r / b + 0.15f * (g < r * 1.25f ? 1 : 0)) * (r < g * 1.05f ? 1 : 0) * Mathf.SmoothStep(24, 48, Math.Abs(r - sr) + Math.Abs(g - sg) + Math.Abs(b - sb));
                if (part <= 0) continue;
                float full = Math.Min(1, (b - r) / b / 0.55f), light = b * bright; // how much of it is paint, and not light that it throws back
                points[at] = (byte)Mathf.Lerp(r, light * Mathf.Lerp(1, cr, full), part);
                points[at + 1] = (byte)Mathf.Lerp(g, light * Mathf.Lerp(1, cg, full), part);
                points[at + 2] = (byte)Mathf.Lerp(b, light * Mathf.Lerp(1, cb, full), part);
            }
        }
    }
}
