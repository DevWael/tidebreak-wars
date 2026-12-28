using Godot;
using TidebreakWars.NewCoast;

namespace TidebreakWars.Game;

/// <summary>A drawn coast that is ready: the land, and its picture from above with a point for each metre. Everything in here is made beside the drawing thread.</summary>
/// <param name="Colour">Red, green, blue, and where it freezes.</param>
/// <param name="Height">In m, with trees, walls and houses on it, so that they throw shadows.</param>
/// <param name="Photo">The small picture for the set-up, from the same card as every other map, so that they look alike.</param>
internal sealed record OwnMade(Drawing Drawing, Coast Coast, Image? Colour, Image? Height, Image Photo)
{
    public static OwnMade Of(Drawing drawing, Action pause)
    {
        var coast = new Coast(drawing, pause);
        View view = coast.View;
        pause();
        const int edge = Landscape.Beyond;
        int wide = view.Wide - 2 * edge, high = view.High - 2 * edge;
        var colour = new byte[wide * high * 4];
        var height = new float[wide * high];
        Parallel.For(0, high, row =>
        {
            for (int column = 0, to = row * wide; column < wide; column++, to++)
            {
                int from = (row + edge) * view.Wide + column + edge;
                (colour[to * 4], colour[to * 4 + 1], colour[to * 4 + 2], colour[to * 4 + 3]) = (view.Colour[from * 3], view.Colour[from * 3 + 1], view.Colour[from * 3 + 2], view.Ice?[from] ?? 0);
                height[to] = view.Height[from];
                var kind = (Soil)coast.Kind[row / 2 * coast.Wide + column / 2];
                if (kind == Soil.Wall) (height[to], _) = (height[to] + 5, 0);
                else if (kind == Soil.House) height[to] += 3.5f;
            }
        });
        foreach (NewCoast.Piece piece in view.Pieces) Stand(piece);
        pause();
        Image card = MapCard.Paint(MapCard.OfCoast(coast), 1.2f);
        float scale = 320f / Math.Max(card.GetWidth(), card.GetHeight());
        card.Resize((int)(card.GetWidth() * scale), (int)(card.GetHeight() * scale), Image.Interpolation.Lanczos);
        var half = new Half[height.Length];
        for (int n = 0; n < half.Length; n++) half[n] = (Half)height[n];
        return new OwnMade(drawing, coast, Image.CreateFromData(wide, high, false, Image.Format.Rgba8, colour), Image.CreateFromData(wide, high, false, Image.Format.Rh, System.Runtime.InteropServices.MemoryMarshal.AsBytes(half.AsSpan())), card);

        void Stand(NewCoast.Piece p)
        {
            // Width and height for a size of 1, in m, and a colour.
            (float reach, float up, int r, int g, int b) = p.Name switch
            {
                "jungle" => (5.6f, 7f, 52, 86, 34), "palm" => (4.0f, 6f, 92, 122, 48), "pine" => (3.6f, 9f, 46, 66, 42), "larch" => (3.8f, 9f, 178, 104, 38), "mangrove" => (3.2f, 3.5f, 66, 92, 44),
                "shrub" => (1.9f, 1.5f, 84, 98, 50), "shrub-red" => (1.9f, 1.5f, 140, 72, 44), "hedge" => (1.8f, 1.8f, 62, 82, 40), "boulder" => (2.6f, 2.2f, 120, 116, 108), "rocks" => (3.4f, 1.8f, 104, 102, 98), "ash-columns" => (4f, 6f, 60, 60, 64),
                "farmhouse" or "fishing-hut" or "norman-a" or "norman-b" => (0, 5, 128, 74, 54), "house-a" or "house-b" or "house-c" => (0, 5, 206, 186, 150), "lighthouse" => (3.5f, 16f, 236, 232, 224),
                _ => (0f, 0f, 0, 0, 0),
            };
            if (up == 0) return;
            int noise = (int)(p.X * 13 + p.Z * 7) & 31;
            if (reach == 0) { House(p, up * p.Size, r, g, b); return; }
            reach *= p.Size;
            up *= p.Size;
            for (int z = (int)(p.Z - reach); z <= p.Z + reach; z++)
                for (int x = (int)(p.X - reach); x <= p.X + reach; x++)
                {
                    if ((uint)x >= (uint)wide || (uint)z >= (uint)high) continue;
                    float dx = x + 0.5f - p.X, dz = z + 0.5f - p.Z, far = (dx * dx + dz * dz) / (reach * reach);
                    if (far >= 1) continue;
                    int at = z * wide + x;
                    if (height[at] < 0.4f && p.Name is not "rocks") continue;
                    float k = Math.Min(1, 2.2f * (1 - far)), light = 0.86f + noise / 90f;
                    height[at] += up * (1 - far) * 0.8f;
                    (colour[at * 4], colour[at * 4 + 1], colour[at * 4 + 2]) = (Mix(colour[at * 4], r * light, k), Mix(colour[at * 4 + 1], g * light, k), Mix(colour[at * 4 + 2], b * light, k));
                }
        }

        void House(NewCoast.Piece p, float up, int r, int g, int b)
        {
            float cos = MathF.Cos(p.Turn), sin = MathF.Sin(p.Turn), wideHalf = 4.6f * p.Size, longHalf = 6.4f * p.Size;
            for (int z = (int)p.Z - 9; z <= p.Z + 9; z++)
                for (int x = (int)p.X - 9; x <= p.X + 9; x++)
                {
                    if ((uint)x >= (uint)wide || (uint)z >= (uint)high) continue;
                    float dx = x + 0.5f - p.X, dz = z + 0.5f - p.Z, u = Math.Abs(dx * cos - dz * sin), v = Math.Abs(dx * sin + dz * cos);
                    if (u > wideHalf || v > longHalf) continue;
                    int at = z * wide + x;
                    height[at] += up * (1 - 0.55f * u / wideHalf) - 3;
                    (colour[at * 4], colour[at * 4 + 1], colour[at * 4 + 2]) = ((byte)r, (byte)g, (byte)b);
                }
        }

        static byte Mix(byte a, float b, float k) => (byte)Math.Clamp(a + (b - a) * k, 0, 255);
    }
}

