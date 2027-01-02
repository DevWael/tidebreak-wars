using Godot;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

/// <summary>The colours, letters and panels that all parts of the battle screen share.</summary>
public static class Look
{
    public static readonly Color Ink = new("eaf4f8"), Quiet = new("bdd0da"), Brass = new("d9b36a"), Back = new(0.024f, 0.055f, 0.078f, 0.86f), Line = new(0.55f, 0.75f, 0.84f, 0.30f);
    public static readonly Color Gold = new("f5b041"), Good = new("5cf07a"), Bad = new("ff7a66"), Danger = new("ff4538"), Sea = new("8fdcf5"), Dark = new("06121a");
    /// <summary>Of the player and of a single enemy, for menus. In a match everybody has the colour from Sides.</summary>
    public static readonly Color[] TeamColour = [new("5aa9ee"), new("ef6b57")];

    /// <summary>Letters for reading, for numbers and names, and narrow ones for titles.</summary>
    public static readonly Font Letters = GD.Load<Font>("res://fonts/Barlow-Medium.ttf"), Strong = GD.Load<Font>("res://fonts/Barlow-SemiBold.ttf"), Title = GD.Load<Font>("res://fonts/BarlowCondensed-Bold.ttf");

    private static readonly StyleBoxFlat _part = Rounded(Colors.White, 3, Colors.White, 0);

    /// <summary>The colour of an order: green to go, orange to fight, blue to pull back.</summary>
    public static Color Of(OrderKind kind) => kind switch
    {
        OrderKind.AttackMove or OrderKind.Attack or OrderKind.ForceFire => new Color("ff9d3c"),
        OrderKind.Retreat or OrderKind.Reverse => new Color("7fc8ff"),
        OrderKind.AwaitTide => Sea,
        OrderKind.Ability or OrderKind.Patrol or OrderKind.LayMines => new Color("f5d76e"),
        OrderKind.Escort => Good,
        _ => new Color("7df08f"),
    };

    public static Color OfHealth(float health) => health > 0.6f ? Good : health > 0.3f ? Half : Low;
    /// <summary>Green, yellow, and a deep orange for who is hardly alive: louder with each step, and never the red of the enemy.</summary>
    public static readonly Color Half = new("ffdf4a"), Low = new("ff8412");

    public static float Wide(string text, int size, Font? font = null)
    {
        font ??= Letters;
        if ((Language.Now, Pad.InUse) is var words && words != _words) { _wide.Clear(); _words = words; }
        if (_wide.TryGetValue((text, size, font), out float known)) return known;
        if (_wide.Count > 6000) _wide.Clear(); // numbers that count never come back
        return _wide[(text, size, font)] = font.GetStringSize(Shown(text), HorizontalAlignment.Left, -1, size).X;
    }
    // The panels ask for the same few hundred texts in every picture, and the engine sets each of them anew to measure it.
    private static readonly Dictionary<(string, int, Font), float> _wide = [];
    private static (object? Language, bool Pad) _words;

    /// <summary>Text with a dark edge, for use straight on the battlefield.</summary>
    public static void Text(CanvasItem on, Vector2 place, string text, int size, Color colour, HorizontalAlignment align = HorizontalAlignment.Left, Font? font = null)
    {
        font ??= Letters;
        text = Shown(text);
        place = Upright(on, Aligned(place, text, size, align, font), text, size, font);
        Note(on, place, text, size, font);
        on.DrawStringOutline(font, place, text, HorizontalAlignment.Left, -1, size, 6, new Color(0, 0, 0, 0.75f * colour.A));
        on.DrawString(font, place, text, HorizontalAlignment.Left, -1, size, colour);
        TurnedAgain(on);
    }

    /// <summary>Text on a dark plate, for what must be read on sand and on water.</summary>
    public static void Plate(CanvasItem on, Vector2 place, string text, int size, Color colour)
    {
        Part(on, new Rect2(place.X - 7, place.Y - size, Wide(text, size, Strong) + 14, size + 7), new Color(Dark, 0.80f * colour.A));
        Plain(on, place, text, size, colour, font: Strong);
    }

    /// <summary>The smallest letters that can still be read on a small screen.</summary>
    public const int Least = 13;

    /// <summary>Makes a text fit: smaller letters first, then the next shorter text, and at last its beginning is cut off, because the key itself stands behind the keys that are held with it.</summary>
    /// <param name="texts">The same thing in fewer and fewer letters.</param>
    public static (string Text, int Size) Fit(float room, int size, params ReadOnlySpan<string> texts)
    {
        foreach (string text in texts)
            for (int s = size; s >= Least; s--)
                if (Wide(text, s, Strong) <= room) return (text, s);
        string cut = texts[^1];
        while (cut != "" && Wide("…" + cut, Least, Strong) > room)
        {
            int held = cut.IndexOf('+', 0, cut.Length - 1); // first the keys that are held, one by one, then letters
            cut = cut[Math.Max(held + 1, 1)..];
        }
        return ("…" + cut, Least);
    }

    /// <summary>Where the names of keys were drawn last, and on what, for the self-test.</summary>
    public static readonly Dictionary<string, (Rect2 On, Rect2 Text, string Says)> KeyNames = [];

    /// <summary>A filled circle with a soft edge, from a picture that was made once. Many of them in a row are one drawing; with DrawCircle each is a shape of its own that the engine works out anew.</summary>
    public static void Disc(CanvasItem on, Vector2 middle, float radius, Color colour)
    {
        // The picture has two points of room around the circle, so that its smaller sizes do not touch the edge.
        float half = radius * DiscSide / (DiscSide - 4);
        on.DrawTextureRect(_disc ??= MakeDisc(), new Rect2(middle - Vector2.One * half, Vector2.One * half * 2), false, colour);
    }

    private const int DiscSide = 128;
    private static Texture2D? _disc;

    private static ImageTexture MakeDisc()
    {
        var points = new byte[DiscSide * DiscSide * 2];
        for (int y = 0, at = 0; y < DiscSide; y++)
            for (int x = 0; x < DiscSide; x++, at += 2)
            {
                float far = new Vector2(x + 0.5f - DiscSide / 2f, y + 0.5f - DiscSide / 2f).Length();
                (points[at], points[at + 1]) = (255, (byte)(255 * Math.Clamp(DiscSide / 2f - 2 - far + 0.5f, 0, 1)));
            }
        Image picture = Image.CreateFromData(DiscSide, DiscSide, false, Image.Format.La8, points);
        picture.GenerateMipmaps();
        return Handed.Texture(picture);
    }

    /// <summary>The short name of a key on a button, never wider than its room there.</summary>
    public static void KeyName(CanvasItem on, Act act, Rect2 button, Vector2 place, float room, Color colour, HorizontalAlignment align, int size = Kit.Small)
    {
        (string text, size) = Fit(room, size, Keys.Short(act));
        if (IsStroke(text)) (size, place) = (size * 2, place + new Vector2(0, size * 0.4f));
        Vector2 from = Aligned(place, text, size, align, Strong);
        KeyNames[$"{on.GetType().Name} {act}"] = (Seen(button), Seen(new Rect2(from.X, from.Y - size * 0.75f, Wide(text, size, Strong), size * 0.75f)), text);
        Plain(on, from, text, size, colour, font: Strong);
    }

    /// <summary>The keys ` and ' are one small stroke high above the line. In the size of a letter they look like dust, and like each other.</summary>
    private static bool IsStroke(string key) => key is "`" or "'"; // no text

    private const float CapSide = 14;

    /// <summary>How wide a key of the keyboard is with its letters.</summary>
    public static float CapWide(string key, int size = Kit.Small, float most = float.MaxValue)
    {
        (key, int letters) = Fit(most - CapSide, size, key);
        return Math.Max(size + 10, Wide(key, letters, Strong) + CapSide);
    }