/// <summary>
/// Makes coasts out of drawings beside the page. It only ever works at the newest one: with the next stroke it lets go of what it is at, so the hand and the maker do not fight for the
/// processors.
/// </summary>
internal sealed class OwnMaker
{
    private readonly System.Threading.Lock _door = new();
    private Drawing? _wanted;
    private bool _repair, _works, _closed;
    private int _turn; // goes up with every new wish: work for an older one stops
    private OwnMade? _made;
    private Drawing? _repaired;

    /// <summary>Whether something is being made.</summary>
    public bool Busy { get { lock (_door) return _works || _wanted != null; } }
    /// <summary>Drawing a coast failed. The page shows the strokes then, and the next stroke tries again.</summary>
    public string Trouble { get; private set; } = "";

    public void Want(Drawing drawing, bool repair = false)
    {
        lock (_door)
        {
            (_wanted, _repair) = (drawing, repair);
            _turn++;
            if (_works || _closed) return;
            _works = true;
        }
        Beside.Run(Work);
    }

    /// <summary>The hand is on the paper: nothing is made until it wants something again.</summary>
    public void Rest() { lock (_door) { (_wanted, _made, _repaired) = (null, null, null); _turn++; } }

    /// <summary>The page closes.</summary>
    public void Close() { lock (_door) { (_closed, _wanted, _made, _repaired) = (true, null, null, null); _turn++; } }

    /// <summary>The newest coast that is ready, once.</summary>
    public OwnMade? Take() { lock (_door) { OwnMade? made = _made; _made = null; return made; } }
    /// <summary>The drawing that was put right, once.</summary>
    public Drawing? TakeRepaired() { lock (_door) { Drawing? repaired = _repaired; _repaired = null; return repaired; } }

    private void Work()
    {
        while (true)
        {
            Drawing drawing;
            bool repair;
            int turn;
            lock (_door)
            {
                if (_wanted == null || Beside.Ends)
                {
                    _works = false;
                    // What the maker leaves behind is large.
                    if (!Beside.Ends) GC.Collect(2, GCCollectionMode.Forced, blocking: false);
                    return;
                }
                (drawing, repair, turn, _wanted) = (_wanted, _repair, _turn, null);
            }
            void Pause() { if (Volatile.Read(ref _turn) != turn || Beside.Ends) throw new OperationCanceledException(); }
            try
            {
                if (repair)
                {
                    Drawing better = Coast.RepairAll(drawing, Pause);
                    lock (_door) if (_turn == turn) _repaired = better;
                    continue;
                }
                OwnMade made = OwnMade.Of(drawing, Pause);
                lock (_door) if (_turn == turn) _made = made;
                Trouble = "";
            }
            catch (OperationCanceledException) { }
            catch (AggregateException many) when (many.InnerExceptions.All(e => e is OperationCanceledException)) { }
            catch (Exception problem)
            {
                Trouble = problem.Message;
                Godot.GD.PushWarning($"A drawn coast could not be made: {problem}");
            }
        }
    }
}