    /// <summary>A key of the keyboard with its letters. Says how wide it is.</summary>
    /// <param name="most">It never gets wider than this.</param>
    /// <param name="strength">Less than 1 for one that can wait.</param>
    public static float Cap(CanvasItem on, Vector2 place, string key, int size = Kit.Small, float most = float.MaxValue, float strength = 1)
    {
        var cap = new Rect2(place, CapWide(key, size, most), size + 9);
        (key, int letters) = Fit(most - CapSide, size, key);
        Part(on, cap, new Color(Dark, 0.85f * strength), new Color(Quiet, 0.65f * strength));
        on.DrawRect(new Rect2(cap.Position.X + 2, cap.End.Y - 3, cap.Size.X - 4, 2), new Color(Quiet, 0.35f * strength));
        if (IsStroke(key)) (letters, place.Y) = (letters * 2, place.Y + size * 0.4f);
        else place.Y -= (size - letters) * 0.35f;
        Plain(on, new Vector2(cap.GetCenter().X, place.Y + size + 1), key, letters, new Color(Ink, strength), HorizontalAlignment.Center, Strong);
        return cap.Size.X;
    }

    /// <summary>What is behind the picture of a unit.</summary>
    public static readonly Color PhotoGround = new("123243");

    /// <summary>The middle of a photo of a unit, cut to the shape of a box.</summary>
    /// <param name="grey">How much of its colours is gone: this cannot be had now.</param>
    public static void Photo(CanvasItem on, UnitType type, Rect2 box, Color tint, float closer = 1, float grey = 0, bool ground = true)
    {
        if (ground) on.DrawRect(box, PhotoGround);
        if (Portrait(type) is not { } photo) { if (on is Control control) Icon(control, Icons.Of(type), box.GetCenter(), Math.Min(box.Size.X, box.Size.Y) * 0.6f, new Color(tint, 0.7f)); return; }
        Vector2 size = photo.GetSize();
        Rect2 part = PartOf(type, size, box.Size, closer);
        if (IsTurned(on)) { box = Seen(box); on.DrawSetTransformMatrix(Transform2D.Identity); }
        on.DrawTextureRectRegion(photo, box, part, tint);
        // The grey one lies over it, as strong as wanted. It has half the size.
        if (grey > 0 && Greyed(type) is { } pale) on.DrawTextureRectRegion(pale, box, new Rect2(part.Position / 2, part.Size / 2), new Color(tint, grey));
        TurnedAgain(on);
    }

    /// <summary>Text without an edge, for use on a panel.</summary>
    public static void Plain(CanvasItem on, Vector2 place, string text, int size, Color colour, HorizontalAlignment align = HorizontalAlignment.Left, Font? font = null)
    {
        font ??= Letters;
        text = Shown(text);
        place = Upright(on, Aligned(place, text, size, align, font), text, size, font);
        Note(on, place, text, size, font);
        on.DrawString(font, place, text, HorizontalAlignment.Left, -1, size, colour);
        TurnedAgain(on);
    }

    /// <summary>Text in several lines, from the side on which the language begins.</summary>
    /// <param name="place">Where the first line begins, as for a language from left to right.</param>
    public static void Lines(CanvasItem on, Vector2 place, string text, float room, int size, Color colour, int most = -1, Font? font = null)
    {
        text = Shown(text);
        if (Language.Watches && text != "") Paragraphs.Add(text);
        if (Language.Watches && most > 0 && Tall(text, room, size) > (most + 0.5f) * Letters.GetHeight(size)) Language.Cut.Add(text);
        if (IsTurned(on)) { float axis = _turned!.Value.Axis; place.X = axis - place.X - room; on.DrawSetTransformMatrix(Transform2D.Identity); }
        on.DrawMultilineString(font ?? Letters, place, Together(text), Language.Rtl ? HorizontalAlignment.Right : HorizontalAlignment.Left, room, size, most, colour);
        TurnedAgain(on);
    }

    /// <summary>For the self-test, while <see cref="Language.Watches"/> is on: every line that was drawn since somebody emptied this, and where.</summary>
    public static readonly List<(CanvasItem On, string Text, Rect2 Box)> Written = [];
    /// <summary>The same for texts of several lines, without their place.</summary>
    public static readonly HashSet<string> Paragraphs = [];

    private static void Note(CanvasItem on, Vector2 place, string text, int size, Font font)
    {
        if (Language.Watches && text != "") Written.Add((on, text, new Rect2(place.X, place.Y - size * 0.7f, font.GetStringSize(text, HorizontalAlignment.Left, -1, size).X, size * 0.7f)));
    }

    /// <summary>How high a text is in lines of this length.</summary>
    public static float Tall(string text, float room, int size) => Letters.GetMultilineStringSize(Together(Shown(text)), HorizontalAlignment.Left, room, size).Y;

    /// <summary>The last two words of a longer text stay on one line, so that no last line has a single word. A space that does not break holds them.</summary>
    public static string Together(string text)
    {
        int last = text.LastIndexOf(' ');
        if (last <= 0 || text.Length - last > 14 || text.LastIndexOf('\n') > last) return text;
        int before = text.LastIndexOf(' ', last - 1);
        // Two long words in a narrow place would only leave a hole in the line before.
        return before <= 0 || last - before > 14 || text.LastIndexOf(' ', before - 1) < 0 ? text : $"{text[..last]}\u00A0{text[(last + 1)..]}"; // no text
    }

    // ---- From right to left ----

    private static (CanvasItem On, float Axis)? _turned; // what is turned, and twice the middle of the box
    private static bool IsTurned(CanvasItem on) => _turned is { } turned && turned.On == on;

    /// <summary>In a language that is written from right to left, everything that is drawn after this stands the other way round inside a box. Letters, icons and photos are not mirrored. It ends with <see cref="Straight"/>.</summary>
    public static void Turn(CanvasItem on, Rect2 box)
    {
        if (!Language.Rtl) return;
        _turned = (on, box.Position.X + box.End.X);
        TurnedAgain(on);
    }

    /// <summary>A picture that is never mirrored, such as a flag, or a part of one.</summary>
    public static void Unmirrored(CanvasItem on, Texture2D picture, Rect2 box, Color tint, Rect2? part = null)
    {
        if (IsTurned(on)) { box = Seen(box); on.DrawSetTransformMatrix(Transform2D.Identity); }
        on.DrawTextureRectRegion(picture, box, part ?? new Rect2(Vector2.Zero, picture.GetSize()), tint);
        TurnedAgain(on);
    }

    /// <summary>The same for a whole control of a menu.</summary>
    public static void Turn(Control on) => Turn(on, new Rect2(Vector2.Zero, on.Size));

    public static void Straight(CanvasItem on)
    {
        if (!IsTurned(on)) return;
        _turned = null;
        on.DrawSetTransformMatrix(Transform2D.Identity);
    }

    /// <summary>Before a new picture is painted: whatever was turned before and never set straight does not count any more.</summary>
    public static void Fresh() => _turned = null;

    /// <summary>Where a box is seen that is drawn now.</summary>
    public static Rect2 Seen(Rect2 box) => _turned is { } turned ? box with { Position = new Vector2(turned.Axis - box.End.X, box.Position.Y) } : box;

    /// <summary>For whoever draws something in parts that is never mirrored: whether a box is turned now, and how it goes on afterwards.</summary>
    public static bool Turned(CanvasItem on) => IsTurned(on);
    public static void Again(CanvasItem on) => TurnedAgain(on);

    private static void TurnedAgain(CanvasItem on) { if (IsTurned(on)) on.DrawSetTransformMatrix(new Transform2D(-1, 0, 0, 1, _turned!.Value.Axis, 0)); }

    private static Vector2 Upright(CanvasItem on, Vector2 place, string text, int size, Font font)
    {
        if (!IsTurned(on)) return place;
        on.DrawSetTransformMatrix(Transform2D.Identity);
        return new Vector2(_turned!.Value.Axis - place.X - Wide(text, size, font), place.Y);
    }

    private static Vector2 Aligned(Vector2 place, string text, int size, HorizontalAlignment align, Font font)
    {
        if (align != HorizontalAlignment.Left) place.X -= Wide(text, size, font) / (align == HorizontalAlignment.Center ? 2 : 1);
        return place;
    }

    // The frame of a panel: dark glass in a steel edge with cut corners and a bolt in each. It is drawn once, large, and then put
    // together from nine pieces, so that the corners keep their shape at every size of the panel and of the screen.
    public const int FrameSide = 72, Corner = 22;
    private const int Finer = 4;
    private static ImageTexture? _frame;
    private static string FrameShape =>
        "<defs><linearGradient id='g' x1='0' y1='0' x2='0' y2='1'><stop offset='0' stop-color='#1a303d'/><stop offset='.35' stop-color='#0b1a23'/><stop offset='1' stop-color='#050d13'/></linearGradient>" +
        "<linearGradient id='s' x1='0' y1='0' x2='0' y2='1'><stop offset='0' stop-color='#9db4c1'/><stop offset='.4' stop-color='#4d6472'/><stop offset='1' stop-color='#1f2f39'/></linearGradient></defs>" +
        "<path d='M9 1.5H63L70.5 9V63L63 70.5H9L1.5 63V9z' fill='url(#g)' fill-opacity='.97' stroke='#03080b' stroke-width='3'/>" +
        "<path d='M9.5 2.5H62.5L69.5 9.5V62.5L62.5 69.5H9.5L2.5 62.5V9.5z' fill='none' stroke='url(#s)' stroke-width='1.6'/>" +
        "<path d='M10.5 5.2H61.5L66.8 10.5V61.5L61.5 66.8H10.5L5.2 61.5V10.5z' fill='none' stroke='#bfe0f0' stroke-opacity='.13' stroke-width='1'/>" +
        // Plates of steel hold the corners, as on the instruments of a ship.
        $"<defs><linearGradient id='b' x1='0' y1='0' x2='1' y2='1'><stop offset='0' stop-color='#{Kit.Corner.Lightened(0.3f).ToHtml(false)}'/><stop offset='.5' stop-color='#{Kit.Corner.ToHtml(false)}'/><stop offset='1' stop-color='#{Kit.Corner.Darkened(0.5f).ToHtml(false)}'/></linearGradient></defs>" +
        "<g fill='url(#b)' stroke='#03080b' stroke-width='.8'><path d='M9.300 1.800H20L16.500 6H11.200L6 11.200V16.500L1.800 20V9.300z'/><path d='M62.700 1.800H52L55.500 6H60.800L66 11.200V16.500L70.200 20V9.300z'/>" +
        "<path d='M9.300 70.200H20L16.500 66H11.200L6 60.800V55.500L1.800 52V62.700z'/><path d='M62.700 70.200H52L55.500 66H60.800L66 60.800V55.500L70.200 52V62.700z'/></g>" +
        "<g fill='#0a1419'><circle cx='7.700' cy='7.700' r='1'/><circle cx='64.300' cy='7.700' r='1'/><circle cx='7.700' cy='64.300' r='1'/><circle cx='64.300' cy='64.300' r='1'/></g>";

    public static ImageTexture Frame => _frame ??= Drawn(FrameSide, FrameShape);

    /// <summary>Turns the inside of a square SVG picture into a texture, much finer than it will be shown.</summary>
    public static ImageTexture Drawn(int side, string shapes)
    {
        var image = new Image();
        image.LoadSvgFromString($"<svg xmlns='http://www.w3.org/2000/svg' width='{side}' height='{side}' viewBox='0 0 {side} {side}'>{shapes}</svg>", Finer);
        image.GenerateMipmaps();
        return Handed.Texture(image);
    }

    /// <summary>A panel in a steel frame.</summary>
    public static void Box(CanvasItem on, Rect2 box, float strength = 1)
    {
        if (strength > 0.98f) BehindPanels.Note(on, box);
        Pieces(box, FrameSide, Corner, Finer, (place, from) => on.DrawTextureRectRegion(Frame, place, from, new Color(1, 1, 1, strength)));
    }

    /// <summary>Steel angles at the corners of a small plate, so that it belongs to the large ones.</summary>
    public static void Corners(CanvasItem on, Rect2 box, float strength = 1, float long_ = 9)
    {
        ReadOnlySpan<(Vector2 At, Vector2 Way)> four = [(box.Position, new(1, 1)), (new(box.End.X, box.Position.Y), new(-1, 1)), (new(box.Position.X, box.End.Y), new(1, -1)), (box.End, new(-1, -1))];
        foreach ((Vector2 at, Vector2 way) in four) on.DrawPolyline([at + new Vector2(0, way.Y * long_), at, at + new Vector2(way.X * long_, 0)], new Color(Kit.Corner, strength), 2.2f);
    }

    /// <summary>Cuts a picture into nine pieces and says where each one goes, so that the corners keep their shape at every size.</summary>
    /// <param name="side">How wide the picture is, in units of the screen.</param>
    /// <param name="finer">How many points of the picture there are for each of them.</param>
    public static void Pieces(Rect2 box, float side, float corner, float finer, Action<Rect2, Rect2> put)
    {
        float cut = corner;
        corner = Math.Min(corner, Math.Min(box.Size.X, box.Size.Y) / 2);
        ReadOnlySpan<float> x = [box.Position.X, box.Position.X + corner, box.End.X - corner, box.End.X], y = [box.Position.Y, box.Position.Y + corner, box.End.Y - corner, box.End.Y], from = [0, cut, side - cut, side];
        for (int row = 0; row < 3; row++)
            for (int column = 0; column < 3; column++)
                put(new Rect2(x[column], y[row], x[column + 1] - x[column], y[row + 1] - y[row]), new Rect2(from[column] * finer, from[row] * finer, (from[column + 1] - from[column]) * finer, (from[row + 1] - from[row]) * finer));
    }

    /// <summary>Lies over a picture that the mouse points at: it only gets lighter. A white frame belongs to the controller.</summary>
    public static readonly Color Pointed = new(Ink, 0.16f);

    private static StyleBox? _key, _hotKey, _litKey, _idleKey;

    /// <summary>A key of the battle screen: the same steel plate as that of the menus.</summary>
    /// <param name="lit">It is chosen: blue.</param>
    public static void KeyBox(CanvasItem on, Rect2 box, bool hot, bool lit = false, bool works = true) =>
        on.DrawStyleBox(lit ? _litKey ??= Menu.Lit() : !works ? _idleKey ??= Menu.Idle() : hot ? _hotKey ??= Menu.Plain(true) : _key ??= Menu.Plain(false), box);

    /// <summary>For the self-test: the letters of all shortcuts are seen, wherever the mouse is.</summary>
    public static bool AllKeys { get; set; }

    private static readonly Dictionary<string, Texture2D?> _portraits = [];

    private static readonly Dictionary<string, Texture2D?> _greyed = [];

    /// <summary>The same picture in the grey of a slate, light enough to know the shape.</summary>
    private static Texture2D? Greyed(UnitType type)
    {
        if (_greyed.TryGetValue(type.Model, out Texture2D? ready)) return ready;
        if (Portrait(type)?.GetImage() is not { } image) return _greyed[type.Model] = null;
        if (image.IsCompressed()) image.Decompress();
        image.Resize(image.GetWidth() / 2, image.GetHeight() / 2, Image.Interpolation.Lanczos);
        image.AdjustBcs(1.12f, 0.92f, 0.10f);
        return _greyed[type.Model] = Handed.Texture(image);
    }

    /// <summary>In this match the gold trucks of NATO carry the post: see <see cref="MissionPlan.HasPost"/>.</summary>
    internal static bool Post { get; set; }

    /// <summary>The picture of a type of unit, or nothing when there is none yet.</summary>
    public static Texture2D? Portrait(UnitType type)
    {
        string name = Post && type.Model == "gold-runner" ? "post-truck" : type.Model; // no text
        if (CoatPictures.Of(name) is { } own) return own;
        if (_portraits.TryGetValue(name, out Texture2D? ready)) return ready;
        string file = $"res://assets/portraits/{name}.webp";
        return _portraits[name] = ResourceLoader.Exists(file) ? Soft.Take(file) : null;
    }

    /// <summary>It will be seen soon: it comes from the disk beside the drawing.</summary>
    public static void AskPortrait(UnitType type) { if (!_portraits.ContainsKey(type.Model) && $"res://assets/portraits/{type.Model}.webp" is var file && ResourceLoader.Exists(file)) Soft.Ask(file); }

    /// <summary>The part of the picture of a unit for a tile of any shape: all of the unit, as large as it can be.</summary>
    /// <param name="size">Of the picture.</param>
    /// <param name="closer">Larger than that: 1.12 cuts a little off.</param>
    public static Rect2 PartOf(UnitType type, Vector2 size, Vector2 tile, float closer = 1)
    {
        const float air = 1.12f;
        float shape = tile.X / tile.Y;
        Rect2 stands = PortraitFrames.Of(type.Model) is { } known ? new Rect2(known.Position * size, known.Size * size) : new Rect2(Vector2.Zero, size);
        float wide = Math.Min(Math.Max(stands.Size.X * air, stands.Size.Y * air * shape), Math.Min(size.X, size.Y * shape)) / closer;
        var part = new Vector2(wide, wide / shape);
        return new Rect2((stands.GetCenter() - part / 2).Clamp(Vector2.Zero, size - part), part);
    }

    /// <summary>How many: the same small tag at the upper left of every picture.</summary>
    public static void Count(CanvasItem on, Vector2 corner, int count)
    {
        string many = $"×{count}"; // no text
        var tag = new Rect2(corner, Wide(many, Kit.Small, Title) + 10, 22);
        on.DrawRect(tag, Kit.Steel);
        Plain(on, new Vector2(tag.GetCenter().X, tag.End.Y - 5), many, Kit.Small, Ink, HorizontalAlignment.Center, Title);
    }

    /// <summary>A small filled part with round corners.</summary>
    public static void Part(CanvasItem on, Rect2 box, Color colour, Color? edge = null, float width = 1)
    {
        _part.BgColor = colour;
        _part.BorderColor = edge ?? colour;
        _part.SetBorderWidthAll(edge == null ? 0 : Mathf.CeilToInt(width));
        on.DrawStyleBox(_part, box);
    }

    public static void Bar(CanvasItem on, Rect2 box, float share, Color colour)
    {
        on.DrawRect(box, new Color(1, 1, 1, 0.13f));
        on.DrawRect(box with { Size = new Vector2(box.Size.X * Mathf.Clamp(share, 0, 1), box.Size.Y) }, colour);
    }

    /// <param name="size">In units of the screen, of which there are 1080 from top to bottom.</param>
    private static (ulong Picture, CanvasItem? On) _scaled;
    private static float _scale;
    public static void Icon(CanvasItem on, string name, Vector2 middle, float size, Color colour)
    {
        // A panel has many, and all of them at one scale.
        if (_scaled != (Engine.GetProcessFrames(), on)) (_scaled, _scale) = ((Engine.GetProcessFrames(), on), on.GetViewportTransform().Scale.X);
        float scale = _scale;
        if (IsTurned(on)) { name = Icons.Way(name); middle.X = _turned!.Value.Axis - middle.X; on.DrawSetTransformMatrix(Transform2D.Identity); }
        on.DrawTextureRect(Icons.Get(name, (int)(size * scale)), new Rect2(middle - Vector2.One * size / 2, Vector2.One * size), false, colour);
        TurnedAgain(on);
    }

    /// <summary>The same words on one line, or on two of about the same length when one is too long for the room.</summary>
    public static string[] TwoLines(string text, float room, int size, Font font)
    {
        if (Wide(text, size, font) <= room || !text.Contains(' ')) return [text];
        // Where a sentence ends, otherwise near the middle.
        int cut = text.IndexOf(". ") + 1; // no text
        if (cut <= 0) cut = Enumerable.Range(1, text.Length - 2).Where(n => text[n] == ' ').MinBy(n => Math.Abs(n - text.Length / 2));
        return [text[..cut], text[(cut + 1)..]];
    }

    /// <summary>A sign cut out of brass: with its shadow, and lighter where the light falls on it.</summary>
    public static void Relief(CanvasItem on, string name, Vector2 middle, float size, Color colour)
    {
        Icon(on, name, middle + new Vector2(0.8f, 1.6f), size, new Color(0, 0, 0, 0.55f * colour.A));
        Icon(on, name, middle - new Vector2(0, 0.7f), size, new Color(colour.Lightened(0.45f), colour.A));
        Icon(on, name, middle, size, colour);
    }

    private static StyleBoxFlat Rounded(Color fill, int corner, Color edge, int width)
    {
        var style = new StyleBoxFlat { BgColor = fill, BorderColor = edge, AntiAliasingSize = 0.6f };
        style.SetCornerRadiusAll(corner);
        style.SetBorderWidthAll(width);
        return style;
    }

    /// <summary>Ticks as minutes and seconds.</summary>
    public static string Minutes(int ticks) => $"{ticks / Tide.TicksPerSecond / 60}:{ticks / Tide.TicksPerSecond % 60:00}";
}
